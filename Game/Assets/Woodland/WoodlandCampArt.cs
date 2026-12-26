using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static YardGeometry;

// Build shared local meshes once; only completed sites have light or a territory.
sealed class WoodlandCampArt
{
    sealed class Corner
    {
        public Transform Post;
        public int Users;
        public bool FullHeight, Visible;
    }

    sealed class Model
    {
        public GameObject Root, Shadow;
        public Corner Left, Right;
        public SiteData Data;
        public SiteKind Cover;
        public LineRenderer Border;
        public Transform Flames;
        public Light Glow;
    }

    readonly Transform root = new GameObject("Camp").transform;
    readonly Dictionary<int,Model> models = new();
    readonly WoodlandWorld world;
    readonly Dictionary<SiteKind,GameObject> templates = new(), previews = new();
    readonly Dictionary<WallState,GameObject> walls = new(), wallPreviews = new();
    readonly Dictionary<WallState,GameObject> wallShadows = new();
    readonly GameObject post;
    readonly Dictionary<(SiteKind opening, sbyte lane),GameObject> decks = new();
    readonly Dictionary<(SiteKind opening, sbyte lane),GameObject> deckShadows = new();
    GameObject railPreview;
    public int Story { get; private set; }
    readonly List<Corner> corners = new();
    readonly WoodlandCutaway cutaway = new();
    readonly Material[] planned, valid, blocked, marked;
    readonly Material border = Tint(0xffc443);
    readonly Material orange = Tint(0xff6624), gold = Tint(0xffdc6b);
    readonly Mesh flame;
    GameObject preview;
    Material[] lastColor;
    readonly List<GameObject> line = new();

    static Material Tint(int color) => new Material(Resources.Load<Material>("YardFlame")) { color = RGB(color) };

    public WoodlandCampArt(WoodlandWorld world)
    {
        this.world = world;
        // Draw all front surfaces to depth first, so overlapping boards and beams
        // blend only once against the world instead of turning the plan opaque.
        var shader = Resources.Load<Shader>("WoodlandBlueprint");
        var depth = new Material(shader) { renderQueue = (int)RenderQueue.Transparent-1 };
        depth.SetFloat("_ColorMask",0);
        Material[] Ghost(int color)
        {
            var tint = RGB(color);
            tint.a = .58f;
            return new[] { depth, new Material(shader) { color = tint } };
        }
        planned = Ghost(0x6fcfe7);
        valid = Ghost(0x88ebac);
        blocked = Ghost(0xf96954);
        marked = new[] { new Material(Resources.Load<Material>("YardSurface")) { color = RGB(0xc43b32) } };
        var g = new YardGeometry(natureOnly:true);
        flame = g.Crown;
        // Exposed beams below a staggered plank deck. The flag uses the same tile.
        int[] timber = { 0x98633c,0xa87549,0x905f3e,0xaf7a4e,0x976442 };
        g.Box(0,-.43f,0,3.94f,.67f,3.94f,0x563922);
        for (int i=0; i<16; i++)
        {
            float z = -1.875f+i*.25f;
            float cut = -.95f+i%4*.63f;
            g.Box((cut-2)*.5f,-.055f,z,cut+1.988f,.11f,.243f,timber[i%5]);
            g.Box((cut+2)*.5f,-.055f,z,1.988f-cut,.11f,.243f,timber[(i+2)%5]);
        }
        foreach (int side in new[] { -1,1 })
        {
            g.Box(0,-.21f,side*1.94f,4,.2f,.12f,0x754727);
            g.Box(side*1.94f,-.21f,0,.12f,.2f,3.76f,0x70462a);
            foreach (int end in new[] { -1,1 })
                g.Box(end*1.86f,-.42f,side*1.86f,.27f,.74f,.27f,0x48311f);
        }
        var deck = g.Flush(root,"Holzfundament").gameObject;
        templates.Add(SiteKind.Floor,deck);
        const float top = WoodlandGrid.FlagHeight;
        g.Drum(0,(top-.08f)/2,0,.095f,top-.08f,0x805333);
        g.Drum(0,top-.04f,0,.13f,.08f,0xd4a352);
        g.Drum(0,.22f,0,.19f,.36f,0x513926);
        for (int i=0; i<3; i++) g.Drum(0,.32f+i*.052f,0,.2f,.032f,0xc59d6b);
        // A folded pennant with a gold hoist and a forked end.
        for (int i=0; i<12; i++)
        {
            float x = .085f+i*.074f, z = .064f*Mathf.Sin(i*.62f);
            float y = top-.43f-.065f*Mathf.Sin(i*.27f);
            int cloth = i<2 ? 0xe4b456 : i<7 ? 0xab3025 : 0xcf4227;
            float notch = Mathf.Max(0,i-8)*.065f;
            for (int side=-1; side<=1; side+=2)
                g.Box(x,y+side*(.14f+notch*.5f),z,.092f,.29f-notch,.034f,cloth,-25*Mathf.Cos(i*.62f));
        }
        for (int i=0; i<5; i++)
        {
            float a = i*1.2566f;
            g.Place(g.Stone,new(.21f*Mathf.Cos(a),-.07f,.21f*Mathf.Sin(a)),new(.19f,.28f,.17f),
                g.Paint(i%2 == 0 ? 0x6d6456 : 0x888275),Quaternion.Euler(0,i*72,0));
        }
        var flag = g.Flush(root,"Fahnenfundament").gameObject;
        Object.Instantiate(deck,flag.transform,false);
        templates.Add(SiteKind.Flag,flag);
        // Stop the boards and cap just inside the joint. Perpendicular panels
        // must not share an exposed strip of horizontal faces at the corner.
        const float postWidth = .30f;
        const float span = WoodlandGrid.Size-postWidth+.02f;
        const float jambWidth = (span-1.4f)/2;
        g.Box(0,1.4f,0,postWidth,2.8f,postWidth,0x573922);
        post = g.Flush(root,"Eckpfosten").gameObject;
        post.SetActive(false);
        // One continuous caster per structural piece, independent of the camera
        // cut. Overlap the floor, cap and posts so shadow bias cannot open seams.
        GameObject ShadowTemplate()
        {
            var shadow = g.Flush(root,"Gebäudeschatten").gameObject;
            foreach (var renderer in shadow.GetComponentsInChildren<MeshRenderer>())
                renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            shadow.SetActive(false);
            return shadow;
        }
        foreach (var shape in new[] { WallState.Solid, WallState.Doorway, WallState.Window })
        {
            void Panel(float x, float width, float bottom, float topY) =>
                g.Box(x,(bottom+topY)/2,0,width,topY-bottom,.14f,0x573922);
            if (shape == WallState.Solid) Panel(0,4.2f,-.2f,2.92f);
            else
            {
                Panel(-1.4f,1.4f,-.2f,2.92f);
                Panel(1.4f,1.4f,-.2f,2.92f);
                Panel(0,1.44f,2.2f,2.92f);
                if (shape == WallState.Window) Panel(0,1.44f,-.2f,1.04f);
            }
            wallShadows.Add(shape,ShadowTemplate());
        }
        foreach (WallState state in System.Enum.GetValues(typeof(WallState)))
        {
            bool entry = state is WallState.Doorway or WallState.Door;
            bool window = !entry && state != WallState.Solid;
            for (int i=0; i<12; i++)
            {
                float y = (i+.5f)*.23f;
                int wood = timber[(i*3)%5];
                if ((entry || window && i>=4) && i<10)
                {
                    float offset = .7f+jambWidth/2;
                    g.Box(-offset,y,0,jambWidth,.224f,.14f,wood);
                    g.Box(offset,y,0,jambWidth,.224f,.14f,wood);
                }
                else g.Box(0,y,0,span,.224f,.14f,wood);
            }
            foreach (int sign in new[] { -1,1 })
            {
                if (entry) g.Box(.76f*sign,1.13f,0,.14f,2.26f,.24f,0x573922);
                else if (window) g.Box(.76f*sign,1.61f,0,.14f,1.3f,.24f,0x573922);
                else g.Box(.69f*sign,1.36f,0,.105f,2.72f,.18f,0x805130);
            }
            // Seat the wall on the floor and meet the underside of the deck.
            if (entry)
                foreach (int sign in new[] { -1,1 })
                    g.Box(sign*(.7f+jambWidth/2),.045f,0,jambWidth,.13f,.2f,0x58351f);
            else g.Box(0,.045f,0,span,.13f,.2f,0x58351f);
            g.Box(0,2.715f,0,span,.19f,.26f,0x58351f);
            if (entry || window) g.Box(0,2.29f,0,1.68f,.16f,.28f,0x503420);
            if (window) g.Box(0,.97f,0,1.76f,.15f,.36f,0x684227);
            if (state == WallState.Bars)
            {
                for (int i=-2; i<=2; i++) g.Box(i*.25f,1.62f,0,.048f,1.18f,.055f,0x34383b);
                foreach (int sign in new[] { -1,1 })
                    g.Box(0,1.62f+sign*.34f,0,1.43f,.06f,.068f,0x484c4d);
            }
            var wall = g.Flush(root,state.ToString()).gameObject;
            if (state == WallState.Glass)
            {
                var glass = new Material(shader) { color = new Color(.43f,.8f,.96f,.35f) };
                g.Place(g.Cube,new(0,1.62f,0),new(1.4f,1.17f,.026f),glass,Quaternion.identity);
                foreach (int side in new[] { -1,1 })
                {
                    g.Place(g.Cube,new(-.33f,1.69f,.016f*side),new(.032f,.71f,.004f),
                        g.Paint(0xbfe2e7),Quaternion.Euler(0,0,-32));
                    g.Place(g.Cube,new(-.16f,1.61f,.016f*side),new(.018f,.43f,.004f),
                        g.Paint(0xbfe2e7),Quaternion.Euler(0,0,-32));
                }
                g.Flush(wall.transform,"Glasscheibe");
            }
            if (state == WallState.Door)
            {
                for (int i=0; i<7; i++) g.Box(i*.2f-.6f,1.1f,0,.194f,2.2f,.1f,i%2==0 ? 0x71432b : 0x805134);
                foreach (int sign in new[] { -1,1 })
                {
                    g.Box(0,1.1f+sign*.78f,0,1.38f,.12f,.15f,0x412f23);
                    g.Box(.5f,1.1f,sign*.1f,.13f,.18f,.1f,0xe0aa52);
                    g.Place(g.Cube,new(0,1.1f,sign*.064f),new(.105f,1.9f,.04f),
                        g.Paint(0x4e3221),Quaternion.Euler(0,0,-38));
                }
                g.Flush(wall.transform,"Türblatt");
            }
            wall.SetActive(false);
            walls.Add(state,wall);
            var ghost = Object.Instantiate(wall,root);
            Colorize(ghost,valid);
            wallPreviews.Add(state,ghost);
        }
        templates.Add(SiteKind.Wall,walls[WallState.Solid]);
        templates.Add(SiteKind.WallDoor,walls[WallState.Doorway]);
        templates.Add(SiteKind.WallWindow,walls[WallState.Window]);
        foreach (var kind in new[] { SiteKind.None, SiteKind.TurnStair, SiteKind.StraightStair })
        {
            int last = kind == SiteKind.StraightStair ? 1 : 0;
            for (int lane=-last; lane<=last; lane++)
            {
                foreach (var panel in WoodlandStairs.Panels(kind,(sbyte)lane))
                {
                    g.Box(panel.center.x,-.14f,panel.center.y,panel.width,.12f,panel.height,0x422f24);
                    int boards = Mathf.CeilToInt(panel.width/.27f);
                    float width = panel.width/boards;
                    for (int i=0; i<boards; i++)
                        g.Box(panel.x+(i+.5f)*width,-.04f,panel.center.y,width,.08f,
                            panel.height,timber[(i+2)%5]);
                }
                var slab = g.Flush(root,"Geschossdecke").gameObject;
                slab.SetActive(false);
                decks.Add((kind,(sbyte)lane),slab);
                foreach (var panel in WoodlandStairs.Panels(kind,(sbyte)lane))
                    g.Box(panel.center.x,-.1f,panel.center.y,panel.width+.02f,.18f,panel.height+.02f,0x573922);
                deckShadows.Add((kind,(sbyte)lane),ShadowTemplate());
            }
            if (kind == SiteKind.None) continue;
            foreach (var run in WoodlandStairs.Flights(kind))
            {
                var delta = run.End-run.Start;
                var step = delta/run.Steps;
                float tread = Vector3.ProjectOnPlane(step,Vector3.up).magnitude;
                for (int i=0; i<run.Steps; i++)
                {
                    var p = run.Start+step*(i+.5f);
                    g.Place(g.Cube,p+Vector3.up*(step.y*.5f-.04f),new(WoodlandStairs.Width,.08f,tread+.016f),
                        g.Paint(timber[i%5]),run.Rotation);
                    g.Place(g.Cube,p-run.Rotation*Vector3.forward*(tread*.42f),new(1.04f,step.y,.033f),
                        g.Paint(0x633820),run.Rotation);
                }
                foreach (int side in new[] { -1,1 })
                {
                    var offset = run.Rotation*Vector3.right*(side*.47f);
                    g.Place(g.Cube,(run.Start+run.End)*.5f+offset-Vector3.up*.12f,new(.11f,.16f,delta.magnitude),
                        g.Paint(0x563922),Quaternion.LookRotation(delta));
                }
            }
            var landing = WoodlandStairs.Landing(kind);
            g.Place(g.Cube,landing.center,landing.size,g.Paint(0x98633c),Quaternion.identity);
            var stair = g.Flush(root,"Holztreppe").gameObject;
            if (kind == SiteKind.StraightStair)
            {
                foreach (var run in WoodlandStairs.Flights(kind))
                {
                    var delta = run.End-run.Start;
                    foreach (int side in new[] { -1,1 })
                    {
                        var offset = run.Rotation*Vector3.right*(side*.47f);
                        for (int i=0; i<=3; i++)
                        {
                            var p = run.Start+delta*(i/3f)+offset;
                            g.Box(p.x,p.y+.39f,p.z,.085f,.82f,.085f,0x563922);
                        }
                        g.Place(g.Cube,(run.Start+run.End)*.5f+offset+Vector3.up*.82f,new(.1f,.09f,delta.magnitude+.1f),
                            g.Paint(0xa06b3d),Quaternion.LookRotation(delta));
                    }
                }
                var rail = g.Flush(stair.transform,"Geländer").gameObject;
                rail.SetActive(false);
            }
            templates.Add(kind,stair);
        }
        for (int i=0; i<11; i++)
        {
            float a = i*Mathf.PI*2/11;
            g.Place(g.Stone,new(.57f*Mathf.Cos(a),-.08f,.57f*Mathf.Sin(a)),new(.19f,.28f+.045f*(i%3),.19f),
                g.Paint(i%2 == 0 ? 0x79736a : 0x585451),Quaternion.Euler(0,i*33,0));
        }
        for (int i=0; i<5; i++) g.Box(0,.12f+i*.045f,0,.94f,.13f,.14f,i%2==0 ? 0x573521 : 0x86502a,37*i);
        templates.Add(SiteKind.Fire,g.Flush(root,"Feuerstelle").gameObject);

        // Planked lid, iron bands and a brass clasp on the front.
        g.Box(0,.34f,0,1.01f,.6f,.59f,0x493124);
        for (int i=0; i<4; i++)
        {
            g.Box(0,.14f+i*.128f,0,1.04f,.119f,.62f,i%2 == 0 ? 0xa25c2d : 0xbb7538);
            g.Box(0,.68f,(i-1.5f)*.155f,1.06f,.12f,.148f,i%2 == 0 ? 0xc58242 : 0xb36b30);
        }
        foreach (int sign in new[] { -1,1 })
        {
            g.Box(0,.32f+sign*.28f,0,1.07f,.07f,.645f,0x633b21);
            g.Box(sign*.38f,.39f,0,.085f,.755f,.66f,0x343236);
            g.Box(sign*.38f,.68f,-.334f,.034f,.034f,.014f,0xc6a36a);
        }
        g.Box(0,.59f,-.336f,.16f,.22f,.034f,0xe3ae56);
        g.Box(0,.57f,-.36f,.055f,.08f,.02f,0x493124);
        templates.Add(SiteKind.Chest,g.Flush(root,"Holztruhe").gameObject);

        // Canvas roll with quilted stitching, folded lining and a pillow.
        g.Box(0,.035f,0,.87f,.09f,1.79f,0x303e35);
        g.Box(0,.088f,0,.82f,.054f,1.75f,0xbca77a);
        for (int i=0; i<7; i++)
            g.Box(0,.121f,-.775f+i*.193f,.835f,.104f,.187f,i%2 == 0 ? 0x51776a : 0x486e60);
        g.Box(0,.164f,.458f,.85f,.07f,.14f,0xd2aa68);
        g.Box(0,.16f,.69f,.65f,.125f,.27f,0xf2dfb5);
        foreach (int sign in new[] { -1,1 })
            g.Box(sign*.28f,.117f,-.79f,.064f,.14f,.205f,0x714224);
        templates.Add(SiteKind.Bed,g.Flush(root,"Schlafsack").gameObject);
        DressWithPack(g);
        foreach (var (kind,template) in templates)
        {
            template.SetActive(false);
            previews.Add(kind,Object.Instantiate(template,root));
        }
        railPreview = Object.Instantiate(templates[SiteKind.StraightStair],root);
        railPreview.transform.Find("Geländer").gameObject.SetActive(true);
        railPreview.SetActive(false);
    }

    void DressWithPack(YardGeometry g)
    {
        g.LoadSurvivalPack("Construction");
        g.LoadSurvivalPack("Kit");
        void Hide(GameObject host)
        {
            foreach (var renderer in host.GetComponentsInChildren<MeshRenderer>(true))
                renderer.enabled = false;
        }
        GameObject Mesh(Transform parent, string name, Vector3 position, Vector3 scale, float yaw = 0)
        {
            var part = g.ShowSurvival(parent,"Construction",name);
            if (!part) part = g.ShowSurvival(parent,"Kit",name);
            if (!part) return null;
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(0,yaw,0);
            part.transform.localScale = scale;
            return part;
        }
        void Dress(SiteKind kind, string mesh)
        {
            if (string.IsNullOrEmpty(mesh) || !templates.TryGetValue(kind,out var host)) return;
            Hide(host);
            Mesh(host.transform,mesh,Vector3.zero,WoodlandBuildCatalog.Get(kind).Scale);
        }
        Dress(SiteKind.Fire,"SM_Bonfire_02");
        Dress(SiteKind.Chest,"SM_Box_02");
        Dress(SiteKind.Bed,WoodlandBuildCatalog.Get(SiteKind.Bed).Mesh);
        foreach (var piece in WoodlandBuildCatalog.Pieces)
        {
            if (templates.ContainsKey(piece.Kind) || string.IsNullOrEmpty(piece.Mesh)) continue;
            var host = new GameObject(piece.Title);
            host.transform.SetParent(root,false);
            Mesh(host.transform,piece.Mesh,Vector3.zero,piece.Scale);
            host.SetActive(false);
            templates.Add(piece.Kind,host);
        }
    }

    static void Colorize(GameObject go, Material[] materials)
    {
        foreach (var renderer in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    static void ShowRail(GameObject stair, bool rail)
    {
        var gelander = stair ? stair.transform.Find("Geländer") : null;
        if (gelander) gelander.gameObject.SetActive(rail);
    }

    static (SiteKind opening, sbyte lane) DeckShape(SiteData deck)
    {
        var opening = deck.Opening == SiteKind.OuterStair ? SiteKind.StraightStair : deck.Opening;
        return (opening, opening == SiteKind.StraightStair ? deck.Lane : (sbyte)0);
    }

    public void Preview(SiteKind kind, Vector3 point, byte rotation, bool allowed, bool rail = false)
    {
        HideLine();
        var next = rail && kind == SiteKind.StraightStair ? railPreview : null;
        if (!next) previews.TryGetValue(kind,out next);
        if (next != preview)
        {
            if (preview) preview.SetActive(false);
            preview = next;
            lastColor = null;
        }
        if (!preview) return;
        var color = allowed ? valid : blocked;
        if (lastColor != color) Colorize(preview,lastColor = color);
        preview.transform.SetPositionAndRotation(point,Quaternion.Euler(0,rotation*45,0));
        preview.SetActive(true);
    }

    public void PreviewLine(SiteKind kind, List<WoodlandSites.FenceMark> marks)
    {
        if (preview) preview.SetActive(false);
        preview = null;
        lastColor = null;
        if (marks.Count == 0 || !templates.TryGetValue(kind,out var template))
        {
            HideLine();
            return;
        }
        while (line.Count < marks.Count)
        {
            var ghost = Object.Instantiate(template,root);
            ghost.SetActive(false);
            line.Add(ghost);
        }
        for (int i=0; i<line.Count; i++)
        {
            bool show = i < marks.Count;
            line[i].SetActive(show);
            if (!show) continue;
            var mark = marks[i];
            Colorize(line[i],mark.Result == SiteResult.Planned ? valid : blocked);
            line[i].transform.SetPositionAndRotation(mark.Plan.Point,Quaternion.Euler(0,mark.Plan.Rotation*45f,0));
        }
    }

    void HideLine()
    {
        foreach (var ghost in line) ghost.SetActive(false);
    }

    LineRenderer Square(Transform parent, SiteData flag)
    {
        var line = parent.gameObject.AddComponent<LineRenderer>();
        line.sharedMaterial = border;
        line.loop = true;
        line.useWorldSpace = true;
        line.widthMultiplier = .115f;
        line.shadowCastingMode = ShadowCastingMode.Off;
        const int samples = 48;
        line.positionCount = 4*samples;
        var corners = new Vector3[4];
        for (int i=0; i<4; i++)
        {
            float x = i == 0 || i == 3 ? -WoodlandSites.Radius : WoodlandSites.Radius;
            float z = i < 2 ? -WoodlandSites.Radius : WoodlandSites.Radius;
            corners[i] = flag.Point+flag.Basis*new Vector3(x,0,z);
        }
        int n = 0;
        for (int i=0; i<4; i++)
        {
            var a = corners[i];
            var b = corners[(i+1)%4];
            for (int s=0; s<samples; s++)
            {
                float t = s/(float)samples;
                float x = Mathf.Lerp(a.x,b.x,t), z = Mathf.Lerp(a.z,b.z,t);
                line.SetPosition(n++,new Vector3(x,world.Ground(x,z)+.14f,z));
            }
        }
        line.enabled = false;
        return line;
    }

    Corner AttachPost(Vector3 point, Quaternion rotation)
    {
        // Rotated tiles can compute the same endpoint with slightly different
        // rounding. Only weld within 1 cm; distinct grid vertices are 4 m apart.
        foreach (var corner in corners)
            if ((corner.Post.position-point).sqrMagnitude < .0001f)
            {
                corner.Users++;
                return corner;
            }
        var go = Object.Instantiate(post,point,rotation,root);
        go.SetActive(true);
        var created = new Corner { Post = go.transform, Users = 1 };
        corners.Add(created);
        return created;
    }

    void DetachPost(Corner corner)
    {
        if (corner == null || --corner.Users != 0) return;
        corners.Remove(corner);
        Object.Destroy(corner.Post.gameObject);
    }

    public void Accept(SiteData data, bool mine)
    {
        world.SetFloor(data);
        if (models.Remove(data.Id,out var old))
        {
            DetachPost(old.Left);
            DetachPost(old.Right);
            if (old.Shadow) Object.Destroy(old.Shadow);
            Object.Destroy(old.Root);
        }
        if (data.Kind == SiteKind.None) return;
        bool upper = data.Kind == SiteKind.Deck;
        var shape = upper ? DeckShape(data) : default;
        var template = upper ? decks[shape] : data.Edge ? walls[data.Wall] : templates[data.Kind == SiteKind.OuterStair ? SiteKind.StraightStair : data.Kind];
        var go = Object.Instantiate(template,root);
        go.transform.SetPositionAndRotation(data.Point,upper ? Quaternion.Euler(0,data.OpeningRotation*45,0) : data.Basis);
        if (!upper) ShowRail(go,data.Kind is SiteKind.StraightStair or SiteKind.OuterStair && data.Room == 0);
        var model = new Model { Root = go, Data = data, Cover = data.Opening };
        models.Add(data.Id,model);
        if (data.Complete && (upper || data.Edge))
        {
            var caster = upper ? deckShadows[shape] : wallShadows[data.Wall switch {
                WallState.Door when data.Open == 0 => WallState.Solid,
                WallState.Door or WallState.Doorway => WallState.Doorway,
                WallState.Solid => WallState.Solid,
                _ => WallState.Window
            }];
            model.Shadow = Object.Instantiate(caster,data.Point,go.transform.rotation,root);
            model.Shadow.SetActive(true);
            foreach (var renderer in go.GetComponentsInChildren<MeshRenderer>(true))
                renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        if (!data.Complete) Colorize(go,planned);
        else if (data.Floor)
        {
            if (data.Kind == SiteKind.Flag && mine) model.Border = Square(go.transform,data);
        }
        else if (data.Edge)
        {
            var offset = data.Basis*Vector3.right*WoodlandGrid.Half;
            model.Left = AttachPost(data.Point-offset,data.Basis);
            model.Right = AttachPost(data.Point+offset,data.Basis);
            if (data.Wall == WallState.Door && data.Open != 0)
            {
                var leaf = go.transform.Find("Türblatt");
                if (leaf) leaf.localPosition = new Vector3(-1.35f,0,.22f);
            }
        }
        else if (WoodlandBuildCatalog.Lit(data))
        {
            var piece = WoodlandBuildCatalog.Get(data.Kind);
            bool lamp = WoodlandBuildCatalog.Lamp(data.Kind);
            model.Flames = new GameObject(lamp ? "Licht" : "Flammen").transform;
            model.Flames.SetParent(go.transform,false);
            model.Flames.localPosition = lamp
                ? new Vector3(0,WoodlandSight.LampHead*piece.Scale.y,.08f*piece.Scale.z)
                : Vector3.up*(data.Kind == SiteKind.Fire ? .23f : .4f*piece.Scale.y);
            if (lamp) model.Flames.localRotation = Quaternion.Euler(WoodlandSight.LampPitch,0,0);
            if (data.Kind == SiteKind.Fire)
                for (int i=0; i<9; i++)
                {
                    var tongue = Display(model.Flames,"Flamme",flame,i%2==0 ? orange : gold);
                    tongue.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                    tongue.transform.localPosition = new Vector3(.23f*Mathf.Cos(i*2.4f),0,.19f*Mathf.Sin(i*2.4f));
                }
            model.Glow = model.Flames.gameObject.AddComponent<Light>();
            model.Glow.range = Mathf.Max(1,piece.Light);
            if (lamp)
            {
                model.Glow.type = LightType.Spot;
                model.Glow.color = RGB(0xfff4dc);
                model.Glow.spotAngle = WoodlandSight.LampCone;
                model.Glow.innerSpotAngle = WoodlandSight.LampCone*.52f;
                model.Glow.intensity = 12.5f;
                model.Glow.renderMode = LightRenderMode.ForcePixel;
                model.Glow.shadows = LightShadows.Soft;
                model.Glow.shadowResolution = LightShadowResolution.High;
                model.Glow.shadowStrength = .82f;
                model.Glow.shadowBias = .04f;
                model.Glow.shadowNormalBias = .28f;
                model.Glow.GetUniversalAdditionalLightData().usePipelineSettings = false;
            }
            else
            {
                model.Glow.color = RGB(0xff963f);
                model.Glow.type = LightType.Point;
            }
        }
        if (data.Complete && data.Mark != 0) Colorize(go,marked);
        go.SetActive(true);
    }

    GameObject wallPreview;
    public void PreviewWall(SiteData next)
    {
        models[next.Id].Root.SetActive(false);
        wallPreview = wallPreviews[next.Wall];
        wallPreview.transform.SetPositionAndRotation(next.Point,next.Basis);
        wallPreview.SetActive(true);
    }

    public void Update(bool building, Vector3 player, Vector3 camera, bool editingWalls)
    {
        if (wallPreview) { wallPreview.SetActive(false); wallPreview = null; }
        SiteData inside = default;
        foreach (var model in models.Values)
            if (model.Data.Floor && model.Data.Complete && model.Data.Point.y <= player.y+.48f &&
                (inside.Id == 0 || model.Data.Level > inside.Level) && model.Data.DistanceSquared(player,true) == 0)
            {
                inside = model.Data;
            }
        Story = inside.Id == 0 ? 0 : inside.Level+1;
        cutaway.Begin(inside);
        if (inside.Room != 0)
            foreach (var model in models.Values) cutaway.Include(model.Data);
        foreach (var corner in corners) corner.Visible = corner.FullHeight = false;
        foreach (var model in models.Values)
        {
            var part = model.Data;
            if (part.Kind == SiteKind.Deck)
                CoverRoof(model,cutaway.SolidRoof(part) ? SiteKind.None : part.Opening);
            bool hidden = cutaway.Hidden(part);
            if (model.Root.activeSelf == hidden) model.Root.SetActive(!hidden);
            if (hidden) continue;
            if (part.Edge && part.Complete)
            {
                model.Left.Visible = model.Right.Visible = true;
                bool cut = !editingWalls && cutaway.LowerWall(part,player,camera);
                model.Root.transform.localScale = cut ? new Vector3(1,.1f,1) : Vector3.one;
                if (!cut) model.Left.FullHeight = model.Right.FullHeight = true;
            }
            if (model.Border) model.Border.enabled = building;
            if (!model.Flames) continue;
            if (WoodlandBuildCatalog.Lamp(part.Kind))
            {
                model.Glow.intensity = 12.5f;
                continue;
            }
            float time = Time.time*10;
            model.Glow.intensity = 4+.65f*Mathf.Sin(time);
            for (int i=0; i<model.Flames.childCount; i++)
            {
                var tongue = model.Flames.GetChild(i);
                tongue.localScale = new(.16f,.56f+.21f*Mathf.Sin(time+i*2.3f),.16f);
                tongue.localRotation = Quaternion.Euler(0,i*54,12*Mathf.Sin(time*.7f+i));
            }
        }
        foreach (var corner in corners)
        {
            if (corner.Post.gameObject.activeSelf != corner.Visible) corner.Post.gameObject.SetActive(corner.Visible);
            corner.Post.localScale = corner.FullHeight ? Vector3.one : new Vector3(1,.1f,1);
        }
    }

    void CoverRoof(Model model, SiteKind opening)
    {
        if (model.Cover == opening) return;
        model.Cover = opening;
        var data = model.Data;
        var rotation = Quaternion.Euler(0,data.OpeningRotation*45,0);
        bool visible = model.Root.activeSelf;
        Object.Destroy(model.Root);
        if (model.Shadow) Object.Destroy(model.Shadow);
        var cover = DeckShape(new SiteData { Opening = opening, Lane = data.Lane });
        model.Root = Object.Instantiate(decks[cover],root);
        model.Root.transform.SetPositionAndRotation(data.Point,rotation);
        model.Root.SetActive(visible);
        foreach (var renderer in model.Root.GetComponentsInChildren<MeshRenderer>(true))
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        model.Shadow = Object.Instantiate(deckShadows[cover],data.Point,rotation,root);
        model.Shadow.SetActive(true);
    }
}
