using System.Collections.Generic;
using UnityEngine;
using Site = WoodlandSites.Site;

// All shapes are in stair-local metres. Art, support checks and solid geometry
// share the same runs, landings and holes, including on rotated flag grids.
public static class WoodlandStairs
{
    public const int Stories = 4;
    public const float Rise = 3, Width = 1.1f;
    public readonly struct Flight
    {
        public readonly Vector3 Start, End;
        public readonly int Steps;
        public Flight(Vector3 start, Vector3 end, int steps)
        {
            Start = start;
            End = end;
            Steps = steps;
        }
        public Quaternion Rotation => Quaternion.LookRotation(Vector3.ProjectOnPlane(End-Start,Vector3.up));
    }

    static readonly Flight[] turn = {
        new(new(-1.3f,0,-1),new(-1.3f,1.5f,.75f),9),
        new(new(-.75f,1.5f,1.3f),new(1,Rise,1.3f),9)
    };
    static readonly Flight[] straight = { new(new(0,0,-1.22f),new(0,Rise,1.62f),18) };
    public static bool Straight(SiteKind kind) => kind is SiteKind.StraightStair or SiteKind.OuterStair;
    public static Flight[] Flights(SiteKind kind) => kind == SiteKind.TurnStair ? turn : straight;
    public static Bounds Landing(SiteKind kind) => kind == SiteKind.TurnStair ?
        new(new(-1.3f,1.42f,1.3f),new(Width,.16f,Width)) :
        new(new(0,2.92f,1.81f),new(Width,.16f,.38f));

    static readonly Rect[] solid = { new(-WoodlandGrid.Half,-WoodlandGrid.Half,WoodlandGrid.Size,WoodlandGrid.Size) };
    static readonly Rect[] open = System.Array.Empty<Rect>();
    // Keep the half-wall under the upper storey, even next to a stairwell.
    // The rim ends flush with the wall collider, outside the 1.1 m flights.
    const float Rim = .09f;
    const float Reach = WoodlandGrid.LegacySize/2;
    static readonly Rect[] turnDeck = {
        new(-2,-2,4,1.25f), new(-.68f,-.75f,2.68f,1.43f), new(1,.68f,1,1.32f),
        new(-2,-.75f,Rim,2.75f-Rim), new(-2,2-Rim,3,Rim)
    };
    public static Rect[] Panels(SiteKind opening, sbyte lane = 0) => TilePanels(opening,lane,0,0);

    public static Rect[] TilePanels(SiteKind opening, sbyte lane, int dx, int dz)
    {
        var source = LegacyPanels(opening,lane);
        float ox = dx*WoodlandGrid.Size, oz = dz*WoodlandGrid.Size;
        var clipped = new List<Rect>();
        foreach (var panel in source)
        {
            float x0 = Mathf.Max(panel.xMin,ox-WoodlandGrid.Half);
            float x1 = Mathf.Min(panel.xMax,ox+WoodlandGrid.Half);
            float z0 = Mathf.Max(panel.yMin,oz-WoodlandGrid.Half);
            float z1 = Mathf.Min(panel.yMax,oz+WoodlandGrid.Half);
            if (x1-x0 < .02f || z1-z0 < .02f) continue;
            clipped.Add(new Rect(x0-ox,z0-oz,x1-x0,z1-z0));
        }
        if (clipped.Count > 0) return clipped.ToArray();
        // A tile that sits entirely in the stairwell stays open. Falling back to
        // a solid slab would close the flight even after the deck opening is set.
        return opening == SiteKind.None ? solid : open;
    }

    static Rect[] LegacyPanels(SiteKind opening, sbyte lane)
    {
        if (opening == SiteKind.TurnStair) return turnDeck;
        if (!Straight(opening)) return new[] { new Rect(-Reach,-Reach,WoodlandGrid.LegacySize,WoodlandGrid.LegacySize) };
        float x = 0;
        float x0 = Mathf.Max(-Reach+Rim,x-.64f);
        float x1 = Mathf.Min(Reach-Rim,x+.64f);
        return new[] {
            new Rect(-2,-2,4,1),
            new Rect(-2,-1,x0+2,3),
            new Rect(x1,-1,2-x1,3)
        };
    }

    public static bool Covers(SiteData stair, Vector3 point)
    {
        if (!stair.Stair || stair.WalkStair) return false;
        var local = Quaternion.Inverse(stair.Basis)*(point-stair.Point);
        int dx = Mathf.RoundToInt(local.x/WoodlandGrid.Size), dz = Mathf.RoundToInt(local.z/WoodlandGrid.Size);
        if (stair.Kind == SiteKind.TurnStair) return Mathf.Abs(dx) <= 1 && Mathf.Abs(dz) <= 1;
        return dx == 0 && dz >= -1 && dz <= 2;
    }

    public static Vector2Int DeckOffset(SiteData deck, SiteData stair)
    {
        var local = Quaternion.Inverse(stair.Basis)*(deck.Point-stair.Point);
        return new Vector2Int(Mathf.RoundToInt(local.x/WoodlandGrid.Size),Mathf.RoundToInt(local.z/WoodlandGrid.Size));
    }

    public static SiteData FindStair(IEnumerable<Site> sites, SiteData deck)
    {
        foreach (var site in sites)
        {
            var stair = site.Data;
            if (!stair.Complete || !stair.Stair || stair.WalkStair || stair.Grid != deck.Grid ||
                stair.Level != deck.Level-1) continue;
            if (Covers(stair,deck.Point)) return stair;
        }
        return default;
    }

    public static Vector3 Anchor(SiteData stair) =>
        Straight(stair.Kind) ? stair.Point-stair.Basis*Vector3.right*(stair.Lane*WoodlandGrid.Step) : stair.Point;

    public static SiteResult Snap(IEnumerable<Site> sites, int owner, ref SiteData plan)
    {
        var aim = plan.Point;
        SiteData tile = default;
        foreach (var site in sites)
        {
            var floor = site.Data;
            if (site.Owner != owner || !floor.Complete || !floor.Floor ||
                Mathf.Abs(floor.Point.y-aim.y) > 1.25f || floor.DistanceSquared(aim,true) > .0001f) continue;
            tile = floor;
            break;
        }
        if (tile.Id == 0) return SiteResult.NeedFloor;
        if (tile.Level >= Stories-1) return SiteResult.HeightLimit;
        plan.Grid = tile.Grid;
        plan.Cell = tile.Cell;
        plan.Point = tile.Point;
        plan.Level = tile.Level;
        plan.Rotation = (byte)((tile.Rotation+plan.Rotation)%8);
        plan.Room = tile.Room;
        plan.Lane = 0;
        plan.Cell = tile.Cell;
        plan.Point = tile.Point;
        if (!HasPad(sites,plan)) return SiteResult.NeedFloor;
        if (plan.Kind == SiteKind.TurnStair)
            return tile.Room != 0 ? SiteResult.Planned : SiteResult.NeedRoom;
        var next = tile.Point+plan.Basis*Vector3.forward*WoodlandGrid.LegacySize;
        foreach (var site in sites)
        {
            var target = site.Data;
            if (target.Floor && target.Grid == tile.Grid && target.Level == tile.Level && target.Room != 0 &&
                (target.Point-next).sqrMagnitude < .001f) return SiteResult.Planned;
        }
        return SiteResult.NeedLanding;
    }

    public static bool HasPad(IEnumerable<Site> sites, SiteData stair)
    {
        foreach (var pad in Pads(stair))
        {
            bool found = false;
            foreach (var site in sites)
            {
                var floor = site.Data;
                if (!floor.Complete || !floor.Floor || floor.Grid != stair.Grid || floor.Level != stair.Level) continue;
                if ((floor.Point-pad).sqrMagnitude > .001f) continue;
                found = true;
                break;
            }
            if (!found) return false;
        }
        return true;
    }

    static IEnumerable<Vector3> Pads(SiteData stair)
    {
        if (stair.Kind == SiteKind.TurnStair)
        {
            for (int x=-1; x<=1; x++)
            for (int z=-1; z<=1; z++)
                yield return stair.Point+stair.Basis*new Vector3(x*WoodlandGrid.Size,0,z*WoodlandGrid.Size);
            yield break;
        }
        for (int z=-1; z<=2; z++)
            yield return stair.Point+stair.Basis*new Vector3(0,0,z*WoodlandGrid.Size);
    }

    public static bool Conflict(SiteData stair, SiteData other)
    {
        if (WoodlandWalkway.WalkStair(stair)) return WoodlandWalkway.StairConflict(stair,other);
        if (WoodlandWalkway.WalkStair(other)) return WoodlandWalkway.StairConflict(other,stair);
        if (other.Floor || other.Level < stair.Level || other.Level > stair.Level+1) return false;
        var origin = Anchor(stair);
        var tile = Quaternion.Inverse(stair.Basis)*(other.Point-origin);
        var local = Quaternion.Inverse(stair.Basis)*(other.Point-stair.Point);
        bool upper = other.Level > stair.Level;
        bool turnStair = stair.Kind == SiteKind.TurnStair;
        if (other.Stair)
        {
            if (stair.Grid != other.Grid) return false;
            if (other.Cell == stair.Cell)
                return !upper || other.Rotation != stair.Rotation || stair.Kind != other.Kind;
            var delta = Quaternion.Inverse(stair.Basis)*(Anchor(other)-origin);
            return upper && !turnStair && Mathf.Abs(delta.x)<.01f && Mathf.Abs(delta.z-4)<.01f;
        }
        if (other.Edge)
        {
            var mid = other.Point;
            var side = other.Basis*Vector3.forward*WoodlandGrid.Half;
            bool inner = Covers(stair,mid+side) && Covers(stair,mid-side);
            if (inner) return true;
            float outer = WoodlandGrid.LegacySize/2;
            float exitZ = turnStair ? outer : 2*WoodlandGrid.Size+WoodlandGrid.Half;
            bool exit = Mathf.Abs(tile.x)<.05f && Mathf.Abs(tile.z-exitZ)<.05f;
            if (!turnStair && exit)
                return stair.Room != 0 || (upper ? other.Wall != WallState.Solid && !other.Doorway : other.Doorway);
            if (!other.Doorway) return false;
            if (turnStair)
                return exit || Mathf.Abs(tile.x+outer)<.05f && Mathf.Abs(tile.z)<.05f;
            bool along = tile.z >= -WoodlandGrid.Size-WoodlandGrid.Half-.05f &&
                tile.z <= exitZ+.05f;
            return along && Mathf.Abs(Mathf.Abs(tile.x)-WoodlandGrid.Half)<.05f;
        }
        var size = WoodlandGrid.ProjectedSize(stair,other);
        var p = turnStair ? tile : local;
        bool Hits(float x0, float z0, float x1, float z1) =>
            p.x+size.x>x0 && p.x-size.x<x1 && p.z+size.y>z0 && p.z-size.y<z1;
        if (turnStair) return Hits(-2,-1.1f,-.68f,2) || Hits(-.68f,.68f,upper ? 2 : 1.1f,2);
        return Hits(-.67f,-1.35f,.67f,upper ? 2.9f : 2);
    }
}
