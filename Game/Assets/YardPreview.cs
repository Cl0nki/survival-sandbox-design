using System;
using System.Collections;
using System.IO;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static YardGeometry;

public sealed class YardPreview : MonoBehaviour
{
    Camera view;
    CinemachineCamera rig;
    CharacterController walker;
    Transform figure;
    readonly Transform[] boots = new Transform[2];
    readonly Transform[] flames = new Transform[7];
    Light sun, fire, porch;
    YardScene yard;
    GameObject survivor;
    AnimationClip idle;
    WoodlandMotion motion;
    readonly OrbitDrag drag = new();
    float yaw, face, distance, stride, stamina = 1, lean;
    int hotbar;
    bool night, orthographic, capturing, debug, crouch, sprint;

    void Start()
    {
        Application.targetFrameRate = 90;
        var g = new YardGeometry();
        yard = new YardScene(g,transform);
        CreateWalker(g);
        CreateLights(g);
        _ = new WoodlandAudio();
        view = new GameObject("View",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
        view.tag = "MainCamera";
        view.clearFlags = CameraClearFlags.SolidColor;
        view.gameObject.AddComponent<CinemachineBrain>();
        rig = new GameObject("Orbit").AddComponent<CinemachineCamera>();
        Lighting(false);
        Jump(1);
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args,"-yardShots");
        if (index >= 0 && index+1 < args.Length)
            StartCoroutine(Capture(args[index+1]));
    }

    void CreateWalker(YardGeometry g)
    {
        walker = new GameObject("Surveyor").AddComponent<CharacterController>();
        walker.height = 1.85f;
        walker.radius = .31f;
        walker.center = Vector3.up * .93f;
        walker.skinWidth = .025f;
        walker.stepOffset = .26f;
        figure = new GameObject("Facing").transform;
        figure.SetParent(walker.transform,false);
        if (DressCharacter(figure, true, out survivor, out idle))
        {
            motion = WoodlandMotion.Load(survivor, idle);
            return;
        }
        for(int i=0;i<2;i++)
        {
            float x = (i*2-1)*.14f;
            g.Box(x,.49f,0,.23f,.64f,.24f,0x354045);
            g.Box(x,.12f,.035f,.24f,.23f,.34f,0x2d2420);
            boots[i] = g.Flush(figure,"Boot");
            g.Box(x*2.25f,1.16f,.03f,.16f,.47f,.25f,0xba451b);
            g.Box(x*2.25f,.88f,.04f,.155f,.16f,.18f,0x362920);
        }
        g.Box(0,1.1f,0,.5f,.64f,.37f,0xd85a20);
        g.Box(0,1.2f,-.24f,.43f,.58f,.24f,0x474b38);
        g.Box(0,1.16f,-.37f,.34f,.19f,.06f,0x787145);
        g.Box(0,1.55f,0,.35f,.34f,.34f,0xb37c53);
        g.Drum(0,1.73f,0,.48f,.22f,0xc84615);
        g.Box(0,1.64f,.17f,.43f,.055f,.24f,0xe7691e);
        g.Flush(figure,"Jacket");
    }

    public static bool DressCharacter(Transform figure, bool backpack, out GameObject survivor, out AnimationClip idle)
    {
        survivor = null;
        idle = null;
        const string path = "Animpic/Survival/Character/Male_Survival_Unity_SK";
        var model = Resources.Load<GameObject>(path);
        if (!model) return false;
        survivor = Instantiate(model, figure, false);
        survivor.name = "Forester";
        if (!survivor.TryGetComponent<Animator>(out _)) survivor.AddComponent<Animator>();
        foreach (var clip in Resources.LoadAll<AnimationClip>(path))
            if (clip.name.Contains("Idle") && clip.length > 0) idle = clip;
        if (idle) idle.SampleAnimation(survivor,0);
        else Debug.LogWarning("Survivor idle clip missing.");
        var keep = new System.Collections.Generic.HashSet<string>
        {
            "CHR_BaseMale_Head", "CHR_Beard_02", "CHR_Hat_02B", "CHR_Male_Torso_02AOut",
            "CHR_Male_Pant_01A_Long", "CHR_Shoe_01A"
        };
        var surface = Resources.Load<Material>("YardSurface");
        var cloth = Resources.Load<Texture2D>("Animpic/Survival/Character/T_Main_A");
        foreach (var renderer in survivor.GetComponentsInChildren<Renderer>(true))
        {
            bool visible = keep.Contains(renderer.gameObject.name);
            renderer.gameObject.SetActive(visible);
            if (!visible || !surface) continue;
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string label = mats[i] ? mats[i].name : "";
                var mat = new Material(surface);
                if (label.Contains("Skin")) mat.color = RGB(0xc49672);
                else if (label.Contains("Hair")) mat.color = RGB(0x3a2a22);
                else if (renderer.name.Contains("Hat")) mat.color = RGB(0xc55321);
                else if (label.Contains("Second")) mat.color = RGB(0x394942);
                else if (renderer.name.Contains("Torso")) mat.color = RGB(0xb44823);
                else if (renderer.name.Contains("Pant")) mat.color = RGB(0x485744);
                else if (renderer.name.Contains("Shoe")) mat.color = RGB(0x453128);
                else mat.mainTexture = cloth;
                mats[i] = mat;
            }
            renderer.sharedMaterials = mats;
        }
        var pack = backpack ? Resources.Load<GameObject>("Animpic/Survival/Character/SM_Backpack_01A") : null;
        if (pack)
        {
            var bag = Instantiate(pack, figure, false);
            bag.name = "Pack";
            bag.transform.localPosition = new Vector3(0, 1.33f, -.2f);
            bag.transform.localRotation = Quaternion.identity;
            foreach (var joint in survivor.GetComponentsInChildren<Transform>(true))
                if (joint.name == "CC_Base_Spine02") bag.transform.SetParent(joint,true);
            foreach (var renderer in bag.GetComponentsInChildren<Renderer>(true))
            {
                var mat = new Material(surface) { mainTexture = cloth };
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                renderer.sharedMaterials = mats;
            }
        }
        Debug.Log($"Yard: forester pose: {idle?.name}");
        return true;
    }

    void CreateLights(YardGeometry g)
    {
        sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.shadowBias = .045f;
        sun.shadowNormalBias = .28f;
        sun.transform.rotation = Quaternion.Euler(42,-59,0);
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        fire = Point("Hearth",YardScene.Hearth+Vector3.up, 0xff842f, 8);
        porch = Point("Porch",YardScene.Door+new Vector3(0,2.3f,-.55f),0xffb85a,6);
        for(int i=0;i<flames.Length;i++)
        {
            var mat = new Material(Resources.Load<Material>("YardFlame"));
            mat.color = RGB(i%2==0 ? 0xff8123 : 0xffed87);
            var go = Display(transform,"Flame",g.Crown,mat);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            flames[i] = go.transform;
            flames[i].position = YardScene.Hearth + new Vector3(.2f*Mathf.Cos(i*2.4f),.28f,.18f*Mathf.Sin(i*2.4f));
        }
    }

    static Light Point(string label,Vector3 position,int color,float range)
    {
        var light = new GameObject(label).AddComponent<Light>();
        light.transform.position = position;
        light.type = LightType.Point;
        light.color = RGB(color);
        light.range = range;
        return light;
    }

    void Lighting(bool dark)
    {
        night = dark;
        sun.color = RGB(dark ? 0x92bbff : 0xffe5c3);
        sun.intensity = dark ? .46f : 1.75f;
        porch.intensity = dark ? 5f : 0;
        RenderSettings.ambientLight = RGB(dark ? 0x546688 : 0xbacbd5);
        view.backgroundColor = RenderSettings.fogColor = RGB(dark ? 0x182944 : 0xadc4c4);
    }

    void Jump(int stop)
    {
        walker.enabled = false;
        walker.transform.position = stop switch
        {
            2 => new Vector3(3,.08f,3),
            3 => new Vector3(1,.08f,-7),
            _ => new Vector3(.25f,.08f,-.85f)
        };
        walker.enabled = true;
        yaw = stop == 2 ? 28 : -26;
        distance = stop == 2 ? 30 : 26;
        Orbit();
    }

    void Orbit()
    {
        var angle = Quaternion.Euler(36,yaw,0);
        var peek = figure.right * lean * .55f;
        var target = walker.transform.position + Vector3.up*(crouch ? .72f : 1.05f) + peek;
        rig.transform.SetPositionAndRotation(target - angle*Vector3.forward*distance,angle);
        rig.Lens.FieldOfView = 28;
        rig.Lens.FarClipPlane = 140;
        view.orthographic = orthographic;
        rig.Lens.ModeOverride = orthographic ? LensSettings.OverrideModes.Orthographic : LensSettings.OverrideModes.Perspective;
        rig.Lens.OrthographicSize = distance*.2493f;
        RenderSettings.fogStartDistance = distance + 4;
        RenderSettings.fogEndDistance = distance + 39;
        yard.ShowInterior(walker.transform.position,rig.transform.position);
    }

    void Stance(bool ducked)
    {
        crouch = ducked;
        walker.height = ducked ? 1.15f : 1.85f;
        walker.center = Vector3.up * walker.height * .5f;
        figure.localScale = ducked && (motion == null || !motion.HasCrouch) ? new Vector3(1,.68f,1) : Vector3.one;
    }

    static float Axis(bool negative, bool positive) => (positive ? 1 : 0) - (negative ? 1 : 0);

    void OnApplicationFocus(bool focused)
    {
        if (!focused) drag.End();
    }

    void OnDisable() => drag.End();

    void Update()
    {
        float t = Time.time;
        if (motion != null)
        {
            var velocity = walker.velocity;
            velocity.y = 0;
            motion.Play(survivor, t, velocity.magnitude, crouch, 0, false, velocity, face);
        }
        else if (idle) idle.SampleAnimation(survivor, t % idle.length);
        fire.intensity = (night ? 10 : 4) + Mathf.Sin(t*22)*.8f + Mathf.Sin(t*15)*.4f;
        for (int i=0;i<flames.Length;i++)
        {
            flames[i].localScale = new(.15f,.53f + .21f*Mathf.Sin(t*12+i*2.3f),.15f);
            flames[i].rotation = Quaternion.Euler(0,i*54,10*Mathf.Sin(t*7+i));
        }
        if (capturing) return;
        var key = Keyboard.current;
        var mouse = Mouse.current;
        bool orbiting = drag.Update(mouse, ref yaw);
        if (key == null) return;
        if (key.f1Key.wasPressedThisFrame) debug = !debug;
        if (key.escapeKey.wasPressedThisFrame)
        {
            if (debug) debug = false;
            else Application.Quit();
        }
        if (key.nKey.wasPressedThisFrame) Lighting(!night);
        if (key.pKey.wasPressedThisFrame) orthographic = !orthographic;
        if (key.zKey.wasPressedThisFrame || key.yKey.wasPressedThisFrame) yaw -= 90;
        if (key.digit1Key.wasPressedThisFrame) hotbar = 0;
        if (key.digit2Key.wasPressedThisFrame) hotbar = 1;
        if (key.digit3Key.wasPressedThisFrame) hotbar = 2;
        if (key.digit4Key.wasPressedThisFrame) hotbar = 3;
        if (key.digit5Key.wasPressedThisFrame) hotbar = 4;
        if (key.digit6Key.wasPressedThisFrame) hotbar = 5;
        if (key.digit7Key.wasPressedThisFrame) hotbar = 6;
        if (key.digit8Key.wasPressedThisFrame) hotbar = 7;
        if (key.digit9Key.wasPressedThisFrame) hotbar = 8;
        if (key.digit0Key.wasPressedThisFrame) hotbar = 9;

        Stance(key.leftCtrlKey.isPressed || key.rightCtrlKey.isPressed);
        float wantLean = 0;
        if (!sprint)
        {
            if (key.qKey.isPressed) wantLean -= 1;
            if (key.eKey.isPressed) wantLean += 1;
        }
        lean = Mathf.MoveTowards(lean, wantLean, Time.deltaTime*8);

        var input = new Vector3(
            Axis(key.aKey.isPressed || key.leftArrowKey.isPressed, key.dKey.isPressed || key.rightArrowKey.isPressed),
            0,
            Axis(key.sKey.isPressed || key.downArrowKey.isPressed, key.wKey.isPressed || key.upArrowKey.isPressed));
        var direction = Quaternion.Euler(0,yaw,0)*input.normalized;
        bool moving = direction.sqrMagnitude > .01f;
        sprint = !crouch && moving && stamina > 0 && (key.leftShiftKey.isPressed || key.rightShiftKey.isPressed);
        if (sprint) stamina = Mathf.Max(0, stamina - Time.deltaTime/4.5f);
        else stamina = Mathf.Min(1, stamina + Time.deltaTime/3.2f);
        float speed = crouch ? 1.7f : sprint ? 6.4f : 3.7f;
        var pos = walker.transform.position;
        if (Mathf.Abs(pos.x)>17 && direction.x*pos.x>0) direction.x = 0;
        if (Mathf.Abs(pos.z-6)>20 && direction.z*(pos.z-6)>0) direction.z = 0;
        walker.Move((direction*speed-Vector3.up*4)*Time.deltaTime);
        stride += Time.deltaTime*(sprint ? 14 : crouch ? 7 : 10);
        for(int i=0;i<2;i++)
            if (boots[i]) boots[i].localPosition = Vector3.forward*((i*2-1)*.155f*Mathf.Sin(stride)*direction.magnitude);
        if (mouse != null)
        {
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0) distance = Mathf.Clamp(distance - Mathf.Sign(wheel)*3,17,62);
        }
        // The locked cursor is at screen centre until the restore takes effect.
        if (mouse != null && !orbiting)
        {
            var ray = view.ScreenPointToRay(mouse.position.ReadValue());
            if (new Plane(Vector3.up,pos).Raycast(ray,out float length))
            {
                var aim = ray.GetPoint(length)-pos;
                if (aim.sqrMagnitude>.01f) face = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
            }
        }
        figure.localPosition = Vector3.right * lean * .28f;
        figure.rotation = Quaternion.Euler(0, face, -lean*12);
        WoodlandAudio.Current?.HearYard(walker.transform.position,moving,crouch,sprint,night,YardScene.Hearth);
        Orbit();
    }

    void OnGUI()
    {
        if (!debug) return;
        var pos = walker.transform.position;
        GUI.Box(new Rect(12,12,280,130), "F1");
        GUI.Label(new Rect(24,36,256,120),
            $"Pos {pos.x:0.0}  {pos.z:0.0}\nYaw {yaw:0}  Zoom {distance:0}\nHotbar {hotbar+1}  Stamina {stamina:0.00}\n{(night ? "Nacht" : "Tag")}  {(orthographic ? "Ortho" : "Perspektive")}\n{(crouch ? "Geduckt" : sprint ? "Sprint" : "Gehen")}  Lean {lean:0.00}");
    }

    IEnumerator Capture(string folder)
    {
        capturing = true;
        Application.runInBackground = true; // Keep camera checks advancing when the test window loses focus.
        Directory.CreateDirectory(folder);
        for (int frame=0;frame<20;frame++) yield return null;
        for (int i=0;i<8;i++)
        {
            orthographic = i==6;
            Jump(i==2 ? 2 : i==6 ? 3 : 1);
            if (i>=3 && i<=5) yaw += (i-2)*90;
            Lighting(i==1);
            if (i==1) distance = 21;
            if (i==7)
            {
                walker.enabled = false;
                walker.transform.position = YardScene.Door + new Vector3(0,.21f,-1.6f);
                walker.enabled = true;
                for (int step=0;step<34;step++) walker.Move(new(0,-.05f,.1f));
                distance = 17;
            }
            Orbit();
            for(int frame=0;frame<6;frame++) yield return null;
            if (view.orthographic != orthographic || (i==7 && (walker.transform.position.z<YardScene.Door.z+1 || yard.Roof.gameObject.activeSelf)))
            {
                Debug.LogError($"Camera or doorway check failed on view {i} at {walker.transform.position}");
                Application.Quit(2);
                yield break;
            }
            yield return new WaitForEndOfFrame();
            var shot = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, $"yard-{i}.png"),shot.EncodeToPNG());
            Destroy(shot);
        }
        Application.Quit();
    }
}
