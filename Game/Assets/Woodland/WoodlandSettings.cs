using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Client display, mix and camera. The dedicated server never loads these values.
static class WoodlandSettings
{
    public const int QualityLow = 0, QualityMedium = 1, QualityHigh = 2, QualityUltra = 3, QualityCustom = 4;
    public const int Windowed = 0, Borderless = 1, Exclusive = 2;

    const string MasterKey = "woodland.master";
    const string AmbienceKey = "woodland.ambience";
    const string EffectsKey = "woodland.effects";
    const string UiKey = "woodland.ui";
    const string MuteKey = "woodland.muteUnfocused";
    const string VSyncKey = "woodland.vsync";
    const string FullscreenKey = "woodland.fullscreen";
    const string DisplayKey = "woodland.display";
    const string WidthKey = "woodland.width";
    const string HeightKey = "woodland.height";
    const string FrameKey = "woodland.frameLimit";
    const string QualityKey = "woodland.quality";
    const string ShadowKey = "woodland.shadows";
    const string AaKey = "woodland.aa";
    const string ScaleKey = "woodland.renderScale";
    const string ShadowDistKey = "woodland.shadowDistance";
    const string OrbitKey = "woodland.orbit";
    const string InvertKey = "woodland.invertOrbit";

    static readonly int[] Frames = { 30,60,90,120,144,0 };
    static UniversalRenderPipelineAsset pipeline;
    static float shadowDistance = 105f;

    public static float Master { get; private set; } = 1f;
    public static float Ambience { get; private set; } = 1f;
    public static float Effects { get; private set; } = 1f;
    public static float Ui { get; private set; } = 1f;
    public static bool MuteUnfocused { get; private set; } = true;
    public static bool VSync { get; private set; }
    public static bool Fullscreen { get; private set; }
    public static int Display { get; private set; }
    public static int Width { get; private set; } = 1280;
    public static int Height { get; private set; } = 720;
    public static int FrameLimit { get; private set; } = 60;
    public static int Quality { get; private set; } = QualityHigh;
    public static int Shadows { get; private set; } = 3;
    public static int AntiAliasing { get; private set; } = 4;
    public static float RenderScale { get; private set; } = 1f;
    public static float ShadowDistance => shadowDistance;
    public static float OrbitSensitivity { get; private set; } = 1f;
    public static bool InvertOrbit { get; private set; }

    public static void Load(bool applyDisplay)
    {
        Master = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey,1f));
        Ambience = Mathf.Clamp01(PlayerPrefs.GetFloat(AmbienceKey,1f));
        Effects = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey,1f));
        Ui = Mathf.Clamp01(PlayerPrefs.GetFloat(UiKey,1f));
        MuteUnfocused = PlayerPrefs.GetInt(MuteKey,1) != 0;
        VSync = PlayerPrefs.GetInt(VSyncKey,0) != 0;
        Fullscreen = PlayerPrefs.GetInt(FullscreenKey,Screen.fullScreen ? 1 : 0) != 0;
        Display = Mathf.Clamp(PlayerPrefs.GetInt(DisplayKey,Fullscreen ? Borderless : Windowed),Windowed,Exclusive);
        Fullscreen = Display != Windowed;
        Width = Mathf.Max(960,PlayerPrefs.GetInt(WidthKey,Screen.width > 0 ? Screen.width : 1280));
        Height = Mathf.Max(540,PlayerPrefs.GetInt(HeightKey,Screen.height > 0 ? Screen.height : 720));
        FrameLimit = PlayerPrefs.GetInt(FrameKey,60);
        Quality = Mathf.Clamp(PlayerPrefs.GetInt(QualityKey,QualityHigh),QualityLow,QualityCustom);
        Shadows = Mathf.Clamp(PlayerPrefs.GetInt(ShadowKey,3),0,3);
        AntiAliasing = PlayerPrefs.GetInt(AaKey,4);
        RenderScale = Mathf.Clamp(PlayerPrefs.GetFloat(ScaleKey,1f),.5f,1f);
        shadowDistance = Mathf.Clamp(PlayerPrefs.GetFloat(ShadowDistKey,105f),40f,140f);
        OrbitSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(OrbitKey,1f),.4f,2.5f);
        InvertOrbit = PlayerPrefs.GetInt(InvertKey,0) != 0;
        if (Quality != QualityCustom) ApplyPreset(Quality,false);
        WoodlandBinds.Load();
        ApplyAudio();
        ApplySync();
        ApplyGraphics();
        if (applyDisplay) ApplyDisplay();
    }

    public static void Tick()
    {
        AudioListener.pause = MuteUnfocused && !Application.isFocused;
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

    public static void SetUi(float value)
    {
        Ui = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(UiKey,Ui);
        PlayerPrefs.Save();
    }

    public static void SetMuteUnfocused(bool on)
    {
        MuteUnfocused = on;
        PlayerPrefs.SetInt(MuteKey,on ? 1 : 0);
        Tick();
        PlayerPrefs.Save();
    }

    public static void SetVSync(bool on)
    {
        VSync = on;
        PlayerPrefs.SetInt(VSyncKey,on ? 1 : 0);
        ApplySync();
        PlayerPrefs.Save();
    }

    public static void SetDisplay(int mode)
    {
        Display = Mathf.Clamp(mode,Windowed,Exclusive);
        Fullscreen = Display != Windowed;
        if (Display == Windowed) RememberWindow();
        PlayerPrefs.SetInt(DisplayKey,Display);
        PlayerPrefs.SetInt(FullscreenKey,Fullscreen ? 1 : 0);
        PlayerPrefs.Save();
        ApplyDisplay();
    }

    public static void CycleDisplay(int step) => SetDisplay((Display+step+3)%3);

    public static void ToggleFullscreen()
    {
        if (Display == Windowed && !Screen.fullScreen) SetDisplay(Borderless);
        else SetDisplay(Windowed);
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

    public static void CycleFrameLimit(int step)
    {
        int index = 0;
        for (int i=0; i<Frames.Length; i++) if (Frames[i] == FrameLimit) { index = i; break; }
        FrameLimit = Frames[(index+step+Frames.Length)%Frames.Length];
        PlayerPrefs.SetInt(FrameKey,FrameLimit);
        ApplySync();
        PlayerPrefs.Save();
    }

    public static void CycleQuality(int step)
    {
        int next = Quality == QualityCustom ? (step > 0 ? QualityLow : QualityUltra) : (Quality+step+4)%4;
        ApplyPreset(next,true);
    }

    public static void CycleShadows(int step)
    {
        Shadows = (Shadows+step+4)%4;
        MarkCustom();
        PlayerPrefs.SetInt(ShadowKey,Shadows);
        ApplyGraphics();
        PlayerPrefs.Save();
    }

    public static void CycleAntiAliasing(int step)
    {
        int[] modes = { 0,2,4,8 };
        int index = 0;
        for (int i=0; i<modes.Length; i++) if (modes[i] == AntiAliasing) { index = i; break; }
        AntiAliasing = modes[(index+step+modes.Length)%modes.Length];
        MarkCustom();
        PlayerPrefs.SetInt(AaKey,AntiAliasing);
        ApplyGraphics();
        PlayerPrefs.Save();
    }

    public static void SetRenderScale(float value)
    {
        RenderScale = Mathf.Clamp(value,.5f,1f);
        MarkCustom();
        PlayerPrefs.SetFloat(ScaleKey,RenderScale);
        ApplyGraphics();
        PlayerPrefs.Save();
    }

    public static void SetShadowDistance(float value)
    {
        shadowDistance = Mathf.Clamp(value,40f,140f);
        MarkCustom();
        PlayerPrefs.SetFloat(ShadowDistKey,shadowDistance);
        ApplyGraphics();
        PlayerPrefs.Save();
    }

    public static void SetOrbitSensitivity(float value)
    {
        OrbitSensitivity = Mathf.Clamp(value,.4f,2.5f);
        PlayerPrefs.SetFloat(OrbitKey,OrbitSensitivity);
        PlayerPrefs.Save();
    }

    public static void SetInvertOrbit(bool on)
    {
        InvertOrbit = on;
        PlayerPrefs.SetInt(InvertKey,on ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void ResetAudio()
    {
        SetMaster(1f); SetAmbience(1f); SetEffects(1f); SetUi(1f); SetMuteUnfocused(true);
    }

    public static void ResetGraphics()
    {
        VSync = false;
        Display = Windowed;
        Fullscreen = false;
        FrameLimit = 60;
        ApplyPreset(QualityHigh,false);
        PlayerPrefs.SetInt(VSyncKey,0);
        PlayerPrefs.SetInt(DisplayKey,Display);
        PlayerPrefs.SetInt(FullscreenKey,0);
        PlayerPrefs.SetInt(FrameKey,FrameLimit);
        ApplySync();
        ApplyGraphics();
        ApplyDisplay();
        PlayerPrefs.Save();
    }

    public static void ResetGame()
    {
        SetOrbitSensitivity(1f);
        SetInvertOrbit(false);
    }

    public static void RememberWindow()
    {
        if (Screen.fullScreen || Screen.width <= 0 || Screen.height <= 0) return;
        Width = Screen.width;
        Height = Screen.height;
    }

    public static string ResolutionLabel() => Width+" × "+Height;
    public static string DisplayLabel() => Display switch { Borderless => "Randlos", Exclusive => "Vollbild", _ => "Fenster" };
    public static string FrameLabel() => FrameLimit <= 0 ? "Unbegrenzt" : FrameLimit+" FPS";
    public static string QualityLabel() => Quality switch
    {
        QualityLow => "Niedrig", QualityMedium => "Mittel", QualityUltra => "Ultra", QualityCustom => "Benutzerdefiniert", _ => "Hoch"
    };
    public static string ShadowLabel() => Shadows switch { 0 => "Aus", 1 => "Niedrig", 2 => "Mittel", _ => "Hoch" };
    public static string AaLabel() => AntiAliasing <= 0 ? "Aus" : AntiAliasing+"x";

    static void ApplyPreset(int preset, bool persist)
    {
        Quality = preset;
        switch (preset)
        {
            case QualityLow: Shadows = 0; AntiAliasing = 0; RenderScale = .7f; shadowDistance = 40f; break;
            case QualityMedium: Shadows = 2; AntiAliasing = 2; RenderScale = .85f; shadowDistance = 70f; break;
            case QualityUltra: Shadows = 3; AntiAliasing = 4; RenderScale = 1f; shadowDistance = 140f; break;
            default: Shadows = 3; AntiAliasing = 4; RenderScale = 1f; shadowDistance = 105f; Quality = QualityHigh; break;
        }
        if (!persist) return;
        PlayerPrefs.SetInt(QualityKey,Quality);
        PlayerPrefs.SetInt(ShadowKey,Shadows);
        PlayerPrefs.SetInt(AaKey,AntiAliasing);
        PlayerPrefs.SetFloat(ScaleKey,RenderScale);
        PlayerPrefs.SetFloat(ShadowDistKey,shadowDistance);
        ApplyGraphics();
        PlayerPrefs.Save();
    }

    static void MarkCustom()
    {
        Quality = QualityCustom;
        PlayerPrefs.SetInt(QualityKey,Quality);
    }

    static void ApplyAudio() => AudioListener.volume = Master;

    static void ApplySync()
    {
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        Application.targetFrameRate = VSync ? -1 : FrameLimit <= 0 ? -1 : FrameLimit;
    }

    static void ApplyDisplay()
    {
        var mode = Display == Exclusive ? FullScreenMode.ExclusiveFullScreen
            : Display == Borderless ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        Screen.SetResolution(Width,Height,mode);
    }

    static void ApplyGraphics()
    {
        var urp = Pipeline();
        QualitySettings.shadows = Shadows == 0 ? UnityEngine.ShadowQuality.Disable : Shadows == 1 ? UnityEngine.ShadowQuality.HardOnly : UnityEngine.ShadowQuality.All;
        QualitySettings.shadowResolution = Shadows <= 1 ? UnityEngine.ShadowResolution.Low : Shadows == 2 ? UnityEngine.ShadowResolution.Medium : UnityEngine.ShadowResolution.High;
        QualitySettings.antiAliasing = AntiAliasing;
        QualitySettings.shadowDistance = shadowDistance;
        if (!urp) return;
        urp.msaaSampleCount = AntiAliasing <= 1 ? 1 : AntiAliasing;
        urp.renderScale = RenderScale;
        urp.shadowDistance = Shadows == 0 ? 0f : shadowDistance;
        urp.mainLightShadowmapResolution = Shadows <= 1 ? 1024 : Shadows == 2 ? 2048 : 4096;
    }

    static UniversalRenderPipelineAsset Pipeline()
    {
        if (pipeline) return pipeline;
        var current = QualitySettings.renderPipeline as UniversalRenderPipelineAsset
            ?? GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset
            ?? GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
        if (!current) return null;
        pipeline = Object.Instantiate(current);
        pipeline.name = current.name+" Runtime";
        QualitySettings.renderPipeline = pipeline;
        GraphicsSettings.defaultRenderPipeline = pipeline;
        return pipeline;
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
