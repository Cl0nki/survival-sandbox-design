using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public sealed class WoodlandSoundClip
{
    public string id, pack, path;
}

[Serializable]
public sealed class WoodlandSoundCue
{
    public string id, title, group, hint, search;
    public string[] clips;
    public float volume = .7f, pitch = 1f, pitchSpread, volumeSpread, start, length, range = 32f;
    public bool spatial, loop;
}

[Serializable]
public sealed class WoodlandSoundBankData
{
    public WoodlandSoundClip[] clips;
    public WoodlandSoundCue[] cues;
}

// Action-to-clip map written by tools/soundbank. Missing files stay silent.
public sealed class WoodlandSoundBank
{
    public static WoodlandSoundBank Current { get; private set; }

    readonly Dictionary<string,WoodlandSoundCue> cues = new();
    readonly Dictionary<string,AudioClip> loaded = new();
    public string Folder { get; private set; }
    public string BankPath { get; private set; }
    DateTime stamp;

    public static WoodlandSoundBank Load()
    {
        Current = new WoodlandSoundBank();
        Current.Open();
        return Current;
    }

    public WoodlandSoundCue Cue(string id)
    {
        if (id != null && cues.TryGetValue(id,out var cue)) return cue;
        return new WoodlandSoundCue { id = id, clips = string.IsNullOrEmpty(id) ? Array.Empty<string>() : new[] { id }, volume = .7f, pitch = 1, range = 32, spatial = true };
    }

    public float Volume(string id, float mix = 1) => Cue(id).volume*mix;

    public AudioClip Clip(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (loaded.TryGetValue(id,out var clip) && clip) return clip;
        clip = null;
        if (!string.IsNullOrEmpty(Folder)) clip = WoodlandWav.Load(Path.Combine(Folder,id+".wav"));
        if (!clip) clip = Resources.Load<AudioClip>("WoodlandSound/"+id);
        loaded[id] = clip;
        return clip;
    }

    public bool ReloadIfChanged()
    {
        if (string.IsNullOrEmpty(BankPath) || !File.Exists(BankPath)) return false;
        var next = File.GetLastWriteTimeUtc(BankPath);
        if (next == stamp) return false;
        Open();
        return true;
    }

    void Open()
    {
        cues.Clear();
        loaded.Clear();
        BankPath = FindBank();
        Folder = FindFolder(BankPath);
        stamp = !string.IsNullOrEmpty(BankPath) && File.Exists(BankPath) ? File.GetLastWriteTimeUtc(BankPath) : DateTime.MinValue;
        string json = null;
        if (!string.IsNullOrEmpty(BankPath) && File.Exists(BankPath)) json = File.ReadAllText(BankPath);
        else
        {
            var asset = Resources.Load<TextAsset>("WoodlandSoundBank");
            if (asset) json = asset.text;
        }
        if (string.IsNullOrEmpty(json)) return;
        var data = JsonUtility.FromJson<WoodlandSoundBankData>(json);
        if (data?.cues == null) return;
        foreach (var cue in data.cues)
        {
            if (cue == null || string.IsNullOrEmpty(cue.id)) continue;
            if (cue.clips == null) cue.clips = Array.Empty<string>();
            if (cue.pitch <= 0) cue.pitch = 1;
            if (cue.range <= 0) cue.range = 32;
            cues[cue.id] = cue;
        }
    }

    static string FindBank()
    {
        string commanded = Arg("-woodlandSoundBank");
        if (!string.IsNullOrEmpty(commanded) && File.Exists(commanded)) return commanded;
        foreach (var candidate in Candidates("WoodlandSoundBank.json"))
            if (File.Exists(candidate)) return candidate;
        return null;
    }

    static string FindFolder(string bankPath)
    {
        string commanded = Arg("-woodlandSound");
        if (!string.IsNullOrEmpty(commanded) && Directory.Exists(commanded)) return commanded;
        if (!string.IsNullOrEmpty(bankPath))
        {
            string beside = Path.Combine(Path.GetDirectoryName(bankPath) ?? "","WoodlandSound");
            if (Directory.Exists(beside)) return beside;
        }
        foreach (var candidate in Candidates("WoodlandSound"))
            if (Directory.Exists(candidate)) return candidate;
        return null;
    }

    static IEnumerable<string> Candidates(string name)
    {
        yield return Path.Combine(Application.dataPath,"Resources",name);
        var dir = new DirectoryInfo(Application.dataPath);
        for (int i=0; i<6 && dir != null; i++, dir = dir.Parent)
            yield return Path.Combine(dir.FullName,"Assets","Resources",name);
    }

    static string Arg(string name)
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args,name);
        return i >= 0 && i+1 < args.Length ? args[i+1] : null;
    }
}
