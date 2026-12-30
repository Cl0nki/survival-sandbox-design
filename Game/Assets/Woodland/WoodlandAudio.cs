using System.Collections.Generic;
using UnityEngine;
using static WoodlandWire;

// Client playback of the local ithappy clips. Missing files stay silent.
sealed class WoodlandAudio
{
    public static WoodlandAudio Current { get; private set; }

    readonly Dictionary<int,Walker> walkers = new();
    readonly Dictionary<int,AudioSource> fires = new();
    readonly Dictionary<int,byte> animalHealth = new();
    readonly Dictionary<int,byte> animalMood = new();
    readonly HashSet<int> arrows = new();
    readonly AudioSource ui, local, ambience, night, wind, insects, torch, breath;
    readonly Transform root;
    readonly WoodlandSoundBank bank;
    float nextBird, nextHunger, nextBreath;
    int lastHealth = -1, lastFood = -1, lastSelected = -1, lastChest;
    Item lastCraft, lastEquip;
    bool bagOpen, buildOpen, dead, torchLit, skipBagClose;
    byte lastLit;

    sealed class Walker
    {
        public AudioSource Source;
        public Vector3 Last;
        public float Still, Speed;
    }

    public WoodlandAudio()
    {
        Current = this;
        bank = WoodlandSoundBank.Load();
        root = new GameObject("Woodland audio").transform;
        ui = Source("UI",false,0);
        local = Source("Local",false,0);
        ambience = Loop("Forest",0);
        night = Loop("Night",0);
        wind = Loop("Wind",0);
        insects = Loop("Insects",0);
        torch = Loop("Torch",0);
        breath = Loop("Breath",0);
        nextBird = Time.unscaledTime+Random.Range(14f,22f);
    }

    AudioSource Source(string name, bool spatial, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root,false);
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = spatial ? 1 : 0;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 2;
        source.maxDistance = range > 0 ? range : 28;
        source.dopplerLevel = 0;
        return source;
    }

    AudioSource Loop(string name, float range) => Source(name,range > 0,range);

    static float Mix(string name) => name is "ForestDay" or "ForestNight" or "Wind" or "Crickets"
        ? WoodlandSettings.Ambience : WoodlandSettings.Effects;

    WoodlandSoundCue Cue(string name) => bank.Cue(name);

    public void Play(string name, float volume = -1f) => PlayAt(name,Vector3.zero,volume,false);

    public void PlayAt(string name, Vector3 point, float volume = -1f, bool spatial = true)
    {
        var cue = Cue(name);
        if (cue.clips == null || cue.clips.Length == 0) return;
        string clipName = cue.clips[cue.clips.Length == 1 ? 0 : Random.Range(0,cue.clips.Length)];
        var clip = bank.Clip(clipName);
        if (!clip) return;
        float mix = name.StartsWith("Ui") ? WoodlandSettings.Ui : WoodlandSettings.Effects;
        float level = (volume >= 0 ? volume : cue.volume)*(1+Random.Range(-cue.volumeSpread,cue.volumeSpread))*mix;
        float pitch = Mathf.Clamp(cue.pitch+Random.Range(-cue.pitchSpread,cue.pitchSpread),.5f,2f);
        bool place = spatial && cue.spatial;
        float start = Mathf.Clamp(cue.start,0,Mathf.Max(0,clip.length-.02f));
        float remain = cue.length > .02f ? Mathf.Min(cue.length,clip.length-start) : clip.length-start;
        if (!place && pitch == 1 && start <= .001f && cue.length <= .02f)
        {
            ui.pitch = 1;
            ui.PlayOneShot(clip,Mathf.Clamp01(level));
            return;
        }
        var source = Source(clipName,place,cue.range);
        source.transform.position = point;
        source.pitch = pitch;
        source.clip = clip;
        source.volume = Mathf.Clamp01(level);
        source.time = start;
        source.Play();
        Object.Destroy(source.gameObject,remain/Mathf.Max(.5f,pitch)+.05f);
    }

    public void Hit(Item tool, Vector3 point, float distance)
    {
        var cue = Cue(tool == Item.Pick ? "PickHit" : tool == Item.Axe ? "AxeHit" : tool == Item.StoneTool ? "StoneHit"
            : tool == Item.Spear ? "SpearHit" : "WoodHit");
        PlayAt(cue.id,point,cue.volume*Mathf.Clamp01(1-distance/Mathf.Max(8,cue.range)));
    }

    void SetLoop(AudioSource source, string name, float volume)
    {
        var cue = Cue(name);
        string clipName = cue.clips != null && cue.clips.Length > 0 ? cue.clips[0] : name;
        var clip = bank.Clip(clipName);
        if (!clip || volume <= .01f)
        {
            if (source.isPlaying) source.Stop();
            return;
        }
        source.pitch = cue.pitch > 0 ? cue.pitch : 1;
        source.loop = true;
        if (source.clip != clip)
        {
            source.clip = clip;
            source.Play();
        }
        else if (!source.isPlaying) source.Play();
        source.volume = volume*Mix(name);
        if (cue.range > 0) source.maxDistance = cue.range;
    }

    public void HearBag(BagState state)
    {
        if (state.Received.Count > 0)
        {
            string clip = state.Received.Kind == Item.Berries ? "BerryPick"
                : state.Received.Kind is Item.Fibre or Item.Mushrooms ? "PlantPick" : "Pickup";
            Play(clip);
        }
        if (state.Result is BagResult.Looted or BagResult.Partial) Play("Pickup");
        if (state.Result == BagResult.Ate) Play("Eat");
        else if (state.Result == BagResult.Healed) Play("Bandage");
        else if (state.Result == BagResult.Missing) Play("CraftFail");
        else if (state.Result is BagResult.Full or BagResult.Gone or BagResult.TooFar
            or BagResult.Busy or BagResult.Sated or BagResult.NeedStill or BagResult.Healthy
            or BagResult.Obstructed or BagResult.ChestFull or BagResult.PutAway
            or BagResult.NeedAxe or BagResult.NeedPick or BagResult.InvalidAccessory or BagResult.AccessoryOccupied)
            Play("UiError");
        if (state.Chest == 0 && lastChest != 0)
        {
            Play("ChestClose");
            skipBagClose = true;
        }
        lastChest = state.Chest;
        if (state.Crafting != Item.None && lastCraft == Item.None) Play("CraftStart");
        if (state.Crafting == Item.None && lastCraft != Item.None) Play("CraftDone");
        lastCraft = state.Crafting;
        if (state.Slots.Length > 0)
        {
            var equipped = state.Slots[state.Selected].Kind;
            if (lastSelected >= 0 && (state.Selected != lastSelected || equipped != lastEquip) && equipped != Item.None)
                Play(WoodlandArms.Firearm(equipped) ? "WeaponDraw" : "Equip");
            lastSelected = state.Selected;
            lastEquip = equipped;
            bool lit = equipped == Item.Torch;
            if (lit && !torchLit) Play("TorchIgnite");
            torchLit = lit;
        }
        if (state.Lit != lastLit)
        {
            if (state.Lit != 0) Play("FireIgnite");
            else if (lastLit != 0) Play("FireOut");
            lastLit = state.Lit;
        }
    }

    public void HearBagOpen(bool open)
    {
        if (open == bagOpen) return;
        bagOpen = open;
        if (lastChest != 0) return;
        if (!open && skipBagClose)
        {
            skipBagClose = false;
            return;
        }
        Play(open ? "BagOpen" : "BagClose");
    }

    public void HearBuildOpen(bool open)
    {
        if (open == buildOpen) return;
        buildOpen = open;
        Play(open ? "UiOpen" : "UiClose");
    }

    public void HearBuild(SiteResult result)
    {
        switch (result)
        {
            case SiteResult.Planned: Play("BuildPlace"); break;
            case SiteResult.Paid: Play("BuildPay"); break;
            case SiteResult.Completed: Play("BuildDone"); break;
            case SiteResult.Opened: Play("DoorOpen"); break;
            case SiteResult.Closed: Play("DoorClose"); break;
            case SiteResult.ChestOpened: Play("ChestOpen"); break;
            case SiteResult.HearthOpened: Play("HearthOpen"); break;
            case SiteResult.FurnaceOpened: Play("HearthOpen"); break;
            case SiteResult.BenchOpened: Play("Hammer"); break;
            case SiteResult.Lit: Play("FireIgnite"); break;
            case SiteResult.Doused: Play("FireOut"); break;
            case SiteResult.Demolished: Play("WoodBreak"); break;
            case SiteResult.WallChanged or SiteResult.Repaired: Play("BuildPay"); break;
            case SiteResult.BedSet: Play("BedSet"); break;
            case SiteResult.Missing or SiteResult.Outside or SiteResult.Conflict or SiteResult.HasFlag or SiteResult.Blocked
                or SiteResult.TooFar or SiteResult.NotOwner or SiteResult.NeedFloor or SiteResult.Obstructed
                or SiteResult.NeedRoom or SiteResult.NeedLanding or SiteResult.NeedOutside or SiteResult.NeedOpen
                or SiteResult.HeightLimit or SiteResult.NeedSolid or SiteResult.NeedDoorway
                or SiteResult.NeedWindow or SiteResult.NeedInsert or SiteResult.NeedEmpty
                or SiteResult.NeedMark or SiteResult.BedBlocked:
                Play("UiError"); break;
        }
    }

    public void HearNode(ResourceNode previous, ResourceNode next)
    {
        if (previous.Id == 0 || next.Yield.Count > 0 || next.Loot != 0) return;
        if (previous.Tool == Item.Pick) PlayAt("RockBreak",previous.Position);
        else if (previous.Tool == Item.Axe)
            PlayAt(previous.Yield.Kind == Item.Wood ? "TreeFall" : "BranchBreak",previous.Position);
    }

    public void HearAnimal(DeerState state)
    {
        if (state.Gone != 0)
        {
            animalHealth.Remove(state.Id);
            animalMood.Remove(state.Id);
            return;
        }
        animalHealth.TryGetValue(state.Id,out var health);
        animalMood.TryGetValue(state.Id,out var mood);
        bool boar = state.Kind == WoodlandBoar.Kind;
        bool bunny = state.Kind == WoodlandBunny.Kind;
        if (health > 0 && state.Health < health)
        {
            PlayAt(boar ? "BoarGrunt" : "FleshHit",state.Position);
            PlayAt("BloodHit",state.Position);
        }
        byte nextMood = (byte)(state.Charging != 0 ? 2 : state.Fleeing != 0 ? 1 : 0);
        if (nextMood != 0 && nextMood != mood)
            PlayAt(boar ? (nextMood == 2 ? "BoarRoar" : "BoarGrunt") : bunny ? "BunnyFlee" : "DeerCall",state.Position);
        animalHealth[state.Id] = state.Health;
        animalMood[state.Id] = nextMood;
    }

    public void HearArrow(ArrowState state, Vector3 listener)
    {
        if (state.Gone != 0)
        {
            if (!arrows.Remove(state.Id) || state.Impact == 0) return;
            if (state.Kind != 0) PlayAt(state.Hit != 0 ? "BloodHit" : "BulletDirt",state.Position);
            else PlayAt("ArrowHit",state.Position);
            return;
        }
        if (arrows.Add(state.Id) && state.Kind == 0) PlayShot("BowShot",state.Position,listener);
    }

    public void HearShot(ShotState shot, Vector3 listener)
    {
        PlayShot(ShotCue(shot.Kind),shot.From,listener);
        if (shot.Mode == (byte)FireMode.Bolt) PlayShot("RifleBolt",shot.From,listener);
        if (shot.Mode == (byte)FireMode.Pump) PlayShot("ShotgunPump",shot.From,listener);
    }

    void PlayShot(string name, Vector3 point, Vector3 listener)
    {
        // The listener sits on the orbit camera. Own shots stay full volume when zooming out.
        if ((point-listener).sqrMagnitude < 16f) Play(name);
        else PlayAt(name,point);
    }

    public void HearBlast(BlastState blast) =>
        PlayAt(blast.Kind == 1 ? "SmokeBurst" : blast.Kind == 2 ? "StunBurst" : "Explosion",blast.Point);

    static string ShotCue(byte kind) => ((ShotFx)kind) switch
    {
        ShotFx.Bolt => "RifleShot",
        ShotFx.Shotgun => "ShotgunShot",
        ShotFx.Smg => "SmgShot",
        ShotFx.Assault => "AssaultShot",
        ShotFx.Mg => "MgShot",
        ShotFx.Rocket => "RocketShot",
        ShotFx.Throw => "WeaponDraw",
        _ => "PistolShot"
    };

    public void HearVitals(Vitals state)
    {
        if (lastHealth >= 0 && state.Health < lastHealth && state.Health > 0) Play("Pain");
        if (lastHealth > 0 && state.Health == 0) Play("Death");
        if (dead && state.Health > 0) Play("Respawn");
        if (!dead && state.Health == 0) dead = true;
        if (dead && state.Health > 0) dead = false;
        lastHealth = state.Health;
        lastFood = state.Food;
        if (state.Stamina <= 8 && Time.unscaledTime >= nextBreath)
        {
            Play("Breath");
            nextBreath = Time.unscaledTime+3.4f;
        }
    }

    public void Tick(WoodlandView view, WoodlandBagUI bag)
    {
        if (view == null) return;
        if (bank.ReloadIfChanged())
        {
            ambience.Stop(); night.Stop(); wind.Stop(); insects.Stop(); torch.Stop();
            foreach (var walker in walkers.Values) walker.Source.Stop();
            foreach (var fire in fires.Values) fire.Stop();
        }
        float nightAmount = view.Night;
        SetLoop(ambience,"ForestDay",bank.Volume("ForestDay",Mathf.Lerp(1f,.04f/.22f,nightAmount)));
        SetLoop(night,"ForestNight",bank.Volume("ForestNight",Mathf.Lerp(.02f/.24f,1f,nightAmount)));
        SetLoop(wind,"Wind",bank.Volume("Wind",Mathf.Lerp(.08f/.12f,1f,nightAmount)));
        SetLoop(insects,"Crickets",bank.Volume("Crickets",nightAmount));
        if (Time.unscaledTime >= nextBird)
        {
            PlayAt(nightAmount > .6f ? "Owl" : "Birds",view.Position+Random.insideUnitSphere*18);
            nextBird = Time.unscaledTime+Random.Range(20f,32f);
        }
        if (bag != null && bag.State.Chest != 0) bagOpen = bag.Open;
        else HearBagOpen(bag?.Open == true);
        HearBuildOpen(bag?.Build.Open == true);
        SetLoop(torch,"TorchLoop",torchLit && bag?.Hud.Dead != true ? bank.Volume("TorchLoop") : 0);
        torch.transform.position = view.Position+Vector3.up;
        if (bag != null && bag.Hud.Dead != true && lastFood >= 0 && lastFood <= 20 && Time.unscaledTime >= nextHunger)
        {
            Play("Hunger");
            nextHunger = Time.unscaledTime+8f;
        }
        FollowFires(view,bag);
    }

    public void HearWalker(int slot, Vector3 position, byte crouch, bool own, bool visible, bool sprint = false,
        Footing footing = Footing.Grass)
    {
        if (!walkers.TryGetValue(slot,out var walker))
        {
            walker = new Walker { Source = Loop("Walk "+slot,own ? 0 : 22), Last = position };
            walkers[slot] = walker;
        }
        float dt = Mathf.Max(Time.deltaTime,.0001f);
        var delta = position-walker.Last;
        delta.y = 0;
        float travel = delta.magnitude;
        walker.Last = position;
        walker.Source.transform.position = position;
        walker.Source.spatialBlend = own ? 0 : 1;
        if (!visible || travel > 2.8f)
        {
            walker.Speed = 0;
            walker.Still = 1;
            SetLoop(walker.Source,"Walk",0);
            return;
        }
        walker.Speed = Mathf.Lerp(walker.Speed,travel/dt,1-Mathf.Exp(-14*dt));
        bool moving = walker.Speed > .45f;
        walker.Still = moving ? 0 : walker.Still+dt;
        bool run = sprint || walker.Speed > 5.1f;
        string clip = WoodlandFooting.Cue(footing,crouch != 0,run);
        float volume = moving && walker.Still <= .12f ? bank.Volume(clip) : 0;
        if (own) volume *= .9f;
        SetLoop(walker.Source,clip,volume);
    }

    void FollowFires(WoodlandView view, WoodlandBagUI bag)
    {
        var live = new HashSet<int>();
        if (bag != null)
        foreach (var site in bag.Build.Sites.Values)
        {
            if (!WoodlandBuildCatalog.Lit(site.Data) || WoodlandBuildCatalog.Lamp(site.Data.Kind)) continue;
            live.Add(site.Data.Id);
            if (!fires.TryGetValue(site.Data.Id,out var source))
            {
                source = Loop("Fire "+site.Data.Id,18);
                fires[site.Data.Id] = source;
            }
            bool wallTorch = site.Data.WallTorch;
            source.transform.position = site.Data.Point+Vector3.up*(wallTorch ? WoodlandSight.WallTorchMount+.38f : .4f);
            float distance = Vector3.Distance(view.Position,site.Data.Point);
            var cue = Cue(wallTorch ? "TorchLoop" : "FireLoop");
            SetLoop(source,wallTorch ? "TorchLoop" : "FireLoop",cue.volume*Mathf.Clamp01(1-distance/Mathf.Max(8,cue.range)));
            source.spatialBlend = 1;
        }
        var gone = new List<int>();
        foreach (int id in fires.Keys)
            if (!live.Contains(id)) gone.Add(id);
        foreach (int id in gone)
        {
            Object.Destroy(fires[id].gameObject);
            fires.Remove(id);
        }
    }

    public void HearYard(Vector3 position, bool moving, bool crouch, bool sprint, bool night, Vector3 fire)
    {
        if (bank.ReloadIfChanged())
        {
            ambience.Stop(); wind.Stop(); insects.Stop();
            foreach (var walker in walkers.Values) walker.Source.Stop();
        }
        SetLoop(ambience,night ? "ForestNight" : "ForestDay",bank.Volume(night ? "ForestNight" : "ForestDay"));
        SetLoop(wind,"Wind",bank.Volume("Wind"));
        SetLoop(insects,"Crickets",night ? bank.Volume("Crickets") : 0);
        HearWalker(0,position,(byte)(crouch ? 1 : 0),true,moving,sprint);
        if (!fires.TryGetValue(1,out var source))
        {
            source = Loop("Yard fire",18);
            fires[1] = source;
        }
        source.transform.position = fire;
        source.spatialBlend = 1;
        var cue = Cue("FireLoop");
        SetLoop(source,"FireLoop",cue.volume*Mathf.Clamp01(1-Vector3.Distance(position,fire)/Mathf.Max(8,cue.range)));
        if (Time.unscaledTime >= nextBird)
        {
            PlayAt(night ? "Owl" : "Birds",position+Random.insideUnitSphere*16);
            nextBird = Time.unscaledTime+Random.Range(20f,32f);
        }
    }
}
