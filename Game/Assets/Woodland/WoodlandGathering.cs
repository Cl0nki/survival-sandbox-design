using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static WoodlandWire;
using Stopwatch = System.Diagnostics.Stopwatch;

sealed class WoodlandGathering
{
    readonly YardGeometry art = new(natureOnly:true);
    readonly Dictionary<(Item,bool),GameObject> models = new();
    readonly Dictionary<int,GameObject> objects = new();
    readonly Dictionary<int,WoodlandFade> fades = new();
    readonly Dictionary<int,(Item kind, bool wild)> looks = new();
    readonly Dictionary<int,(GameObject model, WoodlandFade fade, Item kind, bool wild)> dormant = new();
    readonly Dictionary<(Item,bool),Stack<(GameObject model, WoodlandFade fade)>> spare = new();
    readonly List<int> fading = new();
    readonly List<int> pending = new();
    readonly HashSet<int> queued = new();
    readonly Transform root = new GameObject("Collectibles").transform;
    public readonly Dictionary<int,ResourceNode> Nodes = new();
    const float Keep = 160f;
    const double FrameBudgetMs = 2;
    const int SpareCap = 48;
    float nextStrike;
    Vector3 firearmDirection;
    bool harvesting;
    public bool Harvesting => harvesting;
    public bool Prompting { get; private set; }
    public YardGeometry Art => art;

    public WoodlandGathering()
    {
        foreach (var pack in new[] { "Kit", "Tools", "Melee", "Food", "Medical", "Weapons" })
            art.LoadSurvivalPack(pack);
        // First mesh copies hitch; keep the common finds ready before the world appears.
        foreach (var kind in new[] { Item.Stone, Item.Branch, Item.Fibre, Item.Berries, Item.Mushrooms })
        {
            Model(kind,true);
            Model(kind,false);
        }
        foreach (var kind in new[] { Item.None, Item.Wood, Item.CookedBerries, Item.CookedMushrooms, Item.Meat, Item.CookedMeat, Item.Torch, Item.Bandage })
            Model(kind,false);
    }

    public void Hit(Item tool, Vector3 point, float distance) =>
        WoodlandAudio.Current?.Hit(tool,point,distance);

    // Build a single reusable model per kind. Dropped berries are fruit, not a new bush.
    GameObject Model(Item kind, bool wild)
    {
        if (models.TryGetValue((kind,wild),out var existing)) return existing;
        var model = new GameObject(kind.ToString());
        model.transform.SetParent(root,false);
        void Shape(Mesh mesh, Vector3 position, Vector3 size, int color, float rotation = 0) =>
            art.Place(mesh,position,size,art.Paint(color),Quaternion.Euler(0,0,rotation));

        bool fruitBush = false;
        if (kind == Item.Berries && wild)
        {
            // Prefer the pack raspberry; its leaf cards already carry the fruit.
            fruitBush = art.HasNatureMesh("Raspberry");
            var bush = art.ShowNature(model.transform,fruitBush ? "Raspberry" : "Bush");
            if (bush)
            {
                var bounds = bush.GetComponentInChildren<MeshRenderer>().bounds;
                float scale = 1.45f / Mathf.Max(bounds.size.x,bounds.size.z);
                bush.transform.localScale = Vector3.one*scale;
                bush.transform.localPosition = -new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;
            }
            else Shape(art.Stone,new(0,0,0),new(.62f,.75f,.62f),0x527231);
        }
        bool juniper = false;
        if (kind == Item.Fibre && art.HasNatureMesh("Juniper"))
        {
            // Low needle shrub. It belongs in the spruce woods and stays distinct from grass, ferns and raspberry.
            var plant = art.ShowNature(model.transform,"Juniper");
            if (plant)
            {
                juniper = true;
                var bounds = plant.GetComponentInChildren<MeshRenderer>().bounds;
                float scale = (wild ? 1.45f : .46f) / Mathf.Max(.001f,Mathf.Max(bounds.size.x,bounds.size.z));
                plant.transform.localScale = Vector3.one*scale;
                plant.transform.localPosition = -new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;
                var tint = new Color(.8f,.86f,.72f,1);
                var block = new MaterialPropertyBlock();
                foreach (var part in plant.GetComponentsInChildren<MeshRenderer>())
                {
                    part.GetPropertyBlock(block);
                    block.SetColor("_BaseColor",tint);
                    block.SetColor("_Color",tint);
                    part.SetPropertyBlock(block);
                }
            }
        }
        bool wildCaps = false;
        if (kind == Item.Mushrooms && wild && art.HasNatureMesh("Mushroom"))
        {
            wildCaps = true;
            void Cap(float x, float z, float yaw, float width)
            {
                var cap = art.ShowNature(model.transform,"Mushroom");
                if (!cap) return;
                cap.transform.localRotation = Quaternion.Euler(0,yaw,0);
                var bounds = cap.GetComponentInChildren<MeshRenderer>().bounds;
                float scale = width / Mathf.Max(.001f,Mathf.Max(bounds.size.x,bounds.size.z));
                cap.transform.localScale = Vector3.one*scale;
                cap.transform.localPosition = new Vector3(x,0,z)
                    - new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;
            }
            // Nature-pack boletus, grouped so a harvest patch reads apart from ferns.
            Cap(0,0,18,.46f);
            Cap(.17f,.10f,142,.33f);
            Cap(-.15f,.08f,248,.29f);
        }
        bool wildStone = false;
        if (kind == Item.Stone)
        {
            // Same medium rocks as the former forest scatter. Dropped Stein stays a little smaller.
            string mesh = art.HasNatureMesh("RockMedium") ? "RockMedium"
                : art.HasNatureMesh("RockSmallB") ? "RockSmallB" : null;
            var stone = mesh == null ? null : art.ShowNature(model.transform,mesh);
            if (stone)
            {
                wildStone = true;
                const float rock = WoodlandWorld.RockScale;
                float size = (wild ? .43f+.5f*.46f : .38f+.5f*.30f)*rock;
                stone.transform.localScale = Vector3.one*size;
                var bounds = stone.GetComponentInChildren<MeshRenderer>().bounds;
                // Match the former habitat sink so the pickup keeps the prop silhouette.
                stone.transform.localPosition = new Vector3(0,.004f-.13f*rock-bounds.min.y,0);
            }
        }
        bool wildBranch = false;
        if (kind == Item.Branch)
        {
            // Pack limb with a broken butt and forks; thin scatter twigs stay decoration.
            string mesh = art.HasNatureMesh("Limb") ? "Limb"
                : art.HasNatureMesh("Branch") ? "Branch" : null;
            var limb = mesh == null ? null : art.ShowNature(model.transform,mesh);
            if (limb)
            {
                wildBranch = true;
                var bounds = limb.GetComponentInChildren<MeshRenderer>().bounds;
                float longest = Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
                float scale = 1.48f/Mathf.Max(.001f,longest);
                limb.transform.localScale = Vector3.one*scale;
                limb.transform.localPosition = -new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale
                    + Vector3.down*.02f;
            }
        }
        if (Dress(model.transform,kind,wild))
        {
            model.SetActive(false);
            models.Add((kind,wild),model);
            return model;
        }
        switch (kind)
        {
            case Item.None: // Loot satchel: canvas, leather straps and brass fasteners.
                art.Box(0,.24f,0,.65f,.46f,.40f,0x896238);
                art.Box(0,.43f,0,.69f,.14f,.44f,0xba9057);
                art.Box(0,.54f,0,.23f,.08f,.09f,0x553823);
                foreach (float x in new[] { -.2f,.2f })
                {
                    art.Box(x,.27f,0,.07f,.49f,.46f,0x513421);
                    art.Box(x,.34f,0,.09f,.08f,.48f,0xe8b451);
                }
                break;
            case Item.Stone:
                if (wildStone) break;
                Shape(art.Stone,new(0,.04f,0),new(.32f,.29f,.26f),0x7b736d);
                Shape(art.Stone,new(.24f,.02f,.11f),new(.14f,.14f,.11f),0x928b80);
                break;
            case Item.Fibre:
                if (juniper) break;
                Shape(art.Stone,Vector3.zero,new(wild ? .9f : .32f,wild ? .7f : .26f,wild ? .9f : .32f),0x3d5234);
                break;
            case Item.Mushrooms:
            case Item.CookedMushrooms:
                if (wildCaps) break;
                Shape(art.Stone,new(0,.07f,0),new(.16f,.14f,.16f),kind==Item.Mushrooms ? 0xc4b08a : 0x6a3a22);
                Shape(art.Crown,new(0,.16f,0),new(.22f,.12f,.22f),kind==Item.Mushrooms ? 0x8a4a28 : 0x4a2818);
                break;
            case Item.Berries:
                if (fruitBush) break;
                for (int i=0; i<(wild ? 11 : 4); i++)
                {
                    float a = i*2.4f;
                    float radius = wild ? .44f-i%3*.08f : .11f;
                    var p = new Vector3(Mathf.Cos(a)*radius,wild ? .47f+i%3*.13f : .11f,Mathf.Sin(a)*radius);
                    Shape(art.Stone,p,new(.10f,.16f,.10f),0xc22532);
                    Shape(art.Stone,p+new Vector3(.1f,.04f,0),new(.081f,.14f,.081f),0xe94538);
                }
                break;
            case Item.StoneTool:
                Shape(art.Stone,new(0,.09f,0),new(.49f,.24f,.21f),0x89909a);
                for (int i=0; i<3; i++) art.Box(-.15f+i*.045f,.09f,0,.031f,.19f,.22f,0xb88249);
                break;
            case Item.Handle:
                art.Box(0,.09f,0,.88f,.092f,.092f,0xd3a166);
                for (int i=0; i<4; i++) art.Box(-.34f+i*.05f,.09f,0,.034f,.11f,.11f,0x604127);
                break;
            case Item.Meat:
            case Item.CookedMeat:
                Shape(art.Stone,new(0,.08f,0),new(.34f,.16f,.22f),kind==Item.Meat ? 0x8a3030 : 0x6a3a22);
                Shape(art.Stone,new(.12f,.1f,.04f),new(.16f,.1f,.14f),kind==Item.Meat ? 0xb84840 : 0x8a4a28);
                break;
            case Item.Torch:
            case Item.WallTorch:
                art.Box(0,.28f,0,.08f,.56f,.08f,0x6b4328);
                art.Box(0,.58f,0,.12f,.16f,.12f,0x3d2a1c);
                Shape(art.Crown,new(0,.68f,0),new(.11f,.22f,.11f),0xff9a3a);
                Shape(art.Crown,new(.03f,.78f,0),new(.07f,.16f,.07f),0xffd27a);
                break;
            case Item.Branch:
                if (wildBranch) break;
                // Weathered fir-biome wood, matching stumps and fallen branches.
                art.Box(0,.16f,0,1.14f,.13f,.12f,0x5c4a3c,18);
                art.Box(.18f,.15f,.14f,.5f,.10f,.09f,0x534338,-39);
                art.Box(-.52f,.16f,.17f,.055f,.135f,.125f,0x8a735c,18);
                break;
            case Item.Wood:
                for (int i=-1; i<=1; i++) art.Box(0,.15f,.19f*i,.83f,.18f,.18f,0x996740,0);
                break;
            case Item.Charcoal:
                Shape(art.Stone,new(0,.05f,0),new(.28f,.22f,.24f),0x2a2c2e);
                Shape(art.Stone,new(.16f,.03f,.08f),new(.16f,.14f,.15f),0x3a3d40);
                Shape(art.Stone,new(-.14f,.02f,-.06f),new(.14f,.12f,.13f),0x1c1e20);
                break;
            case Item.Laser:
                art.Box(0,.045f,0,.065f,.07f,.145f,0x353c43);
                art.Box(0,.015f,0,.084f,.028f,.09f,0x687078);
                art.Box(0,.046f,.075f,.037f,.037f,.012f,0xe83229);
                break;
            case Item.Planter:
                art.Box(0,.10f,0,.60f,.18f,.42f,0x785034);
                art.Box(0,.19f,0,.51f,.025f,.33f,0x503720);
                foreach(int side in new[] {-1,1})
                {
                    art.Box(0,.18f,side*.195f,.62f,.12f,.05f,0xa87549);
                    art.Box(side*.28f,.18f,0,.05f,.12f,.40f,0x98633c);
                }
                break;
            case Item.Fertilizer:
                Shape(art.Stone,new(0,.11f,0),new(.25f,.22f,.33f),0xb9a57a);
                art.Box(0,.22f,0,.13f,.06f,.11f,0x766140);
                break;
            case Item.BerrySeed:
            case Item.CornSeed:
            case Item.CoffeeSeed:
            case Item.CoffeeBean:
                for(int i=0;i<5;i++)
                    Shape(art.Stone,new(.065f*Mathf.Cos(i*2.4f),.035f,.09f*Mathf.Sin(i*2.4f)),new(.05f,.06f,.08f),
                        kind==Item.CornSeed ? 0xe7bd59 : kind==Item.BerrySeed ? 0x9d845a : kind==Item.CoffeeSeed ? 0x8caa72 : 0x6b402d);
                break;
            case Item.Corn:
                art.Drum(0,.045f,0,.12f,.25f,0xe6be51);
                Shape(art.Crown,new(0,.04f,0),new(.18f,.065f,.27f),0x6a8b41);
                break;
            case Item.Axe:
            case Item.Pick:
                art.Box(0,.13f,0,1,.09f,.09f,0x825631);
                art.Box(.37f,.13f,0,kind==Item.Axe ? .23f : .12f,.18f,kind==Item.Axe ? .35f : .66f,0x817e77);
                break;
            case Item.Bow:
                art.Box(0,.42f,0,.07f,.86f,.07f,0x8a5a34);
                art.Box(-.11f,.62f,0,.06f,.42f,.05f,0x7a4e2c,22);
                art.Box(.11f,.62f,0,.06f,.42f,.05f,0x7a4e2c,-22);
                art.Box(-.11f,.22f,0,.06f,.42f,.05f,0x7a4e2c,-22);
                art.Box(.11f,.22f,0,.06f,.42f,.05f,0x7a4e2c,22);
                art.Box(0,.42f,.04f,.015f,.78f,.015f,0xd8c8a8);
                break;
            case Item.Spear:
                art.Box(0,.55f,0,.07f,1.1f,.07f,0x8a5a34);
                art.Box(0,1.12f,0,.08f,.22f,.16f,0x89909a);
                break;
            case Item.Arrow:
                art.Box(0,.08f,0,.04f,.04f,.72f,0x8a5a34);
                art.Box(0,.08f,.38f,.05f,.05f,.1f,0x89909a);
                art.Box(0,.08f,-.34f,.08f,.02f,.1f,0xd8c8a8);
                break;
            case Item.Pistol:
                art.Box(0,.08f,0,.08f,.12f,.28f,0x3a3d42);
                art.Box(0,.02f,-.08f,.06f,.14f,.08f,0x5c3a22);
                break;
            case Item.Rifle:
                art.Box(0,.08f,.08f,.07f,.1f,.72f,0x3a3d42);
                art.Box(0,.04f,-.22f,.06f,.16f,.18f,0x5c3a22);
                art.Box(0,.12f,.28f,.04f,.04f,.28f,0x2a2d32);
                break;
            case Item.Bullet:
            case Item.RifleRound:
                art.Box(0,.04f,0,.04f,.04f,.1f,0xc4a05a);
                break;
        }
        art.Flush(model.transform,kind.ToString());
        model.SetActive(false);
        models.Add((kind,wild),model);
        return model;
    }

    GameObject Spawn(Item kind, bool wild, Transform parent)
    {
        var go = Object.Instantiate(Model(kind,wild),parent,false);
        go.SetActive(true);
        return go;
    }

    bool Dress(Transform parent, Item kind, bool wild)
    {
        GameObject Show(string pack, string mesh)
        {
            var go = art.ShowSurvival(parent,pack,mesh);
            return go;
        }
        GameObject held = kind switch
        {
            Item.Axe => Show("Tools","SM_Axe") ?? Show("Melee","SM_Axe") ?? Show("Kit","Axe"),
            Item.Pick => Show("Melee","SM_Stone_Pickaxe"),
            Item.StoneTool => Show("Melee","SM_Stone_Hammer_01") ?? Show("Kit","Claw_Hammer"),
            Item.Torch or Item.WallTorch => Show("Melee","SM_Torch"),
            Item.Bow => Show("Kit","Bow"),
            Item.Spear => Show("Kit","SM_Primitive_Spear") ?? Show("Kit","SM_Spear"),
            Item.Arrow => Show("Kit","Arrow"),
            Item.Pistol => Show("Weapons","SM_Hunting_Pistol"),
            Item.Bullet => Show("Weapons","SM_Bullet_9_ONE"),
            Item.Rifle => Show("Weapons","SM_Hunting_Sniper_Rifle"),
            Item.RifleRound => Show("Weapons","SM_Bullet_7_62_54_FMG_ONE") ?? Show("Weapons","SM_Bullet_9_ONE"),
            Item.Meat or Item.CookedMeat => Show("Kit","Meat_01") ?? Show("Food","SM_Canned_Meat"),
            Item.Mushrooms or Item.CookedMushrooms when !wild => Show("Food","SM_Boletus_Raw"),
            Item.Bandage => Show("Medical","SM_Bandage") ?? Show("Kit","Bandage"),
            _ => WoodlandArms.Mesh(kind) is string mesh ? Show("Weapons",mesh) : null
        };
        if (!held) return false;
        float length = kind switch
        {
            Item.Spear => 1.55f,
            Item.Bow => .95f,
            Item.Axe or Item.Pick or Item.StoneTool or Item.Torch or Item.WallTorch => .82f,
            Item.Arrow => .78f,
            Item.Pistol => WoodlandArms.Held(Item.Pistol),
            Item.Rifle => WoodlandArms.Held(Item.Rifle),
            Item.Bullet or Item.RifleRound => .09f,
            _ when WoodlandArms.MagItem(kind) => WoodlandArms.Held(kind),
            _ when WoodlandArms.Known(kind) => WoodlandArms.Held(kind),
            _ when WoodlandArms.Stack(kind) > 0 => .09f,
            Item.Meat or Item.CookedMeat => .34f,
            Item.Mushrooms or Item.CookedMushrooms => .28f,
            Item.Bandage => .18f,
            Item.Handle => .7f,
            _ => .4f
        };
        Fit(held,length);
        if (WoodlandArms.Sight(kind) is string sight)
        {
            var scope = Show("Weapons",sight);
            if (scope)
            {
                scope.transform.SetParent(held.transform,false);
                Seat(held,scope);
            }
        }
        if (kind is Item.Meat or Item.CookedMeat)
            held.transform.localRotation = Quaternion.Euler(0,wild ? 20 : 0,0);
        if (kind == Item.CookedMushrooms)
        {
            var tint = new Color(.62f,.42f,.28f,1);
            var block = new MaterialPropertyBlock();
            foreach (var part in held.GetComponentsInChildren<MeshRenderer>())
            {
                part.GetPropertyBlock(block);
                block.SetColor("_BaseColor",tint);
                block.SetColor("_Color",tint);
                part.SetPropertyBlock(block);
            }
        }
        return true;
    }

    public static void FitLength(GameObject go, float length)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        var bounds = renderers[0].bounds;
        for (int i=1; i<renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        float longest = Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
        go.transform.localScale *= length/Mathf.Max(.001f,longest);
    }

    public static void Fit(GameObject go, float length)
    {
        FitLength(go,length);
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        var bounds = renderers[0].bounds;
        for (int i=1; i<renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        go.transform.position += Vector3.up*(go.transform.parent ? go.transform.parent.position.y-bounds.min.y : -bounds.min.y);
        if (!go.transform.parent) return;
        var local = go.transform.localPosition;
        local.x = local.z = 0;
        go.transform.localPosition = local;
    }

    public Vector3 FirearmDirection
    {
        get
        {
            if (firearmDirection == Vector3.zero)
                firearmDirection = WoodlandFirearmPose.ReferenceDirection(Model(Item.Rifle,false));
            return firearmDirection;
        }
    }

    public GameObject Equip(Item kind, Transform hand, Transform figure)
    {
        if (kind == Item.None) return null;
        // A firearm is fitted once in its neutral model space. The animated
        // hands are then moved to the grips, instead of rotating a gun with
        // the arbitrary axes of the moving wrist.
        if (WoodlandArms.Firearm(kind) || WoodlandToolSwing.IsTool(kind)) return Spawn(kind,false,figure);
        if (kind == Item.Bow)
        {
            var bow = Spawn(kind,false,figure);
            var arrow = Spawn(Item.Arrow,false,bow.transform);
            arrow.name = "Nocked";
            arrow.SetActive(false);
            return bow;
        }
        var go = Spawn(kind,false,hand);
        float length = kind is Item.Branch or Item.Handle or Item.StoneTool or Item.Torch or Item.WallTorch or Item.Spear ? .72f
            : WoodlandArms.Known(kind) || WoodlandArms.MagItem(kind) ? WoodlandArms.Held(kind) : .32f;
        var held = go.transform.childCount > 0 ? go.transform.GetChild(0).gameObject : go;
        Fit(held,length);
        go.transform.localScale *= 1/Mathf.Max(.001f,Mathf.Abs(hand.lossyScale.x));
        go.transform.localRotation = Hold(kind);
        go.transform.localPosition = Vector3.zero;
        return go;
    }

    static Quaternion Hold(Item kind) => kind switch
    {
        Item.Spear => Quaternion.Euler(8,0,82),
        _ when WoodlandArms.Melee(kind) || WoodlandArms.Thrown(kind) => Quaternion.Euler(0,0,70),
        Item.Torch or Item.WallTorch => Quaternion.Euler(0,0,70),
        _ => Quaternion.Euler(0,0,65)
    };

    public void Accept(ResourceNode node)
    {
        Nodes.TryGetValue(node.Id,out var previous);
        if (node.Yield.Count == 0 && node.Loot == 0)
        {
            WoodlandAudio.Current?.HearNode(previous,node);
            Nodes.Remove(node.Id);
            return;
        }
        Nodes[node.Id] = node;
        if (node.Tool != Item.None) return; // Already present in the shared tree/rock batches.
        if (objects.ContainsKey(node.Id)) return;
        // Returning finds keep their mesh. Fresh copies wait for the frame budget.
        if (dormant.Remove(node.Id,out var kept))
        {
            Show(node,kept.model,kept.fade);
            return;
        }
        if (queued.Add(node.Id)) pending.Add(node.Id);
    }

    static bool Wild(ResourceNode node) => node.Dropped == 0 && node.Loot == 0;

    void Show(ResourceNode node, GameObject model, WoodlandFade fade)
    {
        model.transform.SetParent(root,false);
        model.transform.localScale = Vector3.one;
        if (WoodlandRange.TryHang(node.Position,node.Yield.Kind,out bool vertical,out float hangYaw))
        {
            if (WoodlandArms.Grenade(node.Yield.Kind)) model.transform.localScale *= .5f;
            Hang(model,node.Position,vertical,hangYaw);
        }
        else
        {
            float yaw = WoodlandArms.Known(node.Yield.Kind) ? 90f : node.Id*137.5f;
            model.transform.SetPositionAndRotation(node.Position,Quaternion.Euler(0,yaw,0));
        }
        model.SetActive(true);
        fade.Set(0);
        objects[node.Id] = model;
        fades[node.Id] = fade;
        looks[node.Id] = (node.Yield.Kind,Wild(node));
    }

    void SpawnFind(ResourceNode node)
    {
        bool wild = Wild(node);
        GameObject model;
        WoodlandFade fade;
        if (spare.TryGetValue((node.Yield.Kind,wild),out var pool) && pool.Count > 0)
        {
            (model,fade) = pool.Pop();
        }
        else
        {
            model = Spawn(node.Yield.Kind,wild,root);
            fade = new WoodlandFade(model);
        }
        Show(node,model,fade);
    }

    void Pump(Vector3 player)
    {
        if (pending.Count == 0) return;
        pending.Sort((a,b) =>
        {
            float da = Nodes.TryGetValue(a,out var left) ? (left.Position-player).sqrMagnitude : float.MaxValue;
            float db = Nodes.TryGetValue(b,out var right) ? (right.Position-player).sqrMagnitude : float.MaxValue;
            return da.CompareTo(db);
        });
        var clock = Stopwatch.StartNew();
        int spawned = 0;
        for (int i=0; i<pending.Count;)
        {
            int id = pending[i];
            if (!Nodes.TryGetValue(id,out var node) || node.Tool != Item.None || objects.ContainsKey(id))
            {
                queued.Remove(id);
                pending.RemoveAt(i);
                continue;
            }
            if (dormant.Remove(id,out var kept))
            {
                queued.Remove(id);
                pending.RemoveAt(i);
                Show(node,kept.model,kept.fade);
                continue;
            }
            if (spawned > 0 && clock.Elapsed.TotalMilliseconds >= FrameBudgetMs) break;
            queued.Remove(id);
            pending.RemoveAt(i);
            SpawnFind(node);
            spawned++;
        }
    }

    void Stash(int id)
    {
        var model = objects[id];
        var fade = fades[id];
        objects.Remove(id);
        fades.Remove(id);
        looks.TryGetValue(id,out var look);
        looks.Remove(id);
        if (!model) return;
        model.SetActive(false);
        dormant[id] = (model,fade,look.kind,look.wild);
    }

    void Evict(Vector3 player)
    {
        if (dormant.Count == 0) return;
        fading.Clear();
        float keepSq = Keep*Keep;
        foreach (var pair in dormant)
        {
            var model = pair.Value.model;
            if (!model || (model.transform.position-player).sqrMagnitude > keepSq)
                fading.Add(pair.Key);
        }
        var clock = Stopwatch.StartNew();
        int moved = 0;
        foreach (int id in fading)
        {
            if (moved > 0 && clock.Elapsed.TotalMilliseconds >= FrameBudgetMs) break;
            var kept = dormant[id];
            dormant.Remove(id);
            Recycle(kept.model,kept.fade,kept.kind,kept.wild);
            moved++;
        }
    }

    void Recycle(GameObject model, WoodlandFade fade, Item kind, bool wild)
    {
        if (!model) return;
        model.SetActive(false);
        model.transform.localScale = Vector3.one;
        var key = (kind,wild);
        if (!spare.TryGetValue(key,out var pool))
            spare[key] = pool = new Stack<(GameObject,WoodlandFade)>();
        if (pool.Count < SpareCap) pool.Push((model,fade));
        else Object.Destroy(model);
    }

    static void Seat(GameObject gun, GameObject part)
    {
        part.transform.localPosition = Vector3.zero;
        part.transform.localRotation = Quaternion.identity;
        part.transform.localScale = Vector3.one;
        var gunBounds = BodyBounds(gun);
        var partBounds = BodyBounds(part);
        if (gunBounds.size == Vector3.zero || partBounds.size == Vector3.zero) return;
        int gunLong = Longest(gunBounds.size), gunThick = Shortest(gunBounds.size);
        int gunHigh = 3-gunLong-gunThick;
        part.transform.localRotation = Quaternion.FromToRotation(Axis(Longest(partBounds.size)),Axis(gunLong));
        partBounds = BodyBounds(part);
        gunBounds = BodyBounds(gun);
        var seat = gunBounds.center+Axis(gunHigh)*(gunBounds.extents[gunHigh]*.72f);
        part.transform.position += seat-partBounds.center;
    }

    static void Hang(GameObject model, Vector3 hook, bool vertical, float yaw)
    {
        var gun = model.transform.childCount > 0 ? model.transform.GetChild(0).gameObject : model;
        model.transform.SetPositionAndRotation(hook,Quaternion.identity);
        var bounds = BodyBounds(gun);
        if (bounds.size == Vector3.zero) return;
        int length = Longest(bounds.size), thick = Shortest(bounds.size), high = 3-length-thick;
        Vector3 len = Axis(length)*MuzzleSign(gun,length);
        Vector3 up = Axis(high);
        Vector3 side = Vector3.Cross(len,up);
        if (side.sqrMagnitude < 1e-6f) side = Axis(thick);
        side.Normalize();
        up = Vector3.Cross(side,len).normalized;
        Quaternion wall = Quaternion.Euler(0,yaw,0);
        Vector3 wantLen = vertical ? Vector3.up : wall*Vector3.right;
        Vector3 wantUp = vertical ? wall*Vector3.right : Vector3.up;
        Vector3 wantSide = wall*Vector3.forward;
        if (Vector3.Dot(Vector3.Cross(wantLen,wantUp),wantSide) < 0) wantSide = -wantSide;
        model.transform.rotation = Align(side,up,wantSide,wantUp);
        bounds = BodyBounds(gun);
        model.transform.position += hook-bounds.center;
    }

    static Quaternion Align(Vector3 fromForward, Vector3 fromUp, Vector3 toForward, Vector3 toUp) =>
        Quaternion.LookRotation(toForward,toUp)*Quaternion.Inverse(Quaternion.LookRotation(fromForward,fromUp));

    static Vector3 Axis(int axis) => axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward;

    static int Longest(Vector3 size) => size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;

    static int Shortest(Vector3 size) => size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;

    static float MuzzleSign(GameObject body, int axis)
    {
        var mesh = body.transform.Find("Mesh");
        var filter = mesh ? mesh.GetComponent<MeshFilter>() : body.GetComponentInChildren<MeshFilter>();
        if (!filter || !filter.sharedMesh || !filter.sharedMesh.isReadable) return -1;
        var verts = filter.sharedMesh.vertices;
        if (verts.Length == 0) return -1;
        float lo = float.MaxValue, hi = float.MinValue;
        for (int i=0; i<verts.Length; i++)
        {
            float v = verts[i][axis];
            if (v < lo) lo = v;
            if (v > hi) hi = v;
        }
        float span = Mathf.Max(hi-lo,.001f);
        float Radius(bool positive)
        {
            Vector3 sum = Vector3.zero;
            int n = 0;
            for (int i=0; i<verts.Length; i++)
            {
                float v = verts[i][axis];
                if (positive ? hi-v > span*.12f : v-lo > span*.12f) continue;
                sum += verts[i];
                n++;
            }
            if (n == 0) return 0;
            Vector3 center = sum/n;
            float radius = 0;
            for (int i=0; i<verts.Length; i++)
            {
                float v = verts[i][axis];
                if (positive ? hi-v > span*.12f : v-lo > span*.12f) continue;
                radius += (verts[i]-center).magnitude;
            }
            return radius/n;
        }
        return Radius(true) < Radius(false) ? 1 : -1;
    }

    static Bounds BodyBounds(GameObject body)
    {
        var mesh = body.transform.Find("Mesh");
        var renderer = mesh ? mesh.GetComponent<Renderer>() : body.GetComponent<Renderer>();
        if (!renderer) renderer = body.GetComponentInChildren<Renderer>();
        return renderer ? renderer.bounds : new Bounds(body.transform.position,Vector3.zero);
    }

    public void Animate(Vector3 player)
    {
        Pump(player);
        fading.Clear();
        foreach (var pair in objects) fading.Add(pair.Key);
        foreach (int id in fading)
        {
            bool visible = Nodes.ContainsKey(id);
            if (!fades.TryGetValue(id, out var fade))
            {
                if (visible) continue;
                if (objects.TryGetValue(id,out var orphan) && orphan) Object.Destroy(orphan);
                objects.Remove(id);
                continue;
            }
            fade.Set(WoodlandSight.Fade(fade.Alpha,visible,Time.deltaTime));
            if (visible || fade.Alpha > 0) continue;
            Stash(id);
        }
        Evict(player);
    }

    public void Suspend(WoodlandBagUI ui, bool clearPrompt = true)
    {
        harvesting = false;
        Prompting = false;
        if (clearPrompt && ui.State.Slots.Length > 0) ui.Target(default,default);
    }

    public void Update(WoodlandBagUI ui, Camera camera, Vector3 player, bool interactive)
    {
        Prompting = false;
        if (ui.Open || ui.Hud.Dead || ui.State.Slots.Length == 0)
        {
            harvesting = false;
            return;
        }
        Item equipped = ui.State.Slots[ui.State.Selected].Kind;
        ResourceNode target = default;
        Vector3 screen = default;
        float best = float.MaxValue;
        Vector2 mouse = Mouse.current?.position.ReadValue() ?? Vector2.zero;
        foreach (var node in Nodes.Values)
        {
            if (node.Tool != Item.None) continue;
            float distance = (node.Position-player).sqrMagnitude;
            if (distance > ResourceNode.Reach*ResourceNode.Reach) continue;
            float height = node.Yield.Kind == Item.Berries ? .7f : node.Yield.Kind == Item.Fibre ? .42f :
                node.Yield.Kind == Item.Mushrooms ? .28f : .35f;
            if (!WoodlandStructures.Clear(player,node.Position+Vector3.up*height)) continue;
            var point = camera.WorldToScreenPoint(node.Position+Vector3.up*height);
            if (point.z <= 0) continue;
            float pixels = Vector2.Distance(mouse,point);
            float score = pixels < 48 ? pixels-50 : distance+(node.Tool == Item.None ? 7 : 0);
            if (score >= best) continue;
            best = score;
            target = node;
            screen = point;
        }
        ui.Target(target,screen);
        Prompting = target.Id != 0;
        if (!interactive || !Application.isFocused || ui.Overlay.BlocksPointer || !WoodlandBinds.Held(WoodlandAction.Fire)) harvesting = false;
        else if (WoodlandBinds.Pressed(WoodlandAction.Fire)) harvesting = true;
        if (target.Id != 0 && interactive && Application.isFocused &&
            WoodlandBinds.Pressed(WoodlandAction.Interact))
            ui.Request(BagAction.Take,target.Id);
        if (equipped == Item.Bow || WoodlandArms.Firearm(equipped) || WoodlandArms.Thrown(equipped) ||
            WoodlandArms.Mine(equipped) || !harvesting || Time.unscaledTime < nextStrike) return;
        nextStrike = Time.unscaledTime+WoodlandMelee.Interval(equipped)+.05f;
        ui.Request(BagAction.Swing);
    }
}
