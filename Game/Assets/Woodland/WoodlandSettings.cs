using System.Collections.Generic;
using UnityEngine;

// Client display and mix. The dedicated server never loads these values.
static class WoodlandSettings
{
    const string MasterKey = "woodland.master";
    const string AmbienceKey = "woodland.ambience";
    const string EffectsKey = "woodland.effects";
    const string VSyncKey = "woodland.vsync";
    const string FullscreenKey = "woodland.fullscreen";
    const string WidthKey = "woodland.width";
    const string HeightKey = "woodland.height";

    public static float Master { get; private set; } = 1f;
    public static float Ambience { get; private set; } = 1f;
    public static float Effects { get; private set; } = 1f;
    public static bool VSync { get; private set; }
    public static bool Fullscreen { get; private set; }
    public static int Width { get; private set; } = 1280;
    public static int Height { get; private set; } = 720;

    public static void Load(bool applyDisplay)
    {
        Master = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey,1f));
        Ambience = Mathf.Clamp01(PlayerPrefs.GetFloat(AmbienceKey,1f));
        Effects = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey,1f));
        VSync = PlayerPrefs.GetInt(VSyncKey,0) != 0;
        Fullscreen = PlayerPrefs.GetInt(FullscreenKey,Screen.fullScreen ? 1 : 0) != 0;
        Width = Mathf.Max(960,PlayerPrefs.GetInt(WidthKey,Screen.width > 0 ? Screen.width : 1280));
        Height = Mathf.Max(540,PlayerPrefs.GetInt(HeightKey,Screen.height > 0 ? Screen.height : 720));
        ApplyAudio();
        ApplySync();
        if (applyDisplay) ApplyDisplay();
    }

    public static void SetMaster(float value)
    {
        Master = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MasterKey,Master);
        ApplyAudio();
        PlayerPrefs.Save();
    }

    public static void SetAmbience(float value)
    {
        Ambience = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(AmbienceKey,Ambience);
        PlayerPrefs.Save();
    }

    public static void SetEffects(float value)
    {
        Effects = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(EffectsKey,Effects);
        PlayerPrefs.Save();
    }

    public static void SetVSync(bool on)
    {
        VSync = on;
        PlayerPrefs.SetInt(VSyncKey,on ? 1 : 0);
        ApplySync();
        PlayerPrefs.Save();
    }

    public static void ToggleFullscreen()
    {
        if (Fullscreen || Screen.fullScreen)
        {
            Fullscreen = false;
            Screen.SetResolution(Width,Height,FullScreenMode.Windowed);
        }
        else
        {
            RememberWindow();
            Fullscreen = true;
            Screen.SetResolution(Width,Height,FullScreenMode.FullScreenWindow);
        }
        PlayerPrefs.SetInt(FullscreenKey,Fullscreen ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void CycleResolution(int step)
    {
        var modes = Resolutions();
        int index = 0;
        for (int i=0; i<modes.Count; i++)
            if (modes[i].x == Width && modes[i].y == Height) { index = i; break; }
        index = (index+step+modes.Count)%modes.Count;
        Width = modes[index].x;
        Height = modes[index].y;
        PlayerPrefs.SetInt(WidthKey,Width);
        PlayerPrefs.SetInt(HeightKey,Height);
        PlayerPrefs.Save();
        ApplyDisplay();
    }

    public static void RememberWindow()
    {
        if (Screen.fullScreen || Screen.width <= 0 || Screen.height <= 0) return;
        Width = Screen.width;
        Height = Screen.height;
    }

    public static string ResolutionLabel() => Width+" × "+Height;

    static void ApplyAudio() => AudioListener.volume = Master;

    static void ApplySync()
    {
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        Application.targetFrameRate = VSync ? -1 : 60;
    }

    static void ApplyDisplay()
    {
        Screen.SetResolution(Width,Height,Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }

    static List<Vector2Int> Resolutions()
    {
        var modes = new List<Vector2Int>();
        void Add(int width, int height)
        {
            if (width < 960 || height < 540) return;
            foreach (var mode in modes)
                if (mode.x == width && mode.y == height) return;
            modes.Add(new Vector2Int(width,height));
        }
        Add(1280,720);
        Add(1600,900);
        Add(1920,1080);
        Add(2560,1440);
        Add(Screen.currentResolution.width,Screen.currentResolution.height);
        foreach (var mode in Screen.resolutions) Add(mode.width,mode.height);
        Add(Width,Height);
        modes.Sort((a,b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return modes;
    }
}
