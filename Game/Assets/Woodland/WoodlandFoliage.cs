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
    const int CacheLimit = 64;
    const double FrameBudgetMs = 4;
    readonly int grassRadius;
    readonly int stages;
    readonly Dictionary<Vector2Int,Cell> cells = new();
    readonly Dictionary<Vector2Int,Cell> cache = new();
    readonly Queue<Vector2Int> cached = new();
    readonly Queue<Vector2Int> pending = new();
    readonly List<Vector2Int> outgoing = new();
    readonly System.Action<Vector2Int> populate;
    readonly System.Func<Vector2Int,int,double,bool> populateStage;
    readonly System.Action cancelBuild;
    Vector2Int? center;
    Vector2Int? buildingKey;
    int buildingStage;
    Cell building;

    public WoodlandFoliage(System.Action<Vector2Int> populate, int grassRadius = 2,
        int stages = 1, System.Func<Vector2Int,int,double,bool> populateStage = null,
        System.Action cancelBuild = null)
    {
        this.populate = populate;
        this.grassRadius = grassRadius;
        this.stages = Mathf.Max(1,stages);
        this.populateStage = populateStage;
        this.cancelBuild = cancelBuild;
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
        if (buildingKey == key) DropBuild();
        if (!cells.TryGetValue(key,out var cell) && !cache.TryGetValue(key,out cell)) return;
        building = cell;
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
                outgoing.Add(key);
        foreach (var key in outgoing)
        {
            cache[key] = cells[key];
            cached.Enqueue(key);
            cells.Remove(key);
        }
        while (cache.Count > CacheLimit && cached.Count > 0)
        {
            var old = cached.Dequeue();
            if (!cache.Remove(old,out var stale)) continue;
            stale.Clear();
        }
        if (buildingKey != null &&
            (Mathf.Abs(buildingKey.Value.x-next.x)>Radius || Mathf.Abs(buildingKey.Value.y-next.y)>Radius))
            DropBuild();
        for (int ring=0; ring<=Radius; ring++)
        for (int z=-ring; z<=ring; z++)
        for (int x=-ring; x<=ring; x++)
        {
            if (Mathf.Max(Mathf.Abs(x),Mathf.Abs(z)) != ring) continue;
            var key = next + new Vector2Int(x,z);
            if (!cells.ContainsKey(key) && buildingKey != key) pending.Enqueue(key);
        }
    }

    public void Draw(Vector2Int next)
    {
        bool initial = !center.HasValue;
        if (center != next) Plan(next);
        long mark = System.Diagnostics.Stopwatch.GetTimestamp();
        double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        // Build the initial view before revealing it. While moving, keep each
        // frame under a few milliseconds and reuse cells the player just left.
        double budget = initial ? double.PositiveInfinity : FrameBudgetMs;
        bool progressed = false;
        while (buildingKey != null || pending.Count != 0)
        {
            double elapsed = (System.Diagnostics.Stopwatch.GetTimestamp()-mark)*ms;
            if (progressed && elapsed >= budget) break;
            if (buildingKey == null)
            {
                if (Begin(pending.Dequeue()))
                {
                    progressed = true;
                    continue;
                }
            }
            Step(budget-elapsed);
            progressed = true;
            if (buildingStage >= stages)
            {
                cells[buildingKey.Value] = building;
                buildingKey = null;
                building = null;
                buildingStage = 0;
            }
        }
        foreach (var (key,cell) in cells)
            cell.Draw(Mathf.Abs(key.x-next.x)<=grassRadius && Mathf.Abs(key.y-next.y)<=grassRadius);
    }

    bool Begin(Vector2Int key)
    {
        if (cells.ContainsKey(key)) return true;
        if (cache.Remove(key,out var kept))
        {
            cells[key] = kept;
            return true;
        }
        buildingKey = key;
        buildingStage = 0;
        building = new Cell();
        return false;
    }

    void Step(double remainMs)
    {
        bool done = populateStage == null || stages <= 1 || populateStage(buildingKey.Value,buildingStage,remainMs);
        if (populateStage == null || stages <= 1) populate(buildingKey.Value);
        if (done) buildingStage += populateStage != null && stages > 1 ? 1 : stages;
    }

    void DropBuild()
    {
        building?.Clear();
        buildingKey = null;
        building = null;
        buildingStage = 0;
        cancelBuild?.Invoke();
    }
}
