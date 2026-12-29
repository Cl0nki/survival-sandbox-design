using System.Collections.Generic;
using UnityEngine;

// Local gunplay yard: three firing lanes with plates. Same camera and weapons as the woodland.
// Pegboards stand in one row; each board holds two or three pieces. Ammo crates stand in two rows on the left.
public sealed class WoodlandRange
{
    public static readonly Vector3 Origin = Vector3.zero;
    public readonly WoodlandTargets Targets = new();
    public readonly List<(Vector3 Point, Item Kind, int Count)> Slots = new();
    public readonly List<(Vector3 Point, byte Rotation, string Mesh, Item[] Ammo)> Crates = new();
    readonly List<(Vector3 Point, Item Kind, bool Vertical, float Yaw)> hangs = new();
    readonly Transform root;
    readonly bool visuals;
    readonly float ground;
    readonly YardGeometry art;
    static WoodlandRange active;

    const float BoardZ = -13.55f;
    const float HookZ = -13.46f;
    const float FitWidth = .86f;

    public WoodlandRange(bool visuals, float ground)
    {
        this.visuals = visuals;
        this.ground = ground;
        root = new GameObject("Shooting range").transform;
        if (visuals)
        {
            art = new YardGeometry(natureOnly: true);
            art.LoadSurvivalPack("Weapons");
            art.LoadSurvivalPack("Construction");
        }
        active = this;
        Build();
        Armory();
    }

    public static Vector3 Spawn(int slot)
    {
        float x = slot == 0 ? -1.4f : 1.4f;
        return new Vector3(x,.08f,-7.2f);
    }

    public static bool TryHang(Vector3 point, Item kind, out bool vertical, out float yaw)
    {
        vertical = false;
        yaw = 0;
        return active != null && active.FindHang(point,kind,out vertical,out yaw);
    }

    public Item[] AmmoAt(Vector3 point)
    {
        foreach (var crate in Crates)
            if ((crate.Point-point).sqrMagnitude < .04f) return crate.Ammo;
        return null;
    }

    bool FindHang(Vector3 point, Item kind, out bool vertical, out float yaw)
    {
        foreach (var hang in hangs)
        {
            if (hang.Kind != kind || (hang.Point-point).sqrMagnitude > .0004f) continue;
            vertical = hang.Vertical;
            yaw = hang.Yaw;
            return true;
        }
        vertical = false;
        yaw = 0;
        return false;
    }

    Vector3 At(float x, float z) => new(x,ground,z);

    void Build()
    {
        Lane(-8);
        Lane(0);
        Lane(8);
        Physics.SyncTransforms();
    }

    void Lane(float x)
    {
        Target(At(x,10),1.55f);
        Target(At(x,25),1.55f);
        Target(At(x,50),1.55f);
        Target(At(x+1.3f,10), .95f);
    }

    void Target(Vector3 point, float height)
    {
        var mark = Targets.Add(point,.28f,height,false);
        var go = new GameObject("Target "+mark.Id);
        go.transform.SetParent(root,false);
        go.transform.position = point;
        if (!visuals) return;
        var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = "Post";
        post.transform.SetParent(go.transform,false);
        post.transform.localPosition = new Vector3(0,height*.5f,0);
        post.transform.localScale = new Vector3(.08f,height*.5f,.08f);
        post.GetComponent<Collider>().isTrigger = true;
        var plate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        plate.name = "Face";
        plate.transform.SetParent(go.transform,false);
        plate.transform.localPosition = new Vector3(0,height,0);
        plate.transform.localRotation = Quaternion.Euler(90,0,0);
        plate.transform.localScale = new Vector3(.55f,.04f,.55f);
        plate.GetComponent<Collider>().isTrigger = true;
        var wood = Paint(new Color(.42f,.28f,.16f));
        var face = Paint(new Color(.82f,.22f,.16f));
        post.GetComponent<Renderer>().sharedMaterial = wood;
        plate.GetComponent<Renderer>().sharedMaterial = face;
        // Aim rays can pick the plate. The trigger stays out of ArrowBlocked, so the
        // logical hit volume still knocks the plate down.
    }

    void Armory()
    {
        // One row of pegboards. Each board holds two or three pieces. Magazines
        // hang as their own meshes, apart from the guns.
        var boards = WoodlandArms.RangeBoards;
        const float pitch = 1.08f;
        float start = -(boards.Length-1)*pitch*.5f;
        for (int i=0; i<boards.Length; i++)
        {
            float x = start+i*pitch;
            Prop("SM_Weapon_Stand_01",At(x,BoardZ),0);
            HangBoard(x,boards[i]);
        }
        Prop("SM_Gun_Cabinet",At(start-1.22f,BoardZ+.20f),0);
        Prop("SM_Weapon_Stand_03",At(start+(boards.Length-1)*pitch+1.22f,BoardZ+.40f),0);
        float laserBoard = start+(boards.Length-1)*pitch+3.1f;
        Prop("SM_Weapon_Stand_01",At(laserBoard,BoardZ),0);
        Place(Item.Laser,laserBoard-.18f,1.35f,1,false);
        Place(Item.Laser,laserBoard+.18f,1.35f,1,false);

        // Two rows on the left, clear of the lanes, with an aisle so every crate stays reachable.
        for (int i=0; i<WoodlandArms.RangeAmmo.Length; i++)
        {
            var point = WoodlandArms.RangeCratePoint(i);
            var ammo = WoodlandArms.RangeAmmo[i];
            Crate(At(point.x,point.z),WoodlandArms.RangeCrateTurn,"SM_Ammo_Box_Open",WoodlandArms.CrateKit(ammo));
        }
    }

    void HangBoard(float boardX, Item[] items)
    {
        bool column = false;
        foreach (var item in items)
            if (WoodlandArms.MagItem(item) || WoodlandArms.Shown(item) > FitWidth) column = true;
        if (column)
        {
            float gap = items.Length >= 3 ? .28f : .36f;
            float left = boardX-(items.Length-1)*gap*.5f;
            float y = WoodlandArms.MagItem(items[0]) ? 1.36f : 1.12f;
            for (int i=0; i<items.Length; i++)
                Place(items[i],left+i*gap,y,RackCount(items[i]),true);
            return;
        }
        float top = items.Length >= 3 ? 1.52f : 1.42f;
        float step = items.Length >= 3 ? .40f : .48f;
        for (int i=0; i<items.Length; i++)
            Place(items[i],boardX,top-i*step,RackCount(items[i]),false);
    }

    static int RackCount(Item kind) =>
        WoodlandArms.MagItem(kind) ? WoodlandArms.Packed(kind,WoodlandArms.Capacity(kind)).Count
        : kind == Item.ThrowingKnife ? 5
        : WoodlandArms.Grenade(kind) || kind == Item.Molotov ? 3
        : WoodlandArms.Mine(kind) ? 2
        : 1;

    void Place(Item kind, float x, float y, int count, bool column)
    {
        var point = new Vector3(x,ground+y,HookZ);
        bool vertical = column || WoodlandArms.Grenade(kind) || WoodlandArms.MagItem(kind)
            || WoodlandArms.Shown(kind) > FitWidth;
        Slots.Add((point,kind,count));
        hangs.Add((point,kind,vertical,0));
    }

    void Crate(Vector3 point, byte rotation, string mesh, Item[] ammo)
    {
        Crates.Add((point,rotation,mesh,ammo));
        Prop(mesh,point,rotation*45);
    }

    void Prop(string mesh, Vector3 point, float yaw)
    {
        if (!visuals) return;
        var go = art?.ShowSurvival(root,"Weapons",mesh);
        if (!go)
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(root,false);
            go.transform.localScale = new Vector3(1.6f,.82f,.7f);
            Object.Destroy(go.GetComponent<Collider>());
        }
        go.transform.SetPositionAndRotation(point,Quaternion.Euler(0,yaw,0));
        go.name = mesh;
    }

    static Material Paint(Color color)
    {
        var paint = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        paint.color = color;
        return paint;
    }

    public void Apply(WoodlandTargets.Mark mark)
    {
        var go = root.Find("Target "+mark.Id);
        if (!go) return;
        go.localRotation = Quaternion.Euler(mark.Down ? 78 : 0,0,0);
    }
}
