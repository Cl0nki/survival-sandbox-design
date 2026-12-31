using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static WoodlandWire;

sealed class WoodlandBagUI
{
    const int Cursor = WoodlandInventory.Cursor;
    const int Columns = WoodlandInventory.Columns, Bar = WoodlandInventory.Bar, Size = WoodlandInventory.Size;
    internal static int PressedSlot() => WoodlandBinds.PressedHotbar();
    readonly VisualElement layer, contents, inventory, chest, hearth, furnace;
    readonly VisualElement accessoryPanel, accessoryCell;
    readonly Image accessoryIcon;
    readonly Label accessoryWeapon, accessoryEmpty, accessoryStatus;
    public readonly WoodlandHud Hud;
    public readonly WoodlandBuildUI Build;
    public readonly WoodlandDebugUI Overlay;
    readonly WoodlandCraftUI craft;
    readonly WoodlandRecipes salvageRecipes = WoodlandRecipes.Load();
    readonly Label takeAll, fireTakeAll, kilnTakeAll;
    readonly VisualElement[] lootBars = new VisualElement[3], lootFills = new VisualElement[3];
    float lootStateAt;
    const int Total = WoodlandChest.Start+WoodlandChest.Size;
    readonly VisualElement[] cells = new VisualElement[Total];
    readonly Image[] icons = new Image[Total];
    readonly Label[] counts = new Label[Total];
    readonly VisualElement[] fireCells = new VisualElement[WoodlandHearth.Size];
    readonly Image[] fireIcons = new Image[WoodlandHearth.Size];
    readonly Label[] fireCounts = new Label[WoodlandHearth.Size];
    readonly VisualElement[] kilnCells = new VisualElement[WoodlandFurnace.Size];
    readonly Image[] kilnIcons = new Image[WoodlandFurnace.Size];
    readonly Label[] kilnCounts = new Label[WoodlandFurnace.Size];
    readonly Label capacity, prompt, chestTitle, chestCapacity, fireStatus, fireToggle, cookFill, kilnStatus, hoverName;
    readonly VisualElement kilnFlameFill, kilnCookFill;
    readonly VisualElement reloadRing;
    const float ReloadRingSize = 24f;
    float reloadProgress;
    readonly WoodlandWorld world;
    readonly System.Action<SiteRequest> build;
    readonly Texture2D[] pictures = new Texture2D[System.Enum.GetValues(typeof(Item)).Length];
    readonly System.Action<BagRequest> send;
    readonly PanelSettings panel;
    int hovered = -1, drag = -1, previous = -1;
    int inspectedWeapon = -1;
    Item inspectedKind;
    int promptId;
    Item promptTool;
    float lastClick;
    public bool Open { get; private set; }
    public bool BlocksBack => Open && hovered >= 0 && hovered < Size;
    public BagState State { get; private set; }

    static string Label(ItemStack stack) => WoodlandArms.MagItem(stack.Kind)
        ? $"{stack.Fill}/{WoodlandArms.Capacity(stack.Kind)}"
        : stack.Count > 1 ? stack.Count.ToString() : "";

    string ChestTitle()
    {
        if (State.Station == SiteKind.RobotWreck) return "Roboterwrack";
        if (State.Station == SiteKind.Chest && world.Range) return "Holztruhe";
        if (!world.Range || State.Chest == 0 || !Build.Sites.TryGetValue(State.Chest,out var site))
            return "Holztruhe";
        return Build.CrateName(site.Data.Point);
    }

    public static string Name(Item item) => item switch {
        Item.Branch => "Ast", Item.Fibre => "Pflanzenfasern",
        Item.Berries => "Waldbeeren", Item.Wood => "Holz", Item.Stone => "Stein",
        Item.Axe => "Axt", Item.Pick => "Spitzhacke", Item.StoneTool => "Steinwerkzeug",
        Item.Handle => "Stiel", Item.Torch => "Fackel", Item.CookedBerries => "Gebratene Beeren",
        Item.Bandage => "Verband", Item.Meat => "Rohes Fleisch", Item.CookedMeat => "Gebratenes Fleisch",
        Item.Bow => "Bogen", Item.Spear => "Speer", Item.Arrow => "Pfeil",
        Item.Pistol => "Jagdpistole", Item.Bullet => "Patrone",
        Item.Rifle => "Jagdgewehr", Item.RifleRound => "Gewehrpatrone",
        Item.MagPistol => "Pistolenmagazin", Item.MagRifle => "Gewehrmagazin",
        Item.Mushrooms => "Steinpilze", Item.CookedMushrooms => "Gebratene Pilze",
        Item.Charcoal => "Kohle",
        Item.Laser => "Laseraufsatz",
        Item.Planter => "Beet", Item.BerrySeed => "Beerensamen",
        Item.Fertilizer => "Dünger", Item.Corn => "Mais", Item.CornSeed => "Maissamen",
        Item.CoffeeBean => "Kaffeebohnen", Item.CoffeeSeed => "Kaffeesamen",
        Item.WallTorch => "Wandfackel",
        _ => WoodlandArms.Title(item) ?? ""
    };

    internal static T Add<T>(VisualElement parent, string style) where T : VisualElement,new()
    {
        var element = new T { pickingMode = PickingMode.Ignore };
        element.AddToClassList(style);
        parent.Add(element);
        return element;
    }

    internal static void Show(VisualElement element, bool visible) =>
        element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

    public WoodlandBagUI(UIDocument doc, System.Action<BagRequest> send, WoodlandWorld world,
        System.Action<SiteRequest> build, System.Action<byte> skipClock, System.Action<byte> setCharge,
        System.Action<byte,byte> setMovement)
    {
        this.send = send;
        this.build = build;
        this.world = world;
        panel = doc.panelSettings;
        panel.scaleMode = PanelScaleMode.ConstantPixelSize;
        for (int i=1; i<pictures.Length; i++) pictures[i] = Resources.Load<Texture2D>("WoodlandItems/"+(Item)i);
        layer = Add<VisualElement>(doc.rootVisualElement,"bag-layer");
        layer.style.unityFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        layer.styleSheets.Add(Resources.Load<StyleSheet>("WoodlandBag"));
        inventory = Add<VisualElement>(layer,"inventory");
        var bag = Add<VisualElement>(inventory,"bag");
        contents = Add<VisualElement>(bag,"contents");
        var header = Add<VisualElement>(contents,"heading");
        Add<Label>(header,"title").text = "Inventar";
        capacity = Add<Label>(header,"capacity");
        Add<VisualElement>(contents,"rule");
        accessoryPanel = Add<VisualElement>(contents,"accessory-panel");
        var accessoryText = Add<VisualElement>(accessoryPanel,"accessory-text");
        accessoryWeapon = Add<Label>(accessoryText,"accessory-title");
        accessoryStatus = Add<Label>(accessoryText,"accessory-status");
        accessoryCell = Add<VisualElement>(accessoryPanel,"slot");
        accessoryCell.AddToClassList("accessory-slot");
        accessoryIcon = Add<Image>(accessoryCell,"icon");
        accessoryEmpty = Add<Label>(accessoryCell,"accessory-empty");
        accessoryEmpty.text = "Leer";
        Show(accessoryPanel,false);
        chest = Add<VisualElement>(inventory,"recipes");
        var chestHeader = Add<VisualElement>(chest,"heading");
        chestTitle = Add<Label>(chestHeader,"title");
        chestTitle.text = "Holztruhe";
        chestCapacity = Add<Label>(chestHeader,"capacity");
        takeAll = Add<Label>(chest,"hearth-toggle");
        takeAll.text = "Alles nehmen [R]";
        MakeLootBar(chest,0);
        Add<VisualElement>(chest,"rule");
        Show(chest,false);
        hearth = Add<VisualElement>(inventory,"recipes");
        hearth.AddToClassList("hearth");
        var fireHeader = Add<VisualElement>(hearth,"heading");
        Add<Label>(fireHeader,"title").text = "Lagerfeuer";
        fireStatus = Add<Label>(fireHeader,"capacity");
        Add<Label>(hearth,"detail").text = "Kocht Waldbeeren, Pilze und Fleisch. Brennstoff: Holz.";
        Add<VisualElement>(hearth,"rule");
        var fireRow = Add<VisualElement>(hearth,"hearth-row");
        string[] fireNames = { "Eingang", "Brennstoff", "Ausgang" };
        for (int i=0; i<WoodlandHearth.Size; i++)
        {
            var column = Add<VisualElement>(fireRow,"hearth-col");
            Add<Label>(column,"hearth-label").text = fireNames[i];
            fireCells[i] = Add<VisualElement>(column,"slot");
            fireIcons[i] = Add<Image>(fireCells[i],"icon");
            fireCounts[i] = Add<Label>(fireCells[i],"count");
        }
        cookFill = Add<Label>(hearth,"hearth-cook");
        fireToggle = Add<Label>(hearth,"hearth-toggle");
        fireTakeAll = Add<Label>(hearth,"hearth-toggle");
        fireTakeAll.text = "Alles nehmen [R]";
        MakeLootBar(hearth,1);
        fireToggle.text = "Anzünden";
        Show(hearth,false);
        furnace = Add<VisualElement>(inventory,"recipes");
        furnace.AddToClassList("hearth");
        var kilnHeader = Add<VisualElement>(furnace,"heading");
        Add<Label>(kilnHeader,"title").text = "Hochofen";
        kilnStatus = Add<Label>(kilnHeader,"capacity");
        kilnStatus.text = "kalt";
        Add<Label>(furnace,"detail").text = "Holz wird zu Kohle. Brennstoff: Holz, Kohle oder Äste.";
        kilnTakeAll = Add<Label>(furnace,"hearth-toggle");
        kilnTakeAll.text = "Alles nehmen [R]";
        MakeLootBar(furnace,2);
        Add<VisualElement>(furnace,"rule");
        var kilnBoard = Add<VisualElement>(furnace,"kiln-board");
        var kilnLeft = Add<VisualElement>(kilnBoard,"kiln-side");
        Add<VisualElement>(kilnLeft,"kiln-gap");
        var kilnFlame = Add<VisualElement>(kilnLeft,"kiln-gauge");
        kilnFlameFill = Add<VisualElement>(kilnFlame,"kiln-gauge-fill");
        kilnFlameFill.AddToClassList("flame");
        Add<VisualElement>(kilnLeft,"kiln-gap");
        var kilnGrid = Add<VisualElement>(kilnBoard,"kiln-grid");
        string[] kilnNames = { "Eingang", "Brennstoff", "Ausgang" };
        for (int rowIndex=0; rowIndex<WoodlandFurnace.Columns; rowIndex++)
        {
            var line = Add<VisualElement>(kilnGrid,"kiln-line");
            Add<Label>(line,"kiln-label").text = kilnNames[rowIndex];
            var kilnRow = Add<VisualElement>(line,"hearth-row");
            for (int col=0; col<WoodlandFurnace.Columns; col++)
            {
                int slot = rowIndex*WoodlandFurnace.Columns+col;
                kilnCells[slot] = Add<VisualElement>(kilnRow,"slot");
                kilnIcons[slot] = Add<Image>(kilnCells[slot],"icon");
                kilnCounts[slot] = Add<Label>(kilnCells[slot],"count");
                if (!WoodlandFurnace.OpenSlot(slot)) kilnCells[slot].AddToClassList("locked");
            }
        }
        var kilnRight = Add<VisualElement>(kilnBoard,"kiln-side");
        Add<VisualElement>(kilnRight,"kiln-gap");
        Add<VisualElement>(kilnRight,"kiln-gap");
        var kilnCook = Add<VisualElement>(kilnRight,"kiln-gauge");
        kilnCookFill = Add<VisualElement>(kilnCook,"kiln-gauge-fill");
        Show(furnace,false);
        VisualElement row = null;
        for (int i=0; i<Total; i++)
        {
            if (i == Bar) Add<VisualElement>(contents,"rule").AddToClassList("bottom");
            if (i < Size && i%Columns == 0) row = Add<VisualElement>(i < Bar ? contents : bag,"row");
            if (i > Cursor && (i-WoodlandChest.Start)%Columns == 0) row = Add<VisualElement>(chest,"row");
            var cell = cells[i] = i == Cursor ? Add<VisualElement>(layer,"floating") : Add<VisualElement>(row,"slot");
            icons[i] = Add<Image>(cell,"icon");
            counts[i] = Add<Label>(cell,"count");
            if (i >= Bar && i < Size) Add<Label>(cell,"number").text = ((i-Bar+1)%10).ToString();
        }
        craft = new WoodlandCraftUI(layer,inventory,pictures);
        Build = new WoodlandBuildUI(world,this,layer,build);
        reloadRing = new VisualElement { pickingMode = PickingMode.Ignore };
        reloadRing.style.position = Position.Absolute;
        reloadRing.style.width = ReloadRingSize;
        reloadRing.style.height = ReloadRingSize;
        reloadRing.generateVisualContent += PaintReloadRing;
        layer.Add(reloadRing);
        Show(reloadRing,false);
        prompt = Add<Label>(layer,"prompt");
        hoverName = Add<Label>(layer,"item-tip");
        Hud = new WoodlandHud(layer);
        Overlay = new WoodlandDebugUI(layer,world.Layout,skipClock,setCharge,setMovement,item => Request(BagAction.Spawn,(int)item),world.Meadow,world.Plains,world.Hut != null,world.Range,world.Survival);
        Show(prompt,false);
        Show(hoverName,false);
        Show(cells[Cursor],false);
        Show(contents,false);
    }

    public void Cover(bool covered) => Show(layer,!covered);

    void MakeLootBar(VisualElement parent,int i)
    {
        lootBars[i] = Add<VisualElement>(parent,"loot-cast-bar");
        lootBars[i].style.height = 5;
        lootBars[i].style.marginTop = 3;
        lootBars[i].style.marginBottom = 3;
        lootBars[i].style.backgroundColor = new Color(.15f,.16f,.14f,1f);
        lootFills[i] = Add<VisualElement>(lootBars[i],"loot-cast-fill");
        lootFills[i].style.height = Length.Percent(100);
        lootFills[i].style.backgroundColor = new Color(1f,.77f,.26f,1f);
        Show(lootBars[i],false);
    }

    void UpdateLootCast()
    {
        bool active = State.Chest != 0 && State.LootCastDuration > 0;
        float left = active ? Mathf.Max(0,State.LootCastLeft-(Time.unscaledTime-lootStateAt)) : 0;
        float progress = active ? Mathf.Clamp01(1-left/State.LootCastDuration) : 0;
        string label = active ? $"Plündern… {left:0.0} s [ESC: Abbruch]" : "Alles nehmen [R]";
        takeAll.text = fireTakeAll.text = kilnTakeAll.text = label;
        for (int i=0; i<lootBars.Length; i++)
        {
            Show(lootBars[i],active);
            if (active) lootFills[i].style.width = Length.Percent(progress*100);
        }
    }

    void PaintReloadRing(MeshGenerationContext context)
    {
        var painter = context.painter2D;
        Vector2 centre = Vector2.one*(ReloadRingSize*.5f);
        const float radius = 8.5f;
        // Draw both arcs with the same start angle and rounded endpoints.
        void Arc(float part,Color color,float width)
        {
            if (part <= 0) return;
            int steps = Mathf.Max(1,Mathf.CeilToInt(48*part));
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            for(int i=0;i<=steps;i++)
            {
                float a = -Mathf.PI*.5f+Mathf.PI*2*part*i/steps;
                var p = centre+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
                if(i==0) painter.MoveTo(p); else painter.LineTo(p);
            }
            if (part >= 1) painter.ClosePath();
            painter.Stroke();
        }
        Arc(1,new Color(.06f,.065f,.06f,.88f),4.8f);
        Arc(1,new Color(.45f,.46f,.43f,.85f),2.6f);
        Arc(Mathf.Clamp01(reloadProgress),new Color(1f,.77f,.26f,1f),2.6f);
    }

    public void ShowReload(Camera camera,Vector3 head,float progress,bool active)
    {
        if (!active || layer.panel == null || !camera)
        {
            Show(reloadRing,false);
            return;
        }
        var screen = camera.WorldToScreenPoint(head);
        if (screen.z <= 0 || screen.x < 0 || screen.x > Screen.width || screen.y < 0 || screen.y > Screen.height)
        {
            Show(reloadRing,false);
            return;
        }
        var point=RuntimePanelUtils.ScreenToPanel(layer.panel,new Vector2(screen.x,Screen.height-screen.y));
        reloadRing.style.left = point.x-ReloadRingSize*.5f;
        reloadRing.style.top = point.y-ReloadRingSize*.5f;
        if (Mathf.Abs(reloadProgress-progress) > .0001f)
        {
            reloadProgress=progress;
            reloadRing.MarkDirtyRepaint();
        }
        Show(reloadRing,true);
    }

    public void SetOpen(bool open, bool local = true)
    {
        if (open && Build.Open) Build.SetOpen(false);
        Open = open;
        layer.EnableInClassList("open",open);
        Show(contents,open);
        bool station = State.Chest != 0;
        bool bench = station && WoodlandBuildCatalog.Workbench(State.Station);
        bool fire = station && WoodlandBuildCatalog.Hearth(State.Station);
        bool kiln = station && WoodlandBuildCatalog.Furnace(State.Station);
        bool store = station && !bench && !fire && !kiln;
        craft.UseBench(bench);
        craft.SetOpen(open && (!station || bench));
        Show(chest,open && store);
        Show(hearth,open && fire);
        Show(furnace,open && kiln);
        Show(prompt,false);
        Show(hoverName,false);
        PaintHover(hovered,false);
        hovered = drag = previous = -1;
        InspectWeapon(open && IsWeaponSlot(State.Selected) ? State.Selected : -1);
        WoodlandAudio.Current?.HearBagOpen(open);
        if (!open)
        {
            Show(cells[Cursor],false);
            if (local && !Hud.Dead) Request(BagAction.Close);
        }
    }

    public void Request(BagAction action, int index = 0, int key = 0) =>
        send(new BagRequest { Action = action, Index = index, Hotkey = key, Chest = State.Chest,
            Expected = (index > Cursor || action is BagAction.Accessory or BagAction.Salvage) && index >= 0 && index < State.Slots.Length
                ? State.Slots[index] : default });

    public void Accept(BagState state)
    {
        int previousChest = State.Chest;
        if (State.Bed != state.Bed) Hud.SetBed(state.Bed != 0);
        State = state;
        lootStateAt = Time.unscaledTime;
        UpdateLootCast();
        if (previousChest != state.Chest) SetOpen(state.Chest != 0,false);
        craft.Accept(state);
        var queued = craft.Pull();
        if (queued != Item.None) Request(BagAction.Craft,(int)queued);
        int used = 0, stored = 0;
        bool fire = WoodlandBuildCatalog.Hearth(state.Station);
        bool kiln = WoodlandBuildCatalog.Furnace(state.Station);
        for (int i=0; i<state.Slots.Length; i++)
        {
            var stack = state.Slots[i];
            if (i < Bar && stack.Count > 0) used++;
            if (i > Cursor && stack.Count > 0) stored++;
            if (i < cells.Length)
            {
                icons[i].image = pictures[(int)stack.Kind];
                counts[i].text = Label(stack);
                cells[i].EnableInClassList("active",i == state.Selected);
            }
            int slot = i-WoodlandChest.Start;
            if (fire && (uint)slot < WoodlandHearth.Size)
            {
                fireIcons[slot].image = pictures[(int)stack.Kind];
                fireCounts[slot].text = Label(stack);
            }
            if (kiln && (uint)slot < WoodlandFurnace.Size)
            {
                kilnIcons[slot].image = pictures[(int)stack.Kind];
                kilnCounts[slot].text = Label(stack);
            }
        }
        capacity.text = $"{used} / {Bar}";
        chestTitle.text = ChestTitle();
        chestCapacity.text = $"{stored} / {WoodlandChest.Size}";
        if (fire)
        {
            fireStatus.text = state.Lit != 0 ? $"brennt · {Mathf.CeilToInt(state.FuelLeft)} s" : "kalt";
            fireToggle.text = state.Lit != 0 ? "Löschen" : "Anzünden";
            cookFill.text = state.CookLeft > 0 ? $"Garen {Mathf.Clamp01(state.CookLeft/WoodlandHearth.CookSeconds)*100:0} %" : "";
        }
        if (kiln)
        {
            kilnStatus.text = state.Lit != 0 ? $"brennt · {Mathf.CeilToInt(state.FuelLeft)} s" : "kalt";
            float fuelSpan = WoodlandFurnace.WoodSeconds;
            if (state.Slots.Length > WoodlandChest.Start+WoodlandFurnace.Fuel)
            {
                float span = WoodlandFurnace.BurnSeconds(state.Slots[WoodlandChest.Start+WoodlandFurnace.Fuel].Kind);
                if (span > 0) fuelSpan = span;
            }
            kilnFlameFill.style.height = Length.Percent(state.Lit != 0 ? Mathf.Clamp01(state.FuelLeft/fuelSpan)*100 : 0);
            kilnCookFill.style.height = Length.Percent(Mathf.Clamp01(state.CookLeft/WoodlandFurnace.CharSeconds)*100);
        }
        Show(cells[Cursor],Open && state.Slots[Cursor].Count > 0);
        PaintAccessory();
        if (inspectedWeapon >= 0)
        {
            if (state.Result == BagResult.InvalidAccessory) accessoryStatus.text = "Nicht kompatibles Zubehör";
            else if (state.Result == BagResult.AccessoryOccupied) accessoryStatus.text = "Zubehör zuerst entfernen";
        }
        PaintHoverName();
    }

    public void RefreshCraft()
    {
        if (State.Slots != null && State.Slots.Length > 0) craft.Accept(State);
    }

    bool IsWeaponSlot(int index) => index >= 0 && index < Size && index < State.Slots.Length &&
        State.Slots[index].Count > 0 && WoodlandAccessories.HasSlot(State.Slots[index].Kind);

    void InspectWeapon(int index)
    {
        if (inspectedWeapon >= 0) cells[inspectedWeapon].EnableInClassList("accessory-selected",false);
        inspectedWeapon = IsWeaponSlot(index) ? index : -1;
        inspectedKind = inspectedWeapon >= 0 ? State.Slots[inspectedWeapon].Kind : Item.None;
        PaintAccessory();
    }

    void PaintAccessory()
    {
        if (!Open || !IsWeaponSlot(inspectedWeapon) || State.Slots[inspectedWeapon].Kind != inspectedKind)
        {
            if (inspectedWeapon >= 0) cells[inspectedWeapon].EnableInClassList("accessory-selected",false);
            inspectedWeapon = -1;
            inspectedKind = Item.None;
            Show(accessoryPanel,false);
            return;
        }
        var weapon = State.Slots[inspectedWeapon];
        cells[inspectedWeapon].EnableInClassList("accessory-selected",true);
        accessoryWeapon.text = Name(weapon.Kind)+"  ·  Zubehör";
        accessoryStatus.text = weapon.Accessory == Item.None
            ? "Zubehör einsetzen" : Name(weapon.Accessory)+"  ·  Zum Entfernen klicken";
        accessoryIcon.image = pictures[(int)weapon.Accessory];
        Show(accessoryEmpty,weapon.Accessory == Item.None);
        Show(accessoryPanel,true);
    }

    Vector2 PanelPoint(Vector2 screen) =>
        RuntimePanelUtils.ScreenToPanel(layer.panel,new Vector2(screen.x,Screen.height-screen.y));

    public void Target(ResourceNode target, Vector3 screen)
    {
        var equipped = State.Slots[State.Selected].Kind;
        bool visible = !Open && target.Id != 0 && target.Tool == Item.None && screen.z > 0;
        Show(prompt,visible);
        if (!visible) return;
        var point = PanelPoint(screen);
        prompt.style.left = Mathf.Clamp(point.x,125,layer.resolvedStyle.width-125);
        prompt.style.top = Mathf.Max(38,point.y-16);
        if (promptId == target.Id && promptTool == equipped) return;
        promptId = target.Id;
        promptTool = equipped;
        prompt.text = target.Loot != 0
            ? $"<color=#FFC443>[{WoodlandBinds.Short(WoodlandAction.Interact)}]</color> Beutel"
            : $"<color=#FFC443>[{WoodlandBinds.Short(WoodlandAction.Interact)}]</color> {Name(target.Yield.Kind)}";
    }

    public void Update(bool interactive, Vector3 position, float yaw)
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        bool input = interactive && Application.isFocused && keyboard != null;
        if (input && !Hud.Dead && !Open && WoodlandBinds.Pressed(WoodlandAction.Build))
            Build.SetOpen(!Build.Open);
        // Same scale as the closed hotbar, so opening the bag does not resize or move it.
        float fit = Build.Open ? Mathf.Min(Screen.width/1140f,Screen.height/690f) :
            Mathf.Min(Screen.width/760f,Screen.height/500f);
        float scale = Mathf.Min(Mathf.Clamp(Screen.height/900f,1,2),fit);
        if (panel.scale != scale) panel.scale = scale;
        Hud.SetDebug(Overlay.Open);
        Hud.Update(position,yaw,Open,Screen.width/scale,Build.Open);
        layer.EnableInClassList("dead",Hud.Dead);
        craft.UpdateProgress();
        if (Hud.Dead)
        {
            if (Open) SetOpen(false);
            Show(prompt,false);
            if (input && WoodlandBinds.Pressed(WoodlandAction.Respawn))
                Request(BagAction.Respawn);
            return;
        }
        if (State.Slots.Length == 0) return;
        if (input && (WoodlandBinds.Pressed(WoodlandAction.Inventory) || (Open && keyboard.escapeKey.wasPressedThisFrame)))
            SetOpen(!Open);
        UpdateLootCast();
        if (State.LootCastDuration > 0)
        {
            previous = drag = -1;
            return;
        }
        int over = -1;
        bool craftClick = false;
        bool accessoryOver = false;
        var pointer = default(Vector2);
        if (Open && mouse != null && !Overlay.BlocksPointer)
        {
            pointer = PanelPoint(mouse.position.ReadValue());
            accessoryOver = inspectedWeapon >= 0 && accessoryCell.worldBound.Contains(pointer);
            accessoryCell.EnableInClassList("hovered",accessoryOver);
            bool bench = WoodlandBuildCatalog.Workbench(State.Station);
            bool fire = WoodlandBuildCatalog.Hearth(State.Station);
            bool kiln = WoodlandBuildCatalog.Furnace(State.Station);
            if (State.Chest == 0 || bench)
            {
                craft.Hover(pointer);
                if (input && mouse.leftButton.wasPressedThisFrame && craft.Press(pointer,out var recipe))
                {
                    previous = drag = -1;
                    craftClick = true;
                    var queued = craft.Pull();
                    if (queued != Item.None) Request(BagAction.Craft,(int)queued);
                }
            }
            if (fire)
            {
                fireToggle.EnableInClassList("hovered",fireToggle.worldBound.Contains(pointer));
                if (input && mouse.leftButton.wasPressedThisFrame && fireToggle.worldBound.Contains(pointer))
                {
                    previous = drag = -1;
                    craftClick = true;
                    Build.Request(new SiteRequest { Id = State.Chest, Action = SiteAction.Toggle });
                }
                for (int i=0; i<WoodlandHearth.Size; i++)
                    if (fireCells[i].worldBound.Contains(pointer)) { over = WoodlandChest.Start+i; break; }
            }
            if (kiln)
            {
                for (int i=0; i<WoodlandFurnace.Size; i++)
                    if (kilnCells[i].worldBound.Contains(pointer)) { over = WoodlandChest.Start+i; break; }
            }
            for (int i=0; i<State.Slots.Length; i++)
                if (over < 0 && i != Cursor && i < cells.Length && !((fire || kiln) && i > Cursor) && cells[i].worldBound.Contains(pointer))
                { over = i; break; }
            cells[Cursor].style.left = pointer.x-28;
            cells[Cursor].style.top = pointer.y-28;
        }
        if (hovered != over)
        {
            PaintHover(hovered,false);
            PaintHover(over,true);
            hovered = over;
        }
        PaintHoverName();
        var held = State.Slots[Cursor];
        if (!input || Build.Open || !Open && WoodlandBinds.Pressed(WoodlandAction.Build)) { drag = -1; return; }
        int slot = PressedSlot();
        if (over < Size && slot >= 0)
            Request(over >= 0 ? BagAction.Swap : BagAction.Select,Mathf.Max(0,over),slot);
        if (WoodlandBinds.Pressed(WoodlandAction.Drop))
        {
            int source = !Open ? State.Selected : held.Count > 0 ? Cursor : over;
            if (source >= 0 && source <= Cursor)
            {
                WoodlandAudio.Current?.Play("Drop");
                Request(WoodlandBinds.CtrlHeld ? BagAction.DropStack : BagAction.Drop,source);
            }
        }
        if (!Open || mouse == null || Overlay.BlocksPointer) return;
        if (State.Chest != 0 && !WoodlandBuildCatalog.Workbench(State.Station))
        {
            var button = WoodlandBuildCatalog.Hearth(State.Station) ? fireTakeAll : WoodlandBuildCatalog.Furnace(State.Station) ? kilnTakeAll : takeAll;
            bool onButton = button.worldBound.Contains(pointer);
            button.EnableInClassList("hovered",onButton);
            if (keyboard.rKey.wasPressedThisFrame || onButton && mouse.leftButton.wasPressedThisFrame)
            {
                previous = drag = -1;
                Request(BagAction.TakeAll);
                return;
            }
        }
        if (keyboard.sKey.wasPressedThisFrame && over >= 0 && over < Size && held.Count == 0)
        {
            var stack = State.Slots[over];
            if (WoodlandInventory.SalvageYield(stack,salvageRecipes?.FindAny((int)stack.Kind)).Count > 0)
            {
                previous = drag = -1;
                Request(BagAction.Salvage,over);
                return;
            }
        }
        // The carried stack follows the pointer. Letting go outside the window drops it.
        bool outside = over < 0 && !inventory.worldBound.Contains(pointer);
        if (accessoryOver && mouse.leftButton.wasPressedThisFrame)
        {
            previous = drag = -1;
            if (held.Count > 0 || State.Slots[inspectedWeapon].Accessory != Item.None)
                Request(BagAction.Accessory,inspectedWeapon);
            else accessoryStatus.text = "Noch kein Zubehör eingesetzt";
            return;
        }
        if (accessoryOver && mouse.leftButton.wasReleasedThisFrame && drag >= 0)
        {
            Request(BagAction.Accessory,inspectedWeapon);
            previous = drag = -1;
            return;
        }
        if (!craftClick && over >= 0 && mouse.leftButton.wasPressedThisFrame)
        {
            bool gather = over < Size && previous == over && Time.unscaledTime-lastClick < .32f;
            bool lift = !WoodlandBinds.ShiftHeld && !gather && held.Count == 0 && State.Slots[over].Count > 0;
            drag = previous = lift ? over : -1;
            lastClick = Time.unscaledTime;
            Request(WoodlandBinds.ShiftHeld ? BagAction.Transfer : gather ? BagAction.Gather : BagAction.Click,over);
        }
        if (mouse.leftButton.wasReleasedThisFrame)
        {
            if (drag >= 0 && over >= 0 && drag != over) { Request(BagAction.Click,over); previous = -1; }
            else if (outside && (drag >= 0 || held.Count > 0))
            {
                Request(BagAction.DropStack,Cursor);
                previous = -1;
            }
            drag = -1;
        }
        if (mouse.rightButton.wasPressedThisFrame)
        {
            previous = -1;
            if (held.Count == 0 && IsWeaponSlot(over)) InspectWeapon(over == inspectedWeapon ? -1 : over);
            else if (over >= 0) Request(BagAction.Split,over);
            else if (outside && held.Count > 0) Request(BagAction.Drop,Cursor);
        }
    }

    void PaintHover(int index, bool on)
    {
        if (index < 0) return;
        int slot = index-WoodlandChest.Start;
        if (WoodlandBuildCatalog.Hearth(State.Station) && (uint)slot < WoodlandHearth.Size)
            fireCells[slot].EnableInClassList("hovered",on);
        else if (WoodlandBuildCatalog.Furnace(State.Station) && (uint)slot < WoodlandFurnace.Size)
            kilnCells[slot].EnableInClassList("hovered",on);
        else if (index < cells.Length) cells[index].EnableInClassList("hovered",on);
    }

    VisualElement HoverCell(int index)
    {
        if (index < 0) return null;
        int slot = index-WoodlandChest.Start;
        if (WoodlandBuildCatalog.Hearth(State.Station) && (uint)slot < WoodlandHearth.Size)
            return fireCells[slot];
        if (WoodlandBuildCatalog.Furnace(State.Station) && (uint)slot < WoodlandFurnace.Size)
            return kilnCells[slot];
        return index < cells.Length ? cells[index] : null;
    }

    void PaintHoverName()
    {
        var cell = HoverCell(hovered);
        bool filled = hovered >= 0 && hovered < State.Slots.Length && State.Slots[hovered].Count > 0;
        string title = filled ? Name(State.Slots[hovered].Kind) : "";
        bool visible = Open && cell != null && title.Length > 0;
        Show(hoverName,visible);
        if (!visible) return;
        hoverName.text = title+(IsWeaponSlot(hovered) ? "  ·  Rechtsklick: Zubehör" : "");
        if (State.Slots[hovered].Kind == Item.Laser) hoverName.text += "\nZielen: 50 % weniger Streuung";
            if (WoodlandFarming.Seed(State.Slots[hovered].Kind)) hoverName.text += "\nAuf der Hotbar auswählen, dann am Beet F drücken";
            if (State.Slots[hovered].Kind == Item.Fertilizer) hoverName.text += "\nOptional: doppelte Wachstumsgeschwindigkeit";
            if (State.Slots[hovered].Kind == Item.Corn) hoverName.text += "\nSättigung: 5 Minuten";
        if (hovered < Size)
        {
            var stack=State.Slots[hovered];
            var yields=WoodlandInventory.SalvageYield(stack,salvageRecipes?.FindAny((int)stack.Kind));
            if (yields.Count > 0)
            {
                var parts=new System.Collections.Generic.List<string>();
                foreach(var value in yields) parts.Add($"{value.Count}x {Name(value.Kind)}");
                if (stack.Accessory != Item.None) parts.Add(Name(stack.Accessory));
                if (WoodlandArms.MagItem(stack.Kind) && stack.Fill>0) parts.Add($"{stack.Fill}x {Name(WoodlandArms.AmmoOf(stack.Kind))}");
                hoverName.text += "\n[S] Zerlegen: " + string.Join(", ",parts);
            }
        }
        var bound = cell.worldBound;
        hoverName.style.left = Mathf.Clamp(bound.center.x,80,layer.resolvedStyle.width-80);
        hoverName.style.top = Mathf.Max(28,bound.yMin-6);
    }
}
