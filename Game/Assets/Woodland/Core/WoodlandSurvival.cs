using System;
using System.Collections.Generic;

// Server simulation seconds. Keep the clock in double precision over long sessions.
public sealed class WoodlandSurvival
{
    public const double FullSeconds = 30 * 60, BerrySeconds = 3 * 60, CookedBerrySeconds = 5 * 60, StarveSeconds = 120;
    public const double MushroomSeconds = 4 * 60, CookedMushroomSeconds = 7 * 60;
    public const double MeatSeconds = 6 * 60, CookedMeatSeconds = 10 * 60;
    public const double CornSeconds = 5 * 60;
    public const double BandageHeal = .25;
    public double Food { get; private set; } = FullSeconds;
    public double Health { get; private set; } = 1;
    public double Stamina { get; private set; } = 1;
    public bool Alive => Health > 0;
    public bool Sprinting { get; private set; }
    bool exhausted;

    public void Tick(double seconds, bool moving, bool wantsSprint, bool freezeFood = false, bool infiniteStamina = false)
    {
        if (!Alive) return;
        if (moving && !freezeFood)
        {
            double hungry = Math.Max(0,seconds-Food);
            Food = Math.Max(0,Food-seconds);
            Health = Math.Max(0,Health-hungry/StarveSeconds);
        }
        if (infiniteStamina)
        {
            Stamina = 1;
            exhausted = false;
            Sprinting = Alive && wantsSprint;
            return;
        }
        Sprinting = Alive && wantsSprint && !exhausted;
        Stamina = Math.Clamp(Stamina + (Sprinting ? -seconds/4.5 : seconds/3.2),0,1);
        if (Stamina == 0) exhausted = true;
        if (Stamina >= .25) exhausted = false;
    }

    public bool Hurt(double amount)
    {
        if (!Alive || amount <= 0) return false;
        Health = Math.Max(0,Health-amount);
        return true;
    }

    public BagResult Activate(WoodlandInventory bag, int key, bool moving = false)
    {
        if (!Alive || (uint)key >= WoodlandInventory.Columns) return BagResult.Gone;
        if (bag[WoodlandInventory.Cursor].Count > 0) return BagResult.PutAway;
        bag.Edit(BagAction.Select,0,key);
        if (bag.Equipped == Item.Bandage)
        {
            if (moving) return BagResult.NeedStill;
            if (Health >= 1) return BagResult.Healthy;
            bag.Drop(bag.Selected,false);
            Health = Math.Min(1,Health+BandageHeal);
            return BagResult.Healed;
        }
        double meal = bag.Equipped switch
        {
            Item.CookedMeat => CookedMeatSeconds,
            Item.Meat => MeatSeconds,
            Item.CookedMushrooms => CookedMushroomSeconds,
            Item.Mushrooms => MushroomSeconds,
            Item.CookedBerries => CookedBerrySeconds,
            Item.Berries => BerrySeconds,
            Item.Corn => CornSeconds,
            _ => 0
        };
        if (meal <= 0) return BagResult.Ok;
        if (Food >= FullSeconds) return BagResult.Sated;
        bag.Drop(bag.Selected,false);
        Food = Math.Min(FullSeconds,Food+meal);
        return BagResult.Ate;
    }

    public bool Respawn()
    {
        if (Alive) return false;
        Health = Stamina = 1;
        Food = FullSeconds * .25;
        exhausted = Sprinting = false;
        return true;
    }

    public bool Exhausted => exhausted;

    public void Restore(double food, double health, double stamina, bool spent)
    {
        Food = Math.Clamp(food,0,FullSeconds);
        Health = Math.Clamp(health,0,1);
        Stamina = Math.Clamp(stamina,0,1);
        exhausted = spent;
        Sprinting = false;
    }
}

public sealed class WoodlandLoot
{
    public const double Lifetime = 10 * 60;
    readonly List<ItemStack> stacks = new();
    readonly double expires;
    public bool Empty => stacks.Count == 0;
    public bool Expired(double now) => now >= expires;

    public WoodlandLoot(WoodlandInventory inventory, double now)
    {
        expires = now + Lifetime;
        for (int i=0; i<=WoodlandInventory.Cursor; i++)
        {
            var stack = inventory.Drop(i,true);
            if (stack.Count > 0) stacks.Add(stack);
        }
    }

    public WoodlandLoot(ItemStack[] saved, double now, double remaining)
    {
        expires = now + Math.Max(0,remaining);
        if (saved == null) return;
        foreach (var stack in saved)
            if (stack.Count > 0) stacks.Add(stack);
    }

    public ItemStack[] Contents
    {
        get
        {
            var copy = new ItemStack[stacks.Count];
            stacks.CopyTo(copy);
            return copy;
        }
    }
    public double Remaining(double now) => Math.Max(0,expires-now);

    public BagResult Take(WoodlandInventory inventory, double now)
    {
        if (Empty || Expired(now)) return BagResult.Gone;
        if (inventory[WoodlandInventory.Cursor].Count > 0) return BagResult.PutAway;
        int before = stacks.Count;
        for (int i=stacks.Count-1; i>=0; i--)
            if (inventory.Receive(stacks[i]) == BagResult.Ok) stacks.RemoveAt(i);
        return before == stacks.Count ? BagResult.Full : Empty ? BagResult.Looted : BagResult.Partial;
    }
}
