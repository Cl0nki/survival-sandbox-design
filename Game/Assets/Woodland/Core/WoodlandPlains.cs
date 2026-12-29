using System;
using System.Collections.Generic;
using UnityEngine;

// Open plains for look-dev. Birch copses, grass, large rocks and deep lakes.
public static class WoodlandPlains
{
    public const float ViewYaw = 154f;
    public const float SpawnKeep = 36f;
    public const float LakeDepth = 3.15f;
    public const float ShowcaseRadius = 47f;
    const int CopseTrees = 5;
    const float CopseSpacing = 54f;
    const float LoneSpacing = 52f;
    const float RockSpacing = 34f;
    const float LakeSpacing = 292f;
    const float BinSize = 32f;

    struct Copse
    {
        public Vector2 Center;
        public float Radius;
        public int Key;
    }

    struct Lake
    {
        public float X, Z, Radius, Depth;
    }

    struct Rock
    {
        public Vector2 Point;
        public float Scale;
        public int Form, Key;
    }

    static int readySeed = int.MinValue, readySize;
    static bool readySurvival;
    static WoodlandLayout readyLayout;
    static float binOrigin;
    static int binCount;
    static readonly List<Copse> copses = new();
    static readonly List<Lake> lakes = new();
    static readonly List<Rock> rocks = new();
    static List<int>[] copseBins = Array.Empty<List<int>>();
    static List<int>[] lakeBins = Array.Empty<List<int>>();
    static List<int>[] rockBins = Array.Empty<List<int>>();

    public static Vector3 Spawn(int slot) => new(slot == 0 ? -1.4f : 1.4f,0,-8f);

    public static Vector2 Showcase(WoodlandLayout layout) => Ahead(128f,10f);

    public static float CanopyAt(WoodlandLayout layout, float x, float z)
    {
        Ensure(layout);
        float cover = 0;
        foreach (int index in Bin(copseBins,x,z))
        {
            var copse = copses[index];
            if (!WoodlandSurvivalMap.PlainsFeature(layout,copse.Center.x,copse.Center.y)) continue;
            cover = Mathf.Max(cover,GroveCover(copse.Center,copse.Radius,x,z));
        }
        return cover * SpawnClear(x,z);
    }

    public static void Each(WoodlandLayout layout, int cellX, int cellZ, int cell,
        Action<int,float,float,float,float,int> plant)
    {
        Ensure(layout);
        for (int i=0; i<copses.Count; i++)
        {
            var copse = copses[i];
            if (copse.Center.x+copse.Radius < cell*cellX || copse.Center.x-copse.Radius >= cell*(cellX+1)) continue;
            if (copse.Center.y+copse.Radius < cell*cellZ || copse.Center.y-copse.Radius >= cell*(cellZ+1)) continue;
            PlantCopse(layout,i,copse.Center,copse.Radius,cellX,cellZ,cell,plant);
        }
        EachLone(layout,cellX,cellZ,cell,plant);
    }

    public static bool OnPlains(WoodlandLayout layout, float x, float z, float inset = 0f)
    {
        float rim = layout.TerrainSize*.5f - inset;
        return Mathf.Abs(x) <= rim && Mathf.Abs(z) <= rim && WoodlandSurvivalMap.PlainsFeature(layout,x,z);
    }

    public static Vector2 Ahead(float dist, float side)
    {
        var spawn = Spawn(0);
        float yaw = ViewYaw * Mathf.Deg2Rad;
        return new Vector2(
            spawn.x + Mathf.Sin(yaw)*dist + Mathf.Cos(yaw)*side,
            spawn.z + Mathf.Cos(yaw)*dist - Mathf.Sin(yaw)*side);
    }

    public static void EachRock(WoodlandLayout layout, int cellX, int cellZ, int cell,
        Action<int,float,float,float,float,int> place)
    {
        Ensure(layout);
        for (int i=0; i<rocks.Count; i++)
        {
            var rock = rocks[i];
            PlantRock(layout,rock.Key,rock.Point,rock.Scale,rock.Form,cellX,cellZ,cell,place);
        }
    }

    public static bool NearRock(WoodlandLayout layout, float x, float z, float pad)
    {
        Ensure(layout);
        foreach (int index in Bin(rockBins,x,z))
        {
            var rock = rocks[index];
            if (!WoodlandSurvivalMap.PlainsFeature(layout,rock.Point.x,rock.Point.y)) continue;
            if (HitsRock(rock.Point,rock.Scale,rock.Form,x,z,pad)) return true;
        }
        return false;
    }

    public static void EachLake(WoodlandLayout layout, Action<float,float,float,float> visit)
    {
        Ensure(layout);
        for (int i=0; i<lakes.Count; i++)
        {
            var lake = lakes[i];
            if (!WoodlandSurvivalMap.PlainsFeature(layout,lake.X,lake.Z)) continue;
            visit(lake.X,lake.Z,lake.Radius,lake.Depth);
        }
    }

    public static float LakeAt(WoodlandLayout layout, float x, float z)
    {
        Ensure(layout);
        return LakeCover(x,z);
    }

    public static void Carve(WoodlandLayout layout, float[,] map, ref uint signature)
    {
        Ensure(layout);
        int n = map.GetLength(0);
        float size = layout.TerrainSize;
        uint mix = signature;
        for (int i=0; i<lakes.Count; i++)
        {
            var lake = lakes[i];
            mix = unchecked((mix ^ (uint)Mathf.RoundToInt(lake.X*10) ^ (uint)Mathf.RoundToInt(lake.Z*17))*16777619);
            int minX = Mathf.Clamp(Mathf.FloorToInt((lake.X-lake.Radius)/size*(n-1) + (n-1)*.5f)-2,0,n-1);
            int maxX = Mathf.Clamp(Mathf.CeilToInt((lake.X+lake.Radius)/size*(n-1) + (n-1)*.5f)+2,0,n-1);
            int minZ = Mathf.Clamp(Mathf.FloorToInt((lake.Z-lake.Radius)/size*(n-1) + (n-1)*.5f)-2,0,n-1);
            int maxZ = Mathf.Clamp(Mathf.CeilToInt((lake.Z+lake.Radius)/size*(n-1) + (n-1)*.5f)+2,0,n-1);
            for (int iz=minZ; iz<=maxZ; iz++)
            for (int ix=minX; ix<=maxX; ix++)
            {
                float x = (ix/(float)(n-1)-.5f)*size;
                float z = (iz/(float)(n-1)-.5f)*size;
                float dx = (x-lake.X)/lake.Radius, dz = (z-lake.Z)/(lake.Radius*.90f);
                float bowl = Mathf.SmoothStep(1,0,dx*dx+dz*dz);
                if (bowl <= 0) continue;
                float basin = bowl*bowl*(3-2*bowl);
                map[iz,ix] -= lake.Depth*basin/WoodlandLayout.Height;
            }
        }
        signature = mix;
    }

    static void Ensure(WoodlandLayout layout)
    {
        if (readySeed == layout.seed && readySize == layout.size && readySurvival == WoodlandSurvivalMap.On && copses.Count > 0) return;
        readySeed = layout.seed;
        readySize = layout.size;
        readySurvival = WoodlandSurvivalMap.On;
        readyLayout = layout;
        copses.Clear();
        lakes.Clear();
        rocks.Clear();
        copseBins = Array.Empty<List<int>>();
        lakeBins = Array.Empty<List<int>>();
        rockBins = Array.Empty<List<int>>();
        BuildLakes(layout);
        BuildRocks(layout);
        BuildCopses(layout);
        BuildBins(layout);
    }

    static void BuildLakes(WoodlandLayout layout)
    {
        var showcase = Showcase(layout);
        lakes.Add(new Lake { X = showcase.x, Z = showcase.y, Radius = ShowcaseRadius, Depth = LakeDepth });
        int reach = Mathf.CeilToInt(layout.TerrainSize*.5f/LakeSpacing)+1;
        var spawn = Spawn(0);
        for (int j=-reach; j<=reach; j++)
        for (int i=-reach; i<=reach; i++)
        {
            uint site = Hash(layout,i-31,j+11);
            if ((site & 255) > 206) continue;
            float x = (i + .28f + ((site >> 8) & 255)*(.44f/255))*LakeSpacing;
            float z = (j + .28f + ((site >> 16) & 255)*(.44f/255))*LakeSpacing;
            if (layout.EdgeDistance(x,z) < 56) continue;
            float dx = x-spawn.x, dz = z-spawn.z;
            if (dx*dx+dz*dz < 118f*118f) continue;
            float sx = x-showcase.x, sz = z-showcase.y;
            if (sx*sx+sz*sz < 92f*92f) continue;
            float radius = 33f + ((site >> 24) & 255)*(.036f);
            lakes.Add(new Lake {
                X = x, Z = z, Radius = radius,
                Depth = LakeDepth*(.90f+((site >> 20) & 31)*(.005f))
            });
        }
    }

    static void BuildRocks(WoodlandLayout layout)
    {
        rocks.Add(new Rock { Key = 0, Point = Ahead(38f,-18f), Scale = .48f, Form = 3 });
        rocks.Add(new Rock { Key = 1, Point = Ahead(34f,20f), Scale = .40f, Form = 0 });
        rocks.Add(new Rock { Key = 2, Point = Ahead(58f,12f), Scale = .44f, Form = 6 });
        rocks.Add(new Rock { Key = 3, Point = Ahead(72f,-26f), Scale = .42f, Form = 2 });
        rocks.Add(new Rock { Key = 4, Point = Ahead(26f,-24f), Scale = .38f, Form = 1 });
        rocks.Add(new Rock { Key = 5, Point = Ahead(64f,28f), Scale = .46f, Form = 8 });
        rocks.Add(new Rock { Key = 6, Point = Ahead(86f,-10f), Scale = .42f, Form = 5 });
        rocks.Add(new Rock { Key = 7, Point = Ahead(46f,8f), Scale = .40f, Form = 4 });
        rocks.Add(new Rock { Key = 8, Point = Ahead(92f,22f), Scale = .44f, Form = 7 });
        int reach = Mathf.CeilToInt(layout.TerrainSize*.5f/RockSpacing)+1;
        for (int j=-reach; j<=reach; j++)
        for (int i=-reach; i<=reach; i++)
        {
            uint site = Hash(layout,i+19,j-7);
            if ((site & 255) > 214) continue;
            float x = (i + .20f + ((site >> 8) & 255)*(.60f/255))*RockSpacing;
            float z = (j + .20f + ((site >> 16) & 255)*(.60f/255))*RockSpacing;
            int form = (int)((site >> 4) % 9);
            float scale = RockMeshScale(form,site);
            int key = 12 + (i+64) + (j+64)*129;
            rocks.Add(new Rock { Key = key, Point = new Vector2(x,z), Scale = scale, Form = form });
            if ((site & 768) == 0) continue;
            float ox = 3.8f + ((site >> 20) & 15)*.18f;
            float oz = 3.1f + ((site >> 24) & 15)*.16f;
            int other = form == 3 || form == 4 ? 6 : form == 0 ? 1 : 0;
            rocks.Add(new Rock { Key = key+20000, Point = new Vector2(x+ox,z-oz), Scale = scale*.84f, Form = other });
        }
    }

    static void BuildCopses(WoodlandLayout layout)
    {
        copses.Add(new Copse { Center = Ahead(78f,28f), Radius = 13.2f, Key = 0 });
        copses.Add(new Copse { Center = Ahead(96f,-42f), Radius = 12.4f, Key = 1 });
        int reach = Mathf.CeilToInt(layout.TerrainSize*.5f/CopseSpacing)+1;
        var spawn = Spawn(0);
        for (int j=-reach; j<=reach; j++)
        for (int i=-reach; i<=reach; i++)
        {
            uint site = Hash(layout,i+7,j-13);
            if ((site & 255) > 90) continue;
            float x = (i + .26f + ((site >> 8) & 255)*(.48f/255))*CopseSpacing;
            float z = (j + .26f + ((site >> 16) & 255)*(.48f/255))*CopseSpacing;
            if (!OnPlains(layout,x,z,10f)) continue;
            float dx = x-spawn.x, dz = z-spawn.z;
            if (dx*dx+dz*dz < 52f*52f) continue;
            if (LakeCover(x,z) > .08f) continue;
            if (RockNear(x,z,3.2f)) continue;
            float radius = 10.6f + ((site >> 20) & 31)*.09f;
            copses.Add(new Copse { Center = new Vector2(x,z), Radius = radius, Key = 2+(i+64)+(j+64)*129 });
        }
    }

    static void BuildBins(WoodlandLayout layout)
    {
        binOrigin = -layout.TerrainSize*.5f - BinSize;
        binCount = Mathf.CeilToInt((layout.TerrainSize + BinSize*2)/BinSize)+1;
        copseBins = NewBins();
        lakeBins = NewBins();
        rockBins = NewBins();
        for (int i=0; i<copses.Count; i++) Stamp(copseBins,copses[i].Center.x,copses[i].Center.y,copses[i].Radius+1f,i);
        for (int i=0; i<lakes.Count; i++) Stamp(lakeBins,lakes[i].X,lakes[i].Z,lakes[i].Radius+1f,i);
        for (int i=0; i<rocks.Count; i++)
        {
            WoodlandMeadow.RockBody(rocks[i].Form,rocks[i].Scale,out float radius,out _,out _);
            Stamp(rockBins,rocks[i].Point.x,rocks[i].Point.y,radius+4f,i);
        }
    }

    static List<int>[] NewBins()
    {
        var bins = new List<int>[binCount*binCount];
        for (int i=0; i<bins.Length; i++) bins[i] = new List<int>(4);
        return bins;
    }

    static void Stamp(List<int>[] bins, float x, float z, float radius, int index)
    {
        int minX = BinCoord(x-radius), maxX = BinCoord(x+radius);
        int minZ = BinCoord(z-radius), maxZ = BinCoord(z+radius);
        for (int iz=minZ; iz<=maxZ; iz++)
        for (int ix=minX; ix<=maxX; ix++)
            bins[iz*binCount+ix].Add(index);
    }

    static List<int> Bin(List<int>[] bins, float x, float z) => bins[BinCoord(z)*binCount+BinCoord(x)];

    static int BinCoord(float value) => Mathf.Clamp(Mathf.FloorToInt((value-binOrigin)/BinSize),0,binCount-1);

    static float LakeCover(float x, float z)
    {
        float cover = 0;
        var bucket = lakeBins.Length == 0 ? null : Bin(lakeBins,x,z);
        if (bucket == null)
        {
            for (int i=0; i<lakes.Count; i++)
            {
                var lake = lakes[i];
                if (WoodlandSurvivalMap.On && readyLayout != null && !WoodlandSurvivalMap.PlainsFeature(readyLayout,lake.X,lake.Z)) continue;
                cover = Mathf.Max(cover,LakeCoverAt(lake,x,z));
            }
            return cover;
        }
        foreach (int index in bucket)
        {
            var lake = lakes[index];
            if (WoodlandSurvivalMap.On && !WoodlandSurvivalMap.PlainsFeature(readyLayout,lake.X,lake.Z)) continue;
            cover = Mathf.Max(cover,LakeCoverAt(lake,x,z));
        }
        return cover;
    }

    static float LakeCoverAt(Lake lake, float x, float z)
    {
        float dx = (x-lake.X)/lake.Radius, dz = (z-lake.Z)/(lake.Radius*.90f);
        return Mathf.SmoothStep(1,0,dx*dx+dz*dz);
    }

    static bool RockNear(float x, float z, float pad)
    {
        for (int i=0; i<rocks.Count; i++)
            if (HitsRock(rocks[i].Point,rocks[i].Scale,rocks[i].Form,x,z,pad)) return true;
        return false;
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
        float dx = (x-center.x)/radius, dz = (z-center.y)/(radius*.88f);
        return Mathf.SmoothStep(1,0,dx*dx+dz*dz);
    }

    static void PlantCopse(WoodlandLayout layout, int key, Vector2 center, float radius,
        int cellX, int cellZ, int cell, Action<int,float,float,float,float,int> plant)
    {
        uint seed = Hash(layout,key+3,Mathf.RoundToInt(center.x));
        int count = 3 + (int)(seed % 3);
        for (int i=0; i<count && i<CopseTrees; i++)
        {
            uint n = Hash(layout,key*17+i,i+5);
            float angle = (n & 1023)*(Mathf.PI*2/1023) + ((seed >> 8) & 255)*(.01f);
            float dist = ((n >> 10) & 255)*(radius/255f);
            float x = center.x + Mathf.Sin(angle)*dist;
            float z = center.y + Mathf.Cos(angle)*dist*(.92f+.06f*((n >> 18) & 7));
            if (x < cell*cellX || x >= cell*(cellX+1) || z < cell*cellZ || z >= cell*(cellZ+1)) continue;
            if (SpawnClear(x,z) < .55f || !OnPlains(layout,x,z,8f)) continue;
            if (LakeAt(layout,x,z) > .05f) continue;
            if (NearRock(layout,x,z,1.6f)) continue;
            float yaw = ((n >> 4) & 255)*(360f/255);
            float scale = .84f + ((n >> 12) & 255)*(.38f/255);
            int form = (int)((n >> 20) % 5);
            plant(-200000 - key*CopseTrees - i,x,z,yaw,scale,form);
        }
    }

    static void EachLone(WoodlandLayout layout, int cellX, int cellZ, int cell,
        Action<int,float,float,float,float,int> plant)
    {
        PlantLone(layout,20001,Ahead(44f,36f),cellX,cellZ,cell,plant);
        PlantLone(layout,20002,Ahead(70f,-40f),cellX,cellZ,cell,plant);
        PlantLone(layout,20003,Ahead(88f,18f),cellX,cellZ,cell,plant);
        int reach = Mathf.CeilToInt(layout.TerrainSize*.5f/LoneSpacing)+1;
        for (int j=-reach; j<=reach; j++)
        for (int i=-reach; i<=reach; i++)
        {
            if (!LoneSite(layout,i,j,out float x,out float z,out uint site)) continue;
            if (x < cell*cellX || x >= cell*(cellX+1) || z < cell*cellZ || z >= cell*(cellZ+1)) continue;
            if (!LonePoint(layout,i,j,out var point,out int key,out site)) continue;
            float yaw = ((site >> 4) & 255)*(360f/255);
            float scale = .80f + ((site >> 12) & 255)*(.36f/255);
            int form = (int)((site >> 20) % 5);
            plant(-500000-key,point.x,point.y,yaw,scale,form);
        }
    }

    static void PlantLone(WoodlandLayout layout, int key, Vector2 point,
        int cellX, int cellZ, int cell, Action<int,float,float,float,float,int> plant)
    {
        float x = point.x, z = point.y;
        if (x < cell*cellX || x >= cell*(cellX+1) || z < cell*cellZ || z >= cell*(cellZ+1)) return;
        if (SpawnClear(x,z) < .55f || !OnPlains(layout,x,z,8f)) return;
        if (LakeAt(layout,x,z) > .05f || NearRock(layout,x,z,2.2f)) return;
        uint n = Hash(layout,key,Mathf.RoundToInt(x));
        float yaw = ((n >> 4) & 255)*(360f/255);
        float scale = .90f + ((n >> 12) & 255)*(.24f/255);
        int form = (int)((n >> 20) % 5);
        plant(-500000-key,x,z,yaw,scale,form);
    }

    static bool LoneSite(WoodlandLayout layout, int i, int j, out float x, out float z, out uint site)
    {
        x = 0;
        z = 0;
        site = Hash(layout,i+41,j-23);
        if ((site & 255) > 84) return false;
        x = (i + .24f + ((site >> 8) & 255)*(.52f/255))*LoneSpacing;
        z = (j + .24f + ((site >> 16) & 255)*(.52f/255))*LoneSpacing;
        return true;
    }

    static bool LonePoint(WoodlandLayout layout, int i, int j, out Vector2 point, out int key, out uint site)
    {
        point = default;
        key = 0;
        if (!LoneSite(layout,i,j,out float x,out float z,out site)) return false;
        if (!OnPlains(layout,x,z,8f)) return false;
        if (SpawnClear(x,z) < .55f) return false;
        if (LakeAt(layout,x,z) > .06f) return false;
        if (NearRock(layout,x,z,2.4f)) return false;
        bool inCopse = false;
        foreach (int index in Bin(copseBins,x,z))
        {
            var copse = copses[index];
            float dx = x-copse.Center.x, dz = z-copse.Center.y;
            if (dx*dx+dz*dz < (copse.Radius+8f)*(copse.Radius+8f)) inCopse = true;
        }
        if (inCopse) return false;
        point = new Vector2(x,z);
        key = 1 + (i+64) + (j+64)*129;
        return true;
    }

    static float RockMeshScale(int form, uint site)
    {
        float t = ((site >> 12) & 255)/255f;
        return form is 6 or 7 ? .46f + t*.16f
            : form is 3 or 4 or 5 ? .38f + t*.12f
            : .36f + t*.12f;
    }

    static bool HitsRock(Vector2 point, float scale, int form, float x, float z, float pad)
    {
        WoodlandMeadow.RockBody(form,scale,out float radius,out _,out _);
        float dx = x-point.x, dz = z-point.y, reach = radius+pad;
        return dx*dx+dz*dz < reach*reach;
    }

    static void PlantRock(WoodlandLayout layout, int key, Vector2 point, float scale, int form,
        int cellX, int cellZ, int cell, Action<int,float,float,float,float,int> place)
    {
        float x = point.x, z = point.y;
        if (x < cell*cellX || x >= cell*(cellX+1) || z < cell*cellZ || z >= cell*(cellZ+1)) return;
        if (SpawnClear(x,z) < .55f || !OnPlains(layout,x,z,8f)) return;
        if (LakeAt(layout,x,z) > .08f) return;
        uint n = Hash(layout,key,Mathf.RoundToInt(x));
        float yaw = ((n >> 4) & 255)*(360f/255);
        place(-400000 - key*3,x,z,yaw,scale,form);
    }

    static uint Hash(WoodlandLayout layout, int a, int b)
    {
        uint site = unchecked((uint)layout.CellSeed(a,b) ^ 0x504C414Eu);
        site = unchecked((site ^ (site >> 16))*0x7feb352du);
        site ^= site >> 15;
        return site;
    }
}
