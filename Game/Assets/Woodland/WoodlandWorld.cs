using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Object;

public sealed class WoodlandWorld
{
    internal const int Cell = 32;
    internal const float RockScale = .49f; // Two successive 30% reductions.
    readonly TerrainData data;
    readonly WoodlandLayout layout;
    readonly Transform root;
    readonly YardGeometry art;
    readonly WoodlandFoliage foliage;
    readonly WoodlandHabitat habitat;
    readonly Dictionary<Vector2Int, GameObject> collision = new();
    readonly HashSet<Vector2Int> needed = new();
    readonly List<Vector2Int> expired = new();
    readonly HashSet<int> cleared = new();
    readonly Dictionary<int,Collider> obstacles = new();
    readonly Dictionary<Collider,int> obstacleColliders = new();
    readonly Dictionary<Vector2Int,List<int>> obstacleIds = new();
    public readonly uint Signature;
    readonly WoodlandMeadowHabitat meadow;
    readonly WoodlandPlainsHabitat plains;
    public readonly bool Range, Meadow, Plains, Survival;
    public bool OpenYard => Range;
    public WoodlandRange Yard { get; private set; }
    public WoodlandPoiHut Hut { get; }
    public WoodlandPoiCamp Camp { get; }
    public WoodlandLayout Layout => layout;

    public WoodlandWorld(WoodlandLayout layout, bool server, bool range = false, bool meadow = false, bool plains = false, bool survival = false)
    {
        this.layout = layout;
        Range = range;
        Meadow = meadow;
        Plains = plains;
        Survival = survival;
        WoodlandSurvivalMap.Bind(layout,survival);
        root = new GameObject("Woodland").transform;
        data = new TerrainData {
            heightmapResolution = WoodlandLayout.Resolution,
            size = new Vector3(layout.TerrainSize, WoodlandLayout.Height, layout.TerrainSize)
        };
        var heights = layout.Heights(out uint signature);
        if (range) signature ^= 0x52414E47;
        if (meadow)
        {
            signature ^= 0x4D454144;
            WoodlandMeadow.Carve(layout,heights,ref signature);
        }
        if (plains)
        {
            signature ^= 0x504C414E;
            WoodlandPlains.Carve(layout,heights,ref signature);
        }
        if (survival)
        {
            signature ^= 0x53555256;
            WoodlandMeadow.Carve(layout,heights,ref signature);
            WoodlandPlains.Carve(layout,heights,ref signature);
        }
        // Include permanent POI geography in the handshake without invalidating
        // existing layout.json or changing the seed's terrain.
        bool hasHut = range || survival || !meadow && !plains;
        if (hasHut) signature ^= 0x48555431 ^ 0x43414D31;
        Signature = signature;
        data.SetHeights(0, 0, heights);
        if (hasHut)
        {
            var centre = range ? WoodlandPoi.RangeHutCentre : WoodlandPoi.HutCentre(layout);
            Hut = new WoodlandPoiHut(root,new Vector3(centre.x,Ground(centre.x,centre.y),centre.y),!server);
            var camp = range ? WoodlandPoi.RangeCampCentre : WoodlandPoi.CampCentre(layout);
            Camp = new WoodlandPoiCamp(root,new Vector3(camp.x,Ground(camp.x,camp.y),camp.y),!server);
        }
        var origin = new Vector3(-layout.TerrainSize * .5f, 0, -layout.TerrainSize * .5f);
        if (server)
        {
            var ground = new GameObject("Ground");
            ground.transform.position = origin;
            ground.AddComponent<TerrainCollider>().terrainData = data;
            // Stop collision sliding at the tree line as well as limiting walking input.
            foreach (int sign in new[] { -1, 1 })
            {
                float edge = sign * (layout.size*.5f + 1);
                var side = root.gameObject.AddComponent<BoxCollider>();
                side.center = new Vector3(edge,WoodlandLayout.Height*.5f,0);
                side.size = new Vector3(2,WoodlandLayout.Height,layout.TerrainSize);
                var end = root.gameObject.AddComponent<BoxCollider>();
                end.center = new Vector3(0,WoodlandLayout.Height*.5f,edge);
                end.size = new Vector3(layout.TerrainSize,WoodlandLayout.Height,2);
            }
            if (range) Yard = new WoodlandRange(false, Ground(0,0));
            Physics.SyncTransforms();
            return;
        }
        var terrain = Terrain.CreateTerrainGameObject(data).GetComponent<Terrain>();
        terrain.transform.position = origin;
        terrain.materialTemplate = Resources.Load<Material>("WoodlandGround");
        terrain.heightmapPixelError = 1;
        terrain.shadowCastingMode = ShadowCastingMode.Off;
        if (range)
        {
            PaintRangeGround();
            Yard = new WoodlandRange(true, Ground(0,0));
            DrawBoundary();
            return;
        }
        foliage = new WoodlandFoliage(Populate, meadow || plains || survival ? 3 : 2,
            survival ? 5 : 1, survival ? PopulateFoliageStage : null,
            survival ? CancelFoliageBuild : null);
        art = new YardGeometry(natureOnly: true, emitInstance: foliage.Add);
        if (survival)
            art.WarmNature("SpreadingBirch","SlenderBirch","Birch","Oak","Spruce","TallSpruce","Snag",
                "RockLarge","MeadowRockBoulder","MeadowRockUpright","MeadowRockStand","MeadowRockPillar",
                "MeadowRockCluster","MeadowRockSlab","MeadowRockShelf","MeadowRockMound",
                "Wildflower","WildflowerPink","GrassFlowers","GrassShort","GrassB","Bush","Juniper",
                "ReedTall","ReedTallB","LakeReeds","Reeds","WaterLilyBloom","WaterLeaf","WaterLeafB","WaterLilyPad");
        if (meadow)
        {
            this.meadow = new WoodlandMeadowHabitat(layout,data,art,foliage,Ground);
            this.meadow.Paint();
            this.meadow.PlaceWater(root);
            DrawBoundary();
            return;
        }
        if (plains)
        {
            this.plains = new WoodlandPlainsHabitat(layout,data,art,foliage,Ground);
            this.plains.Paint();
            this.plains.PlaceWater(root);
            DrawBoundary();
            return;
        }
        habitat = new WoodlandHabitat(layout,data,art,foliage,Ground);
        if (survival)
        {
            this.meadow = new WoodlandMeadowHabitat(layout,data,art,foliage,Ground);
            this.plains = new WoodlandPlainsHabitat(layout,data,art,foliage,Ground);
            PaintSurvival();
            WoodlandMeadow.PondAt(layout,0,layout.ClearingZ);
            WoodlandPlains.CanopyAt(layout,0,layout.ClearingZ);
            this.meadow.PlaceWater(root);
            this.plains.PlaceWater(root);
            DrawBoundary();
            return;
        }
        habitat.Paint();
        DrawBoundary();
    }

    void PaintSurvival()
    {
        int n = layout.size > 2000 ? 2048 : 1024;
        data.alphamapResolution = n;
        var forestLayers = habitat.Layers();
        var meadowLayers = meadow.Layers();
        var plainsLayers = plains.Layers();
        var layers = new TerrainLayer[forestLayers.Length+meadowLayers.Length+plainsLayers.Length];
        forestLayers.CopyTo(layers,0);
        meadowLayers.CopyTo(layers,forestLayers.Length);
        plainsLayers.CopyTo(layers,forestLayers.Length+meadowLayers.Length);
        data.terrainLayers = layers;
        var weights = new float[n,n,layers.Length];
        float spacing = (float)layout.TerrainSize/n, start = spacing*.5f - layout.TerrainSize*.5f;
        var forest = new float[forestLayers.Length];
        var grass = new float[meadowLayers.Length];
        var open = new float[plainsLayers.Length];
        for (int z=0; z<n; z++)
        for (int x=0; x<n; x++)
        {
            float px = start + x*spacing, pz = start + z*spacing;
            WoodlandSurvivalMap.Weights(layout,px,pz,out float fw,out float mw,out float pw);
            if (fw > .001f) habitat.Sample(px,pz,forest,0);
            else System.Array.Clear(forest,0,forest.Length);
            if (mw > .001f) meadow.Sample(px,pz,grass,0);
            else System.Array.Clear(grass,0,grass.Length);
            if (pw > .001f) plains.Sample(px,pz,open,0);
            else System.Array.Clear(open,0,open.Length);
            float sum = 0;
            for (int i=0; i<forest.Length; i++)
            {
                weights[z,x,i] = forest[i]*fw;
                sum += weights[z,x,i];
            }
            for (int i=0; i<grass.Length; i++)
            {
                weights[z,x,forest.Length+i] = grass[i]*mw;
                sum += weights[z,x,forest.Length+i];
            }
            for (int i=0; i<open.Length; i++)
            {
                weights[z,x,forest.Length+grass.Length+i] = open[i]*pw;
                sum += weights[z,x,forest.Length+grass.Length+i];
            }
            if (sum < .001f) { weights[z,x,3] = 1; continue; }
            for (int i=0; i<layers.Length; i++) weights[z,x,i] /= sum;
        }
        data.SetAlphamaps(0,0,weights);
    }

    void DrawBoundary()
    {
        float edge = layout.size * .5f;
        var line = new GameObject("World boundary").AddComponent<LineRenderer>();
        line.transform.SetParent(root, false);
        line.transform.SetPositionAndRotation(Vector3.up * (Ground(0,0) + .14f), Quaternion.Euler(90,0,0));
        line.useWorldSpace = false;
        line.alignment = LineAlignment.TransformZ;
        line.loop = true;
        line.widthMultiplier = .085f;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.sharedMaterial = new Material(Resources.Load<Shader>("WoodlandBlueprint")) {
            color = new Color(.95f, .89f, .72f, .62f)
        };
        line.positionCount = 4;
        line.SetPositions(new[] {
            new Vector3(-edge,-edge,0), new Vector3(-edge,edge,0),
            new Vector3(edge,edge,0), new Vector3(edge,-edge,0)
        });
    }

    void PaintRangeGround()
    {
        const int n = 64;
        var texture = new Texture2D(n,n,TextureFormat.RGB24,true);
        var pixels = new Color32[n*n];
        var dirt = new Color32(126,124,118,255);
        var fleck = new Color32(112,110,106,255);
        for (int i=0; i<pixels.Length; i++)
            pixels[i] = (i*17+i/n*13)%7 == 0 ? fleck : dirt;
        texture.SetPixels32(pixels);
        texture.Apply(true,true);
        data.terrainLayers = new[] {
            new TerrainLayer {
                diffuseTexture = texture,
                tileSize = new Vector2(4.2f,4.2f),
                smoothness = 0,
                metallic = 0
            }
        };
        data.alphamapResolution = 32;
        var weights = new float[32,32,1];
        for (int z=0; z<32; z++)
        for (int x=0; x<32; x++)
            weights[z,x,0] = 1;
        data.SetAlphamaps(0,0,weights);
    }

    public float Ground(float x, float z) => data.GetInterpolatedHeight(.5f + x/layout.TerrainSize, .5f + z/layout.TerrainSize);

    readonly Dictionary<int,SiteData> floors = new();

    public float Surface(float x, float z, float feet = float.NegativeInfinity)
    {
        var point = new Vector3(x,0,z);
        float surface = Ground(x,z);
        if (Hut != null && Hut.OnFloor(x,z)) surface = Mathf.Max(surface,Hut.Position.y+WoodlandPoi.Floor);
        foreach (var tile in floors.Values)
        {
            if (tile.Level > 0 && tile.Point.y > feet+.55f || tile.Point.y <= surface) continue;
            if (tile.DistanceSquared(point,true) < .0001f) surface = tile.Point.y;
        }
        return surface;
    }

    public void SetFloor(SiteData tile)
    {
        if (tile.Kind == SiteKind.Deck)
        {
            floors[tile.Id] = tile;
            return;
        }
        bool changed = tile.Floor && tile.Complete ? floors.TryAdd(tile.Id,tile) : floors.Remove(tile.Id,out tile);
        if (!changed || foliage == null) return;
        var min = CellAt(tile.Point-Vector3.one*5);
        var max = CellAt(tile.Point+Vector3.one*5);
        for (int x=min.x; x<=max.x; x++)
        for (int z=min.y; z<=max.y; z++) foliage.Rebuild(new Vector2Int(x,z));
    }

    public bool BuildGround(Vector2 point, SiteKind kind, byte rotation, float feet, out Vector3 ground)
    {
        ground = default;
        if (!float.IsFinite(point.x) || !float.IsFinite(point.y) || layout.EdgeDistance(point.x,point.y) < 1 || PoiReserved(point.x,point.y))
            return false;
        ground = new Vector3(point.x,Ground(point.x,point.y),point.y);
        if (kind == SiteKind.Flag)
        {
            ground.y += .12f;
            return true;
        }
        var item = new SiteData { Kind = kind, Rotation = rotation };
        if (item.Edge || item.Stair)
        {
            ground.y = feet;
            return true;
        }
        if (item.Furniture)
        {
            // Layout snaps to a completed floor and checks full support there.
            foreach (var floor in floors.Values)
                if (Mathf.Abs(floor.Point.y-feet) < 1.25f && floor.DistanceSquared(ground,true) < .0001f)
                { ground.y = floor.Point.y; return true; }
        }
        return true;
    }

    bool FloorOnMap(SiteData tile)
    {
        var basis = tile.Basis;
        for (int x=-1; x<=1; x++)
        for (int z=-1; z<=1; z++)
        {
            var p = tile.Point+basis*new Vector3(x*WoodlandGrid.Half,0,z*WoodlandGrid.Half);
            if (layout.EdgeDistance(p.x,p.z)<.35f) return false;
        }
        return true;
    }

    public bool Fits(SiteData tile)
    {
        if (Hut != null)
        {
            var footprint = tile.Floor ? new Vector2(WoodlandGrid.Half,WoodlandGrid.Half) : tile.Edge ? new Vector2(WoodlandGrid.Half,.12f) : tile.Footprint;
            if (PoiReserved(tile.Point.x,tile.Point.z,footprint.magnitude)) return false;
        }
        // Test the snapped footprint, not the original cursor position and yaw.
        if (tile.Furniture || tile.Walkway || tile.Ladder || tile.WalkStair)
        {
            var half = tile.Footprint;
            for (int x=-1; x<=1; x++)
            for (int z=-1; z<=1; z++)
            {
                var p = tile.Point+tile.Basis*new Vector3(x*half.x,0,z*half.y);
                if (layout.EdgeDistance(p.x,p.z) < .1f) return false;
            }
        }
        if (!tile.Floor || tile.Level > 0) return true;
        return FloorOnMap(tile);
    }

    public Vector3 Spawn(int slot)
    {
        if (Range)
        {
            var spawn = WoodlandRange.Spawn(slot);
            spawn.y = Ground(spawn.x,spawn.z)+.08f;
            return spawn;
        }
        if (Meadow)
        {
            var spawn = WoodlandMeadow.Spawn(slot);
            spawn.y = Ground(spawn.x,spawn.z)+.08f;
            return spawn;
        }
        if (Plains)
        {
            var spawn = WoodlandPlains.Spawn(slot);
            spawn.y = Ground(spawn.x,spawn.z)+.08f;
            return spawn;
        }
        float x = slot == 0 ? -1.5f : 1.5f;
        return new Vector3(x, Ground(x,layout.ClearingZ) + .08f, layout.ClearingZ);
    }

    internal static Vector2Int CellAt(Vector3 pos) => new(Mathf.FloorToInt(pos.x / Cell), Mathf.FloorToInt(pos.z / Cell));

    public void ClearObstacle(WoodlandWire.ClearedObstacle change)
    {
        if (!cleared.Add(change.Id)) return;
        if (obstacles.Remove(change.Id,out var collider))
        {
            collider.enabled = false;
            obstacleColliders.Remove(collider);
        }
        foliage?.Rebuild(change.Cell);
    }

    public void RestoreObstacle(WoodlandWire.RestoredObstacle change)
    {
        if (!cleared.Remove(change.Id)) return;
        if (collision.ContainsKey(change.Cell))
        {
            foreach (int id in obstacleIds[change.Cell])
                if (obstacles.Remove(id,out var collider)) obstacleColliders.Remove(collider);
            obstacleIds.Remove(change.Cell);
            Destroy(collision[change.Cell]);
            collision.Remove(change.Cell);
            Populate(change.Cell,null,art != null);
        }
        foliage?.Rebuild(change.Cell);
    }

    public void Draw(Vector3 pos) => foliage?.Draw(CellAt(pos));

    public bool PoiReserved(float x,float z,float pad = 0f) =>
        (Hut != null && Mathf.Abs(x-Hut.Position.x)<WoodlandPoi.ReserveX+pad && Mathf.Abs(z-Hut.Position.z)<WoodlandPoi.ReserveZ+pad) ||
        (Camp != null && Mathf.Abs(x-Camp.Position.x)<WoodlandPoi.CampReserve+pad && Mathf.Abs(z-Camp.Position.z)<WoodlandPoi.CampReserve+pad);
    public bool PoiOpenView(Vector3 eye,Vector3 target) => (Hut == null || Hut.OpenView(eye,target)) &&
        (Camp == null || Camp.OpenView(eye,target));
    public bool PoiWoodFloor(Vector3 feet) => Hut != null && Hut.OnFloor(feet.x,feet.z) &&
        Mathf.Abs(feet.y-Hut.Position.y-WoodlandPoi.Floor)<.35f;

    // Server collision must be complete before moving either player, independent of rendering.
    public void Include(Vector3 pos)
    {
        const int radius = 1;
        var center = CellAt(pos);
        for (int z=-radius; z<=radius; z++)
        for (int x=-radius; x<=radius; x++)
            needed.Add(center + new Vector2Int(x,z));
    }

    public void Stream(Vector3 pos)
    {
        Include(pos);
        if (Refresh()) Physics.SyncTransforms();
    }

    public bool Refresh()
    {
        bool changed = false;
        int loaded = 0;
        foreach (var key in needed)
            if (!collision.ContainsKey(key))
            {
                Populate(key,null,art != null);
                changed = true;
                // One new collision cell per frame keeps a 32 m step from hitching.
                if (art != null && ++loaded >= 1) break;
            }
        foreach (var key in collision.Keys)
            if (!needed.Contains(key)) expired.Add(key);
        foreach (var key in expired)
        {
            foreach (int id in obstacleIds[key])
                if (obstacles.Remove(id,out var collider)) obstacleColliders.Remove(collider);
            obstacleIds.Remove(key);
            Destroy(collision[key]);
            collision.Remove(key);
            changed = true;
        }
        expired.Clear();
        needed.Clear();
        return changed;
    }

    void Populate(Vector2Int key) => Populate(key,null);

    // Far item patches need the same obstacle positions for placement, not live colliders.
    // solidsOnly rebuilds the same trunks on the client so interaction can test line of sight.
    internal void Populate(Vector2Int key, Dictionary<int,WoodlandWire.ResourceNode> resourceNodes, bool solidsOnly = false)
    {
        GameObject group = null;
        if (resourceNodes == null && (art == null || solidsOnly))
        {
            group = new GameObject($"Woods {key}");
            group.transform.SetParent(root);
            collision.Add(key,group);
            obstacleIds.Add(key,new List<int>());
        }
        if (OpenYard) return;
        if (Meadow)
        {
            PopulateMeadow(key,resourceNodes,solidsOnly,group);
            return;
        }
        if (Plains)
        {
            PopulatePlains(key,resourceNodes,solidsOnly,group);
            return;
        }
        ScatterForest(key,resourceNodes,solidsOnly,group);
        FinishForest(key,resourceNodes,solidsOnly,group);
    }

    const int ScatterCount = 136;
    Vector2Int? plainsFloor, meadowFloor, habitatFloor, scatterKey, biomeKey;
    System.Random scatterRng;
    int scatterI;
    bool cellForest, cellMeadow, cellPlains;

    void CancelFoliageBuild()
    {
        plainsFloor = meadowFloor = habitatFloor = scatterKey = null;
        scatterRng = null;
        plains?.CancelSlice();
        meadow?.CancelSlice();
        habitat?.CancelSlice();
    }

    void SampleBiome(Vector2Int key)
    {
        if (biomeKey == key) return;
        biomeKey = key;
        cellForest = cellMeadow = cellPlains = !Survival;
        if (!Survival) return;
        float x0 = Cell*key.x, z0 = Cell*key.y;
        for (int j=0; j<=4; j++)
        for (int i=0; i<=4; i++)
        {
            float x = x0+Cell*i/4f, z = z0+Cell*j/4f;
            WoodlandSurvivalMap.Weights(layout,x,z,out float forest,out float meadowWeight,out float plainsWeight);
            if (forest > .06f || WoodlandSurvivalMap.Forest(layout,x,z)) cellForest = true;
            if (meadowWeight > .06f || WoodlandSurvivalMap.Meadow(layout,x,z)) cellMeadow = true;
            if (plainsWeight > .06f || WoodlandSurvivalMap.Plains(layout,x,z)) cellPlains = true;
        }
    }

    static double SliceBudget(double budgetMs) =>
        double.IsPositiveInfinity(budgetMs) ? budgetMs : System.Math.Min(3,System.Math.Max(.35,budgetMs));

    internal bool PopulateFoliageStage(Vector2Int key, int stage, double budgetMs)
    {
        SampleBiome(key);
        double budget = SliceBudget(budgetMs);
        if (stage == 0) return ScatterForestSlice(key,budget);
        if (stage == 1)
        {
            if (!cellMeadow || meadow == null) return true;
            if (meadowFloor != key)
            {
                PopulateMeadow(key,null,false,null,false);
                meadow.BeginSlice(key);
                meadowFloor = key;
            }
            if (!meadow.Slice(Cell,floors.Values,budget)) return false;
            meadowFloor = null;
            return true;
        }
        if (stage == 2)
        {
            if (!cellPlains) return true;
            PopulatePlains(key,null,false,null,false);
            return true;
        }
        if (stage == 3)
        {
            if (!cellPlains || plains == null) return true;
            if (plainsFloor != key)
            {
                plains.BeginSlice(key);
                plainsFloor = key;
            }
            if (!plains.Slice(Cell,floors.Values,budget)) return false;
            plainsFloor = null;
            return true;
        }
        if (!cellForest || habitat == null) return true;
        if (habitatFloor != key)
        {
            habitat.BeginSlice(key,cleared.Contains);
            habitatFloor = key;
        }
        if (!habitat.Slice(Cell,floors.Values,budget)) return false;
        habitatFloor = null;
        return true;
    }

    void ScatterForest(Vector2Int key, Dictionary<int,WoodlandWire.ResourceNode> resourceNodes, bool solidsOnly, GameObject group)
    {
        var rng = new System.Random(layout.CellSeed(key.x, key.y));
        for (int i=0; i<ScatterCount; i++)
            ScatterOne(key,resourceNodes,solidsOnly,group,rng,i);
    }

    bool ScatterForestSlice(Vector2Int key, double budgetMs)
    {
        if (scatterKey != key || scatterRng == null)
        {
            scatterKey = key;
            scatterRng = new System.Random(layout.CellSeed(key.x, key.y));
            scatterI = 0;
        }
        long mark = System.Diagnostics.Stopwatch.GetTimestamp();
        double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        while (scatterI < ScatterCount)
        {
            ScatterOne(key,null,false,null,scatterRng,scatterI);
            scatterI++;
            if ((System.Diagnostics.Stopwatch.GetTimestamp()-mark)*ms >= budgetMs) return scatterI >= ScatterCount;
        }
        scatterKey = null;
        scatterRng = null;
        return true;
    }

    void ScatterOne(Vector2Int key, Dictionary<int,WoodlandWire.ResourceNode> resourceNodes, bool solidsOnly, GameObject group,
        System.Random rng, int i)
    {
        float Next() => (float)rng.NextDouble();
        // Keep the original scatter and fill the woods with a jittered second
        // layer. One candidate per ~5 m square avoids bunching all the new trunks.
        const int original = 100, grid = 6;
        int tile = i-original;
        bool extra = tile >= 0;
        float u = Next(), v = Next();
        if (extra)
        {
            u = (tile%grid + .16f + u*.68f)/grid;
            v = (tile/grid + .16f + v*.68f)/grid;
        }
        float x = Cell * (key.x + u), z = Cell * (key.y + v);
        float edge = layout.EdgeDistance(x,z);
        bool interior = edge > 3 + 2 * Mathf.Sin(x*.27f + z*.33f);
        if (extra && !interior) return;
        if (!extra && i >= 22 && interior) return;
        if (i >= 52 && edge < -12) return;
        // Keep the starting glade free of trunks and rocks, without advancing the cell RNG.
        float depth = z - layout.ClearingZ;
        if (depth*depth + x*x < 26f*26f) return;
        bool rock = !extra && Next() < (edge < 4 ? .09f : .23f);
        float yaw = Next()*360, scale = .62f + .54f*Next();
        int form = rock ? 0 : rng.Next(5);
        // Thin the transitions identically on both peers without consuming another draw.
        if (rock) scale *= RockScale;
        else if (Mathf.Repeat(i*.618034f,1) >= (Survival ? WoodlandSurvivalMap.ForestCanopy(layout,x,z) : layout.CanopyAt(x,z))) return;
        // Reserve the hut and its approach without changing the existing
        // random stream or IDs of obstacles elsewhere in this cell.
        if (PoiReserved(x,z)) return;
        if (Survival && !WoodlandSurvivalMap.Forest(layout,x,z)) return;
        // Negative IDs encode the cell and the original candidate, not draw order.
        int id = -1 - ((key.x+128)*256 + key.y+128)*256 - i;
        if (cleared.Contains(id)) return;
        float h = Ground(x,z);
        if (resourceNodes != null)
        {
            if (edge >= 0)
                resourceNodes[id] = new WoodlandWire.ResourceNode {
                    Id = id, Position = new Vector3(x,h,z),
                    Tool = rock ? Item.Pick : Item.Axe,
                    Yield = rock ? new ItemStack(Item.Stone,4) : new ItemStack(Item.Wood,5)
                };
        }
        else if (!solidsOnly && art != null)
        {
            bool placed = rock
                ? art.Nature("RockLarge",x,h-.16f*RockScale,z,yaw,.23f*scale)
                : habitat.Tree(x,h,z,yaw,scale,form);
            if (!placed)
            {
                if (rock) art.Box(x,h+.45f*RockScale,z,1.7f*RockScale,RockScale,1.7f*RockScale,0x77756c);
                else
                {
                    art.Drum(x,h+2,z,.46f,4,0x614933);
                    art.Place(art.Crown,new Vector3(x,h+2,z),new Vector3(2,5,2),art.Paint(0x395635),Quaternion.identity);
                }
            }
        }
        else if (edge >= -1)
        {
            var obstacle = group.AddComponent<CapsuleCollider>();
            obstacle.height = (rock ? 1.8f : 5)*scale;
            obstacle.radius = (rock ? .85f : .24f)*scale;
            float sink = rock ? .15f*RockScale : .15f;
            obstacle.center = new Vector3(x,h+obstacle.height*.5f-sink,z);
            Bind(key,id,obstacle);
        }
    }

    void FinishForest(Vector2Int key, Dictionary<int,WoodlandWire.ResourceNode> resourceNodes, bool solidsOnly, GameObject group)
    {
        // Roots and saplings stay walk-through, but a swing still needs a hit volume.
        if (art == null && group != null) PlantGrowth(key,group);
        if (Survival)
        {
            SampleBiome(key);
            if (cellMeadow) PopulateMeadow(key,resourceNodes,solidsOnly,group);
            if (cellPlains) PopulatePlains(key,resourceNodes,solidsOnly,group);
        }
        if (solidsOnly) return;
        if (resourceNodes != null)
        {
            WoodlandRoots.Each(layout,key.x,key.y,Cell,(x,z) => HidesRoot(x,z),(id,x,z,_,_) =>
            {
                if (cleared.Contains(id) || layout.EdgeDistance(x,z) < 0) return;
                if (Survival && !WoodlandSurvivalMap.Forest(layout,x,z)) return;
                resourceNodes[id] = new WoodlandWire.ResourceNode {
                    Id = id, Position = new Vector3(x,Ground(x,z),z),
                    Tool = Item.Axe, Yield = new ItemStack(Item.Wood,1)
                };
            });
            WoodlandSaplings.Each(layout,key.x,key.y,Cell,(x,z) => HidesRoot(x,z),(id,x,z) =>
            {
                if (cleared.Contains(id) || layout.EdgeDistance(x,z) < 0) return;
                if (Survival && !WoodlandSurvivalMap.Forest(layout,x,z)) return;
                resourceNodes[id] = new WoodlandWire.ResourceNode {
                    Id = id, Position = new Vector3(x,Ground(x,z),z),
                    Tool = Item.Axe, Yield = new ItemStack(Item.Fibre,WoodlandSaplings.Hits)
                };
            });
        }
        if (!Survival || cellForest) habitat?.Populate(key,Cell,floors.Values,cleared.Contains);
    }

    void PopulateMeadow(Vector2Int key, Dictionary<int,WoodlandWire.ResourceNode> resourceNodes, bool solidsOnly, GameObject group)
        => PopulateMeadow(key,resourceNodes,solidsOnly,group,true);

    void PopulateMeadow(Vector2Int key, Dictionary<int,WoodlandWire.ResourceNode> resourceNodes, bool solidsOnly, GameObject group, bool floor)
    {
        WoodlandMeadow.Each(layout,key.x,key.y,Cell,(id,x,z,yaw,scale,form,oak) =>
        {
            if (cleared.Contains(id)) return;
            float h = Ground(x,z);
            if (resourceNodes != null)
            {
                if (!Survival || layout.EdgeDistance(x,z) < 0) return;
                resourceNodes[id] = new WoodlandWire.ResourceNode {
                    Id = id, Position = new Vector3(x,h,z),
                    Tool = Item.Axe, Yield = new ItemStack(Item.Wood,5)
                };
                return;
            }
            if (!solidsOnly && art != null)
            {
                if (meadow == null || !meadow.Tree(x,h,z,yaw,scale,form,oak))
                {
                    art.Drum(x,h+2,z,.46f,4,0x5a4632);
                    art.Place(art.Crown,new Vector3(x,h+3.2f,z),new Vector3(3.4f,4.2f,3.4f),art.Paint(0x4f8a34),Quaternion.identity);
                }
                return;
            }
            if (group == null || !WoodlandMeadow.OnGrassland(layout,x,z,1f)) return;
            var obstacle = group.AddComponent<CapsuleCollider>();
            obstacle.height = 6.4f*scale;
            obstacle.radius = .40f*scale;
            obstacle.center = new Vector3(x,h+obstacle.height*.5f-.15f,z);
            Bind(key,id,obstacle);
        });
        WoodlandMeadow.EachRock(layout,key.x,key.y,Cell,(id,x,z,yaw,scale,form) =>
        {
            if (cleared.Contains(id)) return;
            float h = Ground(x,z);
            if (resourceNodes != null)
            {
                if (!Survival || layout.EdgeDistance(x,z) < 0) return;
                resourceNodes[id] = new WoodlandWire.ResourceNode {
                    Id = id, Position = new Vector3(x,h,z),
                    Tool = Item.Pick, Yield = new ItemStack(Item.Stone,4)
                };
                return;
            }
            WoodlandMeadow.RockBody(form,scale,out float radius,out float height,out float sink);
            if (!solidsOnly && art != null)
            {
                string mesh = WoodlandMeadow.RockMesh(form);
                if (!art.HasNatureMesh(mesh)) mesh = "RockLarge";
                if (!art.Nature(mesh,x,h-sink,z,yaw,scale))
                    art.Box(x,h+height*.5f,z,radius*1.6f,height,radius*1.6f,0x6d6a62,yaw);
                return;
            }
            if (group == null || !WoodlandMeadow.OnGrassland(layout,x,z,1f)) return;
            Bind(key,id,RockBlock(group,x,z,yaw,radius,height,sink));
        });
        if (!solidsOnly && floor) meadow?.Populate(key,Cell,floors.Values);
    }

    void PopulatePlains(Vector2Int key, Dictionary<int,WoodlandWire.ResourceNode> resourceNodes, bool solidsOnly, GameObject group)
        => PopulatePlains(key,resourceNodes,solidsOnly,group,true);

    void PopulatePlains(Vector2Int key, Dictionary<int,WoodlandWire.ResourceNode> resourceNodes, bool solidsOnly, GameObject group, bool floor)
    {
        WoodlandPlains.Each(layout,key.x,key.y,Cell,(id,x,z,yaw,scale,form) =>
        {
            if (Survival) id -= 1000000;
            if (cleared.Contains(id)) return;
            float h = Ground(x,z);
            if (resourceNodes != null)
            {
                if (!Survival || layout.EdgeDistance(x,z) < 0) return;
                resourceNodes[id] = new WoodlandWire.ResourceNode {
                    Id = id, Position = new Vector3(x,h,z),
                    Tool = Item.Axe, Yield = new ItemStack(Item.Wood,5)
                };
                return;
            }
            if (!solidsOnly && art != null)
            {
                if (plains == null || !plains.Tree(x,h,z,yaw,scale,form))
                {
                    art.Drum(x,h+2,z,.38f,4,0xd8d2c4);
                    art.Place(art.Crown,new Vector3(x,h+3.4f,z),new Vector3(2.6f,4.6f,2.6f),art.Paint(0x6a9a3c),Quaternion.identity);
                }
                return;
            }
            if (group == null || !WoodlandPlains.OnPlains(layout,x,z,1f)) return;
            var obstacle = group.AddComponent<CapsuleCollider>();
            obstacle.height = 7.2f*scale;
            obstacle.radius = .28f*scale;
            obstacle.center = new Vector3(x,h+obstacle.height*.5f-.15f,z);
            Bind(key,id,obstacle);
        });
        WoodlandPlains.EachRock(layout,key.x,key.y,Cell,(id,x,z,yaw,scale,form) =>
        {
            if (Survival) id -= 1000000;
            if (cleared.Contains(id)) return;
            float h = Ground(x,z);
            if (resourceNodes != null)
            {
                if (!Survival || layout.EdgeDistance(x,z) < 0) return;
                resourceNodes[id] = new WoodlandWire.ResourceNode {
                    Id = id, Position = new Vector3(x,h,z),
                    Tool = Item.Pick, Yield = new ItemStack(Item.Stone,4)
                };
                return;
            }
            WoodlandMeadow.RockBody(form,scale,out float radius,out float height,out float sink);
            if (!solidsOnly && art != null)
            {
                string mesh = WoodlandMeadow.RockMesh(form);
                if (!art.HasNatureMesh(mesh)) mesh = "RockLarge";
                if (!art.Nature(mesh,x,h-sink,z,yaw,scale))
                    art.Box(x,h+height*.5f,z,radius*1.6f,height,radius*1.6f,0x6d6a62,yaw);
                return;
            }
            if (group == null || !WoodlandPlains.OnPlains(layout,x,z,1f)) return;
            Bind(key,id,RockBlock(group,x,z,yaw,radius,height,sink));
        });
        if (!solidsOnly && floor) plains?.Populate(key,Cell,floors.Values);
    }

    public bool TryObstacle(Collider collider, out int id) => obstacleColliders.TryGetValue(collider,out id);

    public bool HidesRoot(float x, float z) => PoiReserved(x,z) || WoodlandRoots.Hidden(layout,x,z,floors.Values);
    public bool HidesRoot(Vector3 point) => HidesRoot(point.x,point.z);

    void Bind(Vector2Int key, int id, Collider obstacle)
    {
        obstacles[id] = obstacle;
        obstacleColliders[obstacle] = id;
        obstacleIds[key].Add(id);
    }

    // Flat rocks are wider than they are tall. A capsule would become a sphere the player can walk up.
    Collider RockBlock(GameObject group, float x, float z, float yaw, float radius, float height, float sink)
    {
        float h = Ground(x,z);
        var block = new GameObject("Rock block");
        block.transform.SetParent(group.transform,false);
        block.transform.SetPositionAndRotation(new Vector3(x,h-sink,z),Quaternion.Euler(0,yaw,0));
        var box = block.AddComponent<BoxCollider>();
        float wide = radius*2f;
        box.size = new Vector3(wide,Mathf.Max(height,.4f),wide);
        box.center = new Vector3(0,box.size.y*.5f,0);
        return box;
    }

    void PlantGrowth(Vector2Int key, GameObject group)
    {
        WoodlandRoots.Each(layout,key.x,key.y,Cell,(x,z) => HidesRoot(x,z),(id,x,z,_,scale) =>
        {
            if (cleared.Contains(id) || layout.EdgeDistance(x,z) < 0) return;
            if (Survival && !WoodlandSurvivalMap.Forest(layout,x,z)) return;
            Bind(key,id,HitVolume(group,x,z,.26f+.1f*scale,.4f));
        });
        WoodlandSaplings.Each(layout,key.x,key.y,Cell,(x,z) => HidesRoot(x,z),(id,x,z) =>
        {
            if (cleared.Contains(id) || layout.EdgeDistance(x,z) < 0) return;
            if (Survival && !WoodlandSurvivalMap.Forest(layout,x,z)) return;
            Bind(key,id,HitVolume(group,x,z,.22f,1.15f));
        });
    }

    CapsuleCollider HitVolume(GameObject group, float x, float z, float radius, float height)
    {
        var obstacle = group.AddComponent<CapsuleCollider>();
        obstacle.isTrigger = true;
        obstacle.radius = radius;
        obstacle.height = Mathf.Max(height,radius*2);
        float h = Ground(x,z);
        obstacle.center = new Vector3(x,h+obstacle.height*.5f,z);
        return obstacle;
    }
}
