using UnityEngine;
using static WoodlandWire;

// Jointed stand-in for deer, boar and rabbit until a pack mesh exists.
// The player already uses a skinned Humanoid; these animals get a matching
// transform rig with idle, walk, run and species actions driven by travel speed.
sealed class WoodlandFaunaRig
{
    public readonly byte Kind;
    readonly Transform body, neck, head, tail, earL, earR;
    readonly Transform hipFL, hipFR, hipBL, hipBR, kneeFL, kneeFR, kneeBL, kneeBR;
    readonly Vector3 bodyRest, neckRest, headRest;
    readonly Quaternion bodyRot, neckRot, headRot, tailRot, earLRot, earRRot;
    readonly Quaternion hipFLRot, hipFRRot, hipBLRot, hipBRRot;
    readonly Quaternion kneeFLRot, kneeFRRot, kneeBLRot, kneeBRRot;
    readonly float seed;
    float phase, look;

    WoodlandFaunaRig(Transform figure, byte kind)
    {
        Kind = kind;
        body = Find(figure,"Body");
        neck = Find(figure,"Neck");
        head = Find(figure,"Head");
        tail = Find(figure,"Tail");
        earL = Find(figure,"EarL");
        earR = Find(figure,"EarR");
        hipFL = Find(figure,"HipFL");
        hipFR = Find(figure,"HipFR");
        hipBL = Find(figure,"HipBL");
        hipBR = Find(figure,"HipBR");
        kneeFL = Find(figure,"KneeFL");
        kneeFR = Find(figure,"KneeFR");
        kneeBL = Find(figure,"KneeBL");
        kneeBR = Find(figure,"KneeBR");
        bodyRest = body ? body.localPosition : Vector3.zero;
        neckRest = neck ? neck.localPosition : Vector3.zero;
        headRest = head ? head.localPosition : Vector3.zero;
        bodyRot = body ? body.localRotation : Quaternion.identity;
        neckRot = neck ? neck.localRotation : Quaternion.identity;
        headRot = head ? head.localRotation : Quaternion.identity;
        tailRot = tail ? tail.localRotation : Quaternion.identity;
        earLRot = earL ? earL.localRotation : Quaternion.identity;
        earRRot = earR ? earR.localRotation : Quaternion.identity;
        hipFLRot = hipFL ? hipFL.localRotation : Quaternion.identity;
        hipFRRot = hipFR ? hipFR.localRotation : Quaternion.identity;
        hipBLRot = hipBL ? hipBL.localRotation : Quaternion.identity;
        hipBRRot = hipBR ? hipBR.localRotation : Quaternion.identity;
        kneeFLRot = kneeFL ? kneeFL.localRotation : Quaternion.identity;
        kneeFRRot = kneeFR ? kneeFR.localRotation : Quaternion.identity;
        kneeBLRot = kneeBL ? kneeBL.localRotation : Quaternion.identity;
        kneeBRRot = kneeBR ? kneeBR.localRotation : Quaternion.identity;
        seed = (figure.GetHashCode() & 1023) * .017f;
        phase = seed;
        look = seed;
    }

    public static GameObject Build(YardGeometry art, Transform parent, byte kind, bool carcass, bool hurt)
    {
        string name = kind == WoodlandBoar.Kind ? (carcass ? "BoarCarcass" : hurt ? "BoarHurt" : "Boar")
            : kind == WoodlandBunny.Kind ? (carcass ? "BunnyCarcass" : hurt ? "BunnyHurt" : "Bunny")
            : carcass ? "DeerCarcass" : hurt ? "DeerHurt" : "Deer";
        var model = new GameObject(name);
        model.transform.SetParent(parent,false);
        if (kind == WoodlandBoar.Kind) BuildBoar(art,model.transform,carcass,hurt);
        else if (kind == WoodlandBunny.Kind) BuildBunny(art,model.transform,carcass,hurt);
        else BuildDeer(art,model.transform,carcass,hurt);
        return model;
    }

    public static WoodlandFaunaRig Bind(Transform figure, byte kind)
    {
        if (!figure || !Find(figure,"Body")) return null;
        return new WoodlandFaunaRig(figure,kind);
    }

    public void Play(float dt, float speed, DeerState state, bool hurt)
    {
        if (!body) return;
        ResetPose();
        if (state.Health == 0)
        {
            DeathPose();
            return;
        }

        bool bunny = Kind == WoodlandBunny.Kind;
        bool boar = Kind == WoodlandBoar.Kind;
        bool moving = speed > .18f;
        bool sprint = bunny ? state.Fleeing == 1 : boar ? state.Charging == 2 : state.Fleeing != 0 || speed > 3.4f;
        float stride = bunny ? (sprint ? 1.55f : .85f) : boar ? (sprint ? 1.35f : .72f) : (sprint ? 1.45f : .78f);
        float rate = moving ? Mathf.Clamp(speed / stride, bunny ? 1.4f : 1.1f, bunny ? 7.2f : 5.6f) : 0f;
        if (moving) phase += dt * rate;
        look += dt;

        float gait = moving ? Mathf.InverseLerp(.18f, bunny ? 1.4f : 1.1f, speed) : 0f;
        float idle = 1f - gait;
        float breath = Mathf.Sin(look * (boar ? 2.4f : 2.1f) + seed);
        float bob = moving
            ? Mathf.Abs(Mathf.Sin(phase * (bunny ? 1f : 2f))) * (sprint ? (bunny ? .11f : .055f) : bunny ? .06f : .028f)
            : breath * .01f;
        body.localPosition = bodyRest + Vector3.up * bob;

        if (bunny) PlayBunny(state, gait, idle, sprint, hurt);
        else PlayQuad(state, gait, idle, sprint, boar, hurt);

        if (hurt)
        {
            float flinch = Mathf.Sin(Time.time * 18f + seed) * 5f;
            body.localRotation = bodyRot * Quaternion.Euler(0f,flinch,flinch * .35f);
        }
    }

    void PlayQuad(DeerState state, float gait, float idle, bool sprint, bool boar, bool hurt)
    {
        float amp = Mathf.Lerp(boar ? 18f : 22f, boar ? 34f : 40f, sprint ? 1f : gait * .55f) * gait;
        float knee = Mathf.Lerp(16f, sprint ? 38f : 28f, gait);
        Swing(hipFL,kneeFL,hipFLRot,kneeFLRot,phase,amp,knee);
        Swing(hipBR,kneeBR,hipBRRot,kneeBRRot,phase,amp,knee);
        Swing(hipFR,kneeFR,hipFRRot,kneeFRRot,phase+Mathf.PI,amp,knee);
        Swing(hipBL,kneeBL,hipBLRot,kneeBLRot,phase+Mathf.PI,amp,knee);

        float bodyPitch = gait * (sprint ? 6f : 3f) + Mathf.Sin(phase * 2f) * gait * 2.2f;
        float bodyRoll = Mathf.Sin(phase) * gait * (sprint ? 5f : 2.5f);
        body.localRotation = bodyRot * Quaternion.Euler(bodyPitch,0f,bodyRoll);

        float neckPitch = idle * Mathf.Sin(look * .7f + seed) * 4f - gait * (sprint ? 10f : 4f);
        float headYaw = idle * Mathf.Sin(look * .45f + seed) * 12f;
        if (boar && state.Charging == 1)
        {
            neckPitch = 28f;
            body.localPosition += Vector3.down * .06f;
            body.localRotation = bodyRot * Quaternion.Euler(8f,0f,0f);
        }
        else if (boar && state.Charging == 2)
        {
            neckPitch = 18f;
            body.localRotation = bodyRot * Quaternion.Euler(10f,0f,Mathf.Sin(phase)*6f);
        }
        else if (!boar && state.Fleeing != 0)
        {
            neckPitch -= 8f;
            headYaw *= .25f;
        }
        if (neck) neck.localRotation = neckRot * Quaternion.Euler(neckPitch,headYaw * .35f,0f);
        if (head) head.localRotation = headRot * Quaternion.Euler(-neckPitch * .35f + idle * Mathf.Sin(look*1.3f)*3f, headYaw, 0f);

        float ear = idle * Mathf.Sin(look * 3.4f + seed) * 8f;
        if (state.Fleeing != 0 || state.Charging != 0) ear = -16f;
        if (hurt) ear += Mathf.Sin(Time.time*22f)*10f;
        if (earL) earL.localRotation = earLRot * Quaternion.Euler(ear,0f,-6f-ear*.2f);
        if (earR) earR.localRotation = earRRot * Quaternion.Euler(ear,0f,6f+ear*.2f);
        if (tail) tail.localRotation = tailRot * Quaternion.Euler(gait * 12f, Mathf.Sin(look * (gait > .2f ? 8f : 2.2f) + seed) * (8f + gait * 10f), 0f);
    }

    void PlayBunny(DeerState state, float gait, float idle, bool sprint, bool hurt)
    {
        float hop = 0f;
        if (gait > 0f)
        {
            float cycle = Mathf.Repeat(phase,1f);
            hop = cycle < .22f ? -cycle / .22f
                : cycle < .48f ? -1f + (cycle-.22f) / .26f
                : cycle < .78f ? Mathf.Sin((cycle-.48f) / .3f * Mathf.PI)
                : 1f - (cycle-.78f) / .22f;
            float crouch = cycle < .22f ? cycle / .22f : cycle > .78f ? 1f - (cycle-.78f) / .22f : 0f;
            float push = cycle >= .22f && cycle < .48f ? (cycle-.22f) / .26f : 0f;
            float air = cycle >= .48f && cycle < .78f ? 1f : 0f;
            body.localPosition = bodyRest + Vector3.up * (Mathf.Max(0f,hop) * (sprint ? .12f : .07f) - crouch * .03f);
            body.localRotation = bodyRot * Quaternion.Euler(-8f * push + 10f * air - 6f * crouch, 0f, 0f);
            float hind = crouch * 1.2f - push * 1.6f + air * .4f;
            float front = -air * 1.1f + crouch * .4f;
            SwingWave(hipBL,kneeBL,hipBLRot,kneeBLRot,hind,28f,42f);
            SwingWave(hipBR,kneeBR,hipBRRot,kneeBRRot,hind,28f,42f);
            SwingWave(hipFL,kneeFL,hipFLRot,kneeFLRot,front,22f,30f);
            SwingWave(hipFR,kneeFR,hipFRRot,kneeFRRot,front,22f,30f);
        }
        else
        {
            float nibble = Mathf.Sin(look * 7f + seed) * 4f;
            if (head) head.localRotation = headRot * Quaternion.Euler(nibble, Mathf.Sin(look*.6f+seed)*10f, 0f);
        }

        float ear = idle * Mathf.Sin(look * 2.8f + seed) * 10f + gait * hop * 18f;
        if (state.Fleeing != 0) ear -= 12f;
        if (hurt) ear += Mathf.Sin(Time.time*22f)*12f;
        if (earL) earL.localRotation = earLRot * Quaternion.Euler(ear,0f,-8f);
        if (earR) earR.localRotation = earRRot * Quaternion.Euler(ear,0f,8f);
        if (tail) tail.localRotation = tailRot * Quaternion.Euler(gait * 8f, Mathf.Sin(look*5f)*6f, 0f);
        if (neck) neck.localRotation = neckRot * Quaternion.Euler(gait * -6f, 0f, 0f);
    }

    void DeathPose()
    {
        bool bunny = Kind == WoodlandBunny.Kind;
        body.localPosition = bodyRest + Vector3.down * (bunny ? .08f : .22f);
        body.localRotation = bodyRot * Quaternion.Euler(8f,0f,78f);
        if (neck) neck.localRotation = neckRot * Quaternion.Euler(18f,12f,0f);
        if (head) head.localRotation = headRot * Quaternion.Euler(10f,8f,0f);
        Fold(hipFL,kneeFL,hipFLRot,kneeFLRot,38f,52f);
        Fold(hipFR,kneeFR,hipFRRot,kneeFRRot,22f,40f);
        Fold(hipBL,kneeBL,hipBLRot,kneeBLRot,44f,58f);
        Fold(hipBR,kneeBR,hipBRRot,kneeBRRot,18f,36f);
        if (earL) earL.localRotation = earLRot * Quaternion.Euler(24f,0f,-18f);
        if (earR) earR.localRotation = earRRot * Quaternion.Euler(18f,0f,22f);
        if (tail) tail.localRotation = tailRot * Quaternion.Euler(20f,0f,0f);
    }

    void ResetPose()
    {
        body.localPosition = bodyRest;
        body.localRotation = bodyRot;
        if (neck) { neck.localPosition = neckRest; neck.localRotation = neckRot; }
        if (head) { head.localPosition = headRest; head.localRotation = headRot; }
        if (tail) tail.localRotation = tailRot;
        if (earL) earL.localRotation = earLRot;
        if (earR) earR.localRotation = earRRot;
        Reset(hipFL,hipFLRot); Reset(hipFR,hipFRRot); Reset(hipBL,hipBLRot); Reset(hipBR,hipBRRot);
        Reset(kneeFL,kneeFLRot); Reset(kneeFR,kneeFRRot); Reset(kneeBL,kneeBLRot); Reset(kneeBR,kneeBRRot);
    }

    static void Reset(Transform joint, Quaternion rest)
    {
        if (joint) joint.localRotation = rest;
    }

    static void Swing(Transform hip, Transform knee, Quaternion hipRest, Quaternion kneeRest, float phase, float amp, float bend)
        => SwingWave(hip,knee,hipRest,kneeRest,Mathf.Sin(phase),amp,bend);

    static void SwingWave(Transform hip, Transform knee, Quaternion hipRest, Quaternion kneeRest, float wave, float amp, float bend)
    {
        if (hip) hip.localRotation = hipRest * Quaternion.Euler(-wave * amp, 0f, 0f);
        if (knee) knee.localRotation = kneeRest * Quaternion.Euler(Mathf.Max(0f,wave) * bend, 0f, 0f);
    }

    static void Fold(Transform hip, Transform knee, Quaternion hipRest, Quaternion kneeRest, float hipPitch, float kneePitch)
    {
        if (hip) hip.localRotation = hipRest * Quaternion.Euler(hipPitch,0f,0f);
        if (knee) knee.localRotation = kneeRest * Quaternion.Euler(kneePitch,0f,0f);
    }

    static Transform Find(Transform root, string name)
    {
        foreach (var joint in root.GetComponentsInChildren<Transform>(true))
            if (joint.name == name) return joint;
        return null;
    }

    static Transform Joint(Transform parent, string name, Vector3 local)
    {
        var joint = new GameObject(name).transform;
        joint.SetParent(parent,false);
        joint.localPosition = local;
        return joint;
    }

    static void Skin(YardGeometry art, Transform joint)
    {
        art.Flush(joint,joint.name+" mesh");
    }

    static void Pole(YardGeometry art, Vector3 pos, float diameter, float length, int color, Quaternion rot)
    {
        var size = art.Cylinder.bounds.size;
        art.Place(art.Cylinder,pos,new Vector3(diameter/size.x,length/size.y,diameter/size.z),art.Paint(color),rot);
    }

    static void Leg(YardGeometry art, Transform body, string tag, Vector3 hip, float thigh, float shin, float thick, int color, bool hind)
    {
        var hipJ = Joint(body,"Hip"+tag,hip);
        Pole(art,new Vector3(0,-thigh*.5f,0),thick,thigh,color,Quaternion.identity);
        Skin(art,hipJ);
        var knee = Joint(hipJ,"Knee"+tag,new Vector3(0,-thigh,0));
        Pole(art,new Vector3(0,-shin*.5f,hind ? -.012f : .012f),thick*.86f,shin,color,Quaternion.identity);
        Skin(art,knee);
        var hoof = Joint(knee,"Hoof"+tag,new Vector3(0,-shin,.02f));
        art.Box(0,-.03f,.02f,thick*1.12f,.06f,thick*1.4f,color);
        Skin(art,hoof);
    }

    static void BuildDeer(YardGeometry art, Transform root, bool carcass, bool hurt)
    {
        int coat = carcass ? 0x6a4a32 : 0x8a5a34;
        int dark = carcass ? 0x4a3224 : 0x5c3a22;
        int pale = 0xd8c8a8;
        int antler = 0xcbb892;
        var along = Quaternion.Euler(90,0,0);
        var body = Joint(root,"Body",new Vector3(0,.7f,0));
        Pole(art,new Vector3(0,.02f,.1f),.4f,.52f,coat,along);
        Pole(art,new Vector3(0,0,-.26f),.36f,.4f,coat,along);
        Pole(art,new Vector3(0,-.1f,-.02f),.28f,.7f,dark,along);
        art.Box(0,.12f,.02f,.28f,.12f,.7f,coat);
        if (hurt || carcass)
        {
            art.Box(.12f,.08f,.08f,.16f,.08f,.22f,WoodlandGore.Blood,12);
            art.Box(-.12f,-.02f,-.16f,.12f,.06f,.16f,WoodlandGore.Wet,-20);
        }
        Skin(art,body);

        var neck = Joint(body,"Neck",new Vector3(0,.16f,.34f));
        Pole(art,new Vector3(0,.1f,.08f),.16f,.28f,coat,Quaternion.Euler(28,0,0));
        Skin(art,neck);
        var head = Joint(neck,"Head",new Vector3(0,.18f,.16f));
        Pole(art,new Vector3(0,.02f,.06f),.2f,.24f,coat,along);
        Pole(art,new Vector3(0,-.03f,.22f),.11f,.16f,dark,along);
        art.Box(0,.04f,-.02f,.16f,.12f,.14f,coat);
        Skin(art,head);

        var earL = Joint(head,"EarL",new Vector3(-.09f,.1f,-.02f));
        art.Box(0,.1f,0,.045f,.2f,.09f,coat,-22);
        art.Box(0,.1f,.02f,.02f,.14f,.04f,pale,-22);
        Skin(art,earL);
        var earR = Joint(head,"EarR",new Vector3(.09f,.1f,-.02f));
        art.Box(0,.1f,0,.045f,.2f,.09f,coat,22);
        art.Box(0,.1f,.02f,.02f,.14f,.04f,pale,22);
        Skin(art,earR);
        if (!carcass)
        {
            var antL = Joint(head,"AntlerL",new Vector3(-.06f,.12f,.02f));
            Pole(art,new Vector3(0,.14f,0),.04f,.28f,antler,Quaternion.Euler(-8,0,-14));
            Pole(art,new Vector3(-.05f,.22f,.03f),.03f,.12f,antler,Quaternion.Euler(-20,0,-32));
            Pole(art,new Vector3(.02f,.24f,-.02f),.028f,.1f,antler,Quaternion.Euler(18,0,16));
            Skin(art,antL);
            var antR = Joint(head,"AntlerR",new Vector3(.06f,.12f,.02f));
            Pole(art,new Vector3(0,.14f,0),.04f,.28f,antler,Quaternion.Euler(-8,0,14));
            Pole(art,new Vector3(.05f,.22f,.03f),.03f,.12f,antler,Quaternion.Euler(-20,0,32));
            Pole(art,new Vector3(-.02f,.24f,-.02f),.028f,.1f,antler,Quaternion.Euler(18,0,-16));
            Skin(art,antR);
        }

        var tail = Joint(body,"Tail",new Vector3(0,.08f,-.46f));
        art.Box(0,.02f,-.08f,.07f,.09f,.16f,pale);
        Skin(art,tail);

        Leg(art,body,"FL",new Vector3(-.13f,-.08f,.26f),.3f,.28f,.1f,dark,false);
        Leg(art,body,"FR",new Vector3(.13f,-.08f,.26f),.3f,.28f,.1f,dark,false);
        Leg(art,body,"BL",new Vector3(-.13f,-.06f,-.28f),.32f,.28f,.105f,dark,true);
        Leg(art,body,"BR",new Vector3(.13f,-.06f,-.28f),.32f,.28f,.105f,dark,true);
    }

    static void BuildBoar(YardGeometry art, Transform root, bool carcass, bool hurt)
    {
        int coat = carcass ? 0x3a2a22 : 0x4a3428;
        int dark = carcass ? 0x241812 : 0x2c1e16;
        int tusk = 0xd8c8a0;
        var along = Quaternion.Euler(90,0,0);
        var body = Joint(root,"Body",new Vector3(0,.52f,0));
        Pole(art,new Vector3(0,.02f,.04f),.54f,.62f,coat,along);
        Pole(art,new Vector3(0,-.01f,-.28f),.48f,.38f,coat,along);
        Pole(art,new Vector3(0,-.12f,-.04f),.4f,.74f,dark,along);
        art.Box(0,.16f,.02f,.36f,.12f,.7f,coat);
        if (hurt || carcass)
        {
            art.Box(.16f,.06f,.04f,.18f,.08f,.24f,WoodlandGore.Blood,-16);
            art.Box(-.16f,-.02f,-.18f,.14f,.06f,.18f,WoodlandGore.Wet,24);
        }
        Skin(art,body);

        var neck = Joint(body,"Neck",new Vector3(0,.08f,.32f));
        Pole(art,new Vector3(0,.04f,.08f),.28f,.24f,coat,along);
        Skin(art,neck);
        var head = Joint(neck,"Head",new Vector3(0,.04f,.18f));
        Pole(art,new Vector3(0,0,.06f),.3f,.28f,coat,along);
        Pole(art,new Vector3(0,-.05f,.24f),.18f,.22f,dark,along);
        art.Box(-.11f,-.07f,.38f,.05f,.05f,.18f,tusk,-20);
        art.Box(.11f,-.07f,.38f,.05f,.05f,.18f,tusk,20);
        Skin(art,head);

        var earL = Joint(head,"EarL",new Vector3(-.13f,.14f,-.02f));
        art.Box(0,.07f,0,.09f,.14f,.08f,coat,-24);
        Skin(art,earL);
        var earR = Joint(head,"EarR",new Vector3(.13f,.14f,-.02f));
        art.Box(0,.07f,0,.09f,.14f,.08f,coat,24);
        Skin(art,earR);

        var tail = Joint(body,"Tail",new Vector3(0,.04f,-.48f));
        Pole(art,new Vector3(0,0,-.06f),.07f,.14f,dark,along);
        Skin(art,tail);

        Leg(art,body,"FL",new Vector3(-.17f,-.06f,.26f),.22f,.2f,.12f,dark,false);
        Leg(art,body,"FR",new Vector3(.17f,-.06f,.26f),.22f,.2f,.12f,dark,false);
        Leg(art,body,"BL",new Vector3(-.17f,-.05f,-.28f),.22f,.2f,.12f,dark,true);
        Leg(art,body,"BR",new Vector3(.17f,-.05f,-.28f),.22f,.2f,.12f,dark,true);
    }

    static void BuildBunny(YardGeometry art, Transform root, bool carcass, bool hurt)
    {
        int coat = carcass ? 0x8a7a68 : 0xb8a48c;
        int dark = carcass ? 0x5c4e40 : 0x7a6854;
        int pale = carcass ? 0xc8b8a4 : 0xe8dcc8;
        var along = Quaternion.Euler(90,0,0);
        var body = Joint(root,"Body",new Vector3(0,.26f,0));
        Pole(art,new Vector3(0,.02f,-.02f),.22f,.3f,coat,along);
        Pole(art,new Vector3(0,-.02f,.12f),.18f,.16f,coat,along);
        art.Box(0,.08f,-.02f,.16f,.08f,.26f,coat);
        if (hurt || carcass)
        {
            art.Box(.07f,.04f,.02f,.1f,.05f,.12f,WoodlandGore.Blood,10);
            art.Box(-.06f,0,-.08f,.08f,.04f,.1f,WoodlandGore.Wet,-16);
        }
        Skin(art,body);

        var neck = Joint(body,"Neck",new Vector3(0,.06f,.14f));
        Pole(art,new Vector3(0,.02f,.03f),.11f,.1f,coat,along);
        Skin(art,neck);
        var head = Joint(neck,"Head",new Vector3(0,.06f,.08f));
        Pole(art,new Vector3(0,.02f,.03f),.16f,.16f,coat,along);
        Pole(art,new Vector3(0,-.02f,.13f),.09f,.1f,pale,along);
        Skin(art,head);

        var earL = Joint(head,"EarL",new Vector3(-.045f,.08f,-.02f));
        art.Box(0,.14f,0,.045f,.28f,.055f,coat,-8);
        art.Box(0,.14f,.014f,.022f,.2f,.022f,0xd8a0a0,-8);
        Skin(art,earL);
        var earR = Joint(head,"EarR",new Vector3(.045f,.08f,-.02f));
        art.Box(0,.14f,0,.045f,.28f,.055f,coat,8);
        art.Box(0,.14f,.014f,.022f,.2f,.022f,0xd8a0a0,8);
        Skin(art,earR);

        var tail = Joint(body,"Tail",new Vector3(0,.02f,-.18f));
        Pole(art,new Vector3(0,0,-.03f),.09f,.08f,pale,Quaternion.identity);
        Skin(art,tail);

        Leg(art,body,"FL",new Vector3(-.07f,-.04f,.1f),.09f,.08f,.055f,dark,false);
        Leg(art,body,"FR",new Vector3(.07f,-.04f,.1f),.09f,.08f,.055f,dark,false);
        Leg(art,body,"BL",new Vector3(-.075f,.01f,-.1f),.13f,.11f,.07f,dark,true);
        Leg(art,body,"BR",new Vector3(.075f,.01f,-.1f),.13f,.11f,.07f,dark,true);
    }
}
