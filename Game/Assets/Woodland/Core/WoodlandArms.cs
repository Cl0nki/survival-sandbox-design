using System.Collections.Generic;
using UnityEngine;

public enum ArmKind : byte { None, Firearm, Melee, Thrown, Charge, Mine }
public enum FireMode : byte { Semi, Auto, Bolt, Pump }
public enum ShotFx : byte { Pistol, Bolt, Shotgun, Smg, Assault, Mg, Rocket, Throw, Blast }

public readonly struct ArmSpec
{
    public readonly Item Weapon, Ammo;
    public readonly ArmKind Kind;
    public readonly FireMode Mode;
    public readonly ShotFx Fx;
    public readonly int Magazine, Pellets, Stack;
    public readonly float Damage, Speed, Life, Interval, Reload, Spread, Kick, Held, Reach, Blast, Gravity;
    public readonly string Mesh, Mag, Title, Round;

    public ArmSpec(Item weapon, Item ammo, ArmKind kind, FireMode mode, ShotFx fx,
        int magazine, int pellets, int stack, float damage, float speed, float life,
        float interval, float reload, float spread, float kick, float held, float reach,
        float blast, float gravity, string mesh, string mag, string title, string round)
    {
        Weapon = weapon; Ammo = ammo; Kind = kind; Mode = mode; Fx = fx;
        Magazine = magazine; Pellets = pellets; Stack = stack;
        Damage = damage; Speed = speed; Life = life; Interval = interval; Reload = reload;
        Spread = spread; Kick = kick; Held = held; Reach = reach; Blast = blast; Gravity = gravity;
        Mesh = mesh; Mag = mag; Title = title; Round = round;
    }

    public bool Firearm => Kind == ArmKind.Firearm;
    public bool Automatic => Firearm && Mode == FireMode.Auto;
}

// Range kit from the local Mega Weapons Kit. Woodland keeps the hunting pair.
public static class WoodlandArms
{
    static readonly Dictionary<Item,ArmSpec> specs = new();
    static readonly Dictionary<Item,string> titles = new();
    static readonly Dictionary<Item,string> rounds = new();
    static readonly Dictionary<Item,int> stacks = new();

    static WoodlandArms()
    {
        Gun(Item.Pistol,Item.Bullet,FireMode.Semi,ShotFx.Pistol,8,1,.55f,112,.52f,.32f,1.55f,.018f,.55f,.34f,
            "SM_Hunting_Pistol","SM_MagazineFor_Hunting_Pistol","Jagdpistole","SM_Bullet_9_ONE");
        Gun(Item.Rifle,Item.RifleRound,FireMode.Bolt,ShotFx.Bolt,5,1,.92f,240,.85f,1.15f,2.4f,.006f,.85f,1.05f,
            "SM_Hunting_Sniper_Rifle","SM_Magazine_For_HuntingSniper_Rifle","Jagdgewehr","SM_Bullet_7_62_54_FMG_ONE");
        Gun(Item.ArmyPistol,Item.Bullet,FireMode.Semi,ShotFx.Pistol,15,1,.48f,128,.48f,.18f,1.7f,.016f,.48f,.28f,
            "SM_Army_Pistol","SM_Magazine_For_Army_Pistol","Armeepistole","SM_Bullet_9_ONE");
        Gun(Item.CivilianPistol,Item.Ammo380,FireMode.Semi,ShotFx.Pistol,7,1,.38f,98,.42f,.22f,1.35f,.022f,.42f,.26f,
            "SM_Civilian_Pistol","SM_Magazine_For_Civilian_Pistol","Zivilpistole","SM_Bullet_0_380_ONE");
        Gun(Item.PolicePistol,Item.Bullet,FireMode.Semi,ShotFx.Pistol,12,1,.46f,118,.46f,.16f,1.5f,.014f,.44f,.30f,
            "SM_Police_Gun","SM_Magazine_For_Police_Gun","Polizeipistole","SM_Bullet_9_ONE");
        Gun(Item.Revolver,Item.Ammo357,FireMode.Semi,ShotFx.Pistol,6,1,.76f,155,.58f,.48f,2.6f,.012f,.95f,.36f,
            "SM_Revolver",null,"Revolver","SM_Bullet_357_ONE");
        Gun(Item.ArmyShotgun,Item.Buckshot,FireMode.Pump,ShotFx.Shotgun,5,7,.13f,92,.28f,.92f,2.8f,.085f,1.05f,1.12f,
            "SM_Army_Shotgun",null,"Armeeschrotflinte","SM_12_Buckshot");
        Gun(Item.PoliceShotgun,Item.Buckshot,FireMode.Pump,ShotFx.Shotgun,7,8,.12f,88,.26f,.78f,2.5f,.078f,.95f,1.02f,
            "SM_Police_Shotgun",null,"Polizeischrotflinte","SM_12_Buckshot");
        Gun(Item.PumpShotgun,Item.Buckshot,FireMode.Pump,ShotFx.Shotgun,6,8,.14f,96,.27f,.88f,2.7f,.072f,1.0f,.92f,
            "Modern_Pump_Action_Shotgun",null,"Pumpgun","SM_12_Buckshot");
        Gun(Item.AssaultShotgun,Item.Slug,FireMode.Semi,ShotFx.Shotgun,8,1,.62f,145,.42f,.34f,2.2f,.028f,.72f,1.0f,
            "SM_Assault_Shotgun","SM_Magazine_For_Assault_Shotgun","Sturmschrotflinte","SM_12_BULLET");
        Gun(Item.ArmySmg,Item.Bullet,FireMode.Auto,ShotFx.Smg,30,1,.20f,135,.38f,.085f,2.1f,.032f,.38f,.68f,
            "SM_Army_Submachine_Gun","SM_Magazine_For_Army_Submachine_Gun","Armee-MP","SM_Bullet_9_ONE");
        Gun(Item.CivilianSmg,Item.Ammo45,FireMode.Auto,ShotFx.Smg,25,1,.24f,118,.36f,.095f,2.0f,.036f,.42f,.66f,
            "SM_Civilian_Submachine_Gun",null,"Zivil-MP","SM_Bullet_45_ONE");
        Gun(Item.PoliceSmg,Item.Bullet,FireMode.Auto,ShotFx.Smg,32,1,.18f,142,.36f,.072f,1.9f,.028f,.34f,.58f,
            "SM_Police_Submachine_Gun","SM_Magazine_For_Police_Submachine_Gun","Polizei-MP","SM_Bullet_9_ONE");
        Gun(Item.SpecialSmg,Item.Ammo939,FireMode.Auto,ShotFx.Smg,20,1,.34f,168,.48f,.11f,2.3f,.018f,.52f,.64f,
            "SM_Special_Submachine_Gun","SM_Magazine_For_Special_Submachine_Gun","Spezial-MP","SM_Bullet_9_39_SPECIAL_CHUCK_FMJ_ONE");
        Gun(Item.TacticalSmg,Item.Ammo57,FireMode.Auto,ShotFx.Smg,40,1,.16f,175,.40f,.062f,2.0f,.024f,.30f,.70f,
            "SM_Tactical_Submachine_Gun","SM_Magazine_Tactical_Submachine_Gun","Taktik-MP","SM_Bullet_5_7_ONE");
        Gun(Item.Rifle545,Item.Ammo545,FireMode.Auto,ShotFx.Assault,30,1,.34f,210,.62f,.10f,2.2f,.020f,.58f,.98f,
            "SM_Assault_Rifle_5,45","SM_Magazine_For_Assault_Rifle_5,45","Sturmgewehr 5,45","SM_Bullet_5_56_FMJ_ONE");
        Gun(Item.Rifle556,Item.Ammo556,FireMode.Auto,ShotFx.Assault,30,1,.36f,225,.66f,.095f,2.15f,.018f,.55f,.96f,
            "SM_Assault_Rifle_5,56","SM_Magazine_For_Assault_Rifle_5,56","Sturmgewehr 5,56","SM_Bullet_5_56_FMJ_ONE");
        Gun(Item.Rifle556Proto,Item.Ammo556,FireMode.Auto,ShotFx.Assault,20,1,.40f,218,.64f,.12f,2.4f,.022f,.62f,1.02f,
            "Assault_Rifle_5.56_Prototype",null,"Prototyp 5,56","SM_Bullet_5_56_FMJ_ONE");
        Gun(Item.Rifle939,Item.Ammo939,FireMode.Auto,ShotFx.Assault,20,1,.44f,188,.58f,.105f,2.25f,.016f,.60f,.94f,
            "SM_Assault_Rifle_9x39","SM_Magazine_For_SM_Assault_Rifle_9x39","Sturmgewehr 9x39","SM_Bullet_9_39_SPECIAL_CHUCK_FMJ_ONE");
        Gun(Item.Bullpup,Item.Ammo556,FireMode.Auto,ShotFx.Assault,30,1,.33f,232,.68f,.088f,2.05f,.017f,.50f,.78f,
            "SM_Bulpam_Assault_Rifle","SM_Magazine__For_Bulpam_Assault_Rifle","Bullpup-Gewehr","SM_Bullet_5_56_FMJ_ONE");
        Gun(Item.ArmySniper,Item.Ammo762,FireMode.Bolt,ShotFx.Bolt,10,1,.88f,255,.95f,1.25f,2.6f,.005f,.90f,1.12f,
            "SM_Army_Sniper_Rifle","SM_Magazine_For_Army_Sniper_Rifle","Armee-Scharfschützengewehr","SM_Bullet_7_62_54_FMG_ONE");
        Gun(Item.PoliceSniper,Item.Ammo300,FireMode.Semi,ShotFx.Bolt,10,1,.80f,270,1.0f,.55f,2.3f,.004f,.78f,1.02f,
            "SM_Police_Sniper_Rifle","SM_Magazine_For_Police_Sniper_Rifle","Polizei-Scharfschützengewehr","SM_Bullet_300_ONE");
        Gun(Item.PrecisionSniper,Item.Ammo300,FireMode.Bolt,ShotFx.Bolt,5,1,.96f,290,1.1f,1.45f,2.8f,.003f,1.05f,1.22f,
            "SM_High_Precision_Sniper_Rifle","SM_Magazine_For_High_Precision_Sniper_Rifle","Präzisionsgewehr","SM_Bullet_300_ONE");
        Gun(Item.HeavySniper,Item.Ammo50,FireMode.Bolt,ShotFx.Bolt,5,1,1f,310,1.2f,1.7f,3.1f,.004f,1.25f,1.18f,
            "SM_Large_Caliber_Sniper_Rifle","SM_Magazine_For_Large_Caliber_Sniper_Rifle","Schweres Scharfschützengewehr","SM_Bullet_50_ONE");
        Gun(Item.Lmg,Item.Ammo556,FireMode.Auto,ShotFx.Mg,50,1,.32f,215,.70f,.092f,3.4f,.030f,.70f,1.05f,
            "SM_Light_Machine_Gun",null,"Leichtes MG","SM_Bullet_5_56_FMJ_ONE");
        Gun(Item.Hmg,Item.Ammo762,FireMode.Auto,ShotFx.Mg,80,1,.46f,230,.78f,.11f,4.2f,.034f,.95f,1.18f,
            "SM_Heavy_Machine_Gun",null,"Schweres MG","SM_Bullet_7_62_54_FMG_ONE");
        Gun(Item.RocketLauncher,Item.Rocket,FireMode.Semi,ShotFx.Rocket,1,1,1f,42,1.6f,1.8f,2.8f,.01f,1.15f,1.05f,
            "SM_Rocket_Launchers_01",null,"Raketenwerfer","SM_Rocket_For_Rocket_Launchers_01",blast:4.2f);
        Gun(Item.RocketLauncherB,Item.Rocket,FireMode.Semi,ShotFx.Rocket,1,1,1f,36,1.9f,2.2f,3.2f,.008f,1.3f,1.18f,
            "SM_Rocket_Launchers_02",null,"Schwerer Raketenwerfer","SM_Rocket_For_Rocket_Launchers_01",blast:5.4f);

        Melee(Item.CombatKnife,.16f,2.15f,.38f,.42f,"SM_Combat_Knife","Kampfmesser");
        Melee(Item.FlickKnife,.12f,1.95f,.28f,.36f,"SM_Flick_Knife","Springmesser");
        Melee(Item.Karambit,.18f,2.05f,.34f,.40f,"SM_Karambit","Karambit");
        Melee(Item.Kukri,.27f,2.45f,.52f,.58f,"SM_Kukri","Kukri");
        Melee(Item.Machete,.31f,2.75f,.58f,.68f,"SM_Machete","Machete");
        Melee(Item.CombatAxe,.38f,2.55f,.72f,.70f,"SM_Combat_Axe","Kampfaxt");
        Melee(Item.Bayonet545,.22f,3.05f,.50f,.48f,"SM_Bayonet_Knife_5.45","Bajonett 5,45");
        Melee(Item.Bayonet556,.23f,3.15f,.52f,.50f,"SM_Bayonet_Knife_5.56","Bajonett 5,56");
        Melee(Item.SapperShovel,.24f,2.50f,.62f,.72f,"Sapper_Shovel_01","Pionierspaten");
        Melee(Item.SapperShovelB,.21f,2.40f,.56f,.70f,"Sapper_Shovel_02","Feldspaten");
        Throw(Item.ThrowingKnife,5,.34f,28,.9f,.42f,"SM_Throwing_Knife","Wurfmesser");

        Charge(Item.FragGrenade,3,.85f,16,1.15f,2.4f,4.6f,18,"SM_Frag_Grenade","Splittergranate");
        Charge(Item.SmokeGrenade,3,0,14,1.2f,1.6f,5.2f,18,"SM_Smoke_Grenade","Rauchgranate");
        Charge(Item.StunGrenade,3,.12f,15,1.05f,1.4f,4.4f,18,"SM_Stun_Grenade","Blendgranate");
        Charge(Item.Molotov,3,.42f,13,1.25f,2.0f,3.6f,18,"SM_Molotov_01","Molotowcocktail");
        Mine(Item.C4,2,1f,5.2f,"SM_C_Four_01","C4");
        Mine(Item.AntiTankMine,2,1f,4.4f,"SM_Anti_Tank_Mine","Panzermine");
        Mine(Item.InfantryMine,2,.72f,3.2f,"SM_Infantry_Mine","Infanteriemine");

        Ammo(Item.Bullet,24,"Patrone","SM_Bullet_9_ONE");
        Ammo(Item.RifleRound,15,"Gewehrpatrone","SM_Bullet_7_62_54_FMG_ONE");
        Ammo(Item.Ammo380,24,".380","SM_Bullet_0_380_ONE");
        Ammo(Item.Ammo357,18,".357","SM_Bullet_357_ONE");
        Ammo(Item.Ammo45,21,".45","SM_Bullet_45_ONE");
        Ammo(Item.Ammo57,30,"5,7 mm","SM_Bullet_5_7_ONE");
        Ammo(Item.Ammo545,30,"5,45 mm","SM_Bullet_5_56_FMJ_ONE");
        Ammo(Item.Ammo556,30,"5,56 mm","SM_Bullet_5_56_FMJ_ONE");
        Ammo(Item.Ammo762,20,"7,62 mm","SM_Bullet_7_62_54_FMG_ONE");
        Ammo(Item.Ammo939,20,"9x39 mm","SM_Bullet_9_39_SPECIAL_CHUCK_FMJ_ONE");
        Ammo(Item.Ammo300,10,".300","SM_Bullet_300_ONE");
        Ammo(Item.Ammo50,10,".50","SM_Bullet_50_ONE");
        Ammo(Item.Buckshot,12,"Schrot","SM_12_Buckshot");
        Ammo(Item.Slug,8,"Flintenlaufgeschoss","SM_12_BULLET");
        Ammo(Item.Rocket,3,"Rakete","SM_Rocket_For_Rocket_Launchers_01");
        Ammo(Item.Arrow,20,"Pfeil",null);
    }

    static void Gun(Item weapon, Item ammo, FireMode mode, ShotFx fx, int mag, int pellets,
        float damage, float speed, float life, float interval, float reload, float spread, float kick, float held,
        string mesh, string magazine, string title, string round, float blast = 0)
    {
        specs[weapon] = new ArmSpec(weapon,ammo,ArmKind.Firearm,mode,fx,mag,pellets,1,damage,speed,life,
            interval,reload,spread,kick,held,0,blast,0,mesh,magazine,title,round);
        titles[weapon] = title;
        stacks[weapon] = 1;
    }

    static void Melee(Item weapon, float damage, float reach, float interval, float held, string mesh, string title)
    {
        specs[weapon] = new ArmSpec(weapon,Item.None,ArmKind.Melee,FireMode.Semi,ShotFx.Pistol,0,0,1,damage,0,0,
            interval,0,0,.4f,held,reach,0,0,mesh,null,title,null);
        titles[weapon] = title;
        stacks[weapon] = 1;
    }

    static void Throw(Item weapon, int stack, float damage, float speed, float life, float held, string mesh, string title)
    {
        specs[weapon] = new ArmSpec(weapon,weapon,ArmKind.Thrown,FireMode.Semi,ShotFx.Throw,0,1,stack,damage,speed,life,
            .42f,0,.01f,.35f,held,0,0,4.5f,mesh,null,title,mesh);
        titles[weapon] = title;
        stacks[weapon] = stack;
    }

    static void Charge(Item weapon, int stack, float damage, float speed, float life, float fuse, float blast, float gravity,
        string mesh, string title)
    {
        specs[weapon] = new ArmSpec(weapon,weapon,ArmKind.Charge,FireMode.Semi,ShotFx.Blast,0,1,stack,damage,speed,fuse,
            .7f,0,.01f,.4f,.22f,0,blast,gravity,mesh,null,title,mesh);
        titles[weapon] = title;
        stacks[weapon] = stack;
    }

    static void Mine(Item weapon, int stack, float damage, float blast, string mesh, string title)
    {
        specs[weapon] = new ArmSpec(weapon,weapon,ArmKind.Mine,FireMode.Semi,ShotFx.Blast,0,1,stack,damage,0,0,
            .8f,0,0,.2f,.28f,0,blast,0,mesh,null,title,mesh);
        titles[weapon] = title;
        stacks[weapon] = stack;
    }

    static void Ammo(Item item, int stack, string title, string mesh)
    {
        titles[item] = title;
        stacks[item] = stack;
        if (mesh != null) rounds[item] = mesh;
    }

    public static bool Try(Item item, out ArmSpec spec) => specs.TryGetValue(item,out spec);
    public static bool Known(Item item) => specs.ContainsKey(item);
    public static bool Firearm(Item item) => specs.TryGetValue(item,out var spec) && spec.Firearm;
    public static bool Automatic(Item item) => specs.TryGetValue(item,out var spec) && spec.Automatic;
    public static bool Melee(Item item) => specs.TryGetValue(item,out var spec) && spec.Kind == ArmKind.Melee;
    public static bool Thrown(Item item) => specs.TryGetValue(item,out var spec) && spec.Kind is ArmKind.Thrown or ArmKind.Charge;
    public static bool Grenade(Item item) => item is Item.FragGrenade or Item.SmokeGrenade or Item.StunGrenade;
    public static bool Mine(Item item) => specs.TryGetValue(item,out var spec) && spec.Kind == ArmKind.Mine;
    public static bool Combat(Item item) => item is Item.Bow || Known(item);
    public static bool RangeOnly(Item item) => item is not (Item.Pistol or Item.Rifle or Item.Bullet or Item.RifleRound or Item.Bow or Item.Arrow)
        && (Known(item) || stacks.ContainsKey(item) && item is not Item.Arrow);

    public static string Title(Item item) => titles.TryGetValue(item,out var title) ? title : null;
    public static string Mesh(Item item) => specs.TryGetValue(item,out var spec) ? spec.Mesh : rounds.TryGetValue(item,out var round) ? round : null;
    public static string Mag(Item item) => specs.TryGetValue(item,out var spec) ? spec.Mag : null;
    public static float Held(Item item) => specs.TryGetValue(item,out var spec) ? spec.Held : .32f;
    public static float Shown(Item item) => Known(item) ? (Held(item) > .5f ? Held(item) : .42f) : .32f;
    public static int Stack(Item item) => stacks.TryGetValue(item,out int stack) ? stack : 0;
    public static string Sight(Item item) => item switch
    {
        Item.PoliceSniper => "SM_Scope_For_Police_Sniper_Rifle",
        _ => null
    };

    public const byte FlightPistol = 1, FlightRifle = 2, FlightPellet = 3, FlightRocket = 4;
    public const byte FlightKnife = 5, FlightFrag = 6, FlightSmoke = 7, FlightStun = 8, FlightMolotov = 9;
    public const byte FlightSmg = 10, FlightAssault = 11, FlightMg = 12, FlightSlug = 13;

    public static bool BulletFlight(byte kind) => kind is >= FlightPistol and <= FlightRocket or >= FlightSmg and <= FlightSlug;
    public static bool ThrownFlight(byte kind) => kind is >= FlightKnife and <= FlightMolotov;

    public static byte Flight(ArmSpec spec) => spec.Kind switch
    {
        ArmKind.Thrown => FlightKnife,
        ArmKind.Charge => spec.Weapon switch
        {
            Item.SmokeGrenade => FlightSmoke,
            Item.StunGrenade => FlightStun,
            Item.Molotov => FlightMolotov,
            _ => FlightFrag
        },
        _ => spec.Fx switch
        {
            ShotFx.Bolt => FlightRifle,
            ShotFx.Shotgun => spec.Pellets > 1 ? FlightPellet : FlightSlug,
            ShotFx.Smg => FlightSmg,
            ShotFx.Assault => FlightAssault,
            ShotFx.Mg => FlightMg,
            ShotFx.Rocket => FlightRocket,
            _ => FlightPistol
        }
    };

    public static float Recover(ArmSpec spec) => spec.Fx switch
    {
        ShotFx.Smg => .07f,
        ShotFx.Pistol => .09f,
        ShotFx.Assault => .11f,
        ShotFx.Shotgun => .16f,
        ShotFx.Mg => .13f,
        ShotFx.Bolt => .18f,
        ShotFx.Rocket => .22f,
        _ => .1f
    };

    public static Vector3 Spread(Vector3 dir, float spread, bool aiming)
    {
        float cone = spread*(aiming ? .42f : 1f);
        if (cone <= 0 || dir.sqrMagnitude < 1e-8f) return dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector3.forward;
        dir.Normalize();
        var right = Vector3.Cross(dir,Vector3.up);
        if (right.sqrMagnitude < 1e-5f) right = Vector3.right;
        right.Normalize();
        var up = Vector3.Cross(right,dir).normalized;
        float yaw = (Random.value-.5f)*2f*cone;
        float pitch = (Random.value-.5f)*2f*cone;
        return (dir+right*yaw+up*pitch).normalized;
    }

    public static readonly Item[] RangeWeapons = {
        Item.Pistol, Item.Rifle, Item.ArmyPistol, Item.CivilianPistol, Item.PolicePistol, Item.Revolver,
        Item.ArmyShotgun, Item.PoliceShotgun, Item.PumpShotgun, Item.AssaultShotgun,
        Item.ArmySmg, Item.CivilianSmg, Item.PoliceSmg, Item.SpecialSmg, Item.TacticalSmg,
        Item.Rifle545, Item.Rifle556, Item.Rifle556Proto, Item.Rifle939, Item.Bullpup,
        Item.ArmySniper, Item.PoliceSniper, Item.PrecisionSniper, Item.HeavySniper,
        Item.Lmg, Item.Hmg, Item.RocketLauncher, Item.RocketLauncherB,
        Item.CombatKnife, Item.FlickKnife, Item.Karambit, Item.Kukri, Item.Machete, Item.CombatAxe,
        Item.Bayonet545, Item.Bayonet556, Item.SapperShovel, Item.SapperShovelB, Item.ThrowingKnife,
        Item.FragGrenade, Item.SmokeGrenade, Item.StunGrenade, Item.Molotov,
        Item.C4, Item.AntiTankMine, Item.InfantryMine
    };

    public static readonly Item[] RangeAmmo = {
        Item.Arrow, Item.Bullet, Item.RifleRound, Item.Ammo380, Item.Ammo357, Item.Ammo45, Item.Ammo57,
        Item.Ammo545, Item.Ammo556, Item.Ammo762, Item.Ammo939, Item.Ammo300, Item.Ammo50,
        Item.Buckshot, Item.Slug, Item.Rocket
    };
}

public sealed class WoodlandRack
{
    readonly Dictionary<Item,int> loaded = new();
    public double NextShot, ReloadUntil;
    public Item Reloading;

    public int Loaded(Item weapon) => loaded.TryGetValue(weapon,out int n) ? n : 0;

    public void Restore(Item weapon, int rounds)
    {
        if (!WoodlandArms.Try(weapon,out var spec) || !spec.Firearm) return;
        loaded[weapon] = Mathf.Clamp(rounds,0,spec.Magazine);
    }

    public bool ReloadingNow(double now) => now < ReloadUntil;

    public BagResult Reload(WoodlandInventory bag, double now)
    {
        var weapon = bag.Equipped;
        if (!WoodlandArms.Try(weapon,out var spec) || !spec.Firearm) return BagResult.Missing;
        if (ReloadingNow(now)) return BagResult.Busy;
        int haveLoaded = Loaded(weapon);
        if (haveLoaded >= spec.Magazine) return BagResult.Ok;
        int need = spec.Magazine-haveLoaded;
        int have = bag.Count(spec.Ammo);
        if (have <= 0) return BagResult.Missing;
        int take = Mathf.Min(need,have);
        var spent = bag.Consume(spec.Ammo,take);
        if (spent != BagResult.Ok) return spent;
        loaded[weapon] = haveLoaded+take;
        ReloadUntil = now+spec.Reload;
        Reloading = weapon;
        NextShot = ReloadUntil;
        return BagResult.Ok;
    }

    public BagResult Fire(WoodlandInventory bag, bool sprinting, double now)
    {
        var weapon = bag.Equipped;
        if (sprinting) return BagResult.Busy;
        if (!WoodlandArms.Try(weapon,out var spec) || !spec.Firearm) return BagResult.Missing;
        if (ReloadingNow(now) || now < NextShot) return BagResult.Busy;
        int rounds = Loaded(weapon);
        if (rounds <= 0)
        {
            if (bag.Count(spec.Ammo) > 0) return Reload(bag,now);
            NextShot = now+spec.Interval;
            return BagResult.Busy;
        }
        loaded[weapon] = rounds-1;
        NextShot = now+spec.Interval;
        return BagResult.Ok;
    }
}
