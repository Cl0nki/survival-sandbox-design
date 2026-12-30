using UnityEngine;

public static class WoodlandSight
{
    public const float MinZoom = 11.3f, MaxZoom = 62, Pitch = 36, VerticalFov = 28, FogBeyondTarget = 49;
    public const float PlayerDayRange = 45, NightFactor = .5f, FireLight = 12, TorchLight = 8;
    public const float LampLight = 14, LampCone = 78, LampPitch = 16, LampSpill = 2.6f, LampHead = .34f;
    public const float WallTorchMount = 1.62f, WallTorchOut = .18f;
    public const float LeanReach = .55f, LeanWalk = 1.25f, LeanIn = 16;
    public const float AimFov = 24, AimZoom = .86f, AimLead = 3.2f, DrawWalk = 1.85f;
    public const float MinMark = 1.35f, TurnRate = 210, FadeTime = .34f;
    const float Preload = 6; // Lean, item bounds and movement while updates are in flight.

    public static float NightRange(float dayRange, float night) =>
        Mathf.Lerp(dayRange, dayRange * NightFactor, Mathf.Clamp01(night));

    // Terrain and buildings stay visible. Loose items and figures use this filter.
    // Light at the target is enough to restore day range beyond the night radius.
    public static bool Seen(Vector3 from, Vector3 target, float dayRange, float night, bool lit)
    {
        float distSq = (target - from).sqrMagnitude;
        if (distSq > dayRange * dayRange) return false;
        return distSq <= NightRange(dayRange, night) * NightRange(dayRange, night) || lit;
    }

    // Look direction does not hide figures or loot. Only buildings interrupt the view.
    public static bool Watched(Vector3 from, Vector3 target, float dayRange, float night, bool lit, bool clear) =>
        Seen(from, target, dayRange, night, lit) && clear;

    public static Vector3 LeanShift(float aim, float lean) =>
        Quaternion.Euler(0, aim, 0) * Vector3.right * (lean * LeanReach);

    public static float EyeHeight(bool crouch) => crouch ? .95f : 1.45f;

    public static Vector3 Eye(Vector3 feet, float aim, float lean, bool crouch) =>
        feet + Vector3.up * EyeHeight(crouch) + LeanShift(aim, lean);

    // A cursor on the figure hits the ground at the feet. Aim ahead at look height.
    public static Vector3 ClearMark(Vector3 feet, Vector3 point, float aim)
    {
        var flat = point - feet;
        flat.y = 0;
        if (flat.sqrMagnitude >= MinMark * MinMark) return point;
        var dir = flat.sqrMagnitude > 1e-4f ? flat.normalized : Quaternion.Euler(0, aim, 0) * Vector3.forward;
        var pushed = feet + dir * MinMark;
        pushed.y = point.y <= feet.y + .45f ? feet.y + EyeHeight(false) : point.y;
        return pushed;
    }

    public static bool FarMark(Vector3 feet, Vector3 point)
    {
        var flat = point - feet;
        flat.y = 0;
        return flat.sqrMagnitude >= MinMark * MinMark;
    }

    public static float Turn(float current, float want, float dt) =>
        Mathf.MoveTowardsAngle(current, want, TurnRate * Mathf.Max(0, dt));

    public static float Fade(float alpha, bool visible, float dt) =>
        Mathf.MoveTowards(alpha, visible ? 1 : 0, Mathf.Max(0, dt) / FadeTime);

    public static float Pace(bool crouch, bool busy, bool sprint, float lean, bool drawing = false)
    {
        if (crouch || busy) return 1.7f;
        if (drawing) return DrawWalk;
        if (sprint) return 6.4f;
        return Mathf.Abs(lean) > .2f ? LeanWalk : 3.7f;
    }

    public static bool Lit(Vector3 target, Vector3 light, float radius) =>
        (target - light).sqrMagnitude <= radius * radius;

    public static Vector3 LampOrigin(SiteData lamp) => lamp.Point + Vector3.up * LampHead;

    public static Vector3 LampBeam(SiteData lamp) =>
        lamp.Basis * Quaternion.Euler(LampPitch, 0, 0) * Vector3.forward;

    // Floodlights keep a short spill around the housing and a bright cone in front.
    public static bool Covers(Vector3 target, Vector3 light, float radius, Vector3 forward = default, float cone = 360)
    {
        if (cone >= 359f) return Lit(target, light, radius);
        if (Lit(target, light, LampSpill)) return true;
        var delta = target - light;
        float distSq = delta.sqrMagnitude;
        if (distSq > radius * radius || distSq < .0001f) return distSq < .0001f;
        return Vector3.Angle(forward, delta) <= cone * .5f;
    }

    // Cover all camera rotations, including the upper corners at full zoom.
    // Fog depth is measured from the camera, but streaming is centred on the player.
    public static float ItemRadius(float aspect)
    {
        float far = MaxZoom + FogBeyondTarget;
        float halfHeight = far * Mathf.Tan(VerticalFov * .5f * Mathf.Deg2Rad);
        float pitch = Pitch * Mathf.Deg2Rad;
        float forward = FogBeyondTarget * Mathf.Cos(pitch) + halfHeight * Mathf.Sin(pitch);
        float side = halfHeight * Mathf.Clamp(aspect,16f/9,4f);
        float corner = Mathf.Sqrt(forward*forward + side*side);
        return Mathf.Ceil(Mathf.Max(corner,MaxZoom*Mathf.Cos(pitch)) + Preload);
    }
}
