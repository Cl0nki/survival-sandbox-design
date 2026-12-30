using System;
using UnityEngine;

// Sparse temperate grassland. Open pasture with small oak and pond oases.
public static class WoodlandMeadow
{
    public const float ViewYaw = 154f;
    public const float SpawnKeep = 36f;
    const int OasisTrees = 12;

    public static Vector3 Spawn(int slot) => new(slot == 0 ? -1.4f : 1.4f,0,-8f);

    public static Vector2 Showcase(WoodlandLayout layout) => Ahead(68f,6f);

    public static float CanopyAt(WoodlandLayout layout, float x, float z)
    {
        EnsurePonds(layout);
        float cover = 0;
        foreach (int index in PondBin(x,z))
        {
            var pond = ponds[index];
            float reach = pond.Radius+18f;
            if (Mathf.Abs(x-pond.X) > reach || Mathf.Abs(z-pond.Z) > reach) continue;
            cover = Mathf.Max(cover,GroveCover(new Vector2(pond.X,pond.Z),reach,x,z));
        }
        float spawn = SpawnClear(x,z);
        return cover * spawn;
    }

    public static bool OakAt(WoodlandLayout layout, float x, float z) => true;

    public static void Each(WoodlandLayout layout, int cellX, int cellZ, int cell,
        Action<int,float,float,float,float,int,bool> plant)
    {
        int oasis = 0;
        EachPond(layout,(cx,cz,radius,_) =>
            PlantOasis(layout,oasis++,new Vector2(cx,cz),radius,cellX,cellZ,cell,plant));
        EachLone(layout,cellX,cellZ,cell,plant);
    }

    static float SpawnClear(float x, float z)
    {
        if (WoodlandSurvivalMap.On) return 1f;
        var spawn = Spawn(0);
        float dx = x-spawn.x, dz = z-spawn.z;
        return Mathf.SmoothStep(0,1,(Mathf.Sqrt(dx*dx+dz*dz)-SpawnKeep)/10f);
    }

    static float GroveCover(Vector2 center, float radius, float x, float z)
    {
        float dx = (x-center.x)/radius, dz = (z-center.y)/(radius*.86f);
        return Mathf.SmoothStep(1,0,dx*dx+dz*dz);
    }

    static void PlantOasis(WoodlandLayout layout, int key, Vector2 pond, float pondRadius,
        int cellX, int cellZ, int cell, Action<int,float,float,float,float,int,bool> plant)
    {
        uint seed = Hash(layout,key+3,Mathf.RoundToInt(pond.x));
        int count = 7 + (int)(seed % 5);
        for (int i=0; i<count && i<OasisTrees; i++)
        {
            uint n = Hash(layout,key*17+i,i+5);
            float angle = (n & 1023)*(Mathf.PI*2/1023) + ((seed >> 8) & 255)*(.01f);
            float dist = pondRadius + 4.8f + ((n >> 10) & 255)*(.028f);
            float x = pond.x + Mathf.Sin(angle)*dist;
            float z = pond.y + Mathf.Cos(angle)*dist*(.92f+.06f*((n >> 18) & 7));
            if (x < cell*cellX || x >= cell*(cellX+1) || z < cell*cellZ || z >= cell*(cellZ+1)) continue;
            if (SpawnClear(x,z) < .55f || !OnGrassland(layout,x,z,8f)) continue;
            if (PondAt(layout,x,z) > .05f) continue;
            float yaw = ((n >> 4) & 255)*(360f/255);
            float scale = .86f + ((n >> 12) & 255)*(.36f/255);
            int form = (int)((n >> 20) % 5);
            int id = -200000 - key*OasisTrees - i;
            plant(id,x,z,yaw,scale,form,true);
        }
    }

    public const float PondDepth = .74f;
    const float RockSpacing = 58f;
    const float LoneSpacing = 62f;
    const float PondSpacing = 168f;
    const float PondBinSize = 32f;

    struct Pond
    {
        public float X, Z, Radius, Depth;
    }

    static int pondSeed = int.MinValue, pondSize;
    static bool pondSurvival;
    static readonly System.Collections.Generic.List<Pond> ponds = new();
    static System.Collections.Generic.List<int>[] pondBins = System.Array.Empty<System.Collections.Generic.List<int>>();
    static float pondBinOrigin;
    static int pondBinCount;

    public static Vector2 Ahead(float dist, float side)
    {
        var spawn = Spawn(0);
        float yaw = ViewYaw * Mathf.Deg2Rad;
        return new Vector2(
            spawn.x + Mathf.Sin(yaw)*dist + Mathf.Cos(yaw)*side,
            spawn.z + Mathf.Cos(yaw)*dist - Mathf.Sin(yaw)*side);
    }

    public static string RockMesh(int form) => form switch
    {
        1 => "MeadowRockBoulder",
        2 => "MeadowRockUpright",
        3 => "MeadowRockStand",
        4 => "MeadowRockPillar",
        5 => "MeadowRockCluster",
        6 => "MeadowRockSlab",
        7 => "MeadowRockShelf",
        8 => "MeadowRockMound",
        _ => "RockLarge"
    };

    public static void RockBody(int form, float scale, out float radius, out float height, out float sink)
    {
        (float width, float tall) = form switch
        {
            1 => (9.96f, 5.84f),
            2 => (6.95f, 10.34f),
            3 => (5.78f, 13.24f),
            4 => (8.05f, 12.58f),
            5 => (7.92f, 10.53f),
            6 => (11.44f, 3.09f),
            7 => (14.60f, 3.90f),
            8 => (13.18f, 7.42f),
            _ => (10.59f, 7.92f)
        };
        radius = width * .38f * scale;
        height = tall * scale;
        sink = .18f * scale;
    }

    static float RockMeshScale(int form, uint site)
    {
        float t = ((site >> 12) & 255)/255f;
        return form is 6 or 7 ? .44f + t*.16f
            : form is 3 or 4 or 5 ? .36f + t*.12f
            : .34f + t*.12f;
    }

    public static void EachRock(WoodlandLayout layout, int cellX, int cellZ, int cell,
        System.Action<int,float,float,float,float,int> place)
    {
        if (!WoodlandSurvivalMap.On)
        {
            PlantRock(layout,0,Ahead(44f,-16f),.46f,3,cellX,cellZ,cell,place);
            PlantRock(layout,1,Ahead(36f,18f),.38f,0,cellX,cellZ,cell,place);
            PlantRock(layout,2,Ahead(54f,9f),.42f,6,cellX,cellZ,cell,place);
            PlantRock(layout,3,Ahead(68f,-24f),.40f,2,cellX,cellZ,cell,place);
            PlantRock(layout,4,Ahead(28f,-22f),.36f,1,cellX,cellZ,cell,place);
            PlantRock(layout,5,Ahead(62f,26f),.44f,8,cellX,cellZ,cell,place);
            PlantRock(layout,6,Ahead(80f,-8f),.40f,5,cellX,cellZ,cell,place);
        }
        int reach = Mathf.CeilToInt(layout.TerrainSize*.5f/RockSpacing)+1;
        for (int j=-reach; j<=reach; j++)
        for (int i=-reach; i<=reach; i++)
        {
            uint site = Hash(layout,i+19,j-7);
            if ((site & 255) > 198) continue;
            float x = (i + .22f + ((site >> 8) & 255)*(.56f/255))*RockSpacing;
            float z = (j + .22f + ((site >> 16) & 255)*(.56f/255))*RockSpacing;
            int form = (int)((site >> 4) % 9);
            float scale = RockMeshScale(form,site);
            int key = 8 + (i+64) + (j+64)*129;
            PlantRock(layout,key,new Vector2(x,z),scale,form,cellX,cellZ,cell,place);
            if ((site & 1024) == 0) continue;
            float ox = 4.2f + ((site >> 20) & 15)*.18f;
            float oz = 3.4f + ((site >> 24) & 15)*.16f;
            int other = form == 3 || form == 4 ? 6 : form == 0 ? 1 : 0;
            PlantRock(layout,key+4000,new Vector2(x+ox,z-oz),scale*.82f,other,cellX,cellZ,cell,place);
        }
    }

    public static bool NearRock(WoodlandLayout layout, float x, float z, float pad)
    {
        if (!WoodlandSurvivalMap.On)
        {
            if (HitsRock(Ahead(44f,-16f),.46f,3,x,z,pad)) return true;
            if (HitsRock(Ahead(36f,18f),.38f,0,x,z,pad)) return true;
            if (HitsRock(Ahead(54f,9f),.42f,6,x,z,pad)) return true;
            if (HitsRock(Ahead(68f,-24f),.40f,2,x,z,pad)) return true;
            if (HitsRock(Ahead(28f,-22f),.36f,1,x,z,pad)) return true;
            if (HitsRock(Ahead(62f,26f),.44f,8,x,z,pad)) return true;
            if (HitsRock(Ahead(80f,-8f),.40f,5,x,z,pad)) return true;
        }
        int i0 = Mathf.FloorToInt(x/RockSpacing), j0 = Mathf.FloorToInt(z/RockSpacing);
        for (int j=j0-1; j<=j0+1; j++)
        for (int i=i0-1; i<=i0+1; i++)
        {
            uint site = Hash(layout,i+19,j-7);
            if ((site & 255) > 198) continue;
            float rx = (i + .22f + ((site >> 8) & 255)*(.56f/255))*RockSpacing;
            float rz = (j + .22f + ((site >> 16) & 255)*(.56f/255))*RockSpacing;
            int form = (int)((site >> 4) % 9);
            float scale = RockMeshScale(form,site);
            if (HitsRock(new Vector2(rx,rz),scale,form,x,z,pad) && WoodlandSurvivalMap.MeadowFeature(layout,rx,rz)) return true;
            if ((site & 1024) == 0) continue;
            float ox = 4.2f + ((site >> 20) & 15)*.18f;
            float oz = 3.4f + ((site >> 24) & 15)*.16f;
            int other = form == 3 || form == 4 ? 6 : form == 0 ? 1 : 0;
            if (HitsRock(new Vector2(rx+ox,rz-oz),scale*.82f,other,x,z,pad) && WoodlandSurvivalMap.MeadowFeature(layout,rx+ox,rz-oz)) return true;
        }
        return false;
    }

    static bool HitsRock(Vector2 point, float scale, int form, float x, float z, float pad)
    {
        RockBody(form,scale,out float radius,out _,out _);
        float dx = x-point.x, dz = z-point.y, reach = radius+pad;
        return dx*dx+dz*dz < reach*reach;
    }

    public static void EachPond(WoodlandLayout layout, System.Action<float,float,float,float> visit)
    {
        EnsurePonds(layout);
        for (int i=0; i<ponds.Count; i++)
        {
            var pond = ponds[i];
            visit(pond.X,pond.Z,pond.Radius,pond.Depth);
        }
    }

    static void EnsurePonds(WoodlandLayout layout)
    {
        if (pondSeed == layout.seed && pondSize == layout.size && pondSurvival == WoodlandSurvivalMap.On && ponds.Count > 0) return;
        pondSeed = layout.seed;
        pondSize = layout.size;
        pondSurvival = WoodlandSurvivalMap.On;
        ponds.Clear();
        var showcase = Showcase(layout);
        if (WoodlandSurvivalMap.MeadowFeature(layout,showcase.x,showcase.y))
            ponds.Add(new Pond { X = showcase.x, Z = showcase.y, Radius = 9.4f, Depth = PondDepth });
        int reach = Mathf.CeilToInt(layout.TerrainSize*.5f/PondSpacing)+1;
        var spawn = Spawn(0);
        for (int j=-reach; j<=reach; j++)
        for (int i=-reach; i<=reach; i++)
        {
            uint site = Hash(layout,i-31,j+11);
            if ((site & 255) > 118) continue;
            float x = (i + .30f + ((site >> 8) & 255)*(.40f/255))*PondSpacing;
            float z = (j + .30f + ((site >> 16) & 255)*(.40f/255))*PondSpacing;
            if (layout.EdgeDistance(x,z) < 18) continue;
            if (!WoodlandSurvivalMap.MeadowFeature(layout,x,z)) continue;
            float dx = x-spawn.x, dz = z-spawn.z;
            if (!WoodlandSurvivalMap.On && dx*dx+dz*dz < 78f*78f) continue;
            float sx = x-showcase.x, sz = z-showcase.y;
            if (sx*sx+sz*sz < 42f*42f) continue;
            float radius = 6.6f + ((site >> 24) & 255)*(.018f);
            ponds.Add(new Pond {
                X = x, Z = z, Radius = radius,
                Depth = PondDepth*(.86f+((site >> 20) & 31)*(.006f))
            });
        }
        BuildPondBins(layout);
    }

    public static float PondAt(WoodlandLayout layout, float x, float z)
    {
        EnsurePonds(layout);
        float cover = 0;
        foreach (int index in PondBin(x,z))
        {
            var pond = ponds[index];
            if (Mathf.Abs(x-pond.X) > pond.Radius || Mathf.Abs(z-pond.Z) > pond.Radius) continue;
            float dx = (x-pond.X)/pond.Radius, dz = (z-pond.Z)/(pond.Radius*.88f);
            cover = Mathf.Max(cover,Mathf.SmoothStep(1,0,dx*dx+dz*dz));
        }
        return cover;
    }

    static void BuildPondBins(WoodlandLayout layout)
    {
        pondBinOrigin = -layout.TerrainSize*.5f - PondBinSize;
        pondBinCount = Mathf.CeilToInt((layout.TerrainSize + PondBinSize*2)/PondBinSize)+1;
        pondBins = new System.Collections.Generic.List<int>[pondBinCount*pondBinCount];
        for (int i=0; i<pondBins.Length; i++) pondBins[i] = new System.Collections.Generic.List<int>(2);
        for (int i=0; i<ponds.Count; i++)
        {
            var pond = ponds[i];
            float reach = pond.Radius+18f;
            int minX = PondBinCoord(pond.X-reach), maxX = PondBinCoord(pond.X+reach);
            int minZ = PondBinCoord(pond.Z-reach), maxZ = PondBinCoord(pond.Z+reach);
            for (int iz=minZ; iz<=maxZ; iz++)
            for (int ix=minX; ix<=maxX; ix++)
                pondBins[iz*pondBinCount+ix].Add(i);
        }
    }

    static System.Collections.Generic.List<int> PondBin(float x, float z) =>
        pondBins[PondBinCoord(z)*pondBinCount+PondBinCoord(x)];

    static int PondBinCoord(float value) =>
        Mathf.Clamp(Mathf.FloorToInt((value-pondBinOrigin)/PondBinSize),0,pondBinCount-1);

    public static void Carve(WoodlandLayout layout, float[,] map, ref uint signature)
    {
        int n = map.GetLength(0);
        float size = layout.TerrainSize;
        uint mix = signature;
        EachPond(layout,(cx,cz,radius,depth) =>
        {
            mix = unchecked((mix ^ (uint)Mathf.RoundToInt(cx*10) ^ (uint)Mathf.RoundToInt(cz*17))*16777619);
            int minX = Mathf.Clamp(Mathf.FloorToInt((cx-radius)/size* (n-1) + (n-1)*.5f)-1,0,n-1);
            int maxX = Mathf.Clamp(Mathf.CeilToInt((cx+radius)/size*(n-1) + (n-1)*.5f)+1,0,n-1);
            int minZ = Mathf.Clamp(Mathf.FloorToInt((cz-radius)/size*(n-1) + (n-1)*.5f)-1,0,n-1);
            int maxZ = Mathf.Clamp(Mathf.CeilToInt((cz+radius)/size*(n-1) + (n-1)*.5f)+1,0,n-1);
            for (int iz=minZ; iz<=maxZ; iz++)
            for (int ix=minX; ix<=maxX; ix++)
            {
                float x = (ix/(float)(n-1)-.5f)*size;
                float z = (iz/(float)(n-1)-.5f)*size;
                float dx = (x-cx)/radius, dz = (z-cz)/(radius*.88f);
                float bowl = Mathf.SmoothStep(1,0,dx*dx+dz*dz);
                if (bowl <= 0) continue;
                map[iz,ix] -= depth*bowl/WoodlandLayout.Height;
            }
        });
        signature = mix;
    }

    public static float TallGrassAt(WoodlandLayout layout, float x, float z)
    {
        if (!OnGrassland(layout,x,z,2f)) return 0;
        return 1-PondAt(layout,x,z);
    }

    public static bool OnGrassland(WoodlandLayout layout, float x, float z, float inset = 0f)
    {
        float rim = layout.TerrainSize*.5f - inset;
        return Mathf.Abs(x) <= rim && Mathf.Abs(z) <= rim && WoodlandSurvivalMap.MeadowFeature(layout,x,z);
    }

    static void EachLone(WoodlandLayout layout, int cellX, int cellZ, int cell,
        Action<int,float,float,float,float,int,bool> plant)
    {
        if (!WoodlandSurvivalMap.On)
        {
            PlantLone(layout,20001,Ahead(50f,34f),true,cellX,cellZ,cell,plant);
            PlantLone(layout,20002,Ahead(76f,-38f),true,cellX,cellZ,cell,plant);
            PlantLone(layout,20003,Ahead(94f,16f),true,cellX,cellZ,cell,plant);
        }
        int reach = Mathf.CeilToInt(layout.TerrainSize*.5f/LoneSpacing)+1;
        for (int j=-reach; j<=reach; j++)
        for (int i=-reach; i<=reach; i++)
        {
            uint site = Hash(layout,i+41,j-23);
            if ((site & 255) > 78) continue;
            float x = (i + .24f + ((site >> 8) & 255)*(.52f/255))*LoneSpacing;
            float z = (j + .24f + ((site >> 16) & 255)*(.52f/255))*LoneSpacing;
            if (x < cell*cellX || x >= cell*(cellX+1) || z < cell*cellZ || z >= cell*(cellZ+1)) continue;
            if (!LonePoint(layout,i,j,out var point,out int key,out bool oak,out site)) continue;
            float yaw = ((site >> 4) & 255)*(360f/255);
            float scale = .82f + ((site >> 12) & 255)*(.34f/255);
            int form = (int)((site >> 20) % 5);
            plant(-500000-key,point.x,point.y,yaw,scale,form,oak);
        }
    }

    static void PlantLone(WoodlandLayout layout, int key, Vector2 point, bool oak,
        int cellX, int cellZ, int cell, Action<int,float,float,float,float,int,bool> plant)
    {
        float x = point.x, z = point.y;
        if (x < cell*cellX || x >= cell*(cellX+1) || z < cell*cellZ || z >= cell*(cellZ+1)) return;
        if (SpawnClear(x,z) < .55f || !OnGrassland(layout,x,z,8f)) return;
        uint n = Hash(layout,key,Mathf.RoundToInt(x));
        float yaw = ((n >> 4) & 255)*(360f/255);
        float scale = .92f + ((n >> 12) & 255)*(.22f/255);
        int form = (int)((n >> 20) % 5);
        plant(-500000-key,x,z,yaw,scale,form,true);
    }

    static bool LonePoint(WoodlandLayout layout, int i, int j, out Vector2 point, out int key, out bool oak, out uint site)
    {
        point = default;
        key = 0;
        oak = false;
        site = Hash(layout,i+41,j-23);
        if ((site & 255) > 78) return false;
        float x = (i + .24f + ((site >> 8) & 255)*(.52f/255))*LoneSpacing;
        float z = (j + .24f + ((site >> 16) & 255)*(.52f/255))*LoneSpacing;
        if (!OnGrassland(layout,x,z,8f)) return false;
        if (SpawnClear(x,z) < .55f) return false;
        if (PondAt(layout,x,z) > .06f) return false;
        if (NearRock(layout,x,z,2.4f)) return false;
        bool inOasis = false;
        EachPond(layout,(cx,cz,radius,_) =>
        {
            float dx = x-cx, dz = z-cz;
            if (dx*dx+dz*dz < (radius+16f)*(radius+16f)) inOasis = true;
        });
        if (inOasis) return false;
        point = new Vector2(x,z);
        key = 1 + (i+64) + (j+64)*129;
        oak = true;
        return true;
    }

    static void PlantRock(WoodlandLayout layout, int key, Vector2 point, float scale, int form,
        int cellX, int cellZ, int cell, System.Action<int,float,float,float,float,int> place)
    {
        float x = point.x, z = point.y;
        if (x < cell*cellX || x >= cell*(cellX+1) || z < cell*cellZ || z >= cell*(cellZ+1)) return;
        if (SpawnClear(x,z) < .55f || !OnGrassland(layout,x,z,8f)) return;
        if (PondAt(layout,x,z) > .08f) return;
        uint n = Hash(layout,key,Mathf.RoundToInt(x));
        float yaw = ((n >> 4) & 255)*(360f/255);
        int id = -400000 - key*3;
        place(id,x,z,yaw,scale,form);
    }

    static uint Hash(WoodlandLayout layout, int a, int b)
    {
        uint site = unchecked((uint)layout.CellSeed(a,b) ^ 0x4d454144u);
        site = unchecked((site ^ (site >> 16))*0x7feb352du);
        site ^= site >> 15;
        return site;
    }
}
