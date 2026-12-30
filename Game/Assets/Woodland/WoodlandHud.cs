using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
using Pose = WoodlandWire.Pose;
using static WoodlandBagUI;
using static WoodlandWire;

sealed class WoodlandHud
{
    public bool Exerted;
    sealed class Meter
    {
        readonly Label number;
        readonly VisualElement fill;
        int previous = -1;

        public Meter(VisualElement parent, string title, string color)
        {
            var row = Add<VisualElement>(parent,"meter-heading");
            Add<Label>(row,"meter-name").text = title;
            number = Add<Label>(row,"meter-value");
            fill = Add<VisualElement>(Add<VisualElement>(parent,"meter-track"),"meter-fill");
            fill.AddToClassList(color);
        }

        public void Set(int value)
        {
            if (value == previous) return;
            previous = value;
            number.text = value.ToString();
            fill.style.width = Length.Percent(value);
        }
    }

    readonly Meter health, food, stamina;
    readonly VisualElement meters, death, marker, pointer, buildInfo;
    readonly Label distance, respawn, phase, ammo, stamp, fps;
    string lastAmmo;
    string lastPhase;
    string lastFps;
    float fpsTime;
    int fpsFrames;
    readonly Dictionary<int,Vector3> markers = new();
    public bool Dead { get; private set; }
    public int MarkerCount => markers.Count;
    public Vitals State { get; private set; }
    int lastMetres = -1;

    public WoodlandHud(VisualElement layer)
    {
        meters = Add<VisualElement>(layer,"meters");
        phase = Add<Label>(meters,"day-phase");
        health = new Meter(meters,"Gesundheit","health");
        food = new Meter(meters,"Sättigung","food");
        stamina = new Meter(meters,"Ausdauer","stamina");
        ammo = Add<Label>(meters,"ammo");
        buildInfo = Add<VisualElement>(layer,"build-info");
        stamp = Add<Label>(buildInfo,"build-stamp");
        stamp.text = BuildStamp();
        fps = Add<Label>(buildInfo,"build-fps");
        Show(buildInfo,false);
        marker = Add<VisualElement>(layer,"loot-marker");
        pointer = Add<VisualElement>(marker,"bearing");
        Add<VisualElement>(pointer,"arrow");
        distance = Add<Label>(marker,"distance");
        death = Add<VisualElement>(layer,"death");
        Add<Label>(death,"death-title").text = "Gestorben";
        respawn = Add<Label>(death,"respawn");
        SetBed(false);
        SetPhase("Tag");
        Show(meters,false);
        Show(ammo,false);
        Show(marker,false);
        Show(death,false);
    }

    public void SetBed(bool active) => respawn.text = "<color=#FFC443>Enter</color>   " +
        (active ? "Am Schlafsack neu starten · Falls belegt: Lichtung" : "In der Nähe der Lichtung neu starten");

    public void Accept(Vitals state)
    {
        State = state;
        if (state.Stamina < 100) Exerted = true;
        Dead = state.Health == 0;
        Show(death,Dead);
        health.Set(state.Health);
        food.Set(state.Food);
        stamina.Set(state.Stamina);
    }

    public void SetAmmo(BagState bag, Pose pose)
    {
        string text = "";
        if (bag.Slots.Length > 0)
        {
            var held = bag.Slots[bag.Selected].Kind;
            int Count(Item kind)
            {
                int total = 0;
                for (int i=0; i<bag.Slots.Length; i++)
                    if (bag.Slots[i].Kind == kind) total += bag.Slots[i].Count;
                return total;
            }
            int Mags(Item kind)
            {
                int total = 0;
                for (int i=0; i<bag.Slots.Length; i++)
                    if (bag.Slots[i].Kind == kind) total++;
                return total;
            }
            if (held == Item.Bow) text = $"Pfeile  {Count(Item.Arrow)}";
            else if (WoodlandArms.MagItem(held))
                text = $"{WoodlandArms.Title(held)}  {bag.Slots[bag.Selected].Fill}/{WoodlandArms.Capacity(held)}  ·  {Count(WoodlandArms.AmmoOf(held))}";
            else if (WoodlandArms.Try(held,out var spec) && spec.Firearm)
                text = spec.UsesMagazine
                    ? $"{spec.Title}  {pose.Loaded}/{spec.Magazine}  ·  {Mags(spec.MagItem)} Mag.  ·  {Count(spec.Ammo)}"
                    : $"{spec.Title}  {pose.Loaded}/{spec.Magazine}  ·  {Count(spec.Ammo)}";
            else if (WoodlandArms.Try(held,out spec) && spec.Kind is ArmKind.Thrown or ArmKind.Charge or ArmKind.Mine)
                text = $"{spec.Title}  {Count(held)}";
        }
        if (text == lastAmmo) return;
        lastAmmo = text;
        ammo.text = text;
        Show(ammo,text.Length > 0);
    }

    public void Accept(LootMarker message)
    {
        if (message.Removed != 0) markers.Remove(message.Id);
        else markers[message.Id] = message.Position;
    }

    public void SetPhase(string text)
    {
        if (text == lastPhase) return;
        phase.text = text;
        lastPhase = text;
    }

    public void SetDebug(bool open) => Show(buildInfo,open);

    public void Update(Vector3 position, float yaw, bool open, float width, bool building)
    {
        TickFps();
        meters.EnableInClassList("compact",width < (building ? 1240 : 1100));
        Show(meters,State.Health > 0 && !open);
        Show(marker,!open && !Dead && markers.Count > 0);
        if (open || Dead || markers.Count == 0) return;
        float nearest = float.MaxValue;
        Vector3 direction = default;
        foreach (var target in markers.Values)
        {
            var delta = target-position;
            delta.y = 0;
            if (delta.sqrMagnitude >= nearest) continue;
            nearest = delta.sqrMagnitude;
            direction = delta;
        }
        int metres = Mathf.RoundToInt(Mathf.Sqrt(nearest));
        if (metres != lastMetres)
        {
            distance.text = $"Dein Beutel  ·  {metres} m";
            lastMetres = metres;
        }
        float bearing = Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg-yaw;
        pointer.style.rotate = new Rotate(Angle.Degrees(bearing));
    }

    void TickFps()
    {
        fpsTime += Time.unscaledDeltaTime;
        fpsFrames++;
        if (fpsTime < .25f) return;
        string next = Mathf.RoundToInt(fpsFrames/fpsTime)+" FPS";
        fpsTime = 0;
        fpsFrames = 0;
        if (next == lastFps) return;
        lastFps = next;
        fps.text = next;
    }

    static string BuildStamp()
    {
        try
        {
            string folder = Path.GetDirectoryName(Application.dataPath);
            string file = Path.Combine(folder,"build-stamp.txt");
            if (File.Exists(file))
            {
                string text = File.ReadAllText(file).Trim();
                if (text.Length > 0) return text;
            }
            string exe = Path.Combine(folder,"Woodland.exe");
            if (File.Exists(exe)) return File.GetLastWriteTime(exe).ToString("dd.MM.yyyy HH:mm");
        }
        catch (System.Exception) {}
#if UNITY_EDITOR
        return "Editor";
#else
        return "";
#endif
    }
}
