using System.Collections.Generic;
using System;
using UnityEngine;

// Public, immutable geography. Only the positions of future loot slots are
// deterministic; their contents and respawn timers belong to the server.
public static class WoodlandPoi
{
    public const int HutId = 1;
    public const int CampId = 2;
    public const float CampReserve = 12f;
    // Test stations on the right, outside the firing lanes and armory aisle.
    public static Vector2 RangeHutCentre => new(21f,-5f);
    public static Vector2 RangeCampCentre => new(41f,4f);
    public static Vector2 CampCentre(WoodlandLayout layout) => new(-64f,layout.ClearingZ+82f);
    public static bool CampReserved(WoodlandLayout layout,float x,float z,float pad = 0f)
    {
        var centre = CampCentre(layout);
        return Mathf.Abs(x-centre.x) < CampReserve+pad && Mathf.Abs(z-centre.y) < CampReserve+pad;
    }
    public static Vector3 CampLootSlot(int index) => index switch {
        0 => new(-3,0,2), 1 => new(4,0,2), 2 => new(0,0,-5),
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };
    public static Vector3 CampGuardSlot(int index) => index == 0 ? new(-5,0,-5) : new(5,0,-5);
    public static int MaxCrates(int tier) => tier switch { 0 => 1, 5 => 5, >= 1 and <= 4 => 3, _ => 0 };
    public static int RollCrates(int tier, System.Random rng)
    {
        if (tier == 0) return 1;
        if (tier == 1) { int n = rng.Next(100); return n < 40 ? 1 : n < 80 ? 2 : 3; }
        return MaxCrates(tier) == 0 ? 0 : rng.Next(1,MaxCrates(tier)+1);
    }
    public static float RespawnSeconds(int tier) => tier == 0 ? WoodlandRegrowth.LooseSeconds : WoodlandRegrowth.FaunaSeconds;

    // Future tiers append entries here; only entries up to the POI tier are eligible.
    public readonly struct LootEntry
    {
        public readonly Item Kind;
        public readonly int Tier, Weight, Min, Max;
        public LootEntry(Item kind,int tier,int weight,int min,int max)
        { Kind=kind; Tier=tier; Weight=weight; Min=min; Max=max; }
    }
    public static readonly LootEntry[] LootPool = {
        new(Item.Wood,0,15,15,35), new(Item.Stone,0,15,15,35), new(Item.Berries,0,12,5,15),
        new(Item.Arrow,0,12,5,15), new(Item.Bow,0,6,1,1), new(Item.Axe,0,5,1,1), new(Item.Pick,0,5,1,1),
        new(Item.Pistol,1,6,1,1), new(Item.Charcoal,1,12,5,15), new(Item.Bullet,1,12,5,15)
    };
    public static ItemStack RollLoot(int tier,System.Random rng)
    {
        int total = 0;
        foreach (var entry in LootPool) if (entry.Tier <= tier) total += entry.Weight;
        if (total == 0) return default;
        int roll = rng.Next(total);
        foreach (var entry in LootPool)
        {
            if (entry.Tier > tier) continue;
            if (roll < entry.Weight) return new ItemStack(entry.Kind,rng.Next(entry.Min,entry.Max+1));
            roll -= entry.Weight;
        }
        return default;
    }
    public static ItemStack[] FillLoot(int tier,System.Random rng)
    {
        var loot = new List<ItemStack>();
        if (tier == 0)
        {
            // Preserve the starter chest's guaranteed bow and ten arrows.
            loot.Add(new ItemStack(Item.Bow,1)); loot.Add(new ItemStack(Item.Arrow,10));
        }
        int rolls = tier == 0 ? 1 : 2;
        for (int i=0;i<rolls;i++)
        {
            var stack = RollLoot(tier,rng); loot.Add(stack);
            // A pistol needs the matching magazine in this game's reload system.
            if (stack.Kind == Item.Pistol) loot.Add(WoodlandArms.Packed(Item.MagPistol,0));
        }
        return loot.ToArray();
    }
    public const float HalfWidth = 2.4f, HalfDepth = 2.0f;
    public const float Floor = .14f, WallHeight = 2.55f;
    public const float DoorWidth = 1.55f, DoorHeight = 2.18f;
    public const float ReserveX = 4.1f, ReserveZ = 4.6f;
    public static Vector2 HutCentre(WoodlandLayout layout) => new(32f, layout.ClearingZ+20f);

    public static bool Reserved(WoodlandLayout layout,float x,float z,float pad = 0f)
    {
        var centre = HutCentre(layout);
        return Mathf.Abs(x-centre.x) < ReserveX+pad && Mathf.Abs(z-centre.y) < ReserveZ+pad;
    }

    public static bool Interior(Vector3 local,float pad = 0f) =>
        Mathf.Abs(local.x) < HalfWidth+pad && Mathf.Abs(local.z) < HalfDepth+pad;

    public static bool OnFloor(Vector3 local) => Interior(local) ||
        Mathf.Abs(local.x) < 1.35f && local.z >= -HalfDepth-1.10f && local.z < -HalfDepth;

    // Locations are against the back/side walls; keep the central aisle open.
    public const int LootSlotCount = 3;
    public static Vector3 LootSlot(int index) => index switch
    {
        0 => new Vector3(-1.48f,Floor,1.10f),
        1 => new Vector3(1.48f,Floor,1.12f),
        2 => new Vector3(1.48f,Floor,-.65f),
        _ => throw new System.ArgumentOutOfRangeException(nameof(index))
    };

    // Shared collider definition used by both peers. Windows are actual open
    // gaps in the wall, and the south entrance has no blocking door panel.
    public readonly struct Part
    {
        public readonly Vector3 Centre, Size;
        public readonly bool Sight;
        public Part(Vector3 centre,Vector3 size,bool sight = true)
        { Centre=centre; Size=size; Sight=sight; }
    }
    public static IEnumerable<Part> Solids()
    {
        float y = Floor+WallHeight*.5f;
        const float thickness = .16f;
        yield return new Part(new(0,Floor*.5f,0),new(HalfWidth*2,Floor,HalfDepth*2),false);
        yield return new Part(new(0,Floor*.5f,-HalfDepth-.55f),new(2.7f,Floor,1.10f),false);
        yield return new Part(new(0,y,HalfDepth),new(HalfWidth*2,WallHeight,thickness));
        float flank = HalfWidth-DoorWidth*.5f;
        foreach (int side in new[] {-1,1})
        {
            yield return new Part(new(side*(DoorWidth*.5f+flank*.5f),y,-HalfDepth),new(flank,WallHeight,thickness));
            // Side window: 1.10 m wide; low sill and opening above it.
            float x = side*HalfWidth;
            yield return new Part(new(x,y,-1.275f),new(thickness,WallHeight,1.45f));
            yield return new Part(new(x,y,1.275f),new(thickness,WallHeight,1.45f));
            yield return new Part(new(x,Floor+.55f,0),new(thickness,1.10f,1.10f));
            yield return new Part(new(x,Floor+2.275f,0),new(thickness,.55f,1.10f));
        }
        float lintel = WallHeight-DoorHeight;
        yield return new Part(new(0,Floor+DoorHeight+lintel*.5f,-HalfDepth),new(DoorWidth,lintel,thickness));
        // A flat collision/sight ceiling below the decorative pitched roof.
        yield return new Part(new(0,Floor+WallHeight+.035f,0),new(4.96f,.07f,4.16f));
    }
}
