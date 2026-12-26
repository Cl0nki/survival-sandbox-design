using UnityEngine;

// Contact damage for the remaining spike barricades. Test values, not a final balance pass.
public static class WoodlandSpikes
{
    public const double Hit = .12, Interval = .4;
    public const float Skin = .06f;
    // Kreuzsperre spikes leave the mesh along local +Z after the construction-pack import.
    public static readonly Vector3 CrossFace = Vector3.forward;

    public static bool Armed(SiteKind kind) => kind is SiteKind.Barricade05 or SiteKind.Barricade06;

    public static bool Contacts(SiteData site, Vector3 feet, float radius, float height)
    {
        if (!site.Complete || !Armed(site.Kind) || radius <= 0 || height <= 0) return false;
        var piece = WoodlandBuildCatalog.Get(site.Kind);
        var local = Quaternion.Inverse(site.Basis)*(feet-site.Point);
        if (local.y+height < 0 || local.y > piece.Height) return false;
        float hx = site.Footprint.x, hz = site.Footprint.y;
        float dx = Mathf.Max(Mathf.Abs(local.x)-hx,0);
        float dz = Mathf.Max(Mathf.Abs(local.z)-hz,0);
        float reach = radius+Skin;
        if (dx*dx+dz*dz > reach*reach) return false;
        if (site.Kind == SiteKind.Barricade05) return true;
        // Only the spiked face hurts. The log back and the short ends stay safe.
        float along = Vector3.Dot(local,CrossFace);
        float half = Mathf.Abs(CrossFace.x) > .5f ? hx : hz;
        float across = Mathf.Abs(CrossFace.x) > .5f ? local.z : local.x;
        float acrossHalf = Mathf.Abs(CrossFace.x) > .5f ? hz : hx;
        return along >= half-Skin && Mathf.Abs(across) <= acrossHalf+radius;
    }
}
