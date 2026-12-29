using System;
using System.Collections.Generic;
using UnityEngine;

// Shared animation and authoritative impact timing for the two harvesting tools.
// One cycle retains the original strike interval; only the hit moves to contact.
public struct WoodlandToolSwing
{
    public const float ImpactPhase = .64f;
    public const float WindupPhase = .44f, FollowThroughPhase = .78f;
    public Item Kind { get; private set; }
    public double Start { get; private set; }
    public double End => Start+WoodlandInventory.StrikeInterval;
    public bool Pending { get; private set; }
    public static bool IsTool(Item item) => item is Item.Axe or Item.Pick;
    public bool Active(double now) => IsTool(Kind) && now < End;
    public bool Begin(Item kind,double now,double cooldown)
    {
        if (!IsTool(kind) || Active(now) || Pending || now < cooldown) return false;
        Kind = kind;
        Start = now;
        Pending = true;
        return true;
    }
    public bool TakeImpact(Item equipped,double now)
    {
        if (equipped != Kind) { Cancel(); return false; }
        if (!Pending || now < Start+WoodlandInventory.StrikeInterval*ImpactPhase) return false;
        Pending = false;
        return true;
    }
    public float Remaining(Item equipped,double now) => Kind == equipped && IsTool(Kind)
        ? Mathf.Clamp01((float)((End-now)/WoodlandInventory.StrikeInterval)) : 0f;
    public void Cancel() => this = default;
}

// First woodland hunt: deer flee when they see a player, melee kills, carcass yields meat.
public static class WoodlandMelee
{
    public const float Reach = 2.6f, SpearReach = 3.4f, Arc = 70;

    public static float Hold(Item item) =>
        item == Item.Spear ? SpearReach : WoodlandArms.Try(item,out var spec) && spec.Reach > 0 ? spec.Reach : Reach;

    public static float Interval(Item item) =>
        WoodlandArms.Try(item,out var spec) && spec.Kind == ArmKind.Melee ? spec.Interval : WoodlandInventory.StrikeInterval;

    public static float Damage(Item item) => item switch
    {
        Item.Axe => .34f,
        Item.Spear => .28f,
        Item.Pick => .22f,
        Item.StoneTool => .18f,
        Item.Torch => .12f,
        _ => WoodlandArms.Try(item,out var spec) && spec.Kind == ArmKind.Melee ? spec.Damage : .1f
    };

    public static bool Faces(Vector3 from, float aim, Vector3 target)
    {
        var delta = target-from;
        delta.y = 0;
        if (delta.sqrMagnitude < .04f) return true;
        float heading = Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
        return Mathf.Abs(Mathf.DeltaAngle(aim,heading)) <= Arc;
    }
}

public sealed class WoodlandDeer
{
    public const float MaxHealth = 1, SeeRange = 18, CrouchSee = 11, CalmRange = 24;
    public const float FleeSpeed = 5.6f, WalkSpeed = 1.35f, FleeSeconds = 7, RestSeconds = 3.5f, Radius = .38f;
    public const int Meat = 4;

    public int Id;
    public Vector3 Position;
    public float Yaw, Health = MaxHealth, FleeLeft, RestLeft, WanderLeft, RestockLeft;
    public int MeatLeft = Meat;
    public long Home;
    public bool Harvested;
    public bool Dead => Health <= 0;
    public bool Gone => Harvested;

    public void Hurt(float damage)
    {
        if (Dead || damage <= 0) return;
        Health = Math.Max(0,Health-damage);
        FleeLeft = FleeSeconds;
        RestLeft = 0;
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
        // A sighting starts one burst, then a short rest. Refreshing the burst every
        // tick would keep the deer faster than a walking player while it still sees them.
        if (FleeLeft > 0 && nearest > CalmRange) FleeLeft = 0;
        if (FleeLeft > 0)
        {
            FleeLeft = Math.Max(0,FleeLeft-dt);
            if (FleeLeft <= 0) RestLeft = RestSeconds;
        }
        else
        {
            RestLeft = Math.Max(0,RestLeft-dt);
            if (seen && RestLeft <= 0) FleeLeft = FleeSeconds;
        }

        Vector3 dir;
        float speed;
        if (FleeLeft > 0 && nearest < float.MaxValue)
        {
            dir = Position-threat;
            dir.y = 0;
            if (dir.sqrMagnitude < .01f) dir = Quaternion.Euler(0,Yaw,0)*Vector3.forward;
            speed = FleeSpeed;
        }
        else
        {
            WanderLeft -= dt;
            if (WanderLeft <= 0)
            {
                Yaw += 40+((Id*47)%80);
                WanderLeft = 2.4f+(Id%5)*.35f;
            }
            dir = Quaternion.Euler(0,Yaw,0)*Vector3.forward;
            speed = WalkSpeed;
        }
        dir.Normalize();
        Yaw = Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
        Step(dir,speed*dt,ground,blocked,layout);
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
            if (blocked != null && blocked(Position,next)) continue;
            Position = next;
            Yaw = Mathf.Atan2(heading.x,heading.z)*Mathf.Rad2Deg;
            return;
        }
    }
}

public sealed class WoodlandHerd
{
    public const int Cell = 64;
    public readonly Dictionary<int,WoodlandDeer> Deer = new();
    readonly HashSet<long> spawned = new();
    readonly WoodlandLayout layout;
    int nextId = 1;
    bool starter;

    public WoodlandHerd(WoodlandLayout layout) => this.layout = layout;

    public WoodlandDeer Get(int id) => Deer.TryGetValue(id,out var deer) && !deer.Gone ? deer : null;
    public int NextId => nextId;
    public bool StarterPlaced => starter;
    public IEnumerable<long> SpawnedCells => spawned;

    public void Restore(IEnumerable<WoodlandDeer> saved, IEnumerable<long> cells, int next, bool placed)
    {
        Deer.Clear();
        spawned.Clear();
        if (saved != null)
            foreach (var deer in saved)
            {
                if (deer.Home == 0) deer.Home = WoodlandRegrowth.Home(deer.Position.x,deer.Position.z,Cell);
                if (deer.Harvested && deer.RestockLeft <= 0) deer.RestockLeft = WoodlandRegrowth.FaunaSeconds;
                Deer[deer.Id] = deer;
                next = Math.Max(next,deer.Id+1);
            }
        if (cells != null)
            foreach (long cell in cells) spawned.Add(cell);
        nextId = Math.Max(1,next);
        starter = placed;
    }

    public void Plant(Vector3 point, float yaw)
    {
        starter = true;
        int id = nextId++;
        Deer[id] = new WoodlandDeer {
            Id = id, Position = point, Yaw = yaw, WanderLeft = 1+(id%4)*.4f,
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
        foreach (var deer in Deer.Values)
            if (!deer.Gone) deer.Tick(dt,threats,ground,blocked,sees,layout);
    }

    public BagResult Strike(WoodlandInventory bag, int id, Vector3 player, float aim, bool sprinting, double now)
    {
        if (sprinting) return BagResult.Busy;
        var deer = Get(id);
        if (deer == null || deer.Dead) return BagResult.Gone;
        float reach = WoodlandMelee.Hold(bag.Equipped);
        if ((deer.Position-player).sqrMagnitude > reach*reach) return BagResult.TooFar;
        if (!WoodlandMelee.Faces(player,aim,deer.Position)) return BagResult.Gone;
        var swing = bag.Swing(now);
        if (swing != BagResult.Ok) return swing;
        deer.Hurt(WoodlandMelee.Damage(bag.Equipped));
        return BagResult.Ok;
    }

    public BagResult Wound(WoodlandInventory bag, int id, bool sprinting, double now)
    {
        if (sprinting) return BagResult.Busy;
        var deer = Get(id);
        if (deer == null || deer.Dead) return BagResult.Gone;
        var swing = bag.Swing(now);
        if (swing != BagResult.Ok) return swing;
        deer.Hurt(WoodlandMelee.Damage(bag.Equipped));
        return BagResult.Ok;
    }

    public BagResult Butcher(WoodlandInventory bag, int id, Vector3 player, double now, out ItemStack received)
    {
        received = default;
        var deer = Get(id);
        if (deer == null || !deer.Dead) return BagResult.Gone;
        if (bag.Equipped != Item.StoneTool) return BagResult.Missing;
        if ((deer.Position-player).sqrMagnitude > WoodlandMelee.Reach*WoodlandMelee.Reach) return BagResult.TooFar;
        var swing = bag.Swing(now);
        if (swing != BagResult.Ok) return swing;
        var meat = new ItemStack(Item.Meat,1);
        var taken = bag.Receive(meat);
        if (taken != BagResult.Ok) return taken;
        deer.MeatLeft--;
        if (deer.MeatLeft <= 0) Spend(deer);
        received = meat;
        return BagResult.Ok;
    }

    public BagResult Carve(WoodlandInventory bag, int id, double now, out ItemStack received)
    {
        received = default;
        var deer = Get(id);
        if (deer == null || !deer.Dead) return BagResult.Gone;
        if (bag.Equipped != Item.StoneTool) return BagResult.Missing;
        var swing = bag.Swing(now);
        if (swing != BagResult.Ok) return swing;
        var meat = new ItemStack(Item.Meat,1);
        var taken = bag.Receive(meat);
        if (taken != BagResult.Ok) return taken;
        deer.MeatLeft--;
        if (deer.MeatLeft <= 0) Spend(deer);
        received = meat;
        return BagResult.Ok;
    }

    static void Spend(WoodlandDeer deer)
    {
        deer.Harvested = true;
        deer.RestockLeft = WoodlandRegrowth.FaunaSeconds;
        if (deer.Home == 0) deer.Home = WoodlandRegrowth.Home(deer.Position.x,deer.Position.z,Cell);
    }

    public void Restock(float dt, Func<Vector3,bool> claimed)
    {
        if (dt <= 0) return;
        gone.Clear();
        bool refillStarter = false;
        foreach (var deer in Deer.Values)
        {
            if (!deer.Gone) continue;
            deer.RestockLeft = Math.Max(0,deer.RestockLeft-dt);
            if (deer.RestockLeft > 0) continue;
            if (claimed != null && claimed(deer.Position)) continue;
            gone.Add(deer.Id);
        }
        foreach (int id in gone)
        {
            var deer = Deer[id];
            if (deer.Home == 0) deer.Home = WoodlandRegrowth.Home(deer.Position.x,deer.Position.z,Cell);
            if (WoodlandRegrowth.NearClearing(layout,deer.Position)) refillStarter = true;
            spawned.Remove(deer.Home);
            Deer.Remove(id);
        }
        if (refillStarter) starter = false;
    }

    readonly List<int> gone = new();

    void TryStarter(Func<float,float,float> ground, Func<Vector3,bool> occupied, Func<Vector3,bool> claimed)
    {
        // Keep the first deer just inside the northern tree line of the starting glade.
        for (int i=0; i<16; i++)
        {
            float angle = 18+i*11;
            var offset = Quaternion.Euler(0,angle,0)*Vector3.forward*52;
            float x = offset.x, z = layout.ClearingZ+offset.z;
            if (Place(x,z,ground,occupied,claimed)) return;
        }
    }

    void SpawnCell(int x, int z, Func<float,float,float> ground, Func<Vector3,bool> occupied,
        Func<Vector3,bool> claimed)
    {
        long key = ((long)x<<32) ^ (uint)z;
        if (!spawned.Add(key)) return;
        var rng = new System.Random(layout.CellSeed(x,z) ^ 0x51ed);
        if (rng.Next(3) != 0) return;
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
        foreach (var other in Deer.Values)
            if (!other.Gone && (other.Position-point).sqrMagnitude < 18*18) return false;
        int id = nextId++;
        Deer[id] = new WoodlandDeer {
            Id = id, Position = point, Yaw = (id*47)%360, WanderLeft = 1+(id%4)*.4f,
            Home = WoodlandRegrowth.Home(x,z,Cell)
        };
        return true;
    }

    static Vector2Int WoodlandWorldCell(Vector3 pos) =>
        new(Mathf.FloorToInt(pos.x/Cell),Mathf.FloorToInt(pos.z/Cell));
}
