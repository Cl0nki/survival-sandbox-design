using UnityEngine;

// Wild land refills after gathering. Finished flag claims stay stripped so trips
// away from a base remain the way to restock wood, stone, food and game.
public static class WoodlandRegrowth
{
    public const float LooseSeconds = 8 * 60;
    public const float MushroomSeconds = 12 * 60;
    public const float GrowthSeconds = 10 * 60;
    public const float TimberSeconds = 20 * 60;
    public const float FaunaSeconds = 12 * 60;

    public static float Delay(int id, Item tool, Item yield)
    {
        if (tool != Item.None)
        {
            if (WoodlandRoots.IsRoot(id) || WoodlandSaplings.IsSapling(id)) return GrowthSeconds;
            return TimberSeconds;
        }
        return yield == Item.Mushrooms ? MushroomSeconds : LooseSeconds;
    }

    public static ItemStack FullYield(int id, Item tool, ItemStack taken)
    {
        if (tool == Item.None) return taken.Count > 0 ? taken : new ItemStack(taken.Kind, 1);
        if (WoodlandSaplings.IsSapling(id)) return new ItemStack(Item.Fibre, WoodlandSaplings.Hits);
        if (WoodlandRoots.IsRoot(id)) return new ItemStack(Item.Wood, 1);
        if (tool == Item.Pick) return new ItemStack(Item.Stone, 4);
        return new ItemStack(Item.Wood, 5);
    }

    public static long Home(float x, float z, int cell)
    {
        int cx = Mathf.FloorToInt(x / cell), cz = Mathf.FloorToInt(z / cell);
        return ((long)cx << 32) ^ (uint)cz;
    }

    public static bool NearClearing(WoodlandLayout layout, Vector3 point, float radius = 80)
    {
        float dx = point.x, dz = point.z - layout.ClearingZ;
        return dx * dx + dz * dz < radius * radius;
    }
}
