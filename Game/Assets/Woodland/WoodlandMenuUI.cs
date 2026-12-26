using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static WoodlandBagUI;

// Classic pause menu: Esc opens it, Esc steps back, Spiel beenden leaves the client.
sealed class WoodlandMenuUI
{
    enum Page { Root, Options, Audio, Video, Keys }

    sealed class Slider
    {
        public VisualElement Track, Fill;
        public Label Value;
        public System.Func<float> Read;
        public System.Action<float> Write;
    }

    readonly VisualElement overlay, card, rootPage, optionsPage, audioPage, videoPage, keysPage, keysClip, keysBody, keysBar, keysThumb;
    readonly Label title, hint, fullscreenValue, vsyncValue, resolutionValue;
    float keysScroll;
    readonly List<(VisualElement Item, System.Action Click, Page Page)> hits = new();
    readonly List<Slider> sliders = new();
    readonly WoodlandBagUI bag;
    readonly System.Action quit;
    Page page;
    int hover = -1, drag = -1;
    bool held;
    public bool Open { get; private set; }

    public WoodlandMenuUI(UIDocument doc, WoodlandBagUI bag, System.Action quit)
    {
        this.bag = bag;
        this.quit = quit;
        overlay = Add<VisualElement>(doc.rootVisualElement,"menu-layer");
        overlay.style.unityFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        overlay.styleSheets.Add(Resources.Load<StyleSheet>("WoodlandBag"));
        card = Add<VisualElement>(overlay,"menu-card");
        title = Add<Label>(card,"menu-title");
        rootPage = Add<VisualElement>(card,"menu-page");
        optionsPage = Add<VisualElement>(card,"menu-page");
        audioPage = Add<VisualElement>(card,"menu-page");
        videoPage = Add<VisualElement>(card,"menu-page");
        keysPage = Add<VisualElement>(card,"menu-page");
        var keysRow = Add<VisualElement>(keysPage,"menu-keys-row");
        keysClip = Add<VisualElement>(keysRow,"menu-keys-clip");
        keysBody = Add<VisualElement>(keysClip,"menu-keys");
        keysBar = Add<VisualElement>(keysRow,"menu-keys-bar");
        keysThumb = Add<VisualElement>(keysBar,"menu-keys-thumb");
        keysClip.RegisterCallback<GeometryChangedEvent>(_ => RefreshKeys());
        keysBody.RegisterCallback<GeometryChangedEvent>(_ => RefreshKeys());
        hint = Add<Label>(card,"menu-hint");

        Item(rootPage,Page.Root,"Optionen",() => ShowPage(Page.Options));
        Item(rootPage,Page.Root,"Tastenbelegung",() => ShowPage(Page.Keys));
        Item(rootPage,Page.Root,"Spiel beenden",quit);

        Item(optionsPage,Page.Options,"Audio",() => ShowPage(Page.Audio));
        Item(optionsPage,Page.Options,"Video",() => ShowPage(Page.Video));
        Item(optionsPage,Page.Options,"Zurück",() => ShowPage(Page.Root));

        SliderRow(audioPage,"Gesamtlautstärke",() => WoodlandSettings.Master,WoodlandSettings.SetMaster);
        SliderRow(audioPage,"Umgebung",() => WoodlandSettings.Ambience,WoodlandSettings.SetAmbience);
        SliderRow(audioPage,"Effekte",() => WoodlandSettings.Effects,WoodlandSettings.SetEffects);
        Item(audioPage,Page.Audio,"Zurück",() => ShowPage(Page.Options));

        fullscreenValue = Choice(videoPage,"Vollbild",() =>
        {
            WoodlandSettings.ToggleFullscreen();
            PaintVideo();
        });
        vsyncValue = Choice(videoPage,"VSync",() =>
        {
            WoodlandSettings.SetVSync(!WoodlandSettings.VSync);
            PaintVideo();
        });
        resolutionValue = Choice(videoPage,"Auflösung",() =>
        {
            WoodlandSettings.CycleResolution(1);
            PaintVideo();
        });
        Item(videoPage,Page.Video,"Zurück",() => ShowPage(Page.Options));

        Keys();
        Item(keysPage,Page.Keys,"Zurück",() => ShowPage(Page.Root));
        ShowPage(Page.Root);
        Show(overlay,false);
    }

    public void Tick(bool interactive)
    {
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        bool focused = interactive && Application.isFocused;
        bool overlayOpen = bag.Open || bag.Build.Open;
        if (focused && keyboard?.escapeKey.wasPressedThisFrame == true)
        {
            if (Open) Back();
            else if (!overlayOpen) SetOpen(true);
        }
        if (!Open) { held = false; return; }
        PaintVideo();
        foreach (var slider in sliders) PaintSlider(slider);
        if (page == Page.Keys)
        {
            FitKeys();
            if (focused && mouse != null)
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0)
                {
                    float notches = Mathf.Abs(wheel) >= 20f ? wheel/120f : wheel;
                    keysScroll -= notches*48f;
                }
            }
            RefreshKeys();
        }
        Vector2 pointer = mouse != null && overlay.panel != null ? PanelPoint(mouse.position.ReadValue()) : default;
        int over = -1;
        if (mouse != null && overlay.panel != null)
        {
            for (int i=0; i<hits.Count; i++)
                if (hits[i].Page == page && hits[i].Item.worldBound.Contains(pointer)) over = i;
            bool down = mouse.leftButton.isPressed;
            bool click = down && !held || mouse.leftButton.wasPressedThisFrame;
            held = down;
            if (drag >= 0 && down) DragSlider(sliders[drag],pointer);
            else if (!down) drag = -1;
            if (focused && click)
            {
                if (page == Page.Audio)
                for (int i=0; i<sliders.Count; i++)
                    if (SliderHit(sliders[i].Track,pointer))
                    {
                        drag = i;
                        DragSlider(sliders[i],pointer);
                        over = -1;
                        break;
                    }
                if (drag < 0 && over >= 0)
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
        if (open)
        {
            if (bag.Open) bag.SetOpen(false);
            if (bag.Build.Open) bag.Build.SetOpen(false);
            ShowPage(Page.Root);
            WoodlandAudio.Current?.Play("UiOpen");
        }
        else
        {
            PaintHover(hover,false);
            hover = -1;
            WoodlandAudio.Current?.Play("UiClose");
        }
    }

    void Back()
    {
        if (page == Page.Root) SetOpen(false);
        else if (page is Page.Audio or Page.Video) ShowPage(Page.Options);
        else ShowPage(Page.Root);
    }

    void ShowPage(Page next)
    {
        page = next;
        title.text = next switch
        {
            Page.Options => "Optionen",
            Page.Audio => "Audio",
            Page.Video => "Video",
            Page.Keys => "Tastenbelegung",
            _ => "Menü"
        };
        hint.text = next == Page.Root ? "Esc   Zurück ins Spiel" : "Esc   Zurück";
        Show(rootPage,next == Page.Root);
        Show(optionsPage,next == Page.Options);
        Show(audioPage,next == Page.Audio);
        Show(videoPage,next == Page.Video);
        Show(keysPage,next == Page.Keys);
        card.EnableInClassList("settings",next is Page.Audio or Page.Video or Page.Keys);
        if (next == Page.Keys)
        {
            keysScroll = 0;
            FitKeys();
            RefreshKeys();
        }
        PaintHover(hover,false);
        hover = drag = -1;
        PaintVideo();
    }

    void Item(VisualElement parent, Page owner, string text, System.Action click)
    {
        var item = Add<Label>(parent,"menu-item");
        item.text = text;
        hits.Add((item,click,owner));
    }

    Label Choice(VisualElement parent, string name, System.Action click)
    {
        var row = Add<VisualElement>(parent,"menu-choice");
        Add<Label>(row,"menu-choice-name").text = name;
        var value = Add<Label>(row,"menu-choice-value");
        hits.Add((row,click,Page.Video));
        return value;
    }

    void SliderRow(VisualElement parent, string name, System.Func<float> read, System.Action<float> write)
    {
        var row = Add<VisualElement>(parent,"menu-slider");
        Add<Label>(row,"menu-choice-name").text = name;
        var track = Add<VisualElement>(row,"menu-track");
        var fill = Add<VisualElement>(track,"menu-fill");
        var value = Add<Label>(row,"menu-choice-value");
        sliders.Add(new Slider { Track = track, Fill = fill, Value = value, Read = read, Write = write });
    }

    void Keys()
    {
        Group(keysBody,"Bewegung",
            ("W A S D  /  Pfeile","Laufen"),
            ("Shift","Sprinten"),
            ("Strg","Ducken"),
            ("Q  /  E","Lehnen"));
        Group(keysBody,"Kampf und Werkzeuge",
            ("Linksklick","Schlagen, schießen, setzen"),
            ("Rechtsklick","Zielen, Bauen abbrechen"),
            ("R","Nachladen, drehen"),
            ("F","Interagieren"),
            ("1 – 0","Hotbar"),
            ("Enter","Neu starten"));
        Group(keysBody,"Kamera",
            ("Mausrad","Zoomen"),
            ("Mittlere Maustaste","Kamera drehen"),
            ("Z  /  Y","90° nach links"));
        Group(keysBody,"Inventar und Bau",
            ("Tab","Inventar"),
            ("B","Bauauswahl"),
            ("G  /  Strg+G","Ablegen"),
            ("Esc","Schließen, Menü"));
        Group(keysBody,"Anzeige",
            ("F1","Debug, Tag/Nacht, Bauressourcen"),
            ("F11","Vollbild"));
    }

    void FitKeys()
    {
        keysClip.style.maxHeight = Mathf.Clamp(Screen.height-200f,180f,460f);
    }

    void RefreshKeys()
    {
        float view = keysClip.layout.height, content = keysBody.layout.height;
        float max = view > 1 && content > 1 ? Mathf.Max(0,content-view) : 0;
        keysScroll = Mathf.Clamp(keysScroll,0,max);
        keysBody.style.translate = new Translate(0,-keysScroll);
        bool overflow = max > 1;
        Show(keysBar,overflow);
        if (!overflow) return;
        float track = keysBar.layout.height > 1 ? keysBar.layout.height : view;
        float thumb = Mathf.Max(24f,track*view/content);
        float travel = Mathf.Max(0,track-thumb);
        keysThumb.style.height = thumb;
        keysThumb.style.marginTop = max <= 0 ? 0 : travel*keysScroll/max;
    }

    void Group(VisualElement parent, string heading, params (string Key, string Action)[] rows)
    {
        Add<Label>(parent,"menu-group").text = heading;
        foreach (var row in rows)
        {
            var line = Add<VisualElement>(parent,"menu-bind");
            Add<Label>(line,"menu-bind-key").text = row.Key;
            Add<Label>(line,"menu-bind-action").text = row.Action;
        }
    }

    void PaintVideo()
    {
        fullscreenValue.text = WoodlandSettings.Fullscreen || Screen.fullScreen ? "An" : "Aus";
        vsyncValue.text = WoodlandSettings.VSync ? "An" : "Aus";
        resolutionValue.text = WoodlandSettings.ResolutionLabel();
    }

    void PaintSlider(Slider slider)
    {
        float value = slider.Read();
        slider.Fill.style.width = Length.Percent(value*100f);
        slider.Value.text = Mathf.RoundToInt(value*100f)+"%";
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
        bound.yMin -= 8;
        bound.yMax += 8;
        return bound.Contains(pointer);
    }

    void PaintHover(int index, bool on)
    {
        if (index < 0 || index >= hits.Count) return;
        hits[index].Item.EnableInClassList("hovered",on);
    }

    Vector2 PanelPoint(Vector2 screen) =>
        RuntimePanelUtils.ScreenToPanel(overlay.panel,new Vector2(screen.x,Screen.height-screen.y));
}
