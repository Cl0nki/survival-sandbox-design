using System.Collections;
using UnityEngine;
using static WoodlandWire;
using Pose = WoodlandWire.Pose;

// Only used by the two-process client check. Exercise the normal intent and pose channels.
public sealed class WoodlandCheck
{
    readonly int slot;
    readonly string shot;
    readonly WoodlandView view;
    readonly bool[] moved = new bool[2];
    readonly Vector3[] spawns;
    int probes;
    int phase, dropped;
    Vector3 position, peer;
    float look;
    bool peerReady, peerEquipped;
    static readonly Item[] kinds = { Item.Stone, Item.Branch, Item.Fibre, Item.Berries };
    bool survival, finishing, ate, sprinted, respawning, requestedLoot, captured;
    float bothMoved, lootSeen, seenFar;
    int lootId;
    float dropSeen;
    bool gatherOk;
    int siteShift;
    Intent walk;
    public bool NeedNightSkip;

    public WoodlandCheck(int slot, WoodlandWorld world, WoodlandView view, string shot)
    {
        this.slot = slot;
        this.shot = shot;
        this.view = view;
        spawns = new[] { world.Spawn(0), world.Spawn(1) };
    }

    public void ProbeReceived(Probe probe)
    {
        probes++;
        if (slot != 0 || probe.Revision != probes || probe.Position != new Vector3(probes,2,3))
            Debug.LogError("Unexpected private message");
    }

    public void Observe(Pose pose)
    {
        int i = pose.Slot;
        if (i == slot)
        {
            position = pose.Position;
            look = pose.Aim;
        }
        if (i != slot)
        {
            peerReady = true;
            peer = pose.Position;
            peerEquipped = pose.Equipped == Item.Branch;
        }
        var delta = pose.Position - spawns[i];
        if (!survival && (Mathf.Abs(delta.y) > 3 || Mathf.Abs(delta.z) > 1)) Debug.LogError("Off test clearing");
        if (delta.x * (i == 0 ? -1 : 1) > 1.5f) moved[i] = true;
    }

    // Both peers collect their own supplies. Only the first drops a berry;
    // the second picks it up, and the first must see that exact drop disappear.
    bool Supplies(WoodlandBagUI bag, WoodlandGathering field)
    {
        var state = bag.State;
        if (!peerReady || state.Slots.Length == 0) return false;
        const int tool = WoodlandInventory.Bar+5;
        if (phase < kinds.Length)
        {
            if (state.Slots[phase].Kind == kinds[phase]) phase++;
            return false;
        }
        if (phase == 4)
        {
            if (state.Slots[3].Count != 4 || state.Slots[2].Count != 2) return false;
            bag.Request(BagAction.Swap,1,5);
            bag.Request(BagAction.Select,0,5);
            bag.Request(BagAction.Split,3);
            bag.Request(BagAction.Click,1);
            phase++;
        }
        if (phase == 5 && state.Selected == tool && state.Slots[tool].Kind == Item.Branch &&
            state.Slots[3].Count == 2 && state.Slots[1].Count == 2 && peerEquipped)
        {
            // Drop uses the current look. Wait until the inward turn finishes so the
            // berry stays inside the other slot's 2.5 m pickup reach.
            if (slot == 0 && Mathf.Abs(Mathf.DeltaAngle(look,90)) > 4) return false;
            if (slot == 0) bag.Request(BagAction.Drop,3);
            phase++;
        }
        if (phase == 6)
        {
            if (dropped == 0)
            {
                foreach (var node in field.Nodes.Values)
                {
                    if (node.Dropped == 0 || node.Yield.Kind != Item.Berries) continue;
                    dropped = node.Id;
                    break;
                }
            }
            if (dropped != 0)
            {
                // Keep the berry visible long enough for the other client to record its id.
                if (dropSeen == 0) dropSeen = Time.unscaledTime;
                if (slot == 1 && field.Nodes.ContainsKey(dropped) && Time.unscaledTime-dropSeen > .5f)
                    bag.Request(BagAction.Take,dropped);
                if (slot == 0 || !field.Nodes.ContainsKey(dropped)) phase++;
            }
        }
        if (phase == 7 && !field.Nodes.ContainsKey(dropped) &&
            state.Slots[3].Count == (slot==0 ? 1 : 2) && state.Slots[1].Count == (slot==0 ? 2 : 3))
        {
            bag.Request(BagAction.Transfer,1);
            phase++;
        }
        if (phase == 8 && state.Slots[WoodlandInventory.Bar].Count == (slot==0 ? 2 : 3))
        {
            Debug.Log($"SUPPLIES slot={slot} collected=4 drop={dropped} equipped=branch");
            if (slot == 0) bag.SetOpen(true);
            phase++;
        }
        return phase == 9;
    }

    int requested = -1;
    bool earlyShot;
    float readyAt;
    internal Intent Drive(MonoBehaviour owner, WoodlandBagUI bag, WoodlandGathering field, WoodlandFauna fauna)
    {
        if (peerReady && readyAt == 0) readyAt = Time.unscaledTime;
        if (!earlyShot && readyAt > 0 && Time.unscaledTime > readyAt+2.2f)
        {
            earlyShot = true;
            owner.StartCoroutine(Capture(shot+".early.png"));
        }
        if (!earlyShot) return default;
        if (survival) return CheckDeath(owner,bag,field,fauna);
        if (bag.Hud.State.Health > 0 && (bag.Hud.State.Stamina < 100 || bag.Hud.Exerted)) sprinted = true;
        bool done = Supplies(bag,field);
        if (peerReady && phase < kinds.Length && requested != phase && bag.State.Slots.Length != 0)
        {
            foreach (var node in field.Nodes.Values)
            {
                if (node.Dropped != 0 || node.Tool != Item.None || node.Yield.Kind != kinds[phase] ||
                    (node.Position-spawns[slot]).sqrMagnitude > ResourceNode.Reach*ResourceNode.Reach) continue;
                requested = phase;
                bag.Request(BagAction.Take,node.Id);
                break;
            }
        }
        if (moved[0] && moved[1])
        {
            if (bothMoved == 0) bothMoved = Time.unscaledTime;
            foreach (var node in field.Nodes.Values)
            {
                if (node.Tool != Item.None) continue;
                Vector3 offset = node.Position-position;
                offset.y = 0;
                seenFar = Mathf.Max(seenFar,offset.magnitude);
            }
            if (Time.unscaledTime - bothMoved > 2.4f)
            {
                survival = true;
                float radius = WoodlandSight.ItemRadius((float)Screen.width/Screen.height);
                Debug.Log($"ITEM_RANGE slot={slot} furthest={seenFar:F1} radius={radius}");
                if (seenFar < 40) throw new System.InvalidOperationException("Missing distant items");
                if (!sprinted && !bag.Hud.Exerted) throw new System.InvalidOperationException("No stamina drain");
                owner.StartCoroutine(Capture(shot));
                if (slot == 0) bag.Request(BagAction.Select,0,0);
            }
        }
        bool sweep = moved[0] && moved[1];
        // Face inward while collecting so the dropped berry stays within 2.5 m of the other slot.
        // After the handoff, face the walk so sprint is not treated as a backpedal.
        float aim = !done ? (slot == 0 ? 90 : -90) : (slot == 0 ? -90 : 90);
        return new Intent {
            Move = !done || moved[slot] ? Vector2.zero : (slot == 0 ? Vector2.left : Vector2.right),
            Sprint = 1,
            Aim = sweep ? Mathf.Repeat(Time.unscaledTime*160,360) : aim
        };
    }

    static int Count(BagState state, Item kind)
    {
        int count = 0;
        for (int i=0; i<=WoodlandInventory.Cursor; i++)
            if (state.Slots[i].Kind == kind) count += state.Slots[i].Count;
        return count;
    }

    Intent CheckDeath(MonoBehaviour owner, WoodlandBagUI bag, WoodlandGathering field, WoodlandFauna fauna)
    {
        if (finishing) return walk;
        var state = bag.State;
        var hud = bag.Hud;
        foreach (var node in field.Nodes.Values)
        {
            if (node.Loot == 0) continue;
            lootId = node.Id;
            if (lootSeen == 0) lootSeen = Time.unscaledTime;
            if (slot != 1 || requestedLoot) break;
            var delta = node.Position-position;
            float look = Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            if (delta.sqrMagnitude > 1.8f*1.8f)
                return new Intent {
                    Move = new Vector2(delta.x,delta.z).normalized, Aim = look,
                    Sprint = (byte)(slot == 1 && delta.sqrMagnitude > 2.2f*2.2f ? 1 : 0)
                };
            walk.Aim = look;
            if (Time.unscaledTime-lootSeen > 2)
            {
                bag.Request(BagAction.Take,node.Id);
                requestedLoot = true;
            }
            break;
        }
        if (slot == 0)
        {
            if (state.Result == BagResult.Ate && Count(state,Item.Berries) == 2) ate = true;
            if (hud.Dead && !respawning && lootId != 0 && hud.MarkerCount == 1 && ate)
            {
                foreach (var stack in state.Slots)
                    if (stack.Count != 0) throw new System.InvalidOperationException("Death retained an item");
                owner.StartCoroutine(Capture(shot+".death.png"));
                bag.Request(BagAction.Respawn);
                respawning = true;
            }
            if (!respawning || hud.Dead || hud.State.Food != 25)
                return hud.Dead || respawning ? default : new Intent { Move = Vector2.left, Aim = 90 };
            Vector3 offset = position - (spawns[0]+spawns[1])*.5f;
            if (new Vector2(offset.x,offset.z).magnitude is < 3.9f or > 6.1f) return default;
            if (!captured && hud.MarkerCount == 1 && Time.unscaledTime-lootSeen > .5f)
            {
                owner.StartCoroutine(Capture(shot+".respawn.png"));
                captured = true;
            }
            if (!captured || hud.MarkerCount != 0 || field.Nodes.ContainsKey(lootId)) return default;
        }
        else
        {
            if (hud.MarkerCount != 0) throw new System.InvalidOperationException("Foreign death marker");
            if (lootId == 0) return new Intent { Aim = Mathf.Repeat(Time.unscaledTime*160,360) };
            if (!requestedLoot || field.Nodes.ContainsKey(lootId) || state.Result != BagResult.Looted) return default;
            if (Count(state,Item.Berries) != 7 || Count(state,Item.Stone) != 2 ||
                Count(state,Item.Fibre) != 4 || Count(state,Item.Branch) != 2)
                throw new System.InvalidOperationException("Death bag contents mismatch");
        }
        finishing = true;
        Debug.Log($"SURVIVAL slot={slot} loot={lootId} sprinted={sprinted}");
        if (probes != (slot == 0 ? 12 : 0)) Debug.LogError("Private probe count mismatch");
        if (slot == 1) owner.StartCoroutine(Tools(bag,field));
        else owner.StartCoroutine(Camp(bag,field));
        return default;
    }

    void Finish()
    {
        Debug.Log($"CHECK slot={slot} moved=both private={probes}");
        Application.Quit();
    }

    ResourceNode Nearest(WoodlandGathering field, Item material, bool loose = false,
        System.Collections.Generic.HashSet<int> skip = null)
    {
        ResourceNode best = default;
        float distance = float.MaxValue;
        foreach (var node in field.Nodes.Values)
        {
            if (node.Yield.Kind != material) continue;
            if (skip != null && skip.Contains(node.Id)) continue;
            if (!loose && material is Item.Wood or Item.Stone)
            {
                if (node.Tool == Item.None) continue;
                if (material == Item.Wood && (WoodlandRoots.IsRoot(node.Id) || WoodlandSaplings.IsSapling(node.Id))) continue;
            }
            else if (node.Tool != Item.None) continue;
            var path = node.Position-position;
            path.y = 0;
            if (path.sqrMagnitude >= distance) continue;
            bool blocked = false;
            foreach (var obstacle in field.Nodes.Values)
            {
                if (obstacle.Tool == Item.None || obstacle.Id == node.Id ||
                    WoodlandRoots.IsRoot(obstacle.Id) || WoodlandSaplings.IsSapling(obstacle.Id)) continue;
                // A rock beside the trunk steals the axe swing.
                if (material == Item.Wood && obstacle.Tool == Item.Pick &&
                    (obstacle.Position-node.Position).sqrMagnitude < 2.4f*2.4f) { blocked = true; break; }
                var delta = obstacle.Position-position;
                delta.y = 0;
                float along = Vector3.Dot(delta,path.normalized);
                if (along <= 0 || along > path.magnitude-1.5f) continue;
                if ((delta-path.normalized*along).sqrMagnitude < 1) { blocked = true; break; }
            }
            if (blocked) continue;
            best = node;
            distance = path.sqrMagnitude;
        }
        if (best.Id == 0) throw new System.InvalidOperationException($"No reachable {material}");
        Debug.Log($"WALK {material} {best.Id} at {best.Position}");
        return best;
    }

    IEnumerator Approach(ResourceNode target)
    {
        float end = Time.unscaledTime+20;
        while (true)
        {
            Vector3 delta = target.Position-position;
            walk.Aim = Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            if (delta.sqrMagnitude <= 1.9f*1.9f) break;
            if (Time.unscaledTime > end)
                throw new System.InvalidOperationException($"Blocked approaching {target.Id} at {position} to {target.Position}");
            walk.Move = new Vector2(delta.x,delta.z).normalized;
            walk.Sprint = (byte)(slot == 1 && delta.sqrMagnitude > 2.4f*2.4f ? 1 : 0);
            yield return null;
        }
        walk.Move = Vector2.zero;
        walk.Sprint = 0;
        yield return null;
    }

    IEnumerator Scan()
    {
        float scanUntil = Time.unscaledTime+1.2f;
        while (Time.unscaledTime < scanUntil)
        {
            walk.Aim = Mathf.Repeat(Time.unscaledTime*160,360);
            yield return null;
        }
    }

    // Continue with the supplies actually collected by the two players, including
    // the first player's death bag. No grant or direct inventory mutation.
    IEnumerator Tools(WoodlandBagUI bag, WoodlandGathering field)
    {
        yield return Scan();
        IEnumerator Make(Item item)
        {
            int before = Count(bag.State,item);
            bag.Request(BagAction.Craft,(int)item);
            while (bag.State.Crafting != item) yield return null;
            if (item == Item.StoneTool)
            {
                Vector3 start = position;
                walk.Move = Vector2.up;
                walk.Sprint = 1;
                yield return new WaitForSeconds(.55f);
                bag.SetOpen(false);
                yield return new WaitForSeconds(.55f);
                walk.Move = Vector2.zero;
                walk.Sprint = 0;
                if ((position-start).sqrMagnitude < 4 || bag.State.Crafting != item)
                    throw new System.InvalidOperationException("Moving craft interrupted");
                yield return Capture(shot+".working.png");
            }
            while (bag.State.Crafting != Item.None) yield return null;
            if (Count(bag.State,item) != before+1) throw new System.InvalidOperationException($"Failed to make {item}");
            Debug.Log($"CRAFTED {item}");
        }

        IEnumerator GatherRoot(WoodlandBagUI bag, WoodlandGathering field)
        {
            int index = 0;
            while (bag.State.Slots[index].Kind != Item.Axe) index++;
            bag.Request(BagAction.Swap,index,3);
            bag.Request(BagAction.Select,0,3);
            while (bag.State.Slots[bag.State.Selected].Kind != Item.Axe) yield return null;
            ResourceNode root = default;
            float distance = float.MaxValue;
            foreach (var node in field.Nodes.Values)
            {
                if (!WoodlandRoots.IsRoot(node.Id)) continue;
                float span = (node.Position-position).sqrMagnitude;
                if (span >= distance) continue;
                root = node;
                distance = span;
            }
            if (root.Id == 0) throw new System.InvalidOperationException("No reachable root");
            yield return Approach(root);
            int before = Count(bag.State,Item.Wood);
            walk.Sprint = 0;
            float until = Time.unscaledTime+6;
            float nextSwing = 0;
            while (Count(bag.State,Item.Wood) == before || field.Nodes.ContainsKey(root.Id))
            {
                walk.Aim = Mathf.Atan2(root.Position.x-position.x,root.Position.z-position.z)*Mathf.Rad2Deg;
                if (Time.unscaledTime > until) throw new System.InvalidOperationException("Root harvest failed");
                if (Time.unscaledTime >= nextSwing)
                {
                    bag.Request(BagAction.Swing);
                    nextSwing = Time.unscaledTime+WoodlandInventory.StrikeInterval+.05f;
                }
                yield return null;
            }
            if (Count(bag.State,Item.Wood) != before+1)
                throw new System.InvalidOperationException("Root harvest failed");
            Debug.Log($"ROOT {root.Id} wood=1");
        }

        IEnumerator GatherSapling(WoodlandBagUI bag, WoodlandGathering field)
        {
            ResourceNode tree = default;
            float distance = float.MaxValue;
            foreach (var node in field.Nodes.Values)
            {
                if (!WoodlandSaplings.IsSapling(node.Id)) continue;
                float span = (node.Position-position).sqrMagnitude;
                if (span >= distance) continue;
                tree = node;
                distance = span;
            }
            if (tree.Id == 0) throw new System.InvalidOperationException("No reachable sapling");
            yield return Approach(tree);
            int fibre = Count(bag.State,Item.Fibre), branch = Count(bag.State,Item.Branch);
            for (int i=1; i<=WoodlandSaplings.Hits; i++)
            {
                walk.Sprint = 0;
                float until = Time.unscaledTime+6;
                float nextSwing = 0;
                while (Count(bag.State,Item.Fibre) == fibre+i-1)
                {
                    walk.Aim = Mathf.Atan2(tree.Position.x-position.x,tree.Position.z-position.z)*Mathf.Rad2Deg;
                    if (Time.unscaledTime > until) throw new System.InvalidOperationException("Sapling harvest failed");
                    if (Time.unscaledTime >= nextSwing)
                    {
                        bag.Request(BagAction.Swing);
                        nextSwing = Time.unscaledTime+WoodlandInventory.StrikeInterval+.05f;
                    }
                    yield return null;
                }
                if (Count(bag.State,Item.Fibre) != fibre+i || Count(bag.State,Item.Branch) != branch+i)
                    throw new System.InvalidOperationException("Sapling harvest failed");
                yield return new WaitForSeconds(WoodlandInventory.StrikeInterval+.05f);
                if (field.Nodes.ContainsKey(tree.Id) != (i<WoodlandSaplings.Hits))
                    throw new System.InvalidOperationException("Wrong sapling depletion");
            }
            Debug.Log($"SAPLING {tree.Id} fibre=2 branch=2");
        }

        IEnumerator Gather(Item tool, Item material, int hits,
            System.Collections.Generic.HashSet<int> skip = null)
        {
            gatherOk = false;
            yield return Scan();
            int index = 0;
            while (bag.State.Slots[index].Kind != tool) index++;
            bag.Request(BagAction.Swap,index,3);
            bag.Request(BagAction.Select,0,3);
            while (bag.State.Slots[bag.State.Selected].Kind != tool) yield return null;
            var node = Nearest(field,material,false,skip);
            yield return Approach(node);
            for (int i=1; i<=hits; i++)
            {
                int before = Count(bag.State,material);
                bool struck = false;
                for (int attempt=0; attempt<3 && !struck; attempt++)
                {
                    if (attempt > 0)
                    {
                        Vector3 delta = node.Position-position;
                        var side = new Vector2(-delta.z,delta.x).normalized*(attempt == 1 ? 1.2f : -1.2f);
                        yield return WalkTo(new Vector2(position.x,position.z)+side);
                        yield return Approach(node);
                    }
                    walk.Sprint = 0;
                    float until = Time.unscaledTime+6;
                    float nextSwing = 0;
                    while (Count(bag.State,material) == before)
                    {
                        walk.Aim = Mathf.Atan2(node.Position.x-position.x,node.Position.z-position.z)*Mathf.Rad2Deg;
                        if (Time.unscaledTime > until) break;
                        if (Time.unscaledTime >= nextSwing)
                        {
                            bag.Request(BagAction.Swing);
                            nextSwing = Time.unscaledTime+WoodlandInventory.StrikeInterval+.05f;
                        }
                        yield return null;
                    }
                    struck = Count(bag.State,material) != before;
                }
                if (!struck)
                {
                    if (skip == null)
                        throw new System.InvalidOperationException($"Harvest failed {material} {node.Id} at {position} looking {walk.Aim:F0}");
                    skip.Add(node.Id);
                    yield break;
                }
                if (Count(bag.State,material) != before+1) throw new System.InvalidOperationException("Wrong yield");
                yield return new WaitForSeconds(WoodlandInventory.StrikeInterval+.05f);
                if (field.Nodes.ContainsKey(node.Id) != (i<hits)) throw new System.InvalidOperationException("Wrong depletion");
            }
            gatherOk = true;
        }

        while (Count(bag.State,Item.Stone) < 4)
        {
            yield return Scan();
            var stone = Nearest(field,Item.Stone,true);
            yield return Approach(stone);
            walk.Sprint = 0;
            bag.Request(BagAction.Take,stone.Id);
            while (field.Nodes.ContainsKey(stone.Id)) yield return null;
        }
        bag.SetOpen(true);
        yield return new WaitForSeconds(.3f);
        yield return Capture(shot+".recipes.png");
        yield return Make(Item.StoneTool);
        yield return Make(Item.Handle);
        yield return Make(Item.Pick);
        yield return Gather(Item.Pick,Item.Stone,4);
        yield return Make(Item.Handle);
        yield return Make(Item.Axe);
        yield return GatherRoot(bag,field);
        yield return GatherSapling(bag,field);
        yield return Gather(Item.Axe,Item.Wood,5);
        if (Count(bag.State,Item.Stone) != 1 || Count(bag.State,Item.Wood) != 6 ||
            Count(bag.State,Item.StoneTool) != 1 || Count(bag.State,Item.Pick) != 1 || Count(bag.State,Item.Axe) != 1)
            throw new System.InvalidOperationException("Unexpected tool chain balance");
        Debug.Log("TOOLS moving=1 stone=1 wood=6 tools=3");
        // Return along the same clear paths after gathering the cabin timber.
        var route = new System.Collections.Generic.Stack<Vector3>();
        var skip = new System.Collections.Generic.HashSet<int>();
        for (int trip=0; trip<2; trip++)
        {
            int trees = trip == 0 ? 13 : 10;
            for (int i=0; i<trees; i++)
            {
                route.Push(position);
                yield return Gather(Item.Axe,Item.Wood,5,skip);
                if (!gatherOk) i--;
            }
            while (route.Count > 0)
            {
                var waypoint = route.Pop();
                yield return WalkTo(new Vector2(waypoint.x,waypoint.z));
            }
        }
        if (Count(bag.State,Item.Wood) < 121)
            throw new System.InvalidOperationException("Not enough cabin timber");
        yield return Gather(Item.Pick,Item.Stone,4);
        yield return Camp(bag,field);
    }

    IEnumerator WalkTo(Vector2 destination)
    {
        float end = Time.unscaledTime+30;
        Vector3 from = position;
        float stuck = 0;
        while (true)
        {
            var offset = destination-new Vector2(position.x,position.z);
            if (offset.magnitude < .16f) break;
            if (Time.unscaledTime>end) throw new System.InvalidOperationException($"Blocked at {position} to {destination}");
            walk.Move = Vector2.ClampMagnitude(offset,1);
            walk.Aim = Mathf.Atan2(offset.x,offset.y)*Mathf.Rad2Deg;
            walk.Sprint = (byte)(slot == 1 && offset.magnitude > 1.4f ? 1 : 0);
            if ((position-from).sqrMagnitude < .04f) stuck += Time.unscaledDeltaTime;
            else { stuck = 0; from = position; }
            if (stuck > .4f)
            {
                var side = new Vector2(-offset.y,offset.x).normalized;
                if (((int)(Time.unscaledTime*2)&1) == 0) side = -side;
                walk.Move = side;
            }
            yield return null;
        }
        walk.Move = Vector2.zero;
        walk.Sprint = 0;
        yield return new WaitForSeconds(.25f);
    }

    IEnumerator Camp(WoodlandBagUI bag, WoodlandGathering field)
    {
        var build = bag.Build;
        Vector2 center = new(0,spawns[0].z);
        Vector2 flag = center+Vector2.up*4;
        Vector2 fire = center+new Vector2(3.8f,.4f);
        Vector2 rival = flag+Vector2.up*7.5f;
        IEnumerator Expect(SiteRequest request, SiteResult expected)
        {
            build.Request(request);
            while (!build.Reply.HasValue) yield return null;
            Debug.Log($"BUILD slot={slot} {request.Action} {build.Reply}");
            if (build.Reply != expected)
                throw new System.InvalidOperationException($"Expected {expected}, received {build.Reply}");
        }
        SiteRequest Place(SiteKind kind, Vector2 point) => new() { Kind = kind, Point = point };
        SiteRequest Pay(int id) => new() { Action = SiteAction.Pay, Id = id };
        SiteRequest Use(int id) => new() { Action = SiteAction.Use, Id = id };
        SiteRequest Edit(int id, SiteAction action) => new() { Action = action, Id = id };
        const int first = WoodlandChest.Start;
        // POI chests and wrecks occupy the first site ids, so player builds start after them.
        float untilSites = Time.unscaledTime+5;
        while (siteShift == 0 && Time.unscaledTime < untilSites)
        {
            foreach (var site in build.Sites.Values)
                if (site.Data.Kind is SiteKind.Chest or SiteKind.RobotWreck)
                    siteShift = Mathf.Max(siteShift, site.Data.Id);
            if (siteShift > 0) break;
            yield return null;
        }
        int flagId = 1+siteShift, rivalId = 2+siteShift, fireId = 3+siteShift;
        int glassId = 13+siteShift, barsId = 14+siteShift, doorId = 15+siteShift;
        int barrelId = 27+siteShift, stairId = 28+siteShift, upperId = 29+siteShift;
        int bedId = 30+siteShift, porchId = 31+siteShift;
        SiteRequest door = new() { Action = SiteAction.Toggle, Id = doorId };

        if (slot == 0)
        {
            yield return WalkTo(flag+Vector2.up*3.5f);
            while (!build.Sites.ContainsKey(flagId) || build.Sites[flagId].Data.Complete) yield return null;
            yield return Capture(shot+".blueprint.png");
            yield return Expect(Pay(flagId),SiteResult.NotOwner);
            yield return Expect(new SiteRequest { Action = SiteAction.Cancel, Id = flagId },SiteResult.NotOwner);
            yield return Expect(Place(SiteKind.Flag,rival),SiteResult.Planned);
            while (!build.Sites[flagId].Data.Complete || build.Sites.ContainsKey(rivalId)) yield return null;
            if (build.Sites[flagId].Owner != 0 || build.Reply != SiteResult.Refunded)
                throw new System.InvalidOperationException("Wrong claim recipient");
            yield return Capture(shot+".flag.png");
            yield return Expect(Place(SiteKind.BonfireA,flag+Vector2.up*5),SiteResult.Outside);
            yield return Expect(Place(SiteKind.Flag,rival),SiteResult.Conflict);
            while (!build.Sites.ContainsKey(fireId) || !build.Sites[fireId].Data.Complete) yield return null;
            if (build.Sites[fireId].Owner != 0) throw new System.InvalidOperationException("Foreign fire ownership");
            yield return WalkTo(flag+new Vector2(-1.3f,3.5f));
            while (build.Sites[flagId].Data.Room == 0 || !build.Sites.ContainsKey(doorId) ||
                build.Sites[doorId].Data.Wall != WallState.Door) yield return null;
            if (build.Sites[glassId].Data.Wall != WallState.Glass || build.Sites[barsId].Data.Wall != WallState.Bars)
                throw new System.InvalidOperationException("Missing window inserts on peer");
            yield return Expect(Edit(doorId,SiteAction.RemoveInsert),SiteResult.NotOwner);
            Debug.Log("WALL guest=glass+bars remove=denied");
            yield return Expect(new SiteRequest { Action = SiteAction.Toggle, Id = doorId },SiteResult.NotOwner);
            yield return new WaitForSeconds(.35f);
            yield return Capture(shot+".camp.png");
            // Inspect corner joints from either side of a diagonal, at close zoom.
            foreach (int angle in new[] { 130, 135, 140, 225 })
            {
                view.SetOrbit(angle,WoodlandSight.MinZoom);
                yield return null;
                yield return Capture(shot+$".corner-{angle}.png");
            }
            Debug.Log("HOUSE slot=0 denied=door");
            while (!build.Sites.ContainsKey(barrelId) || !build.Sites[barrelId].Data.Complete) yield return null;
            yield return WalkTo(flag+Vector2.up*2.65f);
            yield return Expect(Use(barrelId),SiteResult.Obstructed);
            if (bag.State.Chest != 0 || bag.State.Slots.Length != first)
                throw new System.InvalidOperationException("Private contents visible through door");
            while (build.Sites[doorId].Data.Open == 0) yield return null;
            // The west-tile chest sits off the doorway, so the guest walks the north corridor inside.
            yield return WalkTo(flag+Vector2.up*1.1f);
            yield return WalkTo(flag+new Vector2(0f,1.45f));
            yield return WalkTo(flag+new Vector2(-2.05f,1.45f));
            yield return WalkTo(flag+new Vector2(-2.7f,.7f));
            yield return Expect(Use(barrelId),SiteResult.ChestOpened);
            if (bag.State.Chest != barrelId || bag.State.Slots[first].Kind != Item.Stone)
                throw new System.InvalidOperationException("Missing public chest contents");
            bag.Request(BagAction.Transfer,first);
            while (Count(bag.State,Item.Stone) != 5) yield return null;
            yield return WalkTo(flag+new Vector2(-2.05f,1.45f));
            yield return WalkTo(flag+new Vector2(0f,1.45f));
            yield return WalkTo(flag+Vector2.up*1.1f);
            yield return WalkTo(flag+Vector2.up*2.65f);
            while (bag.State.Chest != 0) yield return null;
            Debug.Log("CHEST guest=looted door=blocked revoked=1");
            // Look along the outside of the stairwell with a second wall above it.
            yield return WalkTo(flag+new Vector2(-3.4f,3.2f));
            view.SetOrbit(115,WoodlandSight.MinZoom);
            while (!build.Sites.ContainsKey(upperId) || !build.Sites[upperId].Data.Complete) yield return null;
            yield return Capture(shot+".stair-wall.png");
        }
        else
        {
            yield return WalkTo(center);
            build.SetOpen(true);
            if (build.HoldsFlag || build.OfferCount != 1 || !build.Choose(0) ||
                build.Picked != SiteKind.Flag || build.Choose(1))
                throw new System.InvalidOperationException("Build menu offered more than the flag");
            build.SetOpen(true);
            yield return WalkTo(center+Vector2.right*2);
            yield return Expect(Place(SiteKind.BonfireA,fire),SiteResult.Outside);
            yield return WalkTo(center);
            Vector3 parked = position;
            walk.Move = Vector2.right;
            yield return new WaitForSeconds(.2f);
            yield return Expect(Place(SiteKind.Flag,flag),SiteResult.Planned);
            walk.Move = Vector2.zero;
            if ((position-parked).sqrMagnitude < .04f)
                throw new System.InvalidOperationException("Flag was not placed while moving");
            while (!build.Sites.ContainsKey(flagId)) yield return null;
            if (build.Sites[flagId].Data.Complete || Count(bag.State,Item.Wood) != 121)
                throw new System.InvalidOperationException("Planning spent resources");
            if (!build.HoldsFlag || build.OfferCount != 10)
                throw new System.InvalidOperationException("Flag stayed on the build menu");
            if (!build.Choose(0) || build.OpenTab != BuildTab.Parts)
                throw new System.InvalidOperationException("Missing Rohbau after the flag");
            for (int i=0; i<build.OfferCount; i++)
            {
                if (!build.Choose(i) || build.Picked == SiteKind.Flag)
                    throw new System.InvalidOperationException("Flag stayed on the build menu");
                if (!build.Choose((int)BuildTab.Parts))
                    throw new System.InvalidOperationException("Missing Rohbau after the flag");
            }
            build.SetOpen(true);
            while (!build.Sites.ContainsKey(rivalId)) yield return null;
            if (Count(bag.State,Item.Fibre) < 3)
            {
                ResourceNode fibre = default;
                float distance = float.MaxValue;
                foreach (var node in field.Nodes.Values)
                {
                    if (node.Tool != Item.None || node.Yield.Kind != Item.Fibre) continue;
                    float x = Mathf.Abs(node.Position.x);
                    if (Mathf.Abs(x-3.4f)<.01f || Mathf.Abs(x-5.4f)<.01f) continue;
                    float span = (node.Position-position).sqrMagnitude;
                    if (span >= distance) continue;
                    fibre = node;
                    distance = span;
                }
                if (fibre.Id == 0) throw new System.InvalidOperationException("Missing flag fibres");
                yield return Approach(fibre);
                bag.Request(BagAction.Take,fibre.Id);
                while (field.Nodes.ContainsKey(fibre.Id)) yield return null;
                yield return WalkTo(center);
            }
            parked = position;
            walk.Move = Vector2.left;
            yield return new WaitForSeconds(.15f);
            yield return Expect(Pay(flagId),SiteResult.Completed);
            walk.Move = Vector2.zero;
            if ((position-parked).sqrMagnitude < .01f)
                throw new System.InvalidOperationException("Payment did not happen while moving");
            while (!build.Sites[flagId].Data.Complete || build.Sites.ContainsKey(rivalId)) yield return null;
            yield return new WaitForSeconds(.4f);
            foreach (var node in field.Nodes.Values)
                if (node.Tool == Item.None && node.Loot == 0 && build.Sites[flagId].Data.Covers(node.Position))
                    throw new System.InvalidOperationException("Find stayed under the finished foundation");
            Debug.Log("COVER flag=clear");
            yield return WalkTo(center+Vector2.right*2);
            yield return Expect(Place(SiteKind.BonfireA,fire),SiteResult.Planned);
            while (!build.Sites.ContainsKey(fireId)) yield return null;
            yield return Expect(Pay(fireId),SiteResult.Completed);
            while (!build.Sites[fireId].Data.Complete) yield return null;
            if (build.Sites[flagId].Owner != 1 || Count(bag.State,Item.Wood) != 111 || Count(bag.State,Item.Stone) != 5)
                throw new System.InvalidOperationException("Wrong camp material balance");
            IEnumerator CollectFibre(float x)
            {
                ResourceNode plant = default;
                foreach (var node in field.Nodes.Values)
                    if (node.Tool == Item.None && node.Yield.Kind == Item.Fibre && Mathf.Abs(node.Position.x-x)<.01f &&
                        Mathf.Abs(node.Position.z-center.y)<7) { plant = node; break; }
                if (plant.Id == 0) throw new System.InvalidOperationException("Missing bedroll fibres");
                yield return Approach(plant);
                bag.Request(BagAction.Take,plant.Id);
                while (field.Nodes.ContainsKey(plant.Id)) yield return null;
            }
            // Collect the reserved plants before the west floors cover them.
            yield return CollectFibre(-3.4f);
            yield return CollectFibre(-5.4f);
            yield return CollectFibre(5.4f);
            IEnumerator Floor(int id, Vector2 point)
            {
                yield return WalkTo(point);
                yield return Expect(Place(SiteKind.Floor,point),SiteResult.Planned);
                while (!build.Sites.ContainsKey(id)) yield return null;
                if (build.Sites[flagId].Data.Room != 0) throw new System.InvalidOperationException("Premature roof");
                yield return Expect(Pay(id),SiteResult.Completed);
                while (!build.Sites[id].Data.Complete) yield return null;
            }
            IEnumerator Part(int id, SiteKind kind, Vector2 point)
            {
                yield return Expect(Place(kind,point),SiteResult.Planned);
                while (!build.Sites.ContainsKey(id)) yield return null;
                if (build.Sites[flagId].Data.Room != 0) throw new System.InvalidOperationException("Premature roof");
                yield return Expect(Pay(id),SiteResult.Completed);
                while (!build.Sites[id].Data.Complete) yield return null;
            }
            float tile = WoodlandGrid.Size, outer = WoodlandGrid.LegacySize/2;
            int next = 4+siteShift;
            foreach (var cell in new[] {
                new Vector2(tile,0), new Vector2(-tile,0), new Vector2(0,tile), new Vector2(0,-tile),
                new Vector2(tile,tile), new Vector2(tile,-tile), new Vector2(-tile,tile), new Vector2(-tile,-tile),
                new Vector2(-2*tile,0) })
            {
                yield return WalkTo(flag+cell);
                yield return Floor(next++,flag+cell);
            }
            yield return WalkTo(flag+Vector2.left*(2*tile+1.1f));
            yield return Part(next,SiteKind.Wall,flag+Vector2.left*(2*tile+WoodlandGrid.Half));
            int glass = next++;
            yield return Expect(Edit(glass,SiteAction.FitGlass),SiteResult.NeedWindow);
            yield return Expect(Place(SiteKind.WallWindow,flag+Vector2.left*(2*tile+WoodlandGrid.Half)),SiteResult.WallChanged);
            while (build.Sites[glass].Data.Wall != WallState.Window) yield return null;
            yield return Expect(Edit(glass,SiteAction.FitGlass),SiteResult.WallChanged);
            yield return WalkTo(flag+Vector2.right*(outer+.85f));
            yield return Expect(Place(SiteKind.WallWindow,flag+Vector2.right*outer),SiteResult.Planned);
            int bars = next++;
            while (!build.Sites.ContainsKey(bars)) yield return null;
            if (build.Sites[flagId].Data.Room != 0) throw new System.InvalidOperationException("Premature roof");
            yield return Expect(Pay(bars),SiteResult.Completed);
            while (!build.Sites[bars].Data.Complete) yield return null;
            if (build.Sites[bars].Data.Wall != WallState.Window)
                throw new System.InvalidOperationException("Window wall missing its opening");
            yield return Expect(Edit(bars,SiteAction.FitBars),SiteResult.WallChanged);
            yield return WalkTo(flag+new Vector2(1.1f,outer+1.5f));
            yield return Part(next,SiteKind.Wall,flag+Vector2.up*outer);
            int entry = next++;
            foreach (var wall in new[] {
                flag+new Vector2(-tile,outer), flag+new Vector2(tile,outer),
                flag+new Vector2(-tile,-outer), flag+new Vector2(0,-outer), flag+new Vector2(tile,-outer),
                flag+new Vector2(outer,tile), flag+new Vector2(outer,-tile),
                flag+new Vector2(-outer,tile), flag+new Vector2(-outer,-tile),
                flag+new Vector2(-2*tile,WoodlandGrid.Half), flag+new Vector2(-2*tile,-WoodlandGrid.Half) })
            {
                yield return WalkTo(wall+(wall-flag).normalized*.9f);
                yield return Part(next++,SiteKind.Wall,wall);
            }
            while (build.Sites[flagId].Data.Room == 0) yield return null;
            if (Count(bag.State,Item.Wood) != 24) throw new System.InvalidOperationException("Building spent wood");
            yield return WalkTo(flag+new Vector2(1.1f,outer+1.5f));
            yield return Expect(Place(SiteKind.WallWindow,flag+Vector2.up*outer),SiteResult.WallChanged);
            while (build.Sites[entry].Data.Wall != WallState.Window) yield return null;
            yield return Expect(Edit(entry,SiteAction.FitGlass),SiteResult.WallChanged);
            yield return Expect(Edit(entry,SiteAction.RemoveInsert),SiteResult.WallChanged);
            yield return Expect(Place(SiteKind.Wall,flag+Vector2.up*outer),SiteResult.WallChanged);
            while (build.Sites[entry].Data.Wall != WallState.Solid) yield return null;
            if (Count(bag.State,Item.Wood) != 24) throw new System.InvalidOperationException("Repair spent wood");
            yield return Expect(Place(SiteKind.WallDoor,flag+Vector2.up*outer),SiteResult.WallChanged);
            while (build.Sites[entry].Data.Wall != WallState.Doorway) yield return null;
            view.SetOrbit(145,WoodlandSight.MinZoom);
            yield return new WaitForSeconds(.45f);
            yield return Capture(shot+".categories.png");
            // Walk both levels through the same slots as clicks and digit keys.
            foreach (BuildTab tab in System.Enum.GetValues(typeof(BuildTab)))
            {
                if (!build.Choose((int)tab)) throw new System.InvalidOperationException($"Missing category: {tab}");
                int count = build.OfferCount;
                for (int i=count; i<9; i++)
                    if (build.Choose(i)) throw new System.InvalidOperationException($"Unexpected build slot: {tab} / {i+1}");
                yield return null;
                yield return Capture(shot+$".build-{tab}.png");
                if (!build.Choose(9)) throw new System.InvalidOperationException($"Missing back button: {tab}");
                for (int i=0; i<count; i++)
                {
                    if (!build.Choose((int)tab) || build.OpenTab != tab || build.HasSelection)
                        throw new System.InvalidOperationException($"Failed to reopen category: {tab}");
                    if (!build.Choose(i) || !build.Open || build.OpenTab.HasValue || !build.HasSelection)
                        throw new System.InvalidOperationException($"Expected active tool with collapsed menu: {tab} / {i+1} offers={build.OfferCount}");
                    if (build.Picked == SiteKind.Flag)
                        throw new System.InvalidOperationException("Flag stayed on the build menu");
                }
            }
            build.Choose((int)BuildTab.Walls);
            build.Choose(0); // Tür einsetzen
            yield return null;
            yield return Capture(shot+".opening.png");
            yield return Expect(Edit(doorId,SiteAction.FitDoor),SiteResult.WallChanged);
            Debug.Log("WALL place=1 replace=1 inserts=3");
            yield return new WaitForSeconds(1);
            yield return Capture(shot+".building.png");
            build.SetOpen(false);
            yield return Expect(new SiteRequest { Action = SiteAction.Toggle, Id = doorId },SiteResult.Opened);
            yield return WalkTo(flag+Vector2.up*3.4f);
            yield return WalkTo(flag+Vector2.up*1.1f);
            yield return Expect(new SiteRequest { Action = SiteAction.Toggle, Id = doorId },SiteResult.Closed);
            yield return new WaitForSeconds(.4f);
            yield return Capture(shot+".inside.png");
            Debug.Log("HOUSE slot=1 wood=24 roof=free door=passed");
            // Keep the chest as an unpaid plan on the west tile so the stair field stays clear.
            yield return WalkTo(flag+Vector2.left*3.1f);
            yield return Expect(Place(SiteKind.WoodBarrel,flag+new Vector2(-2.9f,.7f)),SiteResult.Planned);
            while (!build.Sites.ContainsKey(barrelId)) yield return null;
            yield return WalkTo(flag+new Vector2(.85f,.15f));
            var stair = Place(SiteKind.TurnStair,flag);
            stair.Rotation = 6;
            yield return Expect(stair,SiteResult.Planned);
            while (!build.Sites.ContainsKey(stairId)) yield return null;
            yield return Expect(Pay(stairId),SiteResult.Completed);
            float ground = build.Sites[flagId].Data.Point.y;
            view.SetOrbit(135,WoodlandSight.MinZoom);
            yield return new WaitForSeconds(.4f);
            yield return Capture(shot+".stairs.png");
            yield return WalkTo(flag+new Vector2(.08f,.49f));
            yield return WalkTo(flag+new Vector2(0f,.62f));
            yield return WalkTo(flag+new Vector2(.55f,.10f));
            yield return WalkTo(flag+new Vector2(1.50f,.08f));
            yield return WalkTo(flag+new Vector2(1.53f,-1.3f));
            var corner = flag+new Vector2(-1.3f,-1.3f);
            var top = flag+new Vector2(-1.3f,1.49f);
            yield return WalkTo(corner);
            yield return WalkTo(top);
            if (Mathf.Abs(position.y-ground-WoodlandStairs.Rise)>.15f)
                throw new System.InvalidOperationException($"Missed upper landing: {position}");
            yield return WalkTo(flag+new Vector2(-.1f,1.48f));
            yield return WalkTo(flag+new Vector2(-.1f,.25f));
            yield return Expect(Place(SiteKind.Wall,flag+Vector2.left*2),SiteResult.Planned);
            while (!build.Sites.ContainsKey(upperId)) yield return null;
            yield return Expect(Pay(upperId),SiteResult.Completed);
            if (build.Sites[upperId].Data.Level != 1) throw new System.InvalidOperationException("Wall on wrong floor");
            var bed = flag+new Vector2(1.12f,.56f);
            yield return Expect(Place(SiteKind.Bed,bed),SiteResult.Planned);
            while (!build.Sites.ContainsKey(bedId)) yield return null;
            yield return Expect(Pay(bedId),SiteResult.Completed);
            if (bag.State.Bed != bedId || Count(bag.State,Item.Wood) != 13)
                throw new System.InvalidOperationException("Wrong furnishing balance or active bed");
            var spawn = build.Sites[bedId].Data.Point;
            view.SetOrbit(15,WoodlandSight.MinZoom);
            yield return new WaitForSeconds(.4f);
            yield return Capture(shot+".upper.png");
            yield return WalkTo(flag+new Vector2(-.1f,1.45f));
            yield return WalkTo(top);
            yield return WalkTo(corner);
            yield return WalkTo(flag+new Vector2(1.5f,-1.3f));
            if (Mathf.Abs(position.y-ground)>.15f) throw new System.InvalidOperationException("Missed staircase descent");
            Debug.Log("STAIRS up=1 down=1 upperWall=1");
            // Leave the stair foot along the open east and north sides, then enter the west tile.
            yield return WalkTo(flag+new Vector2(1.5f,1.45f));
            yield return WalkTo(flag+new Vector2(-2.4f,1.45f));
            yield return WalkTo(flag+new Vector2(-2.9f,.7f));
            yield return Expect(Pay(barrelId),SiteResult.Completed);
            view.SetOrbit(0,WoodlandSight.MinZoom);
            yield return new WaitForSeconds(.5f);
            yield return Capture(shot+".furnished.png");
            yield return Expect(Use(barrelId),SiteResult.ChestOpened);
            for (int i=0; i<WoodlandInventory.Size; i++)
                if (bag.State.Slots[i].Kind == Item.Stone) bag.Request(BagAction.Transfer,i);
            while (bag.State.Slots[first].Kind != Item.Stone) yield return null;
            yield return new WaitForSeconds(1.5f);
            yield return Capture(shot+".chest.png");
            yield return Expect(door,SiteResult.Opened);
            while (bag.State.Slots[first].Count != 0) yield return null;
            bag.SetOpen(false);
            float untilGuest = Time.unscaledTime+20;
            while (peer.z < flag.y+2.3f)
            {
                if (Time.unscaledTime > untilGuest)
                    throw new System.InvalidOperationException($"Guest stayed inside at {peer}");
                yield return null;
            }
            float untilClose = Time.unscaledTime+8;
            SiteResult closed;
            do
            {
                build.Request(door);
                while (!build.Reply.HasValue) yield return null;
                closed = build.Reply.Value;
                Debug.Log($"BUILD slot={slot} Toggle {closed}");
                if (closed == SiteResult.Closed) break;
                if (closed != SiteResult.Blocked)
                    throw new System.InvalidOperationException($"Expected Closed, received {closed}");
                yield return null;
            } while (Time.unscaledTime < untilClose);
            if (closed != SiteResult.Closed)
                throw new System.InvalidOperationException($"Expected Closed, received {closed}");
            bag.Request(BagAction.Select,0,0);
            walk.Move = Vector2.right;
            walk.Sprint = 1;
            while (!bag.Hud.Dead) yield return null;
            walk.Move = Vector2.zero;
            walk.Sprint = 0;
            yield return Capture(shot+".bed-death.png");
            bag.Request(BagAction.Respawn);
            float untilSpawn = Time.unscaledTime+8;
            while (bag.Hud.Dead || Vector2.Distance(new Vector2(position.x,position.z),new Vector2(spawn.x,spawn.z)) > .2f)
            {
                if (Time.unscaledTime > untilSpawn)
                    throw new System.InvalidOperationException($"Bed respawn failed dead={bag.Hud.Dead} at {position} bed={spawn}");
                yield return null;
            }
            yield return new WaitForSeconds(.4f);
            if (Mathf.Abs(position.y-ground-WoodlandStairs.Rise)>.4f)
                throw new System.InvalidOperationException($"Respawn on wrong floor at {position}");
            yield return Capture(shot+".bed-spawn.png");
            Debug.Log("CHEST owner=synced bed=respawned");
            // Respawn empties the hands. Recover the death bag before paying the porch floor.
            yield return WalkTo(flag+new Vector2(-.1f,.25f));
            yield return WalkTo(flag+new Vector2(-.1f,1.45f));
            yield return WalkTo(top);
            yield return WalkTo(corner);
            yield return WalkTo(flag+new Vector2(1.5f,-1.3f));
            if (Mathf.Abs(position.y-ground)>.15f)
                throw new System.InvalidOperationException($"Missed staircase descent after respawn at {position}");
            ResourceNode remains = default;
            float untilBag = Time.unscaledTime+4;
            while (remains.Id == 0)
            {
                foreach (var node in field.Nodes.Values)
                    if (node.Loot != 0) { remains = node; break; }
                if (remains.Id != 0) break;
                if (Time.unscaledTime > untilBag)
                    throw new System.InvalidOperationException("Missing death bag after bed respawn");
                walk.Aim = Mathf.DeltaAngle(0,Mathf.Repeat(Time.unscaledTime*160,360));
                yield return null;
            }
            float untilApproach = Time.unscaledTime+8;
            while ((remains.Position-position).sqrMagnitude > 1.9f*1.9f)
            {
                if (Time.unscaledTime > untilApproach)
                    throw new System.InvalidOperationException($"Blocked at {position} to bag {remains.Position}");
                Vector3 delta = remains.Position-position;
                walk.Move = new Vector2(delta.x,delta.z).normalized;
                walk.Aim = Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                walk.Sprint = (byte)(delta.sqrMagnitude > 2.4f*2.4f ? 1 : 0);
                yield return null;
            }
            walk.Move = Vector2.zero;
            walk.Sprint = 0;
            bag.Request(BagAction.Take,remains.Id);
            float untilLoot = Time.unscaledTime+4;
            while (field.Nodes.ContainsKey(remains.Id))
            {
                if (Time.unscaledTime > untilLoot) throw new System.InvalidOperationException("Death bag stayed after bed respawn");
                yield return null;
            }
            if (build.Sites[doorId].Data.Open == 0)
            {
                var toward = build.Sites[doorId].Data.Point-position;
                walk.Aim = Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg;
                yield return Expect(door,SiteResult.Opened);
            }
            yield return WalkTo(flag+new Vector2(.85f,.15f));
            yield return WalkTo(flag+Vector2.up*1.1f);
            yield return WalkTo(flag+new Vector2(-1.3f,1.1f));
            yield return WalkTo(flag+Vector2.up*1.1f);
            yield return WalkTo(flag+Vector2.up*3.4f);
            // The first entry was from bare ground. Now put a floor on both sides of the door.
            yield return Expect(Place(SiteKind.Floor,flag+Vector2.up*(WoodlandGrid.LegacySize/2+WoodlandGrid.Size)),SiteResult.Planned);
            while (!build.Sites.ContainsKey(porchId)) yield return null;
            yield return Expect(Pay(porchId),SiteResult.Completed);
        }
        Debug.Log($"CAMP slot={slot} flag=1 fire=3");
        yield return Night(bag,field);
        Finish();
    }

    IEnumerator Night(WoodlandBagUI bag, WoodlandGathering field)
    {
        Vector2 flag = new Vector2(0,spawns[0].z)+Vector2.up*4;
        if (slot == 1)
        {
            float ground = bag.Build.Sites[1+siteShift].Data.Point.y;
            if (position.y > ground+1.5f)
            {
                yield return WalkTo(flag+new Vector2(-.1f,.25f));
                yield return WalkTo(flag+new Vector2(-.1f,1.45f));
                yield return WalkTo(flag+new Vector2(-1.3f,1.49f));
                yield return WalkTo(flag+new Vector2(-1.3f,-1.3f));
                yield return WalkTo(flag+new Vector2(1.5f,-1.3f));
                if (position.y > ground+1.5f)
                    throw new System.InvalidOperationException($"Still upstairs at {position}");
            }
            yield return WalkTo(flag+Vector2.up*1.1f);
            if (bag.Build.Sites.TryGetValue(15+siteShift,out var entry) && entry.Data.Open == 0)
            {
                bag.Build.Request(new SiteRequest { Action = SiteAction.Toggle, Id = 15+siteShift });
                float untilOpen = Time.unscaledTime+4;
                while (bag.Build.Sites[15+siteShift].Data.Open == 0)
                {
                    if (Time.unscaledTime > untilOpen) throw new System.InvalidOperationException("Door stayed closed");
                    yield return null;
                }
            }
            yield return WalkTo(flag+Vector2.up*3.4f);
            yield return WalkTo(flag+Vector2.up*1.1f);
            yield return WalkTo(flag+Vector2.up*3.4f);
            Debug.Log("HOUSE shared doorway passed both ways");
            yield return WalkTo(flag+new Vector2(1.1f,3.5f));
            bag.SetOpen(true);
            if (Count(bag.State,Item.Branch) < 1)
            {
                var branch = Nearest(field,Item.Branch);
                bag.SetOpen(false);
                yield return Approach(branch);
                bag.Request(BagAction.Take,branch.Id);
                while (field.Nodes.ContainsKey(branch.Id)) yield return null;
                bag.SetOpen(true);
            }
            if (Count(bag.State,Item.Fibre) < 1)
            {
                var fibre = Nearest(field,Item.Fibre);
                bag.SetOpen(false);
                yield return Approach(fibre);
                bag.Request(BagAction.Take,fibre.Id);
                while (field.Nodes.ContainsKey(fibre.Id)) yield return null;
                bag.SetOpen(true);
            }
            bag.Request(BagAction.Craft,(int)Item.Torch);
            while (bag.State.Crafting != Item.Torch) yield return null;
            while (bag.State.Crafting != Item.None) yield return null;
            if (Count(bag.State,Item.Torch) != 1) throw new System.InvalidOperationException("Failed to make torch");
            int torch = 0;
            for (int i=0; i<WoodlandInventory.Size; i++)
                if (bag.State.Slots[i].Kind == Item.Torch) torch = i;
            bag.Request(BagAction.Swap,torch,4);
            bag.Request(BagAction.Select,0,4);
            while (bag.State.Slots[bag.State.Selected].Kind != Item.Torch) yield return null;
            bag.SetOpen(false);
            if (bag.Build.Sites.TryGetValue(15+siteShift,out var exit) && exit.Data.Open == 0)
            {
                bag.Build.Request(new SiteRequest { Action = SiteAction.Toggle, Id = 15+siteShift });
                float untilExit = Time.unscaledTime+4;
                while (bag.Build.Sites[15+siteShift].Data.Open == 0)
                {
                    if (Time.unscaledTime > untilExit) throw new System.InvalidOperationException("Door stayed closed");
                    yield return null;
                }
            }
            yield return WalkTo(flag+Vector2.up*3.4f);
            yield return WalkTo(flag+new Vector2(5.6f,3.5f));
            yield return WalkTo(flag+new Vector2(5.6f,0));
            var hearth = bag.Build.Sites[3+siteShift].Data.Point;
            yield return WalkTo(new Vector2(hearth.x,hearth.z)+Vector2.left*1.2f);
            bag.Build.Request(new SiteRequest { Action = SiteAction.Use, Id = 3+siteShift });
            float untilHearth = Time.unscaledTime+4;
            while (bag.State.Chest != 3+siteShift)
            {
                if (Time.unscaledTime > untilHearth) throw new System.InvalidOperationException("Campfire stayed closed");
                yield return null;
            }
            int wood = -1;
            for (int i=0; i<WoodlandInventory.Size; i++)
                if (bag.State.Slots[i].Kind == Item.Wood) wood = i;
            if (wood < 0) throw new System.InvalidOperationException("Missing wood for the campfire");
            bag.Request(BagAction.Transfer,wood);
            int fuel = WoodlandChest.Start+WoodlandHearth.Fuel;
            float untilFuel = Time.unscaledTime+4;
            while (bag.State.Slots.Length <= fuel || bag.State.Slots[fuel].Kind != Item.Wood)
            {
                if (Time.unscaledTime > untilFuel) throw new System.InvalidOperationException("Campfire fuel stayed empty");
                yield return null;
            }
            bag.Build.Request(new SiteRequest { Action = SiteAction.Toggle, Id = 3+siteShift });
            float untilLit = Time.unscaledTime+4;
            while (bag.Build.Sites[3+siteShift].Data.Open == 0)
            {
                if (Time.unscaledTime > untilLit) throw new System.InvalidOperationException("Campfire stayed cold");
                yield return null;
            }
            bag.SetOpen(false);
            Debug.Log("HEARTH fuel=1 lit=1");
        }
        if (slot == 1) NeedNightSkip = true;
        float until = Time.unscaledTime+(slot == 1 ? 4 : 120);
        while (view.Night < .95f)
        {
            if (Time.unscaledTime > until) throw new System.InvalidOperationException("Night did not start");
            yield return null;
        }
        yield return new WaitForSeconds(.6f);
        view.SetOrbit(slot == 1 ? 334 : 154, slot == 1 ? WoodlandSight.MaxZoom : 31);
        yield return new WaitForSeconds(.35f);
        yield return Capture(shot+".night.png");
        if (slot == 1) yield return Capture(shot+".torch.png");
        float scanUntil = Time.unscaledTime+2.4f;
        while (Time.unscaledTime < scanUntil)
        {
            walk.Aim = Mathf.Repeat(Time.unscaledTime*160,360);
            yield return null;
        }
        float day = WoodlandSight.ItemRadius((float)Screen.width/Screen.height);
        float night = WoodlandSight.NightRange(day,view.Night);
        float furthest = 0;
        Vector3 fire = default;
        bool haveFire = false;
        foreach (var site in bag.Build.Sites.Values)
            if (WoodlandBuildCatalog.Lit(site.Data)) { fire = site.Data.Point; haveFire = true; }
        foreach (var node in field.Nodes.Values)
        {
            if (node.Tool != Item.None) continue;
            Vector3 offset = node.Position-position;
            offset.y = 0;
            furthest = Mathf.Max(furthest,offset.magnitude);
            bool lit = haveFire && WoodlandSight.Lit(node.Position,fire,WoodlandSight.FireLight);
            if (offset.magnitude > night+8 && offset.magnitude <= day && !lit)
                throw new System.InvalidOperationException("Unlit night item stayed visible");
        }
        if (furthest > day) throw new System.InvalidOperationException("Night item exceeded day range");
        Debug.Log($"NIGHT slot={slot} night=1 furthest={furthest:F1} torch={Count(bag.State,Item.Torch)}");
    }

    static IEnumerator Capture(string path)
    {
        yield return new WaitForEndOfFrame();
        var texture = ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(path,texture.EncodeToPNG());
        Object.Destroy(texture);
    }
}
