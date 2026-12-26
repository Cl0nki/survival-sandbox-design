using System.Collections.Generic;
using UnityEngine;

// Wooden roots share the decorative stump scatter. Both peers replay the same
// cell stream so a harvested root disappears on the same spot the mesh occupied.
public static class WoodlandRoots
{
    public const int Candidates = 200;
    const int SeedMix = 0x327af42d;
    const int IdBase = -20_000_000;
    const int IdFloor = -40_000_000;
    static readonly bool TrailEnabled = false;

    public static int Id(int cellX, int cellZ, int index) =>
        IdBase - ((cellX+128)*256 + cellZ+128)*256 - index;

    public static bool IsRoot(int id) => id <= IdBase && id > IdFloor;

    public static float Cover(float x, float z) => Mathf.PerlinNoise(x*.078f+82, z*.078f+41);

    public static float Trail(WoodlandLayout layout, float x, float z)
    {
        if (!TrailEnabled) return float.PositiveInfinity;
        float center = layout.ClearingZ + 1.65f*Mathf.Sin(x*.20f) + .55f*Mathf.Sin(x*.47f);
        return Mathf.Max(Mathf.Abs(z-center) - 1.35f, (Mathf.Abs(x)-25)*.46f);
    }

    public static bool Hidden(WoodlandLayout layout, float x, float z, IEnumerable<SiteData> floors)
    {
        if (Mathf.Abs(layout.EdgeDistance(x,z)) < .55f) return true;
        if (floors == null) return false;
        var point = new Vector3(x,0,z);
        foreach (var floor in floors)
            if (WoodlandSites.DistanceSquared(point,floor.Point)<25 && floor.DistanceSquared(point,true)<1.44f)
                return true;
        return false;
    }

    public static bool IsRoot(float verge, float grove, float pick) =>
        !(verge < .3f) &&
        !(grove < .39f && verge > 2.4f && pick > .21f) &&
        pick < .014f && verge > 2.3f;

    public static void Each(WoodlandLayout layout, int cellX, int cellZ, int cell,
        System.Func<float,float,bool> hidden, System.Action<int,float,float,float,float> root)
    {
        var rng = new System.Random(layout.CellSeed(cellX,cellZ) ^ SeedMix);
        float Next() => (float)rng.NextDouble();
        for (int i=0; i<Candidates; i++)
        {
            float x = cell*(cellX+Next()), z = cell*(cellZ+Next());
            float verge = Trail(layout,x,z), grove = Cover(x,z);
            float pick = Next(), scale = Next(), yaw = Next()*360;
            if (hidden(x,z) || !IsRoot(verge,grove,pick)) continue;
            root(Id(cellX,cellZ,i),x,z,yaw,scale);
        }
    }
}
