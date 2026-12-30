using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static WoodlandBagUI;

// Title card, then map selection. Direct joins skip the map page.
sealed class WoodlandStartUI
{
    public sealed class Choice
    {
        public string Map;
        public int Seed, Size, Clients;
    }

    enum Page { Title, Maps }

    readonly VisualElement overlay, titlePage, mapsPage, startItem, mapStartItem, backItem, seedRow, sizeRow, oneWindow, twoWindows;
    readonly Label resetItem;
    readonly Label status, hint, mapStatus, mapHint, mapName, seedValue, sizeValue;
    readonly VisualElement[] cards = new VisualElement[5];
    readonly string[] maps = { "survival", "range", "meadow", "wood", "plains" };
    readonly string[] titles = { "Survival", "Schießstand", "Grasland", "Waldwelt", "Ebene" };
    readonly string[] blurbs =
    {
        "Wald, Grasland und Ebene mit POIs, Hunger und Weltspeicher.",
        "Waffen, Magazine, Munitionskisten und Scheiben.",
        "Gemäßigte Wiese mit Eichen-Oasen, Teichen und hohem Gras.",
        "Persistente Seed-Welt mit Sammeln, Bauen und Jagd.",
        "Birken, kurzes Gras, große Steine und tiefe Seen."
    };
    readonly System.Action settings, quit;
    readonly System.Action<Choice> play;
    readonly System.Action<Choice> reset;
    readonly System.Collections.Generic.List<(VisualElement Item, System.Action Click, Page Page)> hits = new();
    readonly bool lobby;
    Page page;
    int hover = -1, selected, clients = 1;
    string seedText = "2031", sizeText = "2000", field, error, busy, notice;
    bool held, ready, lost, confirmReset;
    public bool Open { get; private set; } = true;

    public WoodlandStartUI(UIDocument doc, System.Action settings, System.Action quit, bool lobby, System.Action<Choice> play, System.Action<Choice> reset = null)
    {
        this.settings = settings;
        this.quit = quit;
        this.lobby = lobby;
        this.play = play;
        this.reset = reset;
        overlay = Add<VisualElement>(doc.rootVisualElement,"start-layer");
        overlay.style.unityFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        overlay.styleSheets.Add(Resources.Load<StyleSheet>("WoodlandBag"));

        titlePage = Add<VisualElement>(overlay,"start-title-page");
        var titleNav = Add<VisualElement>(titlePage,"start-title-nav");
        Add<Label>(titleNav,"start-kicker").text = "SURVIVAL";
        Add<Label>(titleNav,"start-title").text = "Nexus Woodland";
        Add<Label>(titleNav,"start-by").text = "by DasBaum  ·  Cl0nki";
        mapName = Add<Label>(titleNav,"start-name");
        mapName.text = lobby ? "Lokale Sitzung" : "Waldwelt";
        startItem = Item(titleNav,Page.Title,lobby ? "Spiel starten" : "Spiel starten",lobby ? OpenMaps : Dismiss);
        Item(titleNav,Page.Title,"Einstellungen",() => settings());
        Item(titleNav,Page.Title,"Beenden",() => quit());
        status = Add<Label>(titleNav,"start-status");
        hint = Add<Label>(titleNav,"start-hint");
        var titleMain = Add<VisualElement>(titlePage,"start-title-main");
        Add<Label>(titleMain,"start-kicker").text = lobby ? "LOKAL" : "SITZUNG";
        Add<Label>(titleMain,"start-lobby-title").text = lobby ? "Bereit für die nächste Karte" : "Sitzung beitreten";
        Add<Label>(titleMain,"start-title-lead").text = lobby
            ? "Spiel starten öffnet die Kartenwahl. Danach startet der Client den lokalen Server."
            : "Die Welt läuft bereits. Spiel starten betritt die Sitzung.";

        mapsPage = Add<VisualElement>(overlay,"start-maps-page");
        var mapsBody = Add<VisualElement>(mapsPage,"start-maps-body");
        var mapsNav = Add<VisualElement>(mapsBody,"start-lobby-maps");
        Add<Label>(mapsNav,"start-kicker").text = "KARTEN";
        Add<Label>(mapsNav,"start-title").text = "Karte wählen";
        Add<Label>(mapsNav,"start-by").text = "Survival, Schießstand, Grasland, Waldwelt oder Ebene.";
        var mapList = Add<VisualElement>(mapsNav,"start-maps");
        for (int i=0; i<maps.Length; i++)
        {
            int index = i;
            var card = Add<VisualElement>(mapList,"start-map");
            card.style.flexDirection = FlexDirection.Column;
            Add<Label>(card,"start-map-title").text = titles[i];
            Add<Label>(card,"start-map-copy").text = blurbs[i];
            cards[i] = card;
            hits.Add((card,() => Select(index),Page.Maps));
        }
        var mapsSide = Add<VisualElement>(mapsBody,"start-lobby-side");
        Add<Label>(mapsSide,"start-options").text = "Optionen";
        seedRow = Field(mapsSide,"Seed",out seedValue,() => field = "seed");
        sizeRow = Field(mapsSide,"Größe",out sizeValue,() => field = "size");
        var windowRow = Add<VisualElement>(mapsSide,"start-windows");
        oneWindow = Chip(windowRow,"1 Fenster",() => { clients = 1; Paint(); });
        twoWindows = Chip(windowRow,"2 Fenster",() => { clients = 2; Paint(); });
        mapStatus = Add<Label>(mapsSide,"start-status");
        mapHint = Add<Label>(mapsSide,"start-hint");
        var mapsFoot = Add<VisualElement>(mapsPage,"start-maps-foot");
        backItem = Action(mapsFoot,"Zurück",OpenTitle);
        resetItem = Action(mapsFoot,"Karte zurücksetzen",ResetMap);
        mapStartItem = Action(mapsFoot,"Starten",Begin);

        Show(mapsPage,false);
        Paint();
    }

    public void BringToFront() => overlay.BringToFront();

    public void SetCovered(bool covered) => Show(overlay,Open && !covered);

    public void SetReady(bool value)
    {
        ready = value;
        if (lobby && value && !lost) Dismiss();
        else Paint();
    }

    public void SetWorld(string name)
    {
        if (!string.IsNullOrEmpty(name)) mapName.text = name;
    }

    public void SetBusy(string text)
    {
        busy = text;
        error = null;
        notice = null;
        confirmReset = false;
        field = null;
        page = Page.Maps;
        Paint();
    }

    public void Fail(string text)
    {
        busy = null;
        error = text;
        notice = null;
        confirmReset = false;
        ready = false;
        lost = false;
        Open = true;
        page = lobby ? Page.Maps : Page.Title;
        Show(overlay,true);
        Paint();
    }

    public void SetDisconnected()
    {
        lost = true;
        ready = false;
        busy = null;
        page = Page.Title;
        Paint();
        Show(overlay,true);
        Open = true;
    }

    public void Tick(bool interactive)
    {
        if (!Open) return;
        Show(overlay,true);
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        bool focused = interactive && Application.isFocused;
        if (focused && keyboard?.escapeKey.wasPressedThisFrame == true)
        {
            if (lobby && page == Page.Maps && busy == null)
            {
                OpenTitle();
                return;
            }
            quit();
            return;
        }
        if (focused && lobby && page == Page.Maps && field != null) Type(keyboard);
        Paint();
        Vector2 pointer = mouse != null && overlay.panel != null
            ? RuntimePanelUtils.ScreenToPanel(overlay.panel,new Vector2(mouse.position.ReadValue().x,Screen.height-mouse.position.ReadValue().y))
            : default;
        int over = -1;
        if (mouse != null && overlay.panel != null)
        {
            for (int i=0; i<hits.Count; i++)
                if (hits[i].Page == page && hits[i].Item.worldBound.Contains(pointer) && Enabled(i)) over = i;
            bool down = mouse.leftButton.isPressed;
            bool click = down && !held || mouse.leftButton.wasPressedThisFrame;
            held = down;
            if (focused && click && over >= 0)
            {
                WoodlandAudio.Current?.Play("UiClick");
                hits[over].Click();
                return;
            }
            if (focused && click) field = null;
        }
        if (hover != over)
        {
            PaintHover(hover,false);
            PaintHover(over,true);
            hover = over;
        }
        if (lost || busy != null) return;
        bool key = keyboard != null && (keyboard.enterKey.wasPressedThisFrame ||
            keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame);
        if (!focused || !key) return;
        if (lobby && page == Page.Title) OpenMaps();
        else if (lobby) Begin();
        else if (ready) Dismiss();
    }

    void OpenMaps()
    {
        if (!lobby || busy != null || lost) return;
        page = Page.Maps;
        field = null;
        error = null;
        notice = null;
        confirmReset = false;
        Paint();
    }

    void OpenTitle()
    {
        if (busy != null) return;
        page = Page.Title;
        field = null;
        error = null;
        notice = null;
        confirmReset = false;
        Paint();
    }

    void Begin()
    {
        if (!lobby || busy != null || lost) return;
        if (!TryChoice(out var choice,out var problem))
        {
            error = problem;
            Paint();
            return;
        }
        error = null;
        notice = null;
        confirmReset = false;
        play?.Invoke(choice);
    }

    void ResetMap()
    {
        if (!lobby || busy != null || lost || maps[selected] != "survival") return;
        if (!TryChoice(out var choice,out var problem))
        {
            error = problem;
            notice = null;
            confirmReset = false;
            Paint();
            return;
        }
        if (!confirmReset)
        {
            confirmReset = true;
            error = null;
            notice = "Nochmal klicken löscht den Survival-Speicher.";
            Paint();
            return;
        }
        confirmReset = false;
        reset?.Invoke(choice);
    }

    public void SetNotice(string text)
    {
        busy = null;
        error = null;
        notice = text;
        confirmReset = false;
        ready = false;
        lost = false;
        Open = true;
        page = lobby ? Page.Maps : Page.Title;
        Show(overlay,true);
        Paint();
    }

    bool TryChoice(out Choice choice, out string problem)
    {
        choice = null;
        problem = null;
        string map = maps[selected];
        int seed = 2031, size = map == "wood" || map == "survival" ? 2000 : 1000;
        if (map == "wood" || map == "survival" || map == "meadow" || map == "plains")
        {
            if (!int.TryParse(seedText.Trim(),out seed))
            {
                problem = "Seed muss eine ganze Zahl sein.";
                return false;
            }
        }
        if (map == "wood" || map == "survival")
        {
            if (!int.TryParse(sizeText.Trim(),out size) || size < 1000 || size > 4000)
            {
                problem = "Größe muss zwischen 1000 und 4000 m liegen.";
                return false;
            }
        }
        choice = new Choice { Map = map, Seed = seed, Size = size, Clients = clients };
        return true;
    }

    void Select(int index)
    {
        selected = index;
        field = null;
        error = null;
        notice = null;
        confirmReset = false;
        Paint();
    }

    void Type(Keyboard keyboard)
    {
        if (keyboard == null) return;
        if (keyboard.backspaceKey.wasPressedThisFrame)
        {
            if (field == "seed" && seedText.Length > 0) seedText = seedText.Substring(0,seedText.Length-1);
            if (field == "size" && sizeText.Length > 0) sizeText = sizeText.Substring(0,sizeText.Length-1);
            return;
        }
        char? typed = Digit(keyboard,field);
        if (typed == null) return;
        if (field == "seed" && seedText.Length < 11) seedText += typed.Value;
        if (field == "size" && sizeText.Length < 4) sizeText += typed.Value;
    }

    static char? Digit(Keyboard keyboard, string field)
    {
        if (field == "seed" && (keyboard.minusKey.wasPressedThisFrame || keyboard.numpadMinusKey.wasPressedThisFrame)) return '-';
        Key[] keys =
        {
            Key.Digit0,Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4,Key.Digit5,Key.Digit6,Key.Digit7,Key.Digit8,Key.Digit9,
            Key.Numpad0,Key.Numpad1,Key.Numpad2,Key.Numpad3,Key.Numpad4,Key.Numpad5,Key.Numpad6,Key.Numpad7,Key.Numpad8,Key.Numpad9
        };
        for (int i=0; i<keys.Length; i++)
            if (keyboard[keys[i]].wasPressedThisFrame) return (char)('0' + i % 10);
        return null;
    }

    void Dismiss()
    {
        if (!ready || lost) return;
        Open = false;
        Show(overlay,false);
        WoodlandAudio.Current?.Play("UiClick");
    }

    VisualElement Item(VisualElement parent, Page owner, string text, System.Action click)
    {
        var item = Add<Label>(parent,"start-item");
        item.text = text;
        hits.Add((item,click,owner));
        return item;
    }

    VisualElement Field(VisualElement parent, string title, out Label value, System.Action click)
    {
        var row = Add<VisualElement>(parent,"start-field");
        Add<Label>(row,"start-field-title").text = title;
        value = Add<Label>(row,"start-field-value");
        hits.Add((row,click,Page.Maps));
        return row;
    }

    VisualElement Chip(VisualElement parent, string text, System.Action click)
    {
        var chip = Add<Label>(parent,"start-chip");
        chip.text = text;
        hits.Add((chip,click,Page.Maps));
        return chip;
    }

    Label Action(VisualElement parent, string text, System.Action click)
    {
        var item = Add<Label>(parent,"start-action");
        item.text = text;
        hits.Add((item,click,Page.Maps));
        return item;
    }

    bool Enabled(int index)
    {
        var item = hits[index].Item;
        if (busy != null) return item != mapStartItem && item != backItem && item != resetItem && item != seedRow && item != sizeRow
            && item != oneWindow && item != twoWindows && System.Array.IndexOf(cards,item) < 0;
        if (item == startItem) return lobby || ready && !lost;
        if (item == mapStartItem) return busy == null;
        if (item == resetItem) return lobby && maps[selected] == "survival" && busy == null;
        return true;
    }

    void Paint()
    {
        Show(titlePage,page == Page.Title);
        Show(mapsPage,page == Page.Maps);
        startItem.EnableInClassList("off",!lobby && (!ready || lost));
        mapStartItem.EnableInClassList("off",busy != null);
        if (lobby)
        {
            string map = maps[selected];
            bool seeded = map == "wood" || map == "survival" || map == "meadow" || map == "plains";
            Show(seedRow,seeded);
            Show(sizeRow,map == "wood" || map == "survival");
            Show(resetItem,map == "survival");
            resetItem.text = confirmReset ? "Wirklich zurücksetzen" : "Karte zurücksetzen";
            seedValue.text = seedText;
            sizeValue.text = sizeText + " m";
            seedRow.EnableInClassList("focused",field == "seed");
            sizeRow.EnableInClassList("focused",field == "size");
            oneWindow.EnableInClassList("selected",clients == 1);
            twoWindows.EnableInClassList("selected",clients == 2);
            for (int i=0; i<cards.Length; i++)
                cards[i].EnableInClassList("selected",i == selected);
        }
        string line, note;
        if (lost)
        {
            line = "Verbindung getrennt";
            note = "Esc beendet den Client";
        }
        else if (error != null)
        {
            line = error;
            note = "Karte prüfen und erneut starten";
        }
        else if (notice != null)
        {
            line = notice;
            note = confirmReset ? "Andere Karte oder Zurück bricht ab" : "Starten öffnet die frische Survival-Karte";
        }
        else if (busy != null)
        {
            line = busy;
            note = "";
        }
        else if (lobby && page == Page.Maps)
        {
            line = "";
            note = field != null ? "Zahl eingeben, Enter startet" : "Enter startet die gewählte Karte";
        }
        else if (lobby)
        {
            line = "";
            note = "Enter öffnet die Kartenwahl";
        }
        else
        {
            line = ready ? "" : "Verbinde mit der Welt…";
            note = ready ? "Enter oder Leertaste startet" : "";
        }
        status.text = line;
        hint.text = note;
        mapStatus.text = line;
        mapHint.text = note;
        Show(mapStatus,!string.IsNullOrEmpty(line));
        Show(mapHint,!string.IsNullOrEmpty(note) && (error != null || notice != null || busy != null || field != null));
    }

    void PaintHover(int index, bool on)
    {
        if (index < 0 || index >= hits.Count) return;
        hits[index].Item.EnableInClassList("hovered",on);
    }
}
