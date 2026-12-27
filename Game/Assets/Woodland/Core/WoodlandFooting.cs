using System.Collections.Generic;
using UnityEngine;
using Site = WoodlandSites.Site;

public enum Footing : byte { Grass, Wood, Stone }

// Client footsteps follow the finished floor, deck or stair under the feet.
public static class WoodlandFooting
{
    const float StairPad = .18f;

    public static Footing At(IEnumerable<Site> sites, Vector3 feet)
    {
        if (sites == null) return Footing.Grass;
        SiteData floor = default, stair = default;
        bool haveFloor = false, haveStair = false, haveWalk = false;
        foreach (var site in sites)
        {
            var data = site.Data;
            if (!data.Complete) continue;
            if (data.Walkway && WoodlandWalkway.OnDeck(data,feet)) haveWalk = true;
            else if (data.Stair && OnStair(data,feet))
            {
                stair = data;
                haveStair = true;
            }
            else if (data.Floor && data.Covers(feet))
            {
                floor = data;
                haveFloor = true;
            }
        }
        if (haveWalk) return Footing.Wood;
        if (haveStair) return stair.Stone ? Footing.Stone : Footing.Wood;
        if (haveFloor) return Surface(floor,sites);
        return Footing.Grass;
    }

    public static string Cue(Footing footing, bool crouch, bool run)
    {
        if (footing == Footing.Wood) return crouch ? "WoodCrouch" : run ? "WoodRun" : "WoodStep";
        if (footing == Footing.Stone) return crouch ? "StoneCrouch" : run ? "StoneRun" : "StoneStep";
        return crouch ? "Crouch" : run ? "Run" : "Walk";
    }

    static Footing Surface(SiteData floor, IEnumerable<Site> sites)
    {
        if (floor.Kind == SiteKind.Deck)
        {
            foreach (var site in sites)
            {
                var below = site.Data;
                if (below.Kind is not (SiteKind.Flag or SiteKind.Floor)) continue;
                if (below.Grid == floor.Grid && below.Cell == floor.Cell && below.Level+1 == floor.Level)
                    return below.Stone ? Footing.Stone : Footing.Wood;
            }
            return Footing.Wood;
        }
        return floor.Stone ? Footing.Stone : Footing.Wood;
    }

    static bool OnStair(SiteData stair, Vector3 feet)
    {
        float rise = feet.y-stair.Point.y;
        float top = stair.WalkStair ? WoodlandWalkway.Deck : WoodlandStairs.Rise;
        if (rise < -.25f || rise > top+.3f) return false;
        var origin = stair.WalkStair ? stair.Point : WoodlandStairs.Anchor(stair);
        var local = Quaternion.Inverse(stair.Basis)*(feet-origin);
        var flat = new Vector2(local.x,local.z);
        float reach = (stair.WalkStair ? WoodlandWalkway.StairWidth : WoodlandStairs.Width)/2+StairPad;
        foreach (var flight in stair.WalkStair ? WoodlandWalkway.StairFlights(stair) : WoodlandStairs.Flights(stair.Kind))
        {
            var start = new Vector2(flight.Start.x,flight.Start.z);
            var end = new Vector2(flight.End.x,flight.End.z);
            float along = Along(flat,start,end);
            if (Vector2.Distance(flat,Vector2.Lerp(start,end,along)) > reach) continue;
            float expected = Mathf.Lerp(flight.Start.y,flight.End.y,along);
            if (Mathf.Abs(rise-expected) <= 1f) return true;
        }
        var landing = stair.WalkStair ? WoodlandWalkway.StairLanding(stair) : WoodlandStairs.Landing(stair.Kind);
        if (Mathf.Abs(local.x-landing.center.x) <= landing.extents.x+StairPad &&
            Mathf.Abs(local.z-landing.center.z) <= landing.extents.z+StairPad &&
            Mathf.Abs(rise-landing.center.y) <= 1f)
            return true;
        return false;
    }

    static float Along(Vector2 point, Vector2 start, Vector2 end)
    {
        var span = end-start;
        float length = span.sqrMagnitude;
        return length < 1e-6f ? 0 : Mathf.Clamp01(Vector2.Dot(point-start,span)/length);
    }
}
