using System.Collections.Generic;
using UnityEngine;

// Floor and edge coordinates share a half-tile grid. A porch or an unfinished
// storey can support the player without granting a view into any room.
public sealed class WoodlandCutaway
{
    static readonly Vector2Int[] Sides = {
        Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left
    };

    readonly HashSet<Vector2Int> footprint = new();
    readonly HashSet<(byte level, Vector2Int cell)> enclosed = new();
    readonly Dictionary<Vector2Int,int> rooms = new();
    readonly Dictionary<Vector2Int,SiteData> walls = new();
    readonly HashSet<int> seenRooms = new();
    readonly HashSet<Vector2Int> seenCells = new();
    readonly Queue<Vector2Int> pending = new();
    SiteData floor;
    bool sealedView;

    public void Begin(SiteData support)
    {
        floor = support;
        footprint.Clear();
        enclosed.Clear();
        rooms.Clear();
        walls.Clear();
        seenRooms.Clear();
        seenCells.Clear();
        sealedView = false;
    }

    public void Include(SiteData tile)
    {
        sealedView = false;
        if (floor.Room == 0 || !tile.Complete || tile.Grid != floor.Grid) return;
        if (tile.Edge && tile.Level == floor.Level) walls[tile.Cell] = tile;
        if (!tile.Floor || tile.Level < floor.Level || tile.Room == 0) return;
        enclosed.Add((tile.Level,tile.Cell));
        if (tile.Level != floor.Level) return;
        rooms[tile.Cell] = tile.Room;
        if (tile.Room == floor.Room) footprint.Add(tile.Cell);
    }

    // Keep the outside face of a neighbouring closed room, including above us.
    bool LocalEdge(SiteData wall)
    {
        var axis = (wall.Cell.x & 1) != 0 ? Vector2Int.right : Vector2Int.up;
        var a = wall.Cell-axis;
        var b = wall.Cell+axis;
        bool first = footprint.Contains(a), second = footprint.Contains(b);
        return first && second || first && !enclosed.Contains((wall.Level,b)) ||
            second && !enclosed.Contains((wall.Level,a));
    }

    static bool BlocksSight(SiteData wall) =>
        wall.Wall == WallState.Solid || wall.Wall == WallState.Door && wall.Open == 0;

    void Seal()
    {
        if (sealedView) return;
        sealedView = true;
        seenRooms.Clear();
        seenCells.Clear();
        pending.Clear();
        if (floor.Room == 0) return;
        seenRooms.Add(floor.Room);
        foreach (var cell in footprint)
        {
            seenCells.Add(cell);
            pending.Enqueue(cell);
        }
        while (pending.Count > 0)
        {
            var cell = pending.Dequeue();
            foreach (var side in Sides)
            {
                var next = cell+side*2;
                if (!rooms.TryGetValue(next,out int room) || seenCells.Contains(next)) continue;
                if (walls.TryGetValue(cell+side,out var wall) && BlocksSight(wall)) continue;
                seenCells.Add(next);
                seenRooms.Add(room);
                pending.Enqueue(next);
            }
        }
    }

    Vector2Int CellOf(SiteData part)
    {
        if (!part.Furniture) return part.Cell;
        var delta = Quaternion.Inverse(floor.Basis)*(part.Point-floor.Point)/WoodlandGrid.Size;
        return floor.Cell+new Vector2Int(Mathf.RoundToInt(delta.x),Mathf.RoundToInt(delta.z))*2;
    }

    bool UnseenRoom(SiteData part)
    {
        Seal();
        return rooms.TryGetValue(CellOf(part),out int room) && !seenRooms.Contains(room);
    }

    public bool Overhead(SiteData part)
    {
        if (floor.Room == 0 || part.Grid != floor.Grid || part.Level <= floor.Level) return false;
        if (part.Edge) return LocalEdge(part);
        return footprint.Contains(CellOf(part));
    }

    // Inside a room, other storeys stay behind the roof. Closed rooms the
    // player cannot see keep their roof and hide stairs, furniture and floors above.
    public bool Hidden(SiteData part)
    {
        if (floor.Room == 0 || part.Grid != floor.Grid) return false;
        if (part.Level > floor.Level+1) return true;
        if (part.Level == floor.Level+1) return part.Kind != SiteKind.Deck || Overhead(part);
        if (part.Level != floor.Level) return false;
        if (part.Stair || part.Furniture) return UnseenRoom(part);
        return false;
    }

    public bool SolidRoof(SiteData deck) =>
        floor.Room != 0 && deck.Kind == SiteKind.Deck && deck.Grid == floor.Grid &&
        deck.Level == floor.Level+1 && UnseenRoom(deck);

    public bool LowerWall(SiteData wall, Vector3 player, Vector3 camera)
    {
        if (floor.Room == 0 || wall.Grid != floor.Grid || wall.Level != floor.Level || !LocalEdge(wall)) return false;
        var normal = wall.Basis*Vector3.forward;
        return Vector3.Dot(player-wall.Point,normal)*Vector3.Dot(camera-wall.Point,normal) < 0;
    }
}
