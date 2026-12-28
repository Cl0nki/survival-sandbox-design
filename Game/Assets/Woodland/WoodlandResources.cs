using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using static WoodlandWire;

// Session-local supply. Only the server rolls loose resources and owns consumption.
sealed class WoodlandResources
{
    public sealed class Observer
    {
        public float ItemRadius = WoodlandSight.ItemRadius(16f/9);
        public float ToolRadius = 5;
        public readonly HashSet<int> Visible = new();
        public readonly HashSet<int> Cleared = new();
        public readonly List<LootMarker> Markers = new();
    }

    sealed class Patch
    {
        public bool Generated, Foraged, Culled, Pebbled, Stoned;
        public readonly Dictionary<int,ResourceNode> Nodes = new();
        public readonly List<ClearedObstacle> Cleared = new();
    }

    readonly Dictionary<Vector2Int,Patch> patches = new();
    readonly Dictionary<int,(Patch patch, Observer owner, WoodlandLoot loot)> bags = new();
    readonly HashSet<int> nearby = new();
    readonly List<int> gone = new();
    readonly System.Random random = new();
    readonly WoodlandWorld world;
    readonly WoodlandLayout layout;
    readonly bool range;
    int nextId;

    public WoodlandResources(WoodlandWorld world, WoodlandLayout layout, bool plant = true, bool range = false)
    {
        this.world = world;
        this.layout = layout;
        this.range = range;
        if (!plant) return;
        // Enough loose material to begin on either side of the starting clearing.
        foreach (int side in new[] { -1, 1 })
        {
            Plant(1.25f*side,layout.ClearingZ-1.35f,Item.Stone);
            Plant(3.3f*side,layout.ClearingZ-.45f,Item.Branch);
            Plant(3.05f*side,layout.ClearingZ+1.55f,Item.Fibre);
            Plant(1.1f*side,layout.ClearingZ+1.95f,Item.Berries);
            for (int i=0; i<3; i++)
            {
                Plant((4.5f+i*1.7f)*side,layout.ClearingZ-2+(float)random.NextDouble()*3,Item.Stone);
                Plant((1.4f+i*2)*side,layout.ClearingZ+4+(float)random.NextDouble()*2,i==0 ? Item.Branch : Item.Fibre);
            }
        }
    }

    public int NextId => nextId;

    public SavedPatch[] CapturePatches()
    {
        var saved = new List<SavedPatch>();
        foreach (var (key,patch) in patches)
        {
            var nodes = new List<SavedNode>();
            foreach (var node in patch.Nodes.Values)
            {
                if (node.Loot != 0) continue;
                nodes.Add(new SavedNode {
                    Id = node.Id, Position = node.Position, Yield = SavedStack.From(node.Yield),
                    Tool = (byte)node.Tool, Dropped = node.Dropped, Loot = node.Loot
                });
                if (node.Id > nextId) nextId = node.Id;
            }
            var cleared = new SavedClear[patch.Cleared.Count];
            for (int i=0; i<patch.Cleared.Count; i++)
                cleared[i] = new SavedClear { Id = patch.Cleared[i].Id, X = patch.Cleared[i].Cell.x, Z = patch.Cleared[i].Cell.y };
            saved.Add(new SavedPatch {
                X = key.x, Z = key.y, Generated = (byte)(patch.Generated ? 1 : 0),
                Foraged = (byte)(patch.Foraged ? 1 : 0),
                Pebbled = (byte)(patch.Pebbled ? 1 : 0),
                Stoned = (byte)(patch.Stoned ? 1 : 0),
                Nodes = nodes.ToArray(), Cleared = cleared
            });
        }
        return saved.ToArray();
    }

    public SavedLoot[] CaptureLoot(System.Func<Observer,int> ownerOf, double now)
    {
        var saved = new SavedLoot[bags.Count];
        int i = 0;
        foreach (var (id,bag) in bags)
        {
            var node = bag.patch.Nodes[id];
            saved[i++] = new SavedLoot {
                Id = id, Owner = ownerOf(bag.owner), Position = node.Position,
                Left = (float)bag.loot.Remaining(now), Stacks = SavedStack.Pack(bag.loot.Contents)
            };
        }
        return saved;
    }

    public void Restore(SavedPatch[] saved, SavedLoot[] loot, int next, System.Func<int,Observer> observerOf, double now)
    {
        patches.Clear();
        bags.Clear();
        nextId = System.Math.Max(0,next);
        if (saved != null)
        foreach (var patchSave in saved)
        {
            var key = new Vector2Int(patchSave.X,patchSave.Z);
            var patch = PatchAt(key);
            patch.Generated = patchSave.Generated != 0;
            patch.Foraged = patchSave.Foraged != 0;
            patch.Pebbled = patchSave.Pebbled != 0;
            patch.Stoned = patchSave.Stoned != 0;
            if (patchSave.Nodes != null)
            foreach (var node in patchSave.Nodes)
            {
                if (node.Yield.Kind == (byte)Item.Pebble && node.Dropped == 0 && node.Loot == 0) continue;
                patch.Nodes[node.Id] = new ResourceNode {
                    Id = node.Id, Position = node.Position, Yield = node.Yield.ToStack(),
                    Tool = (Item)node.Tool, Dropped = node.Dropped, Loot = node.Loot
                };
                if (node.Id > nextId) nextId = node.Id;
            }
            if (patchSave.Cleared == null) continue;
            foreach (var change in patchSave.Cleared)
            {
                var cleared = new ClearedObstacle { Id = change.Id, Cell = new Vector2Int(change.X,change.Z) };
                patch.Cleared.Add(cleared);
                world.ClearObstacle(cleared);
            }
        }
        if (loot == null) return;
        foreach (var bag in loot)
        {
            var observer = observerOf(bag.Owner);
            if (observer == null) continue;
            var patch = PatchAt(WoodlandWorld.CellAt(bag.Position));
            patch.Nodes[bag.Id] = new ResourceNode { Id = bag.Id, Position = bag.Position, Loot = 1 };
            bags.Add(bag.Id,(patch,observer,new WoodlandLoot(SavedStack.Unpack(bag.Stacks),now,bag.Left)));
            observer.Markers.Add(new LootMarker { Id = bag.Id, Position = bag.Position });
            if (bag.Id > nextId) nextId = bag.Id;
        }
    }

    public void ClaimLoot(Observer from, Observer to)
    {
        if (from == null || to == null || from == to) return;
        var ids = new List<int>();
        foreach (var (id,bag) in bags)
            if (bag.owner == from) ids.Add(id);
        foreach (int id in ids)
        {
            var bag = bags[id];
            bags[id] = (bag.patch,to,bag.loot);
            var node = bag.patch.Nodes[id];
            to.Markers.Add(new LootMarker { Id = id, Position = node.Position });
        }
        from.Markers.Clear();
    }

    Patch PatchAt(Vector2Int key)
    {
        if (!patches.TryGetValue(key,out var patch)) patches.Add(key,patch = new Patch());
        return patch;
    }

    void Plant(float x, float z, Item kind)
    {
        var point = new Vector3(x,world.Ground(x,z),z);
        int amount = kind switch { Item.Berries => 4, Item.Fibre or Item.Mushrooms => 2, _ => 1 };
        Add(point,new ItemStack(kind,amount),false);
    }

    void Add(Vector3 point, ItemStack stack, bool dropped)
    {
        var patch = PatchAt(WoodlandWorld.CellAt(point));
        int id = ++nextId;
        patch.Nodes.Add(id,new ResourceNode {
            Id = id, Position = point, Yield = stack, Dropped = (byte)(dropped ? 1 : 0)
        });
    }

    public int Place(Vector3 point, ItemStack stack)
    {
        Add(point,stack,false);
        return nextId;
    }

    public bool Present(int id)
    {
        foreach (var patch in patches.Values)
            if (patch.Nodes.ContainsKey(id)) return true;
        return false;
    }

    static float DropHeight(Vector3 point)
    {
        // Follow the actual ramp or landing underfoot, not the terrain below it.
        float best = float.NegativeInfinity;
        foreach (var hit in Physics.RaycastAll(point+Vector3.up*.4f,Vector3.down,15))
            if (hit.collider is not CharacterController) best = Mathf.Max(best,hit.point.y);
        return float.IsNegativeInfinity(best) ? point.y : best;
    }

    public void Refund(Vector3 point, ItemStack stack)
    {
        point.y = DropHeight(point);
        Add(point,stack,true);
    }

    System.Func<Vector3,bool> covered;

    public void WatchBuildings(System.Func<Vector3,bool> covers) => covered = covers;

    // Finished buildings destroy loose finds and drops on their footprint.
    // Roots vanish with the same floor clearance that already hid their mesh.
    // Death bags stay and rise onto a new floor so they remain lootable.
    public void CoverItems(SiteData site, System.Action<int> refresh)
    {
        if (!site.Complete) return;
        var min = WoodlandWorld.CellAt(site.Point-Vector3.one*3);
        var max = WoodlandWorld.CellAt(site.Point+Vector3.one*3);
        for (int x=min.x; x<=max.x; x++)
        for (int z=min.y; z<=max.y; z++)
        {
            var key = new Vector2Int(x,z);
            var patch = PatchAt(key);
            if (!patch.Generated) Scatter(key,patch);
            else
            {
                Forage(key,patch);
                Stones(key,patch);
            }
            Crush(key,patch,site,refresh);
        }
    }

    static bool GroundGrowth(int id) => WoodlandRoots.IsRoot(id) || WoodlandSaplings.IsSapling(id);

    void Crush(Vector2Int key, Patch patch, SiteData site, System.Action<int> refresh)
    {
        gone.Clear();
        foreach (var node in patch.Nodes.Values)
            if ((node.Tool == Item.None && site.Covers(node.Position)) ||
                (GroundGrowth(node.Id) && world.HidesRoot(node.Position)))
                gone.Add(node.Id);
        foreach (int id in gone)
        {
            var node = patch.Nodes[id];
            if (node.Loot != 0)
            {
                if (!site.Floor) continue;
                node.Position.y = site.Point.y;
                patch.Nodes[id] = node;
                refresh?.Invoke(id);
                continue;
            }
            patch.Nodes.Remove(id);
            if (GroundGrowth(id))
            {
                var change = new ClearedObstacle { Id = id, Cell = key };
                patch.Cleared.Add(change);
                world.ClearObstacle(change);
            }
            refresh?.Invoke(id);
        }
    }

    public void LeaveLoot(Vector3 point, Observer owner, WoodlandInventory inventory)
    {
        var loot = new WoodlandLoot(inventory,Time.fixedTimeAsDouble);
        if (loot.Empty) return;
        point.y = DropHeight(point);
        int id = ++nextId;
        var patch = PatchAt(WoodlandWorld.CellAt(point));
        patch.Nodes.Add(id,new ResourceNode { Id = id, Position = point, Loot = 1 });
        bags.Add(id,(patch,owner,loot));
        owner.Markers.Add(new LootMarker { Id = id, Position = point });
    }

    void RemoveLoot(int id)
    {
        var bag = bags[id];
        bag.patch.Nodes.Remove(id);
        bag.owner.Markers.Add(new LootMarker { Id = id, Removed = 1 });
        bags.Remove(id);
    }

    public void ExpireLoot()
    {
        if (bags.Count == 0) return;
        gone.Clear();
        foreach (var (id,bag) in bags)
            if (bag.loot.Expired(Time.fixedTimeAsDouble)) gone.Add(id);
        foreach (int id in gone) RemoveLoot(id);
    }

    bool Crowded(Patch patch, Vector3 point)
    {
        foreach (var other in patch.Nodes.Values)
            if ((other.Position-point).sqrMagnitude < 1.6f) return true;
        return false;
    }

    void Forage(Vector2Int key, Patch patch)
    {
        if (patch.Foraged && patch.Culled) return;
        var spots = new List<Vector3>();
        WoodlandMushrooms.Each(layout,key.x,key.y,WoodlandWorld.Cell,
            (x,z) => world.HidesRoot(x,z) || layout.EdgeDistance(x,z) < 1,
            (x,z,_,_) => spots.Add(new Vector3(x,0,z)));
        gone.Clear();
        foreach (var node in patch.Nodes.Values)
        {
            if (node.Loot != 0 || node.Dropped != 0 || node.Yield.Kind != Item.Mushrooms) continue;
            bool keep = false;
            foreach (var spot in spots)
                if ((spot.x-node.Position.x)*(spot.x-node.Position.x) +
                    (spot.z-node.Position.z)*(spot.z-node.Position.z) < .01f)
                { keep = true; break; }
            if (!keep) gone.Add(node.Id);
        }
        foreach (int id in gone) patch.Nodes.Remove(id);
        patch.Culled = true;
        if (patch.Foraged) return;
        foreach (var spot in spots)
        {
            var point = new Vector3(spot.x,world.Ground(spot.x,spot.z),spot.z);
            if (covered != null && covered(point) || Crowded(patch,point)) continue;
            Plant(spot.x,spot.z,Item.Mushrooms);
        }
        patch.Foraged = true;
    }

    void Stones(Vector2Int key, Patch patch)
    {
        if (patch.Stoned) return;
        WoodlandStones.Each(layout,key.x,key.y,WoodlandWorld.Cell,
            (x,z) => world.HidesRoot(x,z) || layout.EdgeDistance(x,z) < 1,
            (x,z,_,_) =>
            {
                var point = new Vector3(x,world.Ground(x,z),z);
                if (covered != null && covered(point)) return;
                Plant(x,z,Item.Stone);
            });
        patch.Stoned = true;
    }

    void Scatter(Vector2Int key, Patch patch)
    {
        world.Populate(key,patch.Nodes);
        patch.Generated = true;
        Forage(key,patch);
        Stones(key,patch);
        for (int i=0; i<22; i++)
        {
            float x = WoodlandWorld.Cell*(key.x+(float)random.NextDouble());
            float z = WoodlandWorld.Cell*(key.y+(float)random.NextDouble());
            if (layout.EdgeDistance(x,z)<1 ||
                (Mathf.Abs(x)<10 && Mathf.Abs(z-layout.ClearingZ)<7)) continue;
            var point = new Vector3(x,world.Ground(x,z),z);
            if (covered != null && covered(point) || Crowded(patch,point)) continue;
            int roll = random.Next(10);
            if (roll < 4) continue; // Small stones stay decoration.
            Plant(x,z,roll < 7 ? Item.Branch : roll < 9 ? Item.Fibre : Item.Berries);
        }
        if (covered == null) return;
        gone.Clear();
        foreach (var node in patch.Nodes.Values)
            if (node.Tool == Item.None && node.Loot == 0 && covered(node.Position)) gone.Add(node.Id);
        foreach (int id in gone) patch.Nodes.Remove(id);
    }

    public void Sync(NetworkManager net, ulong client, Observer observer, Vector3 position,
        float night = 0, System.Func<Vector3,bool> lit = null, System.Func<Vector3,bool> clear = null)
    {
        foreach (var marker in observer.Markers) Send(net,client,marker);
        observer.Markers.Clear();
        // Include every cell touched by the projected camera footprint, even across seams.
        var extent = new Vector3(observer.ItemRadius,0,observer.ItemRadius);
        var min = WoodlandWorld.CellAt(position-extent);
        var max = WoodlandWorld.CellAt(position+extent);
        nearby.Clear();
        for (int z=min.y; z<=max.y; z++)
        for (int x=min.x; x<=max.x; x++)
        {
            var key = new Vector2Int(x,z);
            var patch = PatchAt(key);
            if (!range)
            {
                if (!patch.Generated) Scatter(key,patch);
                else
                {
                    Forage(key,patch);
                    Stones(key,patch);
                }
            }
            foreach (var change in patch.Cleared)
                if (observer.Cleared.Add(change.Id)) Send(net,client,change);
            foreach (var node in patch.Nodes.Values)
            {
                // Trees and boulders are already rendered by the foliage system.
                float radius = node.Tool == Item.None ? observer.ItemRadius : observer.ToolRadius;
                bool seen;
                if (node.Tool == Item.None)
                {
                    // Distance first: a building ray against the whole forest used to
                    // run for every loose find in the load square, 30 times a second.
                    seen = WoodlandSight.Seen(position,node.Position,radius,night,false);
                    if (!seen && night > 0 && lit != null && lit(node.Position))
                        seen = WoodlandSight.Seen(position,node.Position,radius,night,true);
                    if (seen && clear != null) seen = clear(node.Position);
                }
                else
                {
                    bool illuminated = lit != null && lit(node.Position);
                    seen = WoodlandSight.Seen(position,node.Position,radius,0,illuminated);
                }
                if (!seen) continue;
                nearby.Add(node.Id);
                if (observer.Visible.Add(node.Id)) Send(net,client,node);
            }
        }
        gone.Clear();
        foreach (int id in observer.Visible)
            if (!nearby.Contains(id)) gone.Add(id);
        foreach (int id in gone)
        {
            Send(net,client,new ResourceNode { Id = id });
            observer.Visible.Remove(id);
        }
    }

    public BagResult Interact(BagRequest request, WoodlandInventory bag, Observer observer,
        Vector3 position, float aim, out ItemStack received, out ItemStack extra)
    {
        received = default;
        extra = default;
        if (request.Action is BagAction.Drop or BagAction.DropStack)
        {
            var stack = bag.Drop(request.Index,request.Action == BagAction.DropStack);
            if (stack.Count == 0) return BagResult.Ok;
            var offset = Quaternion.Euler(0,aim,0)*Vector3.forward*.9f;
            var point = position + layout.LimitStep(position,offset,.35f);
            point.y = DropHeight(point);
            if (Mathf.Abs(point.y-position.y)>1 || Physics.CheckSphere(point+Vector3.up*.38f,.24f))
                point = new Vector3(position.x,DropHeight(position),position.z);
            Add(point,stack,true);
            return BagResult.Ok;
        }
        if (request.Action is not (BagAction.Take or BagAction.Harvest))
            return bag.Edit(request.Action,request.Index,request.Hotkey);
        if (!observer.Visible.Contains(request.Index)) return BagResult.Gone;
        var center = WoodlandWorld.CellAt(position);
        for (int z=-1; z<=1; z++)
        for (int x=-1; x<=1; x++)
        {
            var key = center + new Vector2Int(x,z);
            if (!patches.TryGetValue(key,out var patch) || !patch.Nodes.TryGetValue(request.Index,out var node)) continue;
            if ((node.Position-position).sqrMagnitude > ResourceNode.Reach*ResourceNode.Reach) return BagResult.TooFar;
            if ((request.Action == BagAction.Harvest) != (node.Tool != Item.None)) return BagResult.Gone;
            if (request.Action == BagAction.Take)
            {
                float lift = node.Loot != 0 ? .4f : node.Yield.Kind == Item.Berries ? .7f :
                    node.Yield.Kind == Item.Fibre ? .42f : node.Yield.Kind == Item.Mushrooms ? .28f : .35f;
                if (!WoodlandStructures.Clear(position,node.Position+Vector3.up*lift)) return BagResult.Obstructed;
            }
            if (node.Loot != 0)
            {
                var loot = bags[node.Id].loot;
                var taken = loot.Take(bag,Time.fixedTimeAsDouble);
                if (loot.Empty) RemoveLoot(node.Id);
                return taken;
            }
            if (node.Tool != Item.None)
                return HarvestNode(patch,key,node,bag,out received,out extra);
            else
            {
                var result = bag.Receive(node.Yield);
                if (result != BagResult.Ok) return result;
                received = node.Yield;
            }
            patch.Nodes.Remove(node.Id);
            return BagResult.Ok;
        }
        return BagResult.Gone;
    }

    public BagResult Harvest(int id, WoodlandInventory bag, Vector3 position,
        out ItemStack received, out ItemStack extra)
    {
        received = default;
        extra = default;
        var center = WoodlandWorld.CellAt(position);
        for (int z=-1; z<=1; z++)
        for (int x=-1; x<=1; x++)
        {
            var key = center + new Vector2Int(x,z);
            var patch = PatchAt(key);
            if (!patch.Generated) Scatter(key,patch);
            else
            {
                Forage(key,patch);
                Stones(key,patch);
            }
            if (!patch.Nodes.TryGetValue(id,out var node) || node.Tool == Item.None) continue;
            return HarvestNode(patch,key,node,bag,out received,out extra);
        }
        return BagResult.Gone;
    }

    BagResult HarvestNode(Patch patch, Vector2Int key, ResourceNode node, WoodlandInventory bag,
        out ItemStack received, out ItemStack extra)
    {
        received = default;
        extra = default;
        var kind = node.Yield.Kind;
        bool sapling = WoodlandSaplings.IsSapling(node.Id);
        var hit = bag.Strike(node.Tool,ref node.Yield,sapling ? Item.Branch : Item.None,Time.fixedTimeAsDouble);
        if (hit != BagResult.Ok) return hit;
        received = new ItemStack(kind,1);
        if (sapling) extra = new ItemStack(Item.Branch,1);
        if (node.Yield.Count > 0)
        {
            patch.Nodes[node.Id] = node;
            return BagResult.Ok;
        }
        var change = new ClearedObstacle { Id = node.Id, Cell = key };
        patch.Cleared.Add(change);
        world.ClearObstacle(change);
        patch.Nodes.Remove(node.Id);
        return BagResult.Ok;
    }
}
