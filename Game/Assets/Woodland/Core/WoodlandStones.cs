using UnityEngine;

// Medium forest stones share the decorative rock scatter. Both peers replay the
// same cell stream so a picked Stein disappears on the same spot the mesh occupied.
public static class WoodlandStones
{
    public const int Candidates = 200;
    const int SeedMix = 0x327af42d;

    public static bool IsMediumRock(float verge, float grove, float pick)
    {
        if (verge < .3f) return false;
        if (grove < .39f && verge > 2.4f && pick > .21f) return false;
        if (pick < .014f && verge > 2.3f) return false;
        if (pick < .031f && verge > 3.1f) return false;
        if (pick < .12f && verge > 2.25f) return false;
        if (pick < .16f && verge > 1.2f) return false;
        if (pick < .21f) return false;
        if (pick < .39f) return false;
        if (pick < .53f) return false;
        if (pick < .60f) return false;
        return pick < .64f && verge > 1.1f;
    }

    public static void Each(WoodlandLayout layout, int cellX, int cellZ, int cell,
        System.Func<float,float,bool> hidden, System.Action<float,float,float,float> stone)
    {
        var rng = new System.Random(layout.CellSeed(cellX,cellZ) ^ SeedMix);
        float Next() => (float)rng.NextDouble();
        for (int i=0; i<Candidates; i++)
        {
            float x = cell*(cellX+Next()), z = cell*(cellZ+Next());
            float verge = WoodlandRoots.Trail(layout,x,z), grove = WoodlandRoots.Cover(x,z);
            float pick = Next(), scale = Next(), yaw = Next()*360;
            if (hidden(x,z) || !IsMediumRock(verge,grove,pick)) continue;
            stone(x,z,yaw,scale);
        }
    }
}
