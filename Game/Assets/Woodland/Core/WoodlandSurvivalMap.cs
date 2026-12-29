using UnityEngine;

// Combined survival map: forest, meadow and plains on one seed world.
public static class WoodlandSurvivalMap
{
    public enum Biome : byte { Forest, Meadow, Plains }

    public const float SpawnKeep = 150f;
    const float Spacing = 320f;
    const float HoldInner = 118f;
    const float HoldOuter = 178f;
    const float WarpReach = 78f;
    const float SoftSigma = 80f;
    const float SoftReach = 300f;

    public static bool On { get; private set; }

    struct Site
    {
        public float X, Z;
        public Biome Kind;
    }

    static int readySeed = int.MinValue, readySize;
    static Site[] sites = System.Array.Empty<Site>();

    public static void Bind(WoodlandLayout layout, bool on)
    {
        On = on;
        if (!on)
        {
            sites = System.Array.Empty<Site>();
            readySeed = int.MinValue;
            readySize = 0;
            return;
        }
        Ensure(layout);
    }

    public static Biome At(WoodlandLayout layout, float x, float z)
    {
        if (!On) return Biome.Forest;
        if (layout.EdgeDistance(x,z) < 0f || NearStart(layout,x,z)) return Biome.Forest;
        Ensure(layout);
        SoftWeights(x,z,out float forest,out float meadow,out float plains);
        if (forest >= meadow && forest >= plains) return Biome.Forest;
        return meadow >= plains ? Biome.Meadow : Biome.Plains;
    }

    public static bool Forest(WoodlandLayout layout, float x, float z) => At(layout,x,z) == Biome.Forest;
    public static bool Meadow(WoodlandLayout layout, float x, float z) => At(layout,x,z) == Biome.Meadow;
    public static bool Plains(WoodlandLayout layout, float x, float z) => At(layout,x,z) == Biome.Plains;

    public static bool MeadowFeature(WoodlandLayout layout, float x, float z) => !On || Meadow(layout,x,z);
    public static bool PlainsFeature(WoodlandLayout layout, float x, float z) => !On || Plains(layout,x,z);
    // Tall meadow grass hides loose finds, so pickup resources stay out of that biome.
    public static bool HidesPickups(WoodlandLayout layout, float x, float z) => On && Meadow(layout,x,z);
    // Raspberry bushes belong to the woods. Meadow and plains stay without wild berries.
    public static bool FitsBerries(WoodlandLayout layout, float x, float z) => !On || Forest(layout,x,z);

    public static float Speckle(float x, float z)
    {
        int ix = Mathf.FloorToInt(x*3.1f), iz = Mathf.FloorToInt(z*3.1f);
        uint n = unchecked((uint)(ix*73856093 ^ iz*19349663 ^ 0x51f15e));
        n = unchecked((n ^ (n >> 16))*0x7feb352du);
        n ^= n >> 15;
        return (n & 1023)/1023f;
    }

    public static bool GrassFits(float weight, float x, float z)
    {
        if (weight <= .06f) return false;
        if (weight >= .94f) return true;
        return Speckle(x,z) < Mathf.SmoothStep(0f,1f,(weight-.06f)/.88f);
    }

    public static float ForestCanopy(WoodlandLayout layout, float x, float z)
    {
        float canopy = layout.CanopyAt(x,z);
        if (!On) return canopy;
        Weights(layout,x,z,out float forest,out _,out _);
        // The forest rim opens like a Lichtung: trees and closed floor fall off
        // before the neighbouring biome begins.
        return canopy*Mathf.SmoothStep(.18f,.80f,forest);
    }

    public static bool FaunaFits(WoodlandLayout layout, float x, float z, float canopyNeed)
    {
        if (layout.EdgeDistance(x,z) < 4f) return false;
        if (!On) return layout.CanopyAt(x,z) >= canopyNeed;
        if (Water(layout,x,z)) return false;
        if (Forest(layout,x,z)) return ForestCanopy(layout,x,z) >= canopyNeed;
        return true;
    }

    public static bool Water(WoodlandLayout layout, float x, float z)
    {
        if (!On) return false;
        if (Meadow(layout,x,z) && WoodlandMeadow.PondAt(layout,x,z) > .12f) return true;
        return Plains(layout,x,z) && WoodlandPlains.LakeAt(layout,x,z) > .12f;
    }

    public static void Weights(WoodlandLayout layout, float x, float z, out float forest, out float meadow, out float plains)
    {
        forest = 1f;
        meadow = 0f;
        plains = 0f;
        if (!On) return;
        if (layout.EdgeDistance(x,z) < 0f) return;
        Ensure(layout);
        SoftWeights(x,z,out forest,out meadow,out plains);
        float hold = ForestHold(layout,x,z);
        if (hold <= 0f) return;
        forest = Mathf.Lerp(forest,1f,hold);
        meadow *= 1f-hold;
        plains *= 1f-hold;
    }

    public static float ForestHold(WoodlandLayout layout, float x, float z)
    {
        float dx = x, dz = z-layout.ClearingZ;
        float hold = Fade(HoldInner,HoldOuter,Mathf.Sqrt(dx*dx+dz*dz));
        var hut = WoodlandPoi.HutCentre(layout);
        float hutEdge = OutsideBox(x,z,hut,WoodlandPoi.ReserveX+18f,WoodlandPoi.ReserveZ+18f);
        hold = Mathf.Max(hold,Fade(0f,26f,hutEdge));
        var camp = WoodlandPoi.CampCentre(layout);
        float campEdge = OutsideBox(x,z,camp,WoodlandPoi.CampReserve+18f,WoodlandPoi.CampReserve+18f);
        return Mathf.Max(hold,Fade(0f,26f,campEdge));
    }

    static float Fade(float inner, float outer, float distance)
    {
        return 1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(inner,outer,distance));
    }

    public static bool NearStart(WoodlandLayout layout, float x, float z)
    {
        float dx = x, dz = z-layout.ClearingZ;
        if (dx*dx+dz*dz < SpawnKeep*SpawnKeep) return true;
        var hut = WoodlandPoi.HutCentre(layout);
        float hutR = Mathf.Max(WoodlandPoi.ReserveX,WoodlandPoi.ReserveZ)+28f;
        float hx = x-hut.x, hz = z-hut.y;
        if (hx*hx+hz*hz < hutR*hutR) return true;
        var camp = WoodlandPoi.CampCentre(layout);
        float campR = WoodlandPoi.CampReserve+28f;
        float cx = x-camp.x, cz = z-camp.y;
        return cx*cx+cz*cz < campR*campR;
    }

    static void Add(Biome kind, float weight, ref float forest, ref float meadow, ref float plains)
    {
        if (kind == Biome.Meadow) meadow += weight;
        else if (kind == Biome.Plains) plains += weight;
        else forest += weight;
    }

    static void SoftWeights(float x, float z, out float forest, out float meadow, out float plains)
    {
        Warp(x,z,out float qx,out float qz);
        forest = meadow = plains = 0f;
        float sum = 0f;
        float inv = -1f/(2f*SoftSigma*SoftSigma);
        int nearest = 0;
        float best = float.PositiveInfinity;
        for (int i=0; i<sites.Length; i++)
        {
            float dx = qx-sites[i].X, dz = qz-sites[i].Z;
            float d = dx*dx+dz*dz;
            if (d < best) { best = d; nearest = i; }
            if (dx > SoftReach || dx < -SoftReach || dz > SoftReach || dz < -SoftReach) continue;
            float w = Mathf.Exp(d*inv);
            Add(sites[i].Kind,w,ref forest,ref meadow,ref plains);
            sum += w;
        }
        if (sum < 1e-8f)
        {
            forest = meadow = plains = 0f;
            Add(sites[nearest].Kind,1f,ref forest,ref meadow,ref plains);
            return;
        }
        forest /= sum;
        meadow /= sum;
        plains /= sum;
    }

    static void Warp(float x, float z, out float qx, out float qz)
    {
        float ax = Mathf.PerlinNoise(x*.0092f+2.1f,z*.0092f+8.4f)-.5f;
        float az = Mathf.PerlinNoise(x*.0092f+17.6f,z*.0092f+3.8f)-.5f;
        float bx = Mathf.PerlinNoise(x*.023f+11.2f,z*.023f+4.7f)-.5f;
        float bz = Mathf.PerlinNoise(x*.023f+6.3f,z*.023f+19.1f)-.5f;
        qx = x+(ax*1.42f+bx*.58f)*WarpReach;
        qz = z+(az*1.42f+bz*.58f)*WarpReach;
    }

    static float OutsideBox(float x, float z, Vector2 centre, float rx, float rz)
    {
        float dx = Mathf.Max(0f,Mathf.Abs(x-centre.x)-rx);
        float dz = Mathf.Max(0f,Mathf.Abs(z-centre.y)-rz);
        return Mathf.Sqrt(dx*dx+dz*dz);
    }

    static void Ensure(WoodlandLayout layout)
    {
        if (sites.Length > 0 && readySeed == layout.seed && readySize == layout.size) return;
        readySeed = layout.seed;
        readySize = layout.size;
        int reach = Mathf.CeilToInt(layout.TerrainSize*.5f/Spacing)+1;
        var built = new System.Collections.Generic.List<Site>((reach*2+1)*(reach*2+1));
        var spawn = new Vector2(0f,layout.ClearingZ);
        built.Add(new Site { X = spawn.x, Z = spawn.y, Kind = Biome.Forest });
        for (int j=-reach; j<=reach; j++)
        for (int i=-reach; i<=reach; i++)
        {
            uint hash = Hash(layout,i+3,j-5);
            float x = (i + .22f + ((hash >> 8) & 255)*(.56f/255))*Spacing;
            float z = (j + .22f + ((hash >> 16) & 255)*(.56f/255))*Spacing;
            float dx = x-spawn.x, dz = z-spawn.y;
            if (dx*dx+dz*dz < 40f*40f) continue;
            uint roll = hash % 10;
            var kind = roll < 4 ? Biome.Forest : roll < 7 ? Biome.Meadow : Biome.Plains;
            built.Add(new Site { X = x, Z = z, Kind = kind });
        }
        Guarantee(layout,built,Biome.Meadow);
        Guarantee(layout,built,Biome.Plains);
        sites = built.ToArray();
    }

    static void Guarantee(WoodlandLayout layout, System.Collections.Generic.List<Site> built, Biome need)
    {
        int pick = -1;
        float farthest = -1f;
        var spawn = new Vector2(0f,layout.ClearingZ);
        for (int i=1; i<built.Count; i++)
        {
            var site = built[i];
            if (site.Kind == need && Eligible(layout,site,spawn)) return;
            if (site.Kind != Biome.Forest || !Eligible(layout,site,spawn)) continue;
            float dx = site.X-spawn.x, dz = site.Z-spawn.y;
            float d = dx*dx+dz*dz;
            if (d <= farthest) continue;
            farthest = d;
            pick = i;
        }
        if (pick < 0) return;
        var chosen = built[pick];
        chosen.Kind = need;
        built[pick] = chosen;
    }

    static bool Eligible(WoodlandLayout layout, Site site, Vector2 spawn)
    {
        if (layout.EdgeDistance(site.X,site.Z) < 40f) return false;
        float dx = site.X-spawn.x, dz = site.Z-spawn.y;
        return dx*dx+dz*dz > (SpawnKeep+80f)*(SpawnKeep+80f);
    }

    static uint Hash(WoodlandLayout layout, int a, int b)
    {
        uint site = unchecked((uint)layout.CellSeed(a,b) ^ 0x53555256u);
        site = unchecked((site ^ (site >> 16))*0x7feb352du);
        site ^= site >> 15;
        return site;
    }
}
