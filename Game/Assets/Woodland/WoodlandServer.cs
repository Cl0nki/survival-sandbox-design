using System.Collections.Generic;
using System.IO;
using Unity.Netcode;
using UnityEngine;
using static WoodlandWire;

public sealed class WoodlandServer
{
    sealed class Player
    {
        public int Slot, Owner, Chest;
        public ulong TokenA, TokenB;
        public readonly Dictionary<int,int> KnownSites = new();
        public CharacterController Body;
        public Intent Input;
        public float LastInput, Lean, Draw, Look, LookPitch;
        public bool Ready, FastForward, Nocked;
        public bool InfiniteStamina;
        public byte MoveMultiplier = 1;
        public WoodlandToolSwing ToolSwing;
        public WoodlandLootCast LootCast;
        public double NockAt;
        public Vitals LastVitals;
        public double NextSpike, NextGore;
        public byte Gore;
        public readonly WoodlandPistol Gun = new();
        public readonly WoodlandCarbine Rifle = new();
        public readonly WoodlandRack Rack = new();
        public float Recoil, RecoilTime;
        public readonly WoodlandSurvival Life = new();
        public readonly WoodlandCraft Craft = new();
        public readonly WoodlandInventory Bag = new();
        public readonly WoodlandResources.Observer Observer = new();
    }

    readonly Dictionary<ulong,Player> players = new();
    readonly WoodlandRecipes recipes = WoodlandRecipes.Load();
    readonly WoodlandLayout layout;
    readonly WoodlandWorld world;
    readonly WoodlandResources resources;
    readonly WoodlandSites sites;
    readonly WoodlandStructures structures;
    readonly WoodlandHerd herd;
    readonly WoodlandSounder sounder;
    readonly List<SavedPoi> pois = new();
    readonly System.Random poiRandom = new();
    readonly WoodlandWarren warren;
    readonly WoodlandHits hits = new();
    readonly WoodlandVolley volley = new();
    readonly List<(Vector3 point, bool crouch)> threats = new();
    readonly Dictionary<ulong,HashSet<int>> seenDeer = new();
    readonly Dictionary<ulong,HashSet<int>> seenArrows = new();
    readonly List<(int slot, Vector3 feet, bool dead, bool crouch)> bodies = new();
    int nextShot = 1, nextBlast = 1, nextHazard = 1;
    readonly List<(int Id, Vector3 Point, Item Kind, int Owner, float Armed)> hazards = new();
    readonly List<(int Slot, int Node, float Ready)> racks = new();
    readonly List<int> hidden = new();
    readonly NetworkManager net;
    readonly bool smoke, local, range, meadow, plains, survival;
    bool Trial => range || meadow || plains;
    readonly string saveFolder;
    readonly List<(Vector3 point, float radius, Vector3 forward, float cone)> lights = new();
    readonly Dictionary<ulong,Hello> pending = new();
    readonly Dictionary<ulong,Hello> hellos = new();
    readonly Dictionary<int,SavedPlayer> offline = new();
    readonly Dictionary<int,WoodlandResources.Observer> dormant = new();
    bool started, restored;
    public bool Restored => restored;
    int probeRevision, nextOwner;
    float clock = WoodlandClock.StartSeconds;
    float sentClock = -1;
    float savedAt = -999;

    public WoodlandServer(NetworkManager net, WoodlandLayout layout, bool smoke, bool local, string saveFolder, bool range = false, bool meadow = false, bool plains = false, bool survival = false)
    {
        this.net = net;
        this.layout = layout;
        this.smoke = smoke;
        this.local = local;
        this.range = range;
        this.meadow = meadow;
        this.plains = plains;
        this.survival = survival;
        this.saveFolder = saveFolder;
        WoodlandBuildCatalog.ChargeMaterials = true;
        world = new WoodlandWorld(layout, true, range, meadow, plains, survival);
        structures = new WoodlandStructures(world);
        var save = Trial || string.IsNullOrEmpty(saveFolder) ? null : WoodlandSave.Read(saveFolder,layout);
        resources = new WoodlandResources(world,layout,save == null && !Trial,Trial);
        sites = new WoodlandSites(resources.Refund);
        herd = new WoodlandHerd(layout);
        sounder = new WoodlandSounder(layout);
        warren = new WoodlandWarren(layout);
        if (save != null) Restore(save);
        InitialisePois(save);
        resources.WatchBuildings(point =>
        {
            foreach (var site in sites.All)
                if (site.Data.Complete && site.Data.Covers(point)) return true;
            return false;
        });
        resources.WatchClaims(sites.Claimed);
        sites.DeckChanged += data => structures.Deck(data,sites.All);
        sites.Removed += id =>
        {
            structures.Remove(id);
            Physics.SyncTransforms();
        };
        if (range)
        {
            if (world.Yard != null)
                foreach (var crate in world.Yard.Crates)
                {
                    var point = crate.Point;
                    point.y = world.Ground(point.x,point.z);
                    var planted = sites.PlantAmmoCrate(point,crate.Rotation,crate.Ammo);
                    structures.Build(planted.Data);
                }
            PlantRangeArms();
            Physics.SyncTransforms();
        }
        sites.LostClaim += owner =>
        {
            foreach (var (id,player) in players)
                if (player.Owner == owner) Send(net,id,new SiteReply { Result = SiteResult.Refunded });
        };
        net.OnClientConnectedCallback += Join;
        net.OnClientDisconnectCallback += Leave;
        if (!net.StartServer()) throw new System.Exception("Could not start woodland server.");
        Listen<Hello>(net, (from,msg) =>
        {
            hellos[from] = msg;
            Admit(from);
        });
        Listen<Viewport>(net, (from,msg) =>
        {
            if (float.IsFinite(msg.Aspect) && players.TryGetValue(from,out var player))
                player.Observer.ItemRadius = WoodlandSight.ItemRadius(msg.Aspect);
        });
        Listen<Ready>(net, (from,msg) =>
        {
            if (!players.TryGetValue(from,out var player)) return;
            if (msg.Signature != world.Signature) { net.DisconnectClient(from); return; }
            player.Ready = true;
            SendBag(from,player,BagResult.Ok,default);
            SendCharge(from);
            SendDebugMovement(from,player);
            Debug.Log($"READY slot={player.Slot}");
        });
        Listen<SiteRequest>(net, (from,msg) =>
        {
            if (!players.TryGetValue(from,out var player) || !player.Ready || !player.Life.Alive) return;
            if (player.LootCast.Active) return;
            var result = Build(player,msg);
            if (result is SiteResult.Paid or SiteResult.Completed or SiteResult.ChestOpened or SiteResult.HearthOpened
                or SiteResult.FurnaceOpened or SiteResult.BenchOpened or SiteResult.BedSet or SiteResult.Repaired
                or SiteResult.Demolished or SiteResult.Lit or SiteResult.Doused or SiteResult.Upgraded
                or SiteResult.Planted or SiteResult.Fertilized or SiteResult.Harvested)
                SendBag(from,player,BagResult.Ok,default);
            Send(net,from,new SiteReply { Result = result });
        });
        Listen<BagRequest>(net, (from,msg) =>
        {
            if (!players.TryGetValue(from,out var player) || !player.Ready) return;
            if (msg.Action == BagAction.Respawn)
            {
                if (player.Life.Respawn()) Respawn(from,player);
                return;
            }
            if (!player.Life.Alive) return;
            if (player.LootCast.Active && msg.Action != BagAction.Close) return;
            if (msg.Action == BagAction.Cheat)
            {
                if (!local) return;
                SendBag(from,player,player.Bag.Armory(),default);
                return;
            }
            if (msg.Action == BagAction.FarmCheat)
            {
                if (!local) return;
                SendBag(from,player,player.Bag.GardenKit(),default);
                return;
            }
            if (msg.Action == BagAction.Spawn)
            {
                if (!local) return;
                SendBag(from,player,player.Bag.Spawn((Item)msg.Index),default);
                return;
            }
            if (msg.Action == BagAction.Close)
            {
                CloseChest(player);
                SendBag(from,player,BagResult.Ok,default);
                return;
            }
            if (msg.Action == BagAction.Accessory)
            {
                var attachmentResult = player.Bag.EditAccessory(msg.Index,msg.Expected);
                SendBag(from,player,attachmentResult,default);
                return;
            }
            if (msg.Action == BagAction.Salvage)
            {
                SendBag(from,player,Salvage(player,msg),default);
                return;
            }
            if (msg.Action == BagAction.TakeAll)
            {
                Exchange(from,player,msg);
                return;
            }
            if (msg.Index >= WoodlandChest.Start && msg.Action is BagAction.Click or BagAction.Split ||
                msg.Action == BagAction.Transfer && (msg.Chest != 0 || player.Chest != 0))
            {
                Exchange(from,player,msg);
                return;
            }
            if (msg.Action is BagAction.Harvest or BagAction.Strike or BagAction.Butcher or BagAction.Shoot or BagAction.Swing && player.Life.Sprinting) return;
            if (msg.Action is BagAction.Harvest or BagAction.Strike or BagAction.Butcher or BagAction.Swing)
            {
                double now = Time.fixedTimeAsDouble;
                if (WoodlandToolSwing.IsTool(player.Bag.Equipped))
                {
                    player.ToolSwing.Begin(player.Bag.Equipped,now,player.Bag.NextStrike);
                    return;
                }
                if (player.ToolSwing.Active(now) || player.ToolSwing.Pending) return;
            }
            ItemStack received = default, extra = default;
            Item meal = msg.Action == BagAction.Select && (uint)msg.Hotkey < WoodlandInventory.Columns
                ? player.Bag[WoodlandInventory.Bar+msg.Hotkey].Kind : Item.None;
            var pos = player.Body.transform.position;
            BagResult result;
            if (msg.Action is BagAction.Harvest or BagAction.Strike or BagAction.Butcher or BagAction.Swing)
                result = StrikeWorld(player,out received,out extra);
            else if (msg.Action == BagAction.Shoot)
                result = Release(player,pos);
            else if (msg.Action == BagAction.Reload)
                result = ReloadHeld(player);
            else result = msg.Action switch {
                BagAction.Craft => player.Craft.Start(player.Bag,RecipeFor(player,msg.Index),Time.fixedTimeAsDouble),
                BagAction.Select => player.Life.Activate(player.Bag,msg.Hotkey,player.Input.Move.sqrMagnitude > .01f),
                _ => resources.Interact(msg,player.Bag,player.Observer,
                    pos,player.Look,out received,out extra)
            };
            if (result == BagResult.Ate && meal == Item.Berries && WoodlandFarming.BerrySeedRoll(Random.value))
            {
                var seed = new ItemStack(Item.BerrySeed,1);
                if (player.Bag.Receive(seed) == BagResult.Ok) received = seed;
                else resources.Refund(pos,seed);
            }
            if (msg.Action == BagAction.Select && WoodlandArms.Firearm(player.Bag.Equipped) && LoadedOf(player) == 0)
                ReloadHeld(player);
            if (msg.Action is BagAction.Harvest or BagAction.Strike or BagAction.Butcher or BagAction.Shoot or BagAction.Swing or BagAction.Reload && result == BagResult.Busy) return;
            // Only the automated server advances the two starvation tests.
            if (smoke && result == BagResult.Ate && (player.Slot == 0 || sites.ActiveBed(player.Owner) != 0))
                player.FastForward = true;
            SendBag(from,player,result,received,extra);
        });
        Listen<Intent>(net, (from,msg) =>
        {
            if (!msg.Valid || !players.TryGetValue(from,out var player) || !player.Ready || !player.Life.Alive) return;
            msg.Aim = Mathf.DeltaAngle(0,msg.Aim);
            player.Input = msg;
            player.LastInput = Time.realtimeSinceStartup;
        });
        Listen<ClockSkip>(net, (from,msg) =>
        {
            if (msg.Night > 1 || !players.ContainsKey(from)) return;
            if (smoke)
            {
                if (msg.Night == 0) return;
                clock = WoodlandClock.FullNightSeconds;
            }
            else if (local) clock = msg.Night != 0 ? WoodlandClock.FullNightSeconds : WoodlandClock.StartSeconds;
            else return;
            sentClock = -1;
        });
        Listen<BuildCharge>(net, (from,msg) =>
        {
            if (!local || msg.Charge > 1 || !players.ContainsKey(from)) return;
            WoodlandBuildCatalog.ChargeMaterials = msg.Charge != 0;
            foreach (var id in players.Keys) SendCharge(id);
            Persist();
        });
        Listen<DebugMovement>(net, (from,msg) =>
        {
            if (!local || !players.TryGetValue(from,out var player) || !player.Ready ||
                msg.InfiniteStam > 1 || msg.Speed < 1 || msg.Speed > 5) return;
            player.InfiniteStamina = msg.InfiniteStam != 0;
            player.MoveMultiplier = msg.Speed;
            SendDebugMovement(from,player);
        });
        Debug.Log($"LISTEN seed={layout.seed} size={layout.size} terrain={world.Signature}");
        Persist();
        Debug.Log(restored ? $"SAVE loaded clock={clock:0} sites={CountSites()} players={offline.Count}" : "SAVE created");
    }

    static void CloseChest(Player player)
    {
        player.LootCast.Cancel();
        player.Chest = 0;
        player.Bag.Edit(BagAction.Close);
    }

    WoodlandSites.Site CurrentStation(Player player)
    {
        if (player.Chest == 0) return null;
        var site = sites.Get(player.Chest);
        if (player.Life.Alive && site != null && site.Data.Complete &&
            (site.Chest != null || site.Hearth != null || site.Furnace != null || site.Data.Workbench) &&
            WoodlandStructures.Reachable(player.Body.transform.position,site.Data)) return site;
        CloseChest(player);
        return null;
    }

    WoodlandChest CurrentChest(Player player) => CurrentStation(player)?.Chest;

    BagResult Salvage(Player player,BagRequest msg)
    {
        if ((uint)msg.Index >= WoodlandInventory.Size || !player.Bag[msg.Index].Same(msg.Expected)) return BagResult.Gone;
        var kind = msg.Expected.Kind;
        ItemStack returned = default;
        bool last = player.Bag.Count(kind) == msg.Expected.Count && WoodlandArms.Try(kind,out var spec) && spec.Firearm;
        if (last && WoodlandArms.Try(kind,out var arm))
        {
            int rounds = !range && kind == Item.Pistol ? player.Gun.Loaded : !range && kind == Item.Rifle ? player.Rifle.Loaded : player.Rack.Loaded(kind);
            bool seated = !range && kind == Item.Pistol ? player.Gun.Seated : !range && kind == Item.Rifle ? player.Rifle.Seated : player.Rack.Seated(kind);
            if (arm.UsesMagazine && (seated || rounds > 0)) returned = WoodlandArms.Packed(arm.MagItem,rounds);
            else if (rounds > 0) returned = new ItemStack(arm.Ammo,rounds);
        }
        var result=player.Bag.Salvage(msg.Index,msg.Expected,recipes.FindAny((int)kind),returned);
        if (result == BagResult.Ok && last)
        {
            player.Rack.Clear(kind);
            if (kind == Item.Pistol) player.Gun.Clear();
            if (kind == Item.Rifle) player.Rifle.Clear();
        }
        return result;
    }

    WoodlandRecipes.Recipe RecipeFor(Player player, int output)
    {
        var hand = recipes.Find(output);
        if (hand != null) return hand;
        var site = CurrentStation(player);
        return site != null && site.Data.Workbench ? recipes.FindBench(output) : null;
    }

    void Exchange(ulong from, Player player, BagRequest msg,uint? paidSlots = null)
    {
        var site = CurrentStation(player);
        BagResult result = BagResult.Gone;
        if (msg.Chest == player.Chest && site != null)
        {
            if (msg.Action == BagAction.TakeAll && !paidSlots.HasValue && player.Bag[WoodlandInventory.Cursor].Count == 0 &&
                player.LootCast.Begin(site.Data.Id,WoodlandLootCast.Occupied(site.Chest,site.Hearth,site.Furnace),
                    sites.OwnClaim(player.Owner,player.Body.transform.position,site.Data.Point),Time.fixedTimeAsDouble))
            {
                SendBag(from,player,BagResult.Ok,default);
                return;
            }
            var poi = PoiForSite(site.Data.Id);
            var before = poi != null ? site.Chest?.Dump() : null;
            if (msg.Action == BagAction.TakeAll)
            {
                uint mask = paidSlots ?? uint.MaxValue;
                if (site.Chest != null) result = player.Bag.TakeAll(site.Chest,mask);
                else if (site.Hearth != null) result = player.Bag.TakeAll(site.Hearth,mask);
                else if (site.Furnace != null) result = player.Bag.TakeAll(site.Furnace,mask);
            }
            // Loot sites never accept deposits; respawning cannot erase player storage.
            else if (poi != null && (msg.Action == BagAction.Transfer && msg.Index < WoodlandChest.Start ||
                (msg.Action is BagAction.Click or BagAction.Split) && player.Bag[WoodlandInventory.Cursor].Count != 0))
                result = BagResult.Gone;
            else if (site.Chest != null) result = player.Bag.Exchange(site.Chest,msg.Action,msg.Index,msg.Expected);
            else if (site.Hearth != null) result = player.Bag.Exchange(site.Hearth,msg.Action,msg.Index,msg.Expected);
            else if (site.Furnace != null) result = player.Bag.Exchange(site.Furnace,msg.Action,msg.Index,msg.Expected);
            if (before != null)
                for(int i=0;i<before.Length;i++) if (!before[i].Same(site.Chest[i])) { StartPoiCycle(poi); break; }
            if (msg.Action == BagAction.TakeAll && (site.Chest != null || site.Hearth != null || site.Furnace != null))
                CloseChest(player);
        }
        SendBag(from,player,result,default);
        if (result is not (BagResult.Ok or BagResult.Partial or BagResult.Looted)) return;
        foreach (var (id,other) in players)
            if (id != from && other.Chest == msg.Chest)
                SendBag(id,other,BagResult.Ok,default);
    }

    void TickLootCast(ulong id,Player player)
    {
        if (!player.LootCast.Active) return;
        var site = CurrentStation(player);
        if (site == null || site.Data.Id != player.LootCast.Container)
        {
            CloseChest(player);
            SendBag(id,player,BagResult.TooFar,default);
            return;
        }
        if (!player.LootCast.Ready(Time.fixedTimeAsDouble)) return;
        uint mask = player.LootCast.Mask;
        player.LootCast.Cancel();
        Exchange(id,player,new BagRequest { Action = BagAction.TakeAll, Chest = site.Data.Id },mask);
    }

    SiteResult Build(Player player, SiteRequest request)
    {
        var pos = player.Body.transform.position;
        if (request.Action == SiteAction.Place)
        {
            if (!world.BuildGround(request.Point,request.Kind,request.Rotation,pos.y,out var point)) return SiteResult.Blocked;
            if (WoodlandBuildCatalog.Wall(request.Kind) &&
                WoodlandSites.Layout(sites.All,player.Owner,request.Kind,point,request.Rotation,out var plan,world.Ground) == SiteResult.Planned)
            {
                foreach (var wall in sites.All)
                {
                    if (!WoodlandSites.CanReplace(wall,player.Owner,plan)) continue;
                    bool closing = wall.Data.Wall != WallState.Solid &&
                        (WoodlandBuildCatalog.Frame(request.Kind) == WallState.Solid || wall.Data.Doorway && !plan.Doorway);
                    if (closing && !structures.DoorClear(wall.Data)) return SiteResult.Blocked;
                    break;
                }
            }
            var placed = sites.Place(player.Owner,pos,request.Kind,point,request.Rotation,structures.Free,world.Ground);
            if (placed == SiteResult.WallChanged)
            {
                structures.Build(sites.Get(sites.LastPlaced).Data);
                Physics.SyncTransforms();
            }
            return placed;
        }
        var site = sites.Get(request.Id);
        if (site == null || !player.KnownSites.ContainsKey(request.Id)) return SiteResult.Gone;
        if (request.Action == SiteAction.Use)
        {
            if (!site.Data.Complete || !site.Data.Furniture) return SiteResult.Gone;
        }
        if (request.Action == SiteAction.Toggle && site.Data.Hearth)
        {
            if (!site.Data.Complete) return SiteResult.Gone;
        }
        bool inReach = site.Data.DistanceSquared(pos) <= WoodlandSites.Reach*WoodlandSites.Reach ||
            (pos-site.Data.Point).sqrMagnitude <= WoodlandSites.Reach*WoodlandSites.Reach;
        if (inReach && !(request.Action == SiteAction.Upgrade ?
            WoodlandStructures.SeesUpgrade(pos,site,sites.All) : WoodlandStructures.Sees(pos,site.Data))) return SiteResult.Obstructed;
        if (request.Action == SiteAction.Pay && site.Owner == player.Owner && !site.Data.Complete && !structures.Free(site.Data))
            return SiteResult.Blocked;
        bool fillsOpening = request.Action == SiteAction.Toggle && site.Data.Open != 0 ||
            request.Action is SiteAction.FitDoor or SiteAction.FitGlass or SiteAction.FitBars or SiteAction.Repair;
        if (fillsOpening && site.Owner == player.Owner && (site.Data.Edge || site.Data.Gate) && !structures.DoorClear(site.Data))
            return SiteResult.Blocked;
        var result = sites.Interact(player.Owner,pos,request.Id,request.Action,player.Bag);
        if (result is SiteResult.ChestOpened or SiteResult.HearthOpened or SiteResult.FurnaceOpened or SiteResult.BenchOpened)
        {
            player.Chest = site.Data.Id;
            if (range && PoiForSite(site.Data.Id) == null && site.Chest != null && site.Chest.Empty)
            {
                var ammo = world.Yard?.AmmoAt(site.Data.Point);
                if (ammo != null) site.Chest.FillAmmo(ammo);
                else site.Chest.FillAmmo();
            }
        }
        if (result is SiteResult.Completed or SiteResult.WallChanged or SiteResult.Repaired or SiteResult.Upgraded)
        {
            structures.Build(site.Data);
            Physics.SyncTransforms();
            if (result == SiteResult.Completed) resources.CoverItems(site.Data,item =>
            {
                foreach (var (id,other) in players)
                    if (other.Observer.Visible.Remove(item)) Send(net,id,new ResourceNode { Id = item });
            });
        }
        if (result is SiteResult.Opened or SiteResult.Closed)
        {
            if (site.Data.Gate) structures.Build(site.Data);
            structures.Toggle(site.Data);
        }
        return result;
    }

    void SyncSites(ulong id, Player player)
    {
        var pos = player.Body.transform.position;
        var known = player.KnownSites;
        bool Visible(WoodlandSites.Site site)
        {
            // The owner always knows their flag, so the build bar can hide or offer it correctly.
            if (site.Owner == player.Owner && site.Data.Kind == SiteKind.Flag) return true;
            float radius = player.Observer.ItemRadius;
            return WoodlandSites.DistanceSquared(pos,site.Data.Point) <= radius*radius;
        }
        hidden.Clear();
        foreach (int key in known.Keys)
        {
            var site = sites.Get(key);
            if (site == null || !Visible(site)) hidden.Add(key);
        }
        foreach (int key in hidden)
        {
            known.Remove(key);
            Send(net,id,new SiteUpdate { Data = new SiteData { Id = key } });
        }
        foreach (var site in sites.All)
        {
            int key = site.Data.Id;
            if (known.TryGetValue(key,out int revision) && revision == site.Revision) continue;
            if (!Visible(site)) continue;
            known[key] = site.Revision;
            Send(net,id,new SiteUpdate { Data = site.Data, Mine = (byte)(site.Owner == player.Owner ? 1 : 0) });
        }
    }

    void SendBag(ulong id, Player player, BagResult result, ItemStack received, ItemStack extra = default)
    {
        var site = CurrentStation(player);
        var chest = site?.Chest;
        var hearth = site?.Hearth;
        var furnace = site?.Furnace;
        var state = new BagState { Selected = player.Bag.Selected, Result = result, Received = received,
            Extra = extra, Chest = player.Chest, Bed = sites.ActiveBed(player.Owner),
            Station = site != null ? site.Data.Kind : SiteKind.None,
            LootCastDuration = player.LootCast.Duration, LootCastLeft = player.LootCast.Remaining(Time.fixedTimeAsDouble) };
        if (player.Craft.Current != null)
        {
            state.Crafting = player.Craft.Current.Output;
            state.SecondsLeft = (float)(player.Craft.Finish-Time.fixedTimeAsDouble);
        }
        if (hearth != null)
        {
            state.FuelLeft = hearth.Burn;
            state.CookLeft = hearth.Cook;
            state.Lit = (byte)(hearth.Lit ? 1 : 0);
        }
        else if (furnace != null)
        {
            state.FuelLeft = furnace.Burn;
            state.CookLeft = furnace.Cook;
            state.Lit = (byte)(furnace.Lit ? 1 : 0);
        }
        for (int i=0; i<=WoodlandInventory.Cursor; i++) state.Slots.Add(player.Bag[i]);
        if (chest != null)
            for (int i=0; i<WoodlandChest.Size; i++) state.Slots.Add(chest[i]);
        else if (hearth != null)
            for (int i=0; i<WoodlandHearth.Size; i++) state.Slots.Add(hearth[i]);
        else if (furnace != null)
            for (int i=0; i<WoodlandFurnace.Size; i++) state.Slots.Add(furnace[i]);
        Send(net,id,state);
    }

    void Join(ulong id)
    {
        if (players.Count + pending.Count >= 2) { net.DisconnectClient(id, "Two test slots occupied"); return; }
        pending[id] = default;
        Admit(id);
    }

    void Admit(ulong id)
    {
        if (!pending.ContainsKey(id) || players.ContainsKey(id) || !hellos.TryGetValue(id,out var hello)) return;
        hellos.Remove(id);
        if (hello.TokenA == 0 && hello.TokenB == 0) { net.DisconnectClient(id, "Missing player token"); return; }
        foreach (var other in players.Values)
            if (other.TokenA == hello.TokenA && other.TokenB == hello.TokenB)
            {
                pending.Remove(id);
                net.DisconnectClient(id, "Player already connected");
                return;
            }
        pending.Remove(id);
        SavedPlayer saved = null;
        foreach (var record in offline.Values)
            if (record.TokenA == hello.TokenA && record.TokenB == hello.TokenB) { saved = record; break; }
        int slot = saved != null ? saved.Slot : FreeSlot();
        if (slot < 0) { net.DisconnectClient(id, "Two test slots occupied"); return; }
        foreach (var other in players.Values)
            if (other.Slot == slot) { net.DisconnectClient(id, "Two test slots occupied"); return; }
        var go = new GameObject($"Player {slot}");
        go.transform.position = ClearSpawn(saved != null ? saved.Position : world.Spawn(slot));
        var body = go.AddComponent<CharacterController>();
        body.radius = .31f;
        body.skinWidth = .025f;
        body.slopeLimit = 52;
        // Clear the 12 cm foundation without lifting the capsule into a 2.2 m door frame.
        body.stepOffset = .26f;
        body.height = 1.85f;
        body.center = Vector3.up * .925f;
        var player = new Player { Body = body, Slot = slot, Owner = saved != null ? saved.Owner : ++nextOwner,
            TokenA = hello.TokenA, TokenB = hello.TokenB };
        if (saved != null) RestorePlayer(player,saved);
        if (Trial && saved == null)
        {
            player.Bag.Armory();
            player.Gun.Restore(WoodlandGun.Magazine);
            player.Rifle.Restore(WoodlandRifle.Magazine);
            player.Rack.Restore(Item.Pistol,WoodlandGun.Magazine);
            player.Rack.Restore(Item.Rifle,WoodlandRifle.Magazine);
        }
        if (dormant.TryGetValue(player.Owner,out var parked))
        {
            resources.ClaimLoot(parked,player.Observer);
            dormant.Remove(player.Owner);
        }
        players.Add(id,player);
        offline.Remove(slot);
        seenDeer[id] = new HashSet<int>();
        seenArrows[id] = new HashSet<int>();
        // The automated walker needs trunk and rock positions to navigate without
        // reading pixels. The server still checks the normal interaction reach.
        if (smoke) player.Observer.ToolRadius = 32;
        started = true;
        Send(net,id,new Welcome {
            Version = layout.version, Seed = layout.seed, Size = layout.size, Slot = slot, Signature = world.Signature,
            Range = (byte)(range ? 1 : meadow ? 3 : plains ? 4 : survival ? 5 : 0)
        });
        Send(net,id,new Clock { Seconds = clock });
        SendCharge(id);
        Persist();
    }

    void SendCharge(ulong id) => Send(net,id,new BuildCharge {
        Charge = (byte)(WoodlandBuildCatalog.ChargeMaterials ? 1 : 0),
        Local = (byte)(local ? 1 : 0)
    });

    void SendDebugMovement(ulong id, Player player) => Send(net,id,new DebugMovement {
        InfiniteStam = (byte)(player.InfiniteStamina ? 1 : 0), Speed = player.MoveMultiplier
    });

    int FreeSlot()
    {
        bool[] used = new bool[2];
        foreach (var player in players.Values) used[player.Slot] = true;
        foreach (var record in offline.Values)
            if ((uint)record.Slot < 2) used[record.Slot] = true;
        if (!used[0]) return 0;
        if (!used[1]) return 1;
        return -1;
    }

    bool Lit(Vector3 target)
    {
        foreach (var light in lights)
            if (WoodlandSight.Covers(target,light.point,light.radius,light.forward,light.cone)) return true;
        return false;
    }

    void CollectLights()
    {
        lights.Clear();
        foreach (var site in sites.All)
        {
            if (!WoodlandBuildCatalog.Lit(site.Data)) continue;
            var piece = WoodlandBuildCatalog.Get(site.Data.Kind);
            if (WoodlandBuildCatalog.Lamp(site.Data.Kind))
                lights.Add((WoodlandSight.LampOrigin(site.Data), piece.Light, WoodlandSight.LampBeam(site.Data), WoodlandSight.LampCone));
            else if (site.Data.WallTorch)
                lights.Add((site.Data.Point+Vector3.up*(WoodlandSight.WallTorchMount+.38f), piece.Light, Vector3.zero, 360));
            else
                lights.Add((site.Data.Point, piece.Light, Vector3.zero, 360));
        }
        foreach (var player in players.Values)
            if (player.Ready && player.Life.Alive && player.Bag.Equipped == Item.Torch)
                lights.Add((player.Body.transform.position,WoodlandSight.TorchLight, Vector3.zero, 360));
    }

    void Leave(ulong id)
    {
        pending.Remove(id);
        hellos.Remove(id);
        if (players.Remove(id, out var player))
        {
            offline[player.Slot] = CapturePlayer(player);
            dormant[player.Owner] = player.Observer;
            Object.Destroy(player.Body.gameObject);
        }
        seenDeer.Remove(id);
        seenArrows.Remove(id);
        Persist();
    }

    Vector3 ClearSpawn(Vector3 origin)
    {
        // Never re-use a clearing spawn inside a newly built room.
        for (int i=0; i<160; i++)
        {
            var candidate = origin+Quaternion.Euler(0,137.5f*i,0)*Vector3.forward*Mathf.Sqrt(i);
            candidate.y = world.Ground(candidate.x,candidate.z)+.08f;
            bool blocked = false;
            foreach (var site in sites.All)
                if (site.Data.Complete && site.Data.DistanceSquared(candidate,true)<1) { blocked=true; break; }
            if (!blocked && !Physics.CheckCapsule(candidate+Vector3.up*.4f,candidate+Vector3.up*1.5f,.31f))
                return candidate;
        }
        return origin;
    }

    void Respawn(ulong id, Player player)
    {
        player.Gore = 0;
        player.Gun.Clear();
        player.Rifle.Clear();
        player.Rack.Clear(Item.Pistol);
        player.Rack.Clear(Item.Rifle);
        if (Trial)
        {
            player.Bag.Armory();
            player.Gun.Restore(WoodlandGun.Magazine);
            player.Rifle.Restore(WoodlandRifle.Magazine);
            player.Rack.Restore(Item.Pistol,WoodlandGun.Magazine);
            player.Rack.Restore(Item.Rifle,WoodlandRifle.Magazine);
            player.Body.transform.position = ClearSpawn(world.Spawn(player.Slot));
            player.Body.enabled = true;
            SendBag(id,player,BagResult.Ok,default);
            return;
        }
        if (sites.TryBedSpawn(player.Owner,point =>
        {
            var active = sites.Get(sites.ActiveBed(player.Owner));
            return active != null ? structures.BedSpawnClear(active.Data) : WoodlandStructures.SpawnClear(point);
        },out var bed))
        {
            player.Body.transform.position = bed;
            player.Body.enabled = true;
            return;
        }
        if (sites.ActiveBed(player.Owner) != 0) Send(net,id,new SiteReply { Result = SiteResult.BedBlocked });
        // This ring is entirely inside the generator's obstacle-free clearing.
        float angle = Random.Range(0f,360f);
        var offset = Quaternion.Euler(0,angle,0)*Vector3.forward*Random.Range(4f,6f);
        var point = new Vector3(offset.x,0,layout.ClearingZ+offset.z);
        foreach (var other in players.Values)
            if (other != player && other.Life.Alive &&
                Vector3.ProjectOnPlane(point-other.Body.transform.position,Vector3.up).sqrMagnitude < 1)
                point = new Vector3(-offset.x,0,layout.ClearingZ-offset.z);
        point.y = world.Ground(point.x,point.z)+.08f;
        player.Body.transform.position = ClearSpawn(point);
        player.Body.enabled = true;
    }

    void SendVitals(ulong id, Player player)
    {
        static byte Percent(double fraction) => (byte)System.Math.Ceiling(fraction*100);
        var life = player.Life;
        var next = new Vitals {
            Health = Percent(life.Health), Food = Percent(life.Food/WoodlandSurvival.FullSeconds),
            Stamina = Percent(life.Stamina)
        };
        var last = player.LastVitals;
        if (next.Health == last.Health && next.Food == last.Food && next.Stamina == last.Stamina) return;
        Send(net,id,next);
        player.LastVitals = next;
    }

    public void Tick()
    {
        if (local && started && players.Count == 0) { Persist(); Application.Quit(); return; }
        if (!net.IsListening) return;
        clock = WoodlandClock.Wrap(clock + Time.fixedDeltaTime);
        if (Time.realtimeSinceStartup - savedAt >= 10) Persist();
        float night = WoodlandClock.NightAmount(clock);
        CollectLights();
        StreamCollision();
        resources.ExpireLoot();
        TickHearths();
        sites.TickPlants(Time.fixedDeltaTime);
        if (!range)
        {
            if (!meadow && !plains) RestockWilds();
            TickDeer();
            TickBoars();
            TickBunnies();
        }
        TickArrows();
        if (range)
        {
            // Only the two POI guards exist on the shooting range, no wild spawns.
            RestockPois(Time.fixedDeltaTime);
            RefreshThreats();
            sounder.Tick(Time.fixedDeltaTime,threats,world.Ground,Blocked,Sees);
            RestockRange();
            TickHazards();
        }
        int ready = 0;
        foreach (var (id,player) in players)
        {
            if (!player.Ready) continue;
            if (player.Life.Alive) Step(id,player);
        }
        GorePlayers();
        foreach (var (id,player) in players)
        {
            if (!player.Ready) continue;
            if (player.Life.Alive)
            {
                TickLootCast(id,player);
                ResolveToolSwing(id,player);
                if (player.Craft.Complete(player.Bag,Time.fixedTimeAsDouble,out var result,out var made))
                    SendBag(id,player,result,made);
            }
            else
            {
                player.ToolSwing.Cancel();
                if (player.Body.enabled) Die(id,player);
            }
            SendVitals(id,player);
            if (sentClock < 0 || Mathf.Abs(clock-sentClock) >= .2f)
                Send(net,id,new Clock { Seconds = clock },NetworkDelivery.UnreliableSequenced);
            ready++;
        }
        if (sentClock < 0 || Mathf.Abs(clock-sentClock) >= .2f) sentClock = clock;
        foreach (var (id,recipient) in players)
        {
            if (!recipient.Ready) continue;
            if (recipient.Chest != 0 && CurrentStation(recipient) == null)
                SendBag(id,recipient,BagResult.TooFar,default);
            resources.Sync(net,id,recipient.Observer,recipient.Body.transform.position,night,Lit,
                range ? null : target => structures.OpenView(Eye(recipient),recipient.Body.transform.position,target+Vector3.up*.28f));
            if (!range || world.Camp != null) SyncDeer(id,recipient,night);
            if (range) SyncHazards(id);
            SyncArrows(id,recipient,night);
            SyncSites(id,recipient);
            foreach (var p in players.Values)
            {
                if (!p.Ready) continue;
                Vector3 pos = p.Body.transform.position;
                // Day range stays 45 m. At night unlit figures need the nearer half, unless the target is lit.
                if (p.Slot != recipient.Slot &&
                    !Watched(recipient,pos+Vector3.up*(p.Input.Crouch != 0 ? .7f : 1.15f),night))
                    continue;
                float swing = WoodlandArms.Firearm(p.Bag.Equipped)
                    ? Mathf.Clamp01(p.Recoil)
                    : WoodlandToolSwing.IsTool(p.Bag.Equipped) ? p.ToolSwing.Remaining(p.Bag.Equipped,Time.fixedTimeAsDouble)
                    : Mathf.Clamp01((float)(p.Bag.NextStrike-Time.fixedTimeAsDouble)/WoodlandMelee.Interval(p.Bag.Equipped));
                bool laser = WoodlandAccessories.LaserActive(p.Bag[p.Bag.Selected],p.Input.Aiming != 0);
                Vector3 laserMark = default;
                bool hasLaserMark = laser && AimedMark(p,out laserMark);
                Send(net,id,new WoodlandWire.Pose {
                    Slot = p.Slot, Position = pos, Aim = p.Look, Pitch = p.LookPitch, Lean = p.Lean,
                    Crouch = p.Input.Crouch, Equipped = p.Bag.Equipped, Accessory = p.Bag[p.Bag.Selected].Accessory,
                    LaserMark = hasLaserMark ? laserMark : Vector3.zero, HasLaserMark = (byte)(hasLaserMark ? 1 : 0),
                    Draw = WoodlandArms.Firearm(p.Bag.Equipped) ? (byte)(p.Input.Aiming != 0 ? 255 : 0) : (byte)Mathf.RoundToInt(p.Draw*255),
                    Nocked = (byte)(p.Nocked ? 1 : 0),
                    Dead = (byte)(p.Life.Alive ? 0 : 1),
                    Loaded = (byte)Mathf.Clamp(LoadedOf(p),0,255), Gore = p.Gore,
                    Reload = p.Slot == recipient.Slot && p.Life.Alive ? ReloadStateOf(p) : default,
                    Swing = (byte)(255*swing)
                },NetworkDelivery.UnreliableSequenced);
            }
            // A synthetic private object with an initial state and subsequent position updates.
            if (smoke && ready == 2 && recipient.Slot == 0 && probeRevision < 12)
            {
                probeRevision++;
                Send(net,id,new Probe { Revision = probeRevision, Position = new Vector3(probeRevision,2,3) });
            }
        }
    }

    static bool Solid(Collider hit) => hit is not (TerrainCollider or CharacterController);

    bool Blocked(Vector3 from, Vector3 to)
    {
        var start = from+Vector3.up*.55f;
        var delta = to-from;
        delta.y = 0;
        float span = delta.magnitude;
        if (span < .001f) return false;
        foreach (var hit in Physics.SphereCastAll(start,.28f,delta/span,span,~0,QueryTriggerInteraction.Ignore))
            if (Solid(hit.collider)) return true;
        return false;
    }

    bool ArrowBlocked(Vector3 from, Vector3 to)
    {
        var delta = to-from;
        float span = delta.magnitude;
        if (span < .001f) return false;
        foreach (var hit in Physics.RaycastAll(from,delta/span,span,~0,QueryTriggerInteraction.Ignore))
            if (hit.collider is not CharacterController) return true;
        return false;
    }

    bool Sees(Vector3 deer, Vector3 player) => SeesAt(deer,player,.9f);

    bool SeesBunny(Vector3 bunny, Vector3 player) => SeesAt(bunny,player,.32f);

    bool SeesAt(Vector3 animal, Vector3 player, float eye)
    {
        var start = animal+Vector3.up*eye;
        var delta = player+Vector3.up*1.2f-start;
        float span = delta.magnitude;
        if (span < .05f) return true;
        foreach (var hit in Physics.RaycastAll(start,delta/span,span,~0,QueryTriggerInteraction.Ignore))
            if (hit.collider is not CharacterController) return false;
        return true;
    }

    static Vector3 Eye(Player player) =>
        WoodlandSight.Eye(player.Body.transform.position,player.Look,player.Lean,player.Input.Crouch != 0);

    bool Watched(Player viewer, Vector3 target, float night)
    {
        var feet = viewer.Body.transform.position;
        bool lit = Lit(target);
        if (!WoodlandSight.Seen(feet,target,WoodlandSight.PlayerDayRange,night,lit)) return false;
        return structures.OpenView(Eye(viewer),feet,target);
    }

    void DrawBow(Player player, bool sprint, float dt)
    {
        bool bow = player.Bag.Equipped == Item.Bow && player.Bag.Count(Item.Arrow) > 0;
        if (!bow)
        {
            player.Nocked = false;
            player.Draw = 0;
            return;
        }
        if (!player.Nocked && Time.fixedTimeAsDouble >= player.NockAt) player.Nocked = true;
        float want = player.Nocked && player.Input.Aiming != 0 && !sprint ? 1 : 0;
        player.Draw = Mathf.MoveTowards(player.Draw,want,dt/WoodlandBow.DrawTime);
    }

    BagResult Release(Player player, Vector3 pos)
    {
        if (WoodlandArms.Firearm(player.Bag.Equipped)) return FireHeld(player);
        if (WoodlandArms.Thrown(player.Bag.Equipped)) return ThrowHeld(player);
        if (WoodlandArms.Mine(player.Bag.Equipped)) return PlaceHeld(player);
        if (!player.Nocked || player.Draw < WoodlandBow.MinDraw) return BagResult.Missing;
        var lean = WoodlandSight.LeanShift(player.Look,player.Lean);
        bool aimed = AimedMark(player,out var mark);
        var result = volley.Fire(player.Bag,player.Slot,pos,player.Look,player.LookPitch,lean,
            player.Input.Crouch != 0,player.Life.Sprinting,Time.fixedTimeAsDouble,player.Draw,
            mark,aimed,out _);
        if (result != BagResult.Ok) return result;
        player.Nocked = false;
        player.Draw = 0;
        player.NockAt = Time.fixedTimeAsDouble+WoodlandBow.NockDelay;
        return result;
    }

    bool AimedMark(Player player, out Vector3 mark)
    {
        mark = player.Input.Mark;
        if (player.Input.Aimed == 0) return false;
        var feet = player.Body.transform.position;
        var delta = mark-feet;
        return WoodlandSight.FarMark(feet,mark) && delta.sqrMagnitude <= 220f*220f;
    }

    Vector3 ShotMuzzle(Player player, bool crouch)
    {
        var feet = player.Body.transform.position;
        if (!AimedMark(player,out var mark))
            return WoodlandGun.Muzzle(feet,player.Look,player.LookPitch,player.Lean,crouch);
        var eye = WoodlandSight.Eye(feet,player.Look,player.Lean,crouch);
        var dir = WoodlandGun.Toward(eye,mark,player.Look,player.LookPitch);
        return eye+dir*.42f;
    }

    Vector3 BarrelMuzzle(Player player, bool crouch, bool pistol) =>
        WoodlandGun.BarrelMuzzle(player.Body.transform.position,player.Look,player.LookPitch,player.Lean,crouch,pistol);

    Vector3 ShotDir(Player player, Vector3 from) =>
        AimedMark(player,out var mark)
            ? WoodlandGun.Toward(from,mark,player.Look,player.LookPitch)
            : WoodlandGun.AimDir(player.Look,player.LookPitch);

    Vector3 BarrelDir(Player player) => WoodlandGun.AimDir(player.Look,player.LookPitch);

    int LoadedOf(Player player)
    {
        var held = player.Bag.Equipped;
        if (held == Item.Pistol) return range ? player.Rack.Loaded(held) : player.Gun.Loaded;
        if (held == Item.Rifle) return range ? player.Rack.Loaded(held) : player.Rifle.Loaded;
        return player.Rack.Loaded(held);
    }

    double NextShotOf(Player player)
    {
        var held = player.Bag.Equipped;
        if (!range && held == Item.Pistol) return player.Gun.NextShot;
        if (!range && held == Item.Rifle) return player.Rifle.NextShot;
        return player.Rack.NextShot;
    }

    WoodlandReloadState ReloadStateOf(Player player)
    {
        var held = player.Bag.Equipped;
        double now = Time.fixedTimeAsDouble;
        if (!range && held == Item.Pistol) return new WoodlandReloadState(now,player.Gun.ReloadUntil,WoodlandGun.ReloadSeconds);
        if (!range && held == Item.Rifle) return new WoodlandReloadState(now,player.Rifle.ReloadUntil,WoodlandRifle.ReloadSeconds);
        return player.Rack.ReloadState(held,now);
    }

    BagResult ReloadHeld(Player player)
    {
        double now = Time.fixedTimeAsDouble;
        var held = player.Bag.Equipped;
        if (held == Item.C4) return DetonateOwned(player);
        if (WoodlandArms.MagItem(held)) return player.Rack.Reload(player.Bag,now);
        if (!range && held == Item.Rifle) return player.Rifle.Reload(player.Bag,now);
        if (!range && held == Item.Pistol) return player.Gun.Reload(player.Bag,now);
        var result = player.Rack.Reload(player.Bag,now);
        if (held == Item.Pistol) player.Gun.Restore(player.Rack.Loaded(held));
        if (held == Item.Rifle) player.Rifle.Restore(player.Rack.Loaded(held));
        return result;
    }

    BagResult FireHeld(Player player)
    {
        if (!range && player.Bag.Equipped == Item.Pistol) return FireGun(player);
        if (!range && player.Bag.Equipped == Item.Rifle) return FireRifle(player);
        if (!WoodlandArms.Try(player.Bag.Equipped,out var spec) || !spec.Firearm) return BagResult.Missing;
        double now = Time.fixedTimeAsDouble;
        int loaded = player.Rack.Loaded(spec.Weapon);
        var result = player.Rack.Fire(player.Bag,player.Life.Sprinting,now);
        if (result != BagResult.Ok) return result;
        if (player.Rack.Loaded(spec.Weapon) >= loaded) return result;
        if (spec.Weapon == Item.Pistol) player.Gun.Restore(player.Rack.Loaded(spec.Weapon));
        if (spec.Weapon == Item.Rifle) player.Rifle.Restore(player.Rack.Loaded(spec.Weapon));
        bool crouch = player.Input.Crouch != 0;
        var from = BarrelMuzzle(player,crouch,spec.Fx == ShotFx.Pistol);
        var aim = BarrelDir(player);
        bool aiming = player.Input.Aiming != 0;
        int pellets = Mathf.Max(1,spec.Pellets);
        byte kind = WoodlandArms.Flight(spec);
        bool rocket = spec.Fx == ShotFx.Rocket;
        for (int i=0; i<pellets; i++)
        {
            var dir = WoodlandArms.Spread(aim,spec.Spread,aiming,player.Bag[player.Bag.Selected]);
            volley.Launch(player.Slot,from,dir,spec.Speed,spec.Damage,rocket ? 2.4f : spec.Gravity,spec.Life,
                kind,spec.Blast,rocket,false,false,false);
        }
        Kick(player,spec);
        Scare(from,spec.Fx is ShotFx.Bolt or ShotFx.Mg ? WoodlandRifle.ScareRange : WoodlandGun.ScareRange,
            spec.Fx is ShotFx.Bolt or ShotFx.Mg ? WoodlandRifle.BoarHear : WoodlandGun.BoarHear);
        var shot = new ShotState {
            Id = nextShot++, From = from, To = from+aim*(spec.Fx == ShotFx.Pistol ? 1.15f : 1.55f),
            Shooter = (byte)(player.Slot+1), Kind = (byte)spec.Fx, Mode = (byte)spec.Mode
        };
        foreach (var (id,other) in players)
            if (other.Ready) Send(net,id,shot);
        return BagResult.Ok;
    }

    static void Kick(Player player, ArmSpec spec)
    {
        player.Recoil = 1;
        player.RecoilTime = WoodlandArms.Recover(spec);
    }

    BagResult FireGun(Player player)
    {
        double now = Time.fixedTimeAsDouble;
        int loaded = player.Gun.Loaded;
        var result = player.Gun.Fire(player.Bag,player.Life.Sprinting,now);
        if (result != BagResult.Ok) return result;
        if (player.Gun.Loaded >= loaded) return result;
        bool crouch = player.Input.Crouch != 0;
        var from = BarrelMuzzle(player,crouch,true);
        var aim = BarrelDir(player);
        var dir = WoodlandArms.Try(Item.Pistol,out var pistolSpec)
            ? WoodlandArms.Spread(aim,pistolSpec.Spread,player.Input.Aiming != 0,player.Bag[player.Bag.Selected]) : aim;
        volley.Launch(player.Slot,from,dir);
        if (WoodlandArms.Try(Item.Pistol,out var pistol)) Kick(player,pistol);
        Scare(from,WoodlandGun.ScareRange,WoodlandGun.BoarHear);
        var shot = new ShotState { Id = nextShot++, From = from, To = from+dir*1.15f, Shooter = (byte)(player.Slot+1), Kind = 0, Mode = (byte)FireMode.Semi };
        foreach (var (id,other) in players)
            if (other.Ready) Send(net,id,shot);
        return BagResult.Ok;
    }

    BagResult FireRifle(Player player)
    {
        double now = Time.fixedTimeAsDouble;
        int loaded = player.Rifle.Loaded;
        var result = player.Rifle.Fire(player.Bag,player.Life.Sprinting,now);
        if (result != BagResult.Ok) return result;
        if (player.Rifle.Loaded >= loaded) return result;
        bool crouch = player.Input.Crouch != 0;
        var from = BarrelMuzzle(player,crouch,false);
        var aim = BarrelDir(player);
        var dir = WoodlandArms.Try(Item.Rifle,out var rifleSpec)
            ? WoodlandArms.Spread(aim,rifleSpec.Spread,player.Input.Aiming != 0,player.Bag[player.Bag.Selected]) : aim;
        volley.Launch(player.Slot,from,dir,WoodlandRifle.Speed,WoodlandRifle.Damage,WoodlandRifle.Gravity,WoodlandRifle.Life,true);
        if (WoodlandArms.Try(Item.Rifle,out var rifle)) Kick(player,rifle);
        Scare(from,WoodlandRifle.ScareRange,WoodlandRifle.BoarHear);
        var shot = new ShotState { Id = nextShot++, From = from, To = from+dir*1.6f, Shooter = (byte)(player.Slot+1), Kind = 1, Mode = (byte)FireMode.Bolt };
        foreach (var (id,other) in players)
            if (other.Ready) Send(net,id,shot);
        return BagResult.Ok;
    }

    BagResult ThrowHeld(Player player)
    {
        if (!range || !WoodlandArms.Try(player.Bag.Equipped,out var spec)) return BagResult.Missing;
        if (player.Life.Sprinting) return BagResult.Busy;
        double now = Time.fixedTimeAsDouble;
        if (now < player.Rack.NextShot) return BagResult.Busy;
        if (player.Bag.Consume(spec.Weapon,1) != BagResult.Ok) return BagResult.Missing;
        player.Rack.NextShot = now+spec.Interval;
        bool crouch = player.Input.Crouch != 0;
        var from = ShotMuzzle(player,crouch);
        var dir = ShotDir(player,from);
        bool charge = spec.Kind == ArmKind.Charge;
        volley.Launch(player.Slot,from,dir,spec.Speed,spec.Damage,spec.Gravity,spec.Life,
            WoodlandArms.Flight(spec),spec.Blast,charge,spec.Weapon == Item.SmokeGrenade,
            spec.Weapon == Item.StunGrenade,spec.Weapon == Item.Molotov);
        var shot = new ShotState { Id = nextShot++, From = from, To = from+dir*.8f, Shooter = (byte)(player.Slot+1), Kind = (byte)ShotFx.Throw, Mode = (byte)FireMode.Semi };
        foreach (var (id,other) in players)
            if (other.Ready) Send(net,id,shot);
        return BagResult.Ok;
    }

    BagResult PlaceHeld(Player player)
    {
        if (!range || !WoodlandArms.Try(player.Bag.Equipped,out var spec)) return BagResult.Missing;
        if (player.Bag.Consume(spec.Weapon,1) != BagResult.Ok) return BagResult.Missing;
        var point = player.Body.transform.position+Quaternion.Euler(0,player.Look,0)*Vector3.forward*1.1f;
        point.y = world.Ground(point.x,point.z)+.04f;
        hazards.Add((nextHazard++,point,spec.Weapon,player.Slot,Time.fixedTime+(spec.Weapon == Item.C4 ? 0 : .8f)));
        return BagResult.Ok;
    }

    BagResult DetonateOwned(Player player)
    {
        bool any = false;
        for (int i=hazards.Count-1; i>=0; i--)
        {
            var hazard = hazards[i];
            if (hazard.Kind != Item.C4 || hazard.Owner != player.Slot) continue;
            Burst(hazard.Point,WoodlandArms.Try(Item.C4,out var spec) ? spec.Blast : 5f,1f,player.Slot,false,false,true);
            ClearHazard(hazard.Id);
            hazards.RemoveAt(i);
            any = true;
        }
        return any ? BagResult.Ok : BagResult.Missing;
    }

    bool WoundPlayer(int owner, Vector3 from, Vector3 to, float damage)
    {
        foreach (var other in players.Values)
        {
            if (!other.Ready || !other.Life.Alive || other.Slot == owner) continue;
            float height = other.Input.Crouch != 0 ? WoodlandBow.PlayerCrouch : WoodlandBow.PlayerHeight;
            if (!WoodlandVolley.Hits(from,to,other.Body.transform.position,WoodlandBow.PlayerRadius,height)) continue;
            other.Life.Hurt(damage);
            return true;
        }
        return false;
    }

    void Scare(Vector3 point) => Scare(point,WoodlandGun.ScareRange,WoodlandGun.BoarHear);

    void Scare(Vector3 point, float scareRange, float boarHear)
    {
        foreach (var deer in herd.Deer.Values)
        {
            if (deer.Dead || deer.Gone) continue;
            if ((deer.Position-point).sqrMagnitude > scareRange*scareRange) continue;
            deer.FleeLeft = WoodlandDeer.FleeSeconds;
            deer.RestLeft = 0;
        }
        foreach (var boar in sounder.Boars.Values)
        {
            if (boar.Dead || boar.Gone) continue;
            if ((boar.Position-point).sqrMagnitude > boarHear*boarHear) continue;
            boar.AggroLeft = WoodlandBoar.AggroSeconds;
        }
        foreach (var bunny in warren.Bunnies.Values)
        {
            if (bunny.Dead || bunny.Gone) continue;
            if ((bunny.Position-point).sqrMagnitude > scareRange*scareRange) continue;
            bunny.Scare();
        }
    }

    void ResolveToolSwing(ulong id,Player player)
    {
        if (!player.ToolSwing.TakeImpact(player.Bag.Equipped,Time.fixedTimeAsDouble)) return;
        var result = StrikeWorld(player,out var received,out var extra);
        player.Bag.CompleteToolSwing(player.ToolSwing.End);
        if (result != BagResult.Busy) SendBag(id,player,result,received,extra);
    }

    BagResult StrikeWorld(Player player, out ItemStack received, out ItemStack extra)
    {
        received = default;
        extra = default;
        if (player.Bag.Equipped == Item.Bow || WoodlandArms.Firearm(player.Bag.Equipped) ||
            WoodlandArms.Thrown(player.Bag.Equipped) || WoodlandArms.Mine(player.Bag.Equipped))
            return BagResult.Missing;
        var pos = player.Body.transform.position;
        float reach = WoodlandMelee.Hold(player.Bag.Equipped);
        Physics.SyncTransforms();
        hits.Sync(herd,sounder,People(),warren);
        double now = Time.fixedTimeAsDouble;
        var selfBody = hits.PlayerBody(player.Slot);
        // Harvest and animals keep the swing even when another player stands nearby.
        hits.SetPlayerHits(false);
        Physics.SyncTransforms();
        bool worldHit = WoodlandSwing.Cast(pos,player.Look,reach,out var collider,selfBody);
        hits.SetPlayerHits(true);
        Physics.SyncTransforms();
        if (worldHit)
        {
            if (world.TryObstacle(collider,out int node))
            {
                hits.SetPlayerHits(false);
                return resources.Harvest(node,player.Bag,pos,out received,out extra);
            }
            if (hits.TryAnimal(collider,out int animal))
            {
                var deer = herd.Get(animal);
                if (deer != null)
                {
                    hits.SetPlayerHits(false);
                    return deer.Dead ? herd.Carve(player.Bag,animal,now,out received)
                        : herd.Wound(player.Bag,animal,player.Life.Sprinting,now);
                }
                var boar = sounder.Get(animal);
                if (boar != null)
                {
                    hits.SetPlayerHits(false);
                    return boar.Dead ? sounder.Carve(player.Bag,animal,now,out received)
                        : sounder.Wound(player.Bag,animal,player.Life.Sprinting,now);
                }
                var bunny = warren.Get(animal);
                if (bunny != null)
                {
                    hits.SetPlayerHits(false);
                    return bunny.Dead ? warren.Carve(player.Bag,animal,now,out received)
                        : warren.Wound(player.Bag,animal,player.Life.Sprinting,now);
                }
            }
        }
        if (WoodlandSwing.Cast(pos,player.Look,reach,out collider,selfBody) &&
            hits.TryPlayer(collider,out int slot) && slot != player.Slot)
        {
            foreach (var other in players.Values)
            {
                if (other.Slot != slot || !other.Life.Alive) continue;
                var swing = player.Bag.Swing(now);
                if (swing != BagResult.Ok) return swing;
                other.Life.Hurt(WoodlandMelee.Damage(player.Bag.Equipped));
                hits.SetPlayerHits(false);
                return BagResult.Ok;
            }
        }
        hits.SetPlayerHits(false);
        if (range && world.Yard != null)
        {
            var swing = player.Bag.Swing(now);
            if (swing != BagResult.Ok) return swing;
            world.Yard.Targets.Strike(pos,player.Look,reach);
            return BagResult.Ok;
        }
        return player.Bag.Swing(now);
    }

    List<(int slot, Vector3 feet, bool dead, bool crouch)> People()
    {
        bodies.Clear();
        foreach (var player in players.Values)
            if (player.Ready)
                bodies.Add((player.Slot,player.Body.transform.position,!player.Life.Alive,player.Input.Crouch != 0));
        return bodies;
    }

    bool Occupied(Vector3 point)
    {
        foreach (var hit in Physics.OverlapCapsule(point+Vector3.up*.55f,point+Vector3.up*1.15f,.28f,~0,QueryTriggerInteraction.Ignore))
            if (Solid(hit)) return true;
        return false;
    }

    void StreamCollision()
    {
        foreach (var player in players.Values)
        {
            var feet = player.Body.transform.position;
            world.Include(feet);
            if (!player.Life.Alive && sites.Get(sites.ActiveBed(player.Owner)) is { } bed)
                world.Include(bed.Data.Point);
            if (!player.Ready) continue;
            // Keep trunks loaded where deer can spawn or flee around each ready player.
            for (int z=-2; z<=2; z++)
            for (int x=-2; x<=2; x++)
                world.Include(feet+new Vector3(x*WoodlandWorld.Cell,0,z*WoodlandWorld.Cell));
        }
        foreach (var deer in herd.Deer.Values)
            if (!deer.Gone) world.Include(deer.Position);
        foreach (var boar in sounder.Boars.Values)
            if (!boar.Gone) world.Include(boar.Position);
        foreach (var bunny in warren.Bunnies.Values)
            if (!bunny.Gone) world.Include(bunny.Position);
        foreach (var arrow in volley.Flying.Values)
            world.Include(arrow.Position);
        world.Refresh();
        hits.Sync(herd,sounder,People(),warren);
        Physics.SyncTransforms();
    }

    void TickArrows()
    {
        volley.Tick(Time.fixedDeltaTime,world.Ground,ArrowBlocked,herd,sounder,WoundPlayer,warren,
            range && world.Yard != null ? world.Yard.Targets.Hit : null,Explode);
        if (range && world.Yard != null)
        {
            world.Yard.Targets.Tick(Time.fixedTime);
            foreach (var mark in world.Yard.Targets.All)
            {
                world.Yard.Apply(mark);
                foreach (var (id,player) in players)
                    if (player.Ready) Send(net,id,new TargetState {
                        Id = mark.Id, Hits = mark.Hits, Down = (byte)(mark.Down ? 1 : 0), Dummy = (byte)(mark.Dummy ? 1 : 0)
                    });
            }
        }
    }

    void Explode(WoodlandArrow arrow)
    {
        Burst(arrow.Position,arrow.Blast > 0 ? arrow.Blast : 3.2f,arrow.Damage,arrow.Owner,arrow.Smoke,arrow.Stun,arrow.Fire || arrow.Explosive);
    }

    void Burst(Vector3 point, float radius, float damage, int owner, bool smoke, bool stun, bool hurt)
    {
        if (range && world.Yard != null && !smoke) world.Yard.Targets.Splash(point,radius);
        if (hurt && !smoke)
        {
            foreach (var other in players.Values)
            {
                if (!other.Ready || !other.Life.Alive) continue;
                if ((other.Body.transform.position-point).sqrMagnitude > radius*radius) continue;
                other.Life.Hurt(stun ? .08f : damage);
            }
        }
        var blast = new BlastState { Id = nextBlast++, Point = point, Kind = (byte)(smoke ? 1 : stun ? 2 : 0) };
        foreach (var (id,player) in players)
            if (player.Ready) Send(net,id,blast);
        Scare(point,radius+8,radius+6);
    }

    void PlantRangeArms()
    {
        if (world.Yard == null) return;
        racks.Clear();
        for (int i=0; i<world.Yard.Slots.Count; i++)
        {
            var slot = world.Yard.Slots[i];
            int node = resources.Place(slot.Point,new ItemStack(slot.Kind,slot.Count));
            racks.Add((i,node,0));
        }
    }

    void RestockRange()
    {
        if (world.Yard == null) return;
        float now = Time.fixedTime;
        for (int i=0; i<racks.Count; i++)
        {
            var rack = racks[i];
            if (resources.Present(rack.Node)) continue;
            if (rack.Ready <= 0) { racks[i] = (rack.Slot,rack.Node,now+3.4f); continue; }
            if (now < rack.Ready) continue;
            var slot = world.Yard.Slots[rack.Slot];
            int node = resources.Place(slot.Point,new ItemStack(slot.Kind,slot.Count));
            racks[i] = (rack.Slot,node,0);
        }
    }

    void TickHazards()
    {
        float now = Time.fixedTime;
        for (int i=hazards.Count-1; i>=0; i--)
        {
            var hazard = hazards[i];
            if (hazard.Kind == Item.C4 || now < hazard.Armed) continue;
            bool trip = false;
            foreach (var player in players.Values)
            {
                if (!player.Ready || !player.Life.Alive) continue;
                float reach = hazard.Kind == Item.AntiTankMine ? 1.6f : 1.15f;
                if ((player.Body.transform.position-hazard.Point).sqrMagnitude <= reach*reach) trip = true;
            }
            if (!trip) continue;
            float blast = WoodlandArms.Try(hazard.Kind,out var spec) ? spec.Blast : 3f;
            float damage = spec.Damage > 0 ? spec.Damage : .7f;
            Burst(hazard.Point,blast,damage,hazard.Owner,false,false,true);
            ClearHazard(hazard.Id);
            hazards.RemoveAt(i);
        }
    }

    void ClearHazard(int id)
    {
        foreach (var (client,player) in players)
            if (player.Ready) Send(net,client,new HazardState { Id = id, Gone = 1 });
    }

    void SyncHazards(ulong id)
    {
        foreach (var hazard in hazards)
            Send(net,id,new HazardState { Id = hazard.Id, Point = hazard.Point, Kind = hazard.Kind });
    }

    void RestockWilds()
    {
        float dt = Time.fixedDeltaTime;
        herd.Restock(dt,sites.Claimed);
        sounder.Restock(dt,sites.Claimed);
        warren.Restock(dt,sites.Claimed);
        RestockPois(dt);
        foreach (var change in resources.Restock(dt))
        {
            foreach (var (id,player) in players)
            {
                if (!player.Ready) continue;
                player.Observer.Cleared.Remove(change.Id);
                Send(net,id,new RestoredObstacle { Id = change.Id, Cell = change.Cell });
            }
        }
    }

    SavedPoi PoiForSite(int id)
    {
        foreach (var poi in pois) if (poi.LootSites != null && System.Array.IndexOf(poi.LootSites,id) >= 0) return poi;
        return null;
    }

    static void StartPoiCycle(SavedPoi poi) => poi.Begin();

    void InitialisePois(WoodlandSave save)
    {
        if (world.Hut == null || world.Camp == null) return;
        if (save?.Pois != null)
            foreach(var poi in save.Pois)
                if (poi != null && (poi.Id == WoodlandPoi.HutId || poi.Id == WoodlandPoi.CampId)) pois.Add(poi);
        var hut = pois.Find(p => p.Id == WoodlandPoi.HutId);
        var chest = sites.EnsureHutChest(world.Hut.LootSlot(0),out bool created);
        if (created)
        {
            chest.Chest.Load(WoodlandPoi.FillLoot(0,poiRandom));
            structures.Build(chest.Data);
        }
        if (hut == null)
        {
            hut = new SavedPoi { Id=WoodlandPoi.HutId, Left=created ? -1 : WoodlandPoi.RespawnSeconds(0) };
            pois.Add(hut);
        }
        hut.LootSites=new[]{chest.Data.Id}; hut.Guards=System.Array.Empty<int>();
        var camp=pois.Find(p => p.Id == WoodlandPoi.CampId);
        if (camp == null)
        {
            camp=new SavedPoi { Id=WoodlandPoi.CampId, Tier=1 }; pois.Add(camp);
            PopulateCamp(camp);
        }
        else
        {
            camp.Tier=1;
            camp.LootSites ??= System.Array.Empty<int>();
            camp.Guards ??= System.Array.Empty<int>();
            foreach(int id in camp.Guards) sounder.RestoreGuard(id,world.Camp.Position);
            if(camp.LootSites.Length==0 || camp.Guards.Length!=2) StartPoiCycle(camp);
        }
        Physics.SyncTransforms();
    }

    void PopulateCamp(SavedPoi poi)
    {
        int count=WoodlandPoi.RollCrates(poi.Tier,poiRandom);
        var order=new[]{0,1,2};
        for(int i=order.Length-1;i>0;i--) { int j=poiRandom.Next(i+1); (order[i],order[j])=(order[j],order[i]); }
        poi.LootSites=new int[count];
        for(int i=0;i<count;i++)
        {
            var wreck=sites.PlantWreck(world.Camp.LootSlot(order[i]),(byte)poiRandom.Next(8),WoodlandPoi.FillLoot(poi.Tier,poiRandom));
            poi.LootSites[i]=wreck.Data.Id; structures.Build(wreck.Data);
        }
        poi.Guards=new int[2];
        for(int i=0;i<2;i++) poi.Guards[i]=sounder.PlantGuard(world.Camp.GuardSlot(i),i==0?45:315,world.Camp.Position);
        poi.Left=-1;
    }

    void RestockPois(float dt)
    {
        foreach(var poi in pois)
        {
            if (poi.Guards != null)
                foreach(int guard in poi.Guards)
                    if (!sounder.Boars.TryGetValue(guard,out var boar) || boar.Dead) { StartPoiCycle(poi); break; }
            if (poi.NoRespawn || poi.Left < 0) continue;
            if (poi.Left > dt) { poi.Advance(dt,false); continue; }
            var centre=poi.Id==WoodlandPoi.HutId ? world.Hut.Position : world.Camp.Position;
            bool blocked=sites.Claimed(centre);
            foreach(int id in poi.LootSites)
                if (sites.Get(id) is { } site && sites.Claimed(site.Data.Point)) { blocked=true; break; }
            // Do not reroll loot behind an open inventory or materialize guards nearby.
            foreach(var player in players.Values)
                if (player.Ready && ((player.Life.Alive && (player.Body.transform.position-centre).sqrMagnitude < 30*30) ||
                    System.Array.IndexOf(poi.LootSites,player.Chest)>=0)) { blocked=true; break; }
            if (poi.Id==WoodlandPoi.CampId)
            {
                for(int i=0;i<WoodlandPoi.MaxCrates(1);i++) if(sites.Claimed(world.Camp.LootSlot(i))) blocked=true;
                for(int i=0;i<2;i++) if(sites.Claimed(world.Camp.GuardSlot(i))) blocked=true;
            }
            if (!poi.Advance(dt,blocked)) continue;
            if (poi.Id==WoodlandPoi.HutId)
            {
                var chest=sites.Get(poi.LootSites[0]);
                if (chest != null) chest.Chest.Load(WoodlandPoi.FillLoot(0,poiRandom));
                poi.Left=-1;
            }
            else
            {
                foreach(int id in poi.LootSites) sites.RemoveWreck(id);
                foreach(int id in poi.Guards) sounder.Boars.Remove(id);
                PopulateCamp(poi);
            }
            Physics.SyncTransforms();
        }
    }

    void RefreshThreats()
    {
        threats.Clear();
        foreach (var player in players.Values)
        {
            if (!player.Ready) continue;
            if (player.Life.Alive)
                threats.Add((player.Body.transform.position,player.Input.Crouch != 0));
        }
    }

    void TickDeer()
    {
        RefreshThreats();
        int before = herd.Deer.Count;
        if (!meadow && !plains)
            foreach (var player in players.Values)
                if (player.Ready) herd.Reveal(player.Body.transform.position,world.Ground,Occupied,sites.Claimed);
        if (herd.Deer.Count != before) StreamCollision();
        herd.Tick(Time.fixedDeltaTime,threats,world.Ground,Blocked,Sees);
    }

    void TickBoars()
    {
        int before = sounder.Boars.Count;
        if (!meadow && !plains)
            foreach (var player in players.Values)
                if (player.Ready) sounder.Reveal(player.Body.transform.position,world.Ground,
                    p => world.PoiReserved(p.x,p.z,10) || Occupied(p),sites.Claimed);
        if (sounder.Boars.Count != before) StreamCollision();
        sounder.Tick(Time.fixedDeltaTime,threats,world.Ground,Blocked,Sees);
    }

    void TickBunnies()
    {
        int before = warren.Bunnies.Count;
        if (!meadow && !plains)
            foreach (var player in players.Values)
                if (player.Ready) warren.Reveal(player.Body.transform.position,world.Ground,Occupied,sites.Claimed);
        if (warren.Bunnies.Count != before) StreamCollision();
        warren.Tick(Time.fixedDeltaTime,threats,world.Ground,Blocked,SeesBunny);
    }

    void GorePlayers()
    {
        double now = Time.fixedTimeAsDouble;
        foreach (var player in players.Values)
        {
            if (!player.Ready || !player.Life.Alive || now < player.NextGore) continue;
            var feet = player.Body.transform.position;
            foreach (var boar in sounder.Boars.Values)
            {
                if (!boar.InGore(feet)) continue;
                if (!player.Life.Hurt(WoodlandBoar.Gore)) continue;
                player.NextGore = now+WoodlandBoar.GoreInterval;
                break;
            }
        }
    }

    void Die(ulong id, Player player)
    {
        player.Body.enabled = false;
        player.FastForward = false;
        player.Input = default;
        player.Lean = 0;
        player.Draw = 0;
        player.Nocked = false;
        player.Gore = 1;
        player.Craft.Cancel();
        CloseChest(player);
        if (!Trial) resources.LeaveLoot(player.Body.transform.position,player.Observer,player.Bag);
        SendBag(id,player,BagResult.Ok,default);
    }

    void SyncDeer(ulong id, Player player, float night)
    {
        var known = seenDeer[id];
        var visible = new HashSet<int>();
        foreach (var deer in herd.Deer.Values)
        {
            if (deer.Gone) continue;
            if (!Watched(player,deer.Position+Vector3.up*.7f,night)) continue;
            visible.Add(deer.Id);
            Send(net,id,new DeerState {
                Id = deer.Id, Position = deer.Position, Yaw = deer.Yaw,
                Health = (byte)Mathf.CeilToInt(deer.Health*100),
                Fleeing = (byte)(!deer.Dead && deer.FleeLeft > 0 ? 1 : 0)
            },NetworkDelivery.UnreliableSequenced);
        }
        foreach (var boar in sounder.Boars.Values)
        {
            if (boar.Gone) continue;
            if (!Watched(player,boar.Position+Vector3.up*.65f,night)) continue;
            visible.Add(boar.Id);
            Send(net,id,new DeerState {
                Id = boar.Id, Position = boar.Position, Yaw = boar.Yaw,
                Health = (byte)Mathf.CeilToInt(boar.Health*100),
                Kind = WoodlandBoar.Kind,
                Fleeing = (byte)(!boar.Dead && boar.Aggroed ? 1 : 0),
                Charging = (byte)(boar.Dead ? 0 : boar.Winding ? 1 : boar.Charging ? 2 : 0)
            },NetworkDelivery.UnreliableSequenced);
        }
        foreach (var bunny in warren.Bunnies.Values)
        {
            if (bunny.Gone) continue;
            if (!Watched(player,bunny.Position+Vector3.up*.28f,night)) continue;
            visible.Add(bunny.Id);
            Send(net,id,new DeerState {
                Id = bunny.Id, Position = bunny.Position, Yaw = bunny.Yaw,
                Health = (byte)Mathf.CeilToInt(bunny.Health*100),
                Kind = WoodlandBunny.Kind,
                Fleeing = (byte)(!bunny.Dead && bunny.Fleeing ? (bunny.Sprinting ? 1 : 2) : 0)
            },NetworkDelivery.UnreliableSequenced);
        }
        foreach (int gone in known)
            if (!visible.Contains(gone))
                Send(net,id,new DeerState { Id = gone, Gone = 1 });
        known.Clear();
        foreach (int animal in visible) known.Add(animal);
    }

    void SyncArrows(ulong id, Player player, float night)
    {
        if (!seenArrows.TryGetValue(id,out var known))
            seenArrows[id] = known = new HashSet<int>();
        var visible = new HashSet<int>();
        foreach (var arrow in volley.Flying.Values)
        {
            if (!Watched(player,arrow.Position,night)) continue;
            visible.Add(arrow.Id);
            float yaw = Mathf.Atan2(arrow.Velocity.x,arrow.Velocity.z)*Mathf.Rad2Deg;
            float horiz = new Vector2(arrow.Velocity.x,arrow.Velocity.z).magnitude;
            float pitch = -Mathf.Atan2(arrow.Velocity.y,Mathf.Max(.01f,horiz))*Mathf.Rad2Deg;
            Send(net,id,new ArrowState {
                Id = arrow.Id, Position = arrow.Position, Yaw = yaw, Pitch = pitch,
                Kind = ShotKind(arrow)
            },NetworkDelivery.UnreliableSequenced);
        }
        foreach (int gone in known)
            if (!visible.Contains(gone))
            {
                if (volley.Spent.TryGetValue(gone,out var spent))
                    Send(net,id,new ArrowState {
                        Id = gone, Position = spent.Position, Gone = 1,
                        Kind = ShotKind(spent),
                        Hit = (byte)(spent.Flesh ? 1 : 0), Impact = 1
                    });
                else Send(net,id,new ArrowState { Id = gone, Gone = 1 });
            }
        known.Clear();
        foreach (int shot in visible) known.Add(shot);
    }

    static byte ShotKind(WoodlandArrow arrow) =>
        arrow.Kind != 0 ? arrow.Kind : arrow.Bullet ? (byte)(arrow.Rifle ? 2 : 1) : (byte)0;

    void TickHearths()
    {
        float dt = Time.fixedDeltaTime;
        foreach (var site in sites.All)
        {
            if (site.Hearth == null) continue;
            bool lit = site.Hearth.Lit;
            bool cooked = site.Hearth.Tick(dt);
            byte open = (byte)(site.Hearth.Lit ? 1 : 0);
            if (cooked || lit != site.Hearth.Lit || site.Data.Open != open)
            {
                site.Data.Open = open;
                site.Revision++;
            }
            foreach (var (id,player) in players)
                if (player.Ready && player.Chest == site.Data.Id)
                    SendBag(id,player,BagResult.Ok,default);
        }
        foreach (var site in sites.All)
        {
            if (site.Furnace == null) continue;
            bool lit = site.Furnace.Lit;
            bool charred = site.Furnace.Tick(dt);
            byte open = (byte)(site.Furnace.Lit ? 1 : 0);
            if (charred || lit != site.Furnace.Lit || site.Data.Open != open)
            {
                site.Data.Open = open;
                site.Revision++;
            }
            foreach (var (id,player) in players)
                if (player.Ready && player.Chest == site.Data.Id)
                    SendBag(id,player,BagResult.Ok,default);
        }
    }

    void Step(ulong id, Player p)
    {
        float dt = Time.fixedDeltaTime;
        if (Time.realtimeSinceStartup - p.LastInput > .25f)
            p.Input = new Intent { Aim = p.Input.Aim, Pitch = p.Input.Pitch, Mark = p.Input.Mark, Aimed = p.Input.Aimed };
        var input = p.Input;
        bool crouch = input.Crouch != 0;
        bool swinging = p.Bag.NextStrike > Time.fixedTimeAsDouble || p.ToolSwing.Active(Time.fixedTimeAsDouble);
        bool moving = input.Move.sqrMagnitude > .01f;
        p.Life.Tick(p.FastForward ? dt*600 : dt,moving,moving && !crouch && !swinging && input.Sprint != 0,Trial,local && p.InfiniteStamina);
        if (!p.Life.Alive) return;
        bool sprint = p.Life.Sprinting;
        p.Look = WoodlandSight.Turn(p.Look, input.Aim, dt);
        p.LookPitch = Mathf.MoveTowards(p.LookPitch, input.Pitch, WoodlandSight.TurnRate*dt);
        p.Lean = Mathf.MoveTowards(p.Lean, sprint ? 0 : input.Lean, dt*WoodlandSight.LeanIn);
        DrawBow(p,sprint,dt);
        if (p.Recoil > 0)
            p.Recoil = Mathf.MoveTowards(p.Recoil,0,dt/Mathf.Max(.05f,p.RecoilTime));
        var body = p.Body;
        float height = crouch ? 1.15f : 1.85f;
        if (body.height != height)
        {
            body.height = height;
            body.center = Vector3.up * (height*.5f);
        }
        bool drawing = p.Draw > .2f || WoodlandArms.Firearm(p.Bag.Equipped) && p.Input.Aiming != 0;
        if (WoodlandArms.ContinuousFire(p.Bag.Equipped,p.Input.Fire != 0))
        {
            double reloadBefore = p.Rack.ReloadUntil;
            FireHeld(p);
            // Automatic reload changes inventory ammunition or magazines.
            if (p.Rack.ReloadUntil > reloadBefore) SendBag(id,p,BagResult.Ok,default);
        }
        float speed = WoodlandSight.Pace(crouch,swinging,sprint,p.Lean,drawing);
        if (local) speed *= p.MoveMultiplier;
        var move = Vector2.ClampMagnitude(input.Move,1) * speed;
        var step = new Vector3(move.x,0,move.y) * dt;
        step = layout.LimitStep(body.transform.position,step,body.radius);
        if (WoodlandWalkway.TryClimb(sites.All,body.transform.position,step,dt,out var climb))
            body.Move(climb);
        else body.Move(step - Vector3.up * (5*dt));
        Spikes(p);
    }

    void Spikes(Player p)
    {
        double now = Time.fixedTimeAsDouble;
        if (now < p.NextSpike) return;
        var feet = p.Body.transform.position;
        foreach (var site in sites.All)
        {
            if (!WoodlandSpikes.Contacts(site.Data,feet,p.Body.radius,p.Body.height)) continue;
            if (!p.Life.Hurt(WoodlandSpikes.Hit)) return;
            p.NextSpike = now+WoodlandSpikes.Interval;
            return;
        }
    }

    int CountSites()
    {
        int n = 0;
        foreach (var _ in sites.All) n++;
        return n;
    }

    public void Persist()
    {
        if (Trial || string.IsNullOrEmpty(saveFolder)) return;
        WoodlandSave.Write(saveFolder,Capture());
        savedAt = Time.realtimeSinceStartup;
    }

    WoodlandSave Capture()
    {
        var siteList = new List<SavedSite>();
        foreach (var site in sites.All)
        {
            var saved = new SavedSite { Owner = site.Owner, Revision = site.Revision, Data = site.Data };
            if (site.Chest != null) saved.Chest = SavedStack.Pack(site.Chest.Dump());
            if (site.Hearth != null)
            {
                saved.Hearth = SavedStack.Pack(DumpHearth(site.Hearth));
                saved.Burn = site.Hearth.Burn;
                saved.Cook = site.Hearth.Cook;
                saved.Lit = (byte)(site.Hearth.Lit ? 1 : 0);
            }
            if (site.Furnace != null)
            {
                saved.Hearth = SavedStack.Pack(DumpFurnace(site.Furnace));
                saved.Burn = site.Furnace.Burn;
                saved.Cook = site.Furnace.Cook;
                saved.Lit = (byte)(site.Furnace.Lit ? 1 : 0);
            }
            siteList.Add(saved);
        }
        var beds = new List<SavedBed>();
        foreach (var site in sites.All)
            if (site.Data.Bedroll && sites.ActiveBed(site.Owner) == site.Data.Id)
                beds.Add(new SavedBed { Owner = site.Owner, Bed = site.Data.Id });
        var deer = new List<SavedDeer>();
        foreach (var animal in herd.Deer.Values)
            deer.Add(new SavedDeer {
                Id = animal.Id, Position = animal.Position, Yaw = animal.Yaw, Health = animal.Health,
                FleeLeft = animal.FleeLeft, RestLeft = animal.RestLeft, WanderLeft = animal.WanderLeft,
                RestockLeft = animal.RestockLeft, Home = animal.Home,
                MeatLeft = animal.MeatLeft, Harvested = (byte)(animal.Harvested ? 1 : 0)
            });
        var boars = new List<SavedBoar>();
        foreach (var animal in sounder.Boars.Values)
            boars.Add(new SavedBoar {
                Id = animal.Id, Position = animal.Position, ChargeDir = animal.ChargeDir, Yaw = animal.Yaw,
                Health = animal.Health, WanderLeft = animal.WanderLeft, AggroLeft = animal.AggroLeft,
                WindupLeft = animal.WindupLeft, ChargeLeft = animal.ChargeLeft, RecoverLeft = animal.RecoverLeft,
                RestockLeft = animal.RestockLeft, Home = animal.Home,
                MeatLeft = animal.MeatLeft, Harvested = (byte)(animal.Harvested ? 1 : 0)
            });
        var bunnies = new List<SavedBunny>();
        foreach (var animal in warren.Bunnies.Values)
            bunnies.Add(new SavedBunny {
                Id = animal.Id, Position = animal.Position, Yaw = animal.Yaw, Health = animal.Health,
                SprintLeft = animal.SprintLeft, RestLeft = animal.RestLeft, FleeLeft = animal.FleeLeft,
                WanderLeft = animal.WanderLeft, RestockLeft = animal.RestockLeft, Home = animal.Home,
                MeatLeft = animal.MeatLeft, SprintsLeft = animal.SprintsLeft,
                Harvested = (byte)(animal.Harvested ? 1 : 0)
            });
        var people = new List<SavedPlayer>();
        foreach (var record in offline.Values) people.Add(record);
        foreach (var player in players.Values) people.Add(CapturePlayer(player));
        return new WoodlandSave {
            version = WoodlandSave.Version, seed = layout.seed, size = layout.size, clock = clock,
            freeBuild = (byte)(WoodlandBuildCatalog.ChargeMaterials ? 0 : 1),
            nextOwner = nextOwner, nextSite = sites.NextId, nextDeck = sites.NextDeck,
            nextResource = resources.NextId, nextDeer = herd.NextId, nextBoar = sounder.NextId,
            nextBunny = warren.NextId,
            deerStarter = (byte)(herd.StarterPlaced ? 1 : 0), boarStarter = (byte)(sounder.StarterPlaced ? 1 : 0),
            bunnyStarter = (byte)(warren.StarterPlaced ? 1 : 0),
            Sites = siteList.ToArray(), Beds = beds.ToArray(),
            Patches = resources.CapturePatches(),
            Loot = resources.CaptureLoot(OwnerOf,Time.fixedTimeAsDouble),
            Deer = deer.ToArray(), Boars = boars.ToArray(), Bunnies = bunnies.ToArray(), Pois = pois.ToArray(),
            DeerCells = CopyCells(herd.SpawnedCells), BoarCells = CopyCells(sounder.SpawnedCells),
            BunnyCells = CopyCells(warren.SpawnedCells),
            Players = people.ToArray()
        };
    }

    static ItemStack[] DumpHearth(WoodlandHearth hearth)
    {
        var slots = new ItemStack[WoodlandHearth.Size];
        for (int i=0; i<slots.Length; i++) slots[i] = hearth[i];
        return slots;
    }

    static ItemStack[] DumpFurnace(WoodlandFurnace furnace)
    {
        var slots = new ItemStack[WoodlandFurnace.Size];
        for (int i=0; i<slots.Length; i++) slots[i] = furnace[i];
        return slots;
    }

    static long[] CopyCells(IEnumerable<long> cells)
    {
        var list = new List<long>();
        foreach (long cell in cells) list.Add(cell);
        return list.ToArray();
    }

    int OwnerOf(WoodlandResources.Observer observer)
    {
        foreach (var player in players.Values)
            if (player.Observer == observer) return player.Owner;
        foreach (var (owner,parked) in dormant)
            if (parked == observer) return owner;
        return 0;
    }

    SavedPlayer CapturePlayer(Player player)
    {
        return new SavedPlayer {
            TokenA = player.TokenA, TokenB = player.TokenB, Slot = player.Slot, Owner = player.Owner,
            Selected = player.Bag.Selected, Loaded = player.Rack.Loaded(Item.Pistol) > 0 ? player.Rack.Loaded(Item.Pistol) : player.Gun.Loaded,
            RifleLoaded = player.Rack.Loaded(Item.Rifle) > 0 ? player.Rack.Loaded(Item.Rifle) : player.Rifle.Loaded,
            MagSeated = (byte)((range ? player.Rack.Seated(Item.Pistol) : player.Gun.Seated) ? 1 : 0),
            RifleSeated = (byte)((range ? player.Rack.Seated(Item.Rifle) : player.Rifle.Seated) ? 1 : 0),
            Crafting = player.Craft.Current != null ? (int)player.Craft.Current.Output : 0,
            CraftLeft = player.Craft.Current != null ? (float)(player.Craft.Finish-Time.fixedTimeAsDouble) : 0,
            Position = player.Body.transform.position, Look = player.Look, Pitch = player.LookPitch, Lean = player.Lean,
            Food = (float)player.Life.Food, Health = (float)player.Life.Health, Stamina = (float)player.Life.Stamina,
            Dead = (byte)(player.Life.Alive ? 0 : 1), Crouch = player.Input.Crouch, Gore = player.Gore,
            Exhausted = (byte)(player.Life.Exhausted ? 1 : 0), Bag = SavedStack.Pack(player.Bag.Dump())
        };
    }

    void Restore(WoodlandSave save)
    {
        restored = true;
        clock = save.clock;
        WoodlandBuildCatalog.ChargeMaterials = save.freeBuild == 0;
        nextOwner = save.nextOwner;
        sites.RestoreIds(save.nextSite,save.nextDeck);
        foreach (var saved in save.Sites)
        {
            WoodlandChest chest = null;
            WoodlandHearth hearth = null;
            WoodlandFurnace furnace = null;
            if (saved.Data.Complete && saved.Data.Storage)
            {
                chest = new WoodlandChest();
                chest.Load(SavedStack.Unpack(saved.Chest));
            }
            if (saved.Data.Complete && saved.Data.Hearth)
            {
                hearth = new WoodlandHearth();
                hearth.Restore(SavedStack.Unpack(saved.Hearth),saved.Burn,saved.Cook,saved.Lit != 0);
            }
            if (saved.Data.Complete && saved.Data.Furnace)
            {
                furnace = new WoodlandFurnace();
                furnace.Restore(SavedStack.Unpack(saved.Hearth),saved.Burn,saved.Cook,saved.Lit != 0);
            }
            sites.RestoreSite(saved.Owner,saved.Data,saved.Revision,chest,hearth,furnace);
        }
        sites.RepairDeckOpenings();
        sites.RepairWalkStairs();
        foreach (var bed in save.Beds) sites.RestoreBed(bed.Owner,bed.Bed);
        foreach (var site in sites.All)
        {
            if (!site.Data.Complete) continue;
            if (site.Data.Kind == SiteKind.Deck) structures.Deck(site.Data,sites.All);
            else structures.Build(site.Data);
            if (site.Data.Open != 0) structures.Toggle(site.Data);
        }
        Physics.SyncTransforms();
        resources.Restore(save.Patches,save.Loot,save.nextResource,OwnerObserver,Time.fixedTimeAsDouble);
        var deer = new List<WoodlandDeer>();
        foreach (var saved in save.Deer)
            deer.Add(new WoodlandDeer {
                Id = saved.Id, Position = saved.Position, Yaw = saved.Yaw, Health = saved.Health,
                FleeLeft = saved.FleeLeft, RestLeft = saved.RestLeft, WanderLeft = saved.WanderLeft,
                RestockLeft = saved.RestockLeft, Home = saved.Home,
                MeatLeft = saved.MeatLeft, Harvested = saved.Harvested != 0
            });
        herd.Restore(deer,save.DeerCells,save.nextDeer,save.deerStarter != 0);
        var boars = new List<WoodlandBoar>();
        foreach (var saved in save.Boars)
            boars.Add(new WoodlandBoar {
                Id = saved.Id, Position = saved.Position, ChargeDir = saved.ChargeDir, Yaw = saved.Yaw,
                Health = saved.Health, WanderLeft = saved.WanderLeft, AggroLeft = saved.AggroLeft,
                WindupLeft = saved.WindupLeft, ChargeLeft = saved.ChargeLeft, RecoverLeft = saved.RecoverLeft,
                RestockLeft = saved.RestockLeft, Home = saved.Home,
                MeatLeft = saved.MeatLeft, Harvested = saved.Harvested != 0
            });
        sounder.Restore(boars,save.BoarCells,save.nextBoar,save.boarStarter != 0);
        var bunnies = new List<WoodlandBunny>();
        foreach (var saved in save.Bunnies)
            bunnies.Add(new WoodlandBunny {
                Id = saved.Id, Position = saved.Position, Yaw = saved.Yaw, Health = saved.Health,
                SprintLeft = saved.SprintLeft, RestLeft = saved.RestLeft, FleeLeft = saved.FleeLeft,
                WanderLeft = saved.WanderLeft, RestockLeft = saved.RestockLeft, Home = saved.Home,
                MeatLeft = saved.MeatLeft, SprintsLeft = saved.SprintsLeft,
                Harvested = saved.Harvested != 0
            });
        warren.Restore(bunnies,save.BunnyCells,save.nextBunny,save.bunnyStarter != 0);
        foreach (var saved in save.Players)
        {
            offline[saved.Slot] = saved;
            nextOwner = System.Math.Max(nextOwner,saved.Owner);
        }
    }

    WoodlandResources.Observer OwnerObserver(int owner)
    {
        if (!dormant.TryGetValue(owner,out var observer))
            dormant[owner] = observer = new WoodlandResources.Observer();
        return observer;
    }

    void RestorePlayer(Player player, SavedPlayer saved)
    {
        player.Bag.Load(SavedStack.Unpack(saved.Bag),saved.Selected);
        player.Life.Restore(saved.Food,saved.Dead != 0 ? 0 : saved.Health,saved.Stamina,saved.Exhausted != 0);
        player.Gun.Restore(saved.Loaded,saved.MagSeated != 0);
        player.Rifle.Restore(saved.RifleLoaded,saved.RifleSeated != 0);
        player.Rack.Restore(Item.Pistol,saved.Loaded,saved.MagSeated != 0);
        player.Rack.Restore(Item.Rifle,saved.RifleLoaded,saved.RifleSeated != 0);
        player.Look = saved.Look;
        player.LookPitch = saved.Pitch;
        player.Lean = saved.Lean;
        player.Gore = saved.Gore;
        player.Input.Crouch = saved.Crouch;
        if (saved.Crafting != 0)
            player.Craft.Restore(recipes.FindAny(saved.Crafting),saved.CraftLeft,Time.fixedTimeAsDouble);
        player.Body.transform.position = ClearSpawn(saved.Position);
        if (saved.Dead != 0 || !player.Life.Alive)
        {
            player.Body.enabled = false;
            player.Gore = 1;
        }
    }
}
