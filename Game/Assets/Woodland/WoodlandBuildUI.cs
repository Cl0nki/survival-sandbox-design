using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static WoodlandBagUI;
using static WoodlandWire;

sealed class WoodlandBuildUI
{
    sealed class Page
    {
        public readonly BuildTab? Tab;
        public readonly VisualElement Row = new() { pickingMode = PickingMode.Ignore };
        public readonly List<(VisualElement Cell, VisualElement Host, Page Next, SiteKind Kind, SiteAction? Edit, bool Demolish, Label Number)> Slots = new();
        public readonly List<int> Shown = new();

        public Page(BuildTab? tab = null)
        {
            Tab = tab;
            Row.AddToClassList(tab.HasValue ? "build-stack" : "row");
            Show(Row,!tab.HasValue);
        }

        public void Slot(string label, string icon, Page next = null,
            SiteKind kind = SiteKind.None, SiteAction? edit = null, bool demolish = false)
        {
            // Anchor each stack to its own column so resizing never shifts it off its category.
            var parent = Row;
            VisualElement host = null;
            if (next != null)
            {
                parent = Add<VisualElement>(Row,"build-column");
                parent.Add(next.Row);
                host = parent;
            }
            var cell = Add<VisualElement>(parent,"slot");
            cell.AddToClassList("build-slot");
            var image = Add<Image>(cell,"build-icon");
            image.image = Resources.Load<Texture2D>("WoodlandBuild/"+icon);
            if (!image.image) Debug.LogError("Missing build icon: "+icon);
            Add<Label>(cell,"build-name").text = label;
            var number = Add<Label>(cell,"number");
            number.text = ((Slots.Count+1)%10).ToString();
            Slots.Add((cell,host ?? cell,next,kind,edit,demolish,number));
            Shown.Add(Slots.Count-1);
        }

        public (VisualElement Cell, VisualElement Host, Page Next, SiteKind Kind, SiteAction? Edit, bool Demolish, Label Number) At(int visible) =>
            Slots[Shown[visible]];

        public void Filter(System.Func<SiteKind, SiteAction?, bool, bool> show)
        {
            Shown.Clear();
            for (int i=0; i<Slots.Count; i++)
            {
                var slot = Slots[i];
                bool visible = show(slot.Kind,slot.Edit,slot.Demolish);
                Show(slot.Host,visible);
                if (!visible) slot.Cell.RemoveFromClassList("hovered");
                else
                {
                    slot.Number.text = ((Shown.Count+1)%10).ToString();
                    Shown.Add(i);
                }
            }
        }

        public int Hover(Vector2 pos)
        {
            int hovered = -1;
            for (int i=0; i<Shown.Count; i++)
            {
                var cell = At(i).Cell;
                bool over = cell.worldBound.Contains(pos);
                cell.EnableInClassList("hovered",over);
                if (over) hovered = i;
            }
            return hovered;
        }
    }

    readonly WoodlandWorld world;
    readonly WoodlandCampArt art;
    readonly WoodlandStructures solids;
    readonly System.Action<SiteRequest> send;
    readonly VisualElement layer, panel;
    readonly Label target;
    readonly Page categories;
    readonly List<Page> stacks = new();
    Page page;
    bool ownsFlag;
    SiteAction? edit;
    readonly WoodlandBagUI bag;
    SiteKind selected;
    bool demolish;
    byte rotation;
    bool drawing;
    byte flip;
    Vector3 drawFrom;
    readonly List<WoodlandSites.Site> strokeSites = new();
    readonly List<WoodlandSites.FenceMark> stroke = new();
    public bool Open { get; private set; }
    internal BuildTab? OpenTab => page.Tab;
    internal bool HasSelection => selected != SiteKind.None || edit.HasValue || demolish;
    internal bool HoldsFlag => ownsFlag;
    internal SiteKind Picked => selected;
    internal int OfferCount => page.Shown.Count;
    bool EditingWalls => edit.HasValue || demolish || OpenTab == BuildTab.Walls;
    public readonly Dictionary<int,WoodlandSites.Site> Sites = new();
    public SiteResult? Reply { get; private set; }

    public WoodlandBuildUI(WoodlandWorld world, WoodlandBagUI bag, VisualElement layer,
        System.Action<SiteRequest> send)
    {
        this.world = world;
        this.send = send;
        this.layer = layer;
        this.bag = bag;
        art = new WoodlandCampArt(world);
        solids = new WoodlandStructures(world);
        panel = Add<VisualElement>(layer,"bag");
        panel.AddToClassList("build-panel");
        categories = new Page();
        panel.Add(categories.Row);

        void Category(BuildTab tab, string name, string icon)
        {
            var items = new Page(tab);
            if (tab == BuildTab.Walls)
            {
                void Wall(SiteAction action, string label) =>
                    items.Slot(label,action.ToString(),edit:action);
                Wall(SiteAction.FitDoor,"Tür einsetzen");
                Wall(SiteAction.FitGlass,"Glas einsetzen");
                Wall(SiteAction.FitBars,"Gitter einsetzen");
                Wall(SiteAction.RemoveInsert,"Einsatz entfernen");
            }
            foreach (var piece in WoodlandBuildCatalog.Pieces)
                if (piece.Tab == tab)
                    items.Slot(Caption(piece),piece.Kind.ToString(),kind:piece.Kind);
            stacks.Add(items);
            categories.Slot(name,icon,items);
        }
        var flag = WoodlandBuildCatalog.Get(SiteKind.Flag);
        categories.Slot(Caption(flag),flag.Kind.ToString(),kind:flag.Kind);
        Category(BuildTab.Parts,"Rohbau","House");
        Category(BuildTab.Walls,"Türen & Fenster","Openings");
        Category(BuildTab.Stairs,"Treppen","StraightStair");
        Category(BuildTab.Furniture,"Einrichtung","BedA");
        Category(BuildTab.Storage,"Lager","WoodBarrel");
        Category(BuildTab.Lighting,"Feuer & Licht","Fire");
        Category(BuildTab.Fences,"Zäune & Tore","Gate");
        Category(BuildTab.Defense,"Barrikaden","Barricade05");
        categories.Slot("Aufrüsten","Upgrade",edit:SiteAction.Upgrade);
        categories.Slot("Abreißen","Demolish",demolish:true);
        target = Add<Label>(layer,"site-target");
        Show(target,false);
        SetOpen(false);
    }

    static string Title(SiteKind kind) => WoodlandBuildCatalog.TryGet(kind,out var piece) ? piece.Title : "Bauteil";

    // Keep line breaks on the narrow buttons out of the world prompts.
    static string Caption(BuildPiece piece) => piece.Kind switch {
        SiteKind.Flag => "Fundament\nmit Flagge",
        SiteKind.Floor => "Fundament",
        SiteKind.WallDoor => "Wand mit\nTür",
        SiteKind.WallWindow => "Wand mit\nFenster",
        SiteKind.StraightStair => "Treppe",
        SiteKind.Gate => "Palisaden-\ntor",
        SiteKind.WoodCrate => "Lange\nLagerkiste",
        SiteKind.Barricade15 => "Holz-\nbarriere",
        SiteKind.Cupboard => "Küchen-\nschrank",
        SiteKind.Cabinet => "Unter-\nschrank",
        SiteKind.FloorCabinetA => "Wand-\nschrank",
        SiteKind.SandbagsA => "Sandsack-\nstapel",
        _ => piece.Title
    };

    public void SetOpen(bool open)
    {
        Open = open;
        WoodlandAudio.Current?.HearBuildOpen(open);
        layer.EnableInClassList("building",open);
        Show(panel,open);
        RefreshOffers();
        SetPage(categories);
    }

    bool HoldsOwnFlag()
    {
        foreach (var site in Sites.Values)
            if (site.Owner != 0 && site.Data.Kind == SiteKind.Flag) return true;
        return false;
    }

    void RefreshOffers()
    {
        bool owns = HoldsOwnFlag();
        categories.Filter((kind,edit,demolish) => owns ? kind != SiteKind.Flag : kind == SiteKind.Flag);
        foreach (var stack in stacks)
            stack.Filter((kind,_,_) => kind != SiteKind.Flag);
        if (owns == ownsFlag) return;
        ownsFlag = owns;
        if (!Open) return;
        if (!owns || selected == SiteKind.Flag) SetPage(categories);
        else PaintCategories();
    }

    void SetPage(Page next, SiteKind kind = SiteKind.None, SiteAction? change = null)
    {
        if (page != null)
        {
            if (page != categories) Show(page.Row,false);
            foreach (var slot in page.Slots) slot.Cell.RemoveFromClassList("hovered");
        }
        page = next;
        Show(page.Row,true);
        if (Open) panel.BringToFront();
        Select(kind,change);
        PaintCategories();
    }

    void PaintCategories()
    {
        foreach (var slot in categories.Slots)
            slot.Cell.EnableInClassList("active",slot.Next == page || demolish && slot.Demolish ||
                slot.Edit == SiteAction.Upgrade && edit == SiteAction.Upgrade ||
                slot.Kind != SiteKind.None && slot.Kind == selected);
    }

    // Number keys address the open stack; the category row remains clickable.
    internal bool Choose(int key)
    {
        if (key == 9 && page != categories)
        {
            SetPage(categories);
            return true;
        }
        if (key < 0 || key >= page.Shown.Count) return false;
        var slot = page.At(key);
        if (slot.Demolish)
        {
            SetPage(categories);
            ArmDemolish();
            return true;
        }
        if (slot.Edit == SiteAction.Upgrade)
        {
            SetPage(categories);
            Select(SiteKind.None,SiteAction.Upgrade);
            PaintCategories();
            return true;
        }
        // Picking a tool collapses the stack but keeps the tool active in the world.
        SetPage(slot.Next ?? categories,slot.Kind,slot.Edit);
        return true;
    }

    void ArmDemolish()
    {
        selected = SiteKind.None;
        edit = null;
        demolish = true;
        rotation = 0;
        drawing = false;
        flip = 0;
        art.Preview(SiteKind.None,default,0,false);
        PaintCategories();
    }

    void Select(SiteKind kind, SiteAction? change = null)
    {
        selected = kind;
        edit = change;
        demolish = false;
        rotation = 0;
        drawing = false;
        flip = 0;
        art.Preview(SiteKind.None,default,0,false);
    }

    public void Request(SiteRequest request)
    {
        Reply = null;
        send(request);
    }

    public void Accept(SiteUpdate msg)
    {
        bool existingPlanter = msg.Data.Planter && msg.Data.Complete && Sites.TryGetValue(msg.Data.Id,out var prior)
            && prior.Data.Planter && prior.Data.Complete;
        if (msg.Data.Kind == SiteKind.None) Sites.Remove(msg.Data.Id);
        else Sites[msg.Data.Id] = new WoodlandSites.Site { Owner = msg.Mine, Data = msg.Data };
        RefreshOffers();
        art.Accept(msg.Data,msg.Mine != 0);
        if (existingPlanter) return; // Growth does not change the bed's collider.
        if (msg.Data.Kind == SiteKind.None || !msg.Data.Complete) solids.Remove(msg.Data.Id);
        else if (msg.Data.Kind == SiteKind.Deck) solids.Deck(msg.Data,Sites.Values);
        else
        {
            solids.Build(msg.Data);
            solids.Toggle(msg.Data);
        }
        if (msg.Data.Complete && msg.Data.Stair && !msg.Data.WalkStair) RefreshStairDecks(msg.Data);
        Physics.SyncTransforms();
    }

    void RefreshStairDecks(SiteData stair)
    {
        foreach (var site in Sites.Values)
        {
            var deck = site.Data;
            if (deck.Kind != SiteKind.Deck || deck.Grid != stair.Grid || deck.Level != stair.Level+1) continue;
            solids.Deck(deck,Sites.Values);
        }
    }

    int Held(Item kind)
    {
        int count = 0;
        var slots = bag.State.Slots;
        for (int i=0; i<slots.Length; i++)
            if (slots[i].Kind == kind) count += slots[i].Count;
        return count;
    }

    static string Message(SiteResult result) => result switch {
        SiteResult.Planned => "Bauplan gesetzt",
        SiteResult.Paid => "Material eingezahlt",
        SiteResult.Completed => "Bau abgeschlossen",
        SiteResult.Missing => "Kein passendes Material",
        SiteResult.Cancelled => "Plan abgebrochen · Material liegt am Bauplatz",
        SiteResult.Refunded => "Andere Baufläche · Plan entfernt, Material liegt am Bauplatz",
        SiteResult.Outside => "Eigene Baufläche erforderlich",
        SiteResult.Conflict => "Bauflächen brauchen 10 m Abstand",
        SiteResult.HasFlag => "Nur ein Fahnenfundament gleichzeitig",
        SiteResult.Blocked => "Bauplatz versperrt",
        SiteResult.TooFar => "Zu weit entfernt",
        SiteResult.Moving => "Zum Bauen stehen bleiben",
        SiteResult.NotOwner => "Fremder Bauplan",
        SiteResult.NeedFloor => "Fertige Fundamentkante anvisieren",
        SiteResult.Opened => "Tür geöffnet",
        SiteResult.Closed => "Tür geschlossen",
        SiteResult.ChestOpened => "Truhe geöffnet",
        SiteResult.HearthOpened => "Feuer geöffnet",
        SiteResult.FurnaceOpened => "Hochofen geöffnet",
        SiteResult.NeedOpen => "Hochofen nur draußen aufstellen",
        SiteResult.Planted => "Saat eingepflanzt",
        SiteResult.Fertilized => "Gedüngt – Wachstum doppelt so schnell",
        SiteResult.Harvested => "Ernte und Samen erhalten",
        SiteResult.CropGrowing => "Pflanze wächst bereits mit Dünger",
        SiteResult.NeedSeed => "Samen auf der Hotbar auswählen",
        SiteResult.NeedFertilizer => "Optional: Dünger auf der Hotbar auswählen",
        SiteResult.CropFull => "Kein Platz für Ernte und Samen",
        SiteResult.NeedFence => "Fertigen Zaun anvisieren",
        SiteResult.NeedWalkway => "Fertigen Wehrgang anvisieren",
        SiteResult.BenchOpened => "Werkbank geöffnet",
        SiteResult.Lit => "Feuer angezündet",
        SiteResult.Doused => "Feuer gelöscht",
        SiteResult.BedSet => "Schlafsack als Startpunkt gesetzt",
        SiteResult.BedBlocked => "Schlafsack belegt · Neustart an der Lichtung",
        SiteResult.Obstructed => "Nicht erreichbar",
        SiteResult.NeedRoom => "Zuerst den Raum schließen",
        SiteResult.NeedLanding => "Treppe zum Nachbardach ausrichten",
        SiteResult.NeedOutside => "Freies Außenfundament wählen",
        SiteResult.HeightLimit => "Maximal vier Geschosse",
        SiteResult.WallChanged => "Wand geändert",
        SiteResult.Repaired => "Wand verschlossen",
        SiteResult.NeedSolid => "Wand ohne Öffnung auswählen",
        SiteResult.NeedDoorway => "Leere Türöffnung auswählen",
        SiteResult.NeedWindow => "Leere Fensteröffnung auswählen",
        SiteResult.NeedInsert => "Tür, Glasscheibe oder Gitter auswählen",
        SiteResult.NeedEmpty => "Leere Öffnung auswählen",
        SiteResult.Marked => "Zum Abreißen markiert",
        SiteResult.Unmarked => "Markierung entfernt",
        SiteResult.Demolished => "Abgerissen · halbe Ressourcen im Inventar",
        SiteResult.NeedMark => "Zuerst mit "+WoodlandBinds.Short(WoodlandAction.Fire)+" markieren",
        SiteResult.Upgraded => "Aufgerüstet",
        SiteResult.NeedWall => "Fertige Wand anvisieren",
        SiteResult.AlreadyUpgraded => "Bereits aufgerüstet",
        SiteResult.NeedUpgrade => "Fertige Holzwand, Fundament, Holztreppe oder Zaun anvisieren",
        _ => "Bauplan nicht mehr verfügbar"
    };

    public void Accept(SiteReply msg)
    {
        Reply = msg.Result;
        if (msg.Result is SiteResult.WallChanged or SiteResult.Repaired && !WoodlandBuildCatalog.Wall(selected) &&
            !demolish && edit != SiteAction.Upgrade)
            Select(SiteKind.None);
        else if (msg.Result == SiteResult.Planned && selected != SiteKind.Floor && !WoodlandBuildCatalog.Wall(selected) &&
            WoodlandBuildCatalog.Get(selected).Cells.x == 0 && selected is not (SiteKind.Walkway or SiteKind.Ladder or SiteKind.StraightStair))
            Select(SiteKind.None);
    }

    Vector2 PanelPoint(Vector2 screen) => RuntimePanelUtils.ScreenToPanel(layer.panel,
        new Vector2(screen.x,Screen.height-screen.y));

    void ShowTarget(Camera camera, Vector3 point, string text)
    {
        var screen = camera.WorldToScreenPoint(point);
        if (screen.z <= 0) return;
        var pos = PanelPoint(screen);
        target.style.left = Mathf.Clamp(pos.x,24,layer.resolvedStyle.width-24);
        target.style.top = Mathf.Clamp(pos.y-12,24,layer.resolvedStyle.height-24);
        target.text = text;
        Show(target,true);
    }

    void Place(Camera camera, Vector3 player, Vector2 mouse, bool click, Keyboard key,
        WoodlandGathering gathering)
    {
        bool fence = WoodlandBuildCatalog.FenceLine(selected);
        bool walkway = WoodlandBuildCatalog.Walkway(selected);
        bool wall = WoodlandBuildCatalog.Wall(selected);
        bool floor = WoodlandBuildCatalog.FloorFill(selected);
        bool line = WoodlandBuildCatalog.DragPlace(selected);
        bool release = WoodlandBinds.Released(WoodlandAction.Fire);
        if (!line || !WoodlandBinds.Held(WoodlandAction.Fire) && !release) drawing = false;
        var ray = camera.ScreenPointToRay(mouse);
        var aim = player;
        for (int i=0; i<4; i++)
        {
            if (!new Plane(Vector3.up,aim).Raycast(ray,out float distance)) return;
            aim = ray.GetPoint(distance);
            aim.y = world.Surface(aim.x,aim.z,player.y);
        }
        if (line && click) { drawing = true; drawFrom = aim; flip = 0; }
        float span = !line ? 0 : wall || floor ? WoodlandGrid.Size : WoodlandBuildCatalog.Get(selected).Footprint.x*2f;
        var drag = aim-drawFrom;
        drag.y = 0;
        bool stretch = drawing && drag.sqrMagnitude >= span*span*.25f;
        if (stretch && WoodlandBinds.Pressed(WoodlandAction.Reload))
        {
            if (walkway) rotation = (byte)((rotation+4)%8);
            else if (fence) flip = (byte)((flip+4)%8);
        }
        else if (selected != SiteKind.Floor && !WoodlandBuildCatalog.Wall(selected) && WoodlandBinds.Pressed(WoodlandAction.Reload))
        {
            bool walkStair = false;
            if (selected == SiteKind.StraightStair)
            {
                var peek = aim;
                peek.y = world.Surface(aim.x,aim.z,player.y);
                walkStair = WoodlandSites.Layout(Sites.Values,1,selected,peek,rotation,out var peekPlan,world.Ground) == SiteResult.Planned &&
                    peekPlan.WalkStair;
            }
            int step = walkway || walkStair ? 4 : new SiteData { Kind = selected }.Stair || WoodlandBuildCatalog.Get(selected).Cells.x > 0 ? 2 : 1;
            rotation = (byte)((rotation+8+(WoodlandBinds.ShiftHeld ? -step : step))%8);
        }
        if (line)
        {
            var from = drawing ? drawFrom : aim;
            if (walkway)
                WoodlandWalkway.Stroke(Sites.Values,1,from,aim,rotation,player,strokeSites,stroke,world.Ground);
            else if (wall)
                WoodlandSites.WallStroke(Sites.Values,1,selected,from,aim,rotation,player,strokeSites,stroke,world.Ground);
            else if (floor)
                WoodlandSites.FloorStroke(Sites.Values,1,from,aim,player,strokeSites,stroke,world.Ground);
            else
                WoodlandSites.FenceStroke(Sites.Values,1,selected,from,aim,rotation,flip,player,strokeSites,stroke,world.Ground);
            ClipStroke(player,gathering,!floor);
            art.PreviewLine(selected,stroke);
            int ready = 0;
            var fault = SiteResult.Planned;
            foreach (var mark in stroke)
            {
                if (mark.Result == SiteResult.Planned) ready++;
                else if (fault == SiteResult.Planned) fault = mark.Result;
                if (!floor && mark.Result != SiteResult.Planned) break;
            }
            var shown = stroke.Count > 0 ? stroke[stroke.Count-1].Plan.Point : aim;
            string draw = floor ? "Reihe oder Fläche setzen" : "Reihe setzen";
            string text = ready == 0 ? $"<color=#FF9988>{Message(fault)}</color>" :
                !drawing ? $"<color=#9AE6B1>Ziehen</color>   {draw}" :
                $"<color=#9AE6B1>Loslassen</color>   {(ready == 1 ? "Plan setzen" : $"{ready} Pläne setzen")}";
            ShowTarget(camera,shown+Vector3.up*.8f,text);
            if (release && drawing)
            {
                if (stretch && stroke.Count > 0) rotation = walkway || wall || floor ? rotation : stroke[0].Turn;
                drawing = false;
                foreach (var mark in stroke)
                {
                    if (mark.Result != SiteResult.Planned)
                    {
                        if (floor) continue;
                        break;
                    }
                    var place = walkway ? mark.Aim : mark.Plan.Point;
                    Request(new SiteRequest {
                        Action = SiteAction.Place, Kind = selected,
                        Point = new Vector2(place.x,place.z), Rotation = walkway ? rotation : mark.Turn
                    });
                }
            }
            return;
        }
        var xz = new Vector2(aim.x,aim.z);
        bool ground = world.BuildGround(xz,selected,rotation,player.y,out var anchor);
        var result = WoodlandSites.Layout(Sites.Values,1,selected,ground ? anchor : aim,rotation,out var plan,world.Ground);
        var point = plan.Point;
        if (plan.DistanceSquared(player) > WoodlandSites.PlaceReach*WoodlandSites.PlaceReach) result = SiteResult.TooFar;
        else if (!ground || !world.Fits(plan))
            result = SiteResult.Blocked;
        else foreach (var node in gathering.Nodes.Values)
            if (node.Tool != Item.None && plan.ObstacleBlocks(node.Position))
            {
                result = SiteResult.Blocked;
                break;
            }
        bool valid = result == SiteResult.Planned;
        WoodlandSites.Site replace = null;
        if (valid && plan.Edge)
            foreach (var site in Sites.Values)
                if (WoodlandSites.CanReplace(site,1,plan)) { replace = site; break; }
        if (!WoodlandBuildCatalog.Wall(selected) || result != SiteResult.NeedFloor)
        {
            if (replace != null)
            {
                art.Preview(SiteKind.None,default,0,false);
                var next = replace.Data;
                next.Kind = selected;
                next.Wall = WoodlandBuildCatalog.Frame(selected);
                next.Open = 0;
                art.PreviewWall(next);
            }
            else art.Preview(selected,point,plan.Rotation,valid,!plan.WalkStair && plan.Kind == SiteKind.StraightStair && plan.Room == 0,plan);
        }
        else art.Preview(SiteKind.None,default,0,false);
        ShowTarget(camera,point+Vector3.up*.8f,valid ?
            $"<color=#9AE6B1>{WoodlandBinds.Short(WoodlandAction.Fire)}</color>   {(replace != null ? "Wand ersetzen" : "Plan setzen")}" :
            $"<color=#FF9988>{Message(result)}</color>");
        if (click && valid)
            Request(new SiteRequest { Action = SiteAction.Place, Kind = selected, Point = xz, Rotation = rotation });
    }

    void ClipStroke(Vector3 player, WoodlandGathering gathering, bool stop = true)
    {
        for (int i=0; i<stroke.Count; i++)
        {
            var mark = stroke[i];
            if (mark.Result != SiteResult.Planned)
            {
                if (!stop) continue;
                if (i+1 < stroke.Count) stroke.RemoveRange(i+1,stroke.Count-(i+1));
                return;
            }
            var xz = new Vector2(mark.Plan.Point.x,mark.Plan.Point.z);
            bool open = world.BuildGround(xz,mark.Plan.Kind,mark.Turn,player.y,out _);
            bool blocked = !open || !world.Fits(mark.Plan);
            if (!blocked)
                foreach (var node in gathering.Nodes.Values)
                    if (node.Tool != Item.None && mark.Plan.ObstacleBlocks(node.Position))
                    {
                        blocked = true;
                        break;
                    }
            if (!blocked) continue;
            mark.Result = SiteResult.Blocked;
            stroke[i] = mark;
            if (!stop) continue;
            if (i+1 < stroke.Count) stroke.RemoveRange(i+1,stroke.Count-(i+1));
            return;
        }
    }

    void EditWall(Camera camera, Vector3 player, Vector2 pointer, SiteAction action, bool click)
    {
        // Hit the whole panel including its empty opening, from either side.
        var ray = camera.ScreenPointToRay(pointer);
        var bounds = new Bounds(new(0,1.4f,0),new(WoodlandGrid.Size,2.8f,.2f));
        WoodlandSites.Site best = null;
        float nearest = float.MaxValue;
        foreach (var site in Sites.Values)
        {
            var wall = site.Data;
            if (!wall.Edge || !wall.Complete || Mathf.Abs(wall.Point.y-player.y)>1.25f) continue;
            var inv = Quaternion.Inverse(wall.Basis);
            var local = new Ray(inv*(ray.origin-wall.Point),inv*ray.direction);
            if (!bounds.IntersectRay(local,out float distance) || distance >= nearest) continue;
            best = site;
            nearest = distance;
        }
        if (best == null) return;
        var data = best.Data;
        var result = WoodlandSites.EditWall(Sites.Values,data,action,out var next);
        if (best.Owner != 1) result = SiteResult.NotOwner;
        else if ((data.Point-player).sqrMagnitude > WoodlandSites.Reach*WoodlandSites.Reach) result = SiteResult.TooFar;
        else if (!WoodlandStructures.Sees(player,data)) result = SiteResult.Obstructed;
        bool valid = result is SiteResult.WallChanged or SiteResult.Repaired or SiteResult.Upgraded;
        string text = result == SiteResult.NotOwner ? "Fremde Wand" : Message(result);
        if (valid)
        {
            art.PreviewWall(next);
            text = action switch {
                SiteAction.CutDoor => "Türöffnung ausschneiden",
                SiteAction.CutWindow => "Fensteröffnung ausschneiden",
                SiteAction.FitDoor => "Tür einsetzen",
                SiteAction.FitGlass => "Glasscheibe einsetzen",
                SiteAction.FitBars => "Fenstergitter einsetzen",
                SiteAction.RemoveInsert => "Einsatz ausbauen",
                _ => "Verschließen"
            };
            if (click) Request(new SiteRequest { Id = data.Id, Action = action });
        }
        ShowTarget(camera,data.Point+Vector3.up*2.7f,valid ?
            $"<color=#9AE6B1>{WoodlandBinds.Short(WoodlandAction.Fire)}</color>   {text}" : $"<color=#FF9988>{text}</color>");
    }

    void EditUpgrade(Camera camera, Vector3 player, Vector2 pointer, bool click)
    {
        var ray = camera.ScreenPointToRay(pointer);
        var wallBounds = new Bounds(new(0,1.4f,0),new(WoodlandGrid.Size,2.8f,.2f));
        WoodlandSites.Site best = null;
        float nearest = float.MaxValue;
        foreach (var site in Sites.Values)
        {
            var piece = site.Data;
            if (!piece.Complete || !UpgradeAim(piece,player)) continue;
            if (!piece.Edge && !piece.Stair && !WoodlandBuildCatalog.Fence(piece.Kind) &&
                piece.Kind is not (SiteKind.Flag or SiteKind.Floor)) continue;
            var inv = Quaternion.Inverse(piece.Basis);
            var local = new Ray(inv*(ray.origin-piece.Point),inv*ray.direction);
            float distance;
            if (piece.Edge)
            {
                if (!wallBounds.IntersectRay(local,out distance)) continue;
            }
            else if (!WoodlandSites.UpgradeHit(piece,ray,out distance)) continue;
            if (distance >= nearest) continue;
            best = site;
            nearest = distance;
        }
        if (best == null) return;
        var foundation = WoodlandSites.FoundationUnder(Sites.Values,best);
        bool foundationShortcut = foundation != null && best.Owner == 1 &&
            (WoodlandBinds.ShiftHeld || best.Data.Grade != 0 && foundation.Data.Grade == 0);
        if (foundationShortcut) best = foundation;
        var data = best.Data;
        var result = WoodlandSites.EditUpgrade(data,out var next);
        if (best.Owner != 1) result = SiteResult.NotOwner;
        else if ((data.Point-player).sqrMagnitude > WoodlandSites.Reach*WoodlandSites.Reach) result = SiteResult.TooFar;
        else if (!WoodlandStructures.SeesUpgrade(player,best,Sites.Values)) result = SiteResult.Obstructed;
        bool valid = result == SiteResult.Upgraded;
        int cost = WoodlandBuildCatalog.UpgradeCost(data);
        var material = WoodlandBuildCatalog.UpgradeItem(data);
        string text = result == SiteResult.NotOwner ? (data.Edge ? "Fremde Wand" : "Fremdes Bauteil") : Message(result);
        if (result == SiteResult.AlreadyUpgraded && WoodlandBuildCatalog.Fence(data.Kind)) text = "Bereits Palisade";
        if (valid && WoodlandBuildCatalog.ChargeMaterials && Held(material) < cost)
        {
            valid = false;
            text = "Kein passendes Material";
        }
        if (valid)
        {
            art.PreviewUpgrade(next);
            text = WoodlandBuildCatalog.Fence(data.Kind) ? $"Palisade  ·  {cost} Holz" :
                data.Edge ? $"Steinwand  ·  {cost} Stein" :
                data.Stair ? $"Steintreppe  ·  {cost} Stein" :
                $"Steinfundament  ·  {cost} Stein";
            if (click) Request(new SiteRequest { Id = data.Id, Action = SiteAction.Upgrade });
        }
        if (foundation != null && !foundationShortcut)
            text += "   |   Shift: Fundament";
        ShowTarget(camera,DemolishLabel(data),valid ?
            $"<color=#9AE6B1>{WoodlandBinds.Short(WoodlandAction.Fire)}</color>   {text}" : $"<color=#FF9988>{text}</color>");
    }

    static bool UpgradeAim(SiteData piece, Vector3 player)
    {
        if (piece.Stair)
            return player.y >= piece.Point.y-1.25f && player.y <= piece.Point.y+WoodlandStairs.Rise+1.25f;
        return Mathf.Abs(piece.Point.y-player.y) <= 1.25f;
    }

    static Vector3 DemolishLabel(SiteData data)
    {
        float height = data.Edge ? 2.7f :
            data.Kind == SiteKind.Flag ? WoodlandGrid.FlagHeight :
            data.Floor ? 1.1f :
            Mathf.Clamp(WoodlandBuildCatalog.Height(data),.35f,2.4f);
        return data.Point+Vector3.up*height;
    }

    void Strip(Camera camera, Vector3 player, Vector2 pointer, bool click, Keyboard key)
    {
        var ray = camera.ScreenPointToRay(pointer);
        WoodlandSites.Site best = null;
        float nearest = float.MaxValue;
        foreach (var site in Sites.Values)
        {
            var piece = site.Data;
            if (Mathf.Abs(piece.Point.y-player.y) > 1.25f) continue;
            if (!WoodlandSites.DemolishHit(piece,ray,out float distance) || distance >= nearest) continue;
            best = site;
            nearest = distance;
        }
        if (best == null) return;
        var data = best.Data;
        SiteResult result = SiteResult.Marked;
        if (best.Owner != 1) result = SiteResult.NotOwner;
        else if ((data.Point-player).sqrMagnitude > WoodlandSites.Reach*WoodlandSites.Reach) result = SiteResult.TooFar;
        else if (!WoodlandStructures.Sees(player,data)) result = SiteResult.Obstructed;
        bool valid = result == SiteResult.Marked;
        string text = result == SiteResult.NotOwner ? (data.Edge ? "Fremde Wand" : "Fremdes Bauteil") : Message(result);
        if (valid)
        {
            if (data.Mark != 0)
            {
                text = $"<color=#FFC443>{WoodlandBinds.Short(WoodlandAction.Interact)}</color>   Abreißen    ·    <color=#9AE6B1>{WoodlandBinds.Short(WoodlandAction.Fire)}</color>   Markierung lösen";
                if (WoodlandBinds.Pressed(WoodlandAction.Interact))
                    Request(new SiteRequest { Id = data.Id, Action = SiteAction.Demolish });
                else if (WoodlandBinds.Pressed(WoodlandAction.CancelPlan) || click)
                    Request(new SiteRequest { Id = data.Id, Action = SiteAction.Mark });
            }
            else
            {
                text = $"<color=#9AE6B1>{WoodlandBinds.Short(WoodlandAction.Fire)}</color>   Zum Abreißen markieren";
                if (click) Request(new SiteRequest { Id = data.Id, Action = SiteAction.Mark });
            }
            ShowTarget(camera,DemolishLabel(data),text);
            return;
        }
        ShowTarget(camera,DemolishLabel(data),$"<color=#FF9988>{text}</color>");
    }

    // Return true when world interaction belongs to building rather than gathering.
    public bool Update(Camera camera, Vector3 player, bool interactive, WoodlandGathering gathering)
    {
        Show(target,false);
        var key = Keyboard.current;
        var mouse = Mouse.current;
        bool input = interactive && Application.isFocused && key != null && mouse != null;
        if (bag.Open || bag.Hud.Dead)
        {
            if (Open) SetOpen(false);
            input = false;
        }
        Vector2 pointer = input ? mouse.position.ReadValue() : default;
        bool uiClick = input && mouse.leftButton.wasPressedThisFrame && !bag.Overlay.BlocksPointer;
        bool click = input && WoodlandBinds.Pressed(WoodlandAction.Fire) && !bag.Overlay.BlocksPointer;
        bool consumed = false;
        if (input && Open)
        {
            if (WoodlandBinds.Pressed(WoodlandAction.Aim) || key.escapeKey.wasPressedThisFrame)
            {
                if (HasSelection) Select(SiteKind.None);
                else if (page != categories) SetPage(categories);
                else SetOpen(false);
                consumed = true;
            }
            else
            {
                var pos = PanelPoint(pointer);
                int category = categories.Hover(pos);
                int item = page == categories ? -1 : page.Hover(pos);
                consumed = panel.worldBound.Contains(pos) || page.Row.worldBound.Contains(pos);
                if (uiClick && category >= 0)
                {
                    var next = categories.At(category);
                    if (next.Demolish)
                    {
                        SetPage(categories);
                        ArmDemolish();
                    }
                    else if (next.Edit == SiteAction.Upgrade)
                    {
                        SetPage(categories);
                        Select(SiteKind.None,SiteAction.Upgrade);
                        PaintCategories();
                    }
                    else if (next.Kind != SiteKind.None) SetPage(categories,next.Kind);
                    else SetPage(next.Next == page ? categories : next.Next);
                    consumed = true;
                }
                else
                {
                    int pressed = uiClick && item >= 0 ? item : PressedSlot();
                    if (pressed >= 0)
                    {
                        Choose(pressed);
                        consumed = true;
                    }
                }
            }
        }
        art.Update(Open,player,camera.transform.position,Open && (EditingWalls || WoodlandBuildCatalog.Wall(selected)));
        if (!input || consumed)
        {
            if (drawing || consumed)
            {
                drawing = false;
                art.Preview(SiteKind.None,default,0,false);
            }
            return !input ? Open : true;
        }
        if (Open)
        {
            if (EditingWalls)
            {
                if (demolish) Strip(camera,player,pointer,click,key);
                else if (edit == SiteAction.Upgrade) EditUpgrade(camera,player,pointer,click);
                else if (edit.HasValue) EditWall(camera,player,pointer,edit.Value,click);
                return true;
            }
            if (selected != SiteKind.None)
            {
                Place(camera,player,pointer,click,key,gathering);
                return true;
            }
        }
        WoodlandSites.Site best = null;
        float score = float.MaxValue;
        foreach (var site in Sites.Values)
        {
            var data = site.Data;
            if (data.Complete && data.Mark == 0 && data.Wall != WallState.Door && !data.Gate && !data.Storage && !data.Bedroll && !data.Hearth && !data.Furnace && !data.Workbench && !data.Planter) continue;
            float distance = data.Complete ? (data.Point-player).sqrMagnitude : data.DistanceSquared(player);
            if (distance > WoodlandSites.Reach*WoodlandSites.Reach) continue;
            if (!WoodlandStructures.Sees(player,data)) continue;
            var screen = camera.WorldToScreenPoint(data.Point+Vector3.up*(data.Edge ? 1.1f : data.Kind == SiteKind.Bed ? .12f : .45f));
            float pixels = Vector2.Distance(pointer,screen);
            if ((!Open && pixels > 52) || pixels >= score) continue;
            score = pixels;
            best = site;
        }
        if (best == null) return Open;
        var plan = best.Data;
        if (plan.Demolishable && plan.Mark != 0)
        {
            ShowTarget(camera,plan.Edge ? plan.Point+Vector3.up*1.3f : DemolishLabel(plan),best.Owner == 1 ?
                $"<color=#FFC443>{WoodlandBinds.Short(WoodlandAction.Interact)}</color>   Abreißen" : plan.Edge ? "Fremde Wand" : "Fremdes Bauteil");
            if (best.Owner == 1 && WoodlandBinds.Pressed(WoodlandAction.Interact))
                Request(new SiteRequest { Id = plan.Id, Action = SiteAction.Demolish });
            return true;
        }
        if (plan.Complete && plan.Planter)
        {
            var slots = bag.State.Slots;
            Item held = slots.Length > 0 ? slots[bag.State.Selected].Kind : Item.None;
            string keyName = WoodlandBinds.Short(WoodlandAction.Interact);
            string label;
            if (best.Owner != 1) label = "Fremdes Beet";
            else if (plan.CropSeed == Item.None)
                label = WoodlandFarming.Seed(held) ? $"<color=#FFC443>{keyName}</color>   {WoodlandBagUI.Name(held)} pflanzen" : "Leeres Beet – Samen auswählen";
            else if (plan.CropProgress >= 1)
                label = $"<color=#FFC443>{keyName}</color>   {WoodlandBagUI.Name(WoodlandFarming.Crop(plan.CropSeed))} ernten";
            else
            {
                label = $"{WoodlandBagUI.Name(WoodlandFarming.Crop(plan.CropSeed))}  ·  {WoodlandFarming.Percent(plan.CropProgress)} %";
                if (plan.Fertilized != 0) label += "  ·  Gedüngt";
                else if (held == Item.Fertilizer) label += $"\n<color=#FFC443>{keyName}</color>   Düngen";
                else label += "\nDünger optional";
            }
            ShowTarget(camera,plan.Point+Vector3.up*.62f,label);
            if (best.Owner == 1 && WoodlandBinds.Pressed(WoodlandAction.Interact))
                Request(new SiteRequest { Id = plan.Id, Action = SiteAction.Use });
            return true;
        }
        if (plan.Complete && (plan.Storage || plan.Bedroll || plan.Hearth || plan.Furnace || plan.Workbench))
        {
            bool chest = plan.Storage;
            bool active = bag.State.Bed == plan.Id;
            string interact = WoodlandBinds.Short(WoodlandAction.Interact);
            string label = chest ? (plan.Kind == SiteKind.RobotWreck ? $"<color=#FFC443>{interact}</color>   Roboterwrack plündern" : world.Range && plan.Kind == SiteKind.WoodCrate ? $"<color=#FFC443>{interact}</color>   {CrateName(plan.Point)} öffnen" : $"<color=#FFC443>{interact}</color>   Lager öffnen") :
                plan.Hearth ? $"<color=#FFC443>{interact}</color>   Feuer öffnen" :
                plan.Furnace ? $"<color=#FFC443>{interact}</color>   Hochofen öffnen" :
                plan.Workbench ? $"<color=#FFC443>{interact}</color>   Werkbank öffnen" :
                best.Owner != 1 ? "Fremde Schlafstelle" : active ? "Startpunkt aktiv" :
                $"<color=#FFC443>{interact}</color>   Als Startpunkt setzen";
            float lift = chest || plan.Workbench ? .85f : plan.Furnace ? 1.05f : plan.Hearth ? .55f : .32f;
            ShowTarget(camera,plan.Point+Vector3.up*lift,label);
            if ((chest || plan.Hearth || plan.Furnace || plan.Workbench || best.Owner == 1 && !active) && WoodlandBinds.Pressed(WoodlandAction.Interact))
                Request(new SiteRequest { Id = plan.Id, Action = SiteAction.Use });
            return true;
        }
        if (plan.Complete && (plan.Edge || plan.Gate))
        {
            string label = plan.Open == 0 ? (plan.Gate ? "Tor öffnen" : "Tür öffnen") : (plan.Gate ? "Tor schließen" : "Tür schließen");
            ShowTarget(camera,plan.Point+Vector3.up*1.3f,best.Owner == 1 ?
                $"<color=#FFC443>{WoodlandBinds.Short(WoodlandAction.Interact)}</color>   {label}" : plan.Gate ? "Fremdes Tor" : "Fremde Tür");
            if (best.Owner == 1 && WoodlandBinds.Pressed(WoodlandAction.Interact))
                Request(new SiteRequest { Id = plan.Id, Action = SiteAction.Toggle });
            return true;
        }
        string name = Title(plan.Kind);
        string costs = !WoodlandBuildCatalog.ChargeMaterials ? "Kostenlos" :
            plan.WoodCost > 0 ? $"{plan.Wood}/{plan.WoodCost} Holz" : "";
        if (WoodlandBuildCatalog.ChargeMaterials && plan.OtherCost > 0)
        {
            if (costs.Length > 0) costs += "  ·  ";
            costs += $"{plan.Other}/{plan.OtherCost} " + (plan.Material == Item.Fibre ? "Fasern" : plan.Material == Item.Planter ? "Beet" : plan.Material == Item.WallTorch ? "Wandfackel" : "Stein");
        }
        string action = best.Owner == 1 ? $"<color=#FFC443>{WoodlandBinds.Short(WoodlandAction.Interact)}</color>   Fertigstellen    ·    <color=#FFC443>{WoodlandBinds.Short(WoodlandAction.CancelPlan)}</color>   Abbrechen" : "Fremder Bauplan";
        ShowTarget(camera,plan.Point+Vector3.up*.9f,$"{name}  ·  {costs}\n{action}");
        if (best.Owner == 1 && (WoodlandBinds.Pressed(WoodlandAction.Interact) || WoodlandBinds.Pressed(WoodlandAction.CancelPlan)))
            Request(new SiteRequest { Id = plan.Id, Action = WoodlandBinds.Pressed(WoodlandAction.Interact) ? SiteAction.Pay : SiteAction.Cancel });
        return true;
    }

    internal string CrateName(Vector3 point) => WoodlandArms.CrateTitle(world.Yard?.AmmoAt(point));
}
