using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static WoodlandWire;

// Client tracers, muzzle stars and impact sparks. Compact top-down flashes, short thin streaks.
sealed class WoodlandShots
{
    sealed class Burst
    {
        public Transform Root;
        public Transform Muzzle;
        public Light Glow;
        public float Born, Life, Size, Power;
        public bool Smoke, Billboard;
        public bool FollowMuzzle;
        public float Roll;
    }

    readonly YardGeometry art;
    readonly Transform root;
    readonly List<Burst> bursts = new();
    readonly Material flash, core, smoke, tracer, ribbon, brass;
    readonly Mesh star, puff;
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
        star = StarMesh();
        puff = Resources.GetBuiltinResource<Mesh>("Sphere.fbx") ?? art.Cube;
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
                WoodlandArms.FlightSmoke => ThrowTemplate("SM_Smoke_Grenade",.22f),
                WoodlandArms.FlightStun => ThrowTemplate("SM_Stun_Grenade",.22f),
                WoodlandArms.FlightMolotov => ThrowTemplate("SM_Molotov_01",.24f),
                WoodlandArms.FlightFrag => ThrowTemplate("SM_Frag_Grenade",.22f),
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
        float size = shot.Kind == (byte)ShotFx.Shotgun ? .32f : shot.Kind == (byte)ShotFx.Rocket ? .42f :
            shot.Kind == (byte)ShotFx.Mg ? .28f : shot.Kind == (byte)ShotFx.Smg ? .24f :
            shot.Kind is (byte)ShotFx.Bolt or (byte)ShotFx.Assault ? .26f : .22f;
        bool heavy = size >= .21f;
        var aim = muzzle.forward;
        float roll=Random.Range(0f,360f);

        var go = new GameObject("Muzzle flash").transform;
        go.SetParent(root,false);
        go.position = muzzle.position;
        go.rotation = muzzle.rotation*Quaternion.Euler(0,0,roll);
        // Keep the billboard from visually swallowing a short pistol barrel
        // and the gripping hands. The directional streak still starts at the tip.
        float starSize=shot.Kind==(byte)ShotFx.Pistol ? size*.65f : size;
        var starOffset=Vector3.forward*(starSize*.25f);
        Stamp(go,"Stern",star,flash,starOffset,Vector3.one*starSize,Quaternion.identity);
        Stamp(go,"Kern",star,core,starOffset,Vector3.one*starSize*.42f,Quaternion.Euler(0,0,22f));
        float nose = shot.Kind == (byte)ShotFx.Shotgun ? .28f : shot.Kind == (byte)ShotFx.Rocket ? .40f : .22f;
        Streak(go,flash,nose,shot.Kind == (byte)ShotFx.Shotgun ? .09f : .055f);
        if (shot.Kind == (byte)ShotFx.Shotgun)
        {
            Streak(go,flash,.16f,.04f,Quaternion.Euler(0,11f,0));
            Streak(go,flash,.16f,.04f,Quaternion.Euler(0,-11f,0));
        }
        var glow = go.gameObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f,.82f,.38f);
        glow.range = heavy ? 3.6f : 2.6f;
        glow.intensity = heavy ? 5.4f : 4.1f;
        glow.shadows = LightShadows.None;
        bursts.Add(new Burst {
            Root = go, Glow = glow, Born = Time.unscaledTime,
            Life = heavy ? .14f : .12f, Size = size, Power = glow.intensity, Billboard = true,
            Muzzle = muzzle, FollowMuzzle = true, Roll = roll
        });

        var haze = new GameObject("Muzzle smoke").transform;
        haze.SetParent(root,false);
        haze.position = muzzle.position+aim*.06f;
        haze.rotation = muzzle.rotation;
        int puffs = shot.Kind == (byte)ShotFx.Rocket ? 4 : 2;
        for (int i=0; i<puffs; i++)
            Stamp(haze,"Rauch",puff,smoke,new Vector3((i%2==0 ? -.02f : .025f),.02f,.04f+i*.05f),
                Vector3.one*(.10f+i*.022f)*(size/.22f),Quaternion.identity);
        bursts.Add(new Burst {
            Root = haze, Born = Time.unscaledTime, Life = shot.Kind == (byte)ShotFx.Rocket ? .42f : .26f,
            Size = size, Smoke = true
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
            Life = .11f, Size = 1, Power = glow.intensity, Billboard = true
        });
    }

    public void Animate()
    {
        var cam = Camera.main;
        for (int i=bursts.Count-1; i>=0; i--)
        {
            var burst = bursts[i];
            float t = (Time.unscaledTime-burst.Born)/burst.Life;
            if (!burst.Root || t >= 1 || (burst.FollowMuzzle && (!burst.Muzzle || !burst.Muzzle.gameObject.activeInHierarchy)))
            {
                if (burst.Root) Object.Destroy(burst.Root.gameObject);
                bursts.RemoveAt(i);
                continue;
            }
            if (burst.FollowMuzzle)
                burst.Root.SetPositionAndRotation(burst.Muzzle.position,burst.Muzzle.rotation*Quaternion.Euler(0,0,burst.Roll));
            float fade = 1-t;
            if (burst.Billboard && cam)
            {
                var face = Quaternion.LookRotation(burst.Root.position-cam.transform.position);
                for (int c=0; c<burst.Root.childCount; c++)
                {
                    var child = burst.Root.GetChild(c);
                    if (child.name is "Stern" or "Kern" or "Funke") child.rotation = face;
                }
            }
            burst.Root.localScale = Vector3.one*(burst.Smoke ? .85f+.7f*t : .78f+.4f*fade);
            if (burst.Glow) burst.Glow.intensity = burst.Power*fade*fade;
            if (!burst.Smoke) continue;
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
            Life = blast.Kind == 1 ? 2.4f : .55f, Size = size, Power = glow.intensity, Smoke = true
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

    void Streak(Transform parent, Material paint, float length, float width, Quaternion? rotation = null)
    {
        var go = new GameObject("Nase");
        go.transform.SetParent(parent,false);
        go.transform.localRotation = rotation ?? Quaternion.identity;
        var line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.positionCount = 2;
        line.numCapVertices = 3;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.alignment = LineAlignment.View;
        line.sharedMaterial = paint;
        line.startWidth = width;
        line.endWidth = width*.25f;
        line.startColor = new Color(1f,.95f,.7f,.95f);
        line.endColor = new Color(1f,.55f,.12f,0f);
        line.SetPosition(0,Vector3.zero);
        line.SetPosition(1,new Vector3(0,0,length));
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
