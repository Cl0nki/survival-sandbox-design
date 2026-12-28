using System;
using System.Collections.Generic;
using UnityEngine;

// Rabbits bolt faster than a sprinting player, but only three times.
// After those bursts they still flee, slowly enough to catch on foot.
public sealed class WoodlandBunny
{
    public const byte Kind = 2;
    public const int IdBase = 20000, SprintLimit = 3, Meat = 2;
    public const float MaxHealth = .5f, SeeRange = 14, CrouchSee = 8, CalmRange = 20;
    public const float WalkSpeed = 1.15f, SprintSpeed = 8.2f, SlowSpeed = 2.6f;
    public const float SprintSeconds = 2.2f, RestSeconds = .7f, Radius = .22f;

    public int Id, MeatLeft = Meat, SprintsLeft = SprintLimit;
    public Vector3 Position;
    public float Yaw, Health = MaxHealth, SprintLeft, RestLeft, FleeLeft, WanderLeft, RestockLeft;
    public long Home;
    public bool Harvested;
    public bool Dead => Health <= 0;
    public bool Gone => Harvested;
    public bool Sprinting => SprintLeft > 0;
    public bool Fleeing => SprintLeft > 0 || FleeLeft > 0;

    public void Hurt(float damage)
    {
        if (Dead || damage <= 0) return;
        Health = Math.Max(0,Health-damage);
        Scare();
    }

    public void Scare()
    {
        if (Dead || Harvested) return;
        RestLeft = 0;
        BeginEscape();
    }

    public void Tick(float dt, IReadOnlyList<(Vector3 point, bool crouch)> threats,
        Func<float,float,float> ground, Func<Vector3,Vector3,bool> blocked, Func<Vector3,Vector3,bool> sees,
        WoodlandLayout layout)
    {
        if (Dead || Harvested || dt <= 0) return;
        Vector3 threat = default;
        float nearest = float.MaxValue;
        bool seen = false;
        for (int i=0; i<threats.Count; i++)
        {
            var (point,crouch) = threats[i];
            var delta = point-Position;
            delta.y = 0;
            float dist = delta.magnitude;
            if (dist >= nearest) continue;
            nearest = dist;
            threat = point;
            float range = crouch ? CrouchSee : SeeRange;
            seen = dist <= range && (sees == null || sees(Position,point));
        }

        if (nearest > CalmRange)
        {
            SprintLeft = 0;
            FleeLeft = 0;
        }

        if (SprintLeft > 0)
        {
            SprintLeft = Math.Max(0,SprintLeft-dt);
            Escape(threat,nearest,SprintSpeed,dt,ground,blocked,layout);
            if (SprintLeft <= 0) RestLeft = RestSeconds;
            return;
        }

        if (FleeLeft > 0)
        {
            FleeLeft = Math.Max(0,FleeLeft-dt);
            if (seen) FleeLeft = SprintSeconds;
            Escape(threat,nearest,SlowSpeed,dt,ground,blocked,layout);
            return;
        }

        RestLeft = Math.Max(0,RestLeft-dt);
        if (seen && RestLeft <= 0)
        {
            BeginEscape();
            if (SprintLeft > 0)
            {
                Escape(threat,nearest,SprintSpeed,dt,ground,blocked,layout);
                return;
            }
            if (FleeLeft > 0)
            {
                Escape(threat,nearest,SlowSpeed,dt,ground,blocked,layout);
                return;
            }
        }

        WanderLeft -= dt;
        if (WanderLeft <= 0)
        {
            Yaw += 50+((Id*53)%90);
            WanderLeft = 1.8f+(Id%5)*.28f;
        }
        var dir = Quaternion.Euler(0,Yaw,0)*Vector3.forward;
        Step(dir,WalkSpeed*dt,ground,blocked,layout);
    }

    void BeginEscape()
    {
        if (SprintLeft > 0 || FleeLeft > 0) return;
        if (SprintsLeft > 0)
        {
            SprintsLeft--;
            SprintLeft = SprintSeconds;
            FleeLeft = 0;
        }
        else FleeLeft = SprintSeconds;
    }

    void Escape(Vector3 threat, float nearest, float speed, float dt,
        Func<float,float,float> ground, Func<Vector3,Vector3,bool> blocked, WoodlandLayout layout)
    {
        Vector3 dir;
        if (nearest < float.MaxValue)
        {
            dir = Position-threat;
            dir.y = 0;
            if (dir.sqrMagnitude < .01f) dir = Quaternion.Euler(0,Yaw,0)*Vector3.forward;
        }
        else dir = Quaternion.Euler(0,Yaw,0)*Vector3.forward;
        Step(dir,speed*dt,ground,blocked,layout);
    }

    void Step(Vector3 dir, float distance, Func<float,float,float> ground,
        Func<Vector3,Vector3,bool> blocked, WoodlandLayout layout)
    {
        dir.y = 0;
        if (dir.sqrMagnitude < 1e-8f) dir = Vector3.forward;
        dir.Normalize();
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
            if (blocked != null && blocked(Position,next)) continue;
            Position = next;
            Yaw = Mathf.Atan2(heading.x,heading.z)*Mathf.Rad2Deg;
            return;
        }
    }
}

public sealed class WoodlandWarren
{
    public const int Cell = 64;
    public readonly Dictionary<int,WoodlandBunny> Bunnies = new();
    readonly HashSet<long> spawned = new();
    readonly WoodlandLayout layout;
    int nextId = WoodlandBunny.IdBase+1;
    bool starter;

    public WoodlandWarren(WoodlandLayout layout) => this.layout = layout;

    public WoodlandBunny Get(int id) => Bunnies.TryGetValue(id,out var bunny) && !bunny.Gone ? bunny : null;
    public int NextId => nextId;
    public bool StarterPlaced => starter;
    public IEnumerable<long> SpawnedCells => spawned;

    public void Restore(IEnumerable<WoodlandBunny> saved, IEnumerable<long> cells, int next, bool placed)
    {
        Bunnies.Clear();
        spawned.Clear();
        if (saved != null)
            foreach (var bunny in saved)
            {
                if (bunny.Home == 0) bunny.Home = WoodlandRegrowth.Home(bunny.Position.x,bunny.Position.z,Cell);
                if (bunny.Harvested && bunny.RestockLeft <= 0) bunny.RestockLeft = WoodlandRegrowth.FaunaSeconds;
                Bunnies[bunny.Id] = bunny;
                next = Math.Max(next,bunny.Id+1);
            }
        if (cells != null)
            foreach (long cell in cells) spawned.Add(cell);
        nextId = Math.Max(WoodlandBunny.IdBase+1,next);
        starter = placed;
    }

    public void Plant(Vector3 point, float yaw)
    {
        starter = true;
        int id = nextId++;
        Bunnies[id] = new WoodlandBunny {
            Id = id, Position = point, Yaw = yaw, WanderLeft = .8f+(id%4)*.3f,
            Home = WoodlandRegrowth.Home(point.x,point.z,Cell)
        };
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
        foreach (var bunny in Bunnies.Values)
            if (!bunny.Gone) bunny.Tick(dt,threats,ground,blocked,sees,layout);
    }

    public BagResult Strike(WoodlandInventory bag, int id, Vector3 player, float aim, bool sprinting, double now)
    {
        if (sprinting) return BagResult.Busy;
        var bunny = Get(id);
        if (bunny == null || bunny.Dead) return BagResult.Gone;
        float reach = WoodlandMelee.Hold(bag.Equipped);
        if ((bunny.Position-player).sqrMagnitude > reach*reach) return BagResult.TooFar;
        if (!WoodlandMelee.Faces(player,aim,bunny.Position)) return BagResult.Gone;
        var swing = bag.Swing(now);
        if (swing != BagResult.Ok) return swing;
        bunny.Hurt(WoodlandMelee.Damage(bag.Equipped));
        return BagResult.Ok;
    }

    public BagResult Wound(WoodlandInventory bag, int id, bool sprinting, double now)
    {
        if (sprinting) return BagResult.Busy;
        var bunny = Get(id);
        if (bunny == null || bunny.Dead) return BagResult.Gone;
        var swing = bag.Swing(now);
        if (swing != BagResult.Ok) return swing;
        bunny.Hurt(WoodlandMelee.Damage(bag.Equipped));
        return BagResult.Ok;
    }

    public BagResult Butcher(WoodlandInventory bag, int id, Vector3 player, double now, out ItemStack received)
    {
        received = default;
        var bunny = Get(id);
        if (bunny == null || !bunny.Dead) return BagResult.Gone;
        if (bag.Equipped != Item.StoneTool) return BagResult.Missing;
        if ((bunny.Position-player).sqrMagnitude > WoodlandMelee.Reach*WoodlandMelee.Reach) return BagResult.TooFar;
        var swing = bag.Swing(now);
        if (swing != BagResult.Ok) return swing;
        var meat = new ItemStack(Item.Meat,1);
        var taken = bag.Receive(meat);
        if (taken != BagResult.Ok) return taken;
        bunny.MeatLeft--;
        if (bunny.MeatLeft <= 0) Spend(bunny);
        received = meat;
        return BagResult.Ok;
    }

    public BagResult Carve(WoodlandInventory bag, int id, double now, out ItemStack received)
    {
        received = default;
        var bunny = Get(id);
        if (bunny == null || !bunny.Dead) return BagResult.Gone;
        if (bag.Equipped != Item.StoneTool) return BagResult.Missing;
        var swing = bag.Swing(now);
        if (swing != BagResult.Ok) return swing;
        var meat = new ItemStack(Item.Meat,1);
        var taken = bag.Receive(meat);
        if (taken != BagResult.Ok) return taken;
        bunny.MeatLeft--;
        if (bunny.MeatLeft <= 0) Spend(bunny);
        received = meat;
        return BagResult.Ok;
    }

    static void Spend(WoodlandBunny bunny)
    {
        bunny.Harvested = true;
        bunny.RestockLeft = WoodlandRegrowth.FaunaSeconds;
        if (bunny.Home == 0) bunny.Home = WoodlandRegrowth.Home(bunny.Position.x,bunny.Position.z,Cell);
    }

    public void Restock(float dt, Func<Vector3,bool> claimed)
    {
        if (dt <= 0) return;
        gone.Clear();
        bool refillStarter = false;
        foreach (var bunny in Bunnies.Values)
        {
            if (!bunny.Gone) continue;
            bunny.RestockLeft = Math.Max(0,bunny.RestockLeft-dt);
            if (bunny.RestockLeft > 0) continue;
            if (claimed != null && claimed(bunny.Position)) continue;
            gone.Add(bunny.Id);
        }
        foreach (int id in gone)
        {
            var bunny = Bunnies[id];
            if (bunny.Home == 0) bunny.Home = WoodlandRegrowth.Home(bunny.Position.x,bunny.Position.z,Cell);
            if (WoodlandRegrowth.NearClearing(layout,bunny.Position)) refillStarter = true;
            spawned.Remove(bunny.Home);
            Bunnies.Remove(id);
        }
        if (refillStarter) starter = false;
    }

    readonly List<int> gone = new();

    void TryStarter(Func<float,float,float> ground, Func<Vector3,bool> occupied, Func<Vector3,bool> claimed)
    {
        // First rabbit sits east of the starting glade, away from deer and boar.
        for (int i=0; i<16; i++)
        {
            float angle = 78+i*11;
            var offset = Quaternion.Euler(0,angle,0)*Vector3.forward*50;
            float x = offset.x, z = layout.ClearingZ+offset.z;
            if (Place(x,z,ground,occupied,claimed)) return;
        }
    }

    void SpawnCell(int x, int z, Func<float,float,float> ground, Func<Vector3,bool> occupied,
        Func<Vector3,bool> claimed)
    {
        long key = ((long)x<<32) ^ (uint)z;
        if (!spawned.Add(key)) return;
        var rng = new System.Random(layout.CellSeed(x,z) ^ 0x73c1);
        if (rng.Next(2) != 0) return;
        float px = Cell*(x+(float)rng.NextDouble());
        float pz = Cell*(z+(float)rng.NextDouble());
        if (!Place(px,pz,ground,occupied,claimed) && claimed != null && claimed(new Vector3(px,0,pz)))
            spawned.Remove(key);
    }

    bool Place(float x, float z, Func<float,float,float> ground, Func<Vector3,bool> occupied,
        Func<Vector3,bool> claimed)
    {
        if (layout.EdgeDistance(x,z) < 4 || layout.CanopyAt(x,z) < .28f) return false;
        var point = new Vector3(x,ground(x,z),z);
        if (occupied != null && occupied(point)) return false;
        if (claimed != null && claimed(point)) return false;
        foreach (var other in Bunnies.Values)
            if (!other.Gone && (other.Position-point).sqrMagnitude < 12*12) return false;
        int id = nextId++;
        Bunnies[id] = new WoodlandBunny {
            Id = id, Position = point, Yaw = (id*53)%360, WanderLeft = .8f+(id%4)*.3f,
            Home = WoodlandRegrowth.Home(x,z,Cell)
        };
        return true;
    }

    static Vector2Int WoodlandWorldCell(Vector3 pos) =>
        new(Mathf.FloorToInt(pos.x/Cell),Mathf.FloorToInt(pos.z/Cell));
}
