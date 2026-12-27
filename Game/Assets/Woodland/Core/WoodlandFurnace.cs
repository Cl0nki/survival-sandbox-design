using System;

// Outdoor blast furnace. Slots hold items; smelting stays off for now.
public sealed class WoodlandFurnace
{
    public const int Size = 8, Inputs = 4, Fuel = 4, Outputs = 3, Output = 5;
    internal readonly ItemStack[] Slots = new ItemStack[Size];
    public ItemStack this[int index] => Slots[index];

    public void Restore(ItemStack[] saved)
    {
        Array.Clear(Slots,0,Slots.Length);
        if (saved == null) return;
        for (int i=0; i<Size && i<saved.Length; i++)
            Slots[i] = saved[i];
    }

    public static bool InputSlot(int slot) => (uint)slot < Inputs;
    public static bool OutputSlot(int slot) => slot >= Output && slot < Size;
    public static bool Allows(int slot, Item item) => item != Item.None && slot switch
    {
        Fuel => item == Item.Wood,
        _ => InputSlot(slot) || OutputSlot(slot)
    };
}
