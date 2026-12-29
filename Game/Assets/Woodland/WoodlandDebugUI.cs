using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static WoodlandBagUI;

sealed class WoodlandDebugUI
{
    const int MapPixels = 384;
    readonly WoodlandLayout layout;
    readonly bool meadow, plains, hasPois, range;
    readonly VisualElement layer, panel, map, marker, facing, dayRow, buildRow, staminaRow, speedRow, seedRow;
    readonly Label place, time, phase, camera, dayValue, buildValue, staminaValue, speedValue, speedMinus, speedPlus;
    readonly Image chart;
    readonly System.Action<byte> skipClock;
    readonly System.Action<byte> setCharge;
    readonly System.Action<byte,byte> setMovement;
    readonly System.Action giveSeeds;
    byte infiniteStam, moveSpeed = 1;
    Texture2D picture;
    string lastPlace, lastTime, lastPhase, lastCamera, lastDay, lastBuild;
    int hover = -1;
    public bool Open { get; private set; }
    public bool Local { get; private set; }
    public bool BlocksPointer { get; private set; }

    public WoodlandDebugUI(VisualElement layer, WoodlandLayout layout,
        System.Action<byte> skipClock, System.Action<byte> setCharge,
        System.Action<byte,byte> setMovement, System.Action giveSeeds, bool meadow = false, bool plains = false, bool hasPois = false,bool range = false)
    {
        this.layer = layer;
        this.layout = layout;
        this.meadow = meadow;
        this.plains = plains;
        this.hasPois = hasPois;
        this.range = range;
        this.skipClock = skipClock;
        this.setCharge = setCharge;
        this.setMovement = setMovement;
        this.giveSeeds = giveSeeds;
        panel = Add<VisualElement>(layer,"debug-panel");
        Add<Label>(panel,"debug-title").text = "Debug";
        place = Add<Label>(panel,"debug-line");
        time = Add<Label>(panel,"debug-line");
        phase = Add<Label>(panel,"debug-line");
        camera = Add<Label>(panel,"debug-line");
        dayRow = Choice(panel,"Tageszeit",out dayValue);
        buildRow = Choice(panel,"Bauressourcen",out buildValue);
        staminaRow = Choice(panel,"Infinite Stam",out staminaValue);
        speedRow = Add<VisualElement>(panel,"debug-choice");
        Add<Label>(speedRow,"debug-choice-name").text = "Mvm Speed";
        var speedControls = Add<VisualElement>(speedRow,"debug-speed-controls");
        speedMinus = Add<Label>(speedControls,"debug-step");
        speedMinus.text = "-";
        speedValue = Add<Label>(speedControls,"debug-speed-value");
        speedPlus = Add<Label>(speedControls,"debug-step");
        speedPlus.text = "+";
        seedRow = Choice(panel,"Saatgut",out var seedValue);
        seedValue.text = "Mais & Kaffee";
        AcceptMovement(0,1);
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
        Show(staminaRow,false);
        Show(speedRow,false);
        Show(seedRow,false);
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
        Show(staminaRow,Open && Local);
        Show(speedRow,Open && Local);
        Show(seedRow,Open && Local);
    }

    public void AcceptMovement(byte infinite, byte speed)
    {
        if (infinite > 1 || speed < 1 || speed > 5) return;
        infiniteStam = infinite;
        moveSpeed = speed;
        staminaValue.text = infinite != 0 ? "An" : "Aus";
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
        Show(staminaRow,Open && Local);
        Show(speedRow,Open && Local);
        Show(seedRow,Open && Local);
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
        BlocksPointer = panel.worldBound.Contains(pointer) || map.worldBound.Contains(pointer);
        int over = -1;
        if (Local)
        {
            if (dayRow.worldBound.Contains(pointer)) over = 0;
            else if (buildRow.worldBound.Contains(pointer)) over = 1;
            else if (staminaRow.worldBound.Contains(pointer)) over = 2;
            else if (moveSpeed > 1 && speedMinus.worldBound.Contains(pointer)) over = 3;
            else if (moveSpeed < 5 && speedPlus.worldBound.Contains(pointer)) over = 4;
            else if (seedRow.worldBound.Contains(pointer)) over = 5;
        }
        if (hover != over) PaintHover(over);
        if (!interactive || !Application.isFocused || !Local || over < 0 ||
            !mouse.leftButton.wasPressedThisFrame) return;
        WoodlandAudio.Current?.Play("UiClick");
        if (over == 0) skipClock((byte)(WoodlandClock.Night(seconds) ? 0 : 1));
        else if (over == 1) setCharge((byte)(WoodlandBuildCatalog.ChargeMaterials ? 0 : 1));
        else if (over == 2) setMovement((byte)(infiniteStam == 0 ? 1 : 0),moveSpeed);
        else if (over == 3) setMovement(infiniteStam,(byte)(moveSpeed-1));
        else if (over == 4) setMovement(infiniteStam,(byte)(moveSpeed+1));
        else if (over == 5) giveSeeds();
    }

    float seconds;

    public void Refresh(Vector3 position, float clock, float yaw)
    {
        seconds = clock;
        if (!Open) return;
        string nextPlace = $"Position   X {position.x:0.0}   Z {position.z:0.0}   Y {position.y:0.0}";
        if (nextPlace != lastPlace)
        {
            place.text = nextPlace;
            lastPlace = nextPlace;
        }
        string nextTime = $"Weltzeit   {WoodlandClock.Stamp(clock)}  /  60:00";
        if (nextTime != lastTime)
        {
            time.text = nextTime;
            lastTime = nextTime;
        }
        string nextPhase = $"Phase      {WoodlandClock.Phase(clock)}";
        if (nextPhase != lastPhase)
        {
            phase.text = nextPhase;
            lastPhase = nextPhase;
        }
        float heading = WoodlandCompass.Heading(yaw);
        string nextCamera = $"Kamera     {WoodlandCompass.Point(yaw)}  {heading:0}°";
        if (nextCamera != lastCamera)
        {
            camera.text = nextCamera;
            lastCamera = nextCamera;
        }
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
        facing.style.rotate = new Rotate(Angle.Degrees(heading));
    }

    Vector2 PanelPoint(Vector2 screen) =>
        RuntimePanelUtils.ScreenToPanel(layer.panel,new Vector2(screen.x,Screen.height-screen.y));

    void PaintHover(int over)
    {
        dayRow.EnableInClassList("hovered",over == 0);
        buildRow.EnableInClassList("hovered",over == 1);
        staminaRow.EnableInClassList("hovered",over == 2);
        speedMinus.EnableInClassList("hovered",over == 3);
        speedPlus.EnableInClassList("hovered",over == 4);
        seedRow.EnableInClassList("hovered",over == 5);
        hover = over;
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
            float canopy = 1;
            for (int oz=-1; oz<=1; oz++)
            for (int ox=-1; ox<=1; ox++)
                canopy = Mathf.Min(canopy,plains
                    ? WoodlandPlains.CanopyAt(layout,wx+ox*step*.4f,wz+oz*step*.4f)
                    : meadow
                    ? WoodlandMeadow.CanopyAt(layout,wx+ox*step*.4f,wz+oz*step*.4f)
                    : layout.CanopyAt(wx+ox*step*.4f,wz+oz*step*.4f));
            float edge = layout.EdgeDistance(wx,wz);
            bool openGrass = meadow || plains;
            Color color = edge >= 0
                ? Color.Lerp(openGrass ? new Color(.50f,.70f,.30f) : open, woods, canopy)
                : Color.Lerp(openGrass ? new Color(.42f,.62f,.28f) : rimOpen, openGrass ? woods : rimWoods, canopy);
            if (plains && WoodlandPlains.LakeAt(layout,wx,wz) > .35f) color = new Color(.18f,.38f,.46f);
            if (Mathf.Abs(edge) < step*1.2f) color = border;
            var start = plains ? WoodlandPlains.Spawn(0) : meadow ? WoodlandMeadow.Spawn(0) : default;
            float dx = wx, dz = openGrass ? wz-start.z : wz-layout.ClearingZ;
            float sx = openGrass ? wx-start.x : wx;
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
