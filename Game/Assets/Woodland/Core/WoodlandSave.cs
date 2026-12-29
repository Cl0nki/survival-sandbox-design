using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

[Serializable]
public struct SavedStack
{
    public byte Kind, Count, Accessory;

    public static SavedStack From(ItemStack stack) => new() { Kind = (byte)stack.Kind, Count = stack.Count, Accessory = (byte)stack.Accessory };

    public ItemStack ToStack()
    {
        var kind = (Item)Kind;
        if (kind == Item.Pebble) kind = Item.Stone;
        int limit = ItemStack.Limit(kind);
        if (kind == Item.None || Count == 0 || limit <= 0) return default;
        var accessory = (Item)Accessory;
        return new ItemStack(kind,Math.Min(Count,limit),WoodlandAccessories.Fits(kind,accessory) ? accessory : Item.None);
    }

    public static SavedStack[] Pack(ItemStack[] stacks)
    {
        if (stacks == null) return Array.Empty<SavedStack>();
        var packed = new SavedStack[stacks.Length];
        for (int i=0; i<stacks.Length; i++) packed[i] = From(stacks[i]);
        return packed;
    }

    public static ItemStack[] Unpack(SavedStack[] stacks)
    {
        if (stacks == null) return Array.Empty<ItemStack>();
        var unpacked = new ItemStack[stacks.Length];
        for (int i=0; i<stacks.Length; i++) unpacked[i] = stacks[i].ToStack();
        return unpacked;
    }
}

[Serializable]
public sealed class SavedSite
{
    public int Owner, Revision;
    public SiteData Data;
    public SavedStack[] Chest, Hearth;
    public float Burn, Cook;
    public byte Lit;
}

[Serializable]
public sealed class SavedBed
{
    public int Owner, Bed;
}

[Serializable]
public sealed class SavedNode
{
    public int Id;
    public Vector3 Position;
    public SavedStack Yield;
    public byte Tool, Dropped, Loot;
}

[Serializable]
public sealed class SavedClear
{
    public int Id, X, Z;
    public float Left;
}

[Serializable]
public sealed class SavedSpent
{
    public int Id, X, Z;
    public Vector3 Position;
    public SavedStack Yield;
    public byte Tool;
    public float Left;
}

[Serializable]
public sealed class SavedPatch
{
    public int X, Z;
    public byte Generated, Foraged, Pebbled, Stoned;
    public SavedNode[] Nodes;
    public SavedClear[] Cleared;
    public SavedSpent[] Spent;
}

[Serializable]
public sealed class SavedLoot
{
    public int Id, Owner;
    public Vector3 Position;
    public float Left;
    public SavedStack[] Stacks;
}

[Serializable]
public sealed class SavedDeer
{
    public int Id, MeatLeft;
    public Vector3 Position;
    public float Yaw, Health, FleeLeft, RestLeft, WanderLeft, RestockLeft;
    public long Home;
    public byte Harvested;
}

[Serializable]
public sealed class SavedBoar
{
    public int Id, MeatLeft;
    public Vector3 Position, ChargeDir;
    public float Yaw, Health, WanderLeft, AggroLeft, WindupLeft, ChargeLeft, RecoverLeft, RestockLeft;
    public long Home;
    public byte Harvested;
}

[Serializable]
public sealed class SavedPoi
{
    public int Id, Tier;
    public float Left = -1;
    // Zero uses the ordinary wilderness resource timing. Future POIs can opt out
    // or override the delay without changing the general restock loop.
    public float RespawnOverride;
    public bool NoRespawn;
    public int[] LootSites, Guards;
    public void Begin()
    {
        if (!NoRespawn && Left < 0) Left = RespawnOverride > 0 ? RespawnOverride : WoodlandPoi.RespawnSeconds(Tier);
    }
    public bool Advance(float dt,bool blocked)
    {
        if (NoRespawn || Left < 0 || dt <= 0) return false;
        Left = Math.Max(0,Left-dt);
        return Left <= 0 && !blocked;
    }
}

[Serializable]
public sealed class SavedBunny
{
    public int Id, MeatLeft, SprintsLeft;
    public Vector3 Position;
    public float Yaw, Health, SprintLeft, RestLeft, FleeLeft, WanderLeft, RestockLeft;
    public long Home;
    public byte Harvested;
}

[Serializable]
public sealed class SavedPlayer
{
    public ulong TokenA, TokenB;
    public int Slot, Owner, Selected, Loaded, RifleLoaded, Crafting;
    public byte MagSeated, RifleSeated;
    public Vector3 Position;
    public float Look, Pitch, Lean, Food, Health, Stamina, CraftLeft;
    public byte Dead, Crouch, Gore, Exhausted;
    public SavedStack[] Bag;
}

[Serializable]
public sealed class WoodlandSave
{
    public const int Version = 1;
    public const string FileName = "world.json";
    public int version, seed, size, nextOwner, nextSite, nextDeck, nextResource, nextDeer, nextBoar, nextBunny;
    public float clock;
    public byte deerStarter, boarStarter, bunnyStarter, freeBuild;
    public SavedSite[] Sites;
    public SavedBed[] Beds;
    public SavedPatch[] Patches;
    public SavedLoot[] Loot;
    public SavedDeer[] Deer;
    public SavedBoar[] Boars;
    public SavedPoi[] Pois;
    public SavedBunny[] Bunnies;
    public long[] DeerCells, BoarCells, BunnyCells;
    public SavedPlayer[] Players;

    public static string PathFor(string folder) => Path.Combine(folder,FileName);

    public void Validate(WoodlandLayout layout)
    {
        if (layout == null) throw new InvalidDataException("Missing woodland layout.");
        if (version != Version) throw new InvalidDataException("Unsupported woodland save version.");
        if (seed != layout.seed || size != layout.size)
            throw new InvalidDataException("Save seed or size differs from this woodland.");
        if (!float.IsFinite(clock)) throw new InvalidDataException("Save clock is invalid.");
        Sites ??= Array.Empty<SavedSite>();
        Beds ??= Array.Empty<SavedBed>();
        Patches ??= Array.Empty<SavedPatch>();
        Loot ??= Array.Empty<SavedLoot>();
        Deer ??= Array.Empty<SavedDeer>();
        Boars ??= Array.Empty<SavedBoar>();
        Pois ??= Array.Empty<SavedPoi>();
        Bunnies ??= Array.Empty<SavedBunny>();
        DeerCells ??= Array.Empty<long>();
        BoarCells ??= Array.Empty<long>();
        BunnyCells ??= Array.Empty<long>();
        Players ??= Array.Empty<SavedPlayer>();
        clock = WoodlandClock.Wrap(clock);
    }

    public static WoodlandSave Read(string folder, WoodlandLayout layout)
    {
        string file = PathFor(folder);
        Exception last = null;
        foreach (string candidate in new[] { file, file+".bak" })
        {
            if (!File.Exists(candidate)) continue;
            try
            {
                var save = JsonUtility.FromJson<WoodlandSave>(File.ReadAllText(candidate));
                if (save == null) throw new InvalidDataException("Empty woodland save.");
                save.Validate(layout);
                return save;
            }
            catch (Exception error) { last = error; }
        }
        if (last != null) throw new InvalidDataException("Woodland save is unreadable.", last);
        return null;
    }

    public static void Write(string folder, WoodlandSave save)
    {
        if (save == null) throw new ArgumentNullException(nameof(save));
        Directory.CreateDirectory(folder);
        string file = PathFor(folder);
        string tmp = file+".tmp";
        string bak = file+".bak";
        File.WriteAllText(tmp,JsonUtility.ToJson(save));
        var check = JsonUtility.FromJson<WoodlandSave>(File.ReadAllText(tmp));
        if (check == null || check.version != Version)
            throw new InvalidDataException("Woodland save failed verification.");
        if (File.Exists(file))
        {
            if (File.Exists(bak)) File.Delete(bak);
            File.Move(file,bak);
        }
        if (File.Exists(file)) File.Delete(file);
        File.Move(tmp,file);
    }

    public static void Token(string text, out ulong a, out ulong b)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new InvalidDataException("Missing player token.");
        byte[] hash;
        using (var sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text.Trim()));
        a = BitConverter.ToUInt64(hash,0);
        b = BitConverter.ToUInt64(hash,8);
        if (a == 0 && b == 0) a = 1;
    }
}
