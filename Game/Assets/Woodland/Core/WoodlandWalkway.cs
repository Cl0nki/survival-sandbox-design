using System.Collections.Generic;
using UnityEngine;
using Site = WoodlandSites.Site;

// Fence walkways sit on the inner side of a finished 4 m fence. The listed
// straight stair can snap to the free edge, run parallel and land on a rear tread.
public static class WoodlandWalkway
{
    public const float Deck = 2f, Width = 1.5f, Length = 4f, Climb = 2.2f;
    public const float HalfWidth = Width/2, HalfLength = Length/2, LadderOut = .18f;
    public const float BoardInset = .06f;
    public static float BoardHalf => HalfWidth-BoardInset;
    public const float StairWidth = .88f, StairRun = 2.4f, StairOut = .04f, LandingLength = .8f, LandingDepth = 1f;
    public const int StairSteps = 12;
    public static float Offset => WoodlandBuildCatalog.Get(SiteKind.WoodFenceA).Footprint.y+HalfWidth+.06f;
    public static float StairShift => HalfWidth+StairOut+StairWidth/2;
    public static float LandingOuter => BoardHalf-StairShift+LandingDepth;
    public static Vector2 StairFootprint => new(StairRun/2+LandingLength+.08f,
        Mathf.Max(StairWidth/2,Mathf.Abs(BoardHalf-StairShift),Mathf.Abs(LandingOuter))+.04f);

    public static bool Host(SiteData data) =>
        data.Complete && WoodlandBuildCatalog.Fence(data.Kind) && data.Footprint.x >= HalfLength-.05f;

    public static bool WalkStair(SiteData data) =>
        data.Kind == SiteKind.StraightStair && data.Lane is 2 or 3;

    public static bool Reverse(SiteData stair) => stair.Lane == 3;

    public static WoodlandStairs.Flight[] StairFlights(SiteData stair)
    {
        float dir = Reverse(stair) ? -1 : 1;
        float half = StairRun/2;
        return new[] {
            new WoodlandStairs.Flight(new(-dir*half,0,0),new(dir*half,Deck,0),StairSteps)
        };
    }

    public static Bounds StairLanding(SiteData stair)
    {
        float dir = Reverse(stair) ? -1 : 1;
        float inner = BoardHalf-StairShift;
        float outer = LandingOuter;
        // After the top step: one former width further along the climb, then twice as wide.
        float x = dir*(StairRun/2+LandingLength/2);
        return new Bounds(new Vector3(x,Deck-.08f,(inner+outer)/2),
            new Vector3(LandingLength,.16f,outer-inner));
    }

    public static bool Hosts(SiteData fence, SiteData walk)
    {
        if (!Host(fence) || walk.Kind != SiteKind.Walkway) return false;
        var delta = walk.Point-fence.Point;
        float along = Vector3.Dot(delta,fence.Basis*Vector3.right);
        float across = Vector3.Dot(delta,fence.Basis*Vector3.forward);
        if (Mathf.Abs(along) > .08f || Mathf.Abs(walk.Point.y-fence.Point.y) > .25f) return false;
        if (Mathf.Abs(Mathf.Abs(across)-Offset) > .08f) return false;
        float facing = Vector3.Dot(walk.Basis*Vector3.forward,fence.Basis*Vector3.forward);
        return across > 0 ? facing > .5f : facing < -.5f;
    }

    public static bool Hosted(IEnumerable<Site> sites, SiteData walk)
    {
        foreach (var site in sites)
            if (site.Data.Id != walk.Id && Hosts(site.Data,walk)) return true;
        return false;
    }

    public static SiteResult Snap(IEnumerable<Site> sites, int owner, ref SiteData plan)
    {
        var aim = plan.Point;
        SiteData fence = default;
        float nearest = float.MaxValue;
        foreach (var site in sites)
        {
            var data = site.Data;
            if (site.Owner != owner || !Host(data)) continue;
            var local = Quaternion.Inverse(data.Basis)*(aim-data.Point);
            if (Mathf.Abs(local.x) > data.Footprint.x+.35f || Mathf.Abs(local.z) > 2.6f) continue;
            float distance = local.x*local.x+local.z*local.z;
            if (distance >= nearest) continue;
            nearest = distance;
            fence = data;
        }
        if (fence.Id == 0) return SiteResult.NeedFence;
        var sideLocal = Quaternion.Inverse(fence.Basis)*(aim-fence.Point);
        int side = sideLocal.z >= 0 ? 1 : -1;
        if ((plan.Rotation&4) != 0) side = -side;
        plan.Grid = fence.Grid;
        plan.Level = fence.Level;
        plan.Lane = (sbyte)side;
        plan.Rotation = (byte)((fence.Rotation+(side < 0 ? 4 : 0))%8);
        plan.Point = fence.Point+fence.Basis*Vector3.forward*(side*Offset);
        plan.Point.y = fence.Point.y;
        return SiteResult.Planned;
    }

    public static bool Conflict(SiteData walk, SiteData other)
    {
        if (other.Kind == SiteKind.None || other.Id == walk.Id) return false;
        if (Mathf.Abs(other.Point.y-walk.Point.y) > 1.5f && !other.Edge && !other.Stair) return false;
        if (Host(other) && Hosts(other,walk)) return false;
        if (other.Floor || other.Kind == SiteKind.Deck) return false;
        if (other.Kind == SiteKind.Ladder && HostsLadder(walk,other)) return false;
        if (WalkStair(other) && (HostsStair(walk,other) || RunNeighbor(walk,other))) return false;
        float clearance = other.Kind == SiteKind.Walkway ? -.02f : other.Edge ? .02f : .04f;
        return Overlaps(walk,other,clearance);
    }

    public static bool HostsStair(SiteData walk, SiteData stair)
    {
        if (!walk.Complete || walk.Kind != SiteKind.Walkway || !WalkStair(stair)) return false;
        var expect = walk.Point+walk.Basis*Vector3.forward*StairShift;
        return stair.Grid == walk.Grid && stair.Rotation == walk.Rotation &&
            Mathf.Abs(stair.Point.y-walk.Point.y) < .25f &&
            Vector3.Distance(stair.Point,expect) < .12f;
    }

    public static bool NearStairSeat(SiteData walk, SiteData stair)
    {
        if (!walk.Complete || walk.Kind != SiteKind.Walkway || !WalkStair(stair)) return false;
        if (stair.Grid != walk.Grid || stair.Rotation != walk.Rotation) return false;
        if (Mathf.Abs(stair.Point.y-walk.Point.y) >= .25f) return false;
        var local = Quaternion.Inverse(walk.Basis)*(stair.Point-walk.Point);
        return Mathf.Abs(local.x) < .15f && Mathf.Abs(local.z-StairShift) < .35f;
    }

    public static Vector3 StairSeat(SiteData walk)
    {
        var seat = walk.Point+walk.Basis*Vector3.forward*StairShift;
        seat.y = walk.Point.y;
        return seat;
    }

    public static bool StairHosted(IEnumerable<Site> sites, SiteData stair)
    {
        foreach (var site in sites)
            if (site.Data.Id != stair.Id && HostsStair(site.Data,stair)) return true;
        return false;
    }

    // A stair sits on the free edge of one 4 m walkway. The landing meets that
    // deck, so the next walkway in the same run shares the corner without blocking.
    public static bool RunNeighbor(SiteData walk, SiteData stair)
    {
        if (walk.Kind != SiteKind.Walkway || !WalkStair(stair)) return false;
        if (walk.Rotation != stair.Rotation || Mathf.Abs(walk.Point.y-stair.Point.y) >= .25f) return false;
        var local = Quaternion.Inverse(walk.Basis)*(stair.Point-walk.Point);
        return Mathf.Abs(Mathf.Abs(local.x)-Length) < .25f && Mathf.Abs(local.z-StairShift) < .4f;
    }

    static bool NextWalkStair(SiteData stair, SiteData other)
    {
        if (!WalkStair(stair) || !WalkStair(other) || stair.Rotation != other.Rotation) return false;
        if (Mathf.Abs(stair.Point.y-other.Point.y) >= .25f) return false;
        var local = Quaternion.Inverse(stair.Basis)*(other.Point-stair.Point);
        return Mathf.Abs(Mathf.Abs(local.x)-Length) < .25f && Mathf.Abs(local.z) < .2f;
    }

    public static bool TrySnapStair(IEnumerable<Site> sites, int owner, ref SiteData plan, bool onFloor)
    {
        var aim = plan.Point;
        SiteData walk = default;
        float nearest = float.MaxValue;
        foreach (var site in sites)
        {
            var data = site.Data;
            if (site.Owner != owner || !data.Complete || data.Kind != SiteKind.Walkway) continue;
            var local = Quaternion.Inverse(data.Basis)*(aim-data.Point);
            if (Mathf.Abs(local.x) > HalfLength+.45f || Mathf.Abs(local.z) > 2.5f) continue;
            float distance = local.x*local.x+local.z*local.z;
            if (distance >= nearest) continue;
            nearest = distance;
            walk = data;
        }
        if (walk.Id == 0) return false;
        var localAim = Quaternion.Inverse(walk.Basis)*(aim-walk.Point);
        var seat = walk.Point+walk.Basis*Vector3.forward*StairShift;
        bool onDeck = Mathf.Abs(localAim.x) <= HalfLength+.1f && Mathf.Abs(localAim.z) <= HalfWidth+.08f;
        bool onSeat = Vector3.Distance(new Vector3(aim.x,0,aim.z),new Vector3(seat.x,0,seat.z)) < .18f;
        bool onStrip = Mathf.Abs(localAim.x) <= HalfLength+.2f && localAim.z > HalfWidth &&
            localAim.z < StairShift+Mathf.Max(LandingOuter,StairWidth/2)+.25f;
        if (!(onSeat || onDeck || !onFloor && onStrip)) return false;
        bool reverse = (plan.Rotation&4) != 0;
        plan.Grid = walk.Grid;
        plan.Level = walk.Level;
        plan.Lane = (sbyte)(reverse ? 3 : 2);
        plan.Rotation = walk.Rotation;
        plan.Point = seat;
        plan.Point.y = walk.Point.y;
        plan.Room = 0;
        return true;
    }

    public static bool StairConflict(SiteData stair, SiteData other)
    {
        if (other.Kind == SiteKind.None || other.Id == stair.Id) return false;
        if (other.Kind == SiteKind.Walkway && (HostsStair(other,stair) || RunNeighbor(other,stair))) return false;
        if (other.Floor || other.Kind == SiteKind.Deck) return false;
        if (Host(other)) return false;
        if (WalkStair(other) && other.Grid == stair.Grid && Vector3.Distance(other.Point,stair.Point) < .2f)
            return true;
        if (NextWalkStair(stair,other)) return false;
        float clearance = other.Stair ? .08f : .04f;
        return Overlaps(stair,other,clearance);
    }

    public static bool HostsLadder(SiteData walk, SiteData ladder)
    {
        if (!walk.Complete || walk.Kind != SiteKind.Walkway || ladder.Kind != SiteKind.Ladder) return false;
        var local = Quaternion.Inverse(walk.Basis)*(ladder.Point-walk.Point);
        return Mathf.Abs(local.x) <= HalfLength-.2f && Mathf.Abs(local.z-(HalfWidth+LadderOut)) < .12f &&
            Mathf.Abs(ladder.Point.y-walk.Point.y) < .25f &&
            Vector3.Dot(ladder.Basis*Vector3.forward,walk.Basis*Vector3.forward) > .5f;
    }

    public static bool LadderHosted(IEnumerable<Site> sites, SiteData ladder)
    {
        foreach (var site in sites)
            if (site.Data.Id != ladder.Id && HostsLadder(site.Data,ladder)) return true;
        return false;
    }

    public static SiteResult SnapLadder(IEnumerable<Site> sites, int owner, ref SiteData plan)
    {
        var aim = plan.Point;
        SiteData walk = default;
        float nearest = float.MaxValue;
        foreach (var site in sites)
        {
            var data = site.Data;
            if (site.Owner != owner || !data.Complete || data.Kind != SiteKind.Walkway) continue;
            var local = Quaternion.Inverse(data.Basis)*(aim-data.Point);
            if (Mathf.Abs(local.x) > HalfLength+.4f || Mathf.Abs(local.z) > 2.4f) continue;
            float distance = local.x*local.x+local.z*local.z;
            if (distance >= nearest) continue;
            nearest = distance;
            walk = data;
        }
        if (walk.Id == 0) return SiteResult.NeedWalkway;
        var along = Quaternion.Inverse(walk.Basis)*(aim-walk.Point);
        float x = Mathf.Clamp(along.x,-HalfLength+.4f,HalfLength-.4f);
        plan.Grid = walk.Grid;
        plan.Level = walk.Level;
        plan.Rotation = walk.Rotation;
        plan.Point = walk.Point+walk.Basis*new Vector3(x,0,HalfWidth+LadderOut);
        plan.Point.y = walk.Point.y;
        return SiteResult.Planned;
    }

    public static bool LadderConflict(SiteData ladder, SiteData other)
    {
        if (other.Kind == SiteKind.None || other.Id == ladder.Id) return false;
        if (other.Kind == SiteKind.Walkway && HostsLadder(other,ladder)) return false;
        if (other.Floor || other.Kind == SiteKind.Deck) return false;
        if (Host(other)) return false;
        float clearance = other.Kind == SiteKind.Ladder ? .08f : .04f;
        return Overlaps(ladder,other,clearance);
    }

    public static bool OnDeck(SiteData walk, Vector3 feet)
    {
        if (walk.Kind != SiteKind.Walkway) return false;
        var local = Quaternion.Inverse(walk.Basis)*(feet-walk.Point);
        return Mathf.Abs(local.x) <= HalfLength+.05f && Mathf.Abs(local.z) <= HalfWidth+.05f &&
            Mathf.Abs(feet.y-walk.Point.y-Deck) <= .35f;
    }

    public static bool TryClimb(IEnumerable<Site> sites, Vector3 feet, Vector3 wish, float dt, out Vector3 move)
    {
        move = default;
        SiteData ladder = default;
        float best = float.MaxValue;
        foreach (var site in sites)
        {
            var data = site.Data;
            if (!data.Complete || data.Kind != SiteKind.Ladder) continue;
            if (!OnLadder(data,feet) && !OnDeckLip(data,feet)) continue;
            float distance = (feet-data.Point).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            ladder = data;
        }
        if (ladder.Id == 0) return false;
        var localWish = Quaternion.Inverse(ladder.Basis)*new Vector3(wish.x,0,wish.z);
        bool along = Mathf.Abs(localWish.x) > Mathf.Abs(localWish.z)+.002f;
        if (along && feet.y >= ladder.Point.y+Deck-.28f) return false;
        float rise = ladder.Point.y+Deck-feet.y;
        float dy = 0;
        if (!along && localWish.z < -.002f && rise > .02f) dy = Mathf.Min(rise,Climb*dt);
        else if (!along && localWish.z > .002f && feet.y > ladder.Point.y+.02f)
            dy = -Mathf.Min(feet.y-ladder.Point.y,Climb*dt);
        else if (feet.y > ladder.Point.y+.08f && feet.y < ladder.Point.y+Deck-.08f) dy = 0;
        else return false;
        var hold = ladder.Point;
        hold.y = feet.y+dy;
        if (hold.y >= ladder.Point.y+Deck-.02f)
        {
            hold = ladder.Point+ladder.Basis*new Vector3(0,0,-HalfWidth-LadderOut-.12f);
            hold.y = ladder.Point.y+Deck;
        }
        else if (hold.y <= ladder.Point.y+.02f)
        {
            hold.y = ladder.Point.y;
            hold += ladder.Basis*Vector3.forward*.16f;
        }
        move = hold-feet;
        return true;
    }

    static bool OnLadder(SiteData ladder, Vector3 feet)
    {
        var local = Quaternion.Inverse(ladder.Basis)*(feet-ladder.Point);
        return Mathf.Abs(local.x) <= .42f && Mathf.Abs(local.z) <= .42f &&
            feet.y >= ladder.Point.y-.12f && feet.y <= ladder.Point.y+Deck+.08f;
    }

    static bool OnDeckLip(SiteData ladder, Vector3 feet)
    {
        var local = Quaternion.Inverse(ladder.Basis)*(feet-ladder.Point);
        return Mathf.Abs(local.x) <= .46f && local.z >= -HalfWidth-.2f && local.z <= .12f &&
            Mathf.Abs(feet.y-ladder.Point.y-Deck) <= .28f;
    }

    static bool Overlaps(SiteData walk, SiteData other, float clearance) =>
        !Separated(walk,other,clearance) && !Separated(other,walk,clearance);

    static bool Separated(SiteData frame, SiteData item, float clearance)
    {
        var delta = Quaternion.Inverse(frame.Basis)*(item.Point-frame.Point);
        var size = WoodlandGrid.ProjectedSize(frame,item);
        var extent = frame.Footprint+size+Vector2.one*clearance;
        return Mathf.Abs(delta.x) >= extent.x || Mathf.Abs(delta.z) >= extent.y;
    }

    // Held pointer: one walkway per finished fence along a straight run.
    public static void Stroke(IEnumerable<Site> nearby, int owner, Vector3 from, Vector3 to,
        byte rotation, Vector3 player, List<Site> scratch, List<WoodlandSites.FenceMark> marks,
        System.Func<float,float,float> ground = null)
    {
        scratch.Clear();
        marks.Clear();
        foreach (var site in nearby) scratch.Add(site);

        bool Accept(SiteData plan, SiteResult result, Vector3 aim)
        {
            if (result == SiteResult.Planned && !(plan.DistanceSquared(player) <= WoodlandSites.PlaceReach*WoodlandSites.PlaceReach))
                result = SiteResult.TooFar;
            marks.Add(new WoodlandSites.FenceMark { Plan = plan, Result = result, Turn = 0, Aim = aim });
            if (result != SiteResult.Planned) return false;
            plan.Id = -marks.Count;
            scratch.Add(new Site { Owner = owner, Data = plan });
            return true;
        }

        var firstResult = WoodlandSites.Layout(scratch,owner,SiteKind.Walkway,from,rotation,out var first,ground);
        if (!Accept(first,firstResult,from)) return;
        var flat = to-from;
        flat.y = 0;
        if (flat.sqrMagnitude < Length*Length*.25f) return;
        var axis = first.Basis*Vector3.right;
        if (Vector3.Dot(flat,axis) < 0) axis = -axis;
        int steps = Mathf.Clamp(Mathf.RoundToInt(Vector3.Dot(to-from,axis)/Length),-16,16);
        int dir = steps > 0 ? 1 : steps < 0 ? -1 : 0;
        for (int i = dir; dir != 0 && i != steps+dir; i += dir)
        {
            var aim = from+axis*(i*Length);
            var result = WoodlandSites.Layout(scratch,owner,SiteKind.Walkway,aim,rotation,out var plan,ground);
            if (!Accept(plan,result,aim)) return;
        }
    }
}
