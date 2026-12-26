using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Plays Humanoid locomotion retargeted onto the survival rig. Aim stays on the
// figure yaw; walk, run and sprint pick the clip that matches travel relative to
// that facing. Crouch keeps that walk cycle and lowers the Humanoid pose.
// After 30 seconds of standing idle the long-idle fidget plays once and returns to idle.
// Standing idle uses the Mixamo body clip; neck and head keep the original idle look.
// Idle skips foot IK so the Mixamo stance stays straight on this rig.
// Standing rotation plays the Mixamo left and right turn steps while aim yaw changes.
// The melee swing still comes from the Blender clip.
public sealed class WoodlandMotion
{
    public readonly AnimationClip Idle, HeadIdle, Walk, Run, CrouchIdle, CrouchWalk, Swing, IdleFidget, LeftTurn, RightTurn;
    const float IdleFidgetAfter = 30f;
    const float IdleFidgetFade = .2f;
    const float TurnFade = .12f;
    const float TurnHold = .16f;
    const float TurnStartAngle = .4f;
    const float TurnAuthoredRate = 120f;
    readonly AnimationClip[] walk = new AnimationClip[8];
    readonly AnimationClip[] run = new AnimationClip[8];
    readonly AnimationClip[] sprint = new AnimationClip[8];
    readonly Transform[] bones;
    readonly Quaternion restRotation;
    readonly Dictionary<string, Transform> posed = new();
    readonly Vector3[] posA, scaleA;
    readonly Quaternion[] rotA;
    static GameObject rig;
    Animator animator;
    HumanPoseHandler crouchPose;
    HumanPose pose;
    PlayableGraph graph;
    AnimationMixerPlayable mixer;
    AnimationClip boundIdle, boundFidget, boundA, boundB, boundTurn;
    float walkTime, runTime, crouchTime, crouchWalkTime, phase;
    float idleStill, fidgetAge, idleBreak, turnAge, turnClock, turnHold, heldYawRate, lastAim, lastPlayTime;
    int gaitMode, turnSign;
    bool humanoid, haveAim, turning, fidgeting;

    static readonly string[] Dir =
    {
        "Forward", "ForwardRight", "Right", "BackwardRight",
        "Backward", "BackwardLeft", "Left", "ForwardLeft"
    };

    WoodlandMotion(GameObject model, AnimationClip idle, AnimationClip headIdle, AnimationClip walkClip, AnimationClip runClip,
        AnimationClip crouchIdle, AnimationClip crouchWalk, AnimationClip swing)
    {
        Idle = idle;
        HeadIdle = headIdle;
        Walk = walkClip;
        Run = runClip;
        CrouchIdle = crouchIdle;
        CrouchWalk = crouchWalk;
        Swing = swing;
        bones = model.GetComponentsInChildren<Transform>(true);
        restRotation = model.transform.localRotation;
        posA = new Vector3[bones.Length];
        scaleA = new Vector3[bones.Length];
        rotA = new Quaternion[bones.Length];
        CacheRig();
        LoadHumanoid();
        IdleFidget = LoadIdleFidget();
        LeftTurn = LoadTurn("XBotLeftTurn");
        RightTurn = LoadTurn("XBotRightTurn");
        if (!LeftTurn || !RightTurn)
            Debug.LogWarning($"Standing turn clips missing: left={(LeftTurn ? LeftTurn.name : "none")} right={(RightTurn ? RightTurn.name : "none")}");
        humanoid = walk[0] && BindAnimator(model);
        if (!humanoid && model.TryGetComponent<Animator>(out var existing)) existing.enabled = false;
    }

    public bool HasCrouch => CrouchIdle || CrouchWalk;

    public static WoodlandMotion Load(GameObject model, AnimationClip idle)
    {
        if (!model) return null;
        AnimationClip walk = null, run = null, crouchIdle = null, crouchWalk = null, swing = null;
        foreach (var clip in Resources.LoadAll<AnimationClip>("Animpic/Survival/Character/Male_Survival_Anims"))
        {
            if (!clip || clip.length <= 0) continue;
            string name = clip.name;
            if (name.Contains("CrouchWalk")) crouchWalk = clip;
            else if (name.Contains("CrouchIdle") || name.Contains("Crouch")) crouchIdle = clip;
            else if (name.Contains("Walk")) walk = clip;
            else if (name.Contains("Run")) run = clip;
            else if (name.Contains("Swing")) swing = clip;
        }
        var stand = LoadStandIdle();
        var headIdle = idle;
        if (stand) idle = stand;
        if (!idle && !walk) return null;
        return new WoodlandMotion(model, idle, headIdle, walk, run, crouchIdle, crouchWalk, swing);
    }

    public void Play(GameObject model, float time, float speed, bool crouch, float swing, bool melee)
        => Play(model, time, speed, crouch, swing, melee, Vector3.zero, 0f);

    public void Play(GameObject model, float time, float speed, bool crouch, float swing, bool melee, Vector3 move, float aim)
    {
        if (!model) return;
        if (!humanoid)
        {
            PlayGeneric(model, time, speed, crouch, swing, melee);
            return;
        }

        if (!BindAnimator(model))
        {
            PlayGeneric(model, time, speed, crouch, swing, melee);
            return;
        }

        bool moving = speed > .35f;
        if (crouch || !moving || speed <= (gaitMode > 0 ? 3.9f : 4.2f)) gaitMode = 0;
        else if (speed > (gaitMode == 2 ? 4.8f : 5.1f)) gaitMode = 2;
        else gaitMode = 1;
        bool sprinting = !crouch && gaitMode == 2;
        var gait = crouch || gaitMode == 0 ? walk : sprinting ? sprint : run;
        float authored = crouch ? 2f : sprinting ? 6f : gaitMode == 1 ? 4f : 2f;
        float rate = moving ? Mathf.Clamp(speed / authored, .55f, 1.7f) : 1f;
        if (moving) phase += Time.deltaTime * rate;

        bool swinging = melee && swing > .02f;
        bool walking = speed > 2.1f;
        bool standing = !crouch && !walking && !swinging;
        float dt = Time.deltaTime;
        if (haveAim)
        {
            float step = time - lastPlayTime;
            if (step > .0001f && step < .25f) dt = step;
        }
        lastPlayTime = time;
        float yawDelta = haveAim ? Mathf.DeltaAngle(lastAim, aim) : 0f;
        lastAim = aim;
        haveAim = true;
        bool looking = Mathf.Abs(yawDelta) >= TurnStartAngle;
        bool canTurn = standing && (LeftTurn || RightTurn);
        if (canTurn && looking)
        {
            int want = yawDelta > 0f ? 1 : -1;
            if (turnHold <= 0f || want != turnSign)
            {
                turnClock = 0f;
                turnAge = 0f;
                turnSign = want;
            }
            heldYawRate = yawDelta / Mathf.Max(dt, .0001f);
            turnHold = TurnHold;
        }
        else
        {
            turnHold = Mathf.Max(0f, turnHold - dt);
            if (crouch || swinging || walking) turnHold = 0f;
        }
        turning = turnHold > 0f && (LeftTurn || RightTurn) && !crouch && !swinging;
        float yawRate = turning ? heldYawRate : 0f;
        if (standing) idleBreak = 0f;
        else idleBreak += dt;
        if (idleBreak >= .18f || turning || looking || !standing)
        {
            idleStill = 0f;
            fidgeting = false;
            fidgetAge = 0f;
        }
        else if (standing) idleStill += dt;
        if (IdleFidget && standing && !turning && !looking && idleStill >= IdleFidgetAfter)
            fidgeting = true;
        if (fidgeting) fidgetAge += dt;
        if (fidgeting && fidgetAge >= IdleFidget.length + IdleFidgetFade)
        {
            fidgeting = false;
            fidgetAge = 0f;
            idleStill = 0f;
        }
        float fidgetFade = 0f;
        if (fidgeting)
        {
            if (fidgetAge < IdleFidgetFade) fidgetFade = fidgetAge / IdleFidgetFade;
            else if (fidgetAge > IdleFidget.length) fidgetFade = 1f - Mathf.Clamp01((fidgetAge - IdleFidget.length) / IdleFidgetFade);
            else fidgetFade = 1f;
        }
        bool fidget = fidgetFade > 0f;
        if (turning) turnAge += dt;
        else turnAge = Mathf.Max(0f, turnAge - dt);
        float turnFade = Mathf.Clamp01(turnAge / TurnFade);
        AnimationClip turnClip = turnSign < 0 ? LeftTurn ?? RightTurn : RightTurn ?? LeftTurn;
        if (turning && turnClip)
        {
            float turnRate = Mathf.Clamp(Mathf.Abs(yawRate) / TurnAuthoredRate, .75f, 1.85f);
            turnClock += dt * turnRate;
        }
        else if (turnFade <= 0f) turnClock = 0f;

        AnimationClip idleClip = Idle ? Idle : boundIdle;
        float idleWeight = 1f;
        if (turning || turnFade > 0f) moving = false;
        AnimationClip clipA = idleClip, clipB = idleClip;
        float split = 0f;
        if (moving)
        {
            Pick(gait, move, aim, out clipA, out clipB, out split);
            if (!clipA) clipA = gait[0] ?? Walk;
            if (!clipB) clipB = clipA;
            idleWeight = speed < 1.1f ? 1f - Mathf.InverseLerp(.35f, 1.1f, speed) : 0f;
        }
        if (!clipA) clipA = idleClip;
        if (!clipB) clipB = clipA;
        if (!idleClip) idleClip = clipA;

        float idleClock = idleClip ? time % idleClip.length : 0f;
        float fidgetClock = IdleFidget ? Mathf.Min(fidgetAge, IdleFidget.length) : 0f;
        float clockA = clipA ? Mathf.Repeat(phase, 1f) * clipA.length : 0f;
        float clockB = clipB ? Mathf.Repeat(phase, 1f) * clipB.length : 0f;
        Bind(0, idleClip, idleClock, false);
        Bind(1, fidget ? IdleFidget : idleClip, fidgetClock, false);
        Bind(2, clipA, clockA, true);
        Bind(3, clipB, clockB, true);
        Bind(4, turnClip ? turnClip : idleClip, turnClip ? Mathf.Repeat(turnClock, turnClip.length) : 0f, false);
        float turnWeight = (turning || turnFade > 0f) ? turnFade : 0f;
        float standWeight = idleWeight * (1f - turnWeight);
        mixer.SetInputWeight(0, standWeight * (1f - fidgetFade));
        mixer.SetInputWeight(1, standWeight * fidgetFade);
        mixer.SetInputWeight(2, (1f - idleWeight) * (1f - split));
        mixer.SetInputWeight(3, (1f - idleWeight) * split);
        mixer.SetInputWeight(4, idleWeight * turnWeight);
        graph.Evaluate(0f);
        model.transform.localRotation = restRotation;
        model.transform.localScale = Vector3.one;
        if (crouch) ApplyCrouch(model);
        ApplyIdleHead(model, time, idleWeight * (1f - fidgetFade) * (1f - turnWeight));

        if (Swing && melee && swing > .02f)
            OverlaySwing(model, swing);
    }

    void ApplyCrouch(GameObject model)
    {
        if (crouchPose == null)
            crouchPose = new HumanPoseHandler(animator.avatar, model.transform);
        crouchPose.GetHumanPose(ref pose);
        pose.bodyPosition += Vector3.down * .28f;
        SetMuscle("Spine Front-Back", .22f);
        SetMuscle("Chest Front-Back", .12f);
        SetMuscle("Left Upper Leg Front-Back", .62f);
        SetMuscle("Right Upper Leg Front-Back", .62f);
        SetMuscle("Left Lower Leg Stretch", -.78f);
        SetMuscle("Right Lower Leg Stretch", -.78f);
        crouchPose.SetHumanPose(ref pose);
    }

    void SetMuscle(string name, float value)
    {
        for (int i = 0; i < HumanTrait.MuscleCount; i++)
            if (HumanTrait.MuscleName[i] == name) { pose.muscles[i] = value; return; }
    }

    void PlayGeneric(GameObject model, float time, float speed, bool crouch, float swing, bool melee)
    {
        if (animator) animator.enabled = false;
        bool moving = speed > .35f;
        AnimationClip clip = crouch
            ? (moving ? CrouchWalk ?? CrouchIdle ?? Idle : CrouchIdle ?? Idle)
            : moving && speed > 5.1f && Run ? Run
            : moving && Walk ? Walk
            : Idle;
        if (!clip) return;

        float reference = crouch ? 1.7f : speed > 5.1f ? 6.4f : 3.7f;
        float rate = moving ? Mathf.Clamp(speed / reference, .55f, 1.45f) : 1f;
        float step = Time.deltaTime * rate;
        if (clip == Walk) walkTime += step;
        else if (clip == Run) runTime += step;
        else if (clip == CrouchWalk) crouchWalkTime += step;
        else if (clip == CrouchIdle) crouchTime += step;
        float clock = clip == Idle ? time : clip == Walk ? walkTime : clip == Run ? runTime : clip == CrouchWalk ? crouchWalkTime : crouchTime;

        AnimationClip idleClip = crouch ? CrouchIdle ?? Idle : Idle;
        float blend = 1f;
        if (moving && idleClip && clip != idleClip && speed < 1.1f)
            blend = Mathf.InverseLerp(.35f, 1.1f, speed);

        if (idleClip && clip != idleClip && blend < 1f)
        {
            Sample(model, idleClip, time % idleClip.length);
            Capture();
            Sample(model, clip, clock % clip.length);
            ApplyBlend(blend);
        }
        else Sample(model, clip, clock % clip.length);

        float headWeight = !moving && !crouch ? 1f : moving && speed < 1.1f ? 1f - Mathf.InverseLerp(.35f, 1.1f, speed) : 0f;
        ApplyIdleHead(model, time, headWeight);

        if (Swing && melee && swing > .02f)
            OverlaySwing(model, swing);
    }

    void Pick(AnimationClip[] gait, Vector3 move, float aim, out AnimationClip a, out AnimationClip b, out float split)
    {
        a = b = null;
        split = 0f;
        move.y = 0f;
        if (move.sqrMagnitude < .0001f) move = Quaternion.Euler(0f, aim, 0f) * Vector3.forward;
        var local = Quaternion.Euler(0f, -aim, 0f) * move;
        float angle = Mathf.Repeat(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, 360f);
        int sector = Mathf.FloorToInt(angle / 45f) % 8;
        split = (angle - sector * 45f) / 45f;
        if (split < .2f) split = 0f;
        else if (split > .8f) { sector = (sector + 1) % 8; split = 0f; }
        a = gait[sector] ?? gait[0];
        b = gait[(sector + 1) % 8] ?? a;
        if (!a) a = b;
        if (a == b) split = 0f;
    }

    void LoadHumanoid()
    {
        foreach (var clip in Resources.LoadAll<AnimationClip>("KevinMotions"))
        {
            if (!clip || clip.length <= 0f || !clip.humanMotion) continue;
            string name = clip.name;
            int best = -1;
            string gait = null;
            for (int i = 0; i < Dir.Length; i++)
            {
                if (name.EndsWith("Walk01_" + Dir[i]) && (best < 0 || Dir[i].Length > Dir[best].Length))
                { best = i; gait = "walk"; }
                else if (name.EndsWith("Run01_" + Dir[i]) && (best < 0 || Dir[i].Length > Dir[best].Length))
                { best = i; gait = "run"; }
                else if (name.EndsWith("Sprint01_" + Dir[i]) && (best < 0 || Dir[i].Length > Dir[best].Length))
                { best = i; gait = "sprint"; }
            }
            if (best < 0) continue;
            if (gait == "walk") walk[best] = clip;
            else if (gait == "run") run[best] = clip;
            else sprint[best] = clip;
        }
        if (!sprint[4]) sprint[4] = run[4];
        if (!sprint[3]) sprint[3] = run[3];
        if (!sprint[5]) sprint[5] = run[5];
        for (int i = 0; i < 8; i++)
        {
            if (!walk[i]) walk[i] = walk[0];
            if (!run[i]) run[i] = run[0] ?? walk[i];
            if (!sprint[i]) sprint[i] = run[i];
        }
    }

    static AnimationClip LoadStandIdle()
    {
        foreach (var clip in Resources.LoadAll<AnimationClip>("IdleMotions"))
            if (clip && clip.length > 0f && clip.humanMotion && clip.name == "XBotIdle") return clip;
        return null;
    }

    static AnimationClip LoadIdleFidget()
    {
        foreach (var clip in Resources.LoadAll<AnimationClip>("IdleMotions"))
            if (clip && clip.length > 0f && clip.humanMotion && clip.name == "BreakdanceUprockToGround") return clip;
        return null;
    }

    static AnimationClip LoadTurn(string name)
    {
        foreach (var clip in Resources.LoadAll<AnimationClip>("TurnMotions"))
            if (clip && clip.length > 0f && clip.humanMotion && clip.name == name) return clip;
        return null;
    }

    void ApplyIdleHead(GameObject model, float time, float weight)
    {
        if (!HeadIdle || HeadIdle == Idle || weight <= 0f) return;
        Capture();
        SampleHeadSource(model, time % HeadIdle.length);
        for (int i = 0; i < bones.Length; i++)
        {
            var bone = bones[i];
            if (!bone || !HeadBone(bone.name)) continue;
            rotA[i] = Quaternion.Slerp(rotA[i], bone.localRotation, weight);
            posA[i] = Vector3.Lerp(posA[i], bone.localPosition, weight);
        }
        for (int i = 0; i < bones.Length; i++)
        {
            if (!bones[i]) continue;
            bones[i].localPosition = posA[i];
            bones[i].localRotation = rotA[i];
            bones[i].localScale = scaleA[i];
        }
        model.transform.localRotation = restRotation;
        model.transform.localScale = Vector3.one;
    }

    static bool HeadBone(string name) =>
        name.StartsWith("CC_Base_") && (name.Contains("Neck") || name.Contains("Head"));

    void SampleHeadSource(GameObject model, float time)
    {
        if (animator && animator.avatar && animator.avatar.isHuman && HeadIdle.humanMotion)
        {
            animator.enabled = true;
            var sample = PlayableGraph.Create("IdleHead");
            sample.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var playable = AnimationClipPlayable.Create(sample, HeadIdle);
            playable.SetApplyFootIK(false);
            playable.SetTime(time);
            var output = AnimationPlayableOutput.Create(sample, "head", animator);
            output.SetSourcePlayable(playable);
            sample.Play();
            sample.Evaluate(0f);
            sample.Destroy();
            return;
        }
        bool live = animator && animator.enabled;
        if (animator) animator.enabled = false;
        HeadIdle.SampleAnimation(model, time);
        if (animator) animator.enabled = live;
    }

    bool BindAnimator(GameObject model)
    {
        if (!animator)
        {
            if (!model.TryGetComponent(out animator)) animator = model.AddComponent<Animator>();
            if (!animator.avatar || !animator.avatar.isHuman)
            {
                foreach (var avatar in Resources.LoadAll<Avatar>("Animpic/Survival/Character/Male_Survival_Unity_SK"))
                    if (avatar && avatar.isHuman) { animator.avatar = avatar; break; }
            }
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.updateMode = AnimatorUpdateMode.Normal;
        }
        if (!animator.avatar || !animator.avatar.isHuman) return false;
        animator.enabled = true;
        if (!graph.IsValid())
        {
            graph = PlayableGraph.Create("SurvivalMotion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, 5);
            var output = AnimationPlayableOutput.Create(graph, "locomotion", animator);
            output.SetSourcePlayable(mixer);
            graph.Play();
        }
        return true;
    }

    void Bind(int index, AnimationClip clip, float clock, bool footIk)
    {
        if (!clip) return;
        var current = mixer.GetInput(index);
        AnimationClip bound = index == 0 ? boundIdle : index == 1 ? boundFidget : index == 2 ? boundA : index == 3 ? boundB : boundTurn;
        if (!current.IsValid() || bound != clip)
        {
            if (current.IsValid())
            {
                graph.Disconnect(mixer, index);
                current.Destroy();
            }
            var playable = AnimationClipPlayable.Create(graph, clip);
            playable.SetApplyFootIK(footIk);
            graph.Connect(playable, 0, mixer, index);
            if (index == 0) boundIdle = clip;
            else if (index == 1) boundFidget = clip;
            else if (index == 2) boundA = clip;
            else if (index == 3) boundB = clip;
            else boundTurn = clip;
            current = playable;
        }
        ((AnimationClipPlayable)current).SetTime(clock);
        ((AnimationClipPlayable)current).SetApplyFootIK(footIk);
    }

    void Sample(GameObject model, AnimationClip clip, float time)
    {
        if (clip == Idle || !rig)
        {
            clip.SampleAnimation(model, time);
            model.transform.localScale = Vector3.one;
            return;
        }
        clip.SampleAnimation(rig, time);
        float unit = rig.transform.localScale.x;
        if (unit <= 0f) unit = 1f;
        foreach (var bone in bones)
        {
            if (!bone || !bone.name.StartsWith("CC_Base_")) continue;
            if (!posed.TryGetValue(bone.name, out var source) || !source) continue;
            bone.localRotation = source.localRotation;
            bone.localPosition = source.localPosition * unit;
            bone.localScale = Vector3.one;
        }
        model.transform.localScale = Vector3.one;
    }

    void OverlaySwing(GameObject model, float swing)
    {
        Capture();
        Sample(model, Swing, Mathf.Clamp01(swing) * Swing.length);
        for (int i = 0; i < bones.Length; i++)
        {
            var bone = bones[i];
            if (!bone || bone.gameObject == model) continue;
            if (Upper(bone.name)) continue;
            bone.localPosition = posA[i];
            bone.localRotation = rotA[i];
            bone.localScale = scaleA[i];
        }
    }

    static bool Upper(string name) =>
        name.Contains("Spine") || name.Contains("Neck") || name.Contains("Head") ||
        name.Contains("Clavicle") || name.Contains("Upperarm") || name.Contains("Forearm") ||
        name.Contains("Hand") || name.Contains("Thumb") || name.Contains("Index") ||
        name.Contains("Pinky") || name.Contains("Ribs");

    void CacheRig()
    {
        posed.Clear();
        if (!rig)
        {
            var prefab = Resources.Load<GameObject>("Animpic/Survival/Character/Male_Survival_Anims");
            if (!prefab) return;
            rig = Object.Instantiate(prefab);
            rig.name = "SurvivalAnimRig";
            rig.hideFlags = HideFlags.HideAndDontSave;
            if (Application.isPlaying) Object.DontDestroyOnLoad(rig);
            if (!rig.TryGetComponent<Animator>(out var hidden)) hidden = rig.AddComponent<Animator>();
            hidden.enabled = false;
        }
        foreach (var bone in rig.GetComponentsInChildren<Transform>(true))
            posed[bone.name] = bone;
    }

    void Capture()
    {
        for (int i = 0; i < bones.Length; i++)
        {
            if (!bones[i]) continue;
            posA[i] = bones[i].localPosition;
            rotA[i] = bones[i].localRotation;
            scaleA[i] = bones[i].localScale;
        }
    }

    void ApplyBlend(float blend)
    {
        for (int i = 0; i < bones.Length; i++)
        {
            if (!bones[i]) continue;
            bones[i].localPosition = Vector3.Lerp(posA[i], bones[i].localPosition, blend);
            bones[i].localRotation = Quaternion.Slerp(rotA[i], bones[i].localRotation, blend);
            bones[i].localScale = Vector3.Lerp(scaleA[i], bones[i].localScale, blend);
        }
    }
}
