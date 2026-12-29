using System;
using System.Collections.Generic;
using UnityEngine;

// Wild boars chase and charge instead of fleeing. The charge runs in a straight line
// after a short wind-up, so a player can step aside.
public sealed class WoodlandBoar
{
    public const byte Kind = 1;
    public const float MaxHealth = 1.5f, SeeRange = 16, CrouchSee = 8, CloseRange = 11, CalmRange = 26;
    public const float WalkSpeed = 1.2f, ChaseSpeed = 4.6f, ChargeSpeed = 8.4f, Radius = .48f;
    public const float ChargeStart = 8.5f, WindupSeconds = .75f, ChargeSeconds = 1.2f, RecoverSeconds = 1.3f;
    public const float AggroSeconds = 9, GoreRange = 1.05f, GoreInterval = 1;
    public const double Gore = .28;
    public const int Meat = 5, IdBase = 10000;

    public int Id;
    public Vector3 Position, ChargeDir;
    public float Yaw, Health = MaxHealth, WanderLeft, AggroLeft, WindupLeft, ChargeLeft, RecoverLeft;
    public int MeatLeft = Meat;
    public long Home;
    public float RestockLeft;
    public bool Harvested;
    public bool PoiGuard;
    public Vector3 GuardPoint;
    public const float GuardRadius = 19f;
    public bool Dead => Health <= 0;
    public bool Gone => Harvested;
    public bool Charging => ChargeLeft > 0;
    public bool Winding => WindupLeft > 0;
    public bool Aggroed => AggroLeft > 0;

    public void Hurt(float damage)
    {
        if (Dead || damage <= 0) return;
        Health = Math.Max(0,Health-damage);
        AggroLeft = AggroSeconds;
        if (RecoverLeft > .35f) RecoverLeft = .35f;
    }

    public bool InGore(Vector3 player)
    {
        if (Dead || Harvested || !Charging) return false;
        var delta = player-Position;
        delta.y = 0;
        return delta.sqrMagnitude <= GoreRange*GoreRange;
    }

    public void Tick(float dt, IReadOnlyList<(Vector3 point, bool crouch)> threats,
        Func<float,float,float> ground, Func<Vector3,Vector3,bool> blocked, Func<Vector3,Vector3,bool> sees,
        WoodlandLayout layout)
    {
        if (Dead || Harvested || dt <= 0) return;
        Vector3 threat = default;
        float nearest = float.MaxValue;
        bool seen = false, close = false;
        for (int i=0; i<threats.Count; i++)
        {
            var (point,crouch) = threats[i];
            if (PoiGuard && (point-GuardPoint).sqrMagnitude > GuardRadius*GuardRadius) continue;
            var delta = point-Position;
            delta.y = 0;
            float dist = delta.magnitude;
            if (dist >= nearest) continue;
            nearest = dist;
            threat = point;
            float sight = crouch ? CrouchSee : SeeRange;
            seen = dist <= sight && (sees == null || sees(Position,point));
            close = dist <= (crouch ? CrouchSee : CloseRange);
        }

        if (nearest > CalmRange) AggroLeft = 0;
        else if (seen || close) AggroLeft = AggroSeconds;
        else AggroLeft = Math.Max(0,AggroLeft-dt);

        if (ChargeLeft > 0)
        {
            ChargeLeft = Math.Max(0,ChargeLeft-dt);
            ChargeStep(ChargeSpeed*dt,ground,blocked,layout);
            if (ChargeLeft <= 0) RecoverLeft = RecoverSeconds;
            return;
        }

        if (RecoverLeft > 0)
        {
            RecoverLeft = Math.Max(0,RecoverLeft-dt);
            if (nearest < float.MaxValue) Face(threat);
            return;
        }

        if (WindupLeft > 0)
        {
            WindupLeft = Math.Max(0,WindupLeft-dt);
            if (nearest < float.MaxValue) Face(threat);
            if (WindupLeft <= 0) BeginCharge(threat,nearest);
            return;
        }

        Vector3 dir;
        float speed;
        if (AggroLeft > 0 && nearest < float.MaxValue)
        {
            if (nearest <= ChargeStart)
            {
                WindupLeft = WindupSeconds;
                Face(threat);
                return;
            }
            dir = threat-Position;
            dir.y = 0;
            if (dir.sqrMagnitude < .01f) dir = Quaternion.Euler(0,Yaw,0)*Vector3.forward;
            speed = ChaseSpeed;
        }
        else
        {
            WanderLeft -= dt;
            if (WanderLeft <= 0)
            {
                Yaw += 35+((Id*41)%70);
                WanderLeft = 2.6f+(Id%5)*.3f;
            }
            dir = PoiGuard && (Position-GuardPoint).sqrMagnitude > 7*7 ? GuardPoint-Position : Quaternion.Euler(0,Yaw,0)*Vector3.forward;
            dir.y = 0;
            speed = WalkSpeed;
        }
        dir.Normalize();
        Yaw = Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
        Step(dir,speed*dt,ground,blocked,layout);
    }

    void BeginCharge(Vector3 threat, float nearest)
    {
        ChargeDir = nearest < float.MaxValue ? threat-Position : Quaternion.Euler(0,Yaw,0)*Vector3.forward;
        ChargeDir.y = 0;
        if (ChargeDir.sqrMagnitude < .01f) ChargeDir = Quaternion.Euler(0,Yaw,0)*Vector3.forward;
        ChargeDir.Normalize();
        Yaw = Mathf.Atan2(ChargeDir.x,ChargeDir.z)*Mathf.Rad2Deg;
        ChargeLeft = ChargeSeconds;
        RecoverLeft = 0;
    }

    void Face(Vector3 threat)
    {
        var dir = threat-Position;
        dir.y = 0;
        if (dir.sqrMagnitude < .01f) return;
        Yaw = Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
    }

    void ChargeStep(float distance, Func<float,float,float> ground,
        Func<Vector3,Vector3,bool> blocked, WoodlandLayout layout)
    {
        var next = Position+ChargeDir*distance;
        if (layout != null)
        {
            var limited = layout.LimitStep(Position,next-Position,Radius);
            if (limited.sqrMagnitude < distance*distance*.2f)
            {
                ChargeLeft = 0;
                RecoverLeft = RecoverSeconds;
                return;
            }
            next = Position+limited;
        }
        next.y = ground(next.x,next.z);
        if (PoiGuard && (next-GuardPoint).sqrMagnitude > GuardRadius*GuardRadius || blocked != null && blocked(Position,next))
        {
            ChargeLeft = 0;
            RecoverLeft = RecoverSeconds;
            return;
        }
        Position = next;
        Yaw = Mathf.Atan2(ChargeDir.x,ChargeDir.z)*Mathf.Rad2Deg;
    }

    void Step(Vector3 dir, float distance, Func<float,float,float> ground,
        Func<Vector3,Vector3,bool> blocked, WoodlandLayout layout)
    {
        for (int turn=0; turn<6; turn++)
        {
            var heading = Quaternion.Euler(0,turn*35*(turn%2==0 ? 1 : -1),0)*dir;
            var next = Position+heading*distance;
            if (layout != null)
            {
                var limited = layout.LimitStep(Position,next-Position,Radius);
                next = Position+limited;
            }
            next.y = ground(next.x,next.z);
            if (PoiGuard && (next-GuardPoint).sqrMagnitude > GuardRadius*GuardRadius) continue;
            if (blocked != null && blocked(Position,next)) continue;
            Position = next;
            Yaw = Mathf.Atan2(heading.x,heading.z)*Mathf.Rad2Deg;
            return;
        }
    }
}

public sealed class WoodlandSounder
{
    public const int Cell = 64;
    public readonly Dictionary<int,WoodlandBoar> Boars = new();
    readonly HashSet<long> spawned = new();
    readonly WoodlandLayout layout;
    int nextId = WoodlandBoar.IdBase+1;
    bool starter;

    public WoodlandSounder(WoodlandLayout layout) => this.layout = layout;

    public WoodlandBoar Get(int id) => Boars.TryGetValue(id,out var boar) && !boar.Gone ? boar : null;
    public int NextId => nextId;
    public bool StarterPlaced => starter;
    public IEnumerable<long> SpawnedCells => spawned;

    public void Restore(IEnumerable<WoodlandBoar> saved, IEnumerable<long> cells, int next, bool placed)
    {
        Boars.Clear();
        spawned.Clear();
        if (saved != null)
            foreach (var boar in saved)
            {
                if (boar.Home == 0) boar.Home = WoodlandRegrowth.Home(boar.Position.x,boar.Position.z,Cell);
                if (boar.Harvested && boar.RestockLeft <= 0) boar.RestockLeft = WoodlandRegrowth.FaunaSeconds;
                Boars[boar.Id] = boar;
                next = Math.Max(next,boar.Id+1);
            }
        if (cells != null)
            foreach (long cell in cells) spawned.Add(cell);
        nextId = Math.Max(WoodlandBoar.IdBase+1,next);
        starter = placed;
    }

    public void Plant(Vector3 point, float yaw)
    {
        starter = true;
        int id = nextId++;
        Boars[id] = new WoodlandBoar {
            Id = id, Position = point, Yaw = yaw, WanderLeft = 1.2f+(id%4)*.35f,
            Home = WoodlandRegrowth.Home(point.x,point.z,Cell)
        };
    }

    public int PlantGuard(Vector3 point,float yaw,Vector3 centre)
    {
        int id = nextId++;
        Boars[id] = new WoodlandBoar { Id=id, Position=point, Yaw=yaw, WanderLeft=2,
            PoiGuard=true, GuardPoint=centre, Home=WoodlandRegrowth.Home(point.x,point.z,Cell) };
        return id;
    }

    public void RestoreGuard(int id,Vector3 centre)
    {
        if (Boars.TryGetValue(id,out var boar)) { boar.PoiGuard=true; boar.GuardPoint=centre; }
    }

    public void Reveal(Vector3 player, Func<float,float,float> ground, Func<Vector3,bool> occupied = null,
        Func<Vector3,bool> claimed = null)
    {
        if (!starter)
        {
            starter = true;
            TryStarter(ground,occupied,claimed);
        }
        var center = WoodlandWorldCell(player);
        for (int z=-2; z<=2; z++)
        for (int x=-2; x<=2; x++)
            SpawnCell(center.x+x,center.y+z,ground,occupied,claimed);
    }

    public void Tick(float dt, IReadOnlyList<(Vector3 point, bool crouch)> threats,
        Func<float,float,float> ground, Func<Vector3,Vector3,bool> blocked, Func<Vector3,Vector3,bool> sees)
    {
        foreach (var boar in Boars.Values)
            if (!boar.Gone) boar.Tick(dt,threats,ground,blocked,sees,layout);
    }

    public BagResult Strike(WoodlandInventory bag, int id, Vector3 player, float aim, bool sprinting, double now)
    {
        if (sprinting) return BagResult.Busy;
        var boar = Get(id);
        if (boar == null || boar.Dead) return BagResult.Gone;
        float reach = WoodlandMelee.Hold(bag.Equipped);
        if ((boar.Position-player).sqrMagnitude > reach*reach) return BagResult.TooFar;
        if (!WoodlandMelee.Faces(player,aim,boar.Position)) return BagResult.Gone;
        var swing = bag.Swing(now);
        if (swing != BagResult.Ok) return swing;
        boar.Hurt(WoodlandMelee.Damage(bag.Equipped));
        return BagResult.Ok;
    }

    public BagResult Wound(WoodlandInventory bag, int id, bool sprinting, double now)
    {
        if (sprinting) return BagResult.Busy;
        var boar = Get(id);
        if (boar == null || boar.Dead) return BagResult.Gone;
        var swing = bag.Swing(now);
        if (swing != BagResult.Ok) return swing;
        boar.Hurt(WoodlandMelee.Damage(bag.Equipped));
        return BagResult.Ok;
    }

    public BagResult Butcher(WoodlandInventory bag, int id, Vector3 player, double now, out ItemStack received)
    {
        received = default;
        var boar = Get(id);
        if (boar == null || !boar.Dead) return BagResult.Gone;
        if (bag.Equipped != Item.StoneTool) return BagResult.Missing;
        if ((boar.Position-player).sqrMagnitude > WoodlandMelee.Reach*WoodlandMelee.Reach) return BagResult.TooFar;
        var swing = bag.Swing(now);
        if (swing != BagResult.Ok) return swing;
        var meat = new ItemStack(Item.Meat,1);
        var taken = bag.Receive(meat);
        if (taken != BagResult.Ok) return taken;
        boar.MeatLeft--;
        if (boar.MeatLeft <= 0) Spend(boar);
        received = meat;
        return BagResult.Ok;
    }

    public BagResult Carve(WoodlandInventory bag, int id, double now, out ItemStack received)
    {
        received = default;
        var boar = Get(id);
        if (boar == null || !boar.Dead) return BagResult.Gone;
        if (bag.Equipped != Item.StoneTool) return BagResult.Missing;
        var swing = bag.Swing(now);
        if (swing != BagResult.Ok) return swing;
        var meat = new ItemStack(Item.Meat,1);
        var taken = bag.Receive(meat);
        if (taken != BagResult.Ok) return taken;
        boar.MeatLeft--;
        if (boar.MeatLeft <= 0) Spend(boar);
        received = meat;
        return BagResult.Ok;
    }

    static void Spend(WoodlandBoar boar)
    {
        boar.Harvested = true;
        boar.RestockLeft = WoodlandRegrowth.FaunaSeconds;
        if (boar.Home == 0) boar.Home = WoodlandRegrowth.Home(boar.Position.x,boar.Position.z,Cell);
    }

    public void Restock(float dt, Func<Vector3,bool> claimed)
    {
        if (dt <= 0) return;
        gone.Clear();
        bool refillStarter = false;
        foreach (var boar in Boars.Values)
        {
            if (!boar.Gone || boar.PoiGuard) continue;
            boar.RestockLeft = Math.Max(0,boar.RestockLeft-dt);
            if (boar.RestockLeft > 0) continue;
            if (claimed != null && claimed(boar.Position)) continue;
            gone.Add(boar.Id);
        }
        foreach (int id in gone)
        {
            var boar = Boars[id];
            if (boar.Home == 0) boar.Home = WoodlandRegrowth.Home(boar.Position.x,boar.Position.z,Cell);
            if (WoodlandRegrowth.NearClearing(layout,boar.Position)) refillStarter = true;
            spawned.Remove(boar.Home);
            Boars.Remove(id);
        }
        if (refillStarter) starter = false;
    }

    readonly List<int> gone = new();

    void TryStarter(Func<float,float,float> ground, Func<Vector3,bool> occupied, Func<Vector3,bool> claimed)
    {
        // First boar stands south of the starting glade, away from the northern deer.
        for (int i=0; i<16; i++)
        {
            float angle = 168+i*11;
            var offset = Quaternion.Euler(0,angle,0)*Vector3.forward*54;
            float x = offset.x, z = layout.ClearingZ+offset.z;
            if (Place(x,z,ground,occupied,claimed)) return;
        }
    }

    void SpawnCell(int x, int z, Func<float,float,float> ground, Func<Vector3,bool> occupied,
        Func<Vector3,bool> claimed)
    {
        long key = ((long)x<<32) ^ (uint)z;
        if (!spawned.Add(key)) return;
        var rng = new System.Random(layout.CellSeed(x,z) ^ 0x62be);
        if (rng.Next(4) != 0) return;
        float px = Cell*(x+(float)rng.NextDouble());
        float pz = Cell*(z+(float)rng.NextDouble());
        if (!Place(px,pz,ground,occupied,claimed) && claimed != null && claimed(new Vector3(px,0,pz)))
            spawned.Remove(key);
    }

    bool Place(float x, float z, Func<float,float,float> ground, Func<Vector3,bool> occupied,
        Func<Vector3,bool> claimed)
    {
        if (layout.EdgeDistance(x,z) < 4 || layout.CanopyAt(x,z) < .35f) return false;
        var point = new Vector3(x,ground(x,z),z);
        if (occupied != null && occupied(point)) return false;
        if (claimed != null && claimed(point)) return false;
        foreach (var other in Boars.Values)
            if (!other.Gone && (other.Position-point).sqrMagnitude < 22*22) return false;
        int id = nextId++;
        Boars[id] = new WoodlandBoar {
            Id = id, Position = point, Yaw = (id*41)%360, WanderLeft = 1.2f+(id%4)*.35f,
            Home = WoodlandRegrowth.Home(x,z,Cell)
        };
        return true;
    }

    static Vector2Int WoodlandWorldCell(Vector3 pos) =>
        new(Mathf.FloorToInt(pos.x/Cell),Mathf.FloorToInt(pos.z/Cell));
}
