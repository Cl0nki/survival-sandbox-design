using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static WoodlandWire;

// Client tracers, muzzle discharge and impact sparks. Star-shaped gas jets with a forward wash.
sealed class WoodlandShots
{
    enum BurstKind : byte { Flash, Smoke, Spark, Heat, Impact, Blast }

    sealed class Burst
    {
        public Transform Root;
        public Transform Muzzle;
        public Light Glow, Fill;
        public float Born, Life, Size, Power, Seed, Roll;
        public bool FollowMuzzle;
        public BurstKind Kind;
        public Vector3 Velocity;
    }

    readonly YardGeometry art;
    readonly Transform root;
    readonly List<Burst> bursts = new();
    readonly Material flash, core, smoke, tracer, ribbon, brass;
    readonly Material jetPaint, crownPaint, tonguePaint, sparkPaint, hazePaint, heatPaint;
    readonly Mesh star, puff, card, jet, tongue, spark;
    readonly MaterialPropertyBlock paint = new();
    readonly Dictionary<byte,GameObject> rounds = new();

    public WoodlandShots(YardGeometry art, Transform root)
    {
        this.art = art;
        this.root = root;
        flash = Flat(new Color(1f,.84f,.28f,.96f));
        core = Flat(new Color(1f,.97f,.82f,1f));
        smoke = Flat(new Color(.62f,.6f,.56f,.4f));
        ribbon = Flat(new Color(1f,.72f,.22f,.72f));
        tracer = Flat(new Color(1f,.96f,.78f,.95f));
        brass = Flat(new Color(.72f,.58f,.28f,1f));
        jetPaint = Discharge("WoodlandMuzzle",0f);
        crownPaint = Discharge("WoodlandMuzzle",1f);
        tonguePaint = Discharge("WoodlandMuzzle",2f);
        sparkPaint = Discharge("WoodlandMuzzle",3f);
        hazePaint = Discharge("WoodlandMuzzleSmoke",0f);
        heatPaint = Discharge("WoodlandMuzzleHeat",0f);
        star = StarMesh();
        puff = Resources.GetBuiltinResource<Mesh>("Sphere.fbx") ?? art.Cube;
        card = CardMesh();
        jet = JetMesh();
        tongue = TongueMesh();
        spark = SparkMesh();
        EnableOpaqueCopy();
        art.LoadSurvivalPack("Weapons");
    }

    public static float Speed(byte kind) => kind switch
    {
        WoodlandArms.FlightRifle => WoodlandRifle.Speed,
        WoodlandArms.FlightPellet => 92f,
        WoodlandArms.FlightSlug => 145f,
        WoodlandArms.FlightRocket => 40f,
        WoodlandArms.FlightKnife => 28f,
        WoodlandArms.FlightFrag or WoodlandArms.FlightSmoke or WoodlandArms.FlightStun => 15f,
        WoodlandArms.FlightMolotov => 13f,
        WoodlandArms.FlightSmg => 140f,
        WoodlandArms.FlightAssault => 220f,
        WoodlandArms.FlightMg => 222f,
        _ => WoodlandGun.Speed
    };

    public Transform Bullet(byte kind)
    {
        if (!rounds.TryGetValue(kind,out var template) || !template)
        {
            template = kind switch
            {
                WoodlandArms.FlightRifle => BulletTemplate(true,1,"SM_Bullet_7_62_54_FMG_ONE",1.85f),
                WoodlandArms.FlightPellet => BulletTemplate(false,.55f,"SM_12_Buckshot",.46f),
                WoodlandArms.FlightSlug => BulletTemplate(true,.85f,"SM_12_BULLET",1.15f),
                WoodlandArms.FlightRocket => RocketTemplate(),
                WoodlandArms.FlightKnife => ThrowTemplate("SM_Throwing_Knife",.28f),
                WoodlandArms.FlightSmoke => ThrowTemplate("SM_Smoke_Grenade",WoodlandArms.Held(Item.SmokeGrenade)),
                WoodlandArms.FlightStun => ThrowTemplate("SM_Stun_Grenade",WoodlandArms.Held(Item.StunGrenade)),
                WoodlandArms.FlightMolotov => ThrowTemplate("SM_Molotov_01",.24f),
                WoodlandArms.FlightFrag => ThrowTemplate("SM_Frag_Grenade",WoodlandArms.Held(Item.FragGrenade)),
                WoodlandArms.FlightSmg => BulletTemplate(false,.9f,"SM_Bullet_9_ONE",1.22f),
                WoodlandArms.FlightAssault => BulletTemplate(true,.95f,"SM_Bullet_5_56_FMJ_ONE",1.55f),
                WoodlandArms.FlightMg => BulletTemplate(true,1.05f,"SM_Bullet_5_56_FMJ_ONE",1.68f),
                _ => BulletTemplate(false,1,"SM_Bullet_9_ONE",1.05f)
            };
            rounds[kind] = template;
        }
        var figure = Object.Instantiate(template,root,false).transform;
        figure.gameObject.SetActive(true);
        return figure;
    }

    public void Flash(ShotState shot,Transform muzzle)
    {
        if (!muzzle || shot.Kind is (byte)ShotFx.Throw or (byte)ShotFx.Blast) return;
        bool pistol = shot.Kind == (byte)ShotFx.Pistol;
        bool shotgun = shot.Kind == (byte)ShotFx.Shotgun;
        bool rocket = shot.Kind == (byte)ShotFx.Rocket;
        bool heavy = shot.Kind is (byte)ShotFx.Bolt or (byte)ShotFx.Mg or (byte)ShotFx.Rocket;
        float length = rocket ? .94f : shotgun ? .64f : heavy ? .84f : pistol ? .50f : .74f;
        float width = rocket ? .26f : shotgun ? .23f : heavy ? .19f : pistol ? .14f : .17f;
        length *= Random.Range(.9f,1.16f);
        width *= Random.Range(.88f,1.14f);
        float size = Mathf.Max(length,width*2.2f);
        var aim = muzzle.forward;
        float roll = Random.Range(0f,360f);
        float seed = Random.Range(0f,64f);
        float heat = Random.Range(.88f,1.12f);

        var go = new GameObject("Muzzle flash").transform;
        go.SetParent(root,false);
        go.SetPositionAndRotation(muzzle.position,muzzle.rotation*Quaternion.Euler(0,0,roll));
        // Two crossed cards keep the long forward tongue readable without a thick capsule.
        for (int i=0; i<2; i++)
            Card(go,"Strahl",jet,jetPaint,Vector3.zero,new Vector3(width,width,length),
                Quaternion.Euler(0,0,i*90f+Random.Range(-10f,10f)),seed+i*3.1f,heat);

        var barrel = muzzle.forward;
        var lift = Vector3.ProjectOnPlane(Vector3.up,barrel);
        if (lift.sqrMagnitude < 1e-4f) lift = muzzle.up;
        lift.Normalize();
        var side = Vector3.Cross(lift,barrel).normalized;
        void Petal(Vector3 axis, float flare, float petal, float thick, float seedOff, float heatMul)
        {
            var dir = (barrel*Mathf.Cos(flare*Mathf.Deg2Rad)+axis*Mathf.Sin(flare*Mathf.Deg2Rad)).normalized;
            var rotation = Quaternion.Inverse(go.rotation)*Quaternion.LookRotation(dir,barrel);
            Card(go,"Zunge",tongue,tonguePaint,Vector3.forward*(length*.012f),
                new Vector3(thick,thick,petal),rotation,seed+seedOff,heat*heatMul);
            Card(go,"Zunge",tongue,tonguePaint,Vector3.forward*(length*.012f),
                new Vector3(thick*.86f,thick*.86f,petal*.92f),rotation*Quaternion.Euler(0,0,68f),
                seed+seedOff+1.3f,heat*heatMul*.94f);
        }
        // Side flames stay close to the jet so the discharge reads as gas, not a sparkler.
        Petal(lift,Random.Range(28f,48f),length*Random.Range(.34f,.56f),width*Random.Range(1.2f,1.6f),8.2f,.98f);
        Petal(-lift,Random.Range(26f,46f),length*Random.Range(.30f,.52f),width*Random.Range(1.15f,1.55f),11.4f,.95f);
        Petal(side,Random.Range(22f,40f),length*Random.Range(.26f,.46f),width*Random.Range(1.1f,1.45f),14.1f,.92f);
        Petal(-side,Random.Range(22f,40f),length*Random.Range(.26f,.46f),width*Random.Range(1.1f,1.45f),17.3f,.92f);
        int extra = shotgun || rocket ? 3 : pistol ? 1 : 2;
        for (int i=0; i<extra; i++)
        {
            float a = Random.Range(0f,Mathf.PI*2f);
            var axis = (lift*Mathf.Cos(a)+side*Mathf.Sin(a)).normalized;
            Petal(axis,Random.Range(18f,52f),length*Random.Range(.18f,.40f),width*Random.Range(.95f,1.4f),20f+i*3.1f,.88f);
        }
        // Compact crown, kept small so a short pistol barrel and the gripping hands stay visible.
        float crown = pistol ? .17f : shotgun ? .22f : rocket ? .24f : .20f;
        Card(go,"Kern",card,crownPaint,Vector3.forward*(crown*.22f),Vector3.one*crown,
            Quaternion.identity,seed+1.4f,heat);
        if (heatPaint)
            Card(go,"Hitze",card,heatPaint,Vector3.forward*(length*.16f),
                new Vector3(width*5.4f,width*5.4f,1f),Quaternion.identity,seed+4.2f,1f);

        var wash = new GameObject("Muzzle wash").transform;
        wash.SetParent(go,false);
        var ground = Vector3.ProjectOnPlane(Vector3.down,barrel);
        var washAim = ground.sqrMagnitude > 1e-4f ? (barrel+ground.normalized*.92f).normalized : barrel;
        wash.localRotation = Quaternion.Inverse(go.rotation)*Quaternion.LookRotation(washAim);
        var glow = MakeWash(wash.gameObject);
        glow.range = rocket ? 7.4f : heavy || shotgun ? 6.4f : pistol ? 4.8f : 5.6f;
        glow.intensity = (rocket ? 17f : heavy ? 14.4f : shotgun ? 13.2f : pistol ? 9.8f : 12.6f)*heat;
        var fill = MakeGlow(go.gameObject);
        fill.range = pistol ? .78f : .92f;
        fill.intensity = glow.intensity*.32f;
        bursts.Add(new Burst {
            Root = go, Glow = glow, Fill = fill, Born = Time.unscaledTime,
            Life = rocket ? .11f : heavy || shotgun ? .098f : pistol ? .078f : .088f,
            Size = size, Power = glow.intensity, Seed = seed, Roll = roll,
            Muzzle = muzzle, FollowMuzzle = true, Kind = BurstKind.Flash
        });

        int sparks = rocket ? 11 : shotgun ? 9 : pistol ? 5 : 7;
        for (int i=0; i<sparks; i++)
        {
            var sparkGo = new GameObject("Muzzle spark").transform;
            sparkGo.SetParent(root,false);
            sparkGo.position = muzzle.position+aim*Random.Range(.01f,.04f);
            var spray = (aim+Random.insideUnitSphere*.28f+Vector3.up*Random.Range(-.04f,.12f)).normalized;
            sparkGo.rotation = Quaternion.LookRotation(spray);
            float sparkLen = Random.Range(.06f,.13f)*(size/.32f);
            Card(sparkGo,"Funke",spark,sparkPaint,Vector3.zero,new Vector3(.022f,.022f,sparkLen),
                Quaternion.identity,seed+20f+i,1f);
            bursts.Add(new Burst {
                Root = sparkGo, Born = Time.unscaledTime, Life = Random.Range(.07f,.12f),
                Size = sparkLen, Seed = seed+20f+i, Kind = BurstKind.Spark,
                Velocity = spray*Random.Range(3.4f,8.2f)*(rocket ? 1.25f : 1f)
            });
        }

        var haze = new GameObject("Muzzle smoke").transform;
        haze.SetParent(root,false);
        haze.position = muzzle.position+aim*(length*.22f);
        haze.rotation = muzzle.rotation;
        int puffs = rocket ? 5 : shotgun ? 4 : 3;
        for (int i=0; i<puffs; i++)
        {
            float puff = (.12f+i*.025f)*(size/.32f)*Random.Range(.86f,1.12f);
            Card(haze,"Rauch",card,hazePaint,
                new Vector3(Random.Range(-.02f,.02f),Random.Range(-.01f,.025f),.03f+i*.045f),
                Vector3.one*puff,Quaternion.identity,seed+30f+i,1f);
        }
        bursts.Add(new Burst {
            Root = haze, Born = Time.unscaledTime,
            Life = rocket ? .56f : shotgun ? .48f : .44f,
            Size = size, Seed = seed, Kind = BurstKind.Smoke
        });
    }

    public void Impact(Vector3 point, bool flesh)
    {
        if (flesh) return;
        var go = new GameObject("Impact spark").transform;
        go.SetParent(root,false);
        go.position = point;
        Stamp(go,"Funke",star,core,Vector3.zero,Vector3.one*.16f,Quaternion.identity);
        Stamp(go,"Staub",puff,smoke,new Vector3(0,.03f,0),Vector3.one*.14f,Quaternion.identity);
        var glow = go.gameObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f,.78f,.34f);
        glow.range = 1.6f;
        glow.intensity = 2.4f;
        glow.shadows = LightShadows.None;
        bursts.Add(new Burst {
            Root = go, Glow = glow, Born = Time.unscaledTime,
            Life = .11f, Size = 1, Power = glow.intensity, Kind = BurstKind.Impact
        });
    }

    public void Animate()
    {
        var cam = Camera.main;
        float now = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;
        for (int i=bursts.Count-1; i>=0; i--)
        {
            var burst = bursts[i];
            float t = (now-burst.Born)/burst.Life;
            if (!burst.Root || t >= 1 || (burst.FollowMuzzle && (!burst.Muzzle || !burst.Muzzle.gameObject.activeInHierarchy)))
            {
                if (burst.Root) Object.Destroy(burst.Root.gameObject);
                bursts.RemoveAt(i);
                continue;
            }
            if (burst.FollowMuzzle)
                burst.Root.SetPositionAndRotation(burst.Muzzle.position,burst.Muzzle.rotation*Quaternion.Euler(0,0,burst.Roll));
            float fade = 1-t;
            if (burst.Kind == BurstKind.Flash)
            {
                float pulse = t < .16f ? 1f : Mathf.Pow(1f-(t-.16f)/.84f,2.35f);
                float grow = .86f+.22f*Mathf.Clamp01(t*4.2f);
                burst.Root.localScale = Vector3.one*grow;
                Paint(burst.Root,t,pulse);
                if (cam)
                {
                    var face = Quaternion.LookRotation(burst.Root.position-cam.transform.position);
                    for (int c=0; c<burst.Root.childCount; c++)
                    {
                        var child = burst.Root.GetChild(c);
                        if (child.name is "Kern" or "Hitze") child.rotation = face;
                    }
                }
                Shade(burst.Glow,burst.Power,pulse,t);
                if (burst.Fill) Shade(burst.Fill,burst.Power*.32f,pulse,t);
                continue;
            }
            if (burst.Kind == BurstKind.Spark)
            {
                burst.Velocity += Vector3.down*(2.4f*dt);
                burst.Root.position += burst.Velocity*dt;
                if (burst.Velocity.sqrMagnitude > 1e-4f)
                    burst.Root.rotation = Quaternion.LookRotation(burst.Velocity);
                Paint(burst.Root,t,Mathf.Pow(fade,1.4f));
                continue;
            }
            if (burst.Kind == BurstKind.Smoke)
            {
                Paint(burst.Root,t,1f);
                if (cam)
                {
                    var face = Quaternion.LookRotation(burst.Root.position-cam.transform.position);
                    for (int c=0; c<burst.Root.childCount; c++)
                        burst.Root.GetChild(c).rotation = face;
                }
                for (int c=0; c<burst.Root.childCount; c++)
                {
                    var child = burst.Root.GetChild(c);
                    child.position += (Vector3.up*.018f+burst.Root.forward*.012f)*(.6f+.2f*c);
                    child.localScale *= 1.034f;
                }
                continue;
            }
            if (burst.Kind == BurstKind.Impact && cam)
            {
                var face = Quaternion.LookRotation(burst.Root.position-cam.transform.position);
                for (int c=0; c<burst.Root.childCount; c++)
                {
                    var child = burst.Root.GetChild(c);
                    if (child.name is "Funke") child.rotation = face;
                }
            }
            burst.Root.localScale = Vector3.one*(burst.Kind == BurstKind.Blast ? .85f+.7f*t : .78f+.4f*fade);
            if (burst.Glow) burst.Glow.intensity = burst.Power*fade*fade;
            if (burst.Kind != BurstKind.Blast) continue;
            for (int c=0; c<burst.Root.childCount; c++)
            {
                var child = burst.Root.GetChild(c);
                child.position += Vector3.up*(.01f+.006f*c);
                child.localScale *= 1.028f;
            }
        }
    }

    GameObject BulletTemplate(bool longRound, float scale = 1, string mesh = "SM_Bullet_9_ONE", float trail = 0)
    {
        var model = new GameObject(longRound ? "Rifle round" : "Pistol round");
        model.transform.SetParent(root,false);
        var slug = art.ShowSurvival(model.transform,"Weapons",mesh) ??
            art.ShowSurvival(model.transform,"Weapons","SM_Bullet_9_ONE");
        if (slug)
        {
            WoodlandGathering.FitLength(slug,(longRound ? .11f : .08f)*scale);
            AimSlug(slug.transform);
            foreach (var renderer in slug.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = brass;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
        float length = trail > 0 ? trail : longRound ? 1.85f : scale < 1f ? .46f : 1.05f;
        bool pellet = scale < .7f;
        Ribbon(model,ribbon,length,pellet
            ? new AnimationCurve(new Keyframe(0f,.028f),new Keyframe(1f,.046f))
            : longRound
                ? new AnimationCurve(new Keyframe(0f,.04f),new Keyframe(1f,.068f))
                : new AnimationCurve(new Keyframe(0f,.036f),new Keyframe(1f,.058f)),
            false);
        var coreLine = new GameObject("Kern");
        coreLine.transform.SetParent(model.transform,false);
        Ribbon(coreLine,tracer,length,pellet
            ? new AnimationCurve(new Keyframe(0f,.014f),new Keyframe(1f,.024f))
            : longRound
                ? new AnimationCurve(new Keyframe(0f,.02f),new Keyframe(1f,.034f))
                : new AnimationCurve(new Keyframe(0f,.018f),new Keyframe(1f,.03f)),
            true);
        model.SetActive(false);
        return model;
    }

    GameObject RocketTemplate()
    {
        var model = new GameObject("Rocket");
        model.transform.SetParent(root,false);
        var mesh = art.ShowSurvival(model.transform,"Weapons","SM_Rocket_For_Rocket_Launchers_01");
        if (mesh) WoodlandGathering.FitLength(mesh,.72f);
        Ribbon(model,flash,1.15f,new AnimationCurve(new Keyframe(0f,.04f),new Keyframe(1f,.09f)),false);
        model.SetActive(false);
        return model;
    }

    GameObject ThrowTemplate(string mesh, float length)
    {
        var model = new GameObject("Thrown");
        model.transform.SetParent(root,false);
        var shown = art.ShowSurvival(model.transform,"Weapons",mesh) ??
            art.ShowSurvival(model.transform,"Weapons","SM_Frag_Grenade") ??
            art.ShowSurvival(model.transform,"Weapons","SM_Throwing_Knife");
        if (shown) WoodlandGathering.FitLength(shown,length);
        model.SetActive(false);
        return model;
    }

    public void Blast(BlastState blast)
    {
        var go = new GameObject("Blast").transform;
        go.SetParent(root,false);
        go.position = blast.Point;
        float size = blast.Kind == 1 ? 2.4f : 1.8f;
        var paint = blast.Kind == 1 ? smoke : blast.Kind == 2 ? core : flash;
        for (int i=0; i<8; i++)
        {
            float a = i*45f*Mathf.Deg2Rad;
            Tongue(go,blast.Kind == 1 ? "Rauch" : "Feuer",i%2==0 ? paint : core,
                new Vector3(Mathf.Cos(a)*.2f,.15f,Mathf.Sin(a)*.2f)*size,
                Vector3.one*(.35f+i*.04f)*size,Quaternion.identity);
        }
        var glow = go.gameObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = blast.Kind == 1 ? new Color(.7f,.7f,.68f) : new Color(1f,.62f,.22f);
        glow.range = 8f;
        glow.intensity = blast.Kind == 2 ? 18f : 14f;
        glow.shadows = LightShadows.None;
        bursts.Add(new Burst {
            Root = go, Glow = glow, Born = Time.unscaledTime,
            Life = blast.Kind == 1 ? 2.4f : .55f, Size = size, Power = glow.intensity, Kind = BurstKind.Blast
        });
    }

    void Ribbon(GameObject host, Material paint, float length, AnimationCurve width, bool hot)
    {
        var line = host.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.positionCount = 6;
        line.numCapVertices = 4;
        line.numCornerVertices = 2;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.textureMode = LineTextureMode.Stretch;
        line.alignment = LineAlignment.View;
        line.sharedMaterial = paint;
        line.widthCurve = width;
        var gradient = new Gradient();
        if (hot)
            gradient.SetKeys(
                new[] {
                    new GradientColorKey(new Color(1f,.7f,.22f),0f),
                    new GradientColorKey(new Color(1f,.92f,.55f),.55f),
                    new GradientColorKey(new Color(1f,.99f,.92f),1f)
                },
                new[] {
                    new GradientAlphaKey(0f,0f),
                    new GradientAlphaKey(.7f,.45f),
                    new GradientAlphaKey(1f,1f)
                });
        else
            gradient.SetKeys(
                new[] {
                    new GradientColorKey(new Color(1f,.48f,.08f),0f),
                    new GradientColorKey(new Color(1f,.7f,.2f),.55f),
                    new GradientColorKey(new Color(1f,.86f,.38f),1f)
                },
                new[] {
                    new GradientAlphaKey(0f,0f),
                    new GradientAlphaKey(.45f,.5f),
                    new GradientAlphaKey(.8f,1f)
                });
        line.colorGradient = gradient;
        for (int i=0; i<line.positionCount; i++)
            line.SetPosition(i,new Vector3(0,0,-length*(1f-i/(float)(line.positionCount-1))));
    }

    void Stamp(Transform parent, string name, Mesh mesh, Material paint, Vector3 local, Vector3 scale, Quaternion rotation)
    {
        var piece = YardGeometry.Display(parent,name,mesh,paint);
        piece.transform.localPosition = local;
        piece.transform.localRotation = rotation;
        piece.transform.localScale = scale;
        var renderer = piece.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    void Tongue(Transform parent, string name, Material paint, Vector3 local, Vector3 scale, Quaternion rotation)
    {
        Stamp(parent,name,art.Crown,paint,local,scale,rotation);
    }

    void Card(Transform parent, string name, Mesh mesh, Material material, Vector3 local, Vector3 scale, Quaternion rotation, float seed, float heat)
    {
        if (!mesh || !material) return;
        var piece = YardGeometry.Display(parent,name,mesh,material);
        piece.transform.localPosition = local;
        piece.transform.localRotation = rotation;
        piece.transform.localScale = scale;
        var renderer = piece.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.GetPropertyBlock(paint);
        paint.SetFloat("_Seed",seed);
        paint.SetFloat("_Heat",heat);
        paint.SetFloat("_Age",0f);
        paint.SetFloat("_Intensity",1f);
        renderer.SetPropertyBlock(paint);
    }

    void Paint(Transform host, float age, float intensity)
    {
        foreach (var renderer in host.GetComponentsInChildren<MeshRenderer>())
        {
            renderer.GetPropertyBlock(paint);
            paint.SetFloat("_Age",age);
            paint.SetFloat("_Intensity",intensity);
            renderer.SetPropertyBlock(paint);
        }
    }

    static Light MakeGlow(GameObject host)
    {
        var glow = host.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f,.93f,.72f);
        glow.shadows = LightShadows.None;
        glow.renderMode = LightRenderMode.ForcePixel;
        glow.bounceIntensity = 1.4f;
        return glow;
    }

    static Light MakeWash(GameObject host)
    {
        var glow = MakeGlow(host);
        glow.type = LightType.Spot;
        glow.spotAngle = 44f;
        glow.innerSpotAngle = 16f;
        return glow;
    }

    static void Shade(Light glow, float power, float pulse, float t)
    {
        if (!glow) return;
        glow.intensity = power*pulse;
        glow.color = Color.Lerp(new Color(1f,.95f,.78f),new Color(1f,.46f,.12f),Mathf.Clamp01(t*1.15f));
    }

    static Material Discharge(string resource, float mode)
    {
        var shader = Resources.Load<Shader>(resource)
            ?? Shader.Find(resource == "WoodlandMuzzle" ? "Woodland/Muzzle" :
                resource == "WoodlandMuzzleSmoke" ? "Woodland/MuzzleSmoke" : "Woodland/MuzzleHeat");
        if (!shader)
        {
            if (resource == "WoodlandMuzzleHeat") return null;
            return Flat(resource == "WoodlandMuzzleSmoke" ? new Color(.62f,.6f,.56f,.4f) : new Color(1f,.84f,.28f,.92f));
        }
        var material = new Material(shader);
        if (material.HasProperty("_Mode")) material.SetFloat("_Mode",mode);
        if (material.HasProperty("_Intensity")) material.SetFloat("_Intensity",1f);
        return material;
    }

    static void EnableOpaqueCopy()
    {
        Enable(GraphicsSettings.currentRenderPipeline);
        Enable(GraphicsSettings.defaultRenderPipeline);
        Enable(QualitySettings.renderPipeline);

        static void Enable(RenderPipelineAsset asset)
        {
            if (asset is UniversalRenderPipelineAsset urp)
                urp.supportsCameraOpaqueTexture = true;
        }
    }

    static Mesh CardMesh()
    {
        var mesh = new Mesh { name = "Muzzle card" };
        mesh.SetVertices(new[] {
            new Vector3(-.5f,-.5f,0), new Vector3(.5f,-.5f,0), new Vector3(-.5f,.5f,0), new Vector3(.5f,.5f,0)
        });
        mesh.SetUVs(0,new[] { new Vector2(0,0), new Vector2(1,0), new Vector2(0,1), new Vector2(1,1) });
        mesh.SetTriangles(new[] { 0,2,1, 2,3,1, 0,1,2, 2,1,3 },0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh JetMesh()
    {
        var mesh = new Mesh { name = "Muzzle jet" };
        mesh.SetVertices(new[] {
            new Vector3(-.5f,0,0), new Vector3(.5f,0,0), new Vector3(-.5f,0,1), new Vector3(.5f,0,1)
        });
        mesh.SetUVs(0,new[] { new Vector2(0,0), new Vector2(0,1), new Vector2(1,0), new Vector2(1,1) });
        mesh.SetTriangles(new[] { 0,2,1, 2,3,1, 0,1,2, 2,1,3 },0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh TongueMesh()
    {
        var mesh = new Mesh { name = "Muzzle tongue" };
        mesh.SetVertices(new[] {
            new Vector3(-.42f,0,0), new Vector3(.42f,0,0), new Vector3(-.12f,0,1), new Vector3(.18f,0,1)
        });
        mesh.SetUVs(0,new[] { new Vector2(0,0), new Vector2(0,1), new Vector2(1,0), new Vector2(1,1) });
        mesh.SetTriangles(new[] { 0,2,1, 2,3,1, 0,1,2, 2,1,3 },0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh SparkMesh()
    {
        var mesh = new Mesh { name = "Muzzle spark" };
        mesh.SetVertices(new[] {
            new Vector3(-.5f,0,0), new Vector3(.5f,0,0), new Vector3(-.18f,0,1), new Vector3(.18f,0,1)
        });
        // uv.x = 0 at the leading tip so the spark head rides in front.
        mesh.SetUVs(0,new[] { new Vector2(1,0), new Vector2(1,1), new Vector2(0,0), new Vector2(0,1) });
        mesh.SetTriangles(new[] { 0,2,1, 2,3,1, 0,1,2, 2,1,3 },0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void AimSlug(Transform slug)
    {
        var filter = slug.GetComponentInChildren<MeshFilter>();
        if (!filter || !filter.sharedMesh)
        {
            slug.localRotation = Quaternion.Euler(90,0,0);
            return;
        }
        var size = filter.sharedMesh.bounds.size;
        if (size.y >= size.x && size.y >= size.z) slug.localRotation = Quaternion.Euler(90,0,0);
        else if (size.x >= size.y && size.x >= size.z) slug.localRotation = Quaternion.Euler(0,-90,0);
        else slug.localRotation = Quaternion.identity;
    }

    static Mesh StarMesh()
    {
        const int tips = 8;
        var vertices = new List<Vector3> { Vector3.zero };
        var indices = new List<int>();
        for (int i=0; i<tips*2; i++)
        {
            float a = i*Mathf.PI/tips;
            float r = i%2==0 ? 1f : .46f;
            vertices.Add(new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,0));
        }
        for (int i=0; i<tips*2; i++)
        {
            int next = i+1 == tips*2 ? 1 : i+2;
            indices.Add(0); indices.Add(i+1); indices.Add(next);
            indices.Add(0); indices.Add(next); indices.Add(i+1);
        }
        var mesh = new Mesh { name = "Muzzle star" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Material Flat(Color color)
    {
        var shader = Shader.Find("Sprites/Default")
            ?? Shader.Find("Universal Render Pipeline/Unlit")
            ?? Shader.Find("Universal Render Pipeline/Lit");
        var paint = shader ? new Material(shader) : new Material(Resources.Load<Material>("YardFlame"));
        paint.color = color;
        if (paint.HasProperty("_BaseColor")) paint.SetColor("_BaseColor",color);
        if (paint.HasProperty("_Color")) paint.SetColor("_Color",color);
        return paint;
    }
}
