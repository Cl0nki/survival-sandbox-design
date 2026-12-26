using UnityEngine;

// Young trees share the decorative thicket scatter. Both peers replay the same
// cell stream so a felled sapling disappears on the same spot the mesh occupied.
public static class WoodlandSaplings
{
    public const int Candidates = 200, Hits = 2, Members = 3;
    const int SeedMix = 0x327af42d;
    const int IdBase = -40_000_000;

    public static int Id(int cellX, int cellZ, int index, int tree) =>
        IdBase - ((cellX+128)*256 + cellZ+128)*1024 - index*4 - tree;

    public static bool IsSapling(int id) => id <= IdBase;

    public static bool IsThicket(float verge, float grove, float pick) =>
        !(verge < .3f) &&
        !(grove < .39f && verge > 2.4f && pick > .21f) &&
        !(pick < .014f && verge > 2.3f) &&
        !(pick < .031f && verge > 3.1f) &&
        pick < .12f && verge > 2.25f;

    public static void EachMember(WoodlandLayout layout, float x, float z, float yaw, float height,
        System.Action<int,float,float,float> member)
    {
        bool outside = layout.EdgeDistance(x,z) < -2;
        for (int i=0; i<Members; i++)
        {
            float angle = (yaw + i*137.5f)*Mathf.Deg2Rad;
            float radius = i == 0 ? 0 : 1.05f + i*.41f;
            float px = x+Mathf.Sin(angle)*radius, pz = z+Mathf.Cos(angle)*radius;
            float verge = WoodlandRoots.Trail(layout,px,pz);
            if (verge < 1.5f || layout.CanopyAt(px,pz) < .15f) continue;
            float size = height * (1-i*.23f);
            if (outside) size *= 1.8f;
            if (verge < 2.5f) size *= .7f;
            member(i,px,pz,size);
        }
    }

    public static void Each(WoodlandLayout layout, int cellX, int cellZ, int cell,
        System.Func<float,float,bool> hidden, System.Action<int,float,float> sapling)
    {
        var rng = new System.Random(layout.CellSeed(cellX,cellZ) ^ SeedMix);
        float Next() => (float)rng.NextDouble();
        for (int i=0; i<Candidates; i++)
        {
            float x = cell*(cellX+Next()), z = cell*(cellZ+Next());
            float verge = WoodlandRoots.Trail(layout,x,z), grove = WoodlandRoots.Cover(x,z);
            float pick = Next(), scale = Next(), yaw = Next()*360;
            if (hidden(x,z) || !IsThicket(verge,grove,pick)) continue;
            EachMember(layout,x,z,yaw,1.55f+scale*1.68f,(tree,px,pz,_) =>
            {
                if (hidden(px,pz)) return;
                sapling(Id(cellX,cellZ,i,tree),px,pz);
            });
        }
    }
}
