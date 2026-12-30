using System.Collections.Generic;
using UnityEngine;

// The dedicated server owns the solid geometry. Plans never block movement.
sealed class WoodlandStructures
{
    readonly Transform root = new GameObject("Built structures").transform;
    readonly Dictionary<int,BoxCollider> doors = new();
    readonly Dictionary<int,GameObject> furniture = new();
    readonly Dictionary<int,GameObject> decks = new();
    readonly Dictionary<int,GameObject> solids = new();
    readonly List<Collider> sight = new();
    readonly WoodlandWorld world;

    public WoodlandStructures(WoodlandWorld world) => this.world = world;

    public bool Free(SiteData data)
    {
        if (!world.Fits(data)) return false;
        if (data.Walkway || data.Ladder)
        {
            var half = data.Ladder ? new Vector3(.32f,1.05f,.28f) : new Vector3(data.Footprint.x,1.05f,data.Footprint.y);
            foreach (var hit in Physics.OverlapBox(data.Point+Vector3.up*1.05f,half,data.Basis))
                if (hit is not (TerrainCollider or CharacterController) && !hit.transform.IsChildOf(root)) return false;
            return true;
        }
        if (data.Stair)
        {
            bool Clear(Vector3 center, Vector3 half, Quaternion rotation)
            {
                foreach (var hit in Physics.OverlapBox(data.Point+data.Basis*center,half,data.Basis*rotation))
                    if (hit is not (TerrainCollider or CharacterController) && !hit.transform.IsChildOf(root)) return false;
                return true;
            }
            float width = data.WalkStair ? WoodlandWalkway.StairWidth : WoodlandStairs.Width;
            foreach (var run in data.WalkStair ? WoodlandWalkway.StairFlights(data) : WoodlandStairs.Flights(data.Kind))
            {
                float length = Vector3.ProjectOnPlane(run.End-run.Start,Vector3.up).magnitude;
                var middle = (run.Start+run.End)/2;
                middle.y = 1.6f;
                if (!Clear(middle,new(width/2,1.6f,length/2),run.Rotation)) return false;
            }
            var landing = data.WalkStair ? WoodlandWalkway.StairLanding(data) : WoodlandStairs.Landing(data.Kind);
            return Clear(new(landing.center.x,1.6f,landing.center.z),
                new(landing.extents.x,1.6f,landing.extents.z),Quaternion.identity);
        }
        var extents = data.Floor ? new Vector3(WoodlandGrid.Half,1.6f,WoodlandGrid.Half) :
            data.Furniture ? new Vector3(data.Footprint.x,Mathf.Max(.95f,WoodlandBuildCatalog.Height(data)/2),data.Footprint.y) :
            data.Edge ? new Vector3(WoodlandGrid.Half,1.4f,.12f) : new Vector3(.58f,.8f,.58f);
        foreach (var hit in Physics.OverlapBox(data.Point+Vector3.up*.8f,extents,data.Basis))
        {
            // Shared edges and floor contacts are validated in grid coordinates.
            if (hit is TerrainCollider or CharacterController || hit.transform.IsChildOf(root)) continue;
            // A rock or trunk beside the footprint must not seal the next floor or wall.
            var obstacle = hit is CapsuleCollider capsule ? hit.transform.TransformPoint(capsule.center) : hit.bounds.center;
            if ((data.Floor || data.Edge) && !data.ObstacleBlocks(obstacle)) continue;
            return false;
        }
        return true;
    }

    public static Vector3 Aim(SiteData item)
    {
        float height = item.Edge || item.Gate ? 1.2f :
            item.Floor ? .25f :
            item.Stair ? 1.1f :
            item.Walkway || item.Ladder ? 1.35f :
            item.Furniture || item.Kind == SiteKind.Fire
                ? Mathf.Clamp(WoodlandBuildCatalog.Height(item)*.55f,.22f,1.15f) : .7f;
        return item.Point+Vector3.up*height;
    }

    public static bool Clear(Vector3 player, Vector3 target, Vector3 ignoreAt = default, bool ignore = false)
    {
        var start = player+Vector3.up*1.05f;
        var path = target-start;
        float span = path.magnitude;
        if (span < .04f) return true;
        // Stop short of the destination so the target surface itself is not a wall.
        float reach = Mathf.Max(.02f,span-.08f);
        foreach (var hit in Physics.RaycastAll(start,path/span,reach,~0,QueryTriggerInteraction.Ignore))
        {
            if (hit.collider is CharacterController or TerrainCollider) continue;
            if (StandingOn(hit.collider,player)) continue;
            if (ignore && Owns(hit.collider.transform,ignoreAt)) continue;
            return false;
        }
        return true;
    }

    // The slab underfoot must not hide a find beside the foundation or a piece on the same storey.
    static bool StandingOn(Collider hit, Vector3 player)
    {
        var bounds = hit.bounds;
        if (bounds.max.y > player.y+.22f || bounds.max.y < player.y-.35f) return false;
        return player.x >= bounds.min.x-.05f && player.x <= bounds.max.x+.05f &&
            player.z >= bounds.min.z-.05f && player.z <= bounds.max.z+.05f;
    }

    static bool Owns(Transform hit, Vector3 point)
    {
        for (var node = hit; node != null && node.name != "Built structures"; node = node.parent)
            if ((node.position-point).sqrMagnitude < .0001f) return true;
        return false;
    }

    public static bool Sees(Vector3 player, SiteData item) => Clear(player,Aim(item),item.Point,true);

    // Upgrading an accessible stair's own foundation is a structural edit;
    // the stair above it must not prevent that edit. Other walls/obstacles
    // still block visibility, and normal demolition/use stays unchanged.
    public static bool SeesUpgrade(Vector3 player,WoodlandSites.Site site,
        IEnumerable<WoodlandSites.Site> nearby)
    {
        var item = site.Data;
        if (Sees(player,item)) return true;
        if (item.Kind is not (SiteKind.Flag or SiteKind.Floor)) return false;
        foreach (var stair in nearby)
            if (stair.Owner == site.Owner && WoodlandSites.HostsStair(item,stair.Data) && Sees(player,stair.Data))
                return true;
        // The middle may be covered by furniture or a stair: exposed edges
        // are valid upgrade targets as well.
        foreach (float x in new[] { -.85f,.85f })
        foreach (float z in new[] { -.85f,.85f })
        {
            var point = item.Point+item.Basis*new Vector3(item.Footprint.x*x,.05f,item.Footprint.y*z);
            if ((point-player).sqrMagnitude <= WoodlandSites.Reach*WoodlandSites.Reach &&
                Clear(player,point,item.Point,true)) return true;
        }
        return false;
    }

    // Vision ignores terrain, trunks and rocks. Floors underfoot stay walkable cover, not a wall.
    public bool OpenView(Vector3 eye, Vector3 feet, Vector3 target)
    {
        if (!world.PoiOpenView(eye,target)) return false;
        var path = target-eye;
        float span = path.magnitude;
        if (span < .04f) return true;
        float reach = Mathf.Max(.02f,span-.08f);
        var ray = new Ray(eye,path/span);
        foreach (var hit in sight)
        {
            if (!hit || !hit.enabled) continue;
            if (!hit.Raycast(ray,out _,reach)) continue;
            if (StandingOn(hit,feet)) continue;
            return false;
        }
        return true;
    }

    void RememberSight()
    {
        sight.Clear();
        foreach (var go in solids.Values)
        {
            if (!go) continue;
            foreach (var hit in go.GetComponentsInChildren<Collider>(true))
                sight.Add(hit);
        }
    }

    public static bool Reachable(Vector3 player, SiteData item)
    {
        if (item.DistanceSquared(player) > WoodlandSites.Reach*WoodlandSites.Reach) return false;
        return Sees(player,item);
    }

    public static bool SpawnClear(Vector3 point) =>
        !Physics.CheckCapsule(point+Vector3.up*.32f,point+Vector3.up*1.54f,.31f);

    // The sleeping bag is taller than the capsule inset, so the bed itself must not block its spawn.
    public bool BedSpawnClear(SiteData bed)
    {
        float lift = Mathf.Max(.12f,WoodlandBuildCatalog.Get(bed.Kind).Height+.04f);
        var point = bed.Point+Vector3.up*lift;
        furniture.TryGetValue(bed.Id,out var self);
        foreach (var hit in Physics.OverlapCapsule(point+Vector3.up*.32f,point+Vector3.up*1.54f,.31f))
        {
            if (hit is CharacterController) continue;
            if (self != null && (hit.transform == self.transform || hit.transform.IsChildOf(self.transform))) continue;
            return false;
        }
        return true;
    }

    public bool DoorClear(SiteData door)
    {
        var half = door.Gate ? new Vector3(door.Footprint.x,1.2f,Mathf.Max(.2f,door.Footprint.y)) : new Vector3(WoodlandGrid.Door/2,1,.13f);
        foreach (var hit in Physics.OverlapBox(door.Point+Vector3.up, half, door.Basis))
            if (hit is CharacterController) return false;
        return true;
    }

    public void Toggle(SiteData data)
    {
        if (doors.TryGetValue(data.Id, out var door)) door.enabled = data.Open == 0;
    }

    void Forget(int id)
    {
        doors.Remove(id);
        furniture.Remove(id);
        decks.Remove(id);
        if (!solids.Remove(id,out var go)) return;
        go.SetActive(false);
        Object.Destroy(go);
        RememberSight();
    }

    public void Remove(int id)
    {
        Forget(id);
        world.SetFloor(new SiteData { Id = id });
    }

    public void Deck(SiteData data, System.Collections.Generic.IEnumerable<WoodlandSites.Site> nearby = null)
    {
        world.SetFloor(data);
        Forget(data.Id);
        var go = new GameObject("Geschossdecke");
        solids.Add(data.Id,go);
        decks.Add(data.Id,go);
        go.transform.SetParent(root,false);
        go.transform.SetPositionAndRotation(data.Point,Quaternion.Euler(0,data.OpeningRotation*45,0));
        var stair = nearby == null ? default : WoodlandStairs.FindStair(nearby,data);
        var offset = stair.Id != 0 ? WoodlandStairs.DeckOffset(data,stair) : Vector2Int.zero;
        foreach (var panel in WoodlandStairs.TilePanels(data.Opening,data.Lane,offset.x,offset.y))
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = new(panel.center.x,-.1f,panel.center.y);
            box.size = new(panel.width,.2f,panel.height);
        }
        RememberSight();
    }

    public void Build(SiteData data)
    {
        Forget(data.Id);
        var go = new GameObject(data.Kind.ToString());
        solids.Add(data.Id,go);
        go.transform.SetParent(root,false);
        go.transform.SetPositionAndRotation(data.Point,data.Basis);
        BoxCollider Box(float x, float y, float width, float height, float depth)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(x,y,0);
            box.size = new Vector3(width,height,depth);
            return box;
        }
        if (data.Furniture || data.Kind == SiteKind.Fire)
            furniture.Add(data.Id, go);
        if (data.Walkway)
        {
            var deck = go.AddComponent<BoxCollider>();
            deck.center = new Vector3(0,WoodlandWalkway.Deck-.05f,0);
            deck.size = new Vector3(WoodlandWalkway.Length,.1f,WoodlandWalkway.Width);
            foreach (int x in new[] { -1,1 })
            foreach (int z in new[] { -1,1 })
            {
                var post = go.AddComponent<BoxCollider>();
                post.center = new Vector3(x*1.72f,(WoodlandWalkway.Deck-.34f)*.5f,z*(WoodlandWalkway.HalfWidth-.12f));
                post.size = new Vector3(.13f,WoodlandWalkway.Deck-.34f,.13f);
            }
        }
        else if (data.Ladder)
        {
            // The climb volume stays open so the figure can step onto the rungs.
        }
        else if (data.Stair)
        {
            float width = data.WalkStair ? WoodlandWalkway.StairWidth : WoodlandStairs.Width;
            foreach (var run in data.WalkStair ? WoodlandWalkway.StairFlights(data) : WoodlandStairs.Flights(data.Kind))
            {
                var delta = run.End-run.Start;
                var ramp = new GameObject("Lauf").transform;
                ramp.SetParent(go.transform,false);
                ramp.localRotation = Quaternion.LookRotation(delta);
                ramp.localPosition = (run.Start+run.End)/2;
                var surface = ramp.gameObject.AddComponent<BoxCollider>();
                surface.center = Vector3.down*.08f;
                surface.size = new(width,.16f,delta.magnitude);
            }
            var landing = data.WalkStair ? WoodlandWalkway.StairLanding(data) : WoodlandStairs.Landing(data.Kind);
            var top = go.AddComponent<BoxCollider>();
            top.center = landing.center;
            top.size = landing.size;
        }
        else if (data.Floor)
        {
            world.SetFloor(data);
            Box(0,-.4f,WoodlandGrid.Size,.8f,WoodlandGrid.Size);
            if (data.Kind == SiteKind.Flag)
                Box(0,WoodlandGrid.FlagHeight/2,.26f,WoodlandGrid.FlagHeight,.26f);
        }
        else if (data.Edge)
        {
            float opening = data.Wall is WallState.Window or WallState.Glass or WallState.Bars ? WoodlandGrid.Window : WoodlandGrid.Door;
            float jamb = (WoodlandGrid.Size-opening)/2;
            if (data.Wall is WallState.Solid or WallState.Glass or WallState.Bars)
                Box(0,1.4f,WoodlandGrid.Size,2.8f,.18f);
            else
            {
                Box(-(opening+jamb)/2,1.4f,jamb,2.8f,.18f);
                Box((opening+jamb)/2,1.4f,jamb,2.8f,.18f);
                Box(0,2.5f,opening,.6f,.18f);
                if (data.Wall == WallState.Window) Box(0,.52f,opening,1.04f,.18f);
                if (data.Wall == WallState.Door) doors.Add(data.Id,Box(0,1.1f,opening,2.2f,.18f));
            }
        }
        else if (data.Gate)
        {
            doors.Add(data.Id, Box(0, data.Footprint.y > 0 ? WoodlandBuildCatalog.Get(data.Kind).Height/2 : 1.5f,
                data.Footprint.x*2, WoodlandBuildCatalog.Get(data.Kind).Height, Mathf.Max(.18f, data.Footprint.y*2)));
            Toggle(data);
        }
        else if (data.WallTorch)
        {
            // High on the wall so the figure can walk past the holder.
            Box(0,WoodlandSight.WallTorchMount,.22f,.62f,.20f);
        }
        else if (data.Furniture || data.Kind == SiteKind.Fire)
        {
            float height = Mathf.Max(.08f, WoodlandBuildCatalog.Height(data));
            Box(0, height/2, data.Footprint.x*2, height, data.Footprint.y*2);
        }
        else Box(0,.16f,.85f,.6f,.85f);
        RememberSight();
    }
}
