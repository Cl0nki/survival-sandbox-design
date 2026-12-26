using UnityEngine;

// Server-owned day cycle. Session start is full daylight; late joiners receive the current time.
public static class WoodlandClock
{
    public const float DaySeconds = 40 * 60;
    public const float NightSeconds = 20 * 60;
    public const float CycleSeconds = DaySeconds + NightSeconds;
    public const float DawnSeconds = 90;
    public const float StartSeconds = DawnSeconds;

    public static float Wrap(float seconds)
    {
        float cycle = seconds % CycleSeconds;
        return cycle < 0 ? cycle + CycleSeconds : cycle;
    }

    public static float NightAmount(float seconds)
    {
        float t = Wrap(seconds);
        if (t < DawnSeconds) return 1 - t / DawnSeconds;
        if (t < DaySeconds - DawnSeconds) return 0;
        if (t < DaySeconds) return (t - (DaySeconds - DawnSeconds)) / DawnSeconds;
        if (t < CycleSeconds - DawnSeconds) return 1;
        return 1 - (t - (CycleSeconds - DawnSeconds)) / DawnSeconds;
    }

    public static bool Night(float seconds) => NightAmount(seconds) >= .95f;

    public static string Phase(float seconds)
    {
        float t = Wrap(seconds);
        float night = NightAmount(seconds);
        if (night <= .05f) return "Tag";
        if (night >= .95f) return "Nacht";
        return t < DaySeconds ? "Abend" : "Morgen";
    }

    public static float FullNightSeconds => DaySeconds + DawnSeconds;

    public static string Stamp(float seconds)
    {
        int t = Mathf.FloorToInt(Wrap(seconds));
        return $"{t / 60:00}:{t % 60:00}";
    }
}
