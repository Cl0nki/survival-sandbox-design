using System.Collections.Generic;
using UnityEngine;
using Site = WoodlandSites.Site;

public static class WoodlandGrid
{
    // One foundation is one grid block: a third of the former 4 m tile.
    public const float Size = 4f/3f, Half = Size/2;
    public const float Step = 1;
    public const int Divisions = 4;
    public const int LegacySpan = 3;
    public const float LegacySize = Size*LegacySpan;
    public const float Door = .92f, Window = .70f;
    public const float FlagHeight = 2.45f;
    static readonly Vector2Int[] Sides = {
        Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left
    };

    public static SiteResult Snap(IEnumerable<Site> nearby, int owner, ref SiteData plan)
    {
        SiteData basis = default;
        float nearest = float.MaxValue;
        int side = 0;
        foreach (var site in nearby)
        {
            var tile = site.Data;
            if (site.Owner != owner || !tile.Complete || !tile.Floor) continue;
            if (plan.Edge)
            {
                if (Mathf.Abs(tile.Point.y-plan.Point.y) > 1.25f) continue;
                var local = Quaternion.Inverse(tile.Basis)*(plan.Point-tile.Point);
                for (int i=0; i<4; i++)
                {
                    var n = Sides[i];
                    float across = Mathf.Max(0,Mathf.Abs(local.x*n.y-local.z*n.x)-Half);
                    float along = local.x*n.x+local.z*n.y-Half;
                    float d = across*across+along*along;
                    if (d >= nearest || d > 1.5f*1.5f) continue;
                    nearest = d;
                    side = i;
                    basis = tile;
                }
            }
            else if (tile.Kind == SiteKind.Flag)
            {
                float d = WoodlandSites.DistanceSquared(tile.Point,plan.Point);
                if (d >= nearest) continue;
                nearest = d;
                basis = tile;
            }
        }
        if (basis.Id == 0) return plan.Edge ? SiteResult.NeedFloor : SiteResult.Outside;
        if (basis.Level >= WoodlandStairs.Stories) return SiteResult.HeightLimit;
        plan.Grid = basis.Grid;
        plan.Level = basis.Level;
        if (plan.Edge)
        {
            plan.Cell = basis.Cell+Sides[side];
            plan.Rotation = (byte)((basis.Rotation+2*side)%8);
            plan.Point = basis.Point+plan.Basis*Vector3.forward*Half;
        }
        else
        {
            var local = Quaternion.Inverse(basis.Basis)*(plan.Point-basis.Point);
            int x = Mathf.RoundToInt(local.x/Size), z = Mathf.RoundToInt(local.z/Size);
            plan.Cell = new Vector2Int(2*x,2*z);
            plan.Rotation = basis.Rotation;
            plan.Point = basis.Point+basis.Basis*new Vector3(x*Size,0,z*Size);
            // The entire tile, including its outermost corner, must fit the claim.
            var corner = new Vector2(Mathf.Abs(x)*Size+Half,Mathf.Abs(z)*Size+Half);
            if (corner.x > WoodlandSites.Radius || corner.y > WoodlandSites.Radius) return SiteResult.Outside;
        }
        return SiteResult.Planned;
    }

    public static SiteResult SnapFurniture(IEnumerable<Site> nearby, int owner, ref SiteData plan,
        System.Func<float,float,float> ground)
    {
        var cells = WoodlandBuildCatalog.Get(plan.Kind).Cells;
        SiteData basis = default;
        bool supported = false;
        float nearest = float.MaxValue;
        foreach (var site in nearby)
        {
            var tile = site.Data;
            if (!tile.Floor) continue;
            if (Mathf.Abs(tile.Point.y-plan.Point.y) <= 1.25f && tile.DistanceSquared(plan.Point,true) <= .0001f)
            {
                if (!tile.Complete || site.Owner != owner) return SiteResult.Blocked;
                if (tile.Level >= WoodlandStairs.Stories) return SiteResult.HeightLimit;
                if (WoodlandBuildCatalog.Furnace(plan.Kind)) return SiteResult.NeedOpen;
                basis = tile;
                supported = true;
                break;
            }
            // Outdoors the owner's flag continues the same grid across bare ground.
            if (cells.x == 0 || tile.Kind != SiteKind.Flag || !tile.Complete ||
                site.Owner != owner || !WoodlandSites.InClaim(tile,plan.Point)) continue;
            float distance = WoodlandSites.DistanceSquared(tile.Point,plan.Point);
            if (distance >= nearest) continue;
            nearest = distance;
            basis = tile;
        }
        if (basis.Id == 0) return cells.x == 0 ? SiteResult.Planned : SiteResult.Outside;
        SiteData flag = basis;
        if (supported)
        {
            foreach (var site in nearby)
                if (site.Data.Kind == SiteKind.Flag && site.Data.Id == basis.Grid)
                { flag = site.Data; break; }
        }
        plan.Grid = basis.Grid;
        plan.Level = basis.Level;
        if (supported) plan.Point.y = basis.Point.y;
        if (cells.x == 0) return SiteResult.Planned;

        // Furniture keeps the claim metre grid, even when a piece spans several foundations.
        // Fence thickness snaps to the metre lines, including a foundation edge, so a run can close at a corner.
        float extent = supported ? WoodlandSites.Radius : WoodlandSites.Radius;
        bool fence = WoodlandBuildCatalog.Get(plan.Kind).Tab == BuildTab.Fences;
        float SnapAxis(float value, int span, bool line)
        {
            if (line) return Mathf.Clamp(Mathf.Floor(value/Step+.5f)*Step,-extent,extent);
            float offset = span%2 == 0 ? 0 : .5f;
            float limit = extent-span*Step/2;
            return Mathf.Clamp((Mathf.Round(value/Step-offset)+offset)*Step,-limit,limit);
        }
        int turns = plan.Rotation/2;
        if (turns%2 != 0) cells = new Vector2Int(cells.y,cells.x);
        plan.Rotation = (byte)((flag.Rotation+2*turns)%8);
        var local = Quaternion.Inverse(flag.Basis)*(plan.Point-flag.Point);
        plan.Point = flag.Point+flag.Basis*new Vector3(
            SnapAxis(local.x,cells.x,fence && cells.x < cells.y),local.y,
            SnapAxis(local.z,cells.y,fence && cells.y < cells.x));
        if (supported && plan.Kind == SiteKind.WoodCrate)
            SeatCrate(nearby, flag, ref plan, local, turns);
        if (supported && !fence && !FullySupported(nearby, owner, plan)) return SiteResult.NeedFloor;
        if (!supported && ground != null) plan.Point.y = ground(plan.Point.x,plan.Point.z);
        return SiteResult.Planned;
    }

    static void SeatCrate(IEnumerable<Site> nearby, SiteData flag, ref SiteData plan, Vector3 aim, int turns)
    {
        var piece = WoodlandBuildCatalog.Get(plan.Kind);
        bool turned = turns%2 != 0;
        float halfX = turned ? piece.Footprint.y : piece.Footprint.x;
        float halfZ = turned ? piece.Footprint.x : piece.Footprint.y;
        float best = float.MaxValue;
        Vector3 seat = plan.Point;
        foreach (var site in nearby)
        {
            var wall = site.Data;
            if (!wall.Edge || !wall.Complete || wall.Grid != plan.Grid || wall.Level != plan.Level) continue;
            var inward = wall.Basis*Vector3.forward;
            var toCrate = plan.Point-wall.Point;
            if (Vector3.Dot(toCrate,inward) < 0) inward = -inward;
            float depth = halfX*Mathf.Abs(Vector3.Dot(plan.Basis*Vector3.right,inward))+
                halfZ*Mathf.Abs(Vector3.Dot(plan.Basis*Vector3.forward,inward));
            var target = wall.Point+inward*(.12f+depth);
            target.y = plan.Point.y;
            var along = wall.Basis*Vector3.right;
            float alongLimit = Mathf.Max(0,Half-.12f-halfX);
            target += along*Mathf.Clamp(Vector3.Dot(plan.Point-wall.Point,along),-alongLimit,alongLimit);
            float d = (target-plan.Point).sqrMagnitude;
            if (d >= best || d > 1.1f*1.1f) continue;
            best = d;
            seat = target;
        }
        if (best < float.MaxValue && (Mathf.Abs(aim.x) > .35f || Mathf.Abs(aim.z) > .35f))
            plan.Point = seat;
    }

    public static bool FullySupported(IEnumerable<Site> nearby, int owner, SiteData item)
    {
        var size = item.Footprint;
        for (int ix=-1; ix<=1; ix++)
        for (int iz=-1; iz<=1; iz++)
        {
            var point = item.Point+item.Basis*new Vector3(ix*size.x*.92f,0,iz*size.y*.92f);
            bool covered = false;
            foreach (var site in nearby)
            {
                var floor = site.Data;
                if (!floor.Floor || !floor.Complete || site.Owner != owner || floor.Grid != item.Grid ||
                    floor.Level != item.Level || Mathf.Abs(floor.Point.y-item.Point.y) > 1.25f) continue;
                if (floor.DistanceSquared(point,true) > .0001f) continue;
                covered = true;
                break;
            }
            if (!covered) return false;
        }
        return true;
    }

    internal static Vector2 ProjectedSize(SiteData frame, SiteData item)
    {
        var axis = Quaternion.Inverse(frame.Basis)*item.Basis*Vector3.right;
        var half = item.Footprint;
        return half*Mathf.Abs(axis.x)+new Vector2(half.y,half.x)*Mathf.Abs(axis.z);
    }

    static bool SeparatedOnAxes(SiteData frame, SiteData item, float clearance)
    {
        var delta = Quaternion.Inverse(frame.Basis)*(item.Point-frame.Point);
        var extent = frame.Footprint+ProjectedSize(frame,item)+Vector2.one*clearance;
        return Mathf.Abs(delta.x) >= extent.x || Mathf.Abs(delta.z) >= extent.y;
    }

    static bool FurnitureConflict(SiteData item, SiteData other)
    {
        if (WoodlandSites.DistanceSquared(item.Point,other.Point) > 25) return false;
        bool fence = WoodlandBuildCatalog.Get(item.Kind).Tab == BuildTab.Fences;
        // Floors are support, not obstacles. Pieces may span neighbouring foundations.
        if (other.Floor && other.Complete)
        {
            if (other.Kind != SiteKind.Flag) return false;
            var pole = Quaternion.Inverse(other.Basis)*(item.Point-other.Point);
            var poleSize = ProjectedSize(other,item);
            float dx = Mathf.Max(0,Mathf.Abs(pole.x)-poleSize.x), dz = Mathf.Max(0,Mathf.Abs(pole.z)-poleSize.y);
            return dx*dx+dz*dz < .32f*.32f;
        }
        if (other.Doorway)
        {
            var local = Quaternion.Inverse(other.Basis)*(item.Point-other.Point);
            var size = ProjectedSize(other,item);
            if (Mathf.Abs(local.x) < size.x+.46f && Mathf.Abs(local.z) < size.y+.8f) return true;
        }
        // Door panels are thicker in the catalog, but furniture may sit against the wall beside the opening.
        if (other.Edge) other.Wall = WallState.Solid;
        if (FenceCorner(item,other)) return false;
        float clearance = fence && (other.Floor || WoodlandBuildCatalog.Get(other.Kind).Tab == BuildTab.Fences)
            ? -.001f : .06f;
        if (!fence && other.Edge && item.Kind is SiteKind.BoxA or SiteKind.BarrelA or SiteKind.WoodBarrel) clearance = .015f;
        // Catalog walls are thicker than the boards. The long crate may sit in that
        // extra band so its back meets the inner wall face.
        if (!fence && other.Edge && item.Kind == SiteKind.WoodCrate) clearance = -.03f;
        return !SeparatedOnAxes(item,other,clearance) && !SeparatedOnAxes(other,item,clearance);
    }

    static bool Fence(SiteData data) => WoodlandBuildCatalog.Get(data.Kind).Tab == BuildTab.Fences;

    // Perpendicular runs may share the post at both ends. A crossing through either middle stays blocked.
    static bool FenceCorner(SiteData a, SiteData b)
    {
        if (!Fence(a) || !Fence(b)) return false;
        var alongA = a.Basis*Vector3.right;
        var alongB = b.Basis*Vector3.right;
        if (Mathf.Abs(Vector3.Dot(alongA,alongB)) > .2f) return false;
        float hitA = Vector3.Dot(b.Point-a.Point,alongA);
        float hitB = Vector3.Dot(a.Point-b.Point,alongB);
        const float reach = .2f;
        return Mathf.Abs(hitA) <= a.Footprint.x+.05f && Mathf.Abs(hitB) <= b.Footprint.x+.05f
            && Mathf.Abs(hitA) >= a.Footprint.x-reach && Mathf.Abs(hitB) >= b.Footprint.x-reach;
    }

    public static bool Overlaps(SiteData a, SiteData b)
    {
        if (a.Stair || b.Stair)
            return a.Stair && WoodlandStairs.Conflict(a,b) || b.Stair && WoodlandStairs.Conflict(b,a);
        if (a.Ladder || b.Ladder)
            return a.Ladder && WoodlandWalkway.LadderConflict(a,b) || b.Ladder && WoodlandWalkway.LadderConflict(b,a);
        if (a.Walkway || b.Walkway)
            return a.Walkway && WoodlandWalkway.Conflict(a,b) || b.Walkway && WoodlandWalkway.Conflict(b,a);
        if (a.Level != b.Level) return false;
        if (a.WallTorch || b.WallTorch) return WallTorchConflict(a,b);
        if (a.Furniture) return FurnitureConflict(a,b);
        if (b.Furniture) return FurnitureConflict(b,a);
        if (a.Grid != 0 && a.Grid == b.Grid) return a.Cell == b.Cell;
        if (a.Kind == SiteKind.Fire && b.Kind == SiteKind.Fire)
            return WoodlandSites.DistanceSquared(a.Point,b.Point) < WoodlandSites.Spacing*WoodlandSites.Spacing;
        if (a.Kind == SiteKind.Fire) return b.DistanceSquared(a.Point,true) < .8f*.8f;
        if (b.Kind == SiteKind.Fire) return a.DistanceSquared(b.Point,true) < .8f*.8f;
        // Each edge is supported by a checked floor. Distinct grids can be rotated.
        if (a.Edge || b.Edge) return false;
        if (WoodlandSites.DistanceSquared(a.Point,b.Point) > 36) return false;
        bool Separated(SiteData tile, SiteData other)
        {
            var inverse = Quaternion.Inverse(tile.Basis);
            var delta = inverse*(other.Point-tile.Point);
            var axis = inverse*other.Basis*Vector3.right;
            float extent = Half*(1+Mathf.Abs(axis.x)+Mathf.Abs(axis.z))+.12f;
            return Mathf.Abs(delta.x) >= extent || Mathf.Abs(delta.z) >= extent;
        }
        return !Separated(a,b) && !Separated(b,a);
    }

    // Flood across open edges. An unguarded edge facing missing ground opens
    // the whole connected region. A finished doorway counts even while open.
    public static void UpdateRooms(IEnumerable<Site> sites, int grid, int level)
    {
        var floors = new Dictionary<Vector2Int,Site>();
        var walls = new HashSet<Vector2Int>();
        foreach (var site in sites)
        {
            var part = site.Data;
            if (!part.Complete || part.Grid != grid || part.Level != level) continue;
            if (part.Floor) floors.Add(part.Cell,site);
            if (part.Edge) walls.Add(part.Cell);
        }
        var visited = new HashSet<Vector2Int>();
        var room = new List<Site>();
        foreach (var (cell,start) in floors)
        {
            if (!visited.Add(cell)) continue;
            room.Clear();
            room.Add(start);
            int roomId = start.Data.Id;
            bool enclosed = true;
            for (int i=0; i<room.Count; i++)
            {
                var tile = room[i].Data;
                roomId = Mathf.Min(roomId,tile.Id);
                foreach (var side in Sides)
                {
                    if (walls.Contains(tile.Cell+side)) continue;
                    var next = tile.Cell+side*2;
                    if (!floors.TryGetValue(next,out var neighbor)) enclosed = false;
                    else if (visited.Add(next)) room.Add(neighbor);
                }
            }
            if (!enclosed) roomId = 0;
            foreach (var tile in room)
            {
                if (tile.Data.Room == roomId) continue;
                tile.Data.Room = roomId;
                tile.Revision++;
            }
        }
    }

    // The torch sits on the nearer face of the closest finished solid wall.
    public static SiteResult SeatWallTorch(IEnumerable<Site> nearby, int owner, Vector3 aim, ref SiteData plan)
    {
        SiteData wall = default;
        float nearest = 1.35f*1.35f;
        foreach (var site in nearby)
        {
            var edge = site.Data;
            if (site.Owner != owner || !edge.Complete || !edge.Edge) continue;
            if (Mathf.Abs(edge.Point.y-aim.y) > 1.25f) continue;
            float distance = edge.DistanceSquared(aim,true);
            if (distance >= nearest) continue;
            nearest = distance;
            wall = edge;
        }
        if (wall.Id == 0) return SiteResult.NeedWall;
        if (wall.Wall != WallState.Solid) return SiteResult.NeedSolid;
        var local = Quaternion.Inverse(wall.Basis)*(aim-wall.Point);
        float along = Mathf.Clamp(local.x,-Half+.16f,Half-.16f);
        float face = local.z >= 0 ? 1f : -1f;
        plan.Grid = wall.Grid;
        plan.Level = wall.Level;
        plan.Cell = wall.Cell;
        plan.Rotation = face > 0 ? wall.Rotation : (byte)((wall.Rotation+4)%8);
        plan.Point = wall.Point+wall.Basis*new Vector3(along,0,face*(.09f+WoodlandSight.WallTorchOut));
        plan.Point.y = wall.Point.y;
        return SiteResult.Planned;
    }

    public static bool HostWall(IEnumerable<Site> nearby, SiteData torch, out SiteData wall, bool anyFace = false, int owner = 0)
    {
        wall = default;
        if (!torch.WallTorch) return false;
        float best = .42f*.42f;
        foreach (var site in nearby)
        {
            var edge = site.Data;
            if (!edge.Complete || !edge.Edge || edge.Wall != WallState.Solid) continue;
            if (owner != 0 && site.Owner != owner) continue;
            if (torch.Grid != 0 && (edge.Grid != torch.Grid || edge.Level != torch.Level)) continue;
            if (Mathf.Abs(edge.Point.y-torch.Point.y) > 1.25f) continue;
            var local = Quaternion.Inverse(edge.Basis)*(torch.Point-edge.Point);
            if (Mathf.Abs(local.x) > Half-.08f || Mathf.Abs(local.z) > .42f) continue;
            if (!anyFace)
            {
                float face = Vector3.Dot(torch.Basis*Vector3.forward,edge.Basis*Vector3.forward) >= 0 ? 1f : -1f;
                if (local.z*face < .04f) continue;
            }
            float distance = local.x*local.x+local.z*local.z;
            if (distance >= best) continue;
            best = distance;
            wall = edge;
        }
        return wall.Id != 0;
    }

    static bool WallTorchConflict(SiteData a, SiteData b)
    {
        var torch = a.WallTorch ? a : b;
        var other = a.WallTorch ? b : a;
        if (other.Floor) return false;
        if (other.Edge)
        {
            if (HostWall(new[] { new Site { Data = other } },torch,out _)) return false;
            if (other.Grid == torch.Grid && other.Level == torch.Level && other.Cell == torch.Cell)
                return false;
            return other.DistanceSquared(torch.Point,true) < .22f*.22f;
        }
        if (other.WallTorch)
            return WoodlandSites.DistanceSquared(torch.Point,other.Point) < .34f*.34f;
        if (!other.Furniture && !other.Stair) return false;
        return FurnitureConflict(torch,other);
    }
}
