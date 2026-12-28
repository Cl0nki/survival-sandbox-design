using System;
using System.Collections.Generic;
using UnityEngine;

// Bow shots fly straight along the aim. Draw time sets launch speed and range.
public static class WoodlandBow
{
    public const float Damage = .5f, Speed = 38, MinSpeed = 14, Gravity = 0, Loft = 0;
    public const float Life = 1.6f, SpawnHeight = 1.18f, CrouchHeight = .82f, Muzzle = .45f;
    public const float DrawTime = .48f, MinDraw = .2f, NockDelay = .32f;
    public const float DeerRadius = .5f, DeerHeight = 1.15f, BoarRadius = .58f, BoarHeight = 1.05f;
    public const float BunnyRadius = .32f, BunnyHeight = .58f;
    public const float PlayerRadius = .34f, PlayerHeight = 1.72f, PlayerCrouch = 1.12f;

    public static float LaunchSpeed(float draw)
    {
        float t = Mathf.InverseLerp(MinDraw,1,Mathf.Clamp01(draw));
        return Mathf.Lerp(MinSpeed,Speed,t);
    }
}

public sealed class WoodlandArrow
{
    public int Id, Owner;
    public Vector3 Position, Velocity;
    public float Age, Damage, Gravity, Life, Blast;
    public bool Gone, Bullet, Rifle, Impact, Flesh, Explosive, Smoke, Stun, Fire;
    public byte Kind;
}

public sealed class WoodlandVolley
{
    public readonly Dictionary<int,WoodlandArrow> Flying = new();
    public readonly Dictionary<int,WoodlandArrow> Spent = new();
    readonly List<int> spent = new();
    int nextId = 1;

    public WoodlandArrow Get(int id) => Flying.TryGetValue(id,out var arrow) && !arrow.Gone ? arrow : null;

    public BagResult Fire(WoodlandInventory bag, int owner, Vector3 player, float aim, bool sprinting, double now,
        out WoodlandArrow arrow) =>
        Fire(bag,owner,player,aim,WoodlandBow.Loft,Vector3.zero,false,sprinting,now,1,out arrow);

    public BagResult Fire(WoodlandInventory bag, int owner, Vector3 player, float aim, float pitch, Vector3 lean,
        bool crouch, bool sprinting, double now, out WoodlandArrow arrow) =>
        Fire(bag,owner,player,aim,pitch,lean,crouch,sprinting,now,1,out arrow);

    public BagResult Fire(WoodlandInventory bag, int owner, Vector3 player, float aim, float pitch, Vector3 lean,
        bool crouch, bool sprinting, double now, float draw, out WoodlandArrow arrow) =>
        Fire(bag,owner,player,aim,pitch,lean,crouch,sprinting,now,draw,default,false,out arrow);

    public BagResult Fire(WoodlandInventory bag, int owner, Vector3 player, float aim, float pitch, Vector3 lean,
        bool crouch, bool sprinting, double now, float draw, Vector3 mark, bool aimed, out WoodlandArrow arrow)
    {
        arrow = null;
        if (sprinting) return BagResult.Busy;
        if (bag.Equipped != Item.Bow) return BagResult.Missing;
        if (draw < WoodlandBow.MinDraw) return BagResult.Missing;
        if (bag.Count(Item.Arrow) < 1) return BagResult.Missing;
        var swing = bag.Swing(now);
        if (swing != BagResult.Ok) return swing;
        var spentArrow = bag.Consume(Item.Arrow,1);
        if (spentArrow != BagResult.Ok) return spentArrow;
        float height = crouch ? WoodlandBow.CrouchHeight : WoodlandBow.SpawnHeight;
        var origin = player+Vector3.up*height+lean;
        var dir = aimed ? WoodlandGun.Toward(origin,mark,aim,pitch) : Quaternion.Euler(-pitch,aim,0)*Vector3.forward;
        var from = origin+dir*WoodlandBow.Muzzle;
        if (aimed) dir = WoodlandGun.Toward(from,mark,aim,pitch);
        arrow = new WoodlandArrow {
            Id = nextId++, Owner = owner,
            Position = from,
            Velocity = dir*WoodlandBow.LaunchSpeed(draw),
            Damage = WoodlandBow.Damage, Gravity = WoodlandBow.Gravity, Life = WoodlandBow.Life
        };
        Flying[arrow.Id] = arrow;
        return BagResult.Ok;
    }

    public WoodlandArrow Launch(int owner, Vector3 from, Vector3 dir) =>
        Launch(owner,from,dir,WoodlandGun.Speed,WoodlandGun.Damage,WoodlandGun.Gravity,WoodlandGun.Life);

    public WoodlandArrow Launch(int owner, Vector3 from, Vector3 dir, float speed, float damage, float gravity, float life, bool rifle = false) =>
        Launch(owner,from,dir,speed,damage,gravity,life,rifle || speed >= WoodlandRifle.Speed-.1f ? (byte)2 : (byte)1,0,false,false,false,false);

    public WoodlandArrow Launch(int owner, Vector3 from, Vector3 dir, float speed, float damage, float gravity, float life,
        byte kind, float blast, bool explosive, bool smoke, bool stun, bool fire)
    {
        var shot = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector3.forward;
        var round = new WoodlandArrow {
            Id = nextId++, Owner = owner, Bullet = WoodlandArms.BulletFlight(kind),
            Rifle = kind is WoodlandArms.FlightRifle or WoodlandArms.FlightAssault or WoodlandArms.FlightMg or WoodlandArms.FlightSlug,
            Position = from, Velocity = shot*speed,
            Damage = damage, Gravity = gravity, Life = life, Kind = kind,
            Blast = blast, Explosive = explosive, Smoke = smoke, Stun = stun, Fire = fire
        };
        Flying[round.Id] = round;
        return round;
    }

    public void Tick(float dt, Func<float,float,float> ground, Func<Vector3,Vector3,bool> blocked,
        WoodlandHerd herd, WoodlandSounder sounder, Func<int,Vector3,Vector3,float,bool> players = null,
        WoodlandWarren warren = null, System.Func<Vector3,Vector3,float,bool> targets = null,
        System.Action<WoodlandArrow> burst = null)
    {
        if (dt <= 0) return;
        Spent.Clear();
        spent.Clear();
        foreach (var arrow in Flying.Values)
        {
            if (arrow.Gone) { spent.Add(arrow.Id); continue; }
            arrow.Age += dt;
            arrow.Velocity += Vector3.down*arrow.Gravity*dt;
            var next = arrow.Position+arrow.Velocity*dt;
            if (blocked != null && blocked(arrow.Position,next))
            {
                Finish(arrow,next,false);
                if (arrow.Explosive) burst?.Invoke(arrow);
                spent.Add(arrow.Id);
                continue;
            }
            if (Hit(arrow,arrow.Position,next,herd,sounder,warren) ||
                players != null && players(arrow.Owner,arrow.Position,next,arrow.Damage) ||
                targets != null && targets(arrow.Position,next,arrow.Damage))
            {
                Finish(arrow,next,true);
                if (arrow.Explosive) burst?.Invoke(arrow);
                spent.Add(arrow.Id);
                continue;
            }
            float floor = ground(next.x,next.z)+.03f;
            if (next.y <= floor || arrow.Age >= arrow.Life)
            {
                Finish(arrow,next,false);
                if (arrow.Explosive) burst?.Invoke(arrow);
                spent.Add(arrow.Id);
                continue;
            }
            arrow.Position = next;
        }
        foreach (int id in spent)
        {
            if (Flying.TryGetValue(id,out var arrow)) Spent[id] = arrow;
            Flying.Remove(id);
        }
    }

    static void Finish(WoodlandArrow arrow, Vector3 point, bool flesh)
    {
        arrow.Position = point;
        arrow.Gone = true;
        arrow.Impact = true;
        arrow.Flesh = flesh;
    }

    static bool Hit(WoodlandArrow arrow, Vector3 from, Vector3 to, WoodlandHerd herd, WoodlandSounder sounder,
        WoodlandWarren warren)
    {
        if (herd != null)
            foreach (var deer in herd.Deer.Values)
                if (!deer.Dead && !deer.Gone && Hits(from,to,deer.Position,WoodlandBow.DeerRadius,WoodlandBow.DeerHeight))
                {
                    deer.Hurt(arrow.Damage);
                    return true;
                }
        if (sounder != null)
            foreach (var boar in sounder.Boars.Values)
                if (!boar.Dead && !boar.Gone && Hits(from,to,boar.Position,WoodlandBow.BoarRadius,WoodlandBow.BoarHeight))
                {
                    boar.Hurt(arrow.Damage);
                    return true;
                }
        if (warren != null)
            foreach (var bunny in warren.Bunnies.Values)
                if (!bunny.Dead && !bunny.Gone && Hits(from,to,bunny.Position,WoodlandBow.BunnyRadius,WoodlandBow.BunnyHeight))
                {
                    bunny.Hurt(arrow.Damage);
                    return true;
                }
        return false;
    }

    public static bool Hits(Vector3 from, Vector3 to, Vector3 feet, float radius, float height)
    {
        var delta = to-from;
        var flat = new Vector3(delta.x,0,delta.z);
        float span = flat.sqrMagnitude;
        float t = span < 1e-8f ? 0 : Mathf.Clamp01(((feet.x-from.x)*flat.x+(feet.z-from.z)*flat.z)/span);
        var point = from+delta*t;
        float dx = point.x-feet.x, dz = point.z-feet.z;
        return dx*dx+dz*dz <= radius*radius && point.y >= feet.y+.12f && point.y <= feet.y+height;
    }
}
