using System;

// Outdoor blast furnace. For now the left column turns wood into charcoal.
public sealed class WoodlandFurnace
{
    public const int Size = 9, Columns = 3, Input = 0, Fuel = 3, Output = 6;
    public const float CharSeconds = 12, BranchSeconds = 30, WoodSeconds = 60, CharcoalSeconds = 90;
    internal readonly ItemStack[] Slots = new ItemStack[Size];
    public float Burn { get; private set; }
    public float Cook { get; private set; }
    public bool Lit { get; private set; }
    public ItemStack this[int index] => Slots[index];
    public bool Burning => Lit && Ready() && (Burn > 0 || FuelItem(Slots[Fuel].Kind) && Slots[Fuel].Count > 0);

    public void Restore(ItemStack[] saved) => Restore(saved,0,0,false);

    public void Restore(ItemStack[] saved, float burn, float cook, bool lit)
    {
        Array.Clear(Slots,0,Slots.Length);
        if (saved != null)
        {
            // Older furnaces stored four inputs, one fuel slot and three outputs.
            if (saved.Length == 8)
            {
                Slots[0] = saved[0];
                Slots[1] = saved[1];
                Slots[2] = saved[2];
                Slots[4] = saved[3];
                Slots[Fuel] = saved[4];
                Slots[6] = saved[5];
                Slots[7] = saved[6];
                Slots[8] = saved[7];
            }
            else
                for (int i=0; i<Size && i<saved.Length; i++)
                    Slots[i] = saved[i];
        }
        Burn = Math.Max(0,burn);
        Cook = Math.Max(0,cook);
        Lit = lit && Ready() && (Burn > 0 || FuelItem(Slots[Fuel].Kind) && Slots[Fuel].Count > 0);
        if (!Ready()) Cook = 0;
    }

    public static bool InputSlot(int slot) => slot == Input;
    public static bool FuelSlot(int slot) => slot == Fuel;
    public static bool OutputSlot(int slot) => slot == Output;
    public static bool OpenSlot(int slot) => InputSlot(slot) || FuelSlot(slot) || OutputSlot(slot);
    public static bool FuelItem(Item item) => BurnSeconds(item) > 0;
    public static float BurnSeconds(Item item) => item switch
    {
        Item.Branch => BranchSeconds,
        Item.Wood => WoodSeconds,
        Item.Charcoal => CharcoalSeconds,
        _ => 0
    };
    public static bool Allows(int slot, Item item) => item != Item.None && slot switch
    {
        Input => item == Item.Wood,
        Fuel => FuelItem(item),
        Output => item == Item.Charcoal,
        _ => false
    };

    public bool Tick(float seconds)
    {
        if (seconds <= 0) return false;
        bool changed = false;
        bool lit = Lit;
        float left = seconds;
        while (left > 0)
        {
            if (!Ready())
            {
                Cook = 0;
                Lit = false;
                break;
            }
            if (Burn <= 0 && !TakeFuel())
            {
                Lit = false;
                break;
            }
            Lit = true;
            float step = Math.Min(left,Burn);
            Burn -= step;
            left -= step;
            Cook += step;
            if (Cook >= CharSeconds)
            {
                FinishChar();
                Cook = 0;
                changed = true;
            }
        }
        if (!Ready())
        {
            Cook = 0;
            Lit = false;
        }
        else if (Burn <= 0 && !(FuelItem(Slots[Fuel].Kind) && Slots[Fuel].Count > 0))
            Lit = false;
        return changed || lit != Lit;
    }

    bool TakeFuel()
    {
        var fuel = Slots[Fuel];
        float burn = BurnSeconds(fuel.Kind);
        if (burn <= 0 || fuel.Count == 0) return false;
        Slots[Fuel] = fuel.Less(1);
        Burn = burn;
        return true;
    }

    bool Ready()
    {
        var raw = Slots[Input];
        if (raw.Kind != Item.Wood || raw.Count == 0) return false;
        var done = Slots[Output];
        return done.Count == 0 || done.Kind == Item.Charcoal && done.Count < ItemStack.Limit(Item.Charcoal);
    }

    void FinishChar()
    {
        Slots[Input] = Slots[Input].Less(1);
        var done = Slots[Output];
        Slots[Output] = new ItemStack(Item.Charcoal,done.Count+1);
    }
}
