using System;

// Campfire, large fire and grill. Fuel burns only while lit; cooking needs a burning fire.
public sealed class WoodlandHearth
{
    public const int Size = 3, Input = 0, Fuel = 1, Output = 2;
    public const float WoodSeconds = 60, CookSeconds = 8;
    internal readonly ItemStack[] Slots = new ItemStack[Size];
    public float Burn { get; private set; }
    public float Cook { get; private set; }
    public bool Lit { get; private set; }
    public ItemStack this[int index] => Slots[index];
    public bool Burning => Lit && (Burn > 0 || Slots[Fuel].Count > 0);

    public void Restore(ItemStack[] saved, float burn, float cook, bool lit)
    {
        Array.Clear(Slots,0,Slots.Length);
        if (saved != null)
            for (int i=0; i<Size && i<saved.Length; i++)
                Slots[i] = saved[i];
        Burn = Math.Max(0,burn);
        Cook = Math.Max(0,cook);
        Lit = lit && (Burn > 0 || Slots[Fuel].Count > 0);
        if (!Lit) Cook = 0;
    }

    public static bool Cookable(Item item) => item is Item.Berries or Item.Mushrooms or Item.Meat;
    public static Item Product(Item item) => item switch
    {
        Item.Berries => Item.CookedBerries,
        Item.Mushrooms => Item.CookedMushrooms,
        Item.Meat => Item.CookedMeat,
        _ => Item.None
    };
    public static bool Allows(int slot, Item item) => slot switch
    {
        Input => Cookable(item),
        Fuel => item == Item.Wood,
        Output => item is Item.CookedBerries or Item.CookedMushrooms or Item.CookedMeat,
        _ => false
    };

    public bool Toggle()
    {
        if (Lit) { Lit = false; return true; }
        if (Burn <= 0 && Slots[Fuel].Count == 0) return false;
        Lit = true;
        if (Burn <= 0) TakeFuel();
        return true;
    }

    public bool Tick(float seconds)
    {
        if (!Lit || seconds <= 0) return false;
        bool changed = false;
        float left = seconds;
        while (left > 0 && Lit)
        {
            if (Burn <= 0 && !TakeFuel())
            {
                Lit = false;
                Cook = 0;
                return true;
            }
            float step = Math.Min(left,Burn);
            Burn -= step;
            left -= step;
            if (Ready())
            {
                Cook += step;
                if (Cook >= CookSeconds)
                {
                    FinishCook();
                    Cook = 0;
                    changed = true;
                }
            }
            else Cook = 0;
        }
        if (Burn <= 0 && Slots[Fuel].Count == 0)
        {
            Lit = false;
            Cook = 0;
            changed = true;
        }
        return changed;
    }

    bool TakeFuel()
    {
        if (Slots[Fuel].Kind != Item.Wood || Slots[Fuel].Count == 0) return false;
        Slots[Fuel] = Slots[Fuel].Less(1);
        Burn = WoodSeconds;
        return true;
    }

    bool Ready()
    {
        var raw = Slots[Input];
        if (!Cookable(raw.Kind) || raw.Count == 0) return false;
        var product = Product(raw.Kind);
        var done = Slots[Output];
        return done.Count == 0 || done.Kind == product && done.Count < ItemStack.Limit(product);
    }

    void FinishCook()
    {
        var raw = Slots[Input];
        var product = Product(raw.Kind);
        Slots[Input] = raw.Less(1);
        var done = Slots[Output];
        Slots[Output] = new ItemStack(product,done.Count+1);
    }
}
