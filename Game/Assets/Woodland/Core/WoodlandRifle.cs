using System;

// Simple hunting rifle: bolt action, five rounds, faster and flatter than the pistol.
public static class WoodlandRifle
{
    public const float Damage = .92f, Speed = 240, Gravity = 0, Life = .85f;
    public const float FireInterval = 1.15f, ReloadSeconds = 2.4f;
    public const int Magazine = 5;
    public const float ScareRange = 42, BoarHear = 34;
}

public sealed class WoodlandCarbine
{
    public int Loaded;
    public double NextShot, ReloadUntil;

    public void Restore(int loaded)
    {
        Loaded = Math.Clamp(loaded,0,WoodlandRifle.Magazine);
        NextShot = ReloadUntil = 0;
    }

    public bool Reloading(double now) => now < ReloadUntil;

    public BagResult Reload(WoodlandInventory bag, double now)
    {
        if (bag.Equipped != Item.Rifle) return BagResult.Missing;
        if (Reloading(now)) return BagResult.Busy;
        if (Loaded >= WoodlandRifle.Magazine) return BagResult.Ok;
        int need = WoodlandRifle.Magazine-Loaded;
        int have = bag.Count(Item.RifleRound);
        if (have <= 0) return BagResult.Missing;
        int take = Math.Min(need,have);
        var spent = bag.Consume(Item.RifleRound,take);
        if (spent != BagResult.Ok) return spent;
        Loaded += take;
        ReloadUntil = now+WoodlandRifle.ReloadSeconds;
        return BagResult.Ok;
    }

    public BagResult Fire(WoodlandInventory bag, bool sprinting, double now)
    {
        if (sprinting) return BagResult.Busy;
        if (bag.Equipped != Item.Rifle) return BagResult.Missing;
        if (Reloading(now) || now < NextShot) return BagResult.Busy;
        if (Loaded <= 0)
        {
            if (bag.Count(Item.RifleRound) > 0) return Reload(bag,now);
            NextShot = now+WoodlandRifle.FireInterval;
            return BagResult.Busy;
        }
        Loaded--;
        NextShot = now+WoodlandRifle.FireInterval;
        return BagResult.Ok;
    }
}
