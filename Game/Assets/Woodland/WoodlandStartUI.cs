using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static WoodlandBagUI;

// Click, Enter or Space leaves the title card and enters the forest.
sealed class WoodlandStartUI
{
    readonly VisualElement overlay;
    readonly Label status, hint;
    bool held, ready, lost;
    public bool Open { get; private set; } = true;

    public WoodlandStartUI(UIDocument doc)
    {
        overlay = Add<VisualElement>(doc.rootVisualElement,"start-layer");
        overlay.style.unityFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        overlay.styleSheets.Add(Resources.Load<StyleSheet>("WoodlandBag"));
        Add<Label>(overlay,"start-title").text = "Nexus Woodland";
        Add<Label>(overlay,"start-by").text = "by";
        Add<Label>(overlay,"start-name").text = "DasBaum";
        Add<Label>(overlay,"start-name").text = "Cl0nki";
        status = Add<Label>(overlay,"start-status");
        hint = Add<Label>(overlay,"start-hint");
        Paint();
    }

    public void BringToFront() => overlay.BringToFront();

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
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        bool focused = interactive && Application.isFocused;
        if (focused && keyboard?.escapeKey.wasPressedThisFrame == true)
        {
            Application.Quit();
            return;
        }
        if (lost || !ready) { held = mouse?.leftButton.isPressed == true; return; }
        bool down = mouse?.leftButton.isPressed == true;
        bool click = down && !held || mouse?.leftButton.wasPressedThisFrame == true;
        held = down;
        bool key = keyboard != null && (keyboard.enterKey.wasPressedThisFrame ||
            keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame);
        if (focused && (click || key)) Dismiss();
    }

    void Dismiss()
    {
        Open = false;
        Show(overlay,false);
        WoodlandAudio.Current?.Play("UiClick");
    }

    void Paint()
    {
        if (lost)
        {
            status.text = "Verbindung getrennt  ·  Esc beendet";
            hint.text = "";
            return;
        }
        status.text = ready ? "" : "Verbinde mit der Waldwelt…";
        hint.text = ready ? "Klicken zum Starten" : "";
    }
}
