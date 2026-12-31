using System;
using System.Collections.Generic;
using UnityEngine;

public enum SiteKind : byte
{
    None, Flag, Fire, Floor, Wall, Chest, Bed, TurnStair, StraightStair, OuterStair,
    WoodFence, WoodFenceA, WoodFenceB, WoodFenceCorner, Gate,
    Barricade01, Barricade02, Barricade03, Barricade04, Barricade05, Barricade06, Barricade07, Barricade08,
    Barricade09, Barricade10, Barricade11, Barricade12, Barricade13, Barricade14, Barricade15, Barricade16,
    SandbagsA, SandbagsB,
    BedA, BedB, BedC, MattressA,
    WorkbenchA, WorkbenchB, TableA, TableB, ChairA, ChairB, ChairC, ChairD,
    BenchA, BenchB, BenchC, BenchD, BenchE, BenchF,
    Brazier, LampA, LampB, LampC, LampD, BonfireA, BonfireC, BonfireD,
    BoxA, BoxB, BoxC, BoxD, BoxE, BoxF, BoxG, BarrelA, BarrelB,
    Cabinet, Cupboard, DresserA, DresserB, FloorCabinetA, FloorCabinetB,
    FoodShelfA, FoodShelfB, Bookshelf, ToolCabinetA, ToolCabinetB,
    Deck, WallDoor, WallWindow, WoodBarrel, WoodCrate, Furnace, Walkway, Ladder, RobotWreck, Planter, WallTorch
}
public enum WallState : byte { Solid, Doorway, Door, Window, Glass, Bars }
public enum SiteAction : byte
{
    Place, Pay, Cancel, Toggle, Use, CutDoor, CutWindow, FitDoor, FitGlass, FitBars, RemoveInsert, Repair,
    Mark, Demolish, Upgrade
}
public enum SiteResult : byte
{
    Planned, Paid, Completed, Cancelled, Missing, Outside, Conflict, Blocked,
    TooFar, Moving, NotOwner, Gone, Refunded, NeedFloor, Opened, Closed,
    ChestOpened, BedSet, Obstructed, BedBlocked, NeedRoom, NeedLanding, NeedOutside, HeightLimit,
    WallChanged, Repaired, NeedSolid, NeedDoorway, NeedWindow, NeedInsert, NeedEmpty,
    Marked, Unmarked, Demolished, NeedMark, HearthOpened, BenchOpened, Lit, Doused,
    Upgraded, NeedWall, AlreadyUpgraded, NeedUpgrade, HasFlag, NeedOpen, FurnaceOpened, NeedFence, NeedWalkway,
    Planted, Fertilized, Harvested, CropGrowing, NeedSeed, NeedFertilizer, CropFull
}

public static class WoodlandFarming
{
    public const float FertilizerMultiplier = 2f;
    public const double BerrySeedChance = .10;
    public static bool Seed(Item kind) => kind is Item.BerrySeed or Item.CornSeed or Item.CoffeeSeed;
    public static bool BerrySeedRoll(double sample) => sample >= 0 && sample < BerrySeedChance;
    public static float Seconds(Item seed) => seed switch {
        Item.BerrySeed => 300, Item.CornSeed => 480, Item.CoffeeSeed => 600, _ => 0
    };
    public static Item Crop(Item seed) => seed switch {
        Item.BerrySeed => Item.Berries, Item.CornSeed => Item.Corn, Item.CoffeeSeed => Item.CoffeeBean, _ => Item.None
    };
    public static int Yield(Item seed) => seed switch {
        Item.BerrySeed => 6, Item.CornSeed => 4, Item.CoffeeSeed => 4, _ => 0
    };
    public static float Grow(Item seed,float progress,float dt,bool fertilized) =>
        Seconds(seed) <= 0 ? 0 : Math.Clamp(progress+Math.Max(0,dt)*(fertilized ? FertilizerMultiplier : 1f)/Seconds(seed),0,1);
    public static int Percent(float progress) => Math.Clamp((int)(progress*100),0,100);

    public static SiteResult Use(ref SiteData crop,WoodlandInventory bag)
    {
        if (!crop.Planter || !crop.Complete) return SiteResult.Gone;
        if (crop.CropSeed == Item.None)
        {
            var seed = bag.Equipped;
            if (!Seed(seed) || bag.Consume(seed,1) != BagResult.Ok) return SiteResult.NeedSeed;
            crop.CropSeed = seed;
            crop.CropProgress = 0;
            crop.Fertilized = 0;
            return SiteResult.Planted;
        }
        if (!Seed(crop.CropSeed)) return SiteResult.Gone;
        if (crop.CropProgress >= 1)
        {
            // Harvest atomically: a full inventory cannot destroy crops or seeds.
            if (bag.ReceivePair(new ItemStack(Crop(crop.CropSeed),Yield(crop.CropSeed)),
                new ItemStack(crop.CropSeed,1)) != BagResult.Ok) return SiteResult.CropFull;
            crop.CropSeed = Item.None;
            crop.CropProgress = 0;
            crop.Fertilized = 0;
            return SiteResult.Harvested;
        }
        if (crop.Fertilized != 0) return SiteResult.CropGrowing;
        if (bag.Equipped != Item.Fertilizer || bag.Consume(Item.Fertilizer,1) != BagResult.Ok) return SiteResult.NeedFertilizer;
        crop.Fertilized = 1;
        return SiteResult.Fertilized;
    }
}

// Public world state. Ownership keys never leave the server.
[Serializable]
public struct SiteData
{
    public int Id, Grid, Room;
    // Half-tile coordinates: both even for floors, exactly one odd for edges.
    public Vector2Int Cell;
    public Vector3 Point;
    public SiteKind Kind, Opening;
    public WallState Wall;
    public byte Rotation, Wood, Other, Open, Level, OpeningRotation;
    // Straight stairs sit on one 1 m lane: -1, 0 or 1.
    public sbyte Lane;
    public byte Mark, Grade;
    public Item CropSeed;
    public float CropProgress;
    public byte Fertilized;
    public bool Floor => Kind is SiteKind.Flag or SiteKind.Floor or SiteKind.Deck;
    public bool Stair => Kind is SiteKind.TurnStair or SiteKind.StraightStair or SiteKind.OuterStair;
    public bool Edge => WoodlandBuildCatalog.Wall(Kind);
    public bool Doorway => Wall is WallState.Doorway or WallState.Door;
    public bool Furniture => WoodlandBuildCatalog.Deployable(Kind);
    public bool Storage => WoodlandBuildCatalog.Storage(Kind);
    public bool Bedroll => WoodlandBuildCatalog.Bed(Kind);
    public bool Light => WoodlandBuildCatalog.Light(Kind);
    public bool Hearth => WoodlandBuildCatalog.Hearth(Kind);
    public bool Furnace => WoodlandBuildCatalog.Furnace(Kind);
    public bool Planter => Kind == SiteKind.Planter;
    public bool WallTorch => Kind == SiteKind.WallTorch;
    public bool Workbench => WoodlandBuildCatalog.Workbench(Kind);
    public bool Gate => WoodlandBuildCatalog.Gate(Kind);
    public bool Walkway => Kind == SiteKind.Walkway;
    public bool Ladder => Kind == SiteKind.Ladder;
    public bool WalkStair => WoodlandWalkway.WalkStair(this);
    public Vector2 Footprint => WalkStair ? WoodlandWalkway.StairFootprint :
        Kind == SiteKind.Fire ? WoodlandBuildCatalog.Footprint(Kind,false) :
        WoodlandBuildCatalog.Footprint(Kind,Doorway);
    public Quaternion Basis => Quaternion.Euler(0,Rotation*45,0);
    public bool Covers(Vector3 point)
    {
        if (Walkway) return WoodlandWalkway.OnDeck(this,point);
        if (Stair || Kind == SiteKind.None || Mathf.Abs(point.y-Point.y) > 1.25f) return false;
        var local = Quaternion.Inverse(Basis)*(point-Point);
        var half = Footprint;
        return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.z) <= half.y;
    }
    // Trees and rocks block only when their trunk or centre stands on this piece.
    public bool ObstacleBlocks(Vector3 point)
    {
        var local = Quaternion.Inverse(Basis)*(point-Point);
        if (Walkway || Ladder || WalkStair)
            return Mathf.Abs(local.x) <= Footprint.x && Mathf.Abs(local.z) <= Footprint.y;
        if (!Floor && !Edge) return DistanceSquared(point,true) < 1f;
        float halfX = WoodlandGrid.Half+(Edge ? .2f : 0);
        float halfZ = Edge ? .45f : WoodlandGrid.Half;
        return Mathf.Abs(local.x) <= halfX && Mathf.Abs(local.z) <= halfZ;
    }
    public int ListedWood => Kind == SiteKind.Deck ? 0 : Kind switch {
        SiteKind.TurnStair or SiteKind.StraightStair or SiteKind.OuterStair or SiteKind.Walkway => 5,
        SiteKind.Flag => 7, SiteKind.Floor or SiteKind.Chest => 5, SiteKind.Bed => 2,
        SiteKind.Furnace or SiteKind.Planter or SiteKind.WallTorch => 0, _ => 3
    };
    public int ListedOther => Kind switch {
        SiteKind.Flag => 3, SiteKind.Fire => 4, SiteKind.Bed => 6, SiteKind.Furnace => 8, SiteKind.Planter or SiteKind.WallTorch => 1, _ => 0
    };
    public int WoodCost => Kind == SiteKind.Deck ? 0 : ListedWood;
    public int OtherCost => ListedOther;
    public int SalvageWood => Planter ? 4 : ListedWood/2+(WoodlandBuildCatalog.Palisade(this) && WoodlandBuildCatalog.Fence(Kind)
        ? WoodlandBuildCatalog.FenceUpgradeWood/2 : 0);
    public int SalvageOther => WallTorch ? 1 : ListedOther/2;
    public int SalvageStone => Planter ? 1 : Stone ? WoodlandBuildCatalog.UpgradeStone(this)/2 : 0;
    public bool Stone => Grade != 0 && (Edge || Stair || Kind is SiteKind.Flag or SiteKind.Floor);
    public bool Palisade => WoodlandBuildCatalog.Palisade(this);
    public Item Material => Kind switch { SiteKind.Flag or SiteKind.Bed => Item.Fibre, SiteKind.Fire or SiteKind.Furnace => Item.Stone, SiteKind.Planter => Item.Planter, SiteKind.WallTorch => Item.WallTorch, _ => Item.None };
    public bool Complete => Kind == SiteKind.Deck || Kind != SiteKind.None &&
        Wood == WoodCost && Other == OtherCost;
    // Ceilings appear with a closed room. Every other finished piece on the claim can be marked.
    public bool Demolishable => Complete && Kind is not (SiteKind.Deck or SiteKind.RobotWreck);

    public float DistanceSquared(Vector3 position, bool horizontal = false)
    {
        var local = Quaternion.Inverse(Basis)*(position-Point);
        if (horizontal) local.y = 0;
        if (Floor || Edge) local.x = Mathf.Max(Mathf.Abs(local.x)-WoodlandGrid.Half,0);
        if (Floor) local.z = Mathf.Max(Mathf.Abs(local.z)-WoodlandGrid.Half,0);
        return local.sqrMagnitude;
    }
}

public sealed class WoodlandSites
{
    public const float Radius = 30, Gap = 10, Reach = 5f, PlaceReach = 15f, Spacing = 1.6f;
    public sealed class Site
    {
        public int Owner;
        public SiteData Data;
        public int Revision;
        public WoodlandChest Chest;
        public WoodlandHearth Hearth;
        public WoodlandFurnace Furnace;
    }

    readonly Dictionary<int,Site> sites = new();
    readonly Dictionary<int,int> beds = new();
    readonly Action<Vector3,ItemStack> drop;
    public event Action<int> LostClaim;
    public event Action<SiteData> DeckChanged;
    public event Action<int> Removed;
    int nextId, nextDeck;
    public IEnumerable<Site> All => sites.Values;
    public Site Get(int id) => sites.TryGetValue(id,out var site) ? site : null;
    public int ActiveBed(int owner) => beds.TryGetValue(owner,out int id) ? id : 0;

    public bool TryBedSpawn(int owner, Func<Vector3,bool> clear, out Vector3 spawn)
    {
        spawn = default;
        var bed = Get(ActiveBed(owner));
        if (bed == null || bed.Owner != owner || !bed.Data.Bedroll || !bed.Data.Complete) return false;
        float lift = Mathf.Max(.12f,WoodlandBuildCatalog.Get(bed.Data.Kind).Height+.04f);
        var point = bed.Data.Point+Vector3.up*lift;
        if (!clear(point)) return false;
        spawn = point;
        return true;
    }

    public WoodlandSites(Action<Vector3,ItemStack> drop) => this.drop = drop;

    public int NextId => nextId;
    public int NextDeck => nextDeck;

    public void RestoreIds(int siteId, int deckId)
    {
        nextId = Math.Max(0,siteId);
        nextDeck = Math.Max(0,deckId);
    }

    public void RestoreSite(int owner, SiteData data, int revision, WoodlandChest chest, WoodlandHearth hearth,
        WoodlandFurnace furnace = null)
    {
        sites[data.Id] = new Site { Owner = owner, Data = data, Revision = Math.Max(1,revision),
            Chest = chest, Hearth = hearth, Furnace = furnace };
        if (data.Id > 0) nextId = Math.Max(nextId,data.Id);
        if (data.Id < 0) nextDeck = Math.Max(nextDeck,-data.Id);
    }

    public void RestoreBed(int owner, int bed) => beds[owner] = bed;

    // Range fixture: a finished crate that neither player owns, filled with ammo.
    public Site PlantAmmoCrate(Vector3 point, byte rotation = 0, Item[] ammo = null)
    {
        int id = ++nextId;
        var data = new SiteData {
            Id = id, Kind = SiteKind.WoodCrate, Point = point, Rotation = rotation
        };
        data.Wood = (byte)data.WoodCost;
        data.Other = (byte)data.OtherCost;
        var chest = new WoodlandChest();
        if (ammo == null) chest.FillAmmo();
        else chest.FillAmmo(ammo);
        var site = new Site { Owner = 0, Revision = 1, Data = data, Chest = chest };
        sites[id] = site;
        return site;
    }

    // Public, persistent POI loot. An emptied chest is still the same site.
    public Site EnsureHutChest(Vector3 point, out bool created)
    {
        foreach (var existing in sites.Values)
        {
            if (existing.Owner != 0 || existing.Data.Kind != SiteKind.Chest ||
                !existing.Data.Complete || (existing.Data.Point-point).sqrMagnitude > .0001f) continue;
            created = false;
            return existing;
        }
        int id = ++nextId;
        var data = new SiteData { Id = id, Kind = SiteKind.Chest, Point = point };
        data.Wood = (byte)data.WoodCost;
        data.Other = (byte)data.OtherCost;
        var chest = new WoodlandChest();
        chest.Load(new[] { new ItemStack(Item.Bow,1), new ItemStack(Item.Arrow,10) });
        var site = new Site { Owner = 0, Revision = 1, Data = data, Chest = chest };
        sites[id] = site;
        created = true;
        return site;
    }

    public Site PlantWreck(Vector3 point, byte rotation, ItemStack[] loot)
    {
        var data = new SiteData { Id = ++nextId, Kind = SiteKind.RobotWreck, Point = point, Rotation = rotation };
        data.Wood = (byte)data.WoodCost;
        data.Other = (byte)data.OtherCost;
        var chest = new WoodlandChest(); chest.Load(loot);
        var site = new Site { Owner = 0, Revision = 1, Data = data, Chest = chest };
        sites[data.Id] = site;
        return site;
    }

    public void RemoveWreck(int id)
    {
        var site = Get(id);
        if (site == null || site.Owner != 0 || site.Data.Kind != SiteKind.RobotWreck) return;
        sites.Remove(id);
        Removed?.Invoke(id);
    }

    // Saved walk stairs used to stamp their lane onto the house deck above the flag.
    public void RepairDeckOpenings()
    {
        var floors = new List<SiteData>();
        foreach (var site in sites.Values)
            if (site.Data.Grid != 0 && site.Data.Floor && site.Data.Complete && site.Data.Kind != SiteKind.Deck)
                floors.Add(site.Data);
        foreach (var floor in floors) UpdateDecks(floor);
    }

    // Older walk stairs sat farther out, before the landing shrank to the top step.
    public void RepairWalkStairs()
    {
        var ids = new List<int>();
        foreach (var site in sites.Values)
            if (site.Data.WalkStair) ids.Add(site.Data.Id);
        foreach (int id in ids)
        {
            var site = sites[id];
            foreach (var other in sites.Values)
            {
                if (!WoodlandWalkway.NearStairSeat(other.Data,site.Data)) continue;
                var data = site.Data;
                data.Point = WoodlandWalkway.StairSeat(other.Data);
                site.Data = data;
                sites[id] = site;
                break;
            }
        }
    }

    public static float DistanceSquared(Vector3 a, Vector3 b)
    {
        float x = a.x-b.x, z = a.z-b.z;
        return x*x+z*z;
    }

    public static bool InClaim(SiteData flag, Vector3 point)
    {
        // A square rotated in 45-degree steps is axis-aligned or a diamond.
        double x = Math.Abs(point.x-flag.Point.x), z = Math.Abs(point.z-flag.Point.z);
        return (flag.Rotation & 1) == 0 ? x <= Radius && z <= Radius : x+z <= Radius*Math.Sqrt(2);
    }

    public bool Claimed(Vector3 point)
    {
        foreach (var site in sites.Values)
            if (site.Data.Complete && site.Data.Kind == SiteKind.Flag && InClaim(site.Data,point))
                return true;
        return false;
    }

    public bool OwnClaim(int owner,Vector3 player,Vector3 container)
    {
        if (owner <= 0) return false;
        foreach (var site in sites.Values)
            if (site.Owner == owner && site.Data.Complete && site.Data.Kind == SiteKind.Flag &&
                InClaim(site.Data,player) && InClaim(site.Data,container)) return true;
        return false;
    }

    // Finished claims keep Gap metres between their squares, including a shared edge.
    public static bool ClaimsOverlap(SiteData a, SiteData b)
    {
        var delta = b.Point-a.Point;
        return !Separated(a,b,delta,a.Basis*Vector3.right) &&
            !Separated(a,b,delta,a.Basis*Vector3.forward) &&
            !Separated(a,b,delta,b.Basis*Vector3.right) &&
            !Separated(a,b,delta,b.Basis*Vector3.forward);
    }

    static bool Separated(SiteData a, SiteData b, Vector3 delta, Vector3 axis) =>
        Mathf.Abs(Vector3.Dot(delta,axis)) >= ClaimExtent(a,axis)+ClaimExtent(b,axis)+Gap;

    static float ClaimExtent(SiteData flag, Vector3 axis) =>
        Radius*(Mathf.Abs(Vector3.Dot(flag.Basis*Vector3.right,axis))+
            Mathf.Abs(Vector3.Dot(flag.Basis*Vector3.forward,axis)));

    public static SiteResult Layout(IEnumerable<Site> nearby, int owner, SiteKind kind, Vector3 point,
        byte rotation, out SiteData plan, Func<float,float,float> ground = null)
    {
        plan = new SiteData { Kind = kind, Point = point, Rotation = rotation, Wall = WoodlandBuildCatalog.Frame(kind) };
        if (rotation >= 8 || kind == SiteKind.None || kind == SiteKind.Deck || !WoodlandBuildCatalog.Known(kind))
            return SiteResult.Blocked;
        if (!float.IsFinite(point.sqrMagnitude)) return SiteResult.TooFar;
        if (plan.Stair)
        {
            if (rotation%2 != 0) return SiteResult.Blocked;
            if (plan.Kind == SiteKind.StraightStair &&
                WoodlandWalkway.TrySnapStair(nearby,owner,ref plan,OnOwnFloor(nearby,owner,plan.Point)))
            { }
            else
            {
                var snap = WoodlandStairs.Snap(nearby,owner,ref plan);
                if (snap != SiteResult.Planned) return snap;
            }
        }
        if (plan.Walkway)
        {
            var snap = WoodlandWalkway.Snap(nearby,owner,ref plan);
            if (snap != SiteResult.Planned) return snap;
        }
        if (plan.Ladder)
        {
            var snap = WoodlandWalkway.SnapLadder(nearby,owner,ref plan);
            if (snap != SiteResult.Planned) return snap;
        }
        if (kind == SiteKind.Floor || plan.Edge)
        {
            var snap = WoodlandGrid.Snap(nearby,owner,ref plan);
            if (snap != SiteResult.Planned) return snap;
        }
        if (plan.WallTorch)
        {
            var snap = WoodlandGrid.SeatWallTorch(nearby,owner,plan.Point,ref plan);
            if (snap != SiteResult.Planned) return snap;
        }
        else if (plan.Furniture)
        {
            var snap = WoodlandGrid.SnapFurniture(nearby,owner,ref plan,ground);
            if (snap != SiteResult.Planned) return snap;
        }
        return Check(nearby,owner,plan);
    }

    static bool OnOwnFloor(IEnumerable<Site> nearby, int owner, Vector3 aim)
    {
        foreach (var site in nearby)
        {
            var floor = site.Data;
            if (site.Owner != owner || !floor.Complete || !floor.Floor ||
                Mathf.Abs(floor.Point.y-aim.y) > 1.25f || floor.DistanceSquared(aim,true) > .0001f) continue;
            return true;
        }
        return false;
    }

    static bool HoldsFlag(IEnumerable<Site> nearby, int owner, int ignore, bool heldPlans)
    {
        foreach (var site in nearby)
        {
            var data = site.Data;
            if (data.Id == ignore || data.Kind != SiteKind.Flag || site.Owner != owner) continue;
            if (heldPlans || data.Complete) return true;
        }
        return false;
    }

    public struct FenceMark
    {
        public SiteData Plan;
        public SiteResult Result;
        public byte Turn;
        public Vector3 Aim;
    }

    // Held pointer: one straight run on the claim grid. Short movement keeps the chosen facing.
    public static void FenceStroke(IEnumerable<Site> nearby, int owner, SiteKind kind, Vector3 from, Vector3 to,
        byte rotation, byte flip, Vector3 player, List<Site> scratch, List<FenceMark> marks,
        Func<float,float,float> ground = null)
    {
        scratch.Clear();
        marks.Clear();
        if (!WoodlandBuildCatalog.FenceLine(kind)) return;
        float span = WoodlandBuildCatalog.Get(kind).Footprint.x*2f;
        if (span <= .01f) return;
        foreach (var site in nearby) scratch.Add(site);

        bool Accept(SiteData plan, SiteResult result, byte turn)
        {
            if (result == SiteResult.Planned && !(plan.DistanceSquared(player) <= PlaceReach*PlaceReach))
                result = SiteResult.TooFar;
            marks.Add(new FenceMark { Plan = plan, Result = result, Turn = turn });
            if (result != SiteResult.Planned) return false;
            plan.Id = -marks.Count;
            scratch.Add(new Site { Owner = owner, Data = plan });
            return true;
        }

        var probeResult = Layout(scratch,owner,kind,from,rotation,out var probe,ground);
        var flat = to-from;
        flat.y = 0;
        bool line = flat.sqrMagnitude >= span*span*.25f;
        byte turn = rotation;
        var anchor = probe;
        var anchorResult = probeResult;
        var axis = probe.Basis*Vector3.right;
        if (line && probeResult == SiteResult.Planned &&
            Layout(scratch,owner,kind,from,0,out var claimPlan,ground) == SiteResult.Planned)
        {
            byte claim = claimPlan.Rotation;
            var claimBasis = Quaternion.Euler(0,claim*45f,0);
            var drag = Quaternion.Inverse(claimBasis)*flat;
            bool alongX = Mathf.Abs(drag.x) >= Mathf.Abs(drag.z);
            turn = FenceTurn(claim,alongX,probe.Basis*Vector3.forward,flip);
            anchorResult = Layout(scratch,owner,kind,from,turn,out anchor,ground);
            axis = alongX ? claimBasis*Vector3.right : claimBasis*Vector3.forward;
            if (anchorResult != SiteResult.Planned)
            {
                Accept(anchor,anchorResult,turn);
                return;
            }
        }
        if (!Accept(anchor,anchorResult,turn) || !line) return;
        int steps = Mathf.Clamp(RoundAway(Vector3.Dot(to-anchor.Point,axis)/span),-16,16);
        int dir = steps > 0 ? 1 : steps < 0 ? -1 : 0;
        for (int i = dir; dir != 0 && i != steps+dir; i += dir)
        {
            var aim = anchor.Point+axis*(i*span);
            var result = Layout(scratch,owner,kind,aim,turn,out var plan,ground);
            if (!Accept(plan,result,turn)) return;
        }
    }

    static byte FenceTurn(byte claim, bool alongX, Vector3 prefer, byte flip)
    {
        byte unflipped = (byte)((claim+(alongX ? 0 : 2))%8);
        byte flipped = (byte)((unflipped+4)%8);
        var open = Quaternion.Euler(0,unflipped*45f,0)*Vector3.forward;
        var shut = Quaternion.Euler(0,flipped*45f,0)*Vector3.forward;
        byte world = Vector3.Dot(open,prefer) >= Vector3.Dot(shut,prefer) ? unflipped : flipped;
        world = (byte)((world+flip)%8);
        return (byte)((world-claim+8)%8);
    }

    static int RoundAway(float value)
    {
        float sign = value < 0 ? -1 : 1;
        return (int)(sign*Math.Floor(Math.Abs(value)+.5f));
    }

    static byte GridTurn(List<Site> nearby, SiteData plan)
    {
        foreach (var site in nearby)
            if (site.Data.Id == plan.Grid && site.Data.Kind == SiteKind.Flag)
                return site.Data.Rotation;
        return (byte)(plan.Rotation-plan.Rotation%2);
    }

    static bool TakenFloor(List<Site> nearby, SiteData plan)
    {
        foreach (var site in nearby)
        {
            var tile = site.Data;
            if (tile.Floor && tile.Grid == plan.Grid && tile.Level == plan.Level && tile.Cell == plan.Cell)
                return true;
        }
        return false;
    }

    // Held pointer: walls follow one foundation edge. A drag across the other axis
    // keeps the nearer matching edge of the first tile.
    public static void WallStroke(IEnumerable<Site> nearby, int owner, SiteKind kind, Vector3 from, Vector3 to,
        byte rotation, Vector3 player, List<Site> scratch, List<FenceMark> marks,
        Func<float,float,float> ground = null)
    {
        scratch.Clear();
        marks.Clear();
        if (!WoodlandBuildCatalog.Wall(kind)) return;
        float span = WoodlandGrid.Size;
        foreach (var site in nearby) scratch.Add(site);

        bool Accept(SiteData plan, SiteResult result)
        {
            if (result == SiteResult.Planned && !(plan.DistanceSquared(player) <= PlaceReach*PlaceReach))
                result = SiteResult.TooFar;
            marks.Add(new FenceMark { Plan = plan, Result = result, Turn = plan.Rotation });
            if (result != SiteResult.Planned) return false;
            plan.Id = -marks.Count;
            scratch.Add(new Site { Owner = owner, Data = plan });
            return true;
        }

        var probeResult = Layout(scratch,owner,kind,from,rotation,out var probe,ground);
        var flat = to-from;
        flat.y = 0;
        bool line = flat.sqrMagnitude >= span*span*.25f;
        var anchor = probe;
        var anchorResult = probeResult;
        var axis = probe.Basis*Vector3.right;
        if (line && probeResult == SiteResult.Planned)
        {
            byte claim = GridTurn(scratch,probe);
            var claimBasis = Quaternion.Euler(0,claim*45f,0);
            var drag = Quaternion.Inverse(claimBasis)*flat;
            bool alongX = Mathf.Abs(drag.x) >= Mathf.Abs(drag.z);
            bool wallAlongX = probe.Rotation%4 == 0;
            if (wallAlongX != alongX)
            {
                var floor = probe.Point-probe.Basis*Vector3.forward*WoodlandGrid.Half;
                floor.y = probe.Point.y;
                var across = alongX ? claimBasis*Vector3.forward : claimBasis*Vector3.right;
                var a = floor+across*WoodlandGrid.Half;
                var b = floor-across*WoodlandGrid.Half;
                var pick = DistanceSquared(a,from) <= DistanceSquared(b,from) ? a : b;
                pick.y = probe.Point.y;
                anchorResult = Layout(scratch,owner,kind,pick,rotation,out anchor,ground);
            }
            axis = anchor.Basis*Vector3.right;
        }
        if (!Accept(anchor,anchorResult) || !line) return;
        int steps = Mathf.Clamp(RoundAway(Vector3.Dot(to-anchor.Point,axis)/span),-16,16);
        int dir = steps > 0 ? 1 : steps < 0 ? -1 : 0;
        for (int i = dir; dir != 0 && i != steps+dir; i += dir)
        {
            var aim = anchor.Point+axis*(i*span);
            var result = Layout(scratch,owner,kind,aim,anchor.Rotation,out var plan,ground);
            if (!Accept(plan,result)) return;
        }
    }

    // Held pointer: foundations fill the claim rectangle between the first and last tile.
    // A one-tile-wide drag stays a straight run. Occupied tiles stay out of the preview.
    public static void FloorStroke(IEnumerable<Site> nearby, int owner, Vector3 from, Vector3 to,
        Vector3 player, List<Site> scratch, List<FenceMark> marks, Func<float,float,float> ground = null)
    {
        scratch.Clear();
        marks.Clear();
        float span = WoodlandGrid.Size;
        foreach (var site in nearby) scratch.Add(site);

        bool Accept(SiteData plan, SiteResult result)
        {
            if (result == SiteResult.Planned && !(plan.DistanceSquared(player) <= PlaceReach*PlaceReach))
                result = SiteResult.TooFar;
            marks.Add(new FenceMark { Plan = plan, Result = result, Turn = plan.Rotation });
            if (result != SiteResult.Planned) return false;
            plan.Id = -marks.Count;
            scratch.Add(new Site { Owner = owner, Data = plan });
            return true;
        }

        var startResult = Layout(scratch,owner,SiteKind.Floor,from,0,out var start,ground);
        var flat = to-from;
        flat.y = 0;
        bool area = flat.sqrMagnitude >= span*span*.25f;
        if (!Accept(start,startResult) || !area) return;

        Layout(scratch,owner,SiteKind.Floor,to,0,out var end,ground);
        if (end.Grid == 0) return;
        int x0 = start.Cell.x, z0 = start.Cell.y;
        int x1 = Mathf.Clamp(end.Cell.x,x0-32,x0+32);
        int z1 = Mathf.Clamp(end.Cell.y,z0-32,z0+32);
        int sx = x1 >= x0 ? 2 : -2, sz = z1 >= z0 ? 2 : -2;
        for (int x = x0; ; x += sx)
        {
            for (int z = z0; ; z += sz)
            {
                if (x != x0 || z != z0)
                {
                    var aim = start.Point+start.Basis*new Vector3((x-x0)/2f*span,0,(z-z0)/2f*span);
                    var result = Layout(scratch,owner,SiteKind.Floor,aim,start.Rotation,out var plan,ground);
                    if (!(result == SiteResult.Blocked && TakenFloor(scratch,plan)))
                        Accept(plan,result);
                }
                if (z == z1) break;
            }
            if (x == x1) break;
        }
    }

    static bool SameOpening(SiteData wall, SiteKind kind)
    {
        var frame = WoodlandBuildCatalog.Frame(kind);
        return frame == WallState.Doorway ? wall.Doorway :
            frame == WallState.Window ? wall.Wall is WallState.Window or WallState.Glass or WallState.Bars :
            wall.Wall == WallState.Solid;
    }

    // A finished wall keeps its edge. Another wall type may replace it in place.
    public static bool CanReplace(Site site, int owner, SiteData plan) =>
        plan.Edge && site.Data.Edge && site.Owner == owner && site.Data.Complete &&
        site.Data.Grid == plan.Grid && site.Data.Level == plan.Level && site.Data.Cell == plan.Cell &&
        !SameOpening(site.Data,plan.Kind);

    static SiteData Replaced(SiteData wall, SiteKind kind)
    {
        wall.Kind = kind;
        wall.Wall = WoodlandBuildCatalog.Frame(kind);
        wall.Open = 0;
        return wall;
    }

    static SiteResult Check(IEnumerable<Site> nearby, int owner, SiteData plan, bool heldPlans = true)
    {
        if (plan.Kind == SiteKind.Flag && HoldsFlag(nearby,owner,plan.Id,heldPlans))
            return SiteResult.HasFlag;
        if (plan.Walkway && !WoodlandWalkway.Hosted(nearby,plan))
            return SiteResult.NeedFence;
        if (plan.Ladder && !WoodlandWalkway.LadderHosted(nearby,plan))
            return SiteResult.NeedWalkway;
        if (plan.WallTorch && !WoodlandGrid.HostWall(nearby,plan,out _))
            return SiteResult.NeedWall;
        if (plan.WalkStair && !WoodlandWalkway.StairHosted(nearby,plan))
            return SiteResult.NeedWalkway;
        bool claimed = false;
        Site replace = null;
        foreach (var site in nearby)
        {
            var data = site.Data;
            if (data.Id == plan.Id) continue;
            if (WoodlandGrid.Overlaps(data,plan))
            {
                if (replace == null && CanReplace(site,owner,plan)) { replace = site; continue; }
                return SiteResult.Blocked;
            }
            if (data.Kind != SiteKind.Flag || !data.Complete) continue;
            if (owner == site.Owner && (plan.Grid == 0 || plan.Grid == data.Id) &&
                InClaim(data,plan.WallTorch && WoodlandGrid.HostWall(nearby,plan,out var host) ? host.Point : plan.Point))
                claimed = true;
            if (plan.Kind == SiteKind.Flag && ClaimsOverlap(plan,data))
                return SiteResult.Conflict;
        }
        if (replace != null)
        {
            var next = Replaced(replace.Data,plan.Kind);
            foreach (var site in nearby)
                if (site.Data.Id != next.Id && (site.Data.Furniture || site.Data.Stair) &&
                    WoodlandGrid.Overlaps(site.Data,next)) return SiteResult.Blocked;
        }
        return plan.Kind == SiteKind.Flag || claimed ? SiteResult.Planned : SiteResult.Outside;
    }

    public int LastPlaced { get; private set; }

    public SiteResult Place(int owner, Vector3 player, SiteKind kind, Vector3 point, byte rotation,
        Func<SiteData,bool> free = null, Func<float,float,float> ground = null)
    {
        var result = Layout(All,owner,kind,point,rotation,out var plan,ground);
        if (result != SiteResult.Planned) return result;
        if (!(plan.DistanceSquared(player) <= PlaceReach*PlaceReach)) return SiteResult.TooFar;
        if (free != null && !free(plan)) return SiteResult.Blocked;
        if (plan.Edge)
        {
            foreach (var site in All)
            {
                if (!CanReplace(site,owner,plan)) continue;
                site.Data = Replaced(site.Data,kind);
                site.Revision++;
                LastPlaced = site.Data.Id;
                if (site.Data.Grid != 0) Settle(site.Data.Grid);
                return SiteResult.WallChanged;
            }
        }
        int id = ++nextId;
        plan.Id = id;
        if (kind == SiteKind.Flag) plan.Grid = id;
        sites.Add(id,new Site { Owner = owner, Revision = 1, Data = plan });
        LastPlaced = id;
        return SiteResult.Planned;
    }

    static int Pay(WoodlandInventory bag, Item kind, int needed)
    {
        int paid = 0;
        for (int i=0; i<WoodlandInventory.Size && paid < needed; i++)
            if (bag[i].Kind == kind)
                while (paid < needed && bag[i].Count > 0)
                    paid += bag.Drop(i,false).Count;
        return paid;
    }

    void Refund(SiteData plan)
    {
        Forget(plan.Id);
        if (plan.Wood > 0) drop(plan.Point+Vector3.left*.28f,new ItemStack(Item.Wood,plan.Wood));
        if (plan.Other > 0) drop(plan.Point+Vector3.right*.28f,new ItemStack(plan.Material,plan.Other));
    }

    void Forget(int id)
    {
        if (!sites.Remove(id)) return;
        foreach (var owner in new List<int>(beds.Keys))
            if (beds[owner] == id) beds.Remove(owner);
        Removed?.Invoke(id);
    }

    void DropSalvage(SiteData plan)
    {
        if (plan.SalvageWood > 0) drop(plan.Point+Vector3.left*.28f,new ItemStack(Item.Wood,plan.SalvageWood));
        if (plan.SalvageOther > 0) drop(plan.Point+Vector3.right*.28f,new ItemStack(plan.Material,plan.SalvageOther));
        if (plan.SalvageStone > 0) drop(plan.Point+Vector3.forward*.28f,new ItemStack(Item.Stone,plan.SalvageStone));
    }

    void GiveSalvage(WoodlandInventory bag, SiteData plan)
    {
        void Give(Item kind, int count, Vector3 offset)
        {
            if (count <= 0 || kind == Item.None) return;
            var stack = new ItemStack(kind,count);
            if (bag.Receive(stack) != BagResult.Ok) drop(plan.Point+offset,stack);
        }
        Give(Item.Wood,plan.SalvageWood,Vector3.left*.28f);
        Give(plan.Material,plan.SalvageOther,Vector3.right*.28f);
        Give(Item.Stone,plan.SalvageStone,Vector3.forward*.28f);
    }

    void SpillChest(Site site)
    {
        if (site.Chest != null)
        {
            for (int i=0; i<WoodlandChest.Size; i++)
                if (site.Chest[i].Count > 0) drop(site.Data.Point,site.Chest[i]);
            site.Chest = null;
        }
        if (site.Hearth != null)
        {
            for (int i=0; i<WoodlandHearth.Size; i++)
                if (site.Hearth[i].Count > 0) drop(site.Data.Point,site.Hearth[i]);
            site.Hearth = null;
        }
        if (site.Furnace == null) return;
        for (int i=0; i<WoodlandFurnace.Size; i++)
            if (site.Furnace[i].Count > 0) drop(site.Data.Point,site.Furnace[i]);
        site.Furnace = null;
    }

    bool FloorAt(int grid, int level, Vector2Int cell, out SiteData floor)
    {
        floor = default;
        foreach (var site in sites.Values)
        {
            var data = site.Data;
            if (!data.Complete || !data.Floor || data.Grid != grid || data.Level != level || data.Cell != cell) continue;
            floor = data;
            return true;
        }
        return false;
    }

    bool Supported(SiteData data)
    {
        if (data.Kind == SiteKind.Deck)
            return FloorAt(data.Grid,data.Level-1,data.Cell,out var below) && below.Room != 0;
        if (data.Edge)
        {
            var a = data.Cell;
            var b = data.Cell;
            if ((data.Cell.x&1) != 0) { a.x--; b.x++; }
            else { a.y--; b.y++; }
            return FloorAt(data.Grid,data.Level,a,out _) || FloorAt(data.Grid,data.Level,b,out _);
        }
        if (data.Walkway) return WoodlandWalkway.Hosted(All,data);
        if (data.Ladder) return WoodlandWalkway.LadderHosted(All,data);
        if (data.WalkStair) return WoodlandWalkway.StairHosted(All,data);
        if (data.WallTorch) return WoodlandGrid.HostWall(All,data,out _);
        if (data.Furniture)
        {
            bool onFloor = false;
            foreach (var site in sites.Values)
                if (site.Data.Floor && site.Data.Complete && site.Data.Grid == data.Grid &&
                    site.Data.Level == data.Level && site.Data.DistanceSquared(data.Point,true) <= .0001f)
                { onFloor = true; break; }
            bool fence = WoodlandBuildCatalog.Get(data.Kind).Tab == BuildTab.Fences;
            return fence || !onFloor || WoodlandGrid.FullySupported(All,sites[data.Id].Owner,data);
        }
        if (data.Stair) return WoodlandStairs.HasPad(All,data);
        return true;
    }

    // Removing a wall can open a room, and removing a floor takes its support away.
    // Upper decks and anything that stood on them then come down with half their listed yield.
    void Settle(int grid)
    {
        for (int pass=0; pass<WoodlandStairs.Stories+2; pass++)
        {
            for (int level=0; level<WoodlandStairs.Stories; level++)
                WoodlandGrid.UpdateRooms(All,grid,level);
            var doomed = new List<Site>();
            foreach (var site in sites.Values)
            {
                var data = site.Data;
                if (data.Grid != grid || data.Kind == SiteKind.Flag || data.Floor && data.Kind != SiteKind.Deck) continue;
                if (!Supported(data)) doomed.Add(site);
            }
            if (doomed.Count == 0)
            {
                var floors = new List<SiteData>();
                foreach (var site in sites.Values)
                    if (site.Data.Grid == grid && site.Data.Floor && site.Data.Complete)
                        floors.Add(site.Data);
                foreach (var floor in floors) UpdateDecks(floor);
                return;
            }
            foreach (var site in doomed)
            {
                if ((site.Data.Walkway || site.Data.Ladder || site.Data.WalkStair) && !site.Data.Complete) Refund(site.Data);
                else
                {
                    SpillChest(site);
                    DropSalvage(site.Data);
                    Forget(site.Data.Id);
                }
            }
        }
    }

    // Preview and commit use the same transitions. A cut never replaces the
    // structural edge, so it cannot invalidate rooms or the storeys above it.
    public static SiteResult EditWall(IEnumerable<Site> nearby, SiteData wall, SiteAction action, out SiteData next)
    {
        next = wall;
        if (!wall.Edge || !wall.Complete) return SiteResult.Gone;
        switch (action)
        {
            case SiteAction.CutDoor:
            case SiteAction.CutWindow:
                if (wall.Wall != WallState.Solid) return SiteResult.NeedSolid;
                next.Wall = action == SiteAction.CutDoor ? WallState.Doorway : WallState.Window;
                foreach (var site in nearby)
                    if (site.Data.Id != wall.Id && (site.Data.Furniture || site.Data.Stair) &&
                        WoodlandGrid.Overlaps(site.Data,next)) return SiteResult.Blocked;
                break;
            case SiteAction.FitDoor:
                if (wall.Wall != WallState.Doorway) return SiteResult.NeedDoorway;
                next.Wall = WallState.Door;
                break;
            case SiteAction.FitGlass:
            case SiteAction.FitBars:
                if (wall.Wall != WallState.Window) return SiteResult.NeedWindow;
                next.Wall = action == SiteAction.FitGlass ? WallState.Glass : WallState.Bars;
                break;
            case SiteAction.RemoveInsert:
                if (wall.Wall is not (WallState.Door or WallState.Glass or WallState.Bars)) return SiteResult.NeedInsert;
                next.Wall = wall.Doorway ? WallState.Doorway : WallState.Window;
                break;
            case SiteAction.Repair:
                if (wall.Wall is not (WallState.Doorway or WallState.Window)) return SiteResult.NeedEmpty;
                next.Wall = WallState.Solid;
                return SiteResult.Repaired;
            case SiteAction.Upgrade:
                return EditUpgrade(wall,out next);
            default: return SiteResult.Gone;
        }
        next.Open = 0;
        return SiteResult.WallChanged;
    }

    public static SiteResult EditUpgrade(SiteData piece, out SiteData next)
    {
        next = piece;
        if (!WoodlandBuildCatalog.Upgradeable(piece)) return SiteResult.NeedUpgrade;
        if (piece.Grade != 0) return SiteResult.AlreadyUpgraded;
        next.Grade = 1;
        return SiteResult.Upgraded;
    }

    // House stairs keep the foundation in their own grid cell. Never treat a
    // neighbouring floor, upper deck or fence walkway as their foundation.
    public static bool HostsStair(SiteData foundation,SiteData stair) =>
        foundation.Complete && foundation.Kind is SiteKind.Flag or SiteKind.Floor &&
        stair.Complete && stair.Stair && !stair.WalkStair && foundation.Grid != 0 &&
        foundation.Grid == stair.Grid && foundation.Level == stair.Level &&
        WoodlandStairs.Covers(stair,foundation.Point);

    public static Site FoundationUnder(IEnumerable<Site> nearby,Site stair)
    {
        if (stair == null) return null;
        foreach (var site in nearby)
            if (site.Owner == stair.Owner && HostsStair(site.Data,stair.Data)) return site;
        return null;
    }

    // The full height bounding box of a staircase covers the floor beneath
    // it, even where there are no steps. For upgrading use the actual flights
    // and landing instead of that oversized demolish selection volume.
    public static bool UpgradeHit(SiteData data,Ray ray,out float distance)
    {
        if (data.Floor)
        {
            distance = 0f;
            if (!data.Complete) return false;
            var inverse = Quaternion.Inverse(data.Basis);
            var floorRay = new Ray(inverse*(ray.origin-data.Point),inverse*ray.direction);
            bool floorHit = false;
            var span = data.Footprint*2f;
            Consider(new Bounds(new Vector3(0,-.3f,0),new Vector3(span.x,1f,span.y)),floorRay,ref distance,ref floorHit);
            if (data.Kind == SiteKind.Flag)
                Consider(new Bounds(new Vector3(0,WoodlandGrid.FlagHeight*.5f,0),
                    new Vector3(.45f,WoodlandGrid.FlagHeight,.45f)),floorRay,ref distance,ref floorHit);
            return floorHit;
        }
        if (!data.Stair) return DemolishHit(data,ray,out distance);
        distance = 0f;
        if (!data.Complete) return false;
        var inv = Quaternion.Inverse(data.Basis);
        var local = new Ray(inv*(ray.origin-data.Point),inv*ray.direction);
        bool hit = false;
        float width = data.WalkStair ? WoodlandWalkway.StairWidth : WoodlandStairs.Width;
        foreach (var flight in data.WalkStair ? WoodlandWalkway.StairFlights(data) : WoodlandStairs.Flights(data.Kind))
        {
            var delta = flight.End-flight.Start;
            var centre = (flight.Start+flight.End)*.5f;
            var inverse = Quaternion.Inverse(Quaternion.LookRotation(delta));
            var ramp = new Ray(inverse*(local.origin-centre),inverse*local.direction);
            Consider(new Bounds(Vector3.down*.08f,new Vector3(width,.16f,delta.magnitude)),ramp,ref distance,ref hit);
        }
        var landing = data.WalkStair ? WoodlandWalkway.StairLanding(data) : WoodlandStairs.Landing(data.Kind);
        Consider(landing,local,ref distance,ref hit);
        return hit;
    }

    // The same volumes the demolish cursor uses. Walls keep their wide panel;
    // floors stay a thin slab so pieces standing on them can be aimed.
    public static bool DemolishHit(SiteData data, Ray ray, out float distance)
    {
        distance = 0;
        if (!data.Demolishable) return false;
        var inv = Quaternion.Inverse(data.Basis);
        var local = new Ray(inv*(ray.origin-data.Point),inv*ray.direction);
        bool hit = false;
        if (data.Edge)
            Consider(new Bounds(new Vector3(0,1.4f,0),new Vector3(WoodlandGrid.Size,2.8f,.2f)),local,ref distance,ref hit);
        else if (data.Floor)
        {
            var span = data.Footprint*2;
            Consider(new Bounds(new Vector3(0,.2f,0),new Vector3(span.x,.4f,span.y)),local,ref distance,ref hit);
            if (data.Kind == SiteKind.Flag)
                Consider(new Bounds(new Vector3(0,WoodlandGrid.FlagHeight*.5f,0),
                    new Vector3(.45f,WoodlandGrid.FlagHeight,.45f)),local,ref distance,ref hit);
        }
        else
        {
            var span = data.Footprint*2;
            float height = Mathf.Max(WoodlandBuildCatalog.Height(data),.45f);
            Consider(new Bounds(new Vector3(0,height*.5f,0),
                new Vector3(Mathf.Max(span.x,.7f),height,Mathf.Max(span.y,.7f))),local,ref distance,ref hit);
        }
        return hit;
    }

    static void Consider(Bounds bounds, Ray ray, ref float distance, ref bool hit)
    {
        if (!bounds.IntersectRay(ray,out float span) || span < 0 || hit && span >= distance) return;
        distance = span;
        hit = true;
    }

    public SiteResult Interact(int owner, Vector3 player, int id, SiteAction action, WoodlandInventory bag)
    {
        var site = Get(id);
        if (site == null) return SiteResult.Gone;
        if (action == SiteAction.Use && site.Data.Complete && site.Data.Planter)
        {
            if (site.Owner != owner) return SiteResult.NotOwner;
            if (!(site.Data.DistanceSquared(player) <= Reach*Reach)) return SiteResult.TooFar;
            var crop = site.Data;
            var result = WoodlandFarming.Use(ref crop,bag);
            if (result is SiteResult.Planted or SiteResult.Fertilized or SiteResult.Harvested)
            {
                site.Data = crop;
                site.Revision++;
            }
            return result;
        }
        if (action == SiteAction.Use && site.Data.Complete &&
            (site.Data.Storage || site.Data.Bedroll || site.Data.Hearth || site.Data.Furnace || site.Data.Workbench))
        {
            if (!(site.Data.DistanceSquared(player) <= Reach*Reach)) return SiteResult.TooFar;
            if (site.Data.Storage) return SiteResult.ChestOpened;
            if (site.Data.Hearth) return SiteResult.HearthOpened;
            if (site.Data.Furnace) return SiteResult.FurnaceOpened;
            if (site.Data.Workbench) return SiteResult.BenchOpened;
            if (site.Owner != owner) return SiteResult.NotOwner;
            beds[owner] = id;
            return SiteResult.BedSet;
        }
        if (action == SiteAction.Toggle && site.Data.Complete && site.Data.Hearth)
        {
            if (!(site.Data.DistanceSquared(player) <= Reach*Reach)) return SiteResult.TooFar;
            if (site.Hearth == null || !site.Hearth.Toggle()) return SiteResult.Missing;
            site.Data.Open = (byte)(site.Hearth.Lit ? 1 : 0);
            site.Revision++;
            return site.Hearth.Lit ? SiteResult.Lit : SiteResult.Doused;
        }
        if (site.Owner != owner) return SiteResult.NotOwner;
        var plan = site.Data;
        if (action is SiteAction.Mark or SiteAction.Demolish)
        {
            if (!plan.Demolishable) return SiteResult.Gone;
            if (!((player-plan.Point).sqrMagnitude <= Reach*Reach)) return SiteResult.TooFar;
            if (action == SiteAction.Mark)
            {
                site.Data.Mark ^= 1;
                site.Revision++;
                return site.Data.Mark != 0 ? SiteResult.Marked : SiteResult.Unmarked;
            }
            if (plan.Mark == 0) return SiteResult.NeedMark;
            GiveSalvage(bag,plan);
            SpillChest(site);
            Forget(plan.Id);
            if (plan.Grid != 0) Settle(plan.Grid);
            return SiteResult.Demolished;
        }
        if (action == SiteAction.Upgrade)
        {
            if (!plan.Complete) return SiteResult.NeedUpgrade;
            if (!((player-plan.Point).sqrMagnitude <= Reach*Reach)) return SiteResult.TooFar;
            var upgraded = EditUpgrade(plan,out var stone);
            if (upgraded != SiteResult.Upgraded) return upgraded;
            if (WoodlandBuildCatalog.ChargeMaterials)
            {
                int cost = WoodlandBuildCatalog.UpgradeCost(plan);
                var material = WoodlandBuildCatalog.UpgradeItem(plan);
                if (bag.Count(material) < cost || Pay(bag,material,cost) != cost) return SiteResult.Missing;
            }
            site.Data = stone;
            site.Revision++;
            return upgraded;
        }
        if (plan.Complete && (plan.Edge || plan.Gate))
        {
            if (!((player-plan.Point).sqrMagnitude <= Reach*Reach)) return SiteResult.TooFar;
            if (action == SiteAction.Toggle && (plan.Wall == WallState.Door || plan.Gate))
            {
                site.Data.Open ^= 1;
                site.Revision++;
                return site.Data.Open != 0 ? SiteResult.Opened : SiteResult.Closed;
            }
            if (plan.Gate) return SiteResult.Gone;
            var result = EditWall(All,plan,action,out var next);
            if (result is not (SiteResult.WallChanged or SiteResult.Repaired)) return result;
            if (result == SiteResult.Repaired && WoodlandBuildCatalog.ChargeMaterials && Pay(bag,Item.Wood,1) == 0)
                return SiteResult.Missing;
            site.Data = next;
            site.Revision++;
            if (site.Data.Grid != 0) Settle(site.Data.Grid);
            return result;
        }
        if (plan.Complete) return SiteResult.Gone;
        if (!(plan.DistanceSquared(player) <= Reach*Reach)) return SiteResult.TooFar;
        if (action == SiteAction.Cancel)
        {
            Refund(plan);
            return SiteResult.Cancelled;
        }
        if (action != SiteAction.Pay) return SiteResult.Gone;
        var valid = Check(All,owner,plan,false);
        if (valid != SiteResult.Planned) return valid;
        if (!WoodlandBuildCatalog.ChargeMaterials)
        {
            plan.Wood = (byte)plan.WoodCost;
            plan.Other = (byte)plan.OtherCost;
        }
        else
        {
            int wood = Pay(bag,Item.Wood,plan.WoodCost-plan.Wood);
            int other = Pay(bag,plan.Material,plan.OtherCost-plan.Other);
            if (wood+other == 0) return SiteResult.Missing;
            plan.Wood += (byte)wood;
            plan.Other += (byte)other;
        }
        site.Data = plan;
        site.Revision++;
        if (plan.Complete && plan.Storage) site.Chest = new WoodlandChest();
        if (plan.Complete && plan.Hearth) site.Hearth = new WoodlandHearth();
        if (plan.Complete && plan.Furnace) site.Furnace = new WoodlandFurnace();
        if (plan.Complete && plan.Bedroll) beds[owner] = id;
        if (plan.Complete && plan.Kind == SiteKind.Flag) ResolveClaims(site);
        if (plan.Complete && plan.Grid != 0 && !plan.Furniture) UpdateDecks(plan);
        return plan.Complete ? SiteResult.Completed : SiteResult.Paid;
    }

    public void TickPlants(float dt)
    {
        foreach (var site in All)
        {
            var plan = site.Data;
            if (!plan.Planter || !plan.Complete || !WoodlandFarming.Seed(plan.CropSeed) || plan.CropProgress >= 1) continue;
            int before = WoodlandFarming.Percent(plan.CropProgress)/5;
            plan.CropProgress = WoodlandFarming.Grow(plan.CropSeed,plan.CropProgress,dt,plan.Fertilized != 0);
            site.Data = plan;
            if (WoodlandFarming.Percent(plan.CropProgress)/5 != before) site.Revision++;
        }
    }

    // A ceiling is a real tile, but never a paid plan. Negative IDs keep the
    // generated tiles independent of the sequence of player-created sites.
    void UpdateDecks(SiteData plan)
    {
        if (!plan.Stair) WoodlandGrid.UpdateRooms(All,plan.Grid,plan.Level);
        var decks = new Dictionary<Vector2Int,Site>();
        var stairs = new Dictionary<Vector2Int,SiteData>();
        var closed = new List<Site>();
        foreach (var site in All)
        {
            var data = site.Data;
            if (!data.Complete || data.Grid != plan.Grid) continue;
            if (data.Floor && data.Level == plan.Level+1) decks.Add(data.Cell,site);
            if (data.Level != plan.Level) continue;
            if (data.Stair && !data.WalkStair) stairs.Add(data.Cell,data);
            if (data.Floor && data.Room != 0) closed.Add(site);
        }
        foreach (var deck in decks.Values)
        {
            bool keep = false;
            foreach (var floor in closed)
                if (floor.Data.Cell == deck.Data.Cell) { keep = true; break; }
            if (keep) continue;
            SpillChest(deck);
            Forget(deck.Data.Id);
        }
        foreach (var floor in closed)
        {
            var tile = floor.Data;
            if (!decks.TryGetValue(tile.Cell,out var deck) || !sites.ContainsKey(deck.Data.Id))
            {
                deck = new Site { Owner = floor.Owner, Data = new SiteData {
                    Kind = SiteKind.Deck, Id = --nextDeck, Grid = tile.Grid, Cell = tile.Cell,
                    Point = tile.Point+Vector3.up*WoodlandStairs.Rise, Level = (byte)(tile.Level+1),
                    Rotation = tile.Rotation
                }};
                sites.Add(deck.Data.Id,deck);
            }
            SiteData stair = default;
            foreach (var candidate in stairs.Values)
                if (WoodlandStairs.Covers(candidate,tile.Point)) { stair = candidate; break; }
            byte openingRotation = stair.Stair ? stair.Rotation : tile.Rotation;
            if (deck.Revision != 0 && deck.Data.Opening == stair.Kind && deck.Data.Lane == stair.Lane &&
                deck.Data.OpeningRotation == openingRotation) continue;
            deck.Data.Opening = stair.Kind;
            deck.Data.Lane = stair.Lane;
            deck.Data.OpeningRotation = openingRotation;
            deck.Revision++;
            DeckChanged?.Invoke(deck.Data);
        }
        foreach (var site in All)
        {
            var stair = site.Data;
            if (!stair.Stair || stair.WalkStair || stair.Grid != plan.Grid) continue;
            int room = 0;
            foreach (var floor in All)
                if (floor.Data.Floor && floor.Data.Complete && floor.Data.Grid == stair.Grid &&
                    floor.Data.Level == stair.Level && floor.Data.Cell == stair.Cell)
                { room = floor.Data.Room; break; }
            if (stair.Room == room) continue;
            site.Data.Room = room;
            site.Revision++;
        }
    }

    // Called synchronously when a flag finishes, before processing another request.
    // Pending flags never reserve territory. First completed claim wins.
    void ResolveClaims(Site winner)
    {
        var lost = new List<Site>();
        foreach (var site in sites.Values)
            if (site.Data.Id != winner.Data.Id && site.Data.Kind == SiteKind.Flag && !site.Data.Complete &&
                (site.Owner == winner.Owner || ClaimsOverlap(site.Data,winner.Data)))
                lost.Add(site);
        foreach (var site in lost)
        {
            Refund(site.Data);
            LostClaim?.Invoke(site.Owner);
        }
    }
}
