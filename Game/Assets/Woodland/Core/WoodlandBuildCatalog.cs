using UnityEngine;

public enum BuildTab : byte { Parts, Walls, Stairs, Furniture, Storage, Lighting, Fences, Defense }
public enum BuildRole : byte { Structure, Furniture, Storage, Bed, Light, Defense, Gate }

public readonly struct BuildPiece
{
    public readonly SiteKind Kind;
    public readonly string Title, Hint, Mesh;
    public readonly Vector2Int Cells;
    public readonly Vector3 Scale;
    public readonly Vector2 Footprint;
    public readonly float Height, Light;
    public readonly BuildTab Tab;
    public readonly BuildRole Role;

    public BuildPiece(SiteKind kind, string title, string hint, string mesh, Vector2 footprint,
        float height, BuildTab tab, BuildRole role, float light = 0, Vector2Int cells = default)
    {
        Kind = kind;
        Title = title;
        Hint = hint;
        Mesh = mesh;
        Cells = cells;
        Scale = Vector3.one;
        if (cells.x > 0)
        {
            // Fit the mesh and its collider together, leaving space for wall posts.
            var limit = (Vector2)cells*(WoodlandGrid.Step/2)-Vector2.one*.21f;
            if (tab == BuildTab.Fences)
                Scale = new Vector3(cells.x*WoodlandGrid.Step/(2*footprint.x),1,Mathf.Min(1,limit.y/footprint.y));
            else
                Scale = Vector3.one*Mathf.Min(1,Mathf.Min(limit.x/footprint.x,limit.y/footprint.y));
            // The sleeping bag stays just under mesh size so it clears a corner stair.
            if (kind == SiteKind.Bed) Scale = Vector3.one*.92f;
            // The drum mesh is short. Storage barrels read at chest height.
            if (kind is SiteKind.BarrelA or SiteKind.WoodBarrel) Scale = Vector3.one*1.7f;
            // Three crates sit side by side across neighbouring foundations.
            if (kind == SiteKind.BoxA) Scale = Vector3.one*.88f;
        }
        Footprint = new(footprint.x*Scale.x,footprint.y*Scale.z);
        Height = height*Scale.y;
        Tab = tab;
        Role = role;
        Light = light;
    }
}

// Approved wood-tier pieces from POLY Survival Construction.
public static class WoodlandBuildCatalog
{
    public static bool ChargeMaterials = true;
    // First stone tier. Walls and floors keep their place and openings.
    public const int WallUpgradeStone = 4;
    public const int FloorUpgradeStone = 6;
    public const int StairUpgradeStone = 5;
    // Two former 2 m palisades make one 4 m tier-2 fence. Test value: 3 wood.
    public const int FenceUpgradeWood = 3;
    public const string WallUpgradeMesh = "SM_Stone_Wall_Lvl_1";
    public const string DoorUpgradeMesh = "SM_Stone_Door_Lvl_1";
    public const string WindowUpgradeMesh = "SM_Stone_Window_Lvl_1";
    public const string FloorUpgradeMesh = "SM_Stone_Floor_Lvl_1";
    public const string PillarUpgradeMesh = "SM_Stone_Pillar_Lvl_1";
    public const string FenceUpgradeMesh = "SM_Wood_Fence";
    public static int UpgradeStone(SiteData data) =>
        data.Edge ? WallUpgradeStone : data.Stair ? StairUpgradeStone : FloorUpgradeStone;
    public static int UpgradeCost(SiteData data) =>
        Fence(data.Kind) ? FenceUpgradeWood : UpgradeStone(data);
    public static Item UpgradeItem(SiteData data) =>
        Fence(data.Kind) ? Item.Wood : Item.Stone;
    public static bool Fence(SiteKind kind) => kind == SiteKind.WoodFenceA;
    public static bool Palisade(SiteData data) =>
        data.Kind == SiteKind.WoodFence || Fence(data.Kind) && data.Grade != 0;
    public static float Height(SiteData data) =>
        Palisade(data) ? Get(SiteKind.WoodFence).Height : Get(data.Kind).Height;
    public static bool Upgradeable(SiteData data) =>
        data.Complete && (data.Edge || data.Stair || Fence(data.Kind) ||
            data.Kind is SiteKind.Flag or SiteKind.Floor);

    public static readonly BuildPiece[] Pieces =
    {
        new(SiteKind.Flag,"Fundament mit Flagge","Einmal die eigene Baufläche abstecken","SM_Floor_Lvl_1",new(WoodlandGrid.Half,WoodlandGrid.Half),3,BuildTab.Parts,BuildRole.Structure),
        new(SiteKind.Floor,"Fundament","Ziehen legt Reihe oder Fläche","SM_Floor_Lvl_1",new(WoodlandGrid.Half,WoodlandGrid.Half),3,BuildTab.Parts,BuildRole.Structure),
        new(SiteKind.Wall,"Wand","Kante ziehen oder fertige Öffnungswand anvisieren","SM_Wall_Lvl_1",new(WoodlandGrid.Half,.14f),2.8f,BuildTab.Parts,BuildRole.Structure),
        new(SiteKind.WallDoor,"Wand mit Türaussparung","Kante ziehen oder fertige Wand anvisieren","",new(WoodlandGrid.Half,.28f),2.8f,BuildTab.Parts,BuildRole.Structure),
        new(SiteKind.WallWindow,"Wand mit Fensteraussparung","Kante ziehen oder fertige Wand anvisieren","",new(WoodlandGrid.Half,.14f),2.8f,BuildTab.Parts,BuildRole.Structure),

        new(SiteKind.TurnStair,"Ecktreppe","3 × 3 Rasterfelder","",new(2,2),3,BuildTab.Stairs,BuildRole.Structure),
        new(SiteKind.StraightStair,"Treppe","Hausraster oder Wehrgang","",new(2,2),3,BuildTab.Stairs,BuildRole.Structure),

        new(SiteKind.Bed,"Schlafsack","Startpunkt","SM_Sleeping_Bag",new(.51f,1.22f),.24f,BuildTab.Furniture,BuildRole.Bed,cells:new(2,3)),
        new(SiteKind.BedB,"Einzelbett","Startpunkt","SM_Bed_01",new(.52f,1.00f),1.07f,BuildTab.Furniture,BuildRole.Bed,cells:new(2,3)),
        new(SiteKind.Planter,"Beet","An der Werkbank herstellen und hier einsetzen","",new(.90f,.65f),.34f,BuildTab.Furniture,BuildRole.Furniture),
        new(SiteKind.WorkbenchA,"Werkbank","Werkbankrezepte öffnen","SM_Wood_Workbench",new(1.025f,.497f),1.48f,BuildTab.Furniture,BuildRole.Furniture,cells:new(3,2)),

        new(SiteKind.WoodBarrel,"Fass","20 Plätze","SM_Wood_Barrel",new(.24f,.24f),.79f,BuildTab.Storage,BuildRole.Storage,cells:new(2,2)),
        new(SiteKind.WoodCrate,"Lange Lagerkiste","20 Plätze","SM_Wood_Crate",new(1.025f,.531f),.92f,BuildTab.Storage,BuildRole.Storage,cells:new(4,2)),

        new(SiteKind.BonfireA,"Kleines Lagerfeuer","Brennstoff und Kochen","SM_Bonfire_01",new(.80f,.69f),.47f,BuildTab.Lighting,BuildRole.Light,WoodlandSight.FireLight,new(2,2)),
        new(SiteKind.BonfireC,"Großes Lagerfeuer","Brennstoff und Kochen","SM_Bonfire_03",new(1.10f,1.04f),1.55f,BuildTab.Lighting,BuildRole.Light,WoodlandSight.FireLight,new(3,3)),
        new(SiteKind.Brazier,"Grill","Brennstoff und Kochen","SM_Brazier",new(.54f,.27f),1.07f,BuildTab.Lighting,BuildRole.Light,10,new(2,1)),
        new(SiteKind.Furnace,"Hochofen","Holz zu Kohle, nur draußen","SM_Furnace",new(1.15f,1.15f),2.73f,BuildTab.Lighting,BuildRole.Furniture,WoodlandSight.FireLight,new(3,3)),
        new(SiteKind.LampA,"Baustrahler","Frei platzieren und ausrichten","SM_Lamp_01",new(.16f,.13f),.46f,BuildTab.Lighting,BuildRole.Light,WoodlandSight.LampLight),
        new(SiteKind.WallTorch,"Wandfackel","Unter Tab herstellen und an eine fertige Wand setzen","",new(.12f,.10f),1.95f,BuildTab.Lighting,BuildRole.Light,WoodlandSight.TorchLight),

        new(SiteKind.WoodFenceA,"Zaun","Stacheldraht","SM_Wooden_Fence_01",new(1.5f,.18f),2.43f,BuildTab.Fences,BuildRole.Defense,cells:new(4,1)),
        new(SiteKind.Walkway,"Wehrgang","Hinter den Zaun, 2 m hoch","",new(2,.75f),2f,BuildTab.Fences,BuildRole.Structure),

        new(SiteKind.Barricade05,"Kleine Spießsperre","Mit Steinen befestigt","SM_Barricades_05",new(.78f,.59f),.96f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.Barricade06,"Kreuzsperre","Gekreuzte Holzspieße","SM_Barricades_06",new(1.60f,1.11f),2.34f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.Barricade08,"Pfahlwand","Hohe, dichte Holzpfähle","SM_Barricades_08",new(1.58f,.32f),2.86f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.Barricade15,"Holzbarriere","Gestapelte Baumstämme","SM_Barricades_15",new(1.50f,.26f),1.21f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.SandbagsA,"Sandsackstapel","Hoher, schmaler Stapel","SM_Sandbags_A",new(.39f,.40f),.99f,BuildTab.Defense,BuildRole.Defense),
    };

    // Held back from building so the meshes can return later as world props.
    public static readonly BuildPiece[] Props =
    {
        new(SiteKind.RobotWreck,"Roboterwrack","Beute","",new(.83f,.64f),.65f,BuildTab.Storage,BuildRole.Storage),
        new(SiteKind.Fire,"Lagerfeuer","Am Boden","SM_Bonfire_02",new(1.14f,.67f),1.4f,BuildTab.Parts,BuildRole.Light,WoodlandSight.FireLight),
        new(SiteKind.Chest,"Holzkiste","20 Plätze","SM_Box_02",new(.50f,.30f),.70f,BuildTab.Parts,BuildRole.Storage),
        new(SiteKind.BoxA,"Lagerkiste","20 Plätze","SM_Box_01",new(.51f,.49f),1.00f,BuildTab.Storage,BuildRole.Storage,cells:new(2,2)),
        new(SiteKind.BarrelA,"Lagerfass","20 Plätze","SM_Barrel",new(.24f,.24f),.79f,BuildTab.Storage,BuildRole.Storage,cells:new(2,2)),
        new(SiteKind.FoodShelfB,"Vorratsregal","20 Plätze","SM_Food_Shelf_02",new(.92f,.35f),2.37f,BuildTab.Storage,BuildRole.Storage,cells:new(2,1)),
        new(SiteKind.BedA,"Doppelbett","Startpunkt","SM_Bed",new(1.05f,1.35f),.86f,BuildTab.Furniture,BuildRole.Bed,cells:new(2,3)),
        new(SiteKind.BedC,"Etagenbett","Startpunkt","SM_Bed_02",new(.53f,1.00f),2.00f,BuildTab.Furniture,BuildRole.Bed,cells:new(1,2)),
        new(SiteKind.Cabinet,"Unterschrank","20 Plätze","SM_Cabinet_A",new(.45f,.32f),.91f,BuildTab.Storage,BuildRole.Storage,cells:new(1,1)),
        new(SiteKind.Cupboard,"Küchenschrank","20 Plätze","SM_Cupboard",new(1.03f,.45f),2.03f,BuildTab.Storage,BuildRole.Storage,cells:new(2,1)),
        new(SiteKind.DresserA,"Kommode","20 Plätze","SM_Dresser_A",new(.76f,.31f),.92f,BuildTab.Storage,BuildRole.Storage,cells:new(2,1)),
        new(SiteKind.FloorCabinetA,"Wandschrank","20 Plätze","SM_Floor_Cabinet_A",new(.51f,.45f),1.89f,BuildTab.Storage,BuildRole.Storage,cells:new(1,1)),
        new(SiteKind.WoodFence,"Palisade","Holzpalisade","SM_Wood_Fence",new(1,.23f),3.26f,BuildTab.Fences,BuildRole.Defense,cells:new(2,1)),
        new(SiteKind.Gate,"Palisadentor","Nur vom Besitzer zu öffnen","SM_Gate",new(2.44f,.67f),3.91f,BuildTab.Fences,BuildRole.Gate,cells:new(4,1)),
        new(SiteKind.Barricade07,"Doppelte Pfahlreihe","Zwei Reihen Holzspieße","SM_Barricades_07",new(1.62f,.72f),2.41f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.SandbagsB,"Lose Sandsäcke","Niedrige, breite Deckung","SM_Sandbags_B",new(.80f,.87f),.66f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.WoodFenceB,"Holzzaun B","3 m","SM_Wooden_Fence_02",new(1.5f,.18f),2.43f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.WoodFenceCorner,"Zaunecke","3 × 3 m","SM_Wooden_Fence_03",new(1.58f,1.57f),2.43f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.Barricade01,"Barrikade 1","Deckung","SM_Barricades_01",new(1.53f,.63f),.84f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.Barricade02,"Barrikade 2","Deckung","SM_Barricades_02",new(1.15f,.50f),.79f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.Barricade03,"Barrikade 3","Deckung","SM_Barricades_03",new(1.56f,.71f),1.05f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.Barricade04,"Barrikade 4","Deckung","SM_Barricades_04",new(1.47f,1.05f),.60f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.Barricade09,"Barrikade 9","Deckung","SM_Barricades_09_B",new(1.16f,.30f),2.25f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.Barricade10,"Barrikade 10","Deckung","SM_Barricades_10_A",new(1.16f,.30f),2.25f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.Barricade11,"Barrikade 11","Deckung","SM_Barricades_11",new(1.05f,.30f),1.13f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.Barricade12,"Barrikade 12","Deckung","SM_Barricades_12",new(1.05f,.28f),2.00f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.Barricade13,"Barrikade 13","Deckung","SM_Barricades_13",new(1.03f,.10f),1.00f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.Barricade14,"Barrikade 14","Deckung","SM_Barricades_14",new(.75f,.47f),1.32f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.Barricade16,"Barrikade 16","Deckung","SM_Barricades_16",new(.69f,.28f),1.03f,BuildTab.Defense,BuildRole.Defense),
        new(SiteKind.MattressA,"Matratze gerollt","Startpunkt","SM_Mattress_A",new(.46f,.62f),.77f,BuildTab.Furniture,BuildRole.Bed),
        new(SiteKind.WorkbenchB,"Werkbank B","Platzieren","SM_Workbench_02",new(1.03f,.45f),1.74f,BuildTab.Furniture,BuildRole.Furniture),
        new(SiteKind.TableA,"Tisch A","Platzieren","SM_Table_01",new(1.05f,.44f),1.12f,BuildTab.Furniture,BuildRole.Furniture),
        new(SiteKind.TableB,"Tisch B","Platzieren","SM_Table_02",new(1.11f,.50f),.91f,BuildTab.Furniture,BuildRole.Furniture),
        new(SiteKind.ChairA,"Stuhl A","Platzieren","SM_Chair_01_A",new(.23f,.27f),.86f,BuildTab.Furniture,BuildRole.Furniture),
        new(SiteKind.ChairB,"Stuhl B","Platzieren","SM_Chair_01_B",new(.32f,.31f),.85f,BuildTab.Furniture,BuildRole.Furniture),
        new(SiteKind.ChairC,"Stuhl C","Platzieren","SM_Chair_02_A",new(.21f,.24f),.90f,BuildTab.Furniture,BuildRole.Furniture),
        new(SiteKind.ChairD,"Hocker","Platzieren","SM_Chair_02_B",new(.33f,.49f),.42f,BuildTab.Furniture,BuildRole.Furniture),
        new(SiteKind.BenchA,"Bank A","Platzieren","SM_Bench",new(1.13f,.90f),.86f,BuildTab.Furniture,BuildRole.Furniture),
        new(SiteKind.BenchB,"Bank B","Platzieren","SM_Bench_01",new(.97f,.40f),.94f,BuildTab.Furniture,BuildRole.Furniture),
        new(SiteKind.BenchC,"Bank C","Platzieren","SM_Bench_02",new(1.14f,.58f),.90f,BuildTab.Furniture,BuildRole.Furniture),
        new(SiteKind.BenchD,"Bank D","Platzieren","SM_Bench_03",new(.97f,.40f),.94f,BuildTab.Furniture,BuildRole.Furniture),
        new(SiteKind.BenchE,"Bank E","Platzieren","SM_Bench_04",new(1.01f,.30f),.74f,BuildTab.Furniture,BuildRole.Furniture),
        new(SiteKind.BenchF,"Bank F","Platzieren","SM_Bench_05",new(.54f,.34f),.51f,BuildTab.Furniture,BuildRole.Furniture),
        new(SiteKind.LampB,"Lampe B","Licht","SM_Lamp_02",new(.17f,.14f),.46f,BuildTab.Furniture,BuildRole.Light,WoodlandSight.TorchLight),
        new(SiteKind.LampC,"Lampe C","Licht","SM_Lamp_03",new(.20f,.19f),.40f,BuildTab.Furniture,BuildRole.Light,WoodlandSight.TorchLight),
        new(SiteKind.LampD,"Lampe D","Licht","SM_Lamp_A",new(.14f,.19f),.44f,BuildTab.Furniture,BuildRole.Light,WoodlandSight.TorchLight),
        new(SiteKind.BonfireD,"Feuerstelle D","Licht","SM_Bonfire_04",new(.46f,.40f),1.54f,BuildTab.Furniture,BuildRole.Light,WoodlandSight.FireLight),
        new(SiteKind.BoxB,"Kiste B","20 Plätze","SM_Box_014",new(.48f,.49f),1.00f,BuildTab.Storage,BuildRole.Storage),
        new(SiteKind.BoxC,"Kleine Kiste","20 Plätze","SM_Box_03_B",new(.20f,.23f),.23f,BuildTab.Storage,BuildRole.Storage),
        new(SiteKind.BoxD,"Kiste D","20 Plätze","SM_Box_04",new(.31f,.31f),.59f,BuildTab.Storage,BuildRole.Storage),
        new(SiteKind.BoxE,"Flache Kiste","20 Plätze","SM_Box_05_A",new(.23f,.12f),.22f,BuildTab.Storage,BuildRole.Storage),
        new(SiteKind.BoxF,"Kästchen","20 Plätze","SM_Box_06_A",new(.17f,.16f),.26f,BuildTab.Storage,BuildRole.Storage),
        new(SiteKind.BoxG,"Brett","20 Plätze","SM_Box_07_A",new(.10f,.10f),.05f,BuildTab.Storage,BuildRole.Storage),
        new(SiteKind.BarrelB,"Fass B","20 Plätze","SM_Barrel_02",new(.31f,.34f),1.33f,BuildTab.Storage,BuildRole.Storage),
        new(SiteKind.DresserB,"Kommode B","20 Plätze","SM_Dresser_B",new(.75f,.47f),.91f,BuildTab.Storage,BuildRole.Storage),
        new(SiteKind.FloorCabinetB,"Bodenschrank B","20 Plätze","SM_Floor_Cabinet_B",new(.53f,.65f),1.89f,BuildTab.Storage,BuildRole.Storage),
        new(SiteKind.FoodShelfA,"Vorratsregal A","20 Plätze","SM_Food_Shelf_01",new(.91f,.35f),2.35f,BuildTab.Storage,BuildRole.Storage),
        new(SiteKind.Bookshelf,"Bücherregal","20 Plätze","SM_Bookshelf",new(.28f,.11f),.51f,BuildTab.Storage,BuildRole.Storage),
        new(SiteKind.ToolCabinetA,"Werkzeugschrank A","20 Plätze","SM_Tool_Cabinet_01",new(1.30f,.34f),2.20f,BuildTab.Storage,BuildRole.Storage),
        new(SiteKind.ToolCabinetB,"Werkzeugschrank B","20 Plätze","SM_Tool_Cabinet_02",new(.92f,.35f),2.37f,BuildTab.Storage,BuildRole.Storage),
    };

    public static bool TryGet(SiteKind kind, out BuildPiece piece)
    {
        foreach (var item in Pieces)
            if (item.Kind == kind) { piece = item; return true; }
        foreach (var item in Props)
            if (item.Kind == kind) { piece = item; return true; }
        piece = default;
        return false;
    }

    public static BuildPiece Get(SiteKind kind) => TryGet(kind, out var piece) ? piece : default;
    public static bool Known(SiteKind kind)
    {
        foreach (var item in Pieces)
            if (item.Kind == kind) return true;
        return false;
    }
    // Without a flag the bar offers only that claim. Afterwards the flag stays off the list.
    public static bool Listed(SiteKind kind, bool holdsFlag) =>
        holdsFlag ? Known(kind) && kind != SiteKind.Flag : kind == SiteKind.Flag;
    public static bool Deployable(SiteKind kind) => TryGet(kind, out var piece) &&
        piece.Role is BuildRole.Furniture or BuildRole.Storage or BuildRole.Bed or BuildRole.Light or BuildRole.Defense or BuildRole.Gate
        && kind != SiteKind.Fire;
    public static bool Storage(SiteKind kind) => TryGet(kind, out var piece) && piece.Role == BuildRole.Storage;
    public static bool Bed(SiteKind kind) => TryGet(kind, out var piece) && piece.Role == BuildRole.Bed;
    public static bool Light(SiteKind kind) => TryGet(kind, out var piece) && (piece.Role == BuildRole.Light || Furnace(kind));
    public static bool Lamp(SiteKind kind) => kind is SiteKind.LampA or SiteKind.LampB or SiteKind.LampC or SiteKind.LampD;
    public static bool WallTorch(SiteKind kind) => kind == SiteKind.WallTorch;
    public static bool Hearth(SiteKind kind) => kind is SiteKind.BonfireA or SiteKind.BonfireC or SiteKind.Brazier or SiteKind.Fire;
    public static bool Furnace(SiteKind kind) => kind == SiteKind.Furnace;
    public static bool Workbench(SiteKind kind) => kind is SiteKind.WorkbenchA or SiteKind.WorkbenchB;
    public static bool Lit(SiteData data) => data.Light && data.Complete && (!(Hearth(data.Kind) || Furnace(data.Kind)) || data.Open != 0);
    public static bool Gate(SiteKind kind) => kind == SiteKind.Gate;
    // The listed fence, plus saved palisades that left the build list. A drag lays a straight run.
    public static bool FenceLine(SiteKind kind) =>
        TryGet(kind, out var piece) && piece.Tab == BuildTab.Fences && piece.Role == BuildRole.Defense;
    public static bool Walkway(SiteKind kind) => kind == SiteKind.Walkway;
    public static bool FloorFill(SiteKind kind) => kind == SiteKind.Floor;
    // Walls, floors, fences and walkways place on release after a held drag.
    public static bool DragPlace(SiteKind kind) =>
        FenceLine(kind) || Walkway(kind) || Wall(kind) || FloorFill(kind);
    public static bool Ladder(SiteKind kind) => kind == SiteKind.Ladder;
    public static bool Wall(SiteKind kind) => kind is SiteKind.Wall or SiteKind.WallDoor or SiteKind.WallWindow;
    public static WallState Frame(SiteKind kind) =>
        kind == SiteKind.WallDoor ? WallState.Doorway : kind == SiteKind.WallWindow ? WallState.Window : WallState.Solid;
    public static Vector2 Footprint(SiteKind kind, bool doorway) =>
        Wall(kind) ? new(WoodlandGrid.Half, doorway ? .28f : .14f) :
        TryGet(kind, out var piece) ? piece.Footprint : new(WoodlandGrid.Half,WoodlandGrid.Half);
}
