using UnityEngine;

// Forest mushrooms share the decorative ground scatter. Both peers replay the
// same cell stream so a picked patch disappears on the same spot the mesh occupied.
public static class WoodlandMushrooms
{
    public const int Candidates = 200, Yield = 2;
    public const float Woods = .35f, Reach = .533f;
    const int SeedMix = 0x327af42d;

    public static bool Fits(WoodlandLayout layout, float x, float z) =>
        (WoodlandSurvivalMap.On ? WoodlandSurvivalMap.ForestCanopy(layout,x,z) : layout.CanopyAt(x,z)) >= Woods
        && (!WoodlandSurvivalMap.On || WoodlandSurvivalMap.Forest(layout,x,z));

    public static bool IsPatch(float verge, float grove, float pick) =>
        !(verge < .3f) &&
        !(grove < .39f && verge > 2.4f && pick > .21f) &&
        !(pick < .014f && verge > 2.3f) &&
        !(pick < .031f && verge > 3.1f) &&
        !(pick < .12f && verge > 2.25f) &&
        !(pick < .16f && verge > 1.2f) &&
        !(pick < .21f) &&
        !(pick < .39f) &&
        !(pick < .53f) &&
        pick < Reach;

    public static void Each(WoodlandLayout layout, int cellX, int cellZ, int cell,
        System.Func<float,float,bool> hidden, System.Action<float,float,float,float> patch)
    {
        var rng = new System.Random(layout.CellSeed(cellX,cellZ) ^ SeedMix);
        float Next() => (float)rng.NextDouble();
        for (int i=0; i<Candidates; i++)
        {
            float x = cell*(cellX+Next()), z = cell*(cellZ+Next());
            float verge = WoodlandRoots.Trail(layout,x,z), grove = WoodlandRoots.Cover(x,z);
            float pick = Next(), scale = Next(), yaw = Next()*360;
            if (hidden(x,z) || !Fits(layout,x,z) || !IsPatch(verge,grove,pick)) continue;
            patch(x,z,yaw,scale);
        }
    }
}
