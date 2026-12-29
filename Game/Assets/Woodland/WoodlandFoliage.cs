using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Keep the source meshes on the GPU. Moving the window only rewrites instance transforms.
sealed class WoodlandFoliage
{
    sealed class Cell
    {
        readonly Dictionary<(Mesh mesh, Material material, int submesh, bool grass), List<Matrix4x4>> batches = new();

        public void Clear()
        {
            foreach (var instances in batches.Values) instances.Clear();
        }

        public void Add(Mesh mesh, Material material, int submesh, bool grass, Matrix4x4 matrix)
        {
            var key = (mesh,material,submesh,grass);
            if (!batches.TryGetValue(key,out var instances))
                batches.Add(key,instances = new List<Matrix4x4>(32));
            instances.Add(matrix);
        }

        public void Draw(bool near)
        {
            foreach (var (key,instances) in batches)
            {
                if (instances.Count == 0 || (key.grass && !near)) continue;
                var settings = new RenderParams(key.material) {
                    shadowCastingMode = CastsShadow(key.grass,key.material) ? ShadowCastingMode.On : ShadowCastingMode.Off,
                    receiveShadows = true
                };
                // Per-cell batches keep culling local. Limit each call even for denser future cells.
                for (int start=0; start<instances.Count; start+=511)
                    Graphics.RenderMeshInstanced(settings,key.mesh,key.submesh,instances,
                        Mathf.Min(511,instances.Count-start),start);
            }
        }
    }

    const int Radius = 3;
    readonly int grassRadius;
    readonly Dictionary<Vector2Int,Cell> cells = new();
    readonly Queue<Vector2Int> pending = new();
    readonly Stack<Vector2Int> outgoing = new();
    readonly System.Action<Vector2Int> populate;
    Vector2Int? center;
    Cell building;

    public WoodlandFoliage(System.Action<Vector2Int> populate, int grassRadius = 2)
    {
        this.populate = populate;
        this.grassRadius = grassRadius;
    }

    // Alpha-cut ferns, bushes and ground plants shimmer in the shadow map.
    // Tree canopies stay, trunks and rocks stay opaque casters.
    static bool CastsShadow(bool grass, Material material)
    {
        if (grass || !material) return false;
        if (!material.IsKeywordEnabled("_ALPHATEST_ON")) return true;
        var map = material.mainTexture;
        return map && map.name is "Fir" or "Pine" or "Birch_green" or "Oak_green";
    }

    public void Add(Mesh mesh, Material material, int submesh, Matrix4x4 matrix)
        => building.Add(mesh,material,submesh,false,matrix);

    public void AddGrass(Mesh mesh, Material material, Matrix4x4 matrix)
        => building.Add(mesh,material,0,true,matrix);

    public void Rebuild(Vector2Int key)
    {
        if (!cells.TryGetValue(key,out building)) return;
        building.Clear();
        populate(key);
        building = null;
    }

    void Plan(Vector2Int next)
    {
        // Recompute from what is actually resident, including when reversing mid-stream.
        center = next;
        pending.Clear();
        outgoing.Clear();
        foreach (var key in cells.Keys)
            if (Mathf.Abs(key.x-next.x)>Radius || Mathf.Abs(key.y-next.y)>Radius)
                outgoing.Push(key);
        for (int ring=0; ring<=Radius; ring++)
        for (int z=-ring; z<=ring; z++)
        for (int x=-ring; x<=ring; x++)
        {
            if (Mathf.Max(Mathf.Abs(x),Mathf.Abs(z)) != ring) continue;
            var key = next + new Vector2Int(x,z);
            if (!cells.ContainsKey(key)) pending.Enqueue(key);
        }
    }

    public void Draw(Vector2Int next)
    {
        bool initial = !center.HasValue;
        if (center != next) Plan(next);
        // Build the initial view before revealing it. While moving, the incoming strip
        // starts 96 m away; recycle just one distant cell each frame, even at corners.
        int budget = initial ? pending.Count : 1;
        while (budget-- > 0 && pending.Count != 0)
        {
            if (outgoing.Count != 0)
            {
                var old = outgoing.Pop();
                building = cells[old];
                cells.Remove(old);
                building.Clear();
            }
            else building = new Cell();
            var key = pending.Dequeue();
            populate(key);
            cells.Add(key,building);
            building = null;
        }
        foreach (var (key,cell) in cells)
            cell.Draw(Mathf.Abs(key.x-next.x)<=grassRadius && Mathf.Abs(key.y-next.y)<=grassRadius);
    }
}
