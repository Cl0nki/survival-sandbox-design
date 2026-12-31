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
        public bool FullHeight, Visible, Stone;
    }

    sealed class Model
    {
        public GameObject Root, Shadow;
        public Corner Left, Right;
        public SiteData Data;
        public SiteKind Cover;
        public int CoverX, CoverZ;
        public LineRenderer Border;
        public Transform Flames;
        public Light Glow;
    }

    readonly Transform root = new GameObject("Camp").transform;
    readonly Dictionary<int,Model> models = new();
    readonly WoodlandWorld world;
    readonly Dictionary<SiteKind,GameObject> templates = new(), previews = new();
    readonly Dictionary<Item,GameObject> cropTemplates = new();
    readonly Dictionary<WallState,GameObject> walls = new(), wallPreviews = new();
    readonly Dictionary<WallState,GameObject> stoneWalls = new(), stonePreviews = new();
    GameObject stoneFloor, stoneFlag, stoneFloorPreview, stoneFlagPreview;
    GameObject palisadeFence, palisadeFencePreview;
    readonly Dictionary<SiteKind,GameObject> stoneStairs = new(), stoneStairPreviews = new();
    GameObject stoneRailPreview;
    GameObject walkStair, walkStairRev, stoneWalkStair, stoneWalkStairRev;
    GameObject walkStairPreview, walkStairRevPreview, stoneWalkStairPreview, stoneWalkStairRevPreview;
    Material stoneDeckMat, stonePackMat;
    readonly Dictionary<WallState,GameObject> wallShadows = new();
    readonly GameObject closedDoorShadow;
    readonly GameObject post;
    GameObject stonePost;
    readonly Dictionary<(SiteKind opening, int dx, int dz),GameObject> decks = new();
    readonly Dictionary<(SiteKind opening, int dx, int dz),GameObject> stoneDecks = new();
    readonly Dictionary<(SiteKind opening, int dx, int dz),GameObject> deckShadows = new();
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
    SiteKind lineKind;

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
        g.UseTimber = true;
        flame = g.Crown;
        // Exposed beams below a staggered plank deck. The flag uses the same tile.
        int[] timber = { 0x98633c,0xa87549,0x905f3e,0xaf7a4e,0x976442 };
        float tile = WoodlandGrid.Size, half = WoodlandGrid.Half;
        g.Box(0,-.43f,0,tile-.06f,.67f,tile-.06f,0x563922);
        int planks = Mathf.Max(4,Mathf.RoundToInt(tile/.25f));
        for (int i=0; i<planks; i++)
        {
            float z = -half+.125f+i*(tile/planks);
            float cut = -half*.48f+i%4*(tile*.16f);
            g.Box((cut-half)*.5f,-.055f,z,cut+half-.012f,.11f,.228f,timber[i%5]);
            g.Box((cut+half)*.5f,-.055f,z,half-cut-.012f,.11f,.228f,timber[(i+2)%5]);
        }
        foreach (int side in new[] { -1,1 })
        {
            g.Box(0,-.21f,side*(half-.06f),tile,.2f,.12f,0x754727);
            g.Box(side*(half-.06f),-.21f,0,.12f,.2f,tile-.24f,0x70462a);
            foreach (int end in new[] { -1,1 })
                g.Box(end*(half-.14f),-.42f,side*(half-.14f),.27f,.74f,.27f,0x48311f);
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
        g.Box(0,-.1f,0,tile-.06f,.2f,tile-.06f,0x7a8188);
        foreach (int side in new[] { -1,1 })
        {
            g.Box(0,-.1f,side*(half-.06f),tile,.22f,.12f,0x6a7178);
            g.Box(side*(half-.06f),-.1f,0,.12f,.22f,tile-.24f,0x656c73);
        }
        stoneFloor = g.Flush(root,"Steinfundament").gameObject;
        stoneFloor.SetActive(false);
        // Stop the boards and cap just inside the joint. Perpendicular panels
        // must not share an exposed strip of horizontal faces at the corner.
        const float postWidth = .18f;
        const float span = WoodlandGrid.Size-postWidth+.02f;
        const float jambWidth = (span-WoodlandGrid.Door)/2;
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
            float hole = shape == WallState.Window ? WoodlandGrid.Window : WoodlandGrid.Door;
            float jamb = (WoodlandGrid.Size-hole)/2;
            if (shape == WallState.Solid) Panel(0,WoodlandGrid.Size+.2f,-.2f,2.92f);
            else
            {
                Panel(-(hole+jamb)/2,jamb,-.2f,2.92f);
                Panel((hole+jamb)/2,jamb,-.2f,2.92f);
                Panel(0,hole+.04f,2.2f,2.92f);
                if (shape == WallState.Window) Panel(0,hole+.04f,-.2f,1.04f);
            }
            wallShadows.Add(shape,ShadowTemplate());
        }
        // Closed doors still block the opening. Keep the filler thinner than the
        // leaf so zoom-dependent shadow bias cannot shade the door faces.
        {
            void Panel(float x, float width, float bottom, float topY) =>
                g.Box(x,(bottom+topY)/2,0,width,topY-bottom,.14f,0x573922);
            float hole = WoodlandGrid.Door, jamb = (WoodlandGrid.Size-hole)/2;
            Panel(-(hole+jamb)/2,jamb,-.2f,2.92f);
            Panel((hole+jamb)/2,jamb,-.2f,2.92f);
            Panel(0,hole+.04f,2.2f,2.92f);
            g.Box(0,1f,0,hole,2.4f,.08f,0x573922);
            closedDoorShadow = ShadowTemplate();
        }
        int[] stone = { 0x6a7178,0x61686f,0x737a81,0x5c636a,0x7a8188 };
        foreach (WallState state in System.Enum.GetValues(typeof(WallState)))
        {
            var wall = MakeWall(g,shader,state,span,jambWidth,timber,0x573922,0x805130,0x58351f,0x503420,0x684227,state.ToString());
            walls.Add(state,wall);
            var ghost = Object.Instantiate(wall,root);
            Colorize(ghost,valid);
            wallPreviews.Add(state,ghost);
            var slab = MakeWall(g,shader,state,span,jambWidth,stone,0x6a7178,0x737a81,0x61686f,0x5c636a,0x6e757c,"Stein"+state);
            stoneWalls.Add(state,slab);
            var stoneGhost = Object.Instantiate(slab,root);
            Colorize(stoneGhost,valid);
            stonePreviews.Add(state,stoneGhost);
        }
        templates.Add(SiteKind.Wall,walls[WallState.Solid]);
        templates.Add(SiteKind.WallDoor,walls[WallState.Doorway]);
        templates.Add(SiteKind.WallWindow,walls[WallState.Window]);
        foreach (var kind in new[] { SiteKind.None, SiteKind.TurnStair, SiteKind.StraightStair })
        {
            int minX = kind == SiteKind.TurnStair ? -1 : 0, maxX = kind == SiteKind.TurnStair ? 1 : 0;
            int minZ = kind == SiteKind.None ? 0 : kind == SiteKind.TurnStair ? -1 : -1;
            int maxZ = kind == SiteKind.None ? 0 : kind == SiteKind.TurnStair ? 1 : 2;
            for (int dx=minX; dx<=maxX; dx++)
            for (int dz=minZ; dz<=maxZ; dz++)
            {
                foreach (var panel in WoodlandStairs.TilePanels(kind,0,dx,dz))
                {
                    g.Box(panel.center.x,-.14f,panel.center.y,panel.width,.12f,panel.height,0x422f24);
                    int boards = Mathf.Max(1,Mathf.CeilToInt(panel.width/.27f));
                    float width = panel.width/boards;
                    for (int i=0; i<boards; i++)
                        g.Box(panel.x+(i+.5f)*width,-.04f,panel.center.y,Mathf.Max(.08f,width-.016f),.08f,
                            panel.height,timber[(i+2)%5]);
                }
                var slab = g.Flush(root,"Geschossdecke").gameObject;
                slab.SetActive(false);
                decks.Add((kind,dx,dz),slab);
                var stoneSlab = Object.Instantiate(slab,root);
                stoneSlab.name = "Steingeschossdecke";
                stoneDecks.Add((kind,dx,dz),stoneSlab);
                foreach (var panel in WoodlandStairs.TilePanels(kind,0,dx,dz))
                    g.Box(panel.center.x,-.1f,panel.center.y,panel.width+.02f,.18f,panel.height+.02f,0x573922);
                deckShadows.Add((kind,dx,dz),ShadowTemplate());
            }
            if (kind == SiteKind.None) continue;
            templates.Add(kind,MakeStair(g,kind,timber,false));
            stoneStairs.Add(kind,MakeStair(g,kind,timber,true));
        }
        for (int i=0; i<11; i++)
        {
            float a = i*Mathf.PI*2/11;
            g.Place(g.Stone,new(.57f*Mathf.Cos(a),-.08f,.57f*Mathf.Sin(a)),new(.19f,.28f+.045f*(i%3),.19f),
                g.Paint(i%2 == 0 ? 0x79736a : 0x585451),Quaternion.Euler(0,i*33,0));
        }
        for (int i=0; i<5; i++) g.Box(0,.12f+i*.045f,0,.94f,.13f,.14f,i%2==0 ? 0x573521 : 0x86502a,37*i);
        templates.Add(SiteKind.Fire,g.Flush(root,"Feuerstelle").gameObject);

        // Fallback kiln if the local furnace export is missing.
        g.Drum(0,.16f,0,2.05f,.32f,0x6a7178);
        g.Drum(0,.92f,0,1.72f,1.28f,0x737a81);
        g.Box(0,1.95f,0,.48f,.92f,.48f,0x61686f);
        g.Box(0,.62f,-.78f,.62f,.58f,.22f,0x2a2e32);
        templates.Add(SiteKind.Furnace,g.Flush(root,"Hochofen").gameObject);

        // Raised bed: corner posts carry the frame, boards stop flush at the posts.
        g.Box(0,.11f,0,1.46f,.20f,.86f,0x3a2a1e);
        foreach (int side in new[] {-1,1})
        {
            g.Box(0,.09f,side*.54f,1.48f,.16f,.12f,0x8d5a34);
            g.Box(0,.25f,side*.54f,1.48f,.12f,.12f,0xb07848);
            g.Box(side*.82f,.09f,0,.12f,.16f,.88f,0x7a4e2c);
            g.Box(side*.82f,.25f,0,.12f,.12f,.88f,0x9a6840);
            foreach(int end in new[] {-1,1}) g.Box(side*.82f,.17f,end*.52f,.16f,.34f,.16f,0x5e3c24);
        }
        g.Box(0,.22f,0,1.44f,.04f,.84f,0x4a3426);
        for(int i=0;i<4;i++) g.Box(-.45f+i*.30f,.245f,0,.08f,.016f,.76f,0x2e2118);
        templates.Add(SiteKind.Planter,g.Flush(root,"Beet").gameObject);

        // Each crop has a distinct silhouette and fruit. The bed stays unchanged
        // while the cached crop model scales up across the growth stages.
        foreach(var seed in new[] {Item.BerrySeed,Item.CornSeed,Item.CoffeeSeed})
        {
            for(int i=0;i<3;i++)
            {
                float x=-.54f+i*.54f;
                if(seed==Item.CornSeed)
                {
                    float h=1.04f+i%2*.14f;
                    g.Box(x,h*.5f,0,.055f,h,.055f,0x5c7736);
                    for(int j=0;j<4;j++)
                        g.Place(g.Crown,new(x+(j%2==0?-.13f:.13f),.24f+j*.19f,0),new(.32f,.10f,.13f),
                            g.Paint(j%2==0?0x739246:0x4e7339),Quaternion.Euler(0,30*j,20*(j%2==0?1:-1)));
                    g.Drum(x+.09f,h*.70f,0,.12f,.25f,0xe6be51);
                    g.Drum(x,h+.035f,0,.055f,.12f,0xc0ad62);
                }
                else
                {
                    bool coffee=seed==Item.CoffeeSeed;
                    float h=coffee?.78f:.44f;
                    g.Box(x,h*.34f,0,.045f,h*.68f,.045f,0x755037);
                    for(int j=0;j<5;j++)
                    {
                        float a=j*Mathf.PI*2/5;
                        var p=new Vector3(x+.14f*Mathf.Cos(a),h*.63f+.05f*(j%2),.15f*Mathf.Sin(a));
                        g.Place(g.Crown,p,new(.26f,h*.52f,.26f),g.Paint(coffee?0x386f3a:0x567d3c),Quaternion.Euler(0,j*54,0));
                        g.Place(g.Stone,p+new Vector3(.06f,.045f,.06f),new(.065f,.067f,.065f),
                            g.Paint(coffee?0xb33e36:0xc22532),Quaternion.identity);
                    }
                }
            }
            var crop=g.Flush(root,seed.ToString()).gameObject;
            crop.SetActive(false);
            cropTemplates.Add(seed,crop);
        }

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
        templates.Add(SiteKind.Walkway,MakeWalkway(g,timber));
        templates.Add(SiteKind.Ladder,MakeLadder(g,timber));
        templates.Add(SiteKind.WallTorch,MakeWallTorch(g));
        walkStair = MakeWalkStair(g,timber,false,false);
        walkStairRev = MakeWalkStair(g,timber,false,true);
        stoneWalkStair = MakeWalkStair(g,timber,true,false);
        stoneWalkStairRev = MakeWalkStair(g,timber,true,true);
        DressWithPack(g);
        foreach (var (kind,template) in templates)
        {
            template.SetActive(false);
            previews.Add(kind,Object.Instantiate(template,root));
        }
        railPreview = Object.Instantiate(templates[SiteKind.StraightStair],root);
        railPreview.transform.Find("Geländer").gameObject.SetActive(true);
        railPreview.SetActive(false);
        if (palisadeFence)
        {
            palisadeFencePreview = Object.Instantiate(palisadeFence,root);
            Colorize(palisadeFencePreview,valid);
            palisadeFencePreview.SetActive(false);
        }
        foreach (var (kind,template) in stoneStairs)
        {
            template.SetActive(false);
            var ghost = Object.Instantiate(template,root);
            Colorize(ghost,valid);
            ghost.SetActive(false);
            stoneStairPreviews.Add(kind,ghost);
        }
        stoneRailPreview = Object.Instantiate(stoneStairs[SiteKind.StraightStair],root);
        stoneRailPreview.transform.Find("Geländer").gameObject.SetActive(true);
        Colorize(stoneRailPreview,valid);
        stoneRailPreview.SetActive(false);
        walkStairPreview = PreviewGhost(walkStair);
        walkStairRevPreview = PreviewGhost(walkStairRev);
        stoneWalkStairPreview = PreviewGhost(stoneWalkStair);
        stoneWalkStairRevPreview = PreviewGhost(stoneWalkStairRev);
    }

    GameObject PreviewGhost(GameObject template)
    {
        var ghost = Object.Instantiate(template,root);
        Colorize(ghost,valid);
        ghost.SetActive(false);
        return ghost;
    }

    GameObject MakeWalkway(YardGeometry g, int[] timber)
    {
        float deck = WoodlandWalkway.Deck, half = WoodlandWalkway.HalfWidth, length = WoodlandWalkway.Length;
        // Keep posts, beams and boards on separate faces so the uprights do not flicker.
        float boardsWide = WoodlandWalkway.Width-WoodlandWalkway.BoardInset*2;
        g.Box(0,deck-.16f,0,length-.1f,.06f,boardsWide,0x422f24);
        int boards = 12;
        float board = boardsWide/boards;
        for (int i=0; i<boards; i++)
            g.Box(0,deck-.035f,-WoodlandWalkway.BoardHalf+(i+.5f)*board,length-.08f,.07f,Mathf.Max(.07f,board-.018f),timber[i%timber.Length]);
        foreach (int z in new[] { -1,1 })
            g.Box(0,deck-.26f,z*(half-.1f),length-.16f,.1f,.09f,0x563922);
        float postH = deck-.34f;
        foreach (int x in new[] { -1,1 })
        foreach (int z in new[] { -1,1 })
            g.Box(x*1.72f,postH*.5f,z*(half-.12f),.12f,postH,.12f,0x48311f);
        var walk = g.Flush(root,"Wehrgang").gameObject;
        walk.SetActive(false);
        return walk;
    }

    GameObject MakeLadder(YardGeometry g, int[] timber)
    {
        float deck = WoodlandWalkway.Deck;
        foreach (int side in new[] { -1,1 })
            g.Box(side*.22f,deck*.5f,0,.06f,deck,.06f,0x563922);
        for (int i=0; i<7; i++)
            g.Box(0,.26f+i*.26f,.012f,.4f,.038f,.048f,timber[i%timber.Length]);
        var ladder = g.Flush(root,"Leiter").gameObject;
        ladder.SetActive(false);
        return ladder;
    }

    GameObject MakeWalkStair(YardGeometry g, int[] timber, bool stone, bool reverse)
    {
        int[] treads = stone ? new[] { 0x6a7178,0x737a81,0x61686f,0x7a8188,0x656c73 } : timber;
        int riser = stone ? 0x3f464d : 0x633820;
        int beam = stone ? 0x4a5158 : 0x563922;
        int landing = stone ? 0x6e757c : 0x98633c;
        var data = new SiteData { Kind = SiteKind.StraightStair, Lane = (sbyte)(reverse ? 3 : 2) };
        var run = WoodlandWalkway.StairFlights(data)[0];
        var delta = run.End-run.Start;
        var step = delta/run.Steps;
        float tread = Vector3.ProjectOnPlane(step,Vector3.up).magnitude;
        float width = WoodlandWalkway.StairWidth;
        float dir = reverse ? -1 : 1;
        var pad = WoodlandWalkway.StairLanding(data);
        float padMinX = Mathf.Min(pad.min.x,pad.max.x), padMaxX = Mathf.Max(pad.min.x,pad.max.x);
        float padOuter = pad.center.z+pad.extents.z, stairOuter = width*.5f;
        for (int i=0; i<run.Steps; i++)
        {
            var p = run.Start+step*(i+.5f);
            bool underLanding = p.x+tread*.5f > padMinX && p.x-tread*.5f < padMaxX &&
                p.y+step.y > WoodlandWalkway.Deck-.06f;
            if (underLanding && padOuter < stairOuter-.02f)
            {
                float z0 = Mathf.Max(-stairOuter,padOuter);
                float remain = stairOuter-z0;
                if (remain > .04f)
                    g.Box(p.x,p.y+step.y*.5f-.04f,(z0+stairOuter)*.5f,tread+.016f,.08f,remain,
                        treads[i%treads.Length]);
            }
            else if (!underLanding)
                g.Box(p.x,p.y+step.y*.5f-.04f,0,tread+.016f,.08f,width,treads[i%treads.Length]);
            if (p.y+step.y < WoodlandWalkway.Deck-.02f)
                g.Box(p.x-dir*tread*.42f,p.y,0,.033f,step.y,width-.06f,riser);
        }
        foreach (int side in new[] { -1,1 })
        {
            var offset = new Vector3(0,-.12f,side*(width*.5f-.055f));
            g.Place(g.Cube,(run.Start+run.End)*.5f+offset,new(.11f,.16f,delta.magnitude),
                g.Paint(beam),Quaternion.LookRotation(delta));
        }
        int under = stone ? 0x3f464d : 0x422f24;
        float pitch = (WoodlandWalkway.Width-WoodlandWalkway.BoardInset*2)/12f;
        g.Box(pad.center.x,WoodlandWalkway.Deck-.16f,pad.center.z,pad.size.x-.02f,.06f,pad.size.z-.02f,under);
        float inner = pad.center.z-pad.extents.z, outer = pad.center.z+pad.extents.z;
        int boardIndex = 0;
        for (float z0=inner; z0<outer-.02f; z0+=pitch, boardIndex++)
        {
            float z1 = Mathf.Min(outer,z0+pitch);
            g.Box(pad.center.x,WoodlandWalkway.Deck-.035f,(z0+z1)*.5f,pad.size.x-.02f,.07f,
                Mathf.Max(.07f,z1-z0-.018f),stone ? landing : treads[boardIndex%treads.Length]);
        }
        float postH = WoodlandWalkway.Deck-.1f;
        float postX0 = pad.center.x-pad.extents.x+.08f, postX1 = pad.center.x+pad.extents.x-.08f;
        foreach (float postX in new[] { postX0, postX1 })
        foreach (float postZ in new[] { inner+.08f, outer-.08f })
            g.Box(postX,postH*.5f,postZ,.11f,postH,.11f,beam);
        var stair = g.Flush(root,stone ? "Wehrgangsteintreppe" : "Wehrgangstreppe").gameObject;
        stair.SetActive(false);
        return stair;
    }

    GameObject MakeWallTorch(YardGeometry g)
    {
        g.LoadSurvivalPack("Melee");
        float mount = WoodlandSight.WallTorchMount, outward = WoodlandSight.WallTorchOut;
        g.Box(0,mount,0,.16f,.22f,.05f,0x5a3a22);
        g.Box(0,mount-.08f,outward*.35f,.07f,.07f,outward*.7f,0x6b4328);
        g.Box(0,mount+.02f,outward*.72f,.11f,.08f,.11f,0x3d2a1c);
        var host = g.Flush(root,"Wandfackel").gameObject;
        var torch = g.ShowSurvival(host.transform,"Melee","SM_Torch");
        if (torch)
        {
            WoodlandGathering.FitLength(torch,.62f);
            torch.transform.localRotation = Quaternion.Euler(18,0,0);
            var renderer = torch.GetComponentInChildren<MeshRenderer>();
            if (renderer)
                torch.transform.position += host.transform.position+new Vector3(0,mount-.08f,outward*.55f)-renderer.bounds.center;
        }
        else
        {
            g.Box(0,mount+.12f,outward*.7f,.07f,.42f,.07f,0x6b4328);
            g.Flush(host.transform,"Fackel");
        }
        return host;
    }

    GameObject MakeStair(YardGeometry g, SiteKind kind, int[] timber, bool stone)
    {
        int[] treads = stone ? new[] { 0x6a7178,0x737a81,0x61686f,0x7a8188,0x656c73 } : timber;
        int riser = stone ? 0x3f464d : 0x633820;
        int beam = stone ? 0x4a5158 : 0x563922;
        int landing = stone ? 0x6e757c : 0x98633c;
        int rail = stone ? 0x585f66 : 0x563922;
        int railTop = stone ? 0x7a8188 : 0xa06b3d;
        foreach (var run in WoodlandStairs.Flights(kind))
        {
            var delta = run.End-run.Start;
            var step = delta/run.Steps;
            float tread = Vector3.ProjectOnPlane(step,Vector3.up).magnitude;
            for (int i=0; i<run.Steps; i++)
            {
                var p = run.Start+step*(i+.5f);
                g.Place(g.Cube,p+Vector3.up*(step.y*.5f-.04f),new(WoodlandStairs.Width,.08f,tread+.016f),
                    g.Paint(treads[i%treads.Length]),run.Rotation);
                g.Place(g.Cube,p-run.Rotation*Vector3.forward*(tread*.42f),new(1.04f,step.y,.033f),
                    g.Paint(riser),run.Rotation);
            }
            foreach (int side in new[] { -1,1 })
            {
                var offset = run.Rotation*Vector3.right*(side*.47f);
                g.Place(g.Cube,(run.Start+run.End)*.5f+offset-Vector3.up*.12f,new(.11f,.16f,delta.magnitude),
                    g.Paint(beam),Quaternion.LookRotation(delta));
            }
        }
        var pad = WoodlandStairs.Landing(kind);
        g.Place(g.Cube,pad.center,pad.size,g.Paint(landing),Quaternion.identity);
        var stair = g.Flush(root,stone ? "Steintreppe" : "Holztreppe").gameObject;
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
                        g.Box(p.x,p.y+.39f,p.z,.085f,.82f,.085f,rail);
                    }
                    g.Place(g.Cube,(run.Start+run.End)*.5f+offset+Vector3.up*.82f,new(.1f,.09f,delta.magnitude+.1f),
                        g.Paint(railTop),Quaternion.LookRotation(delta));
                }
            }
            var gelander = g.Flush(stair.transform,"Geländer").gameObject;
            gelander.SetActive(false);
        }
        stair.SetActive(false);
        return stair;
    }

    void DressWithPack(YardGeometry g)
    {
        g.LoadSurvivalPack("Construction");
        g.LoadSurvivalPack("Kit");
        g.LoadSurvivalPack("Melee");
        g.LoadSurvivalPack("Stone");
        g.LoadSurvivalPack("WoodBarrel");
        g.LoadSurvivalPack("WoodCrate");
        g.LoadSurvivalPack("WoodWorkbench");
        g.LoadSurvivalPack("Furnace");
        void Hide(GameObject host)
        {
            foreach (var renderer in host.GetComponentsInChildren<MeshRenderer>(true))
                renderer.enabled = false;
        }
        GameObject Mesh(Transform parent, string name, Vector3 position, Vector3 scale, float yaw = 0)
        {
            var part = g.ShowSurvival(parent,"Construction",name);
            if (!part) part = g.ShowSurvival(parent,"Kit",name);
            if (!part) part = g.ShowSurvival(parent,"WoodBarrel",name);
            if (!part) part = g.ShowSurvival(parent,"WoodCrate",name);
            if (!part) part = g.ShowSurvival(parent,"WoodWorkbench",name);
            if (!part) part = g.ShowSurvival(parent,"Furnace",name);
            if (!part) return null;
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(0,yaw,0);
            part.transform.localScale = scale;
            return part;
        }
        void Dress(SiteKind kind, string mesh)
        {
            if (string.IsNullOrEmpty(mesh) || !templates.TryGetValue(kind,out var host)) return;
            if (!Mesh(host.transform,mesh,Vector3.zero,WoodlandBuildCatalog.Get(kind).Scale)) return;
            Hide(host);
            foreach (var renderer in host.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.transform.name == mesh || renderer.transform.parent && renderer.transform.parent.name == mesh)
                    renderer.enabled = true;
        }
        Dress(SiteKind.Fire,"SM_Bonfire_02");
        Dress(SiteKind.Furnace,"SM_Furnace");
        Dress(SiteKind.Chest,"SM_Box_02");
        Dress(SiteKind.Bed,WoodlandBuildCatalog.Get(SiteKind.Bed).Mesh);
        DressStoneWalls(g);
        DressStoneFloor(g);
        DressStoneDecks(g);
        DressStoneStairs(g);
        DressStonePost(g);
        stoneFloorPreview = Object.Instantiate(stoneFloor,root);
        Colorize(stoneFloorPreview,valid);
        stoneFloorPreview.SetActive(false);
        stoneFlagPreview = Object.Instantiate(stoneFlag,root);
        Colorize(stoneFlagPreview,valid);
        stoneFlagPreview.SetActive(false);
        void Remember(BuildPiece piece)
        {
            if (templates.ContainsKey(piece.Kind) || string.IsNullOrEmpty(piece.Mesh)) return;
            var host = new GameObject(piece.Title);
            host.transform.SetParent(root,false);
            Mesh(host.transform,piece.Mesh,Vector3.zero,piece.Scale);
            host.SetActive(false);
            templates.Add(piece.Kind,host);
        }
        foreach (var piece in WoodlandBuildCatalog.Pieces) Remember(piece);
        // Saved worlds can still hold pieces that left the build list.
        foreach (var piece in WoodlandBuildCatalog.Props) Remember(piece);
        templates.Add(SiteKind.RobotWreck,WoodlandPoiCamp.WreckTemplate(root,g));
        DressPalisadeFence(g);
    }

    // One upgraded fence is two former palisade lengths on the same 4 m run.
    void DressPalisadeFence(YardGeometry g)
    {
        var palisade = WoodlandBuildCatalog.Get(SiteKind.WoodFence);
        var host = new GameObject("Palisade");
        host.transform.SetParent(root,false);
        float half = palisade.Footprint.x;
        int shown = 0;
        foreach (int side in new[] { -1,1 })
        {
            var part = g.ShowSurvival(host.transform,"Construction",WoodlandBuildCatalog.FenceUpgradeMesh);
            if (!part) continue;
            part.transform.localPosition = new Vector3(side*half,0,0);
            part.transform.localRotation = Quaternion.identity;
            part.transform.localScale = palisade.Scale;
            shown++;
        }
        if (shown != 2 && templates.TryGetValue(SiteKind.WoodFence,out var fallback))
        {
            Object.Destroy(host);
            host = Object.Instantiate(fallback,root);
            host.name = "Palisade";
        }
        host.SetActive(false);
        palisadeFence = host;
    }

    GameObject MakeWall(YardGeometry g, Shader shader, WallState state, float span, float jambWidth,
        int[] boards, int frame, int post, int seat, int lintel, int sill, string name)
    {
        bool entry = state is WallState.Doorway or WallState.Door;
        bool window = !entry && state != WallState.Solid;
        bool wood = ((boards[0] >> 16) & 255) - (boards[0] & 255) >= 18;
        float boardH = wood ? .208f : .224f;
        float hole = entry ? WoodlandGrid.Door : WoodlandGrid.Window;
        jambWidth = (span-hole)/2;
        // Keep boards, seats and fillers inside the frame. Flush inner faces
        // at ±hole/2 otherwise share a plane with the jamb posts and flicker.
        const float frameInset = .02f;
        float boardJamb = jambWidth-frameInset;
        float boardX = hole/2+frameInset+boardJamb/2;
        float fill = hole-frameInset*2;
        if (wood)
        {
            // Dark boards behind the plank gaps. Door and window holes stay open
            // so the doorway, glass and bars read through the wall.
            const float backH = 2.72f, backY = 1.38f, backZ = .09f;
            float backW = span-.04f;
            if (!entry && !window) g.Box(0,backY,0,backW,backH,backZ,0x3a271c);
            else
            {
                float jamb = (backW-hole)/2-frameInset, jambX = hole/2+frameInset+jamb/2;
                g.Box(-jambX,backY,0,jamb,backH,backZ,0x3a271c);
                g.Box(jambX,backY,0,jamb,backH,backZ,0x3a271c);
                // Door headers sit on the crown so a lowered wall keeps the passage.
                if (!entry) g.Box(0,(2.2f+2.74f)/2,0,fill,2.74f-2.2f,backZ,0x3a271c);
                if (window) g.Box(0,(0.02f+1.04f)/2,0,fill,1.04f-.02f,backZ,0x3a271c);
            }
        }
        for (int i=0; i<12; i++)
        {
            float y = (i+.5f)*.23f;
            int board = boards[(i*3)%boards.Length];
            if ((entry || window && i>=4) && i<10)
            {
                g.Box(-boardX,y,0,boardJamb,boardH,.14f,board);
                g.Box(boardX,y,0,boardJamb,boardH,.14f,board);
            }
            else if (!entry || i<10) g.Box(0,y,0,span,boardH,.14f,board);
        }
        foreach (int sign in new[] { -1,1 })
        {
            if (entry) g.Box((hole/2+.06f)*sign,1.13f,0,.12f,2.26f,.24f,frame);
            else if (window) g.Box((hole/2+.06f)*sign,1.61f,0,.12f,1.3f,.24f,frame);
            else g.Box((span/2-.08f)*sign,1.36f,0,.105f,2.72f,.18f,post);
        }
        if (entry)
            foreach (int sign in new[] { -1,1 })
                g.Box(sign*boardX,.045f,0,boardJamb,.13f,.2f,seat);
        else g.Box(0,.045f,0,span,.13f,.2f,seat);
        if (!entry) g.Box(0,2.715f,0,span,.19f,.26f,seat);
        if (window) g.Box(0,2.29f,0,hole+.28f,.16f,.28f,lintel);
        if (window) g.Box(0,.97f,0,hole+.36f,.15f,.36f,sill);
        if (state == WallState.Bars)
        {
            for (int i=-1; i<=1; i++) g.Box(i*.18f,1.62f,0,.048f,1.18f,.055f,0x34383b);
            foreach (int sign in new[] { -1,1 })
                g.Box(0,1.62f+sign*.34f,0,fill,.06f,.068f,0x484c4d);
        }
        var wall = g.Flush(root,name).gameObject;
        if (entry)
        {
            // Lintel, cap and the boards above the opening close the doorway
            // when the camera squashes the wall to a floor strip.
            if (wood) g.Box(0,(2.2f+2.74f)/2,0,fill,2.74f-2.2f,.09f,0x3a271c);
            for (int i=10; i<12; i++)
                g.Box(0,(i+.5f)*.23f,0,span,boardH,.14f,boards[(i*3)%boards.Length]);
            g.Box(0,2.715f,0,span,.19f,.26f,seat);
            g.Box(0,2.29f,0,hole+.28f,.16f,.28f,lintel);
            g.Flush(wall.transform,"Wandkrone");
        }
        if (state == WallState.Glass)
        {
            var glass = new Material(shader) { color = new Color(.43f,.8f,.96f,.35f) };
            g.Place(g.Cube,new(0,1.62f,0),new(fill,1.17f,.026f),glass,Quaternion.identity);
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
            float leaf = hole-.04f;
            g.Box(0,1.1f,0,leaf,2.18f,.07f,0x3a271c);
            for (int i=0; i<5; i++) g.Box((i-2)*leaf/5,1.1f,0,leaf/5-.02f,2.2f,.1f,i%2==0 ? 0x71432b : 0x805134);
            foreach (int sign in new[] { -1,1 })
            {
                g.Box(0,1.1f+sign*.78f,0,leaf,.12f,.15f,0x412f23);
                g.Box(leaf*.36f,1.1f,sign*.1f,.13f,.18f,.1f,0xe0aa52);
                g.Place(g.Cube,new(0,1.1f,sign*.064f),new(.105f,1.9f,.04f),
                    g.Paint(0x4e3221),Quaternion.Euler(0,0,-38));
            }
            g.Flush(wall.transform,"Türblatt");
        }
        wall.SetActive(false);
        return wall;
    }

    void DressStoneWalls(YardGeometry g)
    {
        foreach (var pair in stoneWalls)
        {
            var state = pair.Key;
            var host = pair.Value;
            string mesh = state == WallState.Solid ? WoodlandBuildCatalog.WallUpgradeMesh :
                state is WallState.Doorway or WallState.Door ? WoodlandBuildCatalog.DoorUpgradeMesh :
                WoodlandBuildCatalog.WindowUpgradeMesh;
            var part = g.ShowSurvival(host.transform,"Stone",mesh);
            if (!part) continue;
            part.transform.localPosition = Vector3.zero;
            part.transform.localRotation = Quaternion.identity;
            part.transform.localScale = Vector3.one;
            foreach (var renderer in host.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.transform == part.transform || renderer.transform.IsChildOf(part.transform)) continue;
                if (KeepStoneInsert(renderer.transform)) continue;
                renderer.enabled = false;
            }
            if (state == WallState.Bars) AddStoneBars(host);
            if (!stonePreviews.TryGetValue(state,out var ghost)) continue;
            Object.Destroy(ghost);
            ghost = Object.Instantiate(host,root);
            Colorize(ghost,valid);
            ghost.SetActive(false);
            stonePreviews[state] = ghost;
        }
    }

    static bool KeepStoneInsert(Transform node)
    {
        for (var current = node; current; current = current.parent)
            if (current.name is "Türblatt" or "Glasscheibe" or "Steingitter") return true;
        return false;
    }

    void AddStoneBars(GameObject host)
    {
        var bars = new GameObject("Steingitter");
        bars.transform.SetParent(host.transform,false);
        var g = new YardGeometry(natureOnly:true);
            for (int i=-1; i<=1; i++) g.Box(i*.18f,1.62f,0,.048f,1.18f,.055f,0x34383b);
            foreach (int sign in new[] { -1,1 })
                g.Box(0,1.62f+sign*.34f,0,WoodlandGrid.Window-.04f,.06f,.068f,0x484c4d);
        g.Flush(bars.transform,"Steingitter");
    }

    void DressStoneDecks(YardGeometry g)
    {
        foreach (var pair in stoneDecks)
            DressStoneOpening(g,pair.Value,pair.Key.opening,pair.Key.dx,pair.Key.dz);
    }

    void DressStoneOpening(YardGeometry g, GameObject host, SiteKind opening, int dx, int dz)
    {
        foreach (var renderer in host.GetComponentsInChildren<MeshRenderer>(true))
            renderer.enabled = false;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var norms = new List<Vector3>();
        var tris = new List<int>();
        int tile = 0;
        var panels = WoodlandStairs.TilePanels(opening,0,dx,dz);
        foreach (var panel in panels)
            AddStoneBox(verts,uvs,norms,tris,new Vector3(panel.center.x,-.11f,panel.center.y),
                new Vector3(panel.width,.04f,panel.height),mortar:true,tile);
        FillStoneAshlar(verts,uvs,norms,tris,panels,ref tile);
        var mesh = new Mesh { name = "Steindecke" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0,uvs);
        mesh.SetNormals(norms);
        mesh.SetTriangles(tris,0);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        var slab = new GameObject("Steinplatten");
        slab.transform.SetParent(host.transform,false);
        slab.AddComponent<MeshFilter>().sharedMesh = mesh;
        slab.AddComponent<MeshRenderer>().sharedMaterial = StonePackMaterial(g);
        host.SetActive(false);
    }

    Material StonePackMaterial(YardGeometry g)
    {
        if (stonePackMat) return stonePackMat;
        stonePackMat = g.StoneFloorPaint();
        return stonePackMat ? stonePackMat : StoneDeckMaterial();
    }

    Material StoneDeckMaterial()
    {
        if (stoneDeckMat) return stoneDeckMat;
        var floorTex = Resources.Load<Texture2D>("Animpic/Survival/StoneFloor");
        var texture = floorTex ?? Resources.Load<Texture2D>("Animpic/Survival/Stone");
        stoneDeckMat = new Material(Resources.Load<Material>("YardSurface"))
        {
            mainTexture = texture,
            color = floorTex ? Color.white : new Color(0.95f, 0.95f, 0.95f, 1f)
        };
        stoneDeckMat.SetTexture("_BaseMap",texture);
        stoneDeckMat.SetColor("_BaseColor", stoneDeckMat.color);
        ApplyBump(stoneDeckMat, Resources.Load<Texture2D>("Animpic/Survival/StoneFloorN") ??
            Resources.Load<Texture2D>("Animpic/Survival/StoneN"), 1.45f);
        return stoneDeckMat;
    }

    static void FillStoneAshlar(List<Vector3> verts, List<Vector2> uvs, List<Vector3> norms, List<int> tris, Rect[] panels, ref int tile)
    {
        float[][] stones =
        {
            new[] { -1.000f,-1.000f,.50f,.40f },
            new[] { -.472f,-1.000f,.392f,.40f },
            new[] { -1.000f,-.572f,.36f,.492f },
            new[] { -.612f,-.572f,.532f,.492f },
            new[] { -.052f,-1.000f,.40f,.892f },
            new[] { .376f,-1.000f,.624f,.42f },
            new[] { .376f,-.552f,.624f,.444f },
            new[] { -1.000f,-.052f,.56f,.46f },
            new[] { -1.000f,.436f,.56f,.564f },
            new[] { -.412f,-.052f,.332f,1.052f },
            new[] { -.052f,-.080f,.48f,.50f },
            new[] { .456f,-.080f,.544f,.36f },
            new[] { .456f,.308f,.544f,.32f },
            new[] { -.052f,.448f,.40f,.552f },
            new[] { .376f,.656f,.624f,.344f }
        };
        float scale = WoodlandGrid.Size/4f;
        foreach (int tx in new[] { -1,1 })
        foreach (int tz in new[] { -1,1 })
        {
            bool turn = (tx > 0) != (tz > 0);
            foreach (var stone in stones)
            {
                float x = stone[0]*scale, z = stone[1]*scale, width = stone[2]*scale, depth = stone[3]*scale;
                if (turn)
                {
                    float nx = -(z+depth), nz = x;
                    x = nx; z = nz;
                    float swap = width; width = depth; depth = swap;
                }
                var paver = Rect.MinMaxRect(tx*scale+x,tz*scale+z,tx*scale+x+width,tz*scale+z+depth);
                foreach (var panel in panels)
                {
                    float x0 = Mathf.Max(paver.xMin,panel.xMin), x1 = Mathf.Min(paver.xMax,panel.xMax);
                    float z0 = Mathf.Max(paver.yMin,panel.yMin), z1 = Mathf.Min(paver.yMax,panel.yMax);
                    if (x1-x0 < .012f || z1-z0 < .012f) continue;
                    AddStoneBox(verts,uvs,norms,tris,new Vector3((x0+x1)*.5f,-.09f,(z0+z1)*.5f),
                        new Vector3(x1-x0,.18f,z1-z0),mortar:false,tile);
                }
                tile++;
            }
        }
    }

    static void AddStoneBox(List<Vector3> verts, List<Vector2> uvs, List<Vector3> norms, List<int> tris,
        Vector3 center, Vector3 size, bool mortar, int tile) =>
        AddStoneBox(verts,uvs,norms,tris,center,Quaternion.identity,size,mortar,tile);

    static void AddStoneBox(List<Vector3> verts, List<Vector2> uvs, List<Vector3> norms, List<int> tris,
        Vector3 center, Quaternion rotation, Vector3 size, bool mortar, int tile)
    {
        var h = size*.5f;
        Vector3[] c =
        {
            center+rotation*new Vector3(-h.x,-h.y,-h.z), center+rotation*new Vector3(h.x,-h.y,-h.z),
            center+rotation*new Vector3(h.x,-h.y,h.z), center+rotation*new Vector3(-h.x,-h.y,h.z),
            center+rotation*new Vector3(-h.x,h.y,-h.z), center+rotation*new Vector3(h.x,h.y,-h.z),
            center+rotation*new Vector3(h.x,h.y,h.z), center+rotation*new Vector3(-h.x,h.y,h.z)
        };
        int[][] faces =
        {
            new[] { 4,5,6,7 }, new[] { 0,3,2,1 }, new[] { 0,1,5,4 },
            new[] { 3,7,6,2 }, new[] { 0,4,7,3 }, new[] { 1,2,6,5 }
        };
        Vector2[][] faceUv =
        {
            new[] { new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1) },
            new[] { new Vector2(0,0), new Vector2(0,1), new Vector2(1,1), new Vector2(1,0) },
            new[] { new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1) },
            new[] { new Vector2(0,0), new Vector2(0,1), new Vector2(1,1), new Vector2(1,0) },
            new[] { new Vector2(0,0), new Vector2(0,1), new Vector2(1,1), new Vector2(1,0) },
            new[] { new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1) }
        };
        Vector3[] outward =
        {
            Vector3.up, Vector3.down, Vector3.back, Vector3.forward, Vector3.left, Vector3.right
        };
        Vector2[] faceSize =
        {
            new(size.x,size.z), new(size.x,size.z), new(size.x,size.y),
            new(size.x,size.y), new(size.z,size.y), new(size.z,size.y)
        };
        for (int f=0; f<6; f++)
        {
            int start = verts.Count;
            var normal = rotation*outward[f];
            bool edge = Mathf.Min(faceSize[f].x,faceSize[f].y) < .18f;
            for (int i=0; i<4; i++)
            {
                verts.Add(c[faces[f][i]]);
                var corner = faceUv[f][i];
                if (edge) corner = new Vector2(Mathf.Lerp(.22f,.78f,corner.x),Mathf.Lerp(.22f,.78f,corner.y));
                uvs.Add(mortar ? new Vector2(.006f,.006f) : StoneTileUv(tile,corner));
                norms.Add(normal);
            }
            tris.Add(start); tris.Add(start+2); tris.Add(start+1);
            tris.Add(start); tris.Add(start+3); tris.Add(start+2);
        }
    }

    static Vector2 StoneTileUv(int tile, Vector2 corner)
    {
        const float atlas = 1024f, pad = 8f, tw = 118f, th = 110f, inset = .012f;
        int col = tile%8, row = (tile/8)%8;
        float u0 = (pad+col*(tw+pad))/atlas;
        float v0 = (pad+row*(th+pad))/atlas;
        float u1 = u0+tw/atlas, v1 = v0+th/atlas;
        return new Vector2(
            Mathf.Lerp(u0+inset,u1-inset,corner.x),
            Mathf.Lerp(v0+inset,v1-inset,corner.y));
    }

    void DressStoneStairs(YardGeometry g)
    {
        foreach (var pair in stoneStairs)
            DressStoneStair(g,pair.Value,pair.Key);
    }

    void DressStoneStair(YardGeometry g, GameObject host, SiteKind kind)
    {
        var rail = host.transform.Find("Geländer");
        foreach (var renderer in host.GetComponentsInChildren<MeshRenderer>(true))
            if (!rail || renderer.transform != rail && !renderer.transform.IsChildOf(rail))
                renderer.enabled = false;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var norms = new List<Vector3>();
        var tris = new List<int>();
        int tile = 0;
        foreach (var run in WoodlandStairs.Flights(kind))
        {
            var delta = run.End-run.Start;
            var step = delta/run.Steps;
            float tread = Vector3.ProjectOnPlane(step,Vector3.up).magnitude;
            var rotation = run.Rotation;
            for (int i=0; i<run.Steps; i++)
            {
                var p = run.Start+step*(i+.5f);
                AddStoneBox(verts,uvs,norms,tris,p+Vector3.up*(step.y*.5f-.04f),
                    rotation,new Vector3(WoodlandStairs.Width,.08f,tread+.016f),false,tile++);
                AddStoneBox(verts,uvs,norms,tris,p-rotation*Vector3.forward*(tread*.42f),
                    rotation,new Vector3(1.04f,step.y,.033f),true,tile);
            }
            foreach (int side in new[] { -1,1 })
            {
                var offset = rotation*Vector3.right*(side*.47f);
                AddStoneBox(verts,uvs,norms,tris,(run.Start+run.End)*.5f+offset-Vector3.up*.12f,
                    Quaternion.LookRotation(delta),new Vector3(.11f,.16f,delta.magnitude),true,tile);
            }
        }
        var pad = WoodlandStairs.Landing(kind);
        AddStoneBox(verts,uvs,norms,tris,pad.center,Quaternion.identity,pad.size,false,tile);
        var mesh = new Mesh { name = "Steinlauf" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0,uvs);
        mesh.SetNormals(norms);
        mesh.SetTriangles(tris,0);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        var flight = new GameObject("Steinlauf");
        flight.transform.SetParent(host.transform,false);
        flight.AddComponent<MeshFilter>().sharedMesh = mesh;
        flight.AddComponent<MeshRenderer>().sharedMaterial = StonePackMaterial(g);
        if (!rail) return;
        foreach (var renderer in rail.GetComponentsInChildren<MeshRenderer>(true))
            renderer.enabled = false;
        verts.Clear(); uvs.Clear(); norms.Clear(); tris.Clear();
        foreach (var run in WoodlandStairs.Flights(kind))
        {
            var delta = run.End-run.Start;
            foreach (int side in new[] { -1,1 })
            {
                var offset = run.Rotation*Vector3.right*(side*.47f);
                for (int i=0; i<=3; i++)
                {
                    var p = run.Start+delta*(i/3f)+offset;
                    AddStoneBox(verts,uvs,norms,tris,p+Vector3.up*.39f,Quaternion.identity,
                        new Vector3(.085f,.82f,.085f),false,tile++);
                }
                AddStoneBox(verts,uvs,norms,tris,(run.Start+run.End)*.5f+offset+Vector3.up*.82f,
                    Quaternion.LookRotation(delta),new Vector3(.1f,.09f,delta.magnitude+.1f),false,tile++);
            }
        }
        var railMesh = new Mesh { name = "Steingeländer" };
        railMesh.SetVertices(verts);
        railMesh.SetUVs(0,uvs);
        railMesh.SetNormals(norms);
        railMesh.SetTriangles(tris,0);
        railMesh.RecalculateBounds();
        railMesh.RecalculateTangents();
        var dressed = new GameObject("Steingeländer");
        dressed.transform.SetParent(rail,false);
        dressed.AddComponent<MeshFilter>().sharedMesh = railMesh;
        dressed.AddComponent<MeshRenderer>().sharedMaterial = StonePackMaterial(g);
    }

    void DressStonePost(YardGeometry g)
    {
        stonePost = new GameObject("Steinpfosten");
        stonePost.transform.SetParent(root,false);
        var part = g.ShowSurvival(stonePost.transform,"Stone",WoodlandBuildCatalog.PillarUpgradeMesh);
        if (!part)
        {
            Object.Destroy(stonePost);
            stonePost = null;
            return;
        }
        part.transform.localPosition = Vector3.zero;
        part.transform.localRotation = Quaternion.identity;
        part.transform.localScale = Vector3.one;
        stonePost.SetActive(false);
    }

    void DressStoneFloor(YardGeometry g)
    {
        var tiles = new List<GameObject>();
        var part = g.ShowSurvival(stoneFloor.transform,"Stone",WoodlandBuildCatalog.FloorUpgradeMesh);
        if (part)
        {
            part.transform.localPosition = Vector3.zero;
            part.transform.localRotation = Quaternion.identity;
            part.transform.localScale = Vector3.one*(WoodlandGrid.Size/2f);
            tiles.Add(part);
        }
        if (tiles.Count == 1)
        {
            float top = float.NegativeInfinity;
            foreach (var tile in tiles)
                foreach (var filter in tile.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = filter.sharedMesh;
                    if (!mesh) continue;
                    var bounds = mesh.bounds;
                    for (int i=0; i<8; i++)
                    {
                        var corner = bounds.center+Vector3.Scale(bounds.extents,new Vector3(
                            (i&1)==0 ? -1 : 1,(i&2)==0 ? -1 : 1,(i&4)==0 ? -1 : 1));
                        top = Mathf.Max(top,stoneFloor.transform.InverseTransformPoint(
                            filter.transform.TransformPoint(corner)).y);
                    }
                }
            if (float.IsFinite(top))
                foreach (var tile in tiles)
                    tile.transform.localPosition += Vector3.down*top;
            foreach (var renderer in stoneFloor.GetComponentsInChildren<MeshRenderer>(true))
                if (!tiles.Exists(tile => renderer.transform == tile.transform || renderer.transform.IsChildOf(tile.transform)))
                    renderer.enabled = false;
            PaintStoneFloor(stoneFloor, g.StoneFloorPaint());
        }
        if (stoneFlag) Object.Destroy(stoneFlag);
        stoneFlag = Object.Instantiate(templates[SiteKind.Flag],root);
        stoneFlag.name = "Steinfahnenfundament";
        // The mast, pennant and footing stones stay; only the timber deck is replaced.
        foreach (Transform child in stoneFlag.transform)
            if (child.name.StartsWith("Holzfundament"))
                child.gameObject.SetActive(false);
        var pad = Object.Instantiate(stoneFloor,stoneFlag.transform,false);
        pad.SetActive(true);
        stoneFlag.SetActive(false);
    }

    static void PaintStoneFloor(GameObject host, Material material)
    {
        if (!host || !material) return;
        foreach (var renderer in host.GetComponentsInChildren<MeshRenderer>(true))
            renderer.sharedMaterial = material;
    }

    static void Colorize(GameObject go, Material[] materials)
    {
        foreach (var renderer in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            var filter = renderer.GetComponent<MeshFilter>();
            int count = filter && filter.sharedMesh ? Mathf.Max(1, filter.sharedMesh.subMeshCount) : 1;
            if (count == 1) renderer.sharedMaterials = materials;
            else
            {
                // Two-pass blueprint mats assume one submesh. Tint every barrel face instead.
                var tint = materials[materials.Length - 1];
                var filled = new Material[count];
                for (int i = 0; i < count; i++) filled[i] = tint;
                renderer.sharedMaterials = filled;
            }
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    static void ShowRail(GameObject stair, bool rail)
    {
        var gelander = stair ? stair.transform.Find("Geländer") : null;
        if (gelander) gelander.gameObject.SetActive(rail);
    }

    (SiteKind opening, int dx, int dz) DeckShape(SiteData deck)
    {
        var opening = deck.Opening == SiteKind.OuterStair ? SiteKind.StraightStair : deck.Opening;
        if (opening == SiteKind.StraightStair && deck.Lane is < -1 or > 1)
            return (SiteKind.None,0,0);
        if (opening == SiteKind.None) return (SiteKind.None,0,0);
        var stair = WoodlandStairs.FindStair(Models(),deck);
        var offset = stair.Id != 0 ? WoodlandStairs.DeckOffset(deck,stair) : Vector2Int.zero;
        return (opening,offset.x,offset.y);
    }

    IEnumerable<WoodlandSites.Site> Models()
    {
        foreach (var model in models.Values)
            yield return new WoodlandSites.Site { Data = model.Data };
    }

    public void Preview(SiteKind kind, Vector3 point, byte rotation, bool allowed, bool rail = false, SiteData plan = default)
    {
        HideLine();
        GameObject next = null;
        if (plan.WalkStair)
            next = WoodlandWalkway.Reverse(plan) ? walkStairRevPreview : walkStairPreview;
        else if (rail && kind == SiteKind.StraightStair) next = railPreview;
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
        if (lineKind != kind)
        {
            foreach (var ghost in line) Object.Destroy(ghost);
            line.Clear();
            lineKind = kind;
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

    Corner AttachPost(Vector3 point, Quaternion rotation, bool stone)
    {
        // Rotated tiles can compute the same endpoint with slightly different
        // rounding. Only weld within 1 cm; distinct grid vertices are 4/3 m apart.
        foreach (var corner in corners)
            if ((corner.Post.position-point).sqrMagnitude < .0001f)
            {
                corner.Users++;
                if (stone) SetPostStone(corner,true);
                return corner;
            }
        var go = Object.Instantiate(stone && stonePost ? stonePost : post,point,rotation,root);
        go.SetActive(true);
        var created = new Corner { Post = go.transform, Users = 1, Stone = stone && stonePost };
        corners.Add(created);
        return created;
    }

    void SetPostStone(Corner corner, bool stone)
    {
        if (corner == null || corner.Stone == stone) return;
        if (stone && !stonePost) return;
        var next = Object.Instantiate(stone ? stonePost : post,corner.Post.position,corner.Post.rotation,root);
        next.SetActive(corner.Post.gameObject.activeSelf);
        next.transform.localScale = corner.Post.localScale;
        Object.Destroy(corner.Post.gameObject);
        corner.Post = next.transform;
        corner.Stone = stone;
    }

    void SyncPost(Corner corner)
    {
        if (corner == null) return;
        bool stone = false;
        foreach (var model in models.Values)
            if (model.Left == corner || model.Right == corner)
                stone |= model.Data.Stone;
        SetPostStone(corner,stone);
    }

    bool FloorBelowStone(SiteData deck)
    {
        foreach (var model in models.Values)
        {
            var floor = model.Data;
            if (floor.Grid != deck.Grid || floor.Cell != deck.Cell || floor.Level+1 != deck.Level)
                continue;
            if (floor.Kind is SiteKind.Flag or SiteKind.Floor) return floor.Stone;
            if (floor.Kind == SiteKind.Deck) return FloorBelowStone(floor);
        }
        return false;
    }

    GameObject DeckTemplate(SiteData deck, SiteKind opening)
    {
        var shape = DeckShape(new SiteData { Opening = opening, Lane = deck.Lane, Grid = deck.Grid, Level = deck.Level, Cell = deck.Cell, Point = deck.Point });
        if (FloorBelowStone(deck) && stoneDecks.TryGetValue(shape,out var stone)) return stone;
        return decks.TryGetValue(shape,out var slab) ? slab : decks[(SiteKind.None,0,0)];
    }

    void RefreshDeckAbove(SiteData floor)
    {
        foreach (var model in models.Values)
        {
            if (model.Data.Kind != SiteKind.Deck) continue;
            if (model.Data.Grid != floor.Grid || model.Data.Cell != floor.Cell || model.Data.Level <= floor.Level)
                continue;
            var opening = model.Cover;
            model.Cover = (SiteKind)255;
            CoverRoof(model,opening);
        }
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
            var left = old.Left;
            var right = old.Right;
            DetachPost(left);
            DetachPost(right);
            if (left != null && left.Users > 0) SyncPost(left);
            if (right != null && right.Users > 0) SyncPost(right);
            if (old.Shadow) Object.Destroy(old.Shadow);
            Object.Destroy(old.Root);
        }
        if (data.Kind == SiteKind.None) return;
        bool upper = data.Kind == SiteKind.Deck;
        var shape = upper ? DeckShape(data) : default;
        var wallSet = data.Stone ? stoneWalls : walls;
        var template = upper ? DeckTemplate(data,shape.opening) : data.Edge ? wallSet[data.Wall] :
            data.Stone && data.Kind == SiteKind.Floor ? stoneFloor :
            data.Stone && data.Kind == SiteKind.Flag ? stoneFlag :
            data.WalkStair ? (data.Stone
                ? (WoodlandWalkway.Reverse(data) ? stoneWalkStairRev : stoneWalkStair)
                : (WoodlandWalkway.Reverse(data) ? walkStairRev : walkStair)) :
            data.Stone && data.Stair && stoneStairs.TryGetValue(data.Kind == SiteKind.OuterStair ? SiteKind.StraightStair : data.Kind,out var stoneStair) ? stoneStair :
            data.Palisade && WoodlandBuildCatalog.Fence(data.Kind) && palisadeFence ? palisadeFence :
            templates[data.Kind == SiteKind.OuterStair ? SiteKind.StraightStair : data.Kind];
        var go = Object.Instantiate(template,root);
        go.transform.SetPositionAndRotation(data.Point,upper ? Quaternion.Euler(0,data.OpeningRotation*45,0) : data.Basis);
        if (!upper) ShowRail(go,!data.WalkStair && data.Kind is SiteKind.StraightStair or SiteKind.OuterStair && data.Room == 0);
        var model = new Model { Root = go, Data = data, Cover = data.Opening, CoverX = shape.dx, CoverZ = shape.dz };
        models.Add(data.Id,model);
        if (data.Complete && data.Planter && cropTemplates.TryGetValue(data.CropSeed,out var crop))
        {
            var plants=Object.Instantiate(crop,go.transform,false);
            plants.transform.localPosition=Vector3.up*.24f;
            plants.transform.localRotation=Quaternion.identity;
            plants.transform.localScale=new Vector3(1,.13f+.87f*Mathf.Clamp01(data.CropProgress),1);
            plants.SetActive(true);
        }
        if (data.Complete && (upper || data.Edge))
        {
            var caster = upper ? deckShadows[shape] :
                data.Wall == WallState.Door && data.Open == 0 ? closedDoorShadow :
                wallShadows[data.Wall switch {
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
            model.Left = AttachPost(data.Point-offset,data.Basis,data.Stone);
            model.Right = AttachPost(data.Point+offset,data.Basis,data.Stone);
            SyncPost(model.Left);
            SyncPost(model.Right);
            if (data.Wall == WallState.Door && data.Open != 0)
            {
                var leaf = go.transform.Find("Türblatt");
                if (leaf) leaf.localPosition = new Vector3(-(WoodlandGrid.Half+.02f),0,.22f);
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
                : data.WallTorch
                ? new Vector3(0,WoodlandSight.WallTorchMount+.36f,WoodlandSight.WallTorchOut*.72f)
                : Vector3.up*(data.Kind == SiteKind.Fire ? .23f : .4f*piece.Scale.y);
            if (lamp) model.Flames.localRotation = Quaternion.Euler(WoodlandSight.LampPitch,0,0);
            if (data.Kind == SiteKind.Fire || data.WallTorch)
                for (int i=0; i<(data.WallTorch ? 4 : 9); i++)
                {
                    var tongue = Display(model.Flames,"Flamme",flame,i%2==0 ? orange : gold);
                    tongue.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                    float spread = data.WallTorch ? .05f : .23f;
                    tongue.transform.localPosition = new Vector3(spread*Mathf.Cos(i*2.4f),0,spread*.8f*Mathf.Sin(i*2.4f));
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
        if (world.Range && data.Kind == SiteKind.WoodCrate)
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
        go.SetActive(true);
        if (data.Stone && data.Kind is SiteKind.Flag or SiteKind.Floor) RefreshDeckAbove(data);
        if (data.Complete && data.Stair && !data.WalkStair) RefreshStairwell(data);
    }

    void RefreshStairwell(SiteData stair)
    {
        foreach (var model in models.Values)
        {
            var deck = model.Data;
            if (deck.Kind != SiteKind.Deck || deck.Grid != stair.Grid || deck.Level != stair.Level+1) continue;
            model.Cover = (SiteKind)255;
            CoverRoof(model,deck.Opening);
        }
    }

    GameObject wallPreview;
    public void PreviewWall(SiteData next)
    {
        models[next.Id].Root.SetActive(false);
        wallPreview = (next.Stone ? stonePreviews : wallPreviews)[next.Wall];
        wallPreview.transform.SetPositionAndRotation(next.Point,next.Basis);
        wallPreview.SetActive(true);
    }

    public void PreviewUpgrade(SiteData next)
    {
        if (next.Edge) { PreviewWall(next); return; }
        models[next.Id].Root.SetActive(false);
        if (WoodlandBuildCatalog.Fence(next.Kind))
        {
            wallPreview = palisadeFencePreview;
            if (!wallPreview) return;
            wallPreview.transform.SetPositionAndRotation(next.Point,next.Basis);
            wallPreview.SetActive(true);
            return;
        }
        if (next.Stair)
        {
            if (next.WalkStair)
            {
                wallPreview = WoodlandWalkway.Reverse(next) ? stoneWalkStairRevPreview : stoneWalkStairPreview;
                if (!wallPreview) return;
                wallPreview.transform.SetPositionAndRotation(next.Point,next.Basis);
                wallPreview.SetActive(true);
                return;
            }
            var kind = next.Kind == SiteKind.OuterStair ? SiteKind.StraightStair : next.Kind;
            bool rail = next.Kind is SiteKind.StraightStair or SiteKind.OuterStair && next.Room == 0;
            wallPreview = rail && stoneRailPreview ? stoneRailPreview :
                stoneStairPreviews.TryGetValue(kind,out var stoneStair) ? stoneStair : null;
            if (!wallPreview) return;
            ShowRail(wallPreview,rail);
            wallPreview.transform.SetPositionAndRotation(next.Point,next.Basis);
            wallPreview.SetActive(true);
            return;
        }
        wallPreview = next.Kind == SiteKind.Flag ? stoneFlagPreview : stoneFloorPreview;
        if (!wallPreview) return;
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
        {
            foreach (var model in models.Values) cutaway.Include(model.Data);
            cutaway.Aim(player,camera);
        }
        foreach (var corner in corners) corner.Visible = corner.FullHeight = false;
        foreach (var model in models.Values)
        {
            var part = model.Data;
            bool hidden = cutaway.Hidden(part) || !editingWalls && cutaway.Occluded(part);
            if (!hidden && part.WallTorch) hidden = WallTorchCut(part,player,camera,editingWalls);
            if (!hidden && part.Kind == SiteKind.Deck)
                CoverRoof(model,cutaway.SolidRoof(part) ? SiteKind.None : part.Opening);
            // Lowered or hidden host walls take the torch mesh with them. The
            // finished flame still lights the room from the same mount.
            bool keepLight = hidden && part.WallTorch && model.Glow;
            if (keepLight)
            {
                ShowWallTorchBody(model,false);
                if (!model.Root.activeSelf) model.Root.SetActive(true);
                PulseGlow(model,part,false);
                continue;
            }
            if (part.WallTorch) ShowWallTorchBody(model,true);
            if (model.Root.activeSelf == hidden) model.Root.SetActive(!hidden);
            if (hidden) continue;
            if (part.Edge && part.Complete)
            {
                model.Left.Visible = model.Right.Visible = true;
                bool cut = !editingWalls && cutaway.LowerWall(part,player,camera);
                model.Root.transform.localScale = cut ? new Vector3(1,.1f,1) : Vector3.one;
                ShowDoorCut(model,cut);
                if (!cut) model.Left.FullHeight = model.Right.FullHeight = true;
            }
            if (model.Border) model.Border.enabled = building;
            if (!model.Flames) continue;
            PulseGlow(model,part,true);
        }
        foreach (var corner in corners)
        {
            if (corner.Post.gameObject.activeSelf != corner.Visible) corner.Post.gameObject.SetActive(corner.Visible);
            corner.Post.localScale = corner.FullHeight ? Vector3.one : new Vector3(1,.1f,1);
        }
    }

    // Squashing a door wall drops the lintel into the opening. Hide the crown
    // and, on stone, the upgrade mesh so the jambs keep a visible passage.
    void ShowDoorCut(Model model, bool cut)
    {
        var part = model.Data;
        if (!part.Doorway) return;
        var crown = model.Root.transform.Find("Wandkrone");
        var skin = model.Root.transform.Find(WoodlandBuildCatalog.DoorUpgradeMesh);
        bool stoneSkin = part.Stone && skin;
        if (crown) crown.gameObject.SetActive(!cut && !stoneSkin);
        var leaf = model.Root.transform.Find("Türblatt");
        // A closed leaf fills the squashed opening. Hide it so the doorway
        // stays readable as a passage; an open leaf stays swung aside.
        if (leaf) leaf.gameObject.SetActive(!cut || part.Open != 0);
        if (!stoneSkin) return;
        foreach (var renderer in model.Root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (KeepStoneInsert(renderer.transform)) continue;
            bool upgrade = renderer.transform == skin || renderer.transform.IsChildOf(skin);
            bool header = crown && (renderer.transform == crown || renderer.transform.IsChildOf(crown));
            renderer.enabled = upgrade ? !cut : cut && !header;
        }
    }

    bool WallTorchCut(SiteData torch, Vector3 player, Vector3 camera, bool editingWalls)
    {
        var sites = new List<WoodlandSites.Site>();
        foreach (var model in models.Values) sites.Add(new WoodlandSites.Site { Data = model.Data });
        if (!WoodlandGrid.HostWall(sites,torch,out var wall)) return false;
        if (cutaway.Hidden(wall) || !editingWalls && cutaway.Occluded(wall)) return true;
        return !editingWalls && cutaway.LowerWall(wall,player,camera);
    }

    void ShowWallTorchBody(Model model, bool visible)
    {
        foreach (var renderer in model.Root.GetComponentsInChildren<Renderer>(true))
            renderer.enabled = visible;
    }

    void PulseGlow(Model model, SiteData part, bool flames)
    {
        if (WoodlandBuildCatalog.Lamp(part.Kind))
        {
            model.Glow.intensity = 12.5f;
            return;
        }
        float time = Time.time*10;
        model.Glow.intensity = 4+.65f*Mathf.Sin(time);
        if (!flames) return;
        float flameScale = part.WallTorch ? .45f : 1f;
        for (int i=0; i<model.Flames.childCount; i++)
        {
            var tongue = model.Flames.GetChild(i);
            tongue.localScale = new Vector3(.16f,.56f+.21f*Mathf.Sin(time+i*2.3f),.16f)*flameScale;
            tongue.localRotation = Quaternion.Euler(0,i*54,12*Mathf.Sin(time*.7f+i));
        }
    }

    void CoverRoof(Model model, SiteKind opening)
    {
        var data = model.Data;
        var cover = DeckShape(new SiteData { Opening = opening, Lane = data.Lane, Grid = data.Grid, Level = data.Level, Cell = data.Cell, Point = data.Point });
        if (model.Cover == opening && model.CoverX == cover.dx && model.CoverZ == cover.dz) return;
        model.Cover = opening;
        model.CoverX = cover.dx;
        model.CoverZ = cover.dz;
        var rotation = Quaternion.Euler(0,data.OpeningRotation*45,0);
        bool visible = model.Root.activeSelf;
        Object.Destroy(model.Root);
        if (model.Shadow) Object.Destroy(model.Shadow);
        model.Root = Object.Instantiate(DeckTemplate(data,opening),root);
        model.Root.transform.SetPositionAndRotation(data.Point,rotation);
        model.Root.SetActive(visible);
        foreach (var renderer in model.Root.GetComponentsInChildren<MeshRenderer>(true))
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        if (!deckShadows.TryGetValue(cover,out var caster)) caster = deckShadows[(SiteKind.None,0,0)];
        model.Shadow = Object.Instantiate(caster,data.Point,rotation,root);
        model.Shadow.SetActive(true);
    }
}
