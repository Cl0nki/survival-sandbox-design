using System;
using System.IO;
using UnityEngine;

// Only immutable, public geography. Loot and other hidden state must not use this seed.
[Serializable]
public sealed class WoodlandLayout
{
    public const int Version = 2;
    const int ForestMargin = 144;
    public const float Height = 112;
    public const int Resolution = 1025;
    public int version, seed, size;
    public int TerrainSize => size + 2 * ForestMargin;
    // Ten percent of the playable edge, measured inland from the south boundary.
    public float ClearingZ => -size * .4f;

    public float EdgeDistance(float x, float z) => size * .5f - Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));

    // Map UV: west/south at 0, east/north at 1, covering terrain including the forest margin.
    public Vector2 MapUv(float x, float z) => new(.5f + x / TerrainSize, .5f + z / TerrainSize);

    public Vector3 LimitStep(Vector3 position, Vector3 step, float radius)
    {
        float end = size * .5f - radius;
        step.x = Mathf.Clamp(position.x + step.x,-end,end) - position.x;
        step.z = Mathf.Clamp(position.z + step.z,-end,end) - position.z;
        return step;
    }

    public WoodlandLayout(int seed, int size)
    {
        version = Version;
        this.seed = seed;
        this.size = size;
        Validate();
    }

    void Validate()
    {
        if (version != Version || size < 1000 || size > 4000)
            throw new InvalidDataException("Unsupported woodland version or size (1000–4000 m).");
    }

    public static WoodlandLayout Open(string file, int seed, int size)
    {
        if (File.Exists(file))
        {
            var saved = JsonUtility.FromJson<WoodlandLayout>(File.ReadAllText(file));
            if (saved == null) throw new InvalidDataException("Empty woodland metadata.");
            saved.Validate();
            if (saved.seed != seed || saved.size != size)
                throw new InvalidDataException("Seed or size differs from saved woodland; use a new directory.");
            return saved;
        }
        var layout = new WoodlandLayout(seed, size);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
        File.WriteAllText(file + ".tmp", JsonUtility.ToJson(layout, true));
        File.Move(file + ".tmp", file);
        return layout;
    }

    public int CellSeed(int x, int z) => unchecked(seed * 16777619 ^ x * 73856093 ^ z * 19349663);

    public float[,] Heights(out uint signature)
    {
        // Keep one quantized height across the entire terrain, including the forest margin.
        const float elevation = 32f;
        int level = Mathf.RoundToInt(elevation / Height * 32767);
        var map = new float[Resolution, Resolution];
        // The flat map alone no longer distinguishes worlds with different obstacles.
        signature = unchecked((uint)CellSeed(size, version));
        for (int z = 0; z < Resolution; z++)
        for (int x = 0; x < Resolution; x++)
        {
            map[z,x] = level / 32767f;
            signature = unchecked((signature ^ (uint)level) * 16777619);
        }
        return map;
    }

}
