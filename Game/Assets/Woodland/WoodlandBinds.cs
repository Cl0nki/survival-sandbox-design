using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

enum WoodlandAction
{
    MoveForward, MoveBack, MoveLeft, MoveRight,
    Sprint, Crouch, LeanLeft, LeanRight,
    Fire, Aim, Reload, Interact, CancelPlan,
    Hotbar1, Hotbar2, Hotbar3, Hotbar4, Hotbar5,
    Hotbar6, Hotbar7, Hotbar8, Hotbar9, Hotbar0,
    Respawn, Orbit, RotateCamera,
    Inventory, Build, Drop,
    Debug, Cheat, Fullscreen,
    Count
}

// Client key map. Gameplay reads these binds; Esc stays reserved for menus.
static class WoodlandBinds
{
    public const int Slots = 2;
    const int MouseBase = -1;

    static readonly int[,] map = new int[(int)WoodlandAction.Count,Slots];
    static readonly int[,] defaults = new int[(int)WoodlandAction.Count,Slots];
    public static bool Listening { get; private set; }
    public static WoodlandAction ListenAction { get; private set; }
    public static int ListenSlot { get; private set; }
    public static string Notice { get; private set; } = "";

    static WoodlandBinds() => Reset(false);

    public static void Load()
    {
        Reset(false);
        for (int action=0; action<(int)WoodlandAction.Count; action++)
        for (int slot=0; slot<Slots; slot++)
        {
            string key = Pref((WoodlandAction)action,slot);
            if (PlayerPrefs.HasKey(key)) map[action,slot] = PlayerPrefs.GetInt(key);
        }
        Listening = false;
        Notice = "";
    }

    public static void Save()
    {
        for (int action=0; action<(int)WoodlandAction.Count; action++)
        for (int slot=0; slot<Slots; slot++)
            PlayerPrefs.SetInt(Pref((WoodlandAction)action,slot),(int)map[action,slot]);
        PlayerPrefs.Save();
    }

    public static void Reset(bool persist = true)
    {
        ClearDefaults();
        Pair(WoodlandAction.MoveForward,Key.W,Key.UpArrow);
        Pair(WoodlandAction.MoveBack,Key.S,Key.DownArrow);
        Pair(WoodlandAction.MoveLeft,Key.A,Key.LeftArrow);
        Pair(WoodlandAction.MoveRight,Key.D,Key.RightArrow);
        Pair(WoodlandAction.Sprint,Key.LeftShift,Key.RightShift);
        Pair(WoodlandAction.Crouch,Key.LeftCtrl,Key.RightCtrl);
        Pair(WoodlandAction.LeanLeft,Key.Q);
        Pair(WoodlandAction.LeanRight,Key.E);
        BindMouse(WoodlandAction.Fire,0);
        BindMouse(WoodlandAction.Aim,1);
        Pair(WoodlandAction.Reload,Key.R);
        Pair(WoodlandAction.Interact,Key.F);
        Pair(WoodlandAction.CancelPlan,Key.X);
        Pair(WoodlandAction.Hotbar1,Key.Digit1);
        Pair(WoodlandAction.Hotbar2,Key.Digit2);
        Pair(WoodlandAction.Hotbar3,Key.Digit3);
        Pair(WoodlandAction.Hotbar4,Key.Digit4);
        Pair(WoodlandAction.Hotbar5,Key.Digit5);
        Pair(WoodlandAction.Hotbar6,Key.Digit6);
        Pair(WoodlandAction.Hotbar7,Key.Digit7);
        Pair(WoodlandAction.Hotbar8,Key.Digit8);
        Pair(WoodlandAction.Hotbar9,Key.Digit9);
        Pair(WoodlandAction.Hotbar0,Key.Digit0);
        Pair(WoodlandAction.Respawn,Key.Enter,Key.NumpadEnter);
        BindMouse(WoodlandAction.Orbit,2);
        Pair(WoodlandAction.RotateCamera,Key.Z,Key.Y);
        Pair(WoodlandAction.Inventory,Key.Tab);
        Pair(WoodlandAction.Build,Key.B);
        Pair(WoodlandAction.Drop,Key.G);
        Pair(WoodlandAction.Debug,Key.F1);
        Pair(WoodlandAction.Cheat,Key.F2);
        Pair(WoodlandAction.Fullscreen,Key.F11);
        for (int action=0; action<(int)WoodlandAction.Count; action++)
        for (int slot=0; slot<Slots; slot++)
            map[action,slot] = defaults[action,slot];
        Listening = false;
        Notice = persist ? "Standardbelegung wiederhergestellt" : "";
        if (persist) Save();
    }

    public static int Bind(WoodlandAction action, int slot) => map[(int)action,slot];

    public static bool Held(WoodlandAction action) =>
        !Listening && (Down(map[(int)action,0],false) || Down(map[(int)action,1],false));

    public static bool Pressed(WoodlandAction action) =>
        !Listening && (Down(map[(int)action,0],true) || Down(map[(int)action,1],true));

    public static bool Released(WoodlandAction action) =>
        !Listening && (Up(map[(int)action,0]) || Up(map[(int)action,1]));

    public static bool ShiftHeld
    {
        get
        {
            var key = Keyboard.current;
            return Held(WoodlandAction.Sprint) || key != null && (key.leftShiftKey.isPressed || key.rightShiftKey.isPressed);
        }
    }

    public static bool CtrlHeld
    {
        get
        {
            var key = Keyboard.current;
            return Held(WoodlandAction.Crouch) || key != null && (key.leftCtrlKey.isPressed || key.rightCtrlKey.isPressed);
        }
    }

    public static int PressedHotbar()
    {
        for (int i=0; i<10; i++)
            if (Pressed(WoodlandAction.Hotbar1+i)) return i;
        return -1;
    }

    public static string Label(WoodlandAction action)
    {
        string a = Name(map[(int)action,0]), b = Name(map[(int)action,1]);
        if (a == "—") return b;
        if (b == "—" || a == b) return a;
        return a+"  /  "+b;
    }

    public static string Short(WoodlandAction action)
    {
        string a = Name(map[(int)action,0]);
        return a != "—" ? a : Name(map[(int)action,1]);
    }

    public static string Title(WoodlandAction action) => action switch
    {
        WoodlandAction.MoveForward => "Vorwärts",
        WoodlandAction.MoveBack => "Rückwärts",
        WoodlandAction.MoveLeft => "Links",
        WoodlandAction.MoveRight => "Rechts",
        WoodlandAction.Sprint => "Sprinten",
        WoodlandAction.Crouch => "Ducken",
        WoodlandAction.LeanLeft => "Nach links lehnen",
        WoodlandAction.LeanRight => "Nach rechts lehnen",
        WoodlandAction.Fire => "Schlagen, schießen, setzen",
        WoodlandAction.Aim => "Zielen, abbrechen",
        WoodlandAction.Reload => "Nachladen, drehen",
        WoodlandAction.Interact => "Interagieren",
        WoodlandAction.CancelPlan => "Plan abbrechen",
        WoodlandAction.Hotbar1 => "Hotbar 1",
        WoodlandAction.Hotbar2 => "Hotbar 2",
        WoodlandAction.Hotbar3 => "Hotbar 3",
        WoodlandAction.Hotbar4 => "Hotbar 4",
        WoodlandAction.Hotbar5 => "Hotbar 5",
        WoodlandAction.Hotbar6 => "Hotbar 6",
        WoodlandAction.Hotbar7 => "Hotbar 7",
        WoodlandAction.Hotbar8 => "Hotbar 8",
        WoodlandAction.Hotbar9 => "Hotbar 9",
        WoodlandAction.Hotbar0 => "Hotbar 0",
        WoodlandAction.Respawn => "Neu starten",
        WoodlandAction.Orbit => "Kamera drehen",
        WoodlandAction.RotateCamera => "Kamera 90° nach links",
        WoodlandAction.Inventory => "Inventar",
        WoodlandAction.Build => "Bauauswahl",
        WoodlandAction.Drop => "Ablegen",
        WoodlandAction.Debug => "Debug-Anzeige",
        WoodlandAction.Cheat => "Testausrüstung",
        WoodlandAction.Fullscreen => "Vollbild",
        _ => action.ToString()
    };

    public static string Group(WoodlandAction action) => action switch
    {
        WoodlandAction.MoveForward or WoodlandAction.MoveBack or WoodlandAction.MoveLeft
            or WoodlandAction.MoveRight or WoodlandAction.Sprint or WoodlandAction.Crouch
            or WoodlandAction.LeanLeft or WoodlandAction.LeanRight => "Bewegung",
        WoodlandAction.Fire or WoodlandAction.Aim or WoodlandAction.Reload
            or WoodlandAction.Interact or WoodlandAction.CancelPlan
            or WoodlandAction.Hotbar1 or WoodlandAction.Hotbar2 or WoodlandAction.Hotbar3
            or WoodlandAction.Hotbar4 or WoodlandAction.Hotbar5 or WoodlandAction.Hotbar6
            or WoodlandAction.Hotbar7 or WoodlandAction.Hotbar8 or WoodlandAction.Hotbar9
            or WoodlandAction.Hotbar0 or WoodlandAction.Respawn => "Kampf und Werkzeuge",
        WoodlandAction.Orbit or WoodlandAction.RotateCamera => "Kamera",
        WoodlandAction.Inventory or WoodlandAction.Build or WoodlandAction.Drop => "Inventar und Bau",
        _ => "Anzeige"
    };

    public static void BeginListen(WoodlandAction action, int slot)
    {
        Listening = true;
        ListenAction = action;
        ListenSlot = slot;
        Notice = "Taste oder Maustaste drücken  ·  Esc bricht ab  ·  Entf löscht";
    }

    public static void CancelListen()
    {
        Listening = false;
        Notice = "";
    }

    public static bool TickListen()
    {
        if (!Listening) return false;
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard?.escapeKey.wasPressedThisFrame == true)
        {
            CancelListen();
            return true;
        }
        if (keyboard?.deleteKey.wasPressedThisFrame == true || keyboard?.backspaceKey.wasPressedThisFrame == true)
        {
            Assign(ListenAction,ListenSlot,0);
            Listening = false;
            Notice = Title(ListenAction)+" ist unbelegt";
            return true;
        }
        int captured = Capture(keyboard,mouse);
        if (captured == 0) return false;
        if (captured == (int)Key.Escape) return false;
        Assign(ListenAction,ListenSlot,captured);
        Listening = false;
        return true;
    }

    public static string Name(int bind)
    {
        if (bind == 0) return "—";
        if (bind < 0) return bind switch
        {
            -1 => "Linksklick",
            -2 => "Rechtsklick",
            -3 => "Mittlere Maustaste",
            -4 => "Maus 4",
            -5 => "Maus 5",
            _ => "Maus"
        };
        return (Key)bind switch
        {
            Key.LeftShift or Key.RightShift => "Shift",
            Key.LeftCtrl or Key.RightCtrl => "Strg",
            Key.LeftAlt or Key.RightAlt => "Alt",
            Key.Space => "Leertaste",
            Key.Enter => "Enter",
            Key.NumpadEnter => "Num Enter",
            Key.Escape => "Esc",
            Key.Tab => "Tab",
            Key.Backspace => "Rücktaste",
            Key.Delete => "Entf",
            Key.CapsLock => "Feststell",
            Key.UpArrow => "Pfeil hoch",
            Key.DownArrow => "Pfeil runter",
            Key.LeftArrow => "Pfeil links",
            Key.RightArrow => "Pfeil rechts",
            Key.Digit0 => "0", Key.Digit1 => "1", Key.Digit2 => "2", Key.Digit3 => "3", Key.Digit4 => "4",
            Key.Digit5 => "5", Key.Digit6 => "6", Key.Digit7 => "7", Key.Digit8 => "8", Key.Digit9 => "9",
            Key.Numpad0 => "Num 0", Key.Numpad1 => "Num 1", Key.Numpad2 => "Num 2", Key.Numpad3 => "Num 3",
            Key.Numpad4 => "Num 4", Key.Numpad5 => "Num 5", Key.Numpad6 => "Num 6", Key.Numpad7 => "Num 7",
            Key.Numpad8 => "Num 8", Key.Numpad9 => "Num 9",
            var key => key.ToString()
        };
    }

    static void Assign(WoodlandAction action, int slot, int bind)
    {
        string stolen = "";
        if (bind != 0)
        {
            for (int other=0; other<(int)WoodlandAction.Count; other++)
            for (int i=0; i<Slots; i++)
            {
                if (other == (int)action && i == slot) continue;
                if (map[other,i] != bind) continue;
                map[other,i] = 0;
                stolen = Title((WoodlandAction)other);
            }
        }
        map[(int)action,slot] = bind;
        if (map[(int)action,0] == 0 && map[(int)action,1] == 0 && Essential(action))
        {
            map[(int)action,0] = defaults[(int)action,0];
            map[(int)action,1] = defaults[(int)action,1];
            Notice = Title(action)+" braucht mindestens eine Taste";
        }
        else Notice = stolen.Length > 0
            ? Name(bind)+" lag auf "+stolen+" und wurde übernommen"
            : Title(action)+" liegt jetzt auf "+Name(bind);
        Save();
    }

    static bool Essential(WoodlandAction action) => action is
        WoodlandAction.MoveForward or WoodlandAction.MoveBack or WoodlandAction.MoveLeft or WoodlandAction.MoveRight
        or WoodlandAction.Fire or WoodlandAction.Interact or WoodlandAction.Inventory;

    static int Capture(Keyboard keyboard, Mouse mouse)
    {
        if (mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame) return MouseBase;
            if (mouse.rightButton.wasPressedThisFrame) return MouseBase-1;
            if (mouse.middleButton.wasPressedThisFrame) return MouseBase-2;
            if (mouse.backButton.wasPressedThisFrame) return MouseBase-3;
            if (mouse.forwardButton.wasPressedThisFrame) return MouseBase-4;
        }
        if (keyboard == null) return 0;
        foreach (var control in keyboard.allKeys)
            if (control.wasPressedThisFrame && control.keyCode != Key.None && control.keyCode != Key.Escape
                && control.keyCode != Key.Delete && control.keyCode != Key.Backspace)
                return (int)control.keyCode;
        return 0;
    }

    static bool Down(int bind, bool pressed)
    {
        if (bind == 0) return false;
        if (bind < 0)
        {
            var button = MouseButton(bind);
            return button != null && (pressed ? button.wasPressedThisFrame : button.isPressed);
        }
        var key = Keyboard.current?[(Key)bind];
        return key != null && (pressed ? key.wasPressedThisFrame : key.isPressed);
    }

    static bool Up(int bind)
    {
        if (bind == 0) return false;
        if (bind < 0)
        {
            var button = MouseButton(bind);
            return button != null && button.wasReleasedThisFrame;
        }
        var key = Keyboard.current?[(Key)bind];
        return key != null && key.wasReleasedThisFrame;
    }

    static ButtonControl MouseButton(int bind)
    {
        var mouse = Mouse.current;
        if (mouse == null) return null;
        return bind switch
        {
            -1 => mouse.leftButton,
            -2 => mouse.rightButton,
            -3 => mouse.middleButton,
            -4 => mouse.backButton,
            -5 => mouse.forwardButton,
            _ => null
        };
    }

    static void ClearDefaults()
    {
        for (int action=0; action<(int)WoodlandAction.Count; action++)
            defaults[action,0] = defaults[action,1] = 0;
    }

    static void Pair(WoodlandAction action, Key primary, Key secondary = Key.None)
    {
        defaults[(int)action,0] = (int)primary;
        defaults[(int)action,1] = secondary == Key.None ? 0 : (int)secondary;
    }

    static void BindMouse(WoodlandAction action, int button) =>
        defaults[(int)action,0] = MouseBase-button;

    static string Pref(WoodlandAction action, int slot) => "woodland.bind."+(int)action+"."+slot;
}
