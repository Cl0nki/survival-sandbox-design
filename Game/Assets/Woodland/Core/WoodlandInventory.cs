using System;
using System.Collections.Generic;

public enum Item : byte { None, Pebble, Branch, Fibre, Berries, Wood, Stone, Axe, Pick, StoneTool, Handle, Torch, CookedBerries, Bandage, Meat, CookedMeat, Bow, Spear, Arrow, Pistol, Bullet, Mushrooms, CookedMushrooms, Rifle, RifleRound, ArmyPistol, CivilianPistol, PolicePistol, Revolver, ArmyShotgun, PoliceShotgun, PumpShotgun, AssaultShotgun, ArmySmg, CivilianSmg, PoliceSmg, SpecialSmg, TacticalSmg, Rifle545, Rifle556, Rifle556Proto, Rifle939, Bullpup, ArmySniper, PoliceSniper, PrecisionSniper, HeavySniper, Lmg, Hmg, RocketLauncher, RocketLauncherB, CombatAxe, CombatKnife, FlickKnife, Karambit, Kukri, Machete, ThrowingKnife, Bayonet545, Bayonet556, SapperShovel, SapperShovelB, FragGrenade, SmokeGrenade, StunGrenade, Molotov, C4, AntiTankMine, InfantryMine, Rocket, Ammo380, Ammo357, Ammo45, Ammo57, Ammo545, Ammo556, Ammo762, Ammo939, Ammo300, Ammo50, Buckshot, Slug, MagPistol, MagRifle, MagArmyPistol, MagCivilianPistol, MagPolicePistol, MagAssaultShotgun, MagArmySmg, MagPoliceSmg, MagSpecialSmg, MagTacticalSmg, MagRifle545, MagRifle556, MagRifle939, MagBullpup, MagArmySniper, MagPoliceSniper, MagPrecisionSniper, MagHeavySniper, Charcoal, Laser, Planter, BerrySeed, Fertilizer, Corn, CornSeed, CoffeeBean, CoffeeSeed, WallTorch }
public enum BagAction : byte { Take, Harvest, Select, Click, Split, Gather, Transfer, Swap, Close, Drop, DropStack, Respawn, Craft, Strike, Butcher, Shoot, Swing, Cheat, Reload, Accessory, Salvage, TakeAll, FarmCheat, Spawn }
public enum BagResult : byte { Ok, Full, Gone, TooFar, NeedAxe, NeedPick, PutAway, Ate, Sated, Looted, Partial, Missing, Busy, ChestFull, Healed, NeedStill, Healthy, Obstructed, InvalidAccessory, AccessoryOccupied }

// Only the slots paid for at cast start can be collected at completion.
public struct WoodlandLootCast
{
    public const float SecondsPerSlot = 1f;
    public int Container { get; private set; }
    public uint Mask { get; private set; }
    public float Duration { get; private set; }
    public double Finish { get; private set; }
    public bool Active => Container != 0;
    public float Remaining(double now) => Active ? (float)Math.Max(0,Finish-now) : 0;
    public bool Ready(double now) => Active && now >= Finish;

    public static uint Occupied(WoodlandChest chest, WoodlandHearth hearth, WoodlandFurnace furnace)
    {
        var source = chest?.Slots ?? hearth?.Slots ?? furnace?.Slots;
        uint mask = 0;
        if (source != null)
            for (int i=0; i<source.Length; i++) if (source[i].Count != 0) mask |= 1u << i;
        return mask;
    }

    public bool Begin(int container,uint mask,bool ownTerritory,double now)
    {
        if (Active || ownTerritory || container == 0 || mask == 0) return false;
        int count = 0;
        for (uint bits=mask; bits!=0; bits &= bits-1) count++;
        Container = container;
        Mask = mask;
        Duration = count*SecondsPerSlot;
        Finish = now+Duration;
        return true;
    }

    public void Cancel() => this = default;
}

public static class WoodlandAccessories
{
    static readonly Dictionary<Item,Item[]> compatible = new();
    public static bool HasSlot(Item weapon) => weapon != Item.Bow &&
        (weapon == Item.Spear || WoodlandArms.Known(weapon));
    public static bool Fits(Item weapon,Item accessory) =>
        HasSlot(weapon) && accessory != Item.None &&
        ItemStack.Limit(weapon) == 1 && (accessory == Item.Laser ? WoodlandArms.Firearm(weapon) :
        compatible.TryGetValue(accessory,out var weapons) && Array.IndexOf(weapons,weapon) >= 0);

    public static bool LaserActive(ItemStack weapon,bool aiming) => aiming && weapon.Accessory == Item.Laser && Fits(weapon.Kind,Item.Laser);
}

public readonly struct ItemStack
{
    public readonly Item Kind;
    public readonly byte Count;
    public readonly Item Accessory;
    public ItemStack(Item kind, int count, Item accessory = Item.None)
    {
        if (count < 0 || count > Limit(kind)) throw new ArgumentOutOfRangeException(nameof(count));
        if (count > 0 && accessory != Item.None && (count != 1 || !WoodlandAccessories.Fits(kind,accessory)))
            throw new ArgumentException("Incompatible weapon accessory",nameof(accessory));
        Kind = count == 0 ? Item.None : kind;
        Count = (byte)count;
        Accessory = count == 0 ? Item.None : accessory;
    }

    public static int Limit(Item kind) => kind switch {
        Item.Axe or Item.Pick or Item.StoneTool or Item.Bow or Item.Spear or Item.Laser or Item.Planter => 1,
        Item.Berries or Item.CookedBerries or Item.Mushrooms or Item.CookedMushrooms or Item.Meat or Item.CookedMeat or Item.Arrow or Item.Corn or Item.CoffeeBean => 20,
        _ when WoodlandArms.Stack(kind) > 0 => WoodlandArms.Stack(kind),
        Item.Torch or Item.WallTorch or Item.Bandage => 5,
        Item.Fibre or Item.Branch or Item.Wood or Item.Stone or Item.Handle or Item.Charcoal or Item.BerrySeed or Item.CornSeed or Item.CoffeeSeed or Item.Fertilizer => 50,
        Item.Pebble => 50,
        _ => 0
    };

    public int Fill => WoodlandArms.MagItem(Kind) ? System.Math.Max(0,Count-1) : Count;
    public bool Whole => WoodlandArms.MagItem(Kind) || Limit(Kind) <= 1;
    public int Space(Item kind) => WoodlandArms.MagItem(kind)
        ? (Kind == Item.None ? Limit(kind) : 0)
        : Kind == Item.None || Kind == kind ? Limit(kind) - Count : 0;
    public ItemStack WithCount(int count) => new(Kind,count,Accessory);
    public ItemStack Less(int count) => WithCount(Count-count);
    public ItemStack WithAccessory(Item accessory) => new(Kind,Count,accessory);
    public bool Same(ItemStack other) => Kind == other.Kind && Count == other.Count && Accessory == other.Accessory;
}

public sealed class WoodlandChest
{
    public const int Size = 20, Start = WoodlandInventory.Cursor+1;
    internal readonly ItemStack[] Slots = new ItemStack[Size];
    public ItemStack this[int index] => Slots[index];

    public ItemStack[] Dump()
    {
        var copy = new ItemStack[Size];
        Array.Copy(Slots,copy,Size);
        return copy;
    }

    public void Load(ItemStack[] saved)
    {
        Array.Clear(Slots,0,Slots.Length);
        if (saved == null) return;
        Array.Copy(saved,Slots,Math.Min(saved.Length,Slots.Length));
    }

    public bool Empty
    {
        get
        {
            for (int i=0; i<Size; i++)
                if (Slots[i].Count > 0) return false;
            return true;
        }
    }

    // Range crate: full stacks of arrows, pistol rounds and rifle rounds.
    public void FillAmmo()
    {
        Array.Clear(Slots,0,Slots.Length);
        int slot = 0;
        void Put(Item kind, int stacks)
        {
            for (int n=0; n<stacks && slot<Size; n++)
                Slots[slot++] = new ItemStack(kind,ItemStack.Limit(kind));
        }
        foreach (var kind in WoodlandArms.RangeAmmo)
            Put(kind,1);
        Put(Item.Bullet,2);
        Put(Item.Arrow,2);
    }

    public void FillAmmo(Item[] kinds)
    {
        if (kinds == null || kinds.Length == 0)
        {
            FillAmmo();
            return;
        }
        Array.Clear(Slots,0,Slots.Length);
        int slot = 0;
        void Put(Item kind)
        {
            if (slot < Size) Slots[slot++] = new ItemStack(kind,ItemStack.Limit(kind));
        }
        foreach (var kind in kinds) Put(kind);
        for (int i=0; slot<Size; i++) Put(kinds[i%kinds.Length]);
    }
}

// The cursor belongs to the server too. Always reserve enough space to put it back.
public sealed class WoodlandInventory
{
    public const int Columns = 10, Bar = 3*Columns, Size = Bar+Columns, Cursor = Size;
    readonly ItemStack[] slots = new ItemStack[Size+1];
    int origin;
    public int Selected { get; private set; } = Bar;
    public Item Equipped => slots[Selected].Kind;
    public ItemStack this[int index] => slots[index];

    public ItemStack[] Dump()
    {
        var copy = new ItemStack[Size+1];
        Array.Copy(slots,copy,copy.Length);
        return copy;
    }

    public void Load(ItemStack[] saved, int selected)
    {
        Array.Clear(slots,0,slots.Length);
        origin = 0;
        if (saved != null)
            Array.Copy(saved,slots,Math.Min(saved.Length,slots.Length));
        Selected = selected >= 0 && selected < Size ? selected : Bar;
    }
    public const float StrikeInterval = .65f;
    public double NextStrike { get; private set; }

    // The server resolves a scheduled tool strike at the animation's contact
    // frame. Keep the cooldown anchored to the beginning of that same swing.
    public void CompleteToolSwing(double end) => NextStrike = end;

    public BagResult Swing(double now)
    {
        if (now < NextStrike) return BagResult.Busy;
        NextStrike = now+WoodlandMelee.Interval(Equipped);
        return BagResult.Ok;
    }

    public BagResult Strike(Item tool, ref ItemStack remaining, double now) =>
        Strike(tool,ref remaining,Item.None,now);

    public BagResult Strike(Item tool, ref ItemStack remaining, Item extra, double now)
    {
        if (now < NextStrike) return BagResult.Busy;
        if (remaining.Count == 0 || tool is not (Item.Axe or Item.Pick)) return BagResult.Gone;
        var result = extra == Item.None
            ? Receive(new ItemStack(remaining.Kind,1),tool)
            : Receive(new ItemStack(remaining.Kind,1),new ItemStack(extra,1),tool);
        if (result != BagResult.Ok) return result;
        remaining = remaining.Less(1);
        NextStrike = now+StrikeInterval;
        return BagResult.Ok;
    }

    // Stage the entire exchange so a full bag, moved ingredients or an occupied
    // cursor cannot destroy materials. Consumed stacks may free the result slot.
    internal BagResult Craft(WoodlandRecipes.Recipe recipe, bool commit)
    {
        var staged = new WoodlandInventory();
        Array.Copy(slots,staged.slots,Size);
        if (WoodlandBuildCatalog.ChargeMaterials)
        foreach (var cost in recipe.Costs)
        {
            int needed = cost.Amount;
            for (int i=0; i<Size && needed>0; i++)
            {
                ref var slot = ref staged.slots[i];
                if (slot.Kind != cost.Kind) continue;
                int used = Math.Min(needed,slot.Count);
                slot = slot.Less(used);
                needed -= used;
            }
            if (needed != 0) return BagResult.Missing;
        }
        if (recipe.RequiredTool != Item.None && !Array.Exists(staged.slots,s => s.Kind == recipe.RequiredTool))
            return BagResult.Missing;
        var result = staged.Receive(new ItemStack(recipe.Output,recipe.Yield));
        if (result != BagResult.Ok) return result;
        var held = slots[Cursor];
        if (held.Count > 0 && staged.Free(held.Kind) < held.Count) return BagResult.PutAway;
        if (commit) Array.Copy(staged.slots,slots,Size);
        return BagResult.Ok;
    }

    int Free(Item kind)
    {
        int free = 0;
        for (int i=0; i<Size; i++) free += slots[i].Space(kind);
        return free;
    }

    static void Move(ref ItemStack from, ref ItemStack to, int limit)
    {
        int amount = Math.Min(limit,Math.Min(from.Count,to.Space(from.Kind)));
        if (amount == 0) return;
        to = to.Count == 0 ? from.WithCount(amount) : to.WithCount(to.Count+amount);
        from = from.Less(amount);
    }

    static void Store(ref ItemStack stack, ItemStack[] slots, int start, int end)
    {
        // Top up existing stacks before using empty slots.
        for (int pass=0; pass<2; pass++)
        for (int i=start; i<end && stack.Count>0; i++)
            if ((slots[i].Count == 0) == (pass == 1)) Move(ref stack,ref slots[i],stack.Count);
    }

    public int Count(Item kind)
    {
        int total = 0;
        for (int i=0; i<Size; i++)
            if (slots[i].Kind == kind) total += slots[i].Count;
        return total;
    }

    public int Holds(Item kind)
    {
        int total = 0;
        for (int i=0; i<Size; i++)
            if (slots[i].Kind == kind) total++;
        return total;
    }

    public int Rounds(Item mag)
    {
        int total = 0;
        for (int i=0; i<Size; i++)
            if (slots[i].Kind == mag) total += slots[i].Fill;
        return total;
    }

    internal void Replace(int index, ItemStack stack)
    {
        if ((uint)index < Size) slots[index] = stack;
    }

    public BagResult Stow(ItemStack stack)
    {
        if (Free(stack.Kind) < stack.Count) return BagResult.Full;
        Store(ref stack,slots,0,Size);
        return BagResult.Ok;
    }

    // Take as much as fits, never discard unfinished stacks or split magazines.
    public BagResult TakeAll(WoodlandChest chest,uint paidSlots = uint.MaxValue) => TakeAll(chest?.Slots,paidSlots);
    public BagResult TakeAll(WoodlandHearth hearth,uint paidSlots = uint.MaxValue) => TakeAll(hearth?.Slots,paidSlots);
    public BagResult TakeAll(WoodlandFurnace furnace,uint paidSlots = uint.MaxValue) => TakeAll(furnace?.Slots,paidSlots);
    BagResult TakeAll(ItemStack[] source,uint paidSlots)
    {
        if (source == null) return BagResult.Gone;
        if (slots[Cursor].Count != 0) return BagResult.PutAway;
        bool moved = false, left = false;
        for (int i=0; i<source.Length; i++)
        {
            int before = source[i].Count;
            if (before == 0) continue;
            if ((paidSlots & (1u << i)) == 0) { left = true; continue; }
            if (!source[i].Whole || Free(source[i].Kind) >= before)
                Store(ref source[i],slots,0,Size);
            moved |= source[i].Count != before;
            left |= source[i].Count != 0;
        }
        return left ? moved ? BagResult.Partial : BagResult.Full : moved ? BagResult.Looted : BagResult.Gone;
    }

    // The preview and authoritative operation use the exact same recipe math.
    // Salvage an entire hovered stack; aggregate repeated ingredients before rounding.
    public static List<ItemStack> SalvageYield(ItemStack stack, WoodlandRecipes.Recipe recipe)
    {
        var result = new List<ItemStack>();
        if (recipe == null || recipe.Output != stack.Kind || stack.Count == 0 || recipe.Costs == null) return result;
        var costs = new Dictionary<Item,int>();
        foreach (var cost in recipe.Costs)
        {
            if (ItemStack.Limit(cost.Kind) <= 0 || cost.Amount <= 0) continue;
            costs.TryGetValue(cost.Kind,out int prev);
            costs[cost.Kind] = prev+cost.Amount;
        }
        int count = WoodlandArms.MagItem(stack.Kind) ? 1 : stack.Count;
        foreach (var cost in costs)
        {
            int remaining = (int)((long)cost.Value*count/(2L*recipe.Yield));
            while (remaining > 0)
            {
                int amount = Math.Min(remaining,ItemStack.Limit(cost.Key));
                result.Add(new ItemStack(cost.Key,amount));
                remaining -= amount;
            }
        }
        return result;
    }

    public BagResult Salvage(int index, ItemStack expected, WoodlandRecipes.Recipe recipe, ItemStack returned = default)
    {
        if ((uint)index >= Size || !slots[index].Same(expected) || expected.Count == 0) return BagResult.Gone;
        if (slots[Cursor].Count != 0) return BagResult.PutAway;
        var yields = SalvageYield(expected,recipe);
        if (yields.Count == 0) return BagResult.Missing;
        var staged = new WoodlandInventory();
        Array.Copy(slots,staged.slots,Size);
        staged.slots[index] = default;
        if (returned.Count > 0 && staged.Receive(returned) != BagResult.Ok) return BagResult.Full;
        if (WoodlandArms.MagItem(expected.Kind) && expected.Fill > 0)
        {
            var ammo = WoodlandArms.AmmoOf(expected.Kind);
            int left = expected.Fill;
            while(left > 0)
            {
                int n = Math.Min(left,ItemStack.Limit(ammo));
                if (n <= 0 || staged.Receive(new ItemStack(ammo,n)) != BagResult.Ok) return BagResult.Full;
                left -= n;
            }
        }
        if (expected.Accessory != Item.None && staged.Receive(new ItemStack(expected.Accessory,1)) != BagResult.Ok) return BagResult.Full;
        foreach (var stack in yields)
            if (staged.Receive(stack) != BagResult.Ok) return BagResult.Full;
        Array.Copy(staged.slots,slots,Size);
        return BagResult.Ok;
    }

    public BagResult Consume(Item kind, int count)
    {
        if (count <= 0 || Count(kind) < count) return BagResult.Missing;
        for (int i=0; i<Size && count>0; i++)
        {
            if (slots[i].Kind != kind) continue;
            int used = Math.Min(count,slots[i].Count);
            slots[i] = slots[i].Less(used);
            count -= used;
        }
        return BagResult.Ok;
    }

    // Local test kit: fill missing hunt weapons without spending the craft chain.
    public BagResult Armory()
    {
        if (slots[Cursor].Count != 0) return BagResult.PutAway;
        var staged = new WoodlandInventory();
        Array.Copy(slots,staged.slots,Size);
        foreach (var stack in new[] {
            new ItemStack(Item.Axe,1), new ItemStack(Item.StoneTool,1),
            new ItemStack(Item.Spear,1), new ItemStack(Item.Bow,1),
            new ItemStack(Item.Laser,1),
            new ItemStack(Item.Arrow,ItemStack.Limit(Item.Arrow)),
            new ItemStack(Item.Pistol,1),
            WoodlandArms.Packed(Item.MagPistol,WoodlandArms.Capacity(Item.MagPistol)),
            WoodlandArms.Packed(Item.MagPistol,WoodlandArms.Capacity(Item.MagPistol)),
            new ItemStack(Item.Bullet,ItemStack.Limit(Item.Bullet)),
            new ItemStack(Item.Rifle,1),
            WoodlandArms.Packed(Item.MagRifle,WoodlandArms.Capacity(Item.MagRifle)),
            WoodlandArms.Packed(Item.MagRifle,WoodlandArms.Capacity(Item.MagRifle)),
            new ItemStack(Item.RifleRound,ItemStack.Limit(Item.RifleRound))
        })
        {
            if (WoodlandArms.MagItem(stack.Kind))
            {
                if (staged.Holds(stack.Kind) >= 2) continue;
                var given = staged.Stow(stack);
                if (given != BagResult.Ok) return given;
                continue;
            }
            int missing = stack.Count-staged.Count(stack.Kind);
            if (missing <= 0) continue;
            var result = staged.Receive(new ItemStack(stack.Kind,missing));
            if (result != BagResult.Ok) return result;
        }
        Array.Copy(staged.slots,slots,Size);
        return BagResult.Ok;
    }

    public BagResult Receive(ItemStack stack, Item tool = Item.None)
    {
        if (slots[Cursor].Count != 0) return BagResult.PutAway;
        if (tool != Item.None && Equipped != tool)
            return tool == Item.Axe ? BagResult.NeedAxe : BagResult.NeedPick;
        if (Free(stack.Kind) < stack.Count) return BagResult.Full;
        Store(ref stack,slots,0,Size);
        return BagResult.Ok;
    }

    public BagResult ReceivePair(ItemStack first, ItemStack second) => Receive(first,second,Item.None);

    // Local F1 spawn: stackable items arrive as a full stack, magazines filled.
    public BagResult Spawn(Item kind)
    {
        int limit = ItemStack.Limit(kind);
        if (kind == Item.None || kind == Item.Pebble || limit <= 0) return BagResult.Missing;
        var stack = WoodlandArms.MagItem(kind)
            ? WoodlandArms.Packed(kind,WoodlandArms.Capacity(kind))
            : new ItemStack(kind,limit);
        return Receive(stack);
    }

    // Available only through the local F1 debug action, not the starting kit.
    public BagResult GardenKit()
    {
        if (slots[Cursor].Count != 0) return BagResult.PutAway;
        var staged = new WoodlandInventory();
        Array.Copy(slots,staged.slots,Size);
        foreach (var seed in new[] {Item.CornSeed,Item.CoffeeSeed})
        {
            int missing = 3-staged.Count(seed);
            if (missing <= 0) continue;
            var result = staged.Receive(new ItemStack(seed,missing));
            if (result != BagResult.Ok) return result;
        }
        Array.Copy(staged.slots,slots,Size);
        return BagResult.Ok;
    }

    BagResult Receive(ItemStack first, ItemStack second, Item tool)
    {
        if (slots[Cursor].Count != 0) return BagResult.PutAway;
        if (tool != Item.None && Equipped != tool)
            return tool == Item.Axe ? BagResult.NeedAxe : BagResult.NeedPick;
        var staged = new WoodlandInventory();
        Array.Copy(slots,staged.slots,Size);
        var taken = staged.Receive(first);
        if (taken != BagResult.Ok) return taken;
        taken = staged.Receive(second);
        if (taken != BagResult.Ok) return taken;
        Array.Copy(staged.slots,slots,Size);
        return BagResult.Ok;
    }

    public ItemStack Drop(int index, bool whole)
    {
        if ((uint)index > Cursor || slots[index].Count == 0) return default;
        var value = slots[index];
        int amount = whole || value.Whole ? value.Count : 1;
        slots[index] = value.Less(amount);
        return value.WithCount(amount);
    }

    public BagResult Exchange(WoodlandChest chest, BagAction action, int index, ItemStack expected)
    {
        if (chest == null) return BagResult.Gone;
        ref var held = ref slots[Cursor];
        if (action == BagAction.Transfer && (uint)index < Size)
        {
            if (held.Count > 0) return BagResult.PutAway;
            var stack = slots[index];
            int free = 0;
            foreach (var space in chest.Slots) free += space.Space(stack.Kind);
            if (free < stack.Count) return BagResult.ChestFull;
            Store(ref slots[index],chest.Slots,0,WoodlandChest.Size);
            return BagResult.Ok;
        }
        index -= WoodlandChest.Start;
        if ((uint)index >= WoodlandChest.Size) return BagResult.Gone;
        ref var slot = ref chest.Slots[index];
        // A second viewer may have replaced the stack since the click.
        if (!slot.Same(expected)) return BagResult.Gone;
        if (action == BagAction.Transfer)
        {
            var result = Receive(slot);
            if (result == BagResult.Ok) slot = default;
            return result;
        }
        if (action != BagAction.Click && action != BagAction.Split) return BagResult.Gone;
        bool half = action == BagAction.Split;
        if (held.Count > 0 && (slot.Count == 0 || slot.Kind == held.Kind || half))
            Move(ref held,ref slot,half ? 1 : held.Count);
        else
        {
            // The cursor must be returnable even if the door closes immediately.
            int amount = half ? (slot.Count+1)/2 : slot.Count;
            if (Free(slot.Kind) < amount) return BagResult.Full;
            origin = 0;
            if (held.Count == 0) Move(ref slot,ref held,amount);
            else (held,slot) = (slot,held);
        }
        return BagResult.Ok;
    }

    public BagResult Exchange(WoodlandHearth hearth, BagAction action, int index, ItemStack expected)
    {
        if (hearth == null) return BagResult.Gone;
        ref var held = ref slots[Cursor];
        if (action == BagAction.Transfer && (uint)index < Size)
        {
            if (held.Count > 0) return BagResult.PutAway;
            var stack = slots[index];
            if (!StoreHearth(hearth,ref stack)) return BagResult.Gone;
            slots[index] = stack;
            return BagResult.Ok;
        }
        index -= WoodlandChest.Start;
        if ((uint)index >= WoodlandHearth.Size) return BagResult.Gone;
        ref var slot = ref hearth.Slots[index];
        if (!slot.Same(expected)) return BagResult.Gone;
        if (action == BagAction.Transfer)
        {
            var result = Receive(slot);
            if (result == BagResult.Ok) slot = default;
            return result;
        }
        if (action != BagAction.Click && action != BagAction.Split) return BagResult.Gone;
        bool half = action == BagAction.Split;
        if (held.Count > 0)
        {
            if (!WoodlandHearth.Allows(index,held.Kind)) return BagResult.Gone;
            if (slot.Count == 0 || slot.Kind == held.Kind || half)
                Move(ref held,ref slot,half ? 1 : held.Count);
            else return BagResult.Gone;
            return BagResult.Ok;
        }
        int amount = half ? (slot.Count+1)/2 : slot.Count;
        if (slot.Count == 0) return BagResult.Ok;
        if (Free(slot.Kind) < amount) return BagResult.Full;
        origin = 0;
        Move(ref slot,ref held,amount);
        return BagResult.Ok;
    }

    static bool StoreHearth(WoodlandHearth hearth, ref ItemStack stack)
    {
        int before = stack.Count;
        for (int i=0; i<WoodlandHearth.Size && stack.Count>0; i++)
        {
            if (!WoodlandHearth.Allows(i,stack.Kind)) continue;
            Move(ref stack,ref hearth.Slots[i],stack.Count);
        }
        return stack.Count < before;
    }

    public BagResult Exchange(WoodlandFurnace furnace, BagAction action, int index, ItemStack expected)
    {
        if (furnace == null) return BagResult.Gone;
        ref var held = ref slots[Cursor];
        if (action == BagAction.Transfer && (uint)index < Size)
        {
            if (held.Count > 0) return BagResult.PutAway;
            var stack = slots[index];
            if (!StoreFurnace(furnace,ref stack)) return BagResult.Gone;
            slots[index] = stack;
            return BagResult.Ok;
        }
        index -= WoodlandChest.Start;
        if ((uint)index >= WoodlandFurnace.Size) return BagResult.Gone;
        ref var slot = ref furnace.Slots[index];
        if (!slot.Same(expected)) return BagResult.Gone;
        if (action == BagAction.Transfer)
        {
            var result = Receive(slot);
            if (result == BagResult.Ok) slot = default;
            return result;
        }
        if (action != BagAction.Click && action != BagAction.Split) return BagResult.Gone;
        bool half = action == BagAction.Split;
        if (held.Count > 0)
        {
            if (!WoodlandFurnace.Allows(index,held.Kind)) return BagResult.Gone;
            if (slot.Count == 0 || slot.Kind == held.Kind || half)
                Move(ref held,ref slot,half ? 1 : held.Count);
            else return BagResult.Gone;
            return BagResult.Ok;
        }
        int amount = half ? (slot.Count+1)/2 : slot.Count;
        if (slot.Count == 0) return BagResult.Ok;
        if (Free(slot.Kind) < amount) return BagResult.Full;
        origin = 0;
        Move(ref slot,ref held,amount);
        return BagResult.Ok;
    }

    static bool StoreFurnace(WoodlandFurnace furnace, ref ItemStack stack)
    {
        int before = stack.Count;
        if (stack.Kind == Item.Wood)
            Move(ref stack,ref furnace.Slots[WoodlandFurnace.Input],stack.Count);
        if (WoodlandFurnace.FuelItem(stack.Kind))
            Move(ref stack,ref furnace.Slots[WoodlandFurnace.Fuel],stack.Count);
        if (stack.Kind == Item.Charcoal)
            Move(ref stack,ref furnace.Slots[WoodlandFurnace.Output],stack.Count);
        return stack.Count < before;
    }

    // Accessory belongs to this single weapon stack, never to the weapon
    // type or the player's selected hotbar number.
    public BagResult EditAccessory(int index,ItemStack expected)
    {
        if ((uint)index >= Size) return BagResult.Gone;
        ref var weapon = ref slots[index];
        ref var held = ref slots[Cursor];
        if (weapon.Count == 0 || !weapon.Same(expected) || !WoodlandAccessories.HasSlot(weapon.Kind)) return BagResult.Gone;
        if (held.Count == 0)
        {
            if (weapon.Accessory == Item.None) return BagResult.Ok;
            var accessory = new ItemStack(weapon.Accessory,1);
            if (Free(accessory.Kind) < 1) return BagResult.Full;
            weapon = weapon.WithAccessory(Item.None);
            held = accessory;
            origin = index;
            return BagResult.Ok;
        }
        if (weapon.Count != 1 || !WoodlandAccessories.Fits(weapon.Kind,held.Kind)) return BagResult.InvalidAccessory;
        if (weapon.Accessory != Item.None) return BagResult.AccessoryOccupied;
        weapon = weapon.WithAccessory(held.Kind);
        held = held.Less(1);
        return BagResult.Ok;
    }

    public BagResult Edit(BagAction action, int index = 0, int hotkey = 0)
    {
        if ((uint)index >= Size || (uint)hotkey >= Columns) return BagResult.Ok;
        ref var held = ref slots[Cursor];
        ref var slot = ref slots[index];
        switch (action)
        {
            case BagAction.Select:
                Selected = Bar+hotkey;
                break;
            case BagAction.Close:
                Move(ref held,ref slots[origin],held.Count);
                Store(ref held,slots,0,Size);
                break;
            case BagAction.Click:
            case BagAction.Split:
                bool half = action == BagAction.Split;
                if (held.Count > 0 && WoodlandArms.Load(ref slot,ref held)) break;
                if (held.Count > 0 && WoodlandArms.Load(ref held,ref slot)) break;
                if (held.Count == 0)
                {
                    origin = index;
                    Move(ref slot,ref held,half && !slot.Whole ? (slot.Count+1)/2 : slot.Count);
                }
                else if (slot.Count == 0 || slot.Kind == held.Kind || half)
                    Move(ref held,ref slot,half && !held.Whole ? 1 : held.Count);
                else
                {
                    (held,slot) = (slot,held);
                    if (Free(held.Kind) < held.Count)
                    {
                        (held,slot) = (slot,held);
                        return BagResult.Full;
                    }
                }
                break;
            case BagAction.Gather:
                if (held.Count > 0)
                    for (int i=0; i<Size; i++) Move(ref slots[i],ref held,slots[i].Count);
                break;
            case BagAction.Transfer:
                if (held.Count > 0) return BagResult.PutAway;
                if (index < Bar) Store(ref slot,slots,Bar,Size);
                else Store(ref slot,slots,0,Bar);
                break;
            case BagAction.Swap:
                if (held.Count > 0) return BagResult.PutAway;
                (slot,slots[Bar+hotkey]) = (slots[Bar+hotkey],slot);
                break;
        }
        return BagResult.Ok;
    }
}
