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

    static readonly Rect[] solid = { new(-2,-2,4,4) };
    // Keep the half-wall under the upper storey, even next to a stairwell.
    // The rim ends flush with the wall collider, outside the 1.1 m flights.
    const float Rim = .09f;
    static readonly Rect[] turnDeck = {
        new(-2,-2,4,1.25f), new(-.68f,-.75f,2.68f,1.43f), new(1,.68f,1,1.32f),
        new(-2,-.75f,Rim,2.75f-Rim), new(-2,2-Rim,3,Rim)
    };
    public static Rect[] Panels(SiteKind opening, sbyte lane = 0)
    {
        if (opening == SiteKind.TurnStair) return turnDeck;
        if (!Straight(opening)) return solid;
        float x = lane*WoodlandGrid.Step;
        float x0 = Mathf.Max(-WoodlandGrid.Half+Rim,x-.64f);
        float x1 = Mathf.Min(WoodlandGrid.Half-Rim,x+.64f);
        return new[] {
            new Rect(-2,-2,4,1),
            new Rect(-2,-1,x0+2,3),
            new Rect(x1,-1,2-x1,3)
        };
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
        if (plan.Kind == SiteKind.TurnStair)
            return tile.Room != 0 ? SiteResult.Planned : SiteResult.NeedRoom;
        // The run fills the tile, so only the three 1 m lanes move.
        var local = Quaternion.Inverse(plan.Basis)*(aim-tile.Point);
        sbyte lane = (sbyte)Mathf.Clamp(Mathf.RoundToInt(local.x/WoodlandGrid.Step),-1,1);
        plan.Lane = lane;
        plan.Point = tile.Point+plan.Basis*Vector3.right*(lane*WoodlandGrid.Step);
        var next = tile.Point+plan.Basis*Vector3.forward*WoodlandGrid.Size;
        foreach (var site in sites)
        {
            var target = site.Data;
            if (target.Floor && target.Grid == tile.Grid && target.Level == tile.Level && target.Room != 0 &&
                (target.Point-next).sqrMagnitude < .001f) return SiteResult.Planned;
        }
        return SiteResult.NeedLanding;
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
            bool exit = Mathf.Abs(tile.x)<.01f && Mathf.Abs(tile.z-2)<.01f;
            if (!turnStair && exit)
                return stair.Room != 0 || (upper ? other.Wall != WallState.Solid && !other.Doorway : other.Doorway);
            if (!other.Doorway) return false;
            if (turnStair) return exit || Mathf.Abs(tile.x+2)<.01f && Mathf.Abs(tile.z)<.01f;
            return stair.Lane < 0 && Mathf.Abs(tile.x+2)<.01f && Mathf.Abs(tile.z)<.01f ||
                stair.Lane > 0 && Mathf.Abs(tile.x-2)<.01f && Mathf.Abs(tile.z)<.01f;
        }
        var size = WoodlandGrid.ProjectedSize(stair,other);
        var p = turnStair ? tile : local;
        bool Hits(float x0, float z0, float x1, float z1) =>
            p.x+size.x>x0 && p.x-size.x<x1 && p.z+size.y>z0 && p.z-size.y<z1;
        if (turnStair) return Hits(-2,-1.1f,-.68f,2) || Hits(-.68f,.68f,upper ? 2 : 1.1f,2);
        return Hits(-.67f,-1.35f,.67f,upper ? 2.9f : 2);
    }
}
