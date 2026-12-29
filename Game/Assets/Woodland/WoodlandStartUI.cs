using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static WoodlandBagUI;

// Title card: start, settings, or quit. The forest stays behind the panel.
sealed class WoodlandStartUI
{
    readonly VisualElement overlay, startItem;
    readonly Label status, hint;
    readonly System.Action settings, quit;
    readonly System.Collections.Generic.List<(VisualElement Item, System.Action Click)> hits = new();
    int hover = -1;
    bool held, ready, lost;
    public bool Open { get; private set; } = true;

    public WoodlandStartUI(UIDocument doc, System.Action settings, System.Action quit)
    {
        this.settings = settings;
        this.quit = quit;
        overlay = Add<VisualElement>(doc.rootVisualElement,"start-layer");
        overlay.style.unityFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        overlay.styleSheets.Add(Resources.Load<StyleSheet>("WoodlandBag"));
        var panel = Add<VisualElement>(overlay,"start-panel");
        Add<Label>(panel,"start-kicker").text = "SURVIVAL";
        Add<Label>(panel,"start-title").text = "Nexus Woodland";
        Add<Label>(panel,"start-by").text = "by DasBaum  ·  Cl0nki";
        Add<Label>(panel,"start-name").text = "Waldwelt";
        startItem = Item(panel,"Spiel starten",Dismiss);
        Item(panel,"Einstellungen",() => settings());
        Item(panel,"Beenden",() => quit());
        status = Add<Label>(panel,"start-status");
        hint = Add<Label>(panel,"start-hint");
        Paint();
    }

    public void BringToFront() => overlay.BringToFront();

    public void SetCovered(bool covered) => Show(overlay,Open && !covered);

    public void SetReady(bool value)
    {
        ready = value;
        Paint();
    }

    public void SetDisconnected()
    {
        lost = true;
        ready = false;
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
            quit();
            return;
        }
        Paint();
        Vector2 pointer = mouse != null && overlay.panel != null
            ? RuntimePanelUtils.ScreenToPanel(overlay.panel,new Vector2(mouse.position.ReadValue().x,Screen.height-mouse.position.ReadValue().y))
            : default;
        int over = -1;
        if (mouse != null && overlay.panel != null)
        {
            for (int i=0; i<hits.Count; i++)
                if (hits[i].Item.worldBound.Contains(pointer) && Enabled(i)) over = i;
            bool down = mouse.leftButton.isPressed;
            bool click = down && !held || mouse.leftButton.wasPressedThisFrame;
            held = down;
            if (focused && click && over >= 0)
            {
                WoodlandAudio.Current?.Play("UiClick");
                hits[over].Click();
                return;
            }
        }
        if (hover != over)
        {
            PaintHover(hover,false);
            PaintHover(over,true);
            hover = over;
        }
        if (lost || !ready) return;
        bool key = keyboard != null && (keyboard.enterKey.wasPressedThisFrame ||
            keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame);
        if (focused && key) Dismiss();
    }

    void Dismiss()
    {
        if (!ready || lost) return;
        Open = false;
        Show(overlay,false);
        WoodlandAudio.Current?.Play("UiClick");
    }

    VisualElement Item(VisualElement parent, string text, System.Action click)
    {
        var item = Add<Label>(parent,"start-item");
        item.text = text;
        hits.Add((item,click));
        return item;
    }

    bool Enabled(int index) => index != 0 || ready && !lost;

    void Paint()
    {
        startItem.EnableInClassList("off",!ready || lost);
        if (lost)
        {
            status.text = "Verbindung getrennt";
            hint.text = "Esc beendet den Client";
            return;
        }
        status.text = ready ? "" : "Verbinde mit der Waldwelt…";
        hint.text = ready ? "Enter oder Leertaste startet" : "";
    }

    void PaintHover(int index, bool on)
    {
        if (index < 0 || index >= hits.Count) return;
        hits[index].Item.EnableInClassList("hovered",on);
    }
}
