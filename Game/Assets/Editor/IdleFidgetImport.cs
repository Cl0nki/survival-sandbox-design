using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public static class IdleFidgetImport
{
    const string Path = "Assets/Resources/IdleMotions/BreakdanceUprockToGround.fbx";
    const string Report = "Logs/idle-fidget-import.txt";

    static readonly (string human, string bone)[] Map =
    {
        ("Hips", "Cnt_Pelvis_000_JNT_SKL"),
        ("Spine", "Cnt_Spine_001_JNT_SKL"),
        ("Chest", "Cnt_Spine_002_JNT_SKL"),
        ("UpperChest", "Cnt_Chest_000_JNT_SKL"),
        ("Neck", "Cnt_Neck_Joint000_JNT_SKL"),
        ("Head", "Cnt_Head_JNT_SKL"),
        ("Jaw", "Cnt_Jaw000_JNT_SKL"),
        ("LeftShoulder", "Lft_Arm_Clav000_JNT_SKL"),
        ("RightShoulder", "Rht_Arm_Clav000_JNT_SKL"),
        ("LeftUpperArm", "Lft_Arm_001Tear000_JNT_SKL"),
        ("RightUpperArm", "Rht_Arm_001Tear000_JNT_SKL"),
        ("LeftLowerArm", "Lft_Arm_002Tear000_JNT_SKL"),
        ("RightLowerArm", "Rht_Arm_002Tear000_JNT_SKL"),
        ("LeftHand", "Lft_Arm_002Tear006_JNT_SKL"),
        ("RightHand", "Rht_Arm_002Tear006_JNT_SKL"),
        ("LeftUpperLeg", "Lft_Leg_001Tear000_JNT_SKL"),
        ("RightUpperLeg", "Rht_Leg_001Tear000_JNT_SKL"),
        ("LeftLowerLeg", "Lft_Leg_002Tear000_JNT_SKL"),
        ("RightLowerLeg", "Rht_Leg_002Tear000_JNT_SKL"),
        ("LeftFoot", "Lft_Leg_002_JNT_SKL"),
        ("RightFoot", "Rht_Leg_002_JNT_SKL"),
        ("LeftToes", "Lft_Leg_003_JNT_SKL"),
        ("RightToes", "Rht_Leg_003_JNT_SKL"),
        ("Left Thumb Proximal", "Lft_Thumb_000_JNT_SKL"),
        ("Left Thumb Intermediate", "Lft_Thumb_001_JNT_SKL"),
        ("Left Thumb Distal", "Lft_Thumb_002_JNT_SKL"),
        ("Left Index Proximal", "Lft_IndexFinger_000_JNT_SKL"),
        ("Left Index Intermediate", "Lft_IndexFinger_001_JNT_SKL"),
        ("Left Index Distal", "Lft_IndexFinger_002_JNT_SKL"),
        ("Left Middle Proximal", "Lft_MiddleFinger_000_JNT_SKL"),
        ("Left Middle Intermediate", "Lft_MiddleFinger_001_JNT_SKL"),
        ("Left Middle Distal", "Lft_MiddleFinger_002_JNT_SKL"),
        ("Left Ring Proximal", "Lft_RingFinger_000_JNT_SKL"),
        ("Left Ring Intermediate", "Lft_RingFinger_001_JNT_SKL"),
        ("Left Ring Distal", "Lft_RingFinger_002_JNT_SKL"),
        ("Left Little Proximal", "Lft_LittleFinger_000_JNT_SKL"),
        ("Left Little Intermediate", "Lft_LittleFinger_001_JNT_SKL"),
        ("Left Little Distal", "Lft_LittleFinger_002_JNT_SKL"),
        ("Right Thumb Proximal", "Rht_Thumb_000_JNT_SKL"),
        ("Right Thumb Intermediate", "Rht_Thumb_001_JNT_SKL"),
        ("Right Thumb Distal", "Rht_Thumb_002_JNT_SKL"),
        ("Right Index Proximal", "Rht_IndexFinger_000_JNT_SKL"),
        ("Right Index Intermediate", "Rht_IndexFinger_001_JNT_SKL"),
        ("Right Index Distal", "Rht_IndexFinger_002_JNT_SKL"),
        ("Right Middle Proximal", "Rht_MiddleFinger_000_JNT_SKL"),
        ("Right Middle Intermediate", "Rht_MiddleFinger_001_JNT_SKL"),
        ("Right Middle Distal", "Rht_MiddleFinger_002_JNT_SKL"),
        ("Right Ring Proximal", "Rht_RingFinger_000_JNT_SKL"),
        ("Right Ring Intermediate", "Rht_RingFinger_001_JNT_SKL"),
        ("Right Ring Distal", "Rht_RingFinger_002_JNT_SKL"),
        ("Right Little Proximal", "Rht_LittleFinger_000_JNT_SKL"),
        ("Right Little Intermediate", "Rht_LittleFinger_001_JNT_SKL"),
        ("Right Little Distal", "Rht_LittleFinger_002_JNT_SKL")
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
        var human = new HumanBone[Map.Length];
        for (int i = 0; i < Map.Length; i++)
            human[i] = new HumanBone
            {
                humanName = Map[i].human,
                boneName = Map[i].bone,
                limit = new HumanLimit { useDefaultValues = true }
            };
        var description = importer.humanDescription;
        description.human = human;
        description.hasTranslationDoF = true;
        importer.humanDescription = description;

        var clips = importer.defaultClipAnimations;
        if (clips == null || clips.Length == 0) clips = importer.clipAnimations;
        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].name = "BreakdanceUprockToGround";
            clips[i].loopTime = false;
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
            throw new IOException("Idle fidget avatar is not a valid Humanoid.");
    }

    public static void CheckPose()
    {
        Configure();
        var figure = new GameObject("Facing").transform;
        if (!YardPreview.DressCharacter(figure, false, out var survivor, out var idle))
            throw new IOException("Survivor missing.");
        AnimationClip fidget = null;
        foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(Path))
            if (clip is AnimationClip animation && animation.humanMotion && animation.length > 0f && animation.name == "BreakdanceUprockToGround")
                fidget = animation;
        if (!fidget) throw new IOException("Fidget clip missing.");
        var animator = survivor.GetComponent<Animator>();
        if (!animator.avatar || !animator.avatar.isHuman)
        {
            foreach (var avatar in Resources.LoadAll<Avatar>("Animpic/Survival/Character/Male_Survival_Unity_SK"))
                if (avatar && avatar.isHuman) { animator.avatar = avatar; break; }
        }
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var lines = new List<string>();
        Sample(lines, survivor, animator, idle, 0f, "idle");
        Sample(lines, survivor, animator, fidget, 0f, "fidget-start");
        Sample(lines, survivor, animator, fidget, fidget.length * .5f, "fidget-mid");
        Sample(lines, survivor, animator, fidget, fidget.length, "fidget-end");
        File.AppendAllLines(Report, lines);
        foreach (var line in lines) Debug.Log(line);
        Object.DestroyImmediate(figure.gameObject);
        float idleHead = Height(lines, "idle", "head");
        float endHead = Height(lines, "fidget-end", "head");
        float endHip = Height(lines, "fidget-end", "hip");
        if (endHead > idleHead - .35f || endHip > .7f)
            throw new IOException($"Fidget did not drop to the ground: idleHead={idleHead:0.00} endHead={endHead:0.00} endHip={endHip:0.00}");
    }

    static void Sample(List<string> lines, GameObject survivor, Animator animator, AnimationClip clip, float time, string label)
    {
        var graph = PlayableGraph.Create("IdleFidgetCheck");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var playable = AnimationClipPlayable.Create(graph, clip);
        playable.SetApplyFootIK(false);
        playable.SetTime(time);
        var output = AnimationPlayableOutput.Create(graph, "pose", animator);
        output.SetSourcePlayable(playable);
        graph.Play();
        graph.Evaluate(0f);
        animator.Update(0f);
        var hip = Bone(survivor, "CC_Base_Hip", "CC_Base_Pelvis", "Hip");
        var head = Bone(survivor, "CC_Base_Head", "Head");
        var foot = Bone(survivor, "CC_Base_L_Foot", "CC_Base_LeftFoot");
        lines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "{0} clip={1} t={2:0.00} hipY={3:0.00} headY={4:0.00} footY={5:0.00} scale={6}",
            label, clip.name, time, hip, head, foot, survivor.transform.localScale));
        graph.Destroy();
    }

    static float Bone(GameObject survivor, params string[] names)
    {
        foreach (var joint in survivor.GetComponentsInChildren<Transform>(true))
            foreach (var name in names)
                if (joint.name == name) return joint.position.y;
        foreach (var joint in survivor.GetComponentsInChildren<Transform>(true))
            if (joint.name.Contains("Head") && names[0].Contains("Head")) return joint.position.y;
        return -1f;
    }

    static float Height(List<string> lines, string label, string bone)
    {
        foreach (var line in lines)
        {
            if (!line.StartsWith(label + " ")) continue;
            string key = bone + "Y=";
            int at = line.IndexOf(key);
            if (at < 0) continue;
            string rest = line.Substring(at + key.Length);
            int end = rest.IndexOf(' ');
            return float.Parse(end < 0 ? rest : rest.Substring(0, end), System.Globalization.CultureInfo.InvariantCulture);
        }
        return -1f;
    }
}
