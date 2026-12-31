using System;
using System.Collections.Generic;
using UnityEngine;

// First firearm: a hunting pistol. The round leaves the muzzle and flies until it hits.
public static class WoodlandGun
{
    public const float Damage = .55f, Speed = 112, Gravity = 0, Life = .52f;
    public const float Range = 58, FireInterval = .32f, ReloadSeconds = 1.55f;
    public const int Magazine = 8;
    public const float PlayerRadius = .34f, PlayerHeight = 1.72f, CrouchHeight = 1.12f;
    public const float ScareRange = 26, BoarHear = 22;

    public static Vector3 Muzzle(Vector3 feet, float aim, float pitch, float lean, bool crouch)
    {
        var eye = WoodlandSight.Eye(feet,aim,lean,crouch);
        var dir = Quaternion.Euler(-pitch,aim,0)*Vector3.forward;
        return eye+dir*.42f;
    }

    // Held weapon muzzle, offset to the firing side so the round leaves the barrel.
    public static Vector3 BarrelMuzzle(Vector3 feet, float aim, float pitch, float lean, bool crouch, bool pistol)
    {
        var eye = WoodlandSight.Eye(feet,aim,lean,crouch);
        var dir = AimDir(aim,pitch);
        var right = Quaternion.Euler(0,aim,0)*Vector3.right;
        return eye+dir*(pistol ? .62f : .90f)+right*(pistol ? .07f : .16f);
    }

    public static Vector3 AimDir(float aim, float pitch) =>
        Quaternion.Euler(-pitch,aim,0)*Vector3.forward;

    // Cursor aim for bows and thrown weapons. Firearms use AimDir instead.
    public static Vector3 Toward(Vector3 from, Vector3 mark, float aim, float pitch)
    {
        var delta = mark-from;
        return delta.sqrMagnitude > 1e-6f ? delta.normalized : AimDir(aim,pitch);
    }

    public static bool HitsBody(Vector3 from, Vector3 to, Vector3 feet, float radius, float height) =>
        WoodlandVolley.Hits(from,to,feet,radius,height);
}

public sealed class WoodlandPistol
{
    public int Loaded;
    public bool Seated;
    public double NextShot, ReloadUntil;

    public void Restore(int loaded, bool seated = false)
    {
        Loaded = Math.Clamp(loaded,0,WoodlandGun.Magazine);
        if (Loaded > 0 || seated) Seated = true;
        NextShot = ReloadUntil = 0;
    }

    public void Clear()
    {
        Loaded = 0;
        Seated = false;
        NextShot = ReloadUntil = 0;
    }

    public bool Reloading(double now) => now < ReloadUntil;

    public BagResult Reload(WoodlandInventory bag, double now)
    {
        if (bag.Equipped != Item.Pistol) return BagResult.Missing;
        if (Reloading(now)) return BagResult.Busy;
        int next = Loaded;
        bool seated = Seated;
        var swapped = WoodlandArms.Swap(bag,Item.Pistol,ref next,ref seated);
        if (swapped != BagResult.Ok) return swapped;
        if (next == Loaded && Loaded >= WoodlandGun.Magazine) return BagResult.Ok;
        Loaded = next;
        Seated = seated;
        ReloadUntil = now+WoodlandGun.ReloadSeconds;
        return BagResult.Ok;
    }

    public BagResult Fire(WoodlandInventory bag, bool sprinting, double now)
    {
        if (sprinting) return BagResult.Busy;
        if (bag.Equipped != Item.Pistol) return BagResult.Missing;
        if (Reloading(now) || now < NextShot) return BagResult.Busy;
        if (Loaded <= 0)
        {
            if (bag.Rounds(Item.MagPistol) > 0) return Reload(bag,now);
            NextShot = now+WoodlandGun.FireInterval;
            return BagResult.Busy;
        }
        Loaded--;
        NextShot = now+WoodlandGun.FireInterval;
        return BagResult.Ok;
    }
}
