using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static WoodlandBagUI;

sealed class WoodlandDebugUI
{
    const int MapPixels = 384;
    readonly WoodlandLayout layout;
    readonly bool meadow, plains, survival, hasPois, range;
    readonly VisualElement layer, panel, map, marker, facing, dayRow, buildRow, speedRow, spawnRow, spawnPanel;
    readonly Label dayValue, buildValue, speedValue, speedMinus, speedPlus, spawnValue;
    readonly ScrollView spawnList;
    readonly List<VisualElement> spawnRows = new();
    readonly List<Item> spawnItems = new();
    readonly Image chart;
    readonly System.Action<byte> skipClock;
    readonly System.Action<byte> setCharge;
    readonly System.Action<byte,byte> setMovement;
    readonly System.Action<Item> spawnItem;
    byte infiniteStam, moveSpeed = 1;
    Texture2D picture;
    string lastDay, lastBuild;
    int hover = -1, spawnHover = -1;
    bool spawnOpen;
    public bool Open { get; private set; }
    public bool Local { get; private set; }
    public bool BlocksPointer { get; private set; }

    public WoodlandDebugUI(VisualElement layer, WoodlandLayout layout,
        System.Action<byte> skipClock, System.Action<byte> setCharge,
        System.Action<byte,byte> setMovement, System.Action<Item> spawnItem, bool meadow = false, bool plains = false, bool hasPois = false,bool range = false, bool survival = false)
    {
        this.layer = layer;
        this.layout = layout;
        this.meadow = meadow;
        this.plains = plains;
        this.survival = survival;
        this.hasPois = hasPois;
        this.range = range;
        this.skipClock = skipClock;
        this.setCharge = setCharge;
        this.setMovement = setMovement;
        this.spawnItem = spawnItem;
        panel = Add<VisualElement>(layer,"debug-panel");
        Add<Label>(panel,"debug-title").text = "Debug";
        dayRow = Choice(panel,"Tageszeit",out dayValue);
        buildRow = Choice(panel,"Ressourcen",out buildValue);
        speedRow = Add<VisualElement>(panel,"debug-choice");
        Add<Label>(speedRow,"debug-choice-name").text = "Bewegungsgeschwindigkeit";
        var speedControls = Add<VisualElement>(speedRow,"debug-speed-controls");
        speedMinus = Add<Label>(speedControls,"debug-step");
        speedMinus.text = "-";
        speedValue = Add<Label>(speedControls,"debug-speed-value");
        speedPlus = Add<Label>(speedControls,"debug-step");
        speedPlus.text = "+";
        spawnRow = Choice(panel,"Spawn Item",out spawnValue);
        spawnValue.text = "Öffnen";
        AcceptMovement(0,1);
        spawnPanel = Add<VisualElement>(layer,"debug-spawn");
        Add<Label>(spawnPanel,"debug-title").text = "Spawn Item";
        spawnList = new ScrollView(ScrollViewMode.Vertical) { pickingMode = PickingMode.Ignore };
        spawnList.AddToClassList("debug-spawn-list");
        spawnPanel.Add(spawnList);
        foreach (Item item in System.Enum.GetValues(typeof(Item)))
        {
            string name = Name(item);
            if (item == Item.None || item == Item.Pebble || ItemStack.Limit(item) <= 0 || string.IsNullOrEmpty(name)) continue;
            var row = Add<VisualElement>(spawnList,"debug-spawn-row");
            var icon = Add<Image>(row,"debug-spawn-icon");
            icon.image = Resources.Load<Texture2D>("WoodlandItems/"+item);
            Add<Label>(row,"debug-spawn-name").text = name;
            spawnRows.Add(row);
            spawnItems.Add(item);
        }
        map = Add<VisualElement>(layer,"debug-map");
        Add<Label>(map,"debug-title").text = "Weltkarte";
        Add<Label>(map,"debug-caption").text = $"Seed {layout.seed}  ·  {layout.size} m  ·  Norden oben";
        var view = Add<VisualElement>(map,"debug-map-view");
        chart = Add<Image>(view,"debug-map-image");
        facing = Add<VisualElement>(view,"debug-facing");
        Add<VisualElement>(facing,"debug-facing-needle");
        marker = Add<VisualElement>(view,"debug-player");
        Add<Label>(view,"debug-north").text = "N";
        if (hasPois) Add<Label>(map,"debug-caption").text = "T0 Hütte (blau) · T1 Lager (orange)";
        Show(panel,false);
        Show(map,false);
        Show(dayRow,false);
        Show(buildRow,false);
        Show(speedRow,false);
        Show(spawnRow,false);
        Show(spawnPanel,false);
    }

    static VisualElement Choice(VisualElement parent, string name, out Label value)
    {
        var row = Add<VisualElement>(parent,"debug-choice");
        Add<Label>(row,"debug-choice-name").text = name;
        value = Add<Label>(row,"debug-choice-value");
        return row;
    }

    public void Accept(byte charge, byte local)
    {
        WoodlandBuildCatalog.ChargeMaterials = charge != 0;
        Local = local != 0;
        Show(dayRow,Open && Local);
        Show(buildRow,Open && Local);
        Show(speedRow,Open && Local);
        Show(spawnRow,Open && Local);
        Show(spawnPanel,Open && Local && spawnOpen);
    }

    public void AcceptMovement(byte infinite, byte speed)
    {
        if (infinite > 1 || speed < 1 || speed > 5) return;
        infiniteStam = infinite;
        moveSpeed = speed;
        speedValue.text = $"×{speed}";
        speedMinus.EnableInClassList("disabled",speed == 1);
        speedPlus.EnableInClassList("disabled",speed == 5);
    }

    public void Toggle()
    {
        Open = !Open;
        if (Open && picture == null)
        {
            picture = Paint();
            chart.image = picture;
        }
        Show(panel,Open);
        Show(map,Open);
        Show(dayRow,Open && Local);
        Show(buildRow,Open && Local);
        Show(speedRow,Open && Local);
        Show(spawnRow,Open && Local);
        if (!Open) spawnOpen = false;
        Show(spawnPanel,Open && Local && spawnOpen);
        spawnValue.text = spawnOpen ? "Schließen" : "Öffnen";
        if (!Open)
        {
            PaintHover(-1);
            BlocksPointer = false;
        }
    }

    public void Tick(bool interactive)
    {
        BlocksPointer = false;
        if (!Open) return;
        var mouse = Mouse.current;
        if (mouse == null || layer.panel == null) return;
        var pointer = PanelPoint(mouse.position.ReadValue());
        BlocksPointer = panel.worldBound.Contains(pointer) || map.worldBound.Contains(pointer) ||
            spawnOpen && spawnPanel.worldBound.Contains(pointer);
        if (spawnOpen && spawnPanel.worldBound.Contains(pointer))
        {
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0)
                spawnList.scrollOffset = new Vector2(0,Mathf.Max(0,spawnList.scrollOffset.y-Mathf.Sign(wheel)*48));
        }
        int over = -1, spawnOver = -1;
        if (Local)
        {
            if (dayRow.worldBound.Contains(pointer)) over = 0;
            else if (buildRow.worldBound.Contains(pointer)) over = 1;
            else if (moveSpeed > 1 && speedMinus.worldBound.Contains(pointer)) over = 2;
            else if (moveSpeed < 5 && speedPlus.worldBound.Contains(pointer)) over = 3;
            else if (spawnRow.worldBound.Contains(pointer)) over = 4;
            else if (spawnOpen)
            for (int i=0; i<spawnRows.Count; i++)
                if (spawnRows[i].worldBound.Contains(pointer) && spawnList.worldBound.Contains(pointer))
                {
                    spawnOver = i;
                    break;
                }
        }
        if (hover != over || spawnHover != spawnOver) PaintHover(over,spawnOver);
        if (!interactive || !Application.isFocused || !Local ||
            !mouse.leftButton.wasPressedThisFrame) return;
        if (over < 0 && spawnOver < 0) return;
        WoodlandAudio.Current?.Play("UiClick");
        if (over == 0) skipClock((byte)(WoodlandClock.Night(seconds) ? 0 : 1));
        else if (over == 1) setCharge((byte)(WoodlandBuildCatalog.ChargeMaterials ? 0 : 1));
        else if (over == 2) setMovement(infiniteStam,(byte)(moveSpeed-1));
        else if (over == 3) setMovement(infiniteStam,(byte)(moveSpeed+1));
        else if (over == 4)
        {
            spawnOpen = !spawnOpen;
            Show(spawnPanel,spawnOpen);
            spawnValue.text = spawnOpen ? "Schließen" : "Öffnen";
        }
        else if (spawnOver >= 0) spawnItem(spawnItems[spawnOver]);
    }

    float seconds;

    public void Refresh(Vector3 position, float clock, float yaw)
    {
        seconds = clock;
        if (!Open) return;
        string nextDay = WoodlandClock.Night(clock) ? "Nacht" : "Tag";
        if (nextDay != lastDay)
        {
            dayValue.text = nextDay;
            lastDay = nextDay;
        }
        string nextBuild = WoodlandBuildCatalog.ChargeMaterials ? "An" : "Aus";
        if (nextBuild != lastBuild)
        {
            buildValue.text = nextBuild;
            lastBuild = nextBuild;
        }
        var uv = layout.MapUv(position.x,position.z);
        marker.style.left = facing.style.left = Length.Percent(uv.x*100);
        marker.style.top = facing.style.top = Length.Percent((1-uv.y)*100);
        facing.style.rotate = new Rotate(Angle.Degrees(WoodlandCompass.Heading(yaw)));
    }

    Vector2 PanelPoint(Vector2 screen) =>
        RuntimePanelUtils.ScreenToPanel(layer.panel,new Vector2(screen.x,Screen.height-screen.y));

    void PaintHover(int over, int spawnOver = -1)
    {
        dayRow.EnableInClassList("hovered",over == 0);
        buildRow.EnableInClassList("hovered",over == 1);
        speedMinus.EnableInClassList("hovered",over == 2);
        speedPlus.EnableInClassList("hovered",over == 3);
        spawnRow.EnableInClassList("hovered",over == 4);
        for (int i=0; i<spawnRows.Count; i++)
            spawnRows[i].EnableInClassList("hovered",i == spawnOver);
        hover = over;
        spawnHover = spawnOver;
    }

    Texture2D Paint()
    {
        var texture = new Texture2D(MapPixels,MapPixels,TextureFormat.RGBA32,false) {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "Woodland debug map"
        };
        var pixels = new Color32[MapPixels*MapPixels];
        float span = layout.TerrainSize, origin = -span*.5f, step = span/MapPixels;
        var open = new Color(.72f,.74f,.38f);
        var woods = new Color(.12f,.22f,.11f);
        var rimOpen = new Color(.30f,.34f,.18f);
        var rimWoods = new Color(.07f,.10f,.07f);
        var border = new Color(.93f,.86f,.62f);
        var spawn = new Color(.92f,.76f,.34f);
        for (int y=0; y<MapPixels; y++)
        for (int x=0; x<MapPixels; x++)
        {
            float wx = origin+(x+.5f)*step, wz = origin+(y+.5f)*step;
            float canopy = 1, fw = 1, mw = 0, pw = 0;
            if (survival) WoodlandSurvivalMap.Weights(layout,wx,wz,out fw,out mw,out pw);
            for (int oz=-1; oz<=1; oz++)
            for (int ox=-1; ox<=1; ox++)
            {
                float cx = wx+ox*step*.4f, cz = wz+oz*step*.4f;
                float sample = plains
                    ? WoodlandPlains.CanopyAt(layout,cx,cz)
                    : meadow
                    ? WoodlandMeadow.CanopyAt(layout,cx,cz)
                    : survival
                    ? fw*WoodlandSurvivalMap.ForestCanopy(layout,cx,cz)+mw*WoodlandMeadow.CanopyAt(layout,cx,cz)+pw*WoodlandPlains.CanopyAt(layout,cx,cz)
                    : layout.CanopyAt(cx,cz);
                canopy = Mathf.Min(canopy,sample);
            }
            float edge = layout.EdgeDistance(wx,wz);
            bool openGrass = meadow || plains || survival && fw < .55f;
            Color color = edge >= 0
                ? Color.Lerp(openGrass ? new Color(.50f,.70f,.30f) : open, woods, canopy)
                : Color.Lerp(openGrass ? new Color(.42f,.62f,.28f) : rimOpen, openGrass ? woods : rimWoods, canopy);
            if (survival && pw > fw && pw > mw)
                color = Color.Lerp(edge >= 0 ? new Color(.42f,.62f,.28f) : new Color(.36f,.54f,.24f),
                    edge >= 0 ? new Color(.28f,.46f,.20f) : new Color(.22f,.38f,.16f), canopy);
            if ((plains || survival && pw > .2f) && WoodlandPlains.LakeAt(layout,wx,wz) > .35f) color = new Color(.18f,.38f,.46f);
            if ((meadow || survival && mw > .2f) && WoodlandMeadow.PondAt(layout,wx,wz) > .35f) color = new Color(.18f,.38f,.46f);
            if (Mathf.Abs(edge) < step*1.2f) color = border;
            var start = plains ? WoodlandPlains.Spawn(0) : meadow ? WoodlandMeadow.Spawn(0) : default;
            float dx = wx, dz = meadow || plains ? wz-start.z : wz-layout.ClearingZ;
            float sx = meadow || plains ? wx-start.x : wx;
            if (sx*sx+dz*dz < 18*18) color = spawn;
            pixels[y*MapPixels+x] = color;
        }
        if (hasPois)
        {
            void Dot(Vector2 point,Color32 color)
            {
                var uv=layout.MapUv(point.x,point.y);
                int px=Mathf.RoundToInt(uv.x*(MapPixels-1)), py=Mathf.RoundToInt(uv.y*(MapPixels-1));
                for(int y=-2;y<=2;y++) for(int x=-2;x<=2;x++)
                    if (Mathf.Abs(x)+Mathf.Abs(y)<=3) pixels[Mathf.Clamp(py+y,0,MapPixels-1)*MapPixels+Mathf.Clamp(px+x,0,MapPixels-1)]=color;
            }
            Dot(range ? WoodlandPoi.RangeHutCentre : WoodlandPoi.HutCentre(layout),new Color32(88,191,255,255));
            Dot(range ? WoodlandPoi.RangeCampCentre : WoodlandPoi.CampCentre(layout),new Color32(255,132,52,255));
        }
        texture.SetPixels32(pixels);
        texture.Apply(false,true);
        return texture;
    }
}
