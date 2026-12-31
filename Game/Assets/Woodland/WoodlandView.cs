using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static WoodlandWire;
using Pose = WoodlandWire.Pose;
using Site = WoodlandSites.Site;

public sealed class WoodlandView
{
    sealed class Survivor
    {
        public readonly Transform Figure;
        public readonly int Slot;
        readonly GameObject model;
        readonly AnimationClip idle;
        readonly WoodlandMotion motion;
        readonly WoodlandFirearmPose firearm;
        readonly Transform hand, head;
        readonly Vector3 rest;
        WoodlandFade fade;
        GameObject equipped, gore, stump;
        Light torch;
        LineRenderer laserBeam;
        Item previous;
        byte previousSwing, previousDraw;
        bool toolWasSwinging, toolHitPlayed;
        float previousToolPhase;
        Vector3 lastPose, lastShown, lastMove;
        float travel;
        public Pose State;
        public float Received;
        public CapsuleCollider Hit;

        public Transform MuzzleFor(byte kind) =>
            Figure.gameObject.activeInHierarchy && State.Dead==0 ? firearm.MuzzleFor(kind) : null;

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
            firearm = new WoodlandFirearmPose(Figure,model);
            foreach (var joint in model.GetComponentsInChildren<Transform>(true))
            {
                if (joint.name == "CC_Base_R_Hand") hand = joint;
                if (joint.name == "CC_Base_Head") head = joint;
            }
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
            if (!Figure.gameObject.activeSelf)
            {
                if (laserBeam) laserBeam.enabled=false;
                Figure.position = pose.Position;
                lastPose = pose.Position;
                lastShown = pose.Position;
                lastMove = Vector3.zero;
                travel = 0;
                Figure.gameObject.SetActive(true);
            }
        }

        public void Animate(WoodlandGathering gathering, Vector3 listener, bool own, IEnumerable<Site> sites, bool localAiming, WoodlandWorld world)
        {
            bool dead = State.Dead != 0;
            bool visible = own || dead || Time.unscaledTime - Received <= .45f;
            if (!own) fade.Set(WoodlandSight.Fade(fade.Alpha,visible,Time.deltaTime));
            if (!visible && (own || fade.Alpha <= 0)) Figure.gameObject.SetActive(false);
            else if (visible || fade.Alpha > 0) Figure.gameObject.SetActive(true);
            if (!Figure.gameObject.activeSelf)
            {
                WoodlandAudio.Current?.HearWalker(Slot,State.Position,State.Crouch,own,false,
                    footing: world.PoiWoodFloor(State.Position) ? Footing.Wood : WoodlandFooting.At(sites,State.Position));
                return;
            }
            float dt = Mathf.Max(Time.deltaTime, .0001f);
            float poseStep = Vector3.Distance(State.Position, lastPose);
            lastPose = State.Position;
            Figure.position = Vector3.Lerp(Figure.position, State.Position, 1-Mathf.Exp(-22*Time.deltaTime));
            var move = Figure.position - lastShown;
            move.y = 0;
            lastShown = Figure.position;
            if (poseStep > 3f)
            {
                travel = 0;
                move = Vector3.zero;
                lastMove = Vector3.zero;
            }
            else
            {
                travel = Mathf.Lerp(travel, move.magnitude / dt, 1-Mathf.Exp(-14*dt));
                if (move.sqrMagnitude > .0001f) lastMove = move;
                else if (travel > .35f) move = lastMove;
            }
            bool carriesFirearm = WoodlandArms.Firearm(State.Equipped);
            bool carriesBow = State.Equipped == Item.Bow;
            bool carriesTool = WoodlandToolSwing.IsTool(State.Equipped);
            // Remove last frame's procedural overlay before sampling the next gait.
            firearm.Restore();
            bool melee = State.Equipped != Item.Bow && !carriesFirearm && !carriesTool &&
                !WoodlandArms.Thrown(State.Equipped) && !WoodlandArms.Mine(State.Equipped);
            float swing = melee ? 1f - State.Swing/255f : 0f;
            if (!dead && motion != null) motion.Play(model, Time.time, travel, State.Crouch != 0, State.Swing > 8 ? swing : 0, melee, move, State.Aim,carriesFirearm || carriesBow || carriesTool);
            else if (idle && !dead) idle.SampleAnimation(model,Time.time % idle.length);
            if (model) WoodlandGore.CollapseArm(model.transform,dead && State.Gore != 0);
            if (Hit)
            {
                float height = dead ? .48f : State.Crouch != 0 ? WoodlandGun.CrouchHeight : WoodlandGun.PlayerHeight;
                Hit.height = Mathf.Max(height,Hit.radius*2);
                Hit.center = new Vector3(0,Hit.height*.5f,0);
                Hit.enabled = !dead;
            }
            if (State.Equipped != previous || (!dead && !equipped && State.Equipped != Item.None))
            {
                if (equipped) Object.Destroy(equipped);
                equipped = dead ? null : gathering.Equip(State.Equipped,hand,Figure);
                firearm.SetWeapon(equipped,State.Equipped,carriesFirearm ? gathering.FirearmDirection : Vector3.zero,
                    carriesBow ? gathering.Art.Paint(0xd5c4a0) : null);
                previous = State.Equipped;
                toolWasSwinging = toolHitPlayed = false;
                fade = new WoodlandFade(Figure.gameObject,fade.Alpha);
            }
            if ((carriesFirearm || carriesBow || carriesTool) && equipped) equipped.SetActive(!dead);
            if (!dead && State.Swing > previousSwing+80 && !WoodlandArms.Firearm(State.Equipped) &&
                !carriesTool && !WoodlandArms.Thrown(State.Equipped) && !WoodlandArms.Mine(State.Equipped))
                gathering.Hit(State.Equipped,State.Position,Vector3.Distance(listener,State.Position));
            bool toolSwinging = !dead && carriesTool && State.Swing > 0;
            float toolPhase = toolSwinging ? Mathf.Clamp01(1f-State.Swing/255f+
                Mathf.Min(.06f,Time.unscaledTime-Received)/WoodlandInventory.StrikeInterval) : 0f;
            bool newToolSwing = toolSwinging && (!toolWasSwinging || State.Swing > previousSwing+80);
            if (newToolSwing) toolHitPlayed = false;
            else if (toolSwinging) toolPhase = Mathf.Max(toolPhase,previousToolPhase);
            if (toolSwinging && !toolHitPlayed && toolPhase >= WoodlandToolSwing.ImpactPhase)
            {
                toolHitPlayed = true;
                gathering.Hit(State.Equipped,State.Position,Vector3.Distance(listener,State.Position));
            }
            toolWasSwinging = toolSwinging;
            previousToolPhase = toolPhase;
            if (!dead && equipped && State.Equipped == Item.Spear)
            {
                float arc = Mathf.Sin(Mathf.PI*State.Swing/255f);
                equipped.transform.localRotation = Quaternion.Euler(0,0,65-95*arc);
            }
            if (own && State.Equipped == Item.Bow && previousDraw < 40 && State.Draw >= 40) WoodlandAudio.Current?.Play("BowDraw");
            previousDraw = State.Equipped == Item.Bow ? State.Draw : (byte)0;
            previousSwing = State.Swing;
            WoodlandAudio.Current?.HearWalker(Slot,Figure.position,State.Crouch,own,!dead,
                footing: world.PoiWoodFloor(Figure.position) ? Footing.Wood : WoodlandFooting.At(sites,Figure.position));
            if (dead)
            {
                Figure.rotation = Quaternion.Euler(0,State.Aim,82);
                Figure.localScale = Vector3.one;
                if (model) model.transform.localPosition = rest;
                ShowGore(gathering,true);
            }
            else
            {
                Figure.rotation = Quaternion.Euler(0,State.Aim,-State.Lean*12);
                if (model)
                    model.transform.localPosition = rest+
                        Figure.InverseTransformDirection(WoodlandSight.LeanShift(State.Aim,State.Lean))*.55f;
                Figure.localScale = State.Crouch != 0 && (motion == null || !motion.HasCrouch) ? new Vector3(1,.68f,1) : Vector3.one;
                float stride = motion != null ? motion.StridePhase : Time.time;
                if (carriesFirearm && equipped)
                    firearm.Apply(State.Pitch,State.Swing/255f,own ? localAiming : State.FirearmAiming,travel,State.Crouch != 0,stride);
                else if (carriesBow && equipped)
                    firearm.ApplyBow(State.Pitch,State.Draw/255f,State.Nocked != 0,travel,stride);
                else if (carriesTool && equipped)
                    firearm.ApplyTool(toolPhase,travel,State.Crouch != 0,stride);
                else if (equipped) firearm.ApplyHandheld();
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
            if (!own) ShowLaser(State.Accessory == Item.Laser && !dead,State.FirearmAiming && State.HasLaserMark != 0 && visible,
                State.LaserMark);
        }

        public void ShowLaser(bool fitted,bool drawing,Vector3 target)
        {
            bool mounted=firearm.LaserEmitter(fitted,out var origin);
            bool show=mounted && drawing && (target-origin).sqrMagnitude>.0001f && State.Dead==0 && Figure.gameObject.activeSelf;
            if (!show) { if(laserBeam) laserBeam.enabled=false; return; }
            if (!laserBeam)
            {
                laserBeam=new GameObject("Red laser beam").AddComponent<LineRenderer>();
                laserBeam.transform.SetParent(Figure,false);
                laserBeam.useWorldSpace=true; laserBeam.positionCount=2;
                laserBeam.alignment=LineAlignment.View;
                laserBeam.startWidth=.025f; laserBeam.endWidth=.033f;
                laserBeam.shadowCastingMode=ShadowCastingMode.Off; laserBeam.receiveShadows=false;
                laserBeam.sharedMaterial=new Material(Resources.Load<Shader>("WoodlandBlueprint")) {color=new Color(1f,.025f,.025f,.94f)};
            }
            // End the beam at the cursor's world mark or the first obstruction.
            var delta=target-origin; float length=delta.magnitude; var direction=delta/length;
            foreach(var hit in Physics.RaycastAll(origin,direction,length,~0,QueryTriggerInteraction.Collide))
            {
                if (hit.collider.transform.IsChildOf(Figure) || hit.distance>=length) continue;
                length=hit.distance;
            }
            laserBeam.SetPosition(0,origin);
            laserBeam.SetPosition(1,origin+direction*Mathf.Max(0,length-.008f));
            laserBeam.enabled=true;
        }

        public Vector3 ReloadIndicatorPoint => head ? head.position+Vector3.up*.29f :
            Figure.position+Vector3.up*((State.Crouch != 0 ? WoodlandGun.CrouchHeight : WoodlandGun.PlayerHeight)+.23f);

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
    readonly List<(ShotState Shot,float Received)> pendingShots = new();
    readonly Light sun;
    readonly Texture2D combat;
    public readonly OrbitDrag Drag = new();
    float yaw = 154, distance = 31, aim, pitch, wantAim, wantPitch;
    bool aiming;
    float clock = WoodlandClock.StartSeconds, clockAge;
    bool skyAimed;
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
        var sunData = sun.GetUniversalAdditionalLightData();
        sunData.usePipelineSettings = false;
        sunData.softShadowQuality = SoftShadowQuality.High;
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

    public void Accept(Pose pose) => actors[pose.Slot].Accept(pose);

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
        var turn = Quaternion.Euler(Mathf.Lerp(elevation,8,night),Mathf.Lerp(70,250,day),0);
        // Tiny per-frame sun turns rebuild the shadow map and make edges crawl.
        if (!skyAimed || Quaternion.Angle(sun.transform.rotation,turn) >= .12f)
        {
            sun.transform.rotation = turn;
            skyAimed = true;
        }
        sun.color = Color.Lerp(new Color(1,.93f,.81f),new Color(.55f,.64f,.86f),night);
        sun.intensity = Mathf.Lerp(1.65f,.22f,night);
        RenderSettings.ambientLight = Color.Lerp(new Color(.55f,.65f,.69f),new Color(.12f,.14f,.2f),night);
        RenderSettings.fogColor = Color.Lerp(new Color(.54f,.68f,.65f),new Color(.08f,.1f,.14f),night);
        if (camera) camera.backgroundColor = RenderSettings.fogColor;
    }

    internal void SetOrbit(float degrees, float zoom)
    {
        yaw = degrees;
        distance = Mathf.Clamp(zoom,WoodlandSight.MinZoom,WoodlandSight.MaxZoom);
    }

    internal void Follow(Vector3 pos)
    {
        world.Draw(pos);
        float zoom = distance;
        if (self.State.Dead != 0) zoom = Mathf.Min(zoom,WoodlandSight.MinZoom);
        var target = pos + Vector3.up * (self.State.Crouch != 0 ? .72f : 1.05f)
            + self.Figure.right * (self.State.Lean * .55f);
        var angle = Quaternion.Euler(WoodlandSight.Pitch,yaw,0);
        rig.transform.SetPositionAndRotation(target - angle*Vector3.forward*zoom,angle);
        world.Hut?.Cutaway(pos,rig.transform.position);
        rig.Lens.FieldOfView = WoodlandSight.VerticalFov;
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
            if (world.Hut != null && world.Hut.CameraHidden(hit.collider)) continue;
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

    internal void AnimateActors(WoodlandGathering gathering, IEnumerable<Site> sites = null)
    {
        foreach (var actor in actors) actor.Animate(gathering,self.Figure.position,actor == self,sites,aiming,world);
        gathering?.Animate(self.Figure.position);
    }

    public void QueueShot(ShotState shot)
    {
        if (shot.Kind is (byte)ShotFx.Throw or (byte)ShotFx.Blast) return;
        if (pendingShots.Count>=64) pendingShots.RemoveAt(0);
        pendingShots.Add((shot,Time.unscaledTime));
    }

    void FlushShots(WoodlandFauna fauna)
    {
        if (fauna==null) { pendingShots.Clear(); return; }
        for (int i=pendingShots.Count-1;i>=0;i--)
        {
            var (shot,received)=pendingShots[i];
            Transform muzzle=null;
            int slot=shot.Shooter-1;
            if (slot>=0 && slot<actors.Length) muzzle=actors[slot].MuzzleFor(shot.Kind);
            else if (shot.Shooter==0)
            {
                // Older servers did not identify the shooter. Only use a
                // nearby, visible actor carrying the matching firearm type.
                float best=1.5f*1.5f;
                foreach (var actor in actors)
                {
                    var candidate=actor.MuzzleFor(shot.Kind);
                    if (!candidate) continue;
                    var state=actor.State;
                    float d=(WoodlandGun.Muzzle(state.Position,state.Aim,state.Pitch,state.Lean,state.Crouch!=0)-shot.From).sqrMagnitude;
                    if (d>=best) continue;
                    best=d; muzzle=candidate;
                }
            }
            if (muzzle) fauna.Accept(shot,muzzle);
            // Equipment and pose messages may arrive after the shot. Never
            // substitute the server origin (which can lie inside the hands).
            if (muzzle || Time.unscaledTime-received>.15f) pendingShots.RemoveAt(i);
        }
    }

    internal Intent Update(WoodlandBagUI bag, WoodlandGathering gathering, WoodlandFauna fauna, bool interactive)
    {
        AnimateActors(gathering,bag?.Build.Sites.Values);
        FlushShots(fauna);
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
        bool combatReady = WoodlandArms.Combat(held) && !bag.Open && !bag.Build.Open && !bag.Hud.Dead;
        aiming = false;
        if (bag.Open || bag.Hud.Dead || !interactive) Drag.End();
        else if (Application.isFocused && key != null && interactive)
        {
            bool orbiting = Drag.Update(mouse,ref yaw);
            if (WoodlandBinds.Pressed(WoodlandAction.RotateCamera)) yaw -= 90;
            if (mouse != null)
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0 && !bag.Overlay.BlocksPointer) SetOrbit(yaw,distance - Mathf.Sign(wheel)*3);
                var pos = self.Figure.position;
                var ray = camera.ScreenPointToRay(mouse.position.ReadValue());
                if (!orbiting && AimPoint(pos,ray,out var point))
                {
                    point = WoodlandSight.ClearMark(pos,point,aim);
                    input.Mark = point;
                    input.Aimed = 1;
                    var dir = point - WoodlandSight.Eye(pos,aim,self.State.Lean,self.State.Crouch != 0);
                    var flat = new Vector3(dir.x,0,dir.z);
                    if (flat.sqrMagnitude > .01f)
                    {
                        wantAim = Mathf.Atan2(dir.x,dir.z) * Mathf.Rad2Deg;
                        wantPitch = Mathf.Clamp(Mathf.Atan2(dir.y,flat.magnitude)*Mathf.Rad2Deg,-75,75);
                    }
                }
                aiming = combatReady && WoodlandBinds.Held(WoodlandAction.Aim) && !bag.Overlay.BlocksPointer;
                if (held == Item.Bow && combatReady && WoodlandBinds.Pressed(WoodlandAction.Fire) &&
                    !bag.Overlay.BlocksPointer &&
                    self.State.Nocked != 0 && self.State.Draw >= WoodlandBow.MinDraw*255)
                    bag.Request(BagAction.Shoot);
                if ((WoodlandArms.Firearm(held) || WoodlandArms.Thrown(held) || WoodlandArms.Mine(held)) &&
                    combatReady && WoodlandBinds.Pressed(WoodlandAction.Fire) && !bag.Overlay.BlocksPointer)
                {
                    if (WoodlandArms.Firearm(held) && self.State.Loaded == 0) WoodlandAudio.Current?.Play("EmptyClick");
                    if (!WoodlandArms.Automatic(held)) bag.Request(BagAction.Shoot);
                }
                if ((WoodlandArms.Firearm(held) || WoodlandArms.MagItem(held) || held == Item.C4) && WoodlandBinds.Pressed(WoodlandAction.Reload) && !bag.Build.Open)
                {
                    WoodlandAudio.Current?.Play(WoodlandArms.Held(held) < .5f ? "PistolReload" : "RifleReload");
                    bag.Request(BagAction.Reload);
                }
                input.Fire = (byte)(combatReady && WoodlandArms.ContinuousFire(held,WoodlandBinds.Held(WoodlandAction.Fire)) &&
                    !bag.Overlay.BlocksPointer ? 1 : 0);
            }
            aim = WoodlandSight.Turn(aim,wantAim,Time.deltaTime);
            pitch = Mathf.MoveTowards(pitch,wantPitch,WoodlandSight.TurnRate*Time.deltaTime);
            input.Aim = aim;
            input.Pitch = pitch;
            input.Aiming = (byte)(aiming ? 1 : 0);
            input.Lean = Axis(WoodlandBinds.Held(WoodlandAction.LeanLeft),WoodlandBinds.Held(WoodlandAction.LeanRight));
            input.Crouch = (byte)(WoodlandBinds.Held(WoodlandAction.Crouch) ? 1 : 0);
            input.Sprint = (byte)(WoodlandBinds.Held(WoodlandAction.Sprint) ? 1 : 0);
        }
        if (interactive)
            Cursor.SetCursor(combatReady ? combat : Resources.Load<Texture2D>("WoodlandBuild/Cursor"),
                combatReady ? new Vector2(8,8) : new Vector2(1,1), CursorMode.Auto);
        if (!bag.Hud.Dead && Application.isFocused && key != null && interactive)
        {
            var move = new Vector3(
                Axis(WoodlandBinds.Held(WoodlandAction.MoveLeft), WoodlandBinds.Held(WoodlandAction.MoveRight)),
                0,
                Axis(!bag.BlocksBack && WoodlandBinds.Held(WoodlandAction.MoveBack), WoodlandBinds.Held(WoodlandAction.MoveForward)));
            move = Quaternion.Euler(0,yaw,0)*move.normalized;
            input.Move = new Vector2(move.x,move.z);
        }
        bool laserFitted = bag.State.Slots.Length>0 && WoodlandAccessories.Fits(held,bag.State.Slots[bag.State.Selected].Accessory) &&
            bag.State.Slots[bag.State.Selected].Accessory==Item.Laser && !bag.Hud.Dead;
        self.ShowLaser(laserFitted,aiming && input.Aimed!=0,input.Mark);
        Follow(self.Figure.position);
        float reloadAge = Mathf.Max(0,Time.unscaledTime-self.Received);
        bool showReload = interactive && !bag.Hud.Dead && self.State.Dead == 0 && self.Figure.gameObject.activeSelf &&
            held == self.State.Equipped && self.State.Reload.Active(reloadAge);
        bag.ShowReload(camera,self.ReloadIndicatorPoint,self.State.Reload.Progress(reloadAge),showReload);
        return input;
    }
}
