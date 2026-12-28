using System.Collections.Generic;
using UnityEngine;

// Local gunplay yard: three firing lanes with plates. Same camera and weapons as the woodland.
public sealed class WoodlandRange
{
    public static readonly Vector3 Origin = Vector3.zero;
    public readonly WoodlandTargets Targets = new();
    public readonly List<(Vector3 Point, Item Kind, int Count)> Slots = new();
    public readonly List<(Vector3 Point, byte Rotation, string Mesh, Item[] Ammo)> Crates = new();
    readonly List<(Vector3 Point, Item Kind, bool Vertical)> hangs = new();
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

    public static bool TryHang(Vector3 point, Item kind, out bool vertical)
    {
        vertical = false;
        return active != null && active.FindHang(point,kind,out vertical);
    }

    public Item[] AmmoAt(Vector3 point)
    {
        foreach (var crate in Crates)
            if ((crate.Point-point).sqrMagnitude < .04f) return crate.Ammo;
        return null;
    }

    bool FindHang(Vector3 point, Item kind, out bool vertical)
    {
        foreach (var hang in hangs)
        {
            if (hang.Kind != kind || (hang.Point-point).sqrMagnitude > .0004f) continue;
            vertical = hang.Vertical;
            return true;
        }
        vertical = false;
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
        // Tall pegboards face the firing line. A weapon hangs across the board when
        // its shown length fits; otherwise it hangs upright.
        float[] boards = { -4.86f,-3.78f,-2.70f,-1.62f,-.54f,.54f,1.62f,2.70f,3.78f,4.86f };
        foreach (float x in boards) Prop("SM_Weapon_Stand_01",At(x,BoardZ),0);
        Prop("SM_Gun_Cabinet",At(-6.30f,-13.35f),0);
        Prop("SM_Weapon_Stand_03",At(6.30f,-13.15f),0);

        Row(boards[0],1.58f,Item.Pistol,Item.ArmyPistol);
        Row(boards[0],1.22f,Item.CivilianPistol,Item.PolicePistol);
        Row(boards[0],.86f,Item.Revolver,Item.CombatKnife);
        Row(boards[0],.52f,Item.FlickKnife,Item.Karambit);

        Row(boards[1],1.62f,Item.ArmySmg);
        Row(boards[1],1.30f,Item.CivilianSmg);
        Row(boards[1],.98f,Item.PoliceSmg);
        Row(boards[1],.66f,Item.SpecialSmg);
        Row(boards[1],.40f,Item.TacticalSmg);

        Column(boards[2],Item.ArmyShotgun,Item.PoliceShotgun,Item.PumpShotgun,Item.AssaultShotgun);
        Row(boards[3],1.62f,Item.Bullpup);
        Column(boards[3],Item.Rifle545,Item.Rifle556,Item.Rifle556Proto,Item.Rifle939, y: .92f);

        Column(boards[4],Item.Rifle,Item.ArmySniper,Item.PoliceSniper);
        Column(boards[5],Item.PrecisionSniper,Item.HeavySniper);
        Column(boards[6],Item.Lmg,Item.Hmg);
        Column(boards[7],Item.RocketLauncher,Item.RocketLauncherB);

        Row(boards[8],1.58f,Item.Kukri,Item.Machete);
        Row(boards[8],1.18f,Item.CombatAxe,Item.Bayonet545);
        Place(Item.Bayonet556,boards[8]-.21f,.78f);
        Place(Item.ThrowingKnife,boards[8]+.21f,.78f,5);
        Row(boards[8],.42f,Item.SapperShovel,Item.SapperShovelB);

        Row(boards[9],1.52f,Item.FragGrenade,Item.SmokeGrenade, count: 3);
        Row(boards[9],1.12f,Item.StunGrenade,Item.Molotov, count: 3);
        Row(boards[9],.72f,Item.C4,Item.AntiTankMine, count: 2);
        Row(boards[9],.40f,Item.InfantryMine, count: 2);

        // One crate per caliber, all the same ammo-box mesh. Two rows keep the
        // WoodCrate colliders apart in front of the pegboards.
        for (int i=0; i<WoodlandArms.RangeAmmo.Length; i++)
        {
            int row = i/8, col = i%8;
            float x = -7.70f+col*2.20f;
            float z = row == 0 ? -11.55f : -10.30f;
            Crate(At(x,z),0,"SM_Ammo_Box_Open",new[] { WoodlandArms.RangeAmmo[i] });
        }
    }

    void Row(float boardX, float y, Item a, Item b = Item.None, Item c = Item.None, int count = 1)
    {
        int n = c != Item.None ? 3 : b != Item.None ? 2 : 1;
        float span = .84f;
        void Seat(Item kind, int index)
        {
            float x = n == 1 ? boardX : boardX-span*.5f+span*(index+.5f)/n;
            Place(kind,x,y,count);
        }
        Seat(a,0);
        if (n > 1) Seat(b,1);
        if (n > 2) Seat(c,2);
    }

    void Column(float boardX, Item a, Item b, Item c = Item.None, Item d = Item.None, float y = 1.12f)
    {
        int n = d != Item.None ? 4 : c != Item.None ? 3 : 2;
        float gap = n >= 4 ? .22f : .28f;
        float start = boardX-(n-1)*gap*.5f;
        Place(a,start,y);
        Place(b,start+gap,y);
        if (n > 2) Place(c,start+gap*2,y);
        if (n > 3) Place(d,start+gap*3,y);
    }

    void Place(Item kind, float x, float y, int count = 1)
    {
        var point = new Vector3(x,ground+y,HookZ);
        bool vertical = WoodlandArms.Grenade(kind) || WoodlandArms.Shown(kind) > FitWidth;
        Slots.Add((point,kind,count));
        hangs.Add((point,kind,vertical));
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
