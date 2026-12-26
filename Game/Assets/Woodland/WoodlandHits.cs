using System.Collections.Generic;
using UnityEngine;

// Trigger capsules that follow live animals, carcasses and other players. Walking ignores them.
sealed class WoodlandHits
{
    public const int PlayerBase = 100000;
    readonly Transform root = new GameObject("Fauna hits").transform;
    readonly Dictionary<int,CapsuleCollider> bodies = new();
    readonly Dictionary<Collider,int> ids = new();

    public bool TryAnimal(Collider collider, out int id) =>
        ids.TryGetValue(collider,out id) && id < PlayerBase;

    public bool TryPlayer(Collider collider, out int slot)
    {
        slot = -1;
        if (!ids.TryGetValue(collider,out int id) || id < PlayerBase) return false;
        slot = id-PlayerBase;
        return true;
    }

    public Collider PlayerBody(int slot) =>
        bodies.TryGetValue(PlayerBase+slot,out var body) ? body : null;

    public void SetPlayerHits(bool enabled)
    {
        foreach (var pair in bodies)
            if (pair.Key >= PlayerBase) pair.Value.enabled = enabled;
    }

    public void Sync(WoodlandHerd herd, WoodlandSounder sounder) =>
        Sync(herd,sounder,null,null);

    public void Sync(WoodlandHerd herd, WoodlandSounder sounder,
        IEnumerable<(int slot, Vector3 feet, bool dead, bool crouch)> people,
        WoodlandWarren warren = null)
    {
        var live = new HashSet<int>();
        foreach (var deer in herd.Deer.Values)
            if (!deer.Gone) Keep(live,deer.Id,deer.Position,deer.Dead,WoodlandBow.DeerRadius,WoodlandBow.DeerHeight);
        foreach (var boar in sounder.Boars.Values)
            if (!boar.Gone) Keep(live,boar.Id,boar.Position,boar.Dead,WoodlandBow.BoarRadius,WoodlandBow.BoarHeight);
        if (warren != null)
            foreach (var bunny in warren.Bunnies.Values)
                if (!bunny.Gone) Keep(live,bunny.Id,bunny.Position,bunny.Dead,WoodlandBow.BunnyRadius,WoodlandBow.BunnyHeight);
        if (people != null)
            foreach (var person in people)
            {
                float height = person.dead ? .48f : person.crouch ? WoodlandGun.CrouchHeight : WoodlandGun.PlayerHeight;
                Keep(live,PlayerBase+person.slot,person.feet,person.dead,WoodlandGun.PlayerRadius,height);
            }
        var gone = new List<int>();
        foreach (int id in bodies.Keys)
            if (!live.Contains(id)) gone.Add(id);
        foreach (int id in gone) Drop(id);
    }

    void Keep(HashSet<int> live, int id, Vector3 feet, bool carcass, float radius, float height)
    {
        live.Add(id);
        if (!bodies.TryGetValue(id,out var body))
        {
            var go = new GameObject("Hit "+id);
            go.transform.SetParent(root,false);
            body = go.AddComponent<CapsuleCollider>();
            body.isTrigger = true;
            bodies.Add(id,body);
            ids.Add(body,id);
        }
        float tall = carcass ? .42f : height;
        body.isTrigger = true;
        body.radius = radius;
        body.height = Mathf.Max(tall,radius*2);
        body.center = new Vector3(0,tall*.5f,0);
        body.transform.position = feet;
        // Player volumes stay off while walking so a doorway cannot snag on a capsule.
        body.enabled = id < PlayerBase;
    }

    void Drop(int id)
    {
        if (!bodies.Remove(id,out var body)) return;
        ids.Remove(body);
        Object.Destroy(body.gameObject);
    }
}
