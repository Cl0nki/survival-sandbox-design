using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Shared local mesh library. Static detail is batched by material;
// simple collider volumes, not the decorative triangles, define walkable space.
public sealed class YardGeometry
{
    public static readonly string[] Packs = { "Construction", "Kit", "Tools", "Workshop", "Food" };
    public static readonly string[] CatalogPacks = { "Construction", "Kit", "Tools", "Melee", "Food", "Medical", "Workshop", "Vehicle", "Weapons", "Stone", "WoodBarrel", "WoodCrate", "WoodWorkbench", "Furnace" };
    readonly Material surface = Resources.Load<Material>("YardSurface");
    readonly Material leaves = Resources.Load<Material>("YardLeaves");
    readonly Dictionary<int, Material> colors = new();
    readonly Dictionary<int, Material> timbers = new();
    readonly HashSet<Material> timberMats = new();
    readonly Dictionary<Material, List<CombineInstance>> batches = new();
    readonly Dictionary<Vector3Int, Mesh> planks = new();
    readonly List<Mesh> scratch = new();
    Texture2D woodMap, woodNormal, stoneNormal;
    public bool UseTimber;
    readonly Dictionary<string, MeshFilter> props = new();
    readonly Dictionary<string, MeshFilter> nature = new();
    readonly Dictionary<string, Material> natureMats = new();
    readonly Dictionary<string, (Mesh mesh, Material[] materials, Quaternion rotation, Vector3 scale)> natureParts = new();
    readonly System.Action<Mesh, Material, int, Matrix4x4> emitInstance;
    readonly Dictionary<string, MeshFilter> survival = new();
    readonly Dictionary<string, Material> survivalMats = new();
    readonly Material palette;
    public readonly Mesh Cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
    public readonly Mesh Cylinder = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
    public readonly Mesh Crown = Facets(9, .08f, .18f);
    public readonly Mesh Stone = Facets(7, .61f, .25f);
    public bool HasNature => nature.Count > 0;
    public bool HasConstruction => survivalMats.ContainsKey("Construction");

    public YardGeometry(bool natureOnly = false, bool catalog = false,
        System.Action<Mesh, Material, int, Matrix4x4> emitInstance = null)
    {
        this.emitInstance = emitInstance;
        LoadNature();
        if (natureOnly) return;
        var model = Resources.Load<GameObject>("Animpic/Props");
        var texture = Resources.Load<Texture2D>("Animpic/Palette");
        if (!model || !texture)
            Debug.LogWarning("Local Animpic export absent; using geometric stand-ins.");
        else
        {
            palette = new Material(surface) { mainTexture = texture };
            foreach (var part in model.GetComponentsInChildren<MeshFilter>(true))
                props[part.name] = part;
            Debug.Log($"Yard: {props.Count} prop meshes available.");
        }
        foreach (var pack in catalog ? CatalogPacks : Packs)
            LoadPack(pack);
    }

    void LoadNature()
    {
        var model = Resources.Load<GameObject>("Animpic/Nature/Nature");
        if (!model)
        {
            Debug.LogWarning("Local Nature Pack export absent; keeping procedural woodland.");
            return;
        }
        foreach (var part in model.GetComponentsInChildren<MeshFilter>(true))
            nature[part.name] = part;
        Debug.Log($"Yard: {nature.Count} nature meshes available.");
    }

    public void LoadSurvivalPack(string pack) => LoadPack(pack);

    void LoadPack(string pack)
    {
        var model = Resources.Load<GameObject>("Animpic/Survival/" + pack);
        var texture = Resources.Load<Texture2D>("Animpic/Survival/" + pack);
        if (!model || !texture) return;
        survivalMats[pack] = new Material(surface) { mainTexture = texture };
        survivalMats[pack].SetTexture("_BaseMap", texture);
        if (pack is "Stone" or "Furnace") ApplyBump(survivalMats[pack], StoneNormal(), 1.55f);
        if (pack == "Stone")
        {
            var floorTex = Resources.Load<Texture2D>("Animpic/Survival/StoneFloor");
            if (floorTex)
            {
                survivalMats["StoneFloor"] = new Material(surface) { mainTexture = floorTex };
                survivalMats["StoneFloor"].SetTexture("_BaseMap", floorTex);
                ApplyBump(survivalMats["StoneFloor"], Resources.Load<Texture2D>("Animpic/Survival/StoneFloorN"), 1.45f);
            }
            else
            {
                var floor = new Material(survivalMats[pack]) { color = new Color(0.95f, 0.95f, 0.95f, 1f) };
                floor.SetColor("_BaseColor", floor.color);
                survivalMats["StoneFloor"] = floor;
            }
        }
        if (pack == "WoodBarrel")
        {
            // Wood faces use the cabin maps; hoops keep the Construction metal patch.
            survivalMats["WoodBarrelWood"] = Timber(0xa87549);
            // Same grey as the metal drum, never the cabin wood tint.
            survivalMats["WoodBarrelHoop"] = survivalMats.TryGetValue("Construction", out var metal)
                ? metal : Paint(0x636973);
            // Paler bung so the cork reads apart from the staves and lid.
            survivalMats["WoodBarrelCork"] = Timber(0xc6a46c);
        }
        if (pack == "WoodCrate")
        {
            // Medium cabin timber only. The dark frame and dark boards read as black in play.
            survivalMats["WoodCrateFrame"] = Timber(0x98633c);
            survivalMats["WoodCrateWood"] = Timber(0xa87549);
            survivalMats["WoodCrateWoodB"] = Timber(0xaf7a4e);
            survivalMats["WoodCrateWoodC"] = Timber(0x976442);
            survivalMats["WoodCrateIron"] = survivalMats.TryGetValue("Construction", out var crateMetal)
                ? crateMetal : Paint(0x636973);
        }
        if (pack == "WoodWorkbench")
        {
            // Same cabin timber and Construction iron as the crate and barrel.
            survivalMats["WoodWorkbenchFrame"] = Timber(0x98633c);
            survivalMats["WoodWorkbenchWood"] = Timber(0xa87549);
            survivalMats["WoodWorkbenchWoodB"] = Timber(0xaf7a4e);
            survivalMats["WoodWorkbenchWoodC"] = Timber(0x976442);
            survivalMats["WoodWorkbenchIron"] = survivalMats.TryGetValue("Construction", out var benchMetal)
                ? benchMetal : Paint(0x636973);
        }
        int count = 0;
        foreach (var part in model.GetComponentsInChildren<MeshFilter>(true))
        {
            survival[pack + "/" + part.name] = part;
            if (part.sharedMesh && part.sharedMesh.name != part.name)
                survival[pack + "/" + part.sharedMesh.name] = part;
            count++;
        }
        Debug.Log($"Yard: {count} {pack} meshes available.");
    }

    public static Color RGB(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

    public Material Paint(int c)
    {
        if (UseTimber && TimberColor(c)) return Timber(c);
        if (!colors.TryGetValue(c, out var mat))
        {
            // Matte wood keeps a nearby torch from painting a sliding highlight on the floor.
            colors[c] = mat = new Material(surface) { color = RGB(c) };
            mat.SetFloat("_Smoothness", 0);
        }
        return mat;
    }

    Material Timber(int c)
    {
        if (timbers.TryGetValue(c, out var mat)) return mat;
        woodMap ??= Resources.Load<Texture2D>("Animpic/Survival/Wood");
        woodNormal ??= Resources.Load<Texture2D>("Animpic/Survival/WoodN");
        if (!woodMap) return PaintFlat(c);
        mat = new Material(surface) { color = RGB(c), mainTexture = woodMap };
        mat.SetTexture("_BaseMap", woodMap);
        mat.SetFloat("_Smoothness", 0);
        ApplyBump(mat, woodNormal, 1.65f);
        timbers[c] = mat;
        timberMats.Add(mat);
        return mat;
    }

    Material PaintFlat(int c)
    {
        if (!colors.TryGetValue(c, out var mat))
        {
            colors[c] = mat = new Material(surface) { color = RGB(c) };
            mat.SetFloat("_Smoothness", 0);
        }
        return mat;
    }

    static bool TimberColor(int c)
    {
        int r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255;
        if (r < g || g < b) return false;
        if (g < r * .48f || g > r * .73f) return false;
        return r - b >= 18;
    }

    Texture2D StoneNormal() => stoneNormal ??= Resources.Load<Texture2D>("Animpic/Survival/StoneN");

    public Material StoneFloorPaint() =>
        survivalMats.TryGetValue("StoneFloor", out var floor) ? floor :
        survivalMats.TryGetValue("Stone", out var wall) ? wall : null;

    public static void ApplyBump(Material mat, Texture2D normal, float scale)
    {
        if (!mat || !normal) return;
        mat.SetTexture("_BumpMap", normal);
        mat.SetFloat("_BumpScale", scale);
        mat.EnableKeyword("_NORMALMAP");
    }

    public void Place(Mesh mesh, Vector3 position, Vector3 scale, Material material, Quaternion rotation, int submesh = 0)
    {
        if (mesh == Cube && submesh == 0 && timberMats.Contains(material))
        {
            mesh = Plank(scale, position);
            scale = Vector3.one;
        }
        var matrix = Matrix4x4.TRS(position, rotation, scale);
        if (emitInstance != null)
        {
            emitInstance(mesh, material, submesh, matrix);
            return;
        }
        if (!batches.TryGetValue(material, out var batch))
            batches[material] = batch = new List<CombineInstance>();
        batch.Add(new CombineInstance { mesh = mesh, subMeshIndex = submesh, transform = matrix });
    }

    bool NaturePart(string name, out (Mesh mesh, Material[] materials, Quaternion rotation, Vector3 scale) part)
    {
        if (natureParts.TryGetValue(name, out part)) return true;
        if (!nature.TryGetValue(name, out var filter) || !filter.sharedMesh)
        {
            part = default;
            return false;
        }
        var t = filter.transform;
        part = (filter.sharedMesh, NatureMaterials(filter,name), t.localRotation, t.localScale);
        natureParts.Add(name, part);
        return true;
    }

    public bool Nature(string name, float x, float y, float z, float yaw = 0, float scale = 1)
    {
        if (!NaturePart(name, out var part)) return false;
        var rotation = Quaternion.Euler(0, yaw, 0) * part.rotation;
        var size = part.scale * scale;
        for (int i = 0; i < part.materials.Length; i++)
            Place(part.mesh, new(x, y, z), size, part.materials[i], rotation, i);
        return true;
    }

    // Height of the placed mesh after the same import rotation and scale Nature uses.
    public float NatureHeight(string name, float scale = 1)
    {
        if (!NaturePart(name, out var part)) return 0;
        var bounds = part.mesh.bounds;
        var extents = bounds.extents;
        var size = part.scale * scale;
        float min = float.PositiveInfinity, max = float.NegativeInfinity;
        for (int i = 0; i < 8; i++)
        {
            var corner = bounds.center + Vector3.Scale(extents, new Vector3(
                (i & 1) == 0 ? -1 : 1,
                (i & 2) == 0 ? -1 : 1,
                (i & 4) == 0 ? -1 : 1));
            float y = (part.rotation * Vector3.Scale(corner, size)).y;
            if (y < min) min = y;
            if (y > max) max = y;
        }
        return max - min;
    }

    public bool Survival(string pack, string name, float x, float y, float z, float yaw = 0, float scale = 1)
    {
        if (!survival.TryGetValue(pack + "/" + name, out var part) || !part.sharedMesh) return false;
        var mesh = part.sharedMesh;
        var rotation = Quaternion.Euler(0, yaw, 0) * part.transform.localRotation;
        var size = part.transform.localScale * scale;
        int count = Mathf.Max(1, mesh.subMeshCount);
        var material = survivalMats[pack];
        for (int i = 0; i < count; i++)
            Place(mesh, new(x, y, z), size, material, rotation, i);
        return true;
    }

    Material NatureMaterial(Material source, string meshName)
    {
        string label = source ? source.name.Replace(" (Instance)", "") : meshName;
        string key = meshName switch
        {
            "Pine" or "PineFar" or "SmallSpruce" or "YoungPine" when label.Contains("Leaves") => "Pine",
            "Spruce" or "TallSpruce" when label.Contains("Leaves") => "Fir",
            "Birch" or "SlenderBirch" or "SpreadingBirch" when label.Contains("Birch") => "Birch_green",
            "Oak" when label.Contains("Oak") => "Oak_green",
            "Fern" when label.Contains("Fem") => "Fern_1",
            "BroadFern" when label.Contains("Fem") => "Fern_2",
            "Wildflower" => "Wild_Flower_01",
            "WildflowerPink" => "Wild_Flower_02",
            "Lavender" => "Lavender",
            "Goldenrod" => "Goldenrod",
            "GrassFlowers" => "grass_with_flowers",
            "Reeds" => "Reeds",
            "LakeReeds" => "Lake_reeds",
            "WaterLeaf" => "Water_leafs_Limnobium",
            "WaterLeafB" => "Water_leafs_Salvinia",
            "Juniper" => "Juniper_Leafs",
            "Bush" when label.Contains("Bush") || label.Contains("leaf") || label.Contains("Leaf") => "Bush_leafs_1",
            "Bush" => "Tree_02",
            "Raspberry" when label.Contains("Raspberry") => "Raspberry",
            "Raspberry" => "RaspberryStem",
            "GrassShort" => "grass_short",
            "RockLarge" or "RockMedium" or "MeadowRockUpright" => meshName == "MeadowRockUpright" ? "RockLarge" : meshName,
            "MeadowRockBoulder" => "MeadowRockBoulder",
            "MeadowRockStand" or "MeadowRockShelf" or "MeadowRockMound" => "MeadowRockStand",
            "MeadowRockPillar" or "MeadowRockCluster" or "MeadowRockSlab" => "MeadowRockLayer",
            "RockSmallA" or "RockSmallB" => "RockAtlas",
            "Limb" => "LimbWood",
            _ when label.Contains("Tree") => "Tree_02",
            _ => "Palette"
        };
        if (natureMats.TryGetValue(key, out var cached)) return cached;
        if (key == "RaspberryStem")
        {
            // Tree_02 is pale birch bark; raspberry twigs need a dark wood tint.
            var stem = new Material(surface)
            {
                mainTexture = Resources.Load<Texture2D>("Animpic/Nature/Tree_02"),
                color = RGB(0x5c3a24)
            };
            natureMats[key] = stem;
            return stem;
        }
        if (key == "LimbWood")
        {
            // Same palette as stumps, pulled toward weathered spruce bark so the pickup reads on grass.
            var limb = new Material(surface)
            {
                mainTexture = Resources.Load<Texture2D>("Animpic/Nature/Palette"),
                color = RGB(0xc4b09a)
            };
            limb.SetTexture("_BaseMap", limb.mainTexture);
            limb.SetColor("_BaseColor", limb.color);
            limb.SetFloat("_Smoothness", 0);
            natureMats[key] = limb;
            return limb;
        }
        bool opaque = key is "Tree_02" or "Palette" or "LimbWood" || key.StartsWith("Rock") || key.StartsWith("MeadowRock");
        var material = new Material(opaque ? surface : leaves)
        {
            mainTexture = Resources.Load<Texture2D>("Animpic/Nature/" + key)
        };
        material.SetTexture("_BaseMap", material.mainTexture);
        if (key == "RockAtlas") material.SetFloat("_Cull", 0);
        natureMats[key] = material;
        return material;
    }

    public void Box(float x, float y, float z, float w, float h, float d, int color, float yaw = 0)
        => Place(Cube, new(x,y,z), new(w,h,d), Paint(color), Quaternion.Euler(0,yaw,0));

    public void Drum(float x, float y, float z, float diameter, float height, int color)
    {
        var size = Cylinder.bounds.size;
        Place(Cylinder, new(x,y,z), new(diameter/size.x,height/size.y,diameter/size.z), Paint(color), Quaternion.identity);
    }

    public bool HasNatureMesh(string name) => nature.ContainsKey(name);
    public void WarmNature(params string[] names)
    {
        foreach (var name in names) NaturePart(name, out _);
    }
    public bool HasProp(string name) => props.ContainsKey(name);
    public bool HasSurvival(string pack, string name) => survival.ContainsKey(pack + "/" + name);

    public GameObject ShowNature(Transform parent, string name) =>
        ShowPart(parent, name, nature.TryGetValue(name, out var part) ? part : null, NatureMaterials(part, name));

    public GameObject ShowSurvival(Transform parent, string pack, string name)
    {
        survival.TryGetValue(pack + "/" + name, out var part);
        if (pack == "WoodBarrel") return ShowPart(parent, name, part, WoodBarrelMats(part));
        if (pack == "WoodCrate") return ShowPart(parent, name, part, WoodCrateMats(part));
        if (pack == "WoodWorkbench") return ShowPart(parent, name, part, WoodWorkbenchMats(part));
        var material = survivalMats.TryGetValue(pack, out var mat) ? mat : null;
        return ShowPart(parent, name, part, Repeat(material, part));
    }

    Material[] WoodBarrelMats(MeshFilter part)
    {
        if (!part || !part.sharedMesh) return null;
        int count = Mathf.Max(1, part.sharedMesh.subMeshCount);
        var wood = survivalMats.TryGetValue("WoodBarrelWood", out var woodMat) ? woodMat : Timber(0xa87549);
        var hoop = survivalMats.TryGetValue("WoodBarrelHoop", out var hoopMat) ? hoopMat : Paint(0x636973);
        var cork = survivalMats.TryGetValue("WoodBarrelCork", out var corkMat) ? corkMat : Timber(0xc6a46c);
        var mats = new Material[count];
        for (int i = 0; i < count; i++) mats[i] = i == 0 ? wood : i == 1 ? hoop : cork;
        return mats;
    }

    Material[] WoodCrateMats(MeshFilter part)
    {
        if (!part || !part.sharedMesh) return null;
        int count = Mathf.Max(1, part.sharedMesh.subMeshCount);
        var frame = survivalMats.TryGetValue("WoodCrateFrame", out var frameMat) ? frameMat : Timber(0x98633c);
        var wood = survivalMats.TryGetValue("WoodCrateWood", out var woodMat) ? woodMat : Timber(0xa87549);
        var woodB = survivalMats.TryGetValue("WoodCrateWoodB", out var woodBMat) ? woodBMat : Timber(0xaf7a4e);
        var woodC = survivalMats.TryGetValue("WoodCrateWoodC", out var woodCMat) ? woodCMat : Timber(0x976442);
        var iron = survivalMats.TryGetValue("WoodCrateIron", out var ironMat) ? ironMat : Paint(0x636973);
        var woods = new[] { frame, wood, woodB, woodC };
        var mats = new Material[count];
        for (int i = 0; i < count; i++) mats[i] = i < woods.Length ? woods[i] : iron;
        return mats;
    }

    Material[] WoodWorkbenchMats(MeshFilter part)
    {
        if (!part || !part.sharedMesh) return null;
        int count = Mathf.Max(1, part.sharedMesh.subMeshCount);
        var frame = survivalMats.TryGetValue("WoodWorkbenchFrame", out var frameMat) ? frameMat : Timber(0x98633c);
        var wood = survivalMats.TryGetValue("WoodWorkbenchWood", out var woodMat) ? woodMat : Timber(0xa87549);
        var woodB = survivalMats.TryGetValue("WoodWorkbenchWoodB", out var woodBMat) ? woodBMat : Timber(0xaf7a4e);
        var woodC = survivalMats.TryGetValue("WoodWorkbenchWoodC", out var woodCMat) ? woodCMat : Timber(0x976442);
        var iron = survivalMats.TryGetValue("WoodWorkbenchIron", out var ironMat) ? ironMat : Paint(0x636973);
        var woods = new[] { frame, wood, woodB, woodC };
        var mats = new Material[count];
        for (int i = 0; i < count; i++) mats[i] = i < woods.Length ? woods[i] : iron;
        return mats;
    }

    public GameObject ShowProp(Transform parent, string name)
    {
        props.TryGetValue(name, out var part);
        return ShowPart(parent, name, part, Repeat(palette, part));
    }

    Material[] NatureMaterials(MeshFilter part, string name)
    {
        if (!part || !part.sharedMesh) return null;
        var renderer = part.GetComponent<MeshRenderer>();
        var source = renderer ? renderer.sharedMaterials : null;
        int count = Mathf.Max(1, part.sharedMesh.subMeshCount);
        var mats = new Material[count];
        for (int i = 0; i < count; i++)
            mats[i] = NatureMaterial(source != null && i < source.Length ? source[i] : null, name);
        return mats;
    }

    static Material[] Repeat(Material material, MeshFilter part)
    {
        if (!part || !part.sharedMesh || !material) return null;
        int count = Mathf.Max(1, part.sharedMesh.subMeshCount);
        var mats = new Material[count];
        for (int i = 0; i < count; i++) mats[i] = material;
        return mats;
    }

    static GameObject ShowPart(Transform parent, string name, MeshFilter part, Material[] materials)
    {
        if (!part || !part.sharedMesh || materials == null) return null;
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        var body = new GameObject("Mesh");
        body.transform.SetParent(root.transform, false);
        body.transform.localRotation = part.transform.localRotation;
        body.transform.localScale = part.transform.localScale;
        var mesh = part.sharedMesh;
        bool bump = false;
        foreach (var material in materials)
            if (material && material.GetTexture("_BumpMap")) { bump = true; break; }
        if (bump && part.sharedMesh.isReadable)
        {
            mesh = Object.Instantiate(part.sharedMesh);
            mesh.name = part.sharedMesh.name;
            mesh.RecalculateTangents();
        }
        body.AddComponent<MeshFilter>().sharedMesh = mesh;
        body.AddComponent<MeshRenderer>().sharedMaterials = materials;
        return root;
    }

    public void Prop(string name, float x, float y, float z, float yaw = 0, float scale = 1)
    {
        if (props.TryGetValue(name, out var part))
        {
            var t = part.transform;
            Place(part.sharedMesh, new(x,y,z), t.localScale * scale, palette,
                Quaternion.Euler(0,yaw,0) * t.localRotation);
            return;
        }
        var size = name switch
        {
            "SM_Workbench" => new Vector3(1.7f, .95f, .9f),
            "SM_Barrel_Closed_01_A" => new Vector3(.6f, .9f, .6f),
            "SM_Log_laying" => new Vector3(.85f, .55f, 2.6f),
            "SM_Pallet_01" => new Vector3(1, .1f, 1),
            "Bonfire_01" => new Vector3(.7f, .22f, .7f),
            _ => new Vector3(.25f,.1f,.22f)
        };
        size *= scale;
        Box(x, y+size.y/2, z, size.x, size.y, size.z, 0x845739, yaw);
    }

    public static GameObject Display(Transform parent, string name, Mesh mesh, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    public Transform Flush(Transform parent, string name)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        foreach (var pair in batches)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(pair.Value.ToArray());
            if (timberMats.Contains(pair.Key) || pair.Key && pair.Key.GetTexture("_BumpMap"))
                mesh.RecalculateTangents();
            Display(group, name, mesh, pair.Key);
        }
        foreach (var mesh in scratch) Object.Destroy(mesh);
        scratch.Clear();
        batches.Clear();
        return group;
    }

    Mesh Plank(Vector3 size, Vector3 position)
    {
        var key = new Vector3Int(
            Mathf.Max(1, Mathf.RoundToInt(size.x * 200f)),
            Mathf.Max(1, Mathf.RoundToInt(size.y * 200f)),
            Mathf.Max(1, Mathf.RoundToInt(size.z * 200f)));
        if (!planks.TryGetValue(key, out var source))
        {
            source = BuildPlank(size);
            planks[key] = source;
        }
        var mesh = Object.Instantiate(source);
        var uv = mesh.uv;
        float ox = Mathf.Repeat(position.x * .37f + position.y * .19f + position.z * .23f, 1f);
        float oy = Mathf.Repeat(position.z * .41f + position.x * .11f + position.y * .07f, 1f);
        for (int i = 0; i < uv.Length; i++) uv[i] += new Vector2(ox, oy);
        mesh.uv = uv;
        scratch.Add(mesh);
        return mesh;
    }

    static Mesh BuildPlank(Vector3 size)
    {
        float bevel = Mathf.Min(.016f, size.x * .22f, size.y * .22f, size.z * .22f);
        float hx = size.x * .5f, hy = size.y * .5f, hz = size.z * .5f;
        int grain = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        void Vert(Vector3 p, Vector3 n)
        {
            verts.Add(p);
            norms.Add(n);
            float u = grain == 0 ? p.x : grain == 1 ? p.y : p.z;
            float v = grain == 0 ? (Mathf.Abs(n.y) > .5f ? p.z : p.y) :
                grain == 1 ? (Mathf.Abs(n.x) > .5f ? p.z : p.x) :
                (Mathf.Abs(n.y) > .5f ? p.x : p.y);
            uvs.Add(new Vector2(u, v) * .82f);
        }
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            int s = verts.Count;
            Vert(a, n); Vert(b, n); Vert(c, n); Vert(d, n);
            tris.Add(s); tris.Add(s + 2); tris.Add(s + 1);
            tris.Add(s); tris.Add(s + 3); tris.Add(s + 2);
        }
        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 n)
        {
            int s = verts.Count;
            Vert(a, n); Vert(b, n); Vert(c, n);
            tris.Add(s); tris.Add(s + 2); tris.Add(s + 1);
        }
        float ix = hx - bevel, iy = hy - bevel, iz = hz - bevel;
        Quad(new(-ix, hy, -iz), new(ix, hy, -iz), new(ix, hy, iz), new(-ix, hy, iz), Vector3.up);
        Quad(new(-ix, -hy, iz), new(ix, -hy, iz), new(ix, -hy, -iz), new(-ix, -hy, -iz), Vector3.down);
        Quad(new(-ix, -iy, -hz), new(ix, -iy, -hz), new(ix, iy, -hz), new(-ix, iy, -hz), Vector3.back);
        Quad(new(ix, -iy, hz), new(-ix, -iy, hz), new(-ix, iy, hz), new(ix, iy, hz), Vector3.forward);
        Quad(new(-hx, -iy, iz), new(-hx, -iy, -iz), new(-hx, iy, -iz), new(-hx, iy, iz), Vector3.left);
        Quad(new(hx, -iy, -iz), new(hx, -iy, iz), new(hx, iy, iz), new(hx, iy, -iz), Vector3.right);
        Vector3 n;
        n = new Vector3(0, 1, -1).normalized;
        Quad(new(-ix, hy, -iz), new(-ix, iy, -hz), new(ix, iy, -hz), new(ix, hy, -iz), n);
        n = new Vector3(0, 1, 1).normalized;
        Quad(new(ix, hy, iz), new(ix, iy, hz), new(-ix, iy, hz), new(-ix, hy, iz), n);
        n = new Vector3(-1, 1, 0).normalized;
        Quad(new(-ix, hy, iz), new(-hx, iy, iz), new(-hx, iy, -iz), new(-ix, hy, -iz), n);
        n = new Vector3(1, 1, 0).normalized;
        Quad(new(ix, hy, -iz), new(hx, iy, -iz), new(hx, iy, iz), new(ix, hy, iz), n);
        n = new Vector3(0, -1, -1).normalized;
        Quad(new(-ix, -hy, -iz), new(ix, -hy, -iz), new(ix, -iy, -hz), new(-ix, -iy, -hz), n);
        n = new Vector3(0, -1, 1).normalized;
        Quad(new(ix, -hy, iz), new(-ix, -hy, iz), new(-ix, -iy, hz), new(ix, -iy, hz), n);
        n = new Vector3(-1, -1, 0).normalized;
        Quad(new(-hx, -iy, iz), new(-ix, -hy, iz), new(-ix, -hy, -iz), new(-hx, -iy, -iz), n);
        n = new Vector3(1, -1, 0).normalized;
        Quad(new(hx, -iy, -iz), new(ix, -hy, -iz), new(ix, -hy, iz), new(hx, -iy, iz), n);
        n = new Vector3(-1, 0, -1).normalized;
        Quad(new(-hx, -iy, -iz), new(-ix, -iy, -hz), new(-ix, iy, -hz), new(-hx, iy, -iz), n);
        n = new Vector3(1, 0, -1).normalized;
        Quad(new(ix, -iy, -hz), new(hx, -iy, -iz), new(hx, iy, -iz), new(ix, iy, -hz), n);
        n = new Vector3(-1, 0, 1).normalized;
        Quad(new(-ix, -iy, hz), new(-hx, -iy, iz), new(-hx, iy, iz), new(-ix, iy, hz), n);
        n = new Vector3(1, 0, 1).normalized;
        Quad(new(hx, -iy, iz), new(ix, -iy, hz), new(ix, iy, hz), new(hx, iy, iz), n);
        Tri(new(-ix, hy, -iz), new(-ix, hy, iz), new(-hx, iy, iz), new Vector3(-1, 1, 1).normalized);
        Tri(new(-ix, hy, -iz), new(-hx, iy, -iz), new(-ix, iy, -hz), new Vector3(-1, 1, -1).normalized);
        Tri(new(ix, hy, -iz), new(ix, iy, -hz), new(hx, iy, -iz), new Vector3(1, 1, -1).normalized);
        Tri(new(ix, hy, iz), new(hx, iy, iz), new(ix, iy, hz), new Vector3(1, 1, 1).normalized);
        Tri(new(-ix, -hy, -iz), new(-hx, -iy, -iz), new(-ix, -iy, -hz), new Vector3(-1, -1, -1).normalized);
        Tri(new(-ix, -hy, iz), new(-ix, -iy, hz), new(-hx, -iy, iz), new Vector3(-1, -1, 1).normalized);
        Tri(new(ix, -hy, -iz), new(ix, -iy, -hz), new(hx, -iy, -iz), new Vector3(1, -1, -1).normalized);
        Tri(new(ix, -hy, iz), new(hx, -iy, iz), new(ix, -iy, hz), new Vector3(1, -1, 1).normalized);
        var mesh = new Mesh { name = "Planke" };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void ApplyBoardUvs(Mesh mesh)
    {
        var vertices = mesh.vertices;
        var normals = mesh.normals;
        var uv = new Vector2[vertices.Length];
        const float scale = .82f;
        for (int i = 0; i < vertices.Length; i++)
        {
            var p = vertices[i];
            var n = i < normals.Length ? normals[i] : Vector3.up;
            if (Mathf.Abs(n.y) >= Mathf.Abs(n.x) && Mathf.Abs(n.y) >= Mathf.Abs(n.z))
                uv[i] = new Vector2(p.x, p.z) * scale;
            else if (Mathf.Abs(n.x) >= Mathf.Abs(n.z))
                uv[i] = new Vector2(p.z, p.y) * scale;
            else
                uv[i] = new Vector2(p.x, p.y) * scale;
        }
        mesh.uv = uv;
    }

    // Flat-shaded, uneven rings give foliage and outcrops distinct silhouettes.
    static Mesh Facets(int sides, float tip, float noise)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        Vector3 Point(int i, bool top)
        {
            i %= sides;
            float a = i * 2 * Mathf.PI / sides;
            float r = (top ? tip : 1) * (1 + noise * Mathf.Sin(i * 17));
            return new Vector3(r*Mathf.Cos(a), (top ? 1 : 0) + noise*Mathf.Cos(13.7f*i), r*Mathf.Sin(a));
        }
        void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            indices.Add(vertices.Count); vertices.Add(a);
            indices.Add(vertices.Count); vertices.Add(b);
            indices.Add(vertices.Count); vertices.Add(c);
        }
        for (int i=0; i<sides; i++)
        {
            var a = Point(i,false); var b = Point(i+1,false);
            var c = Point(i,true); var d = Point(i+1,true);
            Tri(a,c,b); Tri(b,c,d); Tri(c,Vector3.up,d); Tri(a,b,Vector3.zero);
        }
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        return mesh;
    }
}
