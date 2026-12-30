using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static WoodlandBagUI;

// Pause and settings. Esc opens the menu, steps back, or returns to the title card.
sealed class WoodlandMenuUI
{
    enum Page { Root, Settings }
    enum Tab { Audio, Graphics, Game, Keys }

    sealed class Slider
    {
        public VisualElement Row, Track, Fill, Knob;
        public Label Value;
        public System.Func<float> Read;
        public System.Action<float> Write;
        public System.Func<float,string> Format;
        public Tab Tab;
        public string Title, Copy;
    }

    sealed class Choice
    {
        public VisualElement Row, Prev, Next, Toggle, Knob;
        public Label Value;
        public System.Action<int> Cycle;
        public System.Func<string> Read;
        public Tab Tab;
        public string Title, Copy;
        public bool Switch;
    }

    sealed class BindRow
    {
        public VisualElement Row;
        public Label Primary, Secondary;
        public WoodlandAction Action;
    }

    readonly VisualElement overlay, pause, sheet, audioPage, graphicsPage, gamePage, keysPage;
    readonly VisualElement listClip, listBody, keysBar, keysThumb, listen;
    readonly Label title, hint, lead, listenTitle, listenCopy, reset;
    readonly Label[] tabs = new Label[4];
    readonly List<(VisualElement Item, System.Action Click, Page Page)> hits = new();
    readonly List<Slider> sliders = new();
    readonly List<Choice> choices = new();
    readonly List<BindRow> binds = new();
    readonly System.Action quit;
    readonly System.Action resetSurvival;
    readonly Label resetMap;
    WoodlandBagUI bag;
    bool survivalReset, confirmReset;
    Page page;
    Tab tab;
    float scroll;
    int hover = -1, drag = -1;
    bool held, fromTitle, ignoreListen;
    public bool Open { get; private set; }

    public WoodlandMenuUI(UIDocument doc, System.Action quit, System.Action resetSurvival = null)
    {
        this.quit = quit;
        this.resetSurvival = resetSurvival;
        overlay = Add<VisualElement>(doc.rootVisualElement,"menu-layer");
        overlay.style.unityFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        overlay.styleSheets.Add(Resources.Load<StyleSheet>("WoodlandBag"));

        pause = Add<VisualElement>(overlay,"menu-pause");
        Add<Label>(pause,"menu-kicker").text = "PAUSE";
        Add<Label>(pause,"menu-brand").text = "Nexus Woodland";
        Add<Label>(pause,"menu-sub").text = "Die Welt läuft weiter.";
        Item(pause,Page.Root,"Weiterspielen",() => SetOpen(false),false);
        Item(pause,Page.Root,"Einstellungen",() => ShowSettings(Tab.Audio),false);
        Item(pause,Page.Root,"Tastenbelegung",() => ShowSettings(Tab.Keys),false);
        resetMap = Item(pause,Page.Root,"Survival zurücksetzen",ResetSurvival,true);
        Show(resetMap,false);
        Item(pause,Page.Root,"Spiel beenden",quit,true);
        hint = Add<Label>(pause,"menu-hint");

        sheet = Add<VisualElement>(overlay,"menu-sheet");
        var nav = Add<VisualElement>(sheet,"menu-nav");
        Add<Label>(nav,"menu-kicker").text = "MENÜ";
        Add<Label>(nav,"menu-nav-title").text = "Einstellungen";
        TabButton(nav,Tab.Audio,"Audio");
        TabButton(nav,Tab.Graphics,"Grafik");
        TabButton(nav,Tab.Game,"Spiel");
        TabButton(nav,Tab.Keys,"Steuerung");
        var close = Add<Label>(nav,"menu-close");
        close.text = "Zurück";
        hits.Add((close,Back,Page.Settings));
        var main = Add<VisualElement>(sheet,"menu-main");
        title = Add<Label>(main,"menu-title");
        lead = Add<Label>(main,"menu-lead");
        var body = Add<VisualElement>(main,"menu-body");
        listClip = Add<VisualElement>(body,"menu-list-clip");
        listBody = Add<VisualElement>(listClip,"menu-list");
        audioPage = Add<VisualElement>(listBody,"menu-page");
        graphicsPage = Add<VisualElement>(listBody,"menu-page");
        gamePage = Add<VisualElement>(listBody,"menu-page");
        keysPage = Add<VisualElement>(listBody,"menu-page");
        keysBar = Add<VisualElement>(body,"menu-keys-bar");
        keysThumb = Add<VisualElement>(keysBar,"menu-keys-thumb");
        var footer = Add<VisualElement>(main,"menu-footer");
        reset = Add<Label>(footer,"menu-reset");
        reset.text = "Standard wiederherstellen";
        hits.Add((reset,ResetTab,Page.Settings));
        Add<Label>(footer,"menu-hint").text = "Esc   Zurück";
        listClip.RegisterCallback<GeometryChangedEvent>(_ => { RefreshScroll(); PaintSliders(); });
        listBody.RegisterCallback<GeometryChangedEvent>(_ => RefreshScroll());

        SliderRow(audioPage,Tab.Audio,"Gesamtlautstärke","Steuert die gesamte Ausgabe. Umgebung, Effekte und Oberfläche bleiben darunter getrennt.",
            () => WoodlandSettings.Master,WoodlandSettings.SetMaster,Percent);
        SliderRow(audioPage,Tab.Audio,"Umgebung","Wald, Wind, Nacht und andere dauerhafte Kulissen.",
            () => WoodlandSettings.Ambience,WoodlandSettings.SetAmbience,Percent);
        SliderRow(audioPage,Tab.Audio,"Effekte","Schritte, Werkzeuge, Waffen, Tiere, Feuer und Inventar.",
            () => WoodlandSettings.Effects,WoodlandSettings.SetEffects,Percent);
        SliderRow(audioPage,Tab.Audio,"Oberfläche","Klicks, Öffnen und Schließen von Menüs und Fenstern.",
            () => WoodlandSettings.Ui,WoodlandSettings.SetUi,Percent);
        ChoiceRow(audioPage,Tab.Audio,"Stumm im Hintergrund","Schaltet den Ton ab, sobald das Fenster den Fokus verliert.",
            () => WoodlandSettings.MuteUnfocused ? "An" : "Aus",
            _ => WoodlandSettings.SetMuteUnfocused(!WoodlandSettings.MuteUnfocused),true);

        ChoiceRow(graphicsPage,Tab.Graphics,"Anzeigemodus","Fenster, randloses Vollbild oder exklusives Vollbild.",
            () => WoodlandSettings.DisplayLabel(),WoodlandSettings.CycleDisplay);
        ChoiceRow(graphicsPage,Tab.Graphics,"Auflösung","Wählt die Fenster- oder Vollbildauflösung.",
            () => WoodlandSettings.ResolutionLabel(),WoodlandSettings.CycleResolution);
        ChoiceRow(graphicsPage,Tab.Graphics,"VSync","Synchronisiert die Bildrate mit dem Monitor. Das Bildratenlimit gilt dann nicht.",
            () => WoodlandSettings.VSync ? "An" : "Aus",
            _ => WoodlandSettings.SetVSync(!WoodlandSettings.VSync),true);
        ChoiceRow(graphicsPage,Tab.Graphics,"Bildratenlimit","Begrenzt die Bilder pro Sekunde, solange VSync aus ist.",
            () => WoodlandSettings.FrameLabel(),WoodlandSettings.CycleFrameLimit);
        ChoiceRow(graphicsPage,Tab.Graphics,"Qualitätsstufe","Setzt Schatten, Kantenglättung, Schärfe und Schattenweite gemeinsam.",
            () => WoodlandSettings.QualityLabel(),WoodlandSettings.CycleQuality);
        ChoiceRow(graphicsPage,Tab.Graphics,"Schatten","Qualität der Sonnenschatten. Aus spart Leistung.",
            () => WoodlandSettings.ShadowLabel(),WoodlandSettings.CycleShadows);
        ChoiceRow(graphicsPage,Tab.Graphics,"Kantenglättung","MSAA gegen treppige Kanten. Höhere Stufen kosten mehr Leistung.",
            () => WoodlandSettings.AaLabel(),WoodlandSettings.CycleAntiAliasing);
        SliderRow(graphicsPage,Tab.Graphics,"Render-Skalierung","Zeichnet das Bild kleiner und skaliert es hoch. Niedriger ist schneller, aber weicher.",
            () => (WoodlandSettings.RenderScale-.5f)/.5f,v => WoodlandSettings.SetRenderScale(.5f+v*.5f),
            _ => Mathf.RoundToInt(WoodlandSettings.RenderScale*100f)+"%");
        SliderRow(graphicsPage,Tab.Graphics,"Schattenweite","Wie weit Sonnenschatten noch gezeichnet werden.",
            () => (WoodlandSettings.ShadowDistance-40f)/100f,v => WoodlandSettings.SetShadowDistance(40f+v*100f),
            _ => Mathf.RoundToInt(WoodlandSettings.ShadowDistance)+" m");

        SliderRow(gamePage,Tab.Game,"Kameradrehung","Empfindlichkeit beim Drehen mit der Kamerataste.",
            () => (WoodlandSettings.OrbitSensitivity-.4f)/2.1f,v => WoodlandSettings.SetOrbitSensitivity(.4f+v*2.1f),
            _ => Mathf.RoundToInt(WoodlandSettings.OrbitSensitivity*100f)+"%");
        ChoiceRow(gamePage,Tab.Game,"Kameradrehung umkehren","Dreht die Kamera gegen die Mausbewegung.",
            () => WoodlandSettings.InvertOrbit ? "An" : "Aus",
            _ => WoodlandSettings.SetInvertOrbit(!WoodlandSettings.InvertOrbit),true);

        BuildKeys();

        listen = Add<VisualElement>(overlay,"menu-listen");
        var card = Add<VisualElement>(listen,"menu-listen-card");
        listenTitle = Add<Label>(card,"menu-listen-title");
        listenCopy = Add<Label>(card,"menu-listen-copy");
        ShowPage(Page.Root);
        Show(overlay,false);
        Show(listen,false);
    }

    public void Attach(WoodlandBagUI bag) => this.bag = bag;

    public void SetSurvivalReset(bool available)
    {
        survivalReset = available && resetSurvival != null;
        confirmReset = false;
        resetMap.text = "Survival zurücksetzen";
        Show(resetMap,survivalReset);
    }

    public void BringToFront() => overlay.BringToFront();

    public void OpenSettings()
    {
        fromTitle = true;
        SetOpen(true);
        ShowSettings(Tab.Audio);
    }

    public void Tick(bool interactive, bool pauseKey = true)
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        bool focused = interactive && Application.isFocused;
        bool overlayOpen = bag != null && (bag.Open || bag.Build.Open);
        if (WoodlandBinds.Listening)
        {
            if (ignoreListen)
            {
                if (mouse == null || !mouse.leftButton.isPressed) ignoreListen = false;
            }
            else if (focused) WoodlandBinds.TickListen();
            PaintListen();
            PaintBinds();
            if (!WoodlandBinds.Listening) Show(listen,false);
            held = mouse?.leftButton.isPressed == true;
            return;
        }
        if (focused && keyboard?.escapeKey.wasPressedThisFrame == true)
        {
            if (Open) Back();
            else if (pauseKey && !fromTitle && !overlayOpen) SetOpen(true);
        }
        if (!Open) { held = false; fromTitle = false; return; }
        PaintChoices();
        PaintSliders();
        PaintBinds();
        if (focused && mouse != null && page == Page.Settings)
        {
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0)
            {
                float notches = Mathf.Abs(wheel) >= 20f ? wheel/120f : wheel;
                scroll -= notches*48f;
            }
        }
        RefreshScroll();
        Vector2 pointer = mouse != null && overlay.panel != null ? PanelPoint(mouse.position.ReadValue()) : default;
        int over = -1;
        if (mouse != null && overlay.panel != null)
        {
            for (int i=0; i<hits.Count; i++)
                if (Visible(hits[i]) && hits[i].Item.worldBound.Contains(pointer)) over = i;
            bool down = mouse.leftButton.isPressed;
            bool click = down && !held || mouse.leftButton.wasPressedThisFrame;
            held = down;
            if (drag >= 0 && down) DragSlider(sliders[drag],pointer);
            else if (!down) drag = -1;
            if (focused && click)
            {
                if (page == Page.Settings)
                for (int i=0; i<sliders.Count; i++)
                    if (sliders[i].Tab == tab && SliderHit(sliders[i].Track,pointer))
                    {
                        drag = i;
                        DragSlider(sliders[i],pointer);
                        over = -1;
                        break;
                    }
                if (drag < 0 && page == Page.Settings && tab == Tab.Keys)
                {
                    for (int i=0; i<binds.Count; i++)
                    {
                        if (binds[i].Primary.worldBound.Contains(pointer))
                        {
                            BeginListen(binds[i].Action,0);
                            over = -1;
                            click = false;
                            break;
                        }
                        if (binds[i].Secondary.worldBound.Contains(pointer))
                        {
                            BeginListen(binds[i].Action,1);
                            over = -1;
                            click = false;
                            break;
                        }
                    }
                }
                if (click && drag < 0 && over >= 0)
                {
                    WoodlandAudio.Current?.Play("UiClick");
                    hits[over].Click();
                    over = -1;
                }
            }
        }
        if (hover != over)
        {
            PaintHover(hover,false);
            PaintHover(over,true);
            hover = over;
        }
        PaintDetail(pointer);
        foreach (var slider in sliders)
            slider.Row.EnableInClassList("hovered",slider.Tab == tab && slider.Row.worldBound.Contains(pointer));
        foreach (var bind in binds)
        {
            bind.Row.EnableInClassList("hovered",tab == Tab.Keys && bind.Row.worldBound.Contains(pointer));
            bind.Primary.EnableInClassList("hovered",bind.Primary.worldBound.Contains(pointer));
            bind.Secondary.EnableInClassList("hovered",bind.Secondary.worldBound.Contains(pointer));
        }
        hint.text = fromTitle ? "Esc   Zurück zum Start" : "Esc   Zurück ins Spiel";
    }

    public void SetOpen(bool open)
    {
        if (Open == open)
        {
            Show(overlay,open);
            return;
        }
        Open = open;
        Show(overlay,open);
        held = false;
        drag = -1;
        WoodlandBinds.CancelListen();
        Show(listen,false);
        if (open)
        {
            if (bag != null)
            {
                if (bag.Open) bag.SetOpen(false);
                if (bag.Build.Open) bag.Build.SetOpen(false);
            }
            if (!fromTitle) ShowPage(Page.Root);
            WoodlandAudio.Current?.Play("UiOpen");
            overlay.BringToFront();
        }
        else
        {
            PaintHover(hover,false);
            hover = -1;
            fromTitle = false;
            confirmReset = false;
            resetMap.text = "Survival zurücksetzen";
            WoodlandAudio.Current?.Play("UiClose");
        }
    }

    void Back()
    {
        if (WoodlandBinds.Listening) { WoodlandBinds.CancelListen(); Show(listen,false); return; }
        if (page == Page.Settings && !fromTitle) ShowPage(Page.Root);
        else SetOpen(false);
    }

    void ShowSettings(Tab next)
    {
        tab = next;
        ShowPage(Page.Settings);
    }

    void ShowPage(Page next)
    {
        page = next;
        Show(pause,next == Page.Root);
        Show(sheet,next == Page.Settings);
        pause.style.display = next == Page.Root ? DisplayStyle.Flex : DisplayStyle.None;
        sheet.style.display = next == Page.Settings ? DisplayStyle.Flex : DisplayStyle.None;
        Show(audioPage,tab == Tab.Audio);
        Show(graphicsPage,tab == Tab.Graphics);
        Show(gamePage,tab == Tab.Game);
        Show(keysPage,tab == Tab.Keys);
        for (int i=0; i<tabs.Length; i++) tabs[i].EnableInClassList("active",(Tab)i == tab);
        scroll = 0;
        PaintHover(hover,false);
        hover = drag = -1;
        PaintChoices();
        PaintBinds();
        PaintDetail(default);
        PaintSliders();
        RefreshScroll();
    }

    Label Item(VisualElement parent, Page owner, string text, System.Action click, bool danger)
    {
        var item = Add<Label>(parent,"menu-item");
        item.text = text;
        if (danger) item.AddToClassList("danger");
        hits.Add((item,click,owner));
        return item;
    }

    void ResetSurvival()
    {
        if (!survivalReset) return;
        if (!confirmReset)
        {
            confirmReset = true;
            resetMap.text = "Wirklich zurücksetzen";
            return;
        }
        confirmReset = false;
        resetMap.text = "Survival zurücksetzen";
        resetSurvival();
    }

    void TabButton(VisualElement parent, Tab owner, string text)
    {
        var item = Add<Label>(parent,"menu-tab");
        item.text = text;
        tabs[(int)owner] = item;
        hits.Add((item,() => ShowSettings(owner),Page.Settings));
    }

    void ChoiceRow(VisualElement parent, Tab owner, string name, string copy, System.Func<string> read, System.Action<int> cycle, bool toggle = false)
    {
        var row = Add<VisualElement>(parent,"menu-choice");
        Add<Label>(row,"menu-choice-name").text = name;
        var choice = new Choice { Row = row, Cycle = cycle, Read = read, Tab = owner, Title = name, Copy = copy, Switch = toggle };
        if (toggle)
        {
            choice.Toggle = Add<VisualElement>(row,"menu-toggle");
            choice.Knob = Add<VisualElement>(choice.Toggle,"menu-toggle-knob");
            hits.Add((row,() => cycle(1),Page.Settings));
        }
        else
        {
            var cycleBox = Add<VisualElement>(row,"menu-cycle");
            choice.Prev = Add<Label>(cycleBox,"menu-cycle-step");
            ((Label)choice.Prev).text = "‹";
            choice.Value = Add<Label>(cycleBox,"menu-choice-value");
            choice.Next = Add<Label>(cycleBox,"menu-cycle-step");
            ((Label)choice.Next).text = "›";
            hits.Add((choice.Prev,() => cycle(-1),Page.Settings));
            hits.Add((row,() => cycle(1),Page.Settings));
            hits.Add((choice.Next,() => cycle(1),Page.Settings));
        }
        choices.Add(choice);
    }

    void SliderRow(VisualElement parent, Tab owner, string name, string copy, System.Func<float> read, System.Action<float> write, System.Func<float,string> format)
    {
        var row = Add<VisualElement>(parent,"menu-slider");
        Add<Label>(row,"menu-choice-name").text = name;
        var track = Add<VisualElement>(row,"menu-track");
        Add<VisualElement>(track,"menu-track-rail");
        var fill = Add<VisualElement>(track,"menu-fill");
        var knob = Add<VisualElement>(track,"menu-knob");
        var value = Add<Label>(row,"menu-choice-value");
        sliders.Add(new Slider { Row = row, Track = track, Fill = fill, Knob = knob, Value = value, Read = read, Write = write, Format = format, Tab = owner, Title = name, Copy = copy });
    }

    void BuildKeys()
    {
        string group = "";
        for (int i=0; i<(int)WoodlandAction.Count; i++)
        {
            var action = (WoodlandAction)i;
            string next = WoodlandBinds.Group(action);
            if (next != group)
            {
                group = next;
                Add<Label>(keysPage,"menu-group").text = group;
            }
            var row = Add<VisualElement>(keysPage,"menu-bind");
            Add<Label>(row,"menu-bind-action").text = WoodlandBinds.Title(action);
            var slots = Add<VisualElement>(row,"menu-bind-slots");
            var primary = Add<Label>(slots,"menu-bind-slot");
            var secondary = Add<Label>(slots,"menu-bind-slot");
            binds.Add(new BindRow { Row = row, Primary = primary, Secondary = secondary, Action = action });
        }
        Add<Label>(keysPage,"menu-group").text = "Fest";
        var locked = Add<VisualElement>(keysPage,"menu-bind");
        Add<Label>(locked,"menu-bind-action").text = "Menü, schließen";
        var lockedSlots = Add<VisualElement>(locked,"menu-bind-slots");
        Add<Label>(lockedSlots,"menu-bind-slot").text = "Esc";
        Add<Label>(lockedSlots,"menu-bind-slot").text = "—";
        var zoom = Add<VisualElement>(keysPage,"menu-bind");
        Add<Label>(zoom,"menu-bind-action").text = "Zoomen";
        var zoomSlots = Add<VisualElement>(zoom,"menu-bind-slots");
        Add<Label>(zoomSlots,"menu-bind-slot").text = "Mausrad";
        Add<Label>(zoomSlots,"menu-bind-slot").text = "—";
    }

    void BeginListen(WoodlandAction action, int slot)
    {
        WoodlandAudio.Current?.Play("UiClick");
        WoodlandBinds.BeginListen(action,slot);
        ignoreListen = true;
        Show(listen,true);
        PaintListen();
    }

    void ResetTab()
    {
        if (tab == Tab.Audio) WoodlandSettings.ResetAudio();
        else if (tab == Tab.Graphics) WoodlandSettings.ResetGraphics();
        else if (tab == Tab.Game) WoodlandSettings.ResetGame();
        else WoodlandBinds.Reset();
        PaintChoices();
        PaintBinds();
    }

    void RefreshScroll()
    {
        float view = listClip.layout.height, content = listBody.layout.height;
        float max = view > 1 && content > 1 ? Mathf.Max(0,content-view) : 0;
        scroll = Mathf.Clamp(scroll,0,max);
        listBody.style.translate = new Translate(0,-scroll);
        bool overflow = max > 1;
        Show(keysBar,overflow);
        if (!overflow) return;
        float track = keysBar.layout.height > 1 ? keysBar.layout.height : view;
        float thumb = Mathf.Max(24f,track*view/content);
        float travel = Mathf.Max(0,track-thumb);
        keysThumb.style.height = thumb;
        keysThumb.style.marginTop = max <= 0 ? 0 : travel*scroll/max;
    }

    void PaintChoices()
    {
        foreach (var choice in choices)
        {
            string value = choice.Read();
            if (choice.Switch) choice.Toggle.EnableInClassList("on",value == "An");
            else choice.Value.text = value;
        }
    }

    void PaintSliders()
    {
        foreach (var slider in sliders) PaintSlider(slider);
    }

    void PaintBinds()
    {
        foreach (var bind in binds)
        {
            bool listenPrimary = WoodlandBinds.Listening && WoodlandBinds.ListenAction == bind.Action && WoodlandBinds.ListenSlot == 0;
            bool listenSecondary = WoodlandBinds.Listening && WoodlandBinds.ListenAction == bind.Action && WoodlandBinds.ListenSlot == 1;
            bind.Primary.text = listenPrimary ? "…" : WoodlandBinds.Name(WoodlandBinds.Bind(bind.Action,0));
            bind.Secondary.text = listenSecondary ? "…" : WoodlandBinds.Name(WoodlandBinds.Bind(bind.Action,1));
            bind.Primary.EnableInClassList("listen",listenPrimary);
            bind.Secondary.EnableInClassList("listen",listenSecondary);
        }
    }

    void PaintListen()
    {
        listenTitle.text = WoodlandBinds.Title(WoodlandBinds.ListenAction);
        listenCopy.text = WoodlandBinds.Listening
            ? "Neue Taste oder Maustaste drücken.\nEsc bricht ab, Entf löscht die Belegung."
            : WoodlandBinds.Notice;
    }

    void PaintSlider(Slider slider)
    {
        float value = Mathf.Clamp01(slider.Read());
        float width = slider.Track.layout.width;
        if (width < 2) width = slider.Track.resolvedStyle.width;
        slider.Fill.style.width = width > 1 ? width*value : Length.Percent(value*100f);
        slider.Knob.style.left = width > 1 ? (width-16f)*value : 0;
        slider.Value.text = slider.Format(value);
    }

    void DragSlider(Slider slider, Vector2 pointer)
    {
        var bound = slider.Track.worldBound;
        if (bound.width <= 1) return;
        slider.Write(Mathf.Clamp01((pointer.x-bound.xMin)/bound.width));
        PaintSlider(slider);
    }

    static bool SliderHit(VisualElement track, Vector2 pointer)
    {
        var bound = track.worldBound;
        bound.yMin -= 10;
        bound.yMax += 10;
        bound.xMin -= 6;
        bound.xMax += 6;
        return bound.Contains(pointer);
    }

    void PaintHover(int index, bool on)
    {
        if (index < 0 || index >= hits.Count) return;
        hits[index].Item.EnableInClassList("hovered",on);
        if (hits[index].Item.parent != null && hits[index].Item.ClassListContains("menu-cycle-step"))
            hits[index].Item.parent.parent?.EnableInClassList("hovered",on);
        if (hits[index].Item.ClassListContains("menu-choice"))
            hits[index].Item.EnableInClassList("hovered",on);
    }

    void PaintDetail(Vector2 pointer)
    {
        string head = tab switch
        {
            Tab.Graphics => "Grafik",
            Tab.Game => "Spiel",
            Tab.Keys => "Steuerung",
            _ => "Audio"
        };
        string copy = tab switch
        {
            Tab.Graphics => "Anzeige, Bildrate und Qualität. Änderungen gelten sofort.",
            Tab.Game => "Kameraverhalten für diese Sitzung und spätere Starts.",
            Tab.Keys => WoodlandBinds.Notice.Length > 0 ? WoodlandBinds.Notice : "Eine Belegung anklicken und die neue Taste drücken. Esc bleibt fest.",
            _ => "Lautstärken für diese Sitzung und spätere Starts."
        };
        if (page == Page.Settings && overlay.panel != null)
        {
            foreach (var slider in sliders)
                if (slider.Tab == tab && slider.Row.worldBound.Contains(pointer))
                { head = slider.Title; copy = slider.Copy; }
            foreach (var choice in choices)
                if (choice.Tab == tab && choice.Row.worldBound.Contains(pointer))
                { head = choice.Title; copy = choice.Copy; }
            if (tab == Tab.Keys)
            foreach (var bind in binds)
                if (bind.Row.worldBound.Contains(pointer))
                {
                    head = WoodlandBinds.Title(bind.Action);
                    copy = "Primär: "+WoodlandBinds.Name(WoodlandBinds.Bind(bind.Action,0))
                        +"\nSekundär: "+WoodlandBinds.Name(WoodlandBinds.Bind(bind.Action,1))
                        +"\nAnklicken und die neue Taste drücken.";
                }
        }
        title.text = head;
        lead.text = copy;
        reset.text = tab == Tab.Keys ? "Tasten zurücksetzen" : "Standard wiederherstellen";
    }

    bool Visible((VisualElement Item, System.Action Click, Page Page) hit)
    {
        if (hit.Page != page) return false;
        if (hit.Item.resolvedStyle.display == DisplayStyle.None) return false;
        if (page != Page.Settings) return true;
        if (hit.Item.ClassListContains("menu-tab") || hit.Item.ClassListContains("menu-close") || hit.Item.ClassListContains("menu-reset"))
            return true;
        var parent = hit.Item;
        while (parent != null)
        {
            if (parent == audioPage) return tab == Tab.Audio;
            if (parent == graphicsPage) return tab == Tab.Graphics;
            if (parent == gamePage) return tab == Tab.Game;
            if (parent == keysPage) return tab == Tab.Keys;
            parent = parent.parent;
        }
        return true;
    }

    Vector2 PanelPoint(Vector2 screen) =>
        RuntimePanelUtils.ScreenToPanel(overlay.panel,new Vector2(screen.x,Screen.height-screen.y));

    static string Percent(float value) => Mathf.RoundToInt(value*100f)+"%";
}
