using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static WoodlandWire;
using Pose = WoodlandWire.Pose;

public sealed class WoodlandView
{
    sealed class Survivor
    {
        public readonly Transform Figure;
        public readonly int Slot;
        readonly GameObject model;
        readonly AnimationClip idle;
        readonly WoodlandMotion motion;
        readonly Transform hand;
        readonly Vector3 rest;
        WoodlandFade fade;
        GameObject equipped, gore, stump;
        Light torch;
        Item previous;
        byte previousSwing, previousDraw;
        Vector3 lastPose, lastShown, lastMove;
        float travel, shownAim, lastPoseTime;
        bool haveShownAim, havePose;
        public Pose State;
        public float Received;
        public CapsuleCollider Hit;

        public Survivor(int slot, bool own)
        {
            Slot = slot;
            Figure = new GameObject($"Survivor {slot}").transform;
            if (!YardPreview.DressCharacter(Figure,false,out model,out idle))
            {
                model = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                model.transform.SetParent(Figure,false);
                model.transform.localPosition = Vector3.up;
                Object.Destroy(model.GetComponent<Collider>());
            }
            motion = WoodlandMotion.Load(model, idle);
            foreach (var joint in model.GetComponentsInChildren<Transform>(true))
                if (joint.name == "CC_Base_R_Hand") hand = joint;
            if (!hand)
            {
                hand = new GameObject("Right hand").transform;
                hand.SetParent(Figure,false);
                hand.localPosition = new Vector3(.36f,.87f,.12f);
            }
            rest = model ? model.transform.localPosition : Vector3.zero;
            fade = new WoodlandFade(Figure.gameObject,own ? 1 : 0);
            if (!own)
            {
                Hit = Figure.gameObject.AddComponent<CapsuleCollider>();
                Hit.isTrigger = true;
                Hit.radius = WoodlandGun.PlayerRadius;
                Hit.height = WoodlandGun.PlayerHeight;
                Hit.center = new Vector3(0,Hit.height*.5f,0);
            }
            Figure.gameObject.SetActive(false);
        }

        public void Accept(Pose pose)
        {
            State = pose;
            Received = Time.unscaledTime;
            if (!haveShownAim)
            {
                shownAim = pose.Aim;
                haveShownAim = true;
            }
            if (!Figure.gameObject.activeSelf)
            {
                Figure.position = pose.Position;
                lastPose = pose.Position;
                lastShown = pose.Position;
                lastMove = Vector3.zero;
                lastPoseTime = Time.time;
                travel = 0;
                havePose = true;
                Figure.gameObject.SetActive(true);
            }
        }

        public void Animate(WoodlandGathering gathering, Vector3 listener, bool own, float face)
        {
            bool dead = State.Dead != 0;
            bool visible = own || dead || Time.unscaledTime - Received <= .45f;
            if (!own) fade.Set(WoodlandSight.Fade(fade.Alpha,visible,Time.deltaTime));
            if (!visible && (own || fade.Alpha <= 0)) Figure.gameObject.SetActive(false);
            else if (visible || fade.Alpha > 0) Figure.gameObject.SetActive(true);
            if (!Figure.gameObject.activeSelf)
            {
                WoodlandAudio.Current?.HearWalker(Slot,State.Position,State.Crouch,own,false);
                return;
            }
            float dt = Mathf.Max(Time.deltaTime, .0001f);
            if (!havePose)
            {
                Figure.position = State.Position;
                lastPose = State.Position;
                lastShown = State.Position;
                lastMove = Vector3.zero;
                lastPoseTime = Time.time;
                travel = 0;
                havePose = true;
            }
            float poseStep = Vector3.Distance(State.Position, lastPose);
            Figure.position = Vector3.Lerp(Figure.position, State.Position, 1-Mathf.Exp(-22*Time.deltaTime));
            var move = Figure.position - lastShown;
            move.y = 0;
            lastShown = Figure.position;
            if (poseStep > 3f)
            {
                Figure.position = State.Position;
                lastShown = State.Position;
                lastPose = State.Position;
                lastPoseTime = Time.time;
                travel = 0;
                move = Vector3.zero;
                lastMove = Vector3.zero;
            }
            else
            {
                var poseFlat = State.Position;
                var lastFlat = lastPose;
                poseFlat.y = 0;
                lastFlat.y = 0;
                float poseFlatStep = Vector3.Distance(poseFlat, lastFlat);
                if (poseFlatStep > .0008f)
                {
                    float poseDt = Mathf.Max(Time.time - lastPoseTime, 1f / 90f);
                    travel = Mathf.Lerp(travel, poseFlatStep / poseDt, 1-Mathf.Exp(-14*dt));
                    lastPose = State.Position;
                    lastPoseTime = Time.time;
                    if (move.sqrMagnitude > .0001f) lastMove = move;
                    else if (travel > .35f) move = lastMove;
                }
                else
                {
                    travel = Mathf.Lerp(travel, 0f, 1-Mathf.Exp(-10*dt));
                    lastPose.y = State.Position.y;
                    if (travel > .35f) move = lastMove;
                    else move = Vector3.zero;
                }
            }
            bool melee = State.Equipped is not (Item.Bow or Item.Pistol);
            float swing = melee ? 1f - State.Swing/255f : 0f;
            if (!haveShownAim)
            {
                shownAim = face;
                haveShownAim = true;
            }
            shownAim = WoodlandSight.Turn(shownAim, face, Time.deltaTime);
            if (!dead && motion != null) motion.Play(model, Time.time, travel, State.Crouch != 0, State.Swing > 8 ? swing : 0, melee, move, shownAim);
            else if (idle && !dead) idle.SampleAnimation(model,Time.time % idle.length);
            if (model) WoodlandGore.CollapseArm(model.transform,dead && State.Gore != 0);
            if (Hit)
            {
                float height = dead ? .48f : State.Crouch != 0 ? WoodlandGun.CrouchHeight : WoodlandGun.PlayerHeight;
                Hit.height = Mathf.Max(height,Hit.radius*2);
                Hit.center = new Vector3(0,Hit.height*.5f,0);
                Hit.enabled = !dead;
            }
            if (State.Equipped != previous)
            {
                if (equipped) Object.Destroy(equipped);
                equipped = dead ? null : gathering.Equip(State.Equipped,hand);
                previous = State.Equipped;
                fade = new WoodlandFade(Figure.gameObject,fade.Alpha);
            }
            if (!dead && State.Swing > previousSwing+80)
                gathering.Hit(State.Equipped,State.Position,Vector3.Distance(listener,State.Position));
            if (!dead && equipped && State.Equipped is Item.Axe or Item.Pick or Item.Spear)
            {
                float arc = Mathf.Sin(Mathf.PI*State.Swing/255f);
                equipped.transform.localRotation = Quaternion.Euler(0,0,65-95*arc);
            }
            else if (!dead && equipped && State.Equipped == Item.Bow)
                gathering.DrawBow(equipped,State.Draw/255f,State.Nocked != 0);
            else if (!dead && equipped && State.Equipped == Item.Pistol)
            {
                float kick = State.Swing/255f;
                equipped.transform.localRotation = Quaternion.Euler(-8-14*kick,90,8);
                equipped.transform.localPosition = new Vector3(0,0,-.04f*kick);
            }
            if (own && previousDraw < 40 && State.Draw >= 40) WoodlandAudio.Current?.Play("BowDraw");
            previousDraw = State.Draw;
            previousSwing = State.Swing;
            WoodlandAudio.Current?.HearWalker(Slot,Figure.position,State.Crouch,own,!dead);
            if (dead)
            {
                Figure.rotation = Quaternion.Euler(0,shownAim,82);
                Figure.localScale = Vector3.one;
                if (model) model.transform.localPosition = rest;
                ShowGore(gathering,true);
            }
            else
            {
                Figure.rotation = Quaternion.Euler(0,shownAim,-State.Lean*12);
                if (model)
                    model.transform.localPosition = rest+
                        Figure.InverseTransformDirection(WoodlandSight.LeanShift(shownAim,State.Lean))*.55f;
                Figure.localScale = State.Crouch != 0 && (motion == null || !motion.HasCrouch) ? new Vector3(1,.68f,1) : Vector3.one;
                ShowGore(gathering,false);
            }
            bool lit = State.Equipped == Item.Torch;
            if (lit && !torch)
            {
                torch = new GameObject("Torch light").AddComponent<Light>();
                torch.transform.SetParent(Figure,false);
                torch.transform.localPosition = new Vector3(.28f,1.15f,.12f);
                torch.type = LightType.Point;
                torch.color = new Color(1f,.62f,.28f);
                torch.range = WoodlandSight.TorchLight;
                torch.renderMode = LightRenderMode.ForcePixel;
                torch.shadows = LightShadows.Soft;
                torch.shadowResolution = LightShadowResolution.High;
                torch.shadowStrength = .78f;
                torch.shadowBias = .04f;
                torch.shadowNormalBias = .32f;
                torch.GetUniversalAdditionalLightData().usePipelineSettings = false;
                fade = new WoodlandFade(Figure.gameObject,fade.Alpha);
            }
            if (torch)
            {
                torch.enabled = lit && (own || fade.Alpha > .2f);
                // Slow flame pulse. Walking keeps a steady pool on the ground.
                float flicker = Mathf.Sin(Time.time*2.4f)*.65f + Mathf.Sin(Time.time*3.7f)*.35f;
                torch.intensity = 3.4f+.12f*flicker;
            }
            if (dead && torch) torch.enabled = false;
        }

        void ShowGore(WoodlandGathering gathering, bool dead)
        {
            if (!dead)
            {
                if (gore) gore.SetActive(false);
                if (stump) stump.SetActive(false);
                return;
            }
            if (!gore)
            {
                gore = new GameObject("Death blood");
                gore.transform.SetParent(Figure,false);
                WoodlandGore.Pool(gathering.Art,gore.transform,1.25f);
            }
            gore.SetActive(true);
            if (State.Gore == 0) return;
            if (!stump)
            {
                stump = WoodlandGore.SeveredArm(gathering.Art,Figure);
                stump.transform.localPosition = new Vector3(.42f,.08f,.1f);
            }
            stump.SetActive(true);
        }
    }

    readonly Camera camera;
    readonly CinemachineCamera rig;
    readonly WoodlandWorld world;
    readonly Survivor[] actors;
    readonly Survivor self;
    readonly Light sun;
    readonly Texture2D combat;
    public readonly OrbitDrag Drag = new();
    float yaw = 154, distance = 31, aim, pitch, wantAim, wantPitch;
    bool aimReady;
    bool aiming;
    float clock = WoodlandClock.StartSeconds, clockAge;
    public float Seconds => clock + clockAge;
    public float Night => WoodlandClock.NightAmount(Seconds);
    public Vector3 Position => self.Figure.position;
    public float Yaw => yaw;

    public WoodlandView(WoodlandWorld world, int slot, bool overview = false)
    {
        this.world = world;
        actors = new[] { new Survivor(0,slot == 0), new Survivor(1,slot == 1) };
        if (overview)
        {
            distance = WoodlandSight.MaxZoom;
            yaw -= 180; // Face the interior for the max-distance test capture.
        }
        self = actors[slot];
        self.Figure.position = world.Spawn(slot);
        sun = new GameObject("Day sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.shadowBias = .045f;
        sun.shadowNormalBias = .42f;
        // URP ignores Light bias while the light still uses the pipeline defaults.
        sun.GetUniversalAdditionalLightData().usePipelineSettings = false;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        ApplySky();
        camera = new GameObject("View",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
        camera.tag = "MainCamera";
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = RenderSettings.fogColor;
        camera.gameObject.AddComponent<CinemachineBrain>();
        rig = new GameObject("Orbit").AddComponent<CinemachineCamera>();
        rig.Lens.FieldOfView = WoodlandSight.VerticalFov;
        rig.Lens.FarClipPlane = 150;
        combat = Crosshair();
    }

    static Texture2D Crosshair()
    {
        const int size = 16;
        var tex = new Texture2D(size,size,TextureFormat.RGBA32,false) { filterMode = FilterMode.Point };
        var clear = new Color(0,0,0,0);
        var ink = new Color(.95f,.93f,.86f,.95f);
        for (int y=0; y<size; y++)
        for (int x=0; x<size; x++)
        {
            bool cross = (x == 7 || x == 8) && (y < 5 || y > 10) || (y == 7 || y == 8) && (x < 5 || x > 10);
            tex.SetPixel(x,y,cross ? ink : clear);
        }
        tex.Apply();
        return tex;
    }

    public void Accept(Pose pose)
    {
        actors[pose.Slot].Accept(pose);
        if (pose.Slot == self.Slot && !aimReady)
        {
            aim = wantAim = pose.Aim;
            aimReady = true;
        }
    }

    public void Accept(Clock message)
    {
        clock = message.Seconds;
        clockAge = 0;
    }

    void ApplySky()
    {
        float night = Night;
        float t = WoodlandClock.Wrap(Seconds);
        float day = Mathf.Clamp01(t / WoodlandClock.DaySeconds);
        float elevation = Mathf.Lerp(8,62,Mathf.Sin(day*Mathf.PI));
        sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(elevation,8,night),Mathf.Lerp(70,250,day),0);
        sun.color = Color.Lerp(new Color(1,.93f,.81f),new Color(.55f,.64f,.86f),night);
        sun.intensity = Mathf.Lerp(1.65f,.22f,night);
        RenderSettings.ambientLight = Color.Lerp(new Color(.55f,.65f,.69f),new Color(.12f,.14f,.2f),night);
        RenderSettings.fogColor = Color.Lerp(new Color(.54f,.68f,.65f),new Color(.08f,.1f,.14f),night);
        if (camera) camera.backgroundColor = RenderSettings.fogColor;
    }

    internal void SetOrbit(float degrees, float zoom)
    {
        yaw = degrees;
        distance = Mathf.Clamp(zoom,17,WoodlandSight.MaxZoom);
    }

    internal void Follow(Vector3 pos)
    {
        world.Draw(pos);
        float zoom = aiming ? distance*WoodlandSight.AimZoom : distance;
        if (self.State.Dead != 0) zoom = Mathf.Min(zoom,16);
        var target = pos + Vector3.up * (self.State.Crouch != 0 ? .72f : 1.05f)
            + self.Figure.right * (self.State.Lean * .55f);
        if (aiming)
            target += Quaternion.Euler(0,aim,0)*Vector3.forward*WoodlandSight.AimLead;
        var angle = Quaternion.Euler(WoodlandSight.Pitch,yaw,0);
        rig.transform.SetPositionAndRotation(target - angle*Vector3.forward*zoom,angle);
        rig.Lens.FieldOfView = aiming ? WoodlandSight.AimFov : WoodlandSight.VerticalFov;
        clockAge += Time.deltaTime;
        ApplySky();
        float fog = Mathf.Lerp(WoodlandSight.FogBeyondTarget,WoodlandSight.FogBeyondTarget*WoodlandSight.NightFactor,Night);
        RenderSettings.fogStartDistance = zoom+12;
        RenderSettings.fogEndDistance = zoom+fog;
    }

    static bool Overhead(Collider hit, Vector3 player) =>
        hit.bounds.min.y > player.y+1.65f && hit.bounds.size.y < 1.2f;

    bool AimPoint(Vector3 player, Ray ray, out Vector3 point)
    {
        point = default;
        float best = float.MaxValue;
        bool found = false;
        foreach (var hit in Physics.RaycastAll(ray,220,~0,QueryTriggerInteraction.Collide))
        {
            if (hit.collider is CharacterController || Overhead(hit.collider,player)) continue;
            if (hit.collider && hit.collider.transform.IsChildOf(self.Figure)) continue;
            if (hit.distance >= best) continue;
            best = hit.distance;
            point = hit.point;
            found = true;
        }
        if (found) return true;
        if (!new Plane(Vector3.up,player).Raycast(ray,out float length)) return false;
        point = ray.GetPoint(length);
        return true;
    }

    static int Axis(bool negative, bool positive) => (positive ? 1 : 0) - (negative ? 1 : 0);

    internal void AnimateActors(WoodlandGathering gathering)
    {
        foreach (var actor in actors)
            actor.Animate(gathering,self.Figure.position,actor == self, actor == self && aimReady ? aim : actor.State.Aim);
        gathering?.Animate();
    }

    internal Intent Update(WoodlandBagUI bag, WoodlandGathering gathering, WoodlandFauna fauna, bool interactive)
    {
        AnimateActors(gathering);
        fauna?.Animate();
        bag.Update(interactive,self.Figure.position,yaw);
        bag.Hud.SetAmmo(bag.State,self.State);
        if (bag.Build.Update(camera,self.Figure.position,interactive,gathering))
            gathering.Suspend(bag);
        else
        {
            gathering.Update(bag,camera,self.Figure.position,interactive);
        }
        var key = Keyboard.current;
        var mouse = Mouse.current;
        var input = new Intent { Aim = aim, Pitch = pitch };
        Item held = bag.State.Slots.Length > 0 ? bag.State.Slots[bag.State.Selected].Kind : Item.None;
        bool combatReady = held is Item.Bow or Item.Pistol && !bag.Open && !bag.Build.Open && !bag.Hud.Dead;
        aiming = false;
        if (bag.Open || bag.Hud.Dead || !interactive) Drag.End();
        else if (Application.isFocused && key != null && interactive)
        {
            bool orbiting = Drag.Update(mouse,ref yaw);
            if (key.zKey.wasPressedThisFrame || key.yKey.wasPressedThisFrame) yaw -= 90;
            if (mouse != null)
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0) SetOrbit(yaw,distance - Mathf.Sign(wheel)*3);
                var pos = self.Figure.position;
                var ray = camera.ScreenPointToRay(mouse.position.ReadValue());
                if (!orbiting && AimPoint(pos,ray,out var point))
                {
                    var dir = point - WoodlandSight.Eye(pos,aim,self.State.Lean,self.State.Crouch != 0);
                    var flat = new Vector3(dir.x,0,dir.z);
                    if (flat.sqrMagnitude > .01f)
                    {
                        wantAim = Mathf.Atan2(dir.x,dir.z) * Mathf.Rad2Deg;
                        wantPitch = Mathf.Clamp(Mathf.Atan2(dir.y,flat.magnitude)*Mathf.Rad2Deg,-75,75);
                    }
                }
                aiming = combatReady && mouse.rightButton.isPressed && !bag.Overlay.BlocksPointer;
                if (held == Item.Bow && combatReady && mouse.leftButton.wasPressedThisFrame &&
                    !bag.Overlay.BlocksPointer &&
                    self.State.Nocked != 0 && self.State.Draw >= WoodlandBow.MinDraw*255)
                    bag.Request(BagAction.Shoot);
                if (held == Item.Pistol && combatReady && mouse.leftButton.wasPressedThisFrame &&
                    !bag.Overlay.BlocksPointer)
                {
                    if (self.State.Loaded == 0) WoodlandAudio.Current?.Play("EmptyClick");
                    bag.Request(BagAction.Shoot);
                }
                if (held == Item.Pistol && key.rKey.wasPressedThisFrame && !bag.Build.Open)
                {
                    WoodlandAudio.Current?.Play("PistolReload");
                    bag.Request(BagAction.Reload);
                }
            }
            aim = WoodlandSight.Turn(aim,wantAim,Time.deltaTime);
            pitch = Mathf.MoveTowards(pitch,wantPitch,WoodlandSight.TurnRate*Time.deltaTime);
            input.Aim = aim;
            input.Pitch = pitch;
            input.Aiming = (byte)(aiming ? 1 : 0);
            input.Lean = Axis(key.qKey.isPressed,key.eKey.isPressed);
            input.Crouch = (byte)(key.leftCtrlKey.isPressed || key.rightCtrlKey.isPressed ? 1 : 0);
            input.Sprint = (byte)(key.leftShiftKey.isPressed || key.rightShiftKey.isPressed ? 1 : 0);
        }
        Cursor.SetCursor(combatReady ? combat : Resources.Load<Texture2D>("WoodlandBuild/Cursor"),
            combatReady ? new Vector2(8,8) : new Vector2(1,1), CursorMode.Auto);
        if (!bag.Hud.Dead && Application.isFocused && key != null && interactive)
        {
            var move = new Vector3(
                Axis(key.aKey.isPressed || key.leftArrowKey.isPressed, key.dKey.isPressed || key.rightArrowKey.isPressed),
                0,
                Axis(key.sKey.isPressed || key.downArrowKey.isPressed, key.wKey.isPressed || key.upArrowKey.isPressed));
            move = Quaternion.Euler(0,yaw,0)*move.normalized;
            input.Move = new Vector2(move.x,move.z);
        }
        Follow(self.Figure.position);
        return input;
    }
}
