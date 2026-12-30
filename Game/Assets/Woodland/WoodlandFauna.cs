using System.Collections.Generic;
using UnityEngine;
using static WoodlandWire;

// Client view of server deer, boars and rabbits. Hidden animals receive neither model nor prompt.
sealed class WoodlandFauna
{
    sealed class Body
    {
        public DeerState State;
        public Transform Figure;
        public WoodlandFade Fade;
        public WoodlandFaunaRig Rig;
        public CapsuleCollider Hit;
        public float Received, Travel;
        public Vector3 LastShown;
        public bool Hidden;
        public byte ShownHealth = 255;
    }

    sealed class Flight
    {
        public ArrowState State;
        public Transform Figure;
        public WoodlandFade Fade;
        public float Received;
        public bool Hidden;
    }

    readonly YardGeometry art = new(natureOnly:true);
    readonly Dictionary<int,Body> animals = new();
    readonly Dictionary<int,Flight> arrows = new();
    readonly Transform root = new GameObject("Fauna").transform;
    GameObject deerLive, deerDead, deerHurt, boarLive, boarDead, boarHurt, bunnyLive, bunnyDead, bunnyHurt, arrowModel;
    readonly WoodlandShots shots;

    public WoodlandFauna()
    {
        foreach (var pack in new[] { "Kit", "Melee", "Weapons" })
            art.LoadSurvivalPack(pack);
        shots = new WoodlandShots(art,root);
    }

    public IEnumerable<DeerState> Visible
    {
        get
        {
            foreach (var body in animals.Values)
                if (!body.Hidden && Time.unscaledTime-body.Received <= .45f) yield return body.State;
        }
    }

    public bool TryGet(int id, out DeerState state)
    {
        if (animals.TryGetValue(id,out var body) && !body.Hidden && Time.unscaledTime-body.Received <= .45f)
        {
            state = body.State;
            return true;
        }
        state = default;
        return false;
    }

    GameObject DeerTemplate(bool carcass, bool hurt)
    {
        var model = WoodlandFaunaRig.Build(art,root,0,carcass,hurt);
        if (carcass)
        {
            WoodlandGore.Pool(art,model.transform,1.05f);
            WoodlandGore.Chunk(art,model.transform,"Meat_01",new Vector3(.28f,.08f,.12f),30);
            WoodlandGore.Chunk(art,model.transform,"Meat_03",new Vector3(-.22f,.06f,-.3f),-40);
            var shaft = art.ShowSurvival(model.transform,"Kit","Arrow");
            if (shaft)
            {
                WoodlandGathering.FitLength(shaft,.7f);
                shaft.transform.localPosition = new Vector3(.12f,.22f,.08f);
                shaft.transform.localRotation = Quaternion.Euler(18,40,70);
            }
        }
        AttachHit(model,WoodlandBow.DeerRadius,carcass ? .42f : WoodlandBow.DeerHeight);
        model.SetActive(false);
        return model;
    }

    GameObject BoarTemplate(bool carcass, bool hurt)
    {
        var model = WoodlandFaunaRig.Build(art,root,WoodlandBoar.Kind,carcass,hurt);
        if (carcass)
        {
            WoodlandGore.Pool(art,model.transform,1.15f);
            WoodlandGore.Chunk(art,model.transform,"Meat_02",new Vector3(.3f,.08f,-.1f),50);
            WoodlandGore.Chunk(art,model.transform,"Meat_01",new Vector3(-.26f,.07f,.22f),-25);
            var cleaver = art.ShowSurvival(model.transform,"Melee","SM_Butcher_Cleaver");
            if (cleaver)
            {
                WoodlandGathering.FitLength(cleaver,.42f);
                cleaver.transform.localPosition = new Vector3(.18f,.1f,.3f);
                cleaver.transform.localRotation = Quaternion.Euler(80,20,10);
            }
        }
        AttachHit(model,WoodlandBow.BoarRadius,carcass ? .42f : WoodlandBow.BoarHeight);
        model.SetActive(false);
        return model;
    }

    GameObject BunnyTemplate(bool carcass, bool hurt)
    {
        var model = WoodlandFaunaRig.Build(art,root,WoodlandBunny.Kind,carcass,hurt);
        if (carcass)
        {
            WoodlandGore.Pool(art,model.transform,.55f);
            WoodlandGore.Chunk(art,model.transform,"Meat_01",new Vector3(.16f,.05f,.04f),20);
        }
        AttachHit(model,WoodlandBow.BunnyRadius,carcass ? .28f : WoodlandBow.BunnyHeight);
        model.SetActive(false);
        return model;
    }

    static void AttachHit(GameObject model, float radius, float height)
    {
        var hit = model.AddComponent<CapsuleCollider>();
        hit.isTrigger = true;
        hit.radius = radius;
        hit.height = Mathf.Max(height,radius*2);
        hit.center = new Vector3(0,hit.height*.5f,0);
    }

    GameObject Template(byte kind, bool carcass, bool hurt)
    {
        if (kind == WoodlandBoar.Kind)
        {
            if (carcass) return boarDead ??= BoarTemplate(true,true);
            if (hurt) return boarHurt ??= BoarTemplate(false,true);
            return boarLive ??= BoarTemplate(false,false);
        }
        if (kind == WoodlandBunny.Kind)
        {
            if (carcass) return bunnyDead ??= BunnyTemplate(true,true);
            if (hurt) return bunnyHurt ??= BunnyTemplate(false,true);
            return bunnyLive ??= BunnyTemplate(false,false);
        }
        if (carcass) return deerDead ??= DeerTemplate(true,true);
        if (hurt) return deerHurt ??= DeerTemplate(false,true);
        return deerLive ??= DeerTemplate(false,false);
    }

    static byte FullHealth(byte kind) =>
        kind == WoodlandBunny.Kind ? (byte)Mathf.CeilToInt(WoodlandBunny.MaxHealth*100) : (byte)100;

    static byte Look(DeerState state) =>
        (byte)(state.Health == 0 ? 0 : state.Health < FullHealth(state.Kind) ? 1 : 2);

    public void Accept(DeerState state)
    {
        if (state.Gone != 0)
        {
            if (animals.TryGetValue(state.Id,out var hidden)) hidden.Hidden = true;
            return;
        }
        bool carcass = state.Health == 0;
        bool hurt = !carcass && state.Health < FullHealth(state.Kind);
        if (!animals.TryGetValue(state.Id,out var body))
        {
            body = Spawn(state,carcass,hurt);
            animals.Add(state.Id,body);
        }
        else if (body.ShownHealth != Look(state))
        {
            Object.Destroy(body.Figure.gameObject);
            var next = Spawn(state,carcass,hurt);
            next.Fade = new WoodlandFade(next.Figure.gameObject,body.Fade?.Alpha ?? 0);
            body = next;
            animals[state.Id] = body;
        }
        body.State = state;
        body.ShownHealth = Look(state);
        body.Received = Time.unscaledTime;
        body.Hidden = false;
    }

    Body Spawn(DeerState state, bool carcass, bool hurt)
    {
        var figure = Object.Instantiate(Template(state.Kind,carcass,hurt),root,false).transform;
        figure.gameObject.SetActive(true);
        figure.position = state.Position;
        var rig = WoodlandFaunaRig.Bind(figure,state.Kind);
        rig?.Play(0f,0f,state,!carcass && hurt);
        return new Body {
            Figure = figure, Fade = new WoodlandFade(figure.gameObject), Rig = rig,
            Hit = figure.GetComponent<CapsuleCollider>(), ShownHealth = Look(state),
            LastShown = state.Position
        };
    }

    GameObject ArrowTemplate()
    {
        var model = new GameObject("Arrow");
        model.transform.SetParent(root,false);
        var mesh = art.ShowSurvival(model.transform,"Kit","Arrow");
        if (mesh)
        {
            WoodlandGathering.FitLength(mesh,.92f);
            mesh.transform.localRotation = Quaternion.Euler(90,0,0);
        }
        else
        {
            art.Box(0,0,0,.05f,.05f,.86f,0x8a5a34);
            art.Box(0,0,.44f,.06f,.06f,.12f,0x89909a);
            art.Box(0,0,-.4f,.1f,.025f,.12f,0xd8c8a8);
            art.Flush(model.transform,model.name);
        }
        model.SetActive(false);
        return model;
    }

    public void Accept(ArrowState state)
    {
        if (state.Gone != 0)
        {
            if (arrows.TryGetValue(state.Id,out var hidden)) hidden.Hidden = true;
            if (state.Impact != 0 && state.Hit != 0)
            {
                var splash = new GameObject("Hit blood").transform;
                splash.SetParent(root,false);
                splash.position = state.Position;
                WoodlandGore.Splash(art,splash);
                Object.Destroy(splash.gameObject,2.4f);
            }
            else if (state.Impact != 0 && state.Kind != 0)
                shots.Impact(state.Position,false);
            return;
        }
        if (!arrows.TryGetValue(state.Id,out var flight))
        {
            Transform figure;
            if (state.Kind != 0) figure = shots.Bullet(state.Kind);
            else
            {
                var template = arrowModel ??= ArrowTemplate();
                figure = Object.Instantiate(template,root,false).transform;
                figure.gameObject.SetActive(true);
            }
            flight = new Flight { Figure = figure };
            flight.Figure.position = state.Position;
            // Streaks stay fully lit. The find-fade would hide most of a short pistol flight.
            flight.Fade = state.Kind != 0 ? null : new WoodlandFade(flight.Figure.gameObject);
            arrows.Add(state.Id,flight);
        }
        flight.State = state;
        flight.Received = Time.unscaledTime;
        flight.Hidden = false;
    }

    public void Accept(ShotState shot,Transform muzzle) => shots.Flash(shot,muzzle);
    public void Accept(BlastState blast) => shots.Blast(blast);

    readonly Dictionary<int,Transform> hazards = new();
    public void Accept(HazardState hazard)
    {
        if (hazard.Gone != 0)
        {
            if (hazards.Remove(hazard.Id,out var gone) && gone) Object.Destroy(gone.gameObject);
            return;
        }
        if (hazards.ContainsKey(hazard.Id)) return;
        var go = new GameObject("Hazard "+hazard.Id).transform;
        go.SetParent(root,false);
        go.position = hazard.Point;
        string mesh = WoodlandArms.Mesh(hazard.Kind);
        if (mesh != null) shotsArt ??= new YardGeometry(natureOnly:true);
        var art = shotsArt;
        art?.LoadSurvivalPack("Weapons");
        var shown = mesh != null && art != null ? art.ShowSurvival(go,"Weapons",mesh) : null;
        if (shown) WoodlandGathering.FitLength(shown,.42f);
        hazards[hazard.Id] = go;
    }

    YardGeometry shotsArt;

    public void Animate()
    {
        shots.Animate();
        foreach (var flight in arrows.Values)
        {
            bool visible = !flight.Hidden && Time.unscaledTime-flight.Received <= .45f;
            if (flight.Fade != null)
            {
                flight.Fade.Set(WoodlandSight.Fade(flight.Fade.Alpha,visible,Time.deltaTime));
                if (!visible && flight.Fade.Alpha <= 0)
                {
                    flight.Figure.gameObject.SetActive(false);
                    continue;
                }
            }
            else if (!visible)
            {
                flight.Figure.gameObject.SetActive(false);
                continue;
            }
            flight.Figure.gameObject.SetActive(true);
            var facing = Quaternion.Euler(flight.State.Pitch,flight.State.Yaw,0);
            if (flight.State.Kind != 0)
            {
                float speed = WoodlandShots.Speed(flight.State.Kind);
                float age = Mathf.Min(.08f,Time.unscaledTime-flight.Received);
                flight.Figure.position = flight.State.Position+facing*Vector3.forward*speed*age;
                flight.Figure.rotation = facing;
            }
            else
            {
                flight.Figure.position = Vector3.Lerp(flight.Figure.position,flight.State.Position,1-Mathf.Exp(-22*Time.deltaTime));
                flight.Figure.rotation = facing;
            }
        }
        foreach (var body in animals.Values)
        {
            bool visible = !body.Hidden && Time.unscaledTime-body.Received <= .45f;
            body.Fade.Set(WoodlandSight.Fade(body.Fade.Alpha,visible,Time.deltaTime));
            if (!visible && body.Fade.Alpha <= 0)
            {
                body.Figure.gameObject.SetActive(false);
                continue;
            }
            body.Figure.gameObject.SetActive(true);
            float dt = Mathf.Max(Time.deltaTime,.0001f);
            body.Figure.position = Vector3.Lerp(body.Figure.position,body.State.Position,1-Mathf.Exp(-14*dt));
            var move = body.Figure.position-body.LastShown;
            move.y = 0;
            body.LastShown = body.Figure.position;
            if (move.sqrMagnitude > 9f) body.Travel = 0;
            else body.Travel = Mathf.Lerp(body.Travel,move.magnitude/dt,1-Mathf.Exp(-12*dt));
            if (body.Hit)
            {
                bool carcass = body.State.Health == 0;
                float radius = body.State.Kind == WoodlandBoar.Kind ? WoodlandBow.BoarRadius
                    : body.State.Kind == WoodlandBunny.Kind ? WoodlandBow.BunnyRadius : WoodlandBow.DeerRadius;
                float height = carcass ? (body.State.Kind == WoodlandBunny.Kind ? .28f : .42f)
                    : body.State.Kind == WoodlandBoar.Kind ? WoodlandBow.BoarHeight
                    : body.State.Kind == WoodlandBunny.Kind ? WoodlandBow.BunnyHeight : WoodlandBow.DeerHeight;
                body.Hit.radius = radius;
                body.Hit.height = Mathf.Max(height,radius*2);
                body.Hit.center = new Vector3(0,body.Hit.height*.5f,0);
            }
            body.Figure.rotation = Quaternion.Euler(0,body.State.Yaw,0);
            bool hurt = body.State.Health > 0 && body.State.Health < FullHealth(body.State.Kind);
            body.Rig?.Play(dt,body.State.Health == 0 ? 0f : body.Travel,body.State,hurt);
        }
    }
}
