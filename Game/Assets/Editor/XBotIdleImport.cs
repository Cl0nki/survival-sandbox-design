using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class XBotIdleImport
{
    const string Path = "Assets/Resources/IdleMotions/XBotIdle.fbx";
    const string Report = "Logs/xbot-idle-import.txt";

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
        var importer = AssetImporter.GetAtPath(Path) as ModelImporter;
        if (!importer) throw new FileNotFoundException(Path);
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.SaveAndReimport();

        importer = AssetImporter.GetAtPath(Path) as ModelImporter;
        var names = BoneNames();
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
            clips[i].name = "XBotIdle";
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
        ReportImport();
    }

    public static void ReportImport()
    {
        var lines = new List<string>();
        var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(Path);
        lines.Add($"avatar human={avatar && avatar.isHuman} valid={avatar && avatar.isValid}");
        foreach (var name in BoneNames()) lines.Add("bone " + name);
        foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(Path))
        {
            if (clip is not AnimationClip animation || animation.length <= 0f) continue;
            lines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "clip {0} human={1} len={2:0.00} loop={3}", animation.name, animation.humanMotion, animation.length, animation.isLooping));
        }
        Directory.CreateDirectory("Logs");
        File.WriteAllLines(Report, lines);
        foreach (var line in lines) Debug.Log(line);
        if (avatar == null || !avatar.isHuman || !avatar.isValid)
            throw new IOException("X Bot idle avatar is not a valid Humanoid.");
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
            $"sourceIdle={(idle ? idle.name : "none")} human={(idle && idle.humanMotion)} len={(idle ? idle.length : 0f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}",
            $"motion={(motion != null)} body={(motion != null && motion.Idle ? motion.Idle.name : "none")} head={(motion != null && motion.HeadIdle ? motion.HeadIdle.name : "none")} fidget={(motion != null && motion.IdleFidget ? motion.IdleFidget.name : "none")}"
        };
        foreach (var clip in Resources.LoadAll<AnimationClip>("IdleMotions"))
            lines.Add($"resource {clip.name} human={clip.humanMotion} len={clip.length.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}");
        if (motion == null || !motion.Idle || motion.Idle.name != "XBotIdle")
            throw new IOException("Standing idle is not XBotIdle.");
        if (!motion.HeadIdle)
            throw new IOException("Head idle source missing.");
        if (!motion.IdleFidget || motion.IdleFidget.name != "BreakdanceUprockToGround")
            throw new IOException("Idle fidget clip was replaced.");

        motion.Play(survivor, 0f, 0f, false, 0f, false);
        var head0 = HeadPose(survivor);
        float hip0 = BoneY(survivor, "CC_Base_Hip", "CC_Base_Pelvis", "Hip");
        motion.Play(survivor, 4.2f, 0f, false, 0f, false);
        var head1 = HeadPose(survivor);
        float hip1 = BoneY(survivor, "CC_Base_Hip", "CC_Base_Pelvis", "Hip");
        motion.Play(survivor, 8.4f, 0f, false, 0f, false);
        var head2 = HeadPose(survivor);
        lines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "idle t=0.00 head={0} hipY={1:0.00}", head0, hip0));
        lines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "idle t=4.20 head={0} hipY={1:0.00}", head1, hip1));
        lines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "idle t=8.40 head={0} hipY={1:0.00}", head2, BoneY(survivor, "CC_Base_Hip", "CC_Base_Pelvis", "Hip")));
        motion.Play(survivor, 0.4f, 3.7f, false, 0f, false, Vector3.forward, 0f);
        lines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "walk t=0.40 head={0} hipY={1:0.00}", HeadPose(survivor), BoneY(survivor, "CC_Base_Hip", "CC_Base_Pelvis", "Hip")));

        File.AppendAllLines(Report, lines);
        foreach (var line in lines) Debug.Log(line);
        Object.DestroyImmediate(figure.gameObject);

        float swing = Mathf.Max(Quaternion.Angle(head0, head1), Quaternion.Angle(head0, head2), Quaternion.Angle(head1, head2));
        if (swing < 4f)
            throw new IOException($"Idle head stayed still: swing={swing:0.00}");
        if (hip0 < .7f || hip1 < .7f)
            throw new IOException($"Idle hips dropped: hip0={hip0:0.00} hip1={hip1:0.00}");
    }

    static HashSet<string> BoneNames()
    {
        var names = new HashSet<string>();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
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

    static Quaternion HeadPose(GameObject survivor)
    {
        foreach (var joint in survivor.GetComponentsInChildren<Transform>(true))
            if (joint.name == "CC_Base_Head")
                return joint.localRotation;
        return Quaternion.identity;
    }

    static float BoneY(GameObject survivor, params string[] names)
    {
        foreach (var joint in survivor.GetComponentsInChildren<Transform>(true))
            foreach (var name in names)
                if (joint.name == name) return joint.position.y;
        return -1f;
    }
}
