using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public static class XBotTurnImport
{
    const string LeftPath = "Assets/Resources/TurnMotions/XBotLeftTurn.fbx";
    const string RightPath = "Assets/Resources/TurnMotions/XBotRightTurn.fbx";
    const string Report = "Logs/xbot-turn-import.txt";

    static readonly (string human, string bone)[] Map =
    {
        ("Hips", "mixamorig:Hips"),
        ("Spine", "mixamorig:Spine"),
        ("Chest", "mixamorig:Spine1"),
        ("UpperChest", "mixamorig:Spine2"),
        ("Neck", "mixamorig:Neck"),
        ("Head", "mixamorig:Head"),
        ("LeftShoulder", "mixamorig:LeftShoulder"),
        ("RightShoulder", "mixamorig:RightShoulder"),
        ("LeftUpperArm", "mixamorig:LeftArm"),
        ("RightUpperArm", "mixamorig:RightArm"),
        ("LeftLowerArm", "mixamorig:LeftForeArm"),
        ("RightLowerArm", "mixamorig:RightForeArm"),
        ("LeftHand", "mixamorig:LeftHand"),
        ("RightHand", "mixamorig:RightHand"),
        ("LeftUpperLeg", "mixamorig:LeftUpLeg"),
        ("RightUpperLeg", "mixamorig:RightUpLeg"),
        ("LeftLowerLeg", "mixamorig:LeftLeg"),
        ("RightLowerLeg", "mixamorig:RightLeg"),
        ("LeftFoot", "mixamorig:LeftFoot"),
        ("RightFoot", "mixamorig:RightFoot"),
        ("LeftToes", "mixamorig:LeftToeBase"),
        ("RightToes", "mixamorig:RightToeBase"),
        ("Left Thumb Proximal", "mixamorig:LeftHandThumb1"),
        ("Left Thumb Intermediate", "mixamorig:LeftHandThumb2"),
        ("Left Thumb Distal", "mixamorig:LeftHandThumb3"),
        ("Left Index Proximal", "mixamorig:LeftHandIndex1"),
        ("Left Index Intermediate", "mixamorig:LeftHandIndex2"),
        ("Left Index Distal", "mixamorig:LeftHandIndex3"),
        ("Left Middle Proximal", "mixamorig:LeftHandMiddle1"),
        ("Left Middle Intermediate", "mixamorig:LeftHandMiddle2"),
        ("Left Middle Distal", "mixamorig:LeftHandMiddle3"),
        ("Left Ring Proximal", "mixamorig:LeftHandRing1"),
        ("Left Ring Intermediate", "mixamorig:LeftHandRing2"),
        ("Left Ring Distal", "mixamorig:LeftHandRing3"),
        ("Left Little Proximal", "mixamorig:LeftHandPinky1"),
        ("Left Little Intermediate", "mixamorig:LeftHandPinky2"),
        ("Left Little Distal", "mixamorig:LeftHandPinky3"),
        ("Right Thumb Proximal", "mixamorig:RightHandThumb1"),
        ("Right Thumb Intermediate", "mixamorig:RightHandThumb2"),
        ("Right Thumb Distal", "mixamorig:RightHandThumb3"),
        ("Right Index Proximal", "mixamorig:RightHandIndex1"),
        ("Right Index Intermediate", "mixamorig:RightHandIndex2"),
        ("Right Index Distal", "mixamorig:RightHandIndex3"),
        ("Right Middle Proximal", "mixamorig:RightHandMiddle1"),
        ("Right Middle Intermediate", "mixamorig:RightHandMiddle2"),
        ("Right Middle Distal", "mixamorig:RightHandMiddle3"),
        ("Right Ring Proximal", "mixamorig:RightHandRing1"),
        ("Right Ring Intermediate", "mixamorig:RightHandRing2"),
        ("Right Ring Distal", "mixamorig:RightHandRing3"),
        ("Right Little Proximal", "mixamorig:RightHandPinky1"),
        ("Right Little Intermediate", "mixamorig:RightHandPinky2"),
        ("Right Little Distal", "mixamorig:RightHandPinky3")
    };

    public static void Configure()
    {
        ConfigureClip(LeftPath, "XBotLeftTurn");
        ConfigureClip(RightPath, "XBotRightTurn");
        ReportImport();
    }

    static void ConfigureClip(string path, string clipName)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (!importer) throw new FileNotFoundException(path);
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.SaveAndReimport();

        importer = AssetImporter.GetAtPath(path) as ModelImporter;
        var names = BoneNames(path);
        var human = new HumanBone[Map.Length];
        for (int i = 0; i < Map.Length; i++)
            human[i] = new HumanBone
            {
                humanName = Map[i].human,
                boneName = Resolve(names, Map[i].bone),
                limit = new HumanLimit { useDefaultValues = true }
            };
        var description = importer.humanDescription;
        description.human = human;
        description.hasTranslationDoF = false;
        importer.humanDescription = description;

        var clips = importer.defaultClipAnimations;
        if (clips == null || clips.Length == 0) clips = importer.clipAnimations;
        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].name = clipName;
            clips[i].loopTime = true;
            clips[i].lockRootRotation = true;
            clips[i].lockRootHeightY = true;
            clips[i].lockRootPositionXZ = true;
            clips[i].keepOriginalOrientation = false;
            clips[i].keepOriginalPositionY = false;
            clips[i].keepOriginalPositionXZ = false;
            clips[i].heightFromFeet = true;
        }
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    public static void ReportImport()
    {
        var lines = new List<string>();
        ReportOne(lines, LeftPath);
        ReportOne(lines, RightPath);
        Directory.CreateDirectory("Logs");
        File.WriteAllLines(Report, lines);
        foreach (var line in lines) Debug.Log(line);
    }

    static void ReportOne(List<string> lines, string path)
    {
        var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(path);
        lines.Add($"{path} avatar human={avatar && avatar.isHuman} valid={avatar && avatar.isValid}");
        foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (clip is not AnimationClip animation || animation.length <= 0f) continue;
            lines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "clip {0} human={1} len={2:0.00} loop={3}", animation.name, animation.humanMotion, animation.length, animation.isLooping));
        }
        if (avatar == null || !avatar.isHuman || !avatar.isValid)
            throw new IOException(path + " avatar is not a valid Humanoid.");
    }

    public static void CheckPose()
    {
        Configure();
        var figure = new GameObject("Facing").transform;
        if (!YardPreview.DressCharacter(figure, false, out var survivor, out var idle))
            throw new IOException("Survivor missing.");
        var motion = WoodlandMotion.Load(survivor, idle);
        var lines = new List<string>
        {
            $"motion={(motion != null)} left={(motion != null && motion.LeftTurn ? motion.LeftTurn.name : "none")} right={(motion != null && motion.RightTurn ? motion.RightTurn.name : "none")}"
        };
        foreach (var clip in Resources.LoadAll<AnimationClip>("TurnMotions"))
            lines.Add($"resource {clip.name} human={clip.humanMotion} len={clip.length.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} loop={clip.isLooping}");
        if (motion == null || !motion.LeftTurn || motion.LeftTurn.name != "XBotLeftTurn")
            throw new IOException("Left turn clip missing.");
        if (!motion.RightTurn || motion.RightTurn.name != "XBotRightTurn")
            throw new IOException("Right turn clip missing.");

        Sample(lines, survivor, motion.LeftTurn, 0f, "left-start");
        Sample(lines, survivor, motion.LeftTurn, motion.LeftTurn.length * .5f, "left-mid");
        Sample(lines, survivor, motion.RightTurn, 0f, "right-start");
        Sample(lines, survivor, motion.RightTurn, motion.RightTurn.length * .5f, "right-mid");

        float previous = Time.captureDeltaTime;
        Time.captureDeltaTime = 1f / 30f;
        try
        {
            motion.Play(survivor, 0f, 0f, false, 0f, false, Vector3.zero, 0f);
            CaptureFeet(lines, survivor, "play-idle");
            for (int i = 1; i <= 10; i++)
                motion.Play(survivor, i / 30f, 0f, false, 0f, false, Vector3.zero, i * 9f);
            CaptureFeet(lines, survivor, "play-right");
            for (int i = 1; i <= 10; i++)
                motion.Play(survivor, 1f + i / 30f, 0f, false, 0f, false, Vector3.zero, 90f - i * 9f);
            CaptureFeet(lines, survivor, "play-left");
            Time.captureDeltaTime = 1f / 90f;
            motion.Play(survivor, 2f, 0f, false, 0f, false, Vector3.zero, 0f);
            motion.Play(survivor, 2f + 1f / 90f, 0f, false, 0f, false, Vector3.zero, 0f);
            CaptureFeet(lines, survivor, "play-step-idle");
            float held = 0f;
            for (int i = 1; i <= 24; i++)
            {
                if (i % 3 == 0) held += 7f;
                motion.Play(survivor, 2f + i / 90f, 0f, false, 0f, false, Vector3.zero, held);
            }
            CaptureFeet(lines, survivor, "play-step-right");
        }
        finally
        {
            Time.captureDeltaTime = previous;
        }

        File.AppendAllLines(Report, lines);
        foreach (var line in lines) Debug.Log(line);
        Object.DestroyImmediate(figure.gameObject);

        float leftStart = Height(lines, "left-start", "hip");
        float leftMid = Height(lines, "left-mid", "hip");
        float rightMid = Height(lines, "right-mid", "hip");
        if (leftStart < .7f || leftMid < .7f || rightMid < .7f)
            throw new IOException($"Turn hips dropped: left0={leftStart:0.00} leftMid={leftMid:0.00} rightMid={rightMid:0.00}");
        float leftFootMove = FootTravel(lines, "left-start", "left-mid");
        float rightFootMove = FootTravel(lines, "right-start", "right-mid");
        if (leftFootMove < .04f || rightFootMove < .04f)
            throw new IOException($"Turn feet stayed planted: left={leftFootMove:0.00} right={rightFootMove:0.00}");
        float idleRight = FootX(lines, "play-idle", "r");
        float turnRight = FootX(lines, "play-right", "r");
        float idleLeft = FootX(lines, "play-idle", "l");
        float turnLeft = FootX(lines, "play-left", "l");
        if (Mathf.Abs(turnRight - idleRight) < .02f && Mathf.Abs(Height(lines, "play-right", "rfoot") - Height(lines, "play-idle", "rfoot")) < .02f)
            throw new IOException("Standing right turn did not change the right foot pose.");
        if (Mathf.Abs(turnLeft - idleLeft) < .02f && Mathf.Abs(Height(lines, "play-left", "lfoot") - Height(lines, "play-idle", "lfoot")) < .02f)
            throw new IOException("Standing left turn did not change the left foot pose.");
        float stepIdle = FootX(lines, "play-step-idle", "r");
        float stepTurn = FootX(lines, "play-step-right", "r");
        if (Mathf.Abs(stepTurn - stepIdle) < .02f && Mathf.Abs(Height(lines, "play-step-right", "rfoot") - Height(lines, "play-step-idle", "rfoot")) < .02f)
            throw new IOException("Standing turn stayed idle between 30 Hz aim updates.");
    }

    static void Sample(List<string> lines, GameObject survivor, AnimationClip clip, float time, string label)
    {
        var animator = survivor.GetComponent<Animator>();
        if (!animator.avatar || !animator.avatar.isHuman)
        {
            foreach (var avatar in Resources.LoadAll<Avatar>("Animpic/Survival/Character/Male_Survival_Unity_SK"))
                if (avatar && avatar.isHuman) { animator.avatar = avatar; break; }
        }
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.enabled = true;
        var graph = PlayableGraph.Create("TurnCheck");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var playable = AnimationClipPlayable.Create(graph, clip);
        playable.SetApplyFootIK(false);
        playable.SetTime(time);
        var output = AnimationPlayableOutput.Create(graph, "pose", animator);
        output.SetSourcePlayable(playable);
        graph.Play();
        graph.Evaluate(0f);
        animator.Update(0f);
        CaptureFeet(lines, survivor, label, clip.name, time);
        graph.Destroy();
    }

    static void CaptureFeet(List<string> lines, GameObject survivor, string label, string clip = "", float time = 0f)
    {
        var hip = Bone(survivor, "CC_Base_Hip", "CC_Base_Pelvis", "Hip");
        var lfoot = Bone(survivor, "CC_Base_L_Foot", "CC_Base_LeftFoot");
        var rfoot = Bone(survivor, "CC_Base_R_Foot", "CC_Base_RightFoot");
        lines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "{0} clip={1} t={2:0.00} hipY={3:0.00} hipYaw={4:0.00} lfootY={5:0.00} lfootX={6:0.00} rfootY={7:0.00} rfootX={8:0.00}",
            label, clip, time, hip.y, hip.yaw, lfoot.y, lfoot.x, rfoot.y, rfoot.x));
    }

    static (float x, float y, float yaw) Bone(GameObject survivor, params string[] names)
    {
        foreach (var joint in survivor.GetComponentsInChildren<Transform>(true))
            foreach (var name in names)
                if (joint.name == name) return (joint.position.x, joint.position.y, joint.eulerAngles.y);
        return (0f, -1f, 0f);
    }

    static float Height(List<string> lines, string label, string bone)
    {
        string key = bone == "hip" ? "hipY=" : bone == "lfoot" ? "lfootY=" : "rfootY=";
        return Read(lines, label, key);
    }

    static float FootX(List<string> lines, string label, string side)
        => Read(lines, label, side == "l" ? "lfootX=" : "rfootX=");

    static float FootTravel(List<string> lines, string a, string b)
    {
        float dxL = FootX(lines, a, "l") - FootX(lines, b, "l");
        float dyL = Height(lines, a, "lfoot") - Height(lines, b, "lfoot");
        float dxR = FootX(lines, a, "r") - FootX(lines, b, "r");
        float dyR = Height(lines, a, "rfoot") - Height(lines, b, "rfoot");
        return Mathf.Max(Mathf.Sqrt(dxL * dxL + dyL * dyL), Mathf.Sqrt(dxR * dxR + dyR * dyR));
    }

    static float Read(List<string> lines, string label, string key)
    {
        foreach (var line in lines)
        {
            if (!line.StartsWith(label + " ")) continue;
            int at = line.IndexOf(key);
            if (at < 0) continue;
            string rest = line.Substring(at + key.Length);
            int end = rest.IndexOf(' ');
            return float.Parse(end < 0 ? rest : rest.Substring(0, end), System.Globalization.CultureInfo.InvariantCulture);
        }
        return -1f;
    }

    static HashSet<string> BoneNames(string path)
    {
        var names = new HashSet<string>();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!prefab) return names;
        foreach (var joint in prefab.GetComponentsInChildren<Transform>(true))
            names.Add(joint.name);
        return names;
    }

    static string Resolve(HashSet<string> names, string bone)
    {
        if (names.Contains(bone)) return bone;
        string stripped = bone.Replace("mixamorig:", "mixamorig_");
        if (names.Contains(stripped)) return stripped;
        stripped = bone.Replace("mixamorig:", "");
        if (names.Contains(stripped)) return stripped;
        foreach (var name in names)
            if (name.EndsWith(stripped) || name.EndsWith(bone)) return name;
        return bone;
    }

    public static void CaptureLooks()
    {
        const string folder = "Logs/turn-preview";
        Directory.CreateDirectory(folder);
        var figure = new GameObject("Facing").transform;
        if (!YardPreview.DressCharacter(figure, false, out var survivor, out var idle))
            throw new IOException("Survivor missing.");
        var motion = WoodlandMotion.Load(survivor, idle);
        if (motion == null || !motion.LeftTurn || !motion.RightTurn)
            throw new IOException("Turn clips missing for capture.");

        var lightGo = new GameObject("TurnLight");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.4f;
        lightGo.transform.rotation = Quaternion.Euler(42f, 140f, 0f);
        RenderSettings.ambientLight = new Color(.55f, .62f, .58f);

        var camGo = new GameObject("TurnCam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.42f, .55f, .38f);
        cam.fieldOfView = 28f;
        cam.nearClipPlane = .1f;
        cam.farClipPlane = 40f;

        void Shot(string name, float yaw, float camYaw = 180f, float pitch = 36f)
        {
            figure.rotation = Quaternion.Euler(0f, yaw, 0f);
            var target = figure.position + Vector3.up * 1.02f;
            var angle = Quaternion.Euler(pitch, yaw + camYaw, 0f);
            cam.transform.SetPositionAndRotation(target - angle * Vector3.forward * 4.4f, angle);
            var rt = new RenderTexture(640, 640, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(640, 640, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 640, 640), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            Debug.Log("captured " + name);
        }

        motion.Play(survivor, 0f, 0f, false, 0f, false, Vector3.zero, 0f);
        Shot("unity-idle", 0f);
        Shot("unity-idle-side", 0f, 90f, 8f);
        Shot("unity-idle-gamecam", 0f, 140f, 36f);
        Shot("unity-idle-gamecam-side", 0f, 90f, 36f);
        Sample(new List<string>(), survivor, motion.Idle, 0f, "idle-sample");
        Shot("unity-idle-clip", 0f);
        Shot("unity-idle-clip-side", 0f, 90f, 8f);
        if (motion.HeadIdle)
        {
            Sample(new List<string>(), survivor, motion.HeadIdle, 0f, "head-idle");
            Shot("unity-animpic-idle-side", 0f, 90f, 8f);
        }

        Sample(new List<string>(), survivor, motion.RightTurn, 0f, "right0");
        Shot("unity-right-0", 0f);
        Sample(new List<string>(), survivor, motion.RightTurn, motion.RightTurn.length * .25f, "right25");
        Shot("unity-right-25", 0f);
        Sample(new List<string>(), survivor, motion.RightTurn, motion.RightTurn.length * .5f, "right50");
        Shot("unity-right-50", 0f);
        Shot("unity-right-50-side", 0f, 90f, 8f);
        Sample(new List<string>(), survivor, motion.RightTurn, 0f, "right0-side");
        Shot("unity-right-0-side", 0f, 90f, 8f);
        Sample(new List<string>(), survivor, motion.RightTurn, motion.RightTurn.length * .75f, "right75");
        Shot("unity-right-75", 0f);

        Sample(new List<string>(), survivor, motion.LeftTurn, motion.LeftTurn.length * .25f, "left25");
        Shot("unity-left-25", 0f);
        Sample(new List<string>(), survivor, motion.LeftTurn, motion.LeftTurn.length * .5f, "left50");
        Shot("unity-left-50", 0f);

        float previous = Time.captureDeltaTime;
        Time.captureDeltaTime = 1f / 60f;
        try
        {
            motion.Play(survivor, 1f, 0f, false, 0f, false, Vector3.zero, 0f);
            Shot("unity-play-idle", 0f);
            Shot("unity-play-idle-side", 0f, 90f, 8f);
            for (int i = 1; i <= 18; i++)
            {
                float aim = i * 5f;
                motion.Play(survivor, 1f + i / 60f, 0f, false, 0f, false, Vector3.zero, aim);
                if (i == 4 || i == 8 || i == 12 || i == 18)
                {
                    Shot("unity-play-right-" + i, aim);
                    Shot("unity-play-right-" + i + "-side", aim, 90f, 8f);
                }
            }
        }
        finally
        {
            Time.captureDeltaTime = previous;
        }

        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(lightGo);
        Object.DestroyImmediate(figure.gameObject);
    }
}
