using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Labeled gallery of every Animpic mesh currently imported for the yard and woodland tests.
public sealed class AssetMap : MonoBehaviour
{
    const float Cell = 4.2f, Fit = 2.55f;
    const int Columns = 8;

    readonly struct Item
    {
        public readonly string Group, Pack, Name, Use;
        public Item(string group, string pack, string name, string use)
        {
            Group = group; Pack = pack; Name = name; Use = use;
        }
    }

    static readonly Item[] Catalog =
    {
        new("Nature · trees", "Nature", "Pine", "Yard, Woodland"),
        new("Nature · trees", "Nature", "PineFar", "Yard"),
        new("Nature · trees", "Nature", "YoungPine", "Woodland"),
        new("Nature · trees", "Nature", "Spruce", "Yard, Woodland"),
        new("Nature · trees", "Nature", "TallSpruce", "Woodland"),
        new("Nature · trees", "Nature", "SmallSpruce", "Yard, Woodland"),
        new("Nature · trees", "Nature", "Birch", "Yard, Woodland"),
        new("Nature · trees", "Nature", "SlenderBirch", "Woodland"),
        new("Nature · trees", "Nature", "SpreadingBirch", "Woodland"),
        new("Nature · trees", "Nature", "Oak", "Woodland"),
        new("Nature · trees", "Nature", "Snag", "Woodland"),
        new("Nature · trees", "Nature", "Stump", "Woodland"),
        new("Nature · trees", "Nature", "Bush", "Woodland"),
        new("Nature · trees", "Nature", "Juniper", "Woodland"),
        new("Nature · ground", "Nature", "Windfall", "Woodland"),
        new("Nature · ground", "Nature", "Branch", "Woodland"),
        new("Nature · ground", "Nature", "Limb", "Woodland"),
        new("Nature · ground", "Nature", "GrassA", "Yard"),
        new("Nature · ground", "Nature", "GrassB", "Yard, Woodland"),
        new("Nature · ground", "Nature", "GrassShort", "Woodland"),
        new("Nature · ground", "Nature", "Fern", "Yard, Woodland"),
        new("Nature · ground", "Nature", "BroadFern", "Woodland"),
        new("Nature · ground", "Nature", "Wildflower", "Woodland"),
        new("Nature · ground", "Nature", "WildflowerPink", "Woodland"),
        new("Nature · ground", "Nature", "Lavender", "Woodland"),
        new("Nature · ground", "Nature", "Goldenrod", "Woodland"),
        new("Nature · ground", "Nature", "GrassFlowers", "Woodland"),
        new("Nature · ground", "Nature", "Sunflower", "Woodland"),
        new("Nature · ground", "Nature", "Reeds", "Woodland"),
        new("Nature · ground", "Nature", "LakeReeds", "Woodland"),
        new("Nature · ground", "Nature", "ReedTall", "Woodland"),
        new("Nature · ground", "Nature", "ReedTallB", "Woodland"),
        new("Nature · ground", "Nature", "WaterLily", "Woodland"),
        new("Nature · ground", "Nature", "WaterLilyPad", "Woodland"),
        new("Nature · ground", "Nature", "WaterLilyBloom", "Woodland"),
        new("Nature · ground", "Nature", "WaterLeaf", "Woodland"),
        new("Nature · ground", "Nature", "WaterLeafB", "Woodland"),
        new("Nature · ground", "Nature", "Mushroom", "Yard, Woodland"),
        new("Nature · ground", "Nature", "RockSmallA", "Yard, Woodland"),
        new("Nature · ground", "Nature", "RockSmallB", "Yard, Woodland"),
        new("Nature · ground", "Nature", "RockMedium", "Woodland"),
        new("Nature · ground", "Nature", "RockLarge", "Yard, Woodland"),
        new("Nature · ground", "Nature", "MeadowRockBoulder", "Woodland"),
        new("Nature · ground", "Nature", "MeadowRockUpright", "Woodland"),
        new("Nature · ground", "Nature", "MeadowRockStand", "Woodland"),
        new("Nature · ground", "Nature", "MeadowRockPillar", "Woodland"),
        new("Nature · ground", "Nature", "MeadowRockCluster", "Woodland"),
        new("Nature · ground", "Nature", "MeadowRockSlab", "Woodland"),
        new("Nature · ground", "Nature", "MeadowRockShelf", "Woodland"),
        new("Nature · ground", "Nature", "MeadowRockMound", "Woodland"),
        new("Construction", "Construction", "SM_Wall_Lvl_1", "Yard"),
        new("Construction", "Construction", "SM_Wall_With_Door_With_Step", "Yard"),
        new("Construction", "Construction", "SM_Window_Lvl_1", "Yard"),
        new("Construction", "Construction", "SM_Floor_Lvl_1", "Yard"),
        new("Construction", "Construction", "SM_Roof_Lvl_1", "Imported"),
        new("Construction", "Construction", "SM_Pillar_01", "Imported"),
        new("Construction", "Construction", "SM_Door_With_Step", "Imported"),
        new("Construction", "Construction", "SM_Wooden_Fence_01", "Yard"),
        new("Construction", "Construction", "SM_Wood_Fence", "Imported"),
        new("Construction", "Construction", "SM_Bed", "Yard"),
        new("Construction", "Construction", "SM_Workbench_01", "Yard"),
        new("Construction", "Construction", "SM_Box_02", "Yard"),
        new("Construction", "Construction", "SM_Bonfire_02", "Imported"),
        new("Construction", "Construction", "SM_Pallet_01", "Imported"),
        new("Construction", "Construction", "SM_Barrel", "Yard"),
        new("Construction", "Construction", "SM_Bench_01", "Yard"),
        new("Kit", "Kit", "Bonfire_01", "Yard"),
        new("Kit", "Kit", "Axe", "Imported"),
        new("Kit", "Kit", "Claw_Hammer", "Imported"),
        new("Kit", "Kit", "Barrel_Closed_01", "Imported"),
        new("Kit", "Kit", "Canister_01", "Imported"),
        new("Kit", "Kit", "Apple_01", "Imported"),
        new("Kit", "Kit", "Canned_food_A_01", "Imported"),
        new("Kit", "Kit", "Backpack", "Imported"),
        new("Kit", "Kit", "Bow", "Imported"),
        new("Kit", "Kit", "Assembled_Tent_A", "Imported"),
        new("Kit", "Kit", "Box", "Imported"),
        new("Kit", "Kit", "Crowbar", "Imported"),
        new("Kit", "Kit", "SM_Sleeping_Bag", "Imported"),
        new("Tools", "Tools", "SM_Axe", "Imported"),
        new("Tools", "Tools", "SM_Camping_Axe", "Imported"),
        new("Tools", "Tools", "SM_Crowbar", "Imported"),
        new("Tools", "Tools", "SM_Box_Warehouse", "Yard"),
        new("Tools", "Tools", "SM_Bucket", "Yard"),
        new("Tools", "Tools", "SM_FLASHLIGHT", "Imported"),
        new("Tools", "Tools", "SM_DIESEL_GENERATOR", "Imported"),
        new("Melee", "Melee", "SM_Stone_Pickaxe", "Imported"),
        new("Melee", "Melee", "SM_Stone_Hammer_01", "Imported"),
        new("Melee", "Melee", "SM_Torch", "Imported"),
        new("Melee", "Melee", "SM_Craft_Tool_Hatchet", "Imported"),
        new("Melee", "Melee", "SM_Machete", "Imported"),
        new("Food", "Food", "SM_Canned_Meat", "Yard"),
        new("Food", "Food", "SM_Apple_Raw", "Yard"),
        new("Food", "Food", "SM_Boletus_Raw", "Imported"),
        new("Medical", "Medical", "SM_First_Aid_Kit", "Imported"),
        new("Medical", "Medical", "SM_Med_Kit", "Imported"),
        new("Medical", "Medical", "SM_Bandage", "Imported"),
        new("Medical", "Medical", "SM_Medical_Bag", "Imported"),
        new("Workshop", "Workshop", "SM_Workbench", "Imported"),
        new("Workshop", "Workshop", "SM_Stove", "Yard"),
        new("Workshop", "Workshop", "SM_Wooden_Box_A", "Yard"),
        new("Workshop", "Workshop", "SM_Cooking_Table", "Imported"),
        new("Workshop", "Workshop", "SM_Chair", "Yard"),
        new("Workshop", "Workshop", "SM_Kettle", "Yard"),
        new("Vehicle", "Vehicle", "Truck", "Imported"),
        new("Vehicle", "Vehicle", "Car_01", "Imported"),
        new("Vehicle", "Vehicle", "SM_Barriers_01", "Imported"),
        new("Vehicle", "Vehicle", "SM_Concrete_block", "Imported"),
        new("Lite props", "Props", "SM_Workbench", "Fallback"),
        new("Lite props", "Props", "Bonfire_01", "Fallback"),
        new("Lite props", "Props", "SM_Camping_Axe", "Imported"),
        new("Lite props", "Props", "SM_Log_laying", "Yard"),
        new("Lite props", "Props", "SM_FIREWOOD_LAYING", "Yard"),
        new("Lite props", "Props", "SM_Barrel_Closed_01_A", "Imported"),
        new("Lite props", "Props", "SM_Pallet_01", "Imported"),
        new("Lite props", "Props", "SM_Canister_01", "Imported"),
        new("Lite props", "Props", "SM_Hammer", "Imported"),
        new("Lite props", "Props", "Apple_01", "Imported"),
        new("Character", "Character", "Forester", "Yard, Woodland"),
        new("Character", "Character", "Backpack", "Yard"),
    };

    sealed class Exhibit
    {
        public Item Item;
        public Transform Root;
        public Transform Caption;
        public Vector3 Size;
        public bool Missing;
    }

    readonly List<Exhibit> exhibits = new();
    readonly List<(string name, Vector3 pos)> banners = new();
    readonly OrbitDrag drag = new();
    Camera view;
    YardGeometry art;
    Font font;
    Transform floor;
    Vector3 focus;
    float yaw = -28, distance = 42;
    bool capturing, labels = true, hud = true;
    int missing;

    void Start()
    {
        Application.targetFrameRate = 90;
        art = new YardGeometry(catalog: true);
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        BuildGround();
        BuildLights();
        PlaceCatalog();
        FitGround();
        view = new GameObject("View", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        view.tag = "MainCamera";
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = YardGeometry.RGB(0xadc4c4);
        view.fieldOfView = 32;
        view.farClipPlane = 400;
        FrameMap();
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-assetMapShots");
        if (index >= 0 && index + 1 < args.Length)
            StartCoroutine(Capture(args[index + 1]));
        Debug.Log($"Asset map: {exhibits.Count} items, {missing} absent.");
    }

    void BuildGround()
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Map floor";
        ground.transform.SetParent(transform, false);
        Destroy(ground.GetComponent<Collider>());
        ground.GetComponent<MeshRenderer>().sharedMaterial = art.Paint(0x6d7d58);
        floor = ground.transform;
    }

    void FitGround()
    {
        var bounds = MapBounds();
        floor.position = new Vector3(bounds.center.x, -.02f, bounds.center.z);
        floor.localScale = new Vector3(Mathf.Max(8, bounds.size.x / 8f + 2), 1, Mathf.Max(8, bounds.size.z / 8f + 2));
    }

    void BuildLights()
    {
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.shadowBias = .04f;
        sun.transform.rotation = Quaternion.Euler(46, -38, 0);
        sun.color = YardGeometry.RGB(0xffe5c3);
        sun.intensity = 1.7f;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = YardGeometry.RGB(0xbacbd5);
        RenderSettings.fog = false;
    }

    void PlaceCatalog()
    {
        string group = null;
        int column = 0, row = 0;
        foreach (var item in Catalog)
        {
            if (item.Group != group)
            {
                if (group != null)
                {
                    row++;
                    if (column != 0) row++;
                }
                group = item.Group;
                column = 0;
                banners.Add((group, new Vector3(-3.1f, .02f, row * Cell)));
                MakeCaption(transform, group, new Vector3(-3.1f, .2f, row * Cell), 0.14f);
                row++;
            }
            var exhibit = Place(item, column, row);
            exhibits.Add(exhibit);
            column++;
            if (column >= Columns)
            {
                column = 0;
                row++;
            }
        }
    }

    Exhibit Place(Item item, int column, int row)
    {
        var slot = new GameObject(item.Group + " / " + item.Name).transform;
        slot.SetParent(transform, false);
        slot.position = new Vector3(column * Cell, 0, row * Cell);
        var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pad.name = "Pad";
        pad.transform.SetParent(slot, false);
        pad.transform.localScale = new Vector3(2.7f, .04f, 2.7f);
        pad.transform.localPosition = new Vector3(0, .04f, 0);
        Destroy(pad.GetComponent<Collider>());
        pad.GetComponent<MeshRenderer>().sharedMaterial = art.Paint(0x8b9a72);

        var body = Spawn(item, slot);
        bool absent = !body;
        Vector3 size = Vector3.one;
        if (!body)
        {
            missing++;
            body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Missing";
            body.transform.SetParent(slot, false);
            Destroy(body.GetComponent<Collider>());
            body.GetComponent<MeshRenderer>().sharedMaterial = art.Paint(0x8a4038);
            body.transform.localScale = new Vector3(.7f, .7f, .7f);
            body.transform.localPosition = new Vector3(0, .45f, 0);
        }
        else
        {
            var bounds = Encapsulate(body);
            size = bounds.size;
            float longest = Mathf.Max(size.x, size.y, size.z, .05f);
            body.transform.localScale *= Fit / longest;
            bounds = Encapsulate(body);
            body.transform.position += slot.position - new Vector3(bounds.center.x, bounds.min.y - .08f, bounds.center.z);
        }

        string sizeText = absent ? "missing" : $"{size.x:0.00} × {size.y:0.00} × {size.z:0.00} m";
        var caption = MakeCaption(slot, $"{item.Name}\n{sizeText}\n{item.Use}", new Vector3(0, .12f, -1.7f), 0.07f);
        return new Exhibit
        {
            Item = item,
            Root = slot,
            Caption = caption,
            Size = size,
            Missing = absent
        };
    }

    Transform MakeCaption(Transform parent, string text, Vector3 local, float character)
    {
        var go = new GameObject("Caption");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = local;
        var mesh = go.AddComponent<TextMesh>();
        mesh.font = font;
        mesh.text = text;
        mesh.fontSize = 48;
        mesh.characterSize = character;
        mesh.anchor = TextAnchor.UpperCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.color = Color.white;
        if (font) go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        return go.transform;
    }

    GameObject Spawn(Item item, Transform slot)
    {
        if (item.Pack == "Nature") return art.ShowNature(slot, item.Name);
        if (item.Pack == "Props") return art.ShowProp(slot, item.Name);
        if (item.Pack == "Character") return SpawnCharacter(item.Name, slot);
        return art.ShowSurvival(slot, item.Pack, item.Name);
    }

    GameObject SpawnCharacter(string name, Transform slot)
    {
        if (name == "Backpack")
        {
            var pack = Resources.Load<GameObject>("Animpic/Survival/Character/SM_Backpack_01A");
            if (!pack) return null;
            var bag = Instantiate(pack, slot, false);
            bag.name = "Backpack";
            var surface = Resources.Load<Material>("YardSurface");
            var cloth = Resources.Load<Texture2D>("Animpic/Survival/Character/T_Main_A");
            foreach (var renderer in bag.GetComponentsInChildren<Renderer>(true))
            {
                var mat = new Material(surface) { mainTexture = cloth };
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                renderer.sharedMaterials = mats;
            }
            return bag;
        }
        var figure = new GameObject("Forester").transform;
        figure.SetParent(slot, false);
        if (!YardPreview.DressCharacter(figure, false, out var survivor, out var idle))
        {
            Destroy(figure.gameObject);
            return null;
        }
        if (idle) idle.SampleAnimation(survivor, 0);
        return figure.gameObject;
    }

    static Bounds Encapsulate(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    void Frame()
    {
        var angle = Quaternion.Euler(42, yaw, 0);
        view.transform.SetPositionAndRotation(focus + Vector3.up * 1.2f - angle * Vector3.forward * distance, angle);
    }

    void FrameMap()
    {
        var bounds = MapBounds();
        focus = bounds.center;
        distance = Mathf.Clamp(bounds.extents.magnitude * 2.15f, 28, 120);
        yaw = -18;
        Frame();
    }

    Bounds MapBounds()
    {
        var bounds = Encapsulate(exhibits[0].Root.gameObject);
        for (int i = 1; i < exhibits.Count; i++)
            bounds.Encapsulate(Encapsulate(exhibits[i].Root.gameObject));
        return bounds;
    }

    void FaceCaptions()
    {
        if (!view) return;
        foreach (var caption in GetComponentsInChildren<Transform>(true))
            if (caption.name == "Caption")
                caption.rotation = view.transform.rotation;
    }

    void Update()
    {
        if (capturing) return;
        var key = Keyboard.current;
        var mouse = Mouse.current;
        if (key != null && key.escapeKey.wasPressedThisFrame) Application.Quit();
        if (key != null && key.f1Key.wasPressedThisFrame) labels = !labels;
        drag.Update(mouse, ref yaw);
        if (key != null && (key.zKey.wasPressedThisFrame || key.yKey.wasPressedThisFrame)) yaw -= 90;
        var pan = Vector3.zero;
        if (key != null)
        {
            pan.x = Axis(key.aKey.isPressed || key.leftArrowKey.isPressed, key.dKey.isPressed || key.rightArrowKey.isPressed);
            pan.z = Axis(key.sKey.isPressed || key.downArrowKey.isPressed, key.wKey.isPressed || key.upArrowKey.isPressed);
        }
        if (pan.sqrMagnitude > 0)
            focus += Quaternion.Euler(0, yaw, 0) * pan.normalized * distance * .7f * Time.deltaTime;
        if (mouse != null && mouse.rightButton.isPressed)
        {
            var delta = mouse.delta.ReadValue();
            focus += Quaternion.Euler(0, yaw, 0) * new Vector3(-delta.x, 0, -delta.y) * distance * .0024f;
        }
        if (mouse != null && mouse.scroll.ReadValue().y != 0)
            distance = Mathf.Clamp(distance - Mathf.Sign(mouse.scroll.ReadValue().y) * 3.2f, 10, 140);
        Frame();
        FaceCaptions();
    }

    static float Axis(bool negative, bool positive) => (positive ? 1 : 0) - (negative ? 1 : 0);

    void OnGUI()
    {
        if (!view || !hud) return;
        GUI.Box(new Rect(12, 12, 430, 78), "Asset map");
        GUI.Label(new Rect(24, 34, 406, 50),
            $"WASD pan   RMB drag   wheel zoom   MMB / Z rotate   F1 labels\n{exhibits.Count} items   {missing} missing   Esc quit");
        ShowCaptions(labels);
    }

    void ShowCaptions(bool on)
    {
        foreach (var caption in GetComponentsInChildren<Transform>(true))
            if (caption.name == "Caption")
                caption.gameObject.SetActive(on);
    }

    IEnumerator Capture(string folder)
    {
        capturing = true;
        hud = false;
        Application.runInBackground = true;
        Directory.CreateDirectory(folder);
        string thumbs = Path.Combine(folder, "thumbs");
        Directory.CreateDirectory(thumbs);
        for (int frame = 0; frame < 16; frame++) yield return null;

        labels = false;
        ShowCaptions(false);
        FaceCaptions();
        FrameMap();
        for (int frame = 0; frame < 6; frame++) yield return null;
        yield return Shot(Path.Combine(folder, "overview.png"));

        string group = null;
        foreach (var exhibit in exhibits)
        {
            if (exhibit.Item.Group == group) continue;
            group = exhibit.Item.Group;
            labels = true;
            ShowCaptions(true);
            FrameGroup(group);
            FaceCaptions();
            for (int frame = 0; frame < 4; frame++) yield return null;
            yield return Shot(Path.Combine(folder, "group-" + group.Replace(" · ", "-").Replace(" ", "-") + ".png"));
        }

        labels = false;
        ShowCaptions(false);
        if (floor) floor.gameObject.SetActive(false);
        var homes = new Vector3[exhibits.Count];
        for (int i = 0; i < exhibits.Count; i++) homes[i] = exhibits[i].Root.position;
        for (int i = 0; i < exhibits.Count; i++)
        {
            var exhibit = exhibits[i];
            for (int j = 0; j < exhibits.Count; j++)
                exhibits[j].Root.position = j == i ? Vector3.zero : new Vector3(0, -400, 0);
            ShowCaptions(false);
            if (exhibit.Caption) exhibit.Caption.gameObject.SetActive(false);
            var bounds = Encapsulate(exhibit.Root.gameObject);
            focus = new Vector3(0, bounds.min.y + bounds.size.y * .42f, 0);
            distance = Mathf.Clamp(bounds.size.magnitude * 1.2f, 2.8f, 8.5f);
            yaw = -32;
            Frame();
            for (int frame = 0; frame < 3; frame++) yield return null;
            string file = exhibit.Item.Pack + "-" + exhibit.Item.Name + ".png";
            yield return Shot(Path.Combine(thumbs, file));
        }
        for (int i = 0; i < exhibits.Count; i++) exhibits[i].Root.position = homes[i];
        if (floor) floor.gameObject.SetActive(true);

        File.WriteAllText(Path.Combine(folder, "catalog.txt"),
            $"{exhibits.Count} items, {missing} missing\n");
        if (missing > 0)
        {
            Debug.LogError($"Asset map missing {missing} meshes.");
            Application.Quit(2);
            yield break;
        }
        Application.Quit();
    }

    void FrameGroup(string group)
    {
        Bounds bounds = default;
        bool started = false;
        foreach (var exhibit in exhibits)
        {
            if (exhibit.Item.Group != group) continue;
            var next = Encapsulate(exhibit.Root.gameObject);
            if (!started) { bounds = next; started = true; }
            else bounds.Encapsulate(next);
        }
        focus = bounds.center;
        distance = Mathf.Clamp(bounds.extents.magnitude * 2.4f, 12, 48);
        yaw = -22;
        Frame();
    }

    IEnumerator Shot(string path)
    {
        yield return new WaitForEndOfFrame();
        var shot = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(path, shot.EncodeToPNG());
        Destroy(shot);
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused) drag.End();
    }

    void OnDisable() => drag.End();
}
