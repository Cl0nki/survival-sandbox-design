using System.Collections.Generic;
using UnityEngine;

// Visual equipment pose. Firearms are mounted in figure space and both arms
// follow grip points on the imported mesh after the locomotion pose is sampled.
sealed class WoodlandFirearmPose
{
    readonly Transform figure;
    readonly Arm right, left;
    readonly Transform waist, spine, chest, neck, head;
    readonly Quaternion headRest;
    readonly List<Transform> overlayBones = new();
    readonly Quaternion[] sampledRotations;
    bool overlayApplied;
    GameObject weapon;
    ArmSpec spec;
    Quaternion modelBasis;
    Vector3 grip, support, stock, modelForward, modelRight;
    Vector3 laserOrigin;
    Transform muzzleSocket;
    bool pistol;
    float raised, moving, sprinting, aimPitch, recoilVisual;
    BowVisual bow;
    float bowPull, bowRelease;
    bool wasNocked;
    Vector3 releaseHand;
    ToolVisual tool;
    GameObject handheld;
    Vector3 handheldGrip;

    public WoodlandFirearmPose(Transform figure, GameObject character)
    {
        this.figure = figure;
        var joints = new Dictionary<string, Transform>();
        if (character)
            foreach (var joint in character.GetComponentsInChildren<Transform>(true))
                if (!joints.ContainsKey(joint.name)) joints.Add(joint.name,joint);
        joints.TryGetValue("CC_Base_Waist",out waist);
        joints.TryGetValue("CC_Base_Spine01",out spine);
        joints.TryGetValue("CC_Base_Spine02",out chest);
        joints.TryGetValue("CC_Base_NeckTwist01",out neck);
        joints.TryGetValue("CC_Base_Head",out head);
        headRest = head ? Quaternion.Inverse(figure.rotation)*head.rotation : Quaternion.identity;
        Track(waist);
        Track(spine);
        Track(chest);
        Track(neck);
        Track(head);
        // Use the actual skin bind matrices. An idle/retargeted animation can
        // already contain substantial arm roll, so it is not an anatomical rest pose.
        var bind = new Dictionary<Transform,Matrix4x4>();
        if (character)
            foreach (var renderer in character.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!renderer.sharedMesh) continue;
                var bones = renderer.bones;
                var matrices = renderer.sharedMesh.bindposes;
                if (matrices.Length != bones.Length) continue;
                for (int i=0; i<bones.Length; i++)
                    if (bones[i] && !bind.ContainsKey(bones[i]))
                        bind[bones[i]] = renderer.transform.localToWorldMatrix*matrices[i].inverse;
            }
        right = new Arm(joints,bind,"R",1,figure.forward,Track);
        left = new Arm(joints,bind,"L",-1,figure.forward,Track);
        sampledRotations = new Quaternion[overlayBones.Count];
    }

    void Track(Transform bone)
    {
        if (bone && !overlayBones.Contains(bone)) overlayBones.Add(bone);
    }

    public void Restore()
    {
        if (!overlayApplied) return;
        for (int i=0; i<overlayBones.Count; i++)
            if (overlayBones[i]) overlayBones[i].localRotation = sampledRotations[i];
        overlayApplied = false;
    }

    // The local Animpic meshes use the same longitudinal axis and orientation.
    // Calibrate its sign using the hunting rifle's clearly distinct narrow end;
    // stockless and bulky models cannot reliably be classified by end width.
    public static Vector3 ReferenceDirection(GameObject rifle)
    {
        if (!TryBody(rifle,out var bounds,out var points)) return Vector3.forward;
        if (points == null || points.Length == 0) return Vector3.forward;
        int axis = bounds.size.x >= bounds.size.z ? 0 : 2;
        float lo = bounds.min[axis], hi = bounds.max[axis], span = hi-lo;
        if (span < .001f) return Vector3.forward;
        float EndRadius(bool high)
        {
            Vector3 sum = Vector3.zero;
            int n = 0;
            foreach (var p in points)
            {
                if (high ? hi-p[axis] > span*.12f : p[axis]-lo > span*.12f) continue;
                var flat = p;
                flat[axis] = 0;
                sum += flat;
                n++;
            }
            if (n == 0) return float.MaxValue;
            var center = sum/n;
            float radius = 0;
            foreach (var p in points)
            {
                if (high ? hi-p[axis] > span*.12f : p[axis]-lo > span*.12f) continue;
                var flat = p;
                flat[axis] = 0;
                radius += (flat-center).sqrMagnitude;
            }
            return radius/n;
        }
        var direction = axis == 0 ? Vector3.right : Vector3.forward;
        return direction*(EndRadius(true) < EndRadius(false) ? 1f : -1f);
    }

    public void SetWeapon(GameObject next, Item kind, Vector3 referenceForward, Material stringMaterial = null)
    {
        bow?.Dispose();
        bow = null;
        tool = null;
        handheld = null;
        weapon = null;
        muzzleSocket = null;
        spec = default;
        raised = moving = sprinting = aimPitch = recoilVisual = 0f;
        bowPull = bowRelease = 0f;
        wasNocked = false;
        if (next && WoodlandToolSwing.IsTool(kind))
        {
            weapon = next;
            tool = new ToolVisual(next,kind == Item.Pick);
            return;
        }
        if (next && kind == Item.Bow)
        {
            weapon = next;
            bow = new BowVisual(next,stringMaterial);
            return;
        }
        if (next && (WoodlandArms.Melee(kind) || kind is Item.Spear or Item.StoneTool or Item.Torch or Item.ThrowingKnife))
        {
            handheld = next;
            handheldGrip = HandheldGrip(next,kind);
            return;
        }
        if (!next || !WoodlandArms.Try(kind,out spec) || !spec.Firearm) return;
        weapon = next;
        pistol = spec.Fx == ShotFx.Pistol;
        bool imported = TryBody(weapon,out var bounds,out var points);
        if (!imported)
        {
            // The procedural substitutes use +Z as forward, unlike some imported
            // model coordinate systems. Keep them usable on an asset-free checkout.
            bounds = FallbackBounds(weapon);
            referenceForward = Vector3.forward;
        }
        int axis = bounds.size.x >= bounds.size.z ? 0 : 2;
        var longest = axis == 0 ? Vector3.right : Vector3.forward;
        modelForward = longest*(Vector3.Dot(longest,referenceForward) < 0 ? -1f : 1f);
        modelRight = Vector3.Cross(Vector3.up,modelForward);
        modelBasis = Quaternion.LookRotation(modelForward, Vector3.up);
        var profile = Profile(spec);
        float len = Mathf.Max(.001f,bounds.size[axis]);
        float rear = modelForward[axis] > 0 ? bounds.min[axis] : bounds.max[axis];
        Vector3 Point(float along, float height, float side)
        {
            var point = bounds.center;
            point[axis] = rear + modelForward[axis]*len*along;
            point.y = bounds.min.y + bounds.size.y*height;
            return point + modelRight*side;
        }
        grip = Point(profile.grip,profile.height,.019f);
        stock = Point(.025f,.68f,0f);
        // The laser is a stat-only accessory; calculate a virtual beam origin
        // near the muzzle without adding or altering any weapon geometry.
        laserOrigin = Point(1f,pistol ? .76f : .68f,0);
        muzzleSocket = new GameObject("Muzzle FX").transform;
        muzzleSocket.SetParent(weapon.transform,false);
        muzzleSocket.localPosition = WoodlandEquipmentMotion.MuzzlePoint(bounds,modelForward,points,
            pistol ? .76f : .68f,spec.Fx == ShotFx.Shotgun);
        muzzleSocket.localPosition += modelForward*(.008f/Mathf.Max(.001f,weapon.transform.TransformVector(modelForward).magnitude));
        muzzleSocket.localRotation = modelBasis;
        if (pistol)
            support = grip + modelForward*.015f - modelRight*.044f - Vector3.up*.013f;
        else
            support = Point(profile.support,profile.supportHeight,-.018f)-Vector3.up*.025f;
    }

    public Transform MuzzleFor(byte kind) =>
        weapon && muzzleSocket && spec.Firearm && (byte)spec.Fx==kind && muzzleSocket.gameObject.activeInHierarchy
            ? muzzleSocket : null;

    public bool LaserEmitter(bool fitted,out Vector3 emitter)
    {
        emitter=default;
        if (!weapon || !spec.Firearm || !fitted) return false;
        emitter=weapon.transform.TransformPoint(laserOrigin);
        return true;
    }

    public bool LaserBeam(bool fitted,out Vector3 origin,out Vector3 direction)
    {
        origin=default; direction=default;
        if (!LaserEmitter(fitted,out origin)) return false;
        if (muzzleSocket) origin = muzzleSocket.position;
        direction = muzzleSocket ? muzzleSocket.forward : weapon.transform.TransformDirection(modelForward);
        return direction.sqrMagnitude > 1e-6f;
    }

    // The existing one-handed animations remain in charge of the arm. Seat
    // the prop in the palm rather than on the wrist joint, and close fingers.
    public void ApplyHandheld()
    {
        if (!handheld || !right.HasPalm) return;
        BeginOverlay();
        handheld.transform.position += right.PalmWorld-handheld.transform.TransformPoint(handheldGrip);
        right.GripFingers(.85f);
    }

    static Vector3 HandheldGrip(GameObject model,Item kind)
    {
        if (!TryBody(model,out var bounds,out var points) || points == null || points.Length == 0)
            return kind == Item.Spear ? FallbackBounds(model).center : Vector3.zero;
        int axis = bounds.size.x >= bounds.size.y && bounds.size.x >= bounds.size.z ? 0 : bounds.size.y >= bounds.size.z ? 1 : 2;
        float length=bounds.size[axis];
        Bounds Section(float fraction)
        {
            float at=bounds.min[axis]+length*fraction;
            float nearest=float.MaxValue;
            foreach(var p in points) nearest=Mathf.Min(nearest,Mathf.Abs(p[axis]-at));
            Bounds section=default; bool found=false;
            foreach(var p in points)
            {
                if (Mathf.Abs(p[axis]-at)>nearest+length*.055f) continue;
                if (!found) { section=new Bounds(p,Vector3.zero); found=true; }
                else section.Encapsulate(p);
            }
            return section;
        }
        if (kind == Item.Spear) return Section(.46f).center;
        var a=Section(.2f); var b=Section(.8f);
        bool broadHead=kind is Item.StoneTool or Item.Torch or Item.CombatAxe or Item.SapperShovel or Item.SapperShovelB;
        float Thickness(Bounds section) => Mathf.Min(section.size[(axis+1)%3],section.size[(axis+2)%3]);
        float Width(Bounds section) => Mathf.Max(section.size[(axis+1)%3],section.size[(axis+2)%3]);
        // A knife handle has more thickness than its flat blade, while a
        // hammer, torch or spade has the narrower shaft on the grip end.
        bool low=broadHead ? Width(a)<=Width(b) : Thickness(a)>=Thickness(b);
        return low ? a.center : b.center;
    }

    // Use the source model bounding box in its equipment-root coordinate system.
    // The scope is a separate child and must not affect the grip coordinates.
    static bool TryBody(GameObject root, out Bounds bounds, out Vector3[] points)
    {
        bounds = default;
        points = null;
        if (!root) return false;
        MeshFilter source = null;
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            if (filter.name == "Mesh" && filter.sharedMesh)
            {
                source = filter;
                break;
            }
        if (!source) return false;
        var mesh = source.sharedMesh;
        Matrix4x4 matrix = root.transform.worldToLocalMatrix*source.transform.localToWorldMatrix;
        if (mesh.isReadable)
        {
            points = mesh.vertices;
            for (int i=0; i<points.Length; i++) points[i] = matrix.MultiplyPoint3x4(points[i]);
        }
        if (points != null && points.Length > 0)
        {
            bounds = new Bounds(points[0],Vector3.zero);
            for (int i=1; i<points.Length; i++) bounds.Encapsulate(points[i]);
        }
        else bounds = TransformBounds(mesh.bounds,matrix);
        return bounds.size.sqrMagnitude > .000001f;
    }

    static Bounds FallbackBounds(GameObject root)
    {
        var result = new Bounds(Vector3.zero,Vector3.zero);
        bool first = true;
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!filter.sharedMesh) continue;
            var bounds = TransformBounds(filter.sharedMesh.bounds,
                root.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix);
            if (first) { result = bounds; first = false; }
            else result.Encapsulate(bounds);
        }
        return result;
    }

    static Bounds TransformBounds(Bounds source, Matrix4x4 matrix)
    {
        var result = new Bounds(matrix.MultiplyPoint3x4(source.center),Vector3.zero);
        for (int x=-1; x<=1; x+=2)
            for (int y=-1; y<=1; y+=2)
                for (int z=-1; z<=1; z+=2)
                    result.Encapsulate(matrix.MultiplyPoint3x4(source.center +
                        Vector3.Scale(source.extents,new Vector3(x,y,z))));
        return result;
    }

    // Grip locations measured from the exported in-game silhouettes. Fractions
    // are relative to the model's length (rear to front) and height (bottom to top).
    static (float grip,float height,float support,float supportHeight) Profile(ArmSpec arm)
    {
        return arm.Mesh switch
        {
            "SM_Hunting_Sniper_Rifle" => (.23f,.47f,.59f,.69f),
            "SM_Army_Sniper_Rifle" => (.21f,.36f,.56f,.74f),
            "SM_Police_Sniper_Rifle" => (.32f,.38f,.58f,.73f),
            "SM_High_Precision_Sniper_Rifle" => (.22f,.34f,.55f,.80f),
            "SM_Large_Caliber_Sniper_Rifle" => (.33f,.34f,.59f,.71f),
            "SM_Army_Shotgun" => (.30f,.35f,.63f,.73f),
            "SM_Police_Shotgun" => (.28f,.47f,.60f,.70f),
            "Modern_Pump_Action_Shotgun" => (.43f,.35f,.77f,.35f),
            "SM_Assault_Shotgun" => (.34f,.37f,.60f,.71f),
            "SM_Bulpam_Assault_Rifle" => (.44f,.35f,.75f,.36f),
            "SM_Army_Submachine_Gun" => (.42f,.34f,.65f,.73f),
            "SM_Civilian_Submachine_Gun" => (.42f,.34f,.72f,.42f),
            "SM_Police_Submachine_Gun" => (.44f,.40f,.69f,.50f),
            "SM_Special_Submachine_Gun" => (.23f,.32f,.57f,.69f),
            "SM_Tactical_Submachine_Gun" => (.46f,.34f,.75f,.49f),
            "SM_Heavy_Machine_Gun" => (.27f,.61f,.52f,.75f),
            "SM_Light_Machine_Gun" => (.35f,.58f,.61f,.75f),
            "SM_Rocket_Launchers_01" => (.63f,.34f,.79f,.24f),
            "SM_Rocket_Launchers_02" => (.81f,.46f,.89f,.45f),
            "SM_Hunting_Pistol" => (.20f,.38f,.20f,.38f),
            "SM_Army_Pistol" => (.16f,.38f,.16f,.38f),
            "SM_Civilian_Pistol" => (.14f,.38f,.14f,.38f),
            "SM_Police_Gun" => (.18f,.38f,.18f,.38f),
            "SM_Revolver" => (.13f,.39f,.13f,.39f),
            _ when arm.Fx == ShotFx.Pistol => (.18f,.38f,.18f,.38f),
            _ => (.31f,.34f,.61f,.71f)
        };
    }

    void BeginOverlay()
    {
        for (int i=0; i<overlayBones.Count; i++) sampledRotations[i] = overlayBones[i].localRotation;
        overlayApplied = true;
    }

    void Locomotion(float speed)
    {
        moving = WoodlandEquipmentMotion.Damp(moving,Mathf.InverseLerp(.25f,4.2f,speed),9f,Time.deltaTime);
        sprinting = WoodlandEquipmentMotion.Damp(sprinting,Mathf.InverseLerp(4.5f,6f,speed),8f,Time.deltaTime);
    }

    // Distribute the turn and weight transfer across the spine rather than
    // making the chest hinge against a frozen waist. Keep gaze on the target.
    void Torso(float yaw,float lean,float roll,float pitch,float gaze)
    {
        var shift = Quaternion.AngleAxis(yaw,figure.up)*Quaternion.AngleAxis(lean,figure.right)*Quaternion.AngleAxis(roll,figure.forward);
        if (waist) waist.rotation = Quaternion.Slerp(Quaternion.identity,shift,.18f)*waist.rotation;
        if (spine) spine.rotation = Quaternion.Slerp(Quaternion.identity,shift,.32f)*spine.rotation;
        if (chest) chest.rotation = Quaternion.Slerp(Quaternion.identity,shift,.50f)*chest.rotation;
        if (neck) neck.rotation = Quaternion.AngleAxis(-pitch*.55f,figure.right)*
            Quaternion.Slerp(Quaternion.identity,Quaternion.Inverse(shift),.75f)*neck.rotation;
        if (head) head.rotation = Quaternion.Slerp(head.rotation,figure.rotation*Quaternion.Euler(-pitch,0f,0f)*headRest,gaze);
    }

    // Project the whole prop into each arm's comfortable reach, alternating
    // the two corrections. Averaging opposite corrections can leave both
    // hands floating when the span is close to the maximum.
    void FitBoth(Vector3 rPoint,Quaternion rRot,Vector3 rPole,Vector3 lPoint,Quaternion lRot,Vector3 lPole)
    {
        for (int i=0;i<8;i++)
        {
            var rw = right.ComfortableWrist(weapon.transform.TransformPoint(rPoint),rRot,rPole,out _);
            var rShift = right.ReachCorrection(rw);
            weapon.transform.position += rShift*.82f;
            var lw = left.ComfortableWrist(weapon.transform.TransformPoint(lPoint),lRot,lPole,out _);
            var lShift = left.ReachCorrection(lw);
            weapon.transform.position += lShift*.82f;
            if (rShift.sqrMagnitude+lShift.sqrMagnitude < .000001f) break;
        }
    }

    public void Apply(float pitch, float recoil, bool aiming, float speed, bool crouch,float stride)
    {
        if (!weapon) return;
        BeginOverlay();
        float dt = Time.deltaTime;
        float shot = Mathf.Clamp01(recoil);
        recoilVisual=WoodlandEquipmentMotion.Damp(recoilVisual,shot,shot>recoilVisual ? 35f : 20f,dt);
        float kick = recoilVisual*spec.Kick;
        float target = Mathf.Max(aiming ? 1f : 0f,shot*.80f);
        raised = WoodlandEquipmentMotion.Damp(raised,target,target>raised ? 11f : 8f,dt);
        aimPitch = WoodlandEquipmentMotion.Damp(aimPitch,pitch,19f,dt);
        Locomotion(speed);
        bool heavy=spec.Fx is ShotFx.Mg or ShotFx.Rocket || spec.Held>1.18f;
        var frame=WoodlandEquipmentMotion.Gun(pistol,heavy,raised,moving,sprinting,aimPitch,stride);
        Quaternion aim = figure.rotation*Quaternion.Euler(0,frame.Yaw,0)*Quaternion.Euler(-frame.Elevation-kick*7f,0,0);
        Vector3 forward = aim*Vector3.forward, up = aim*Vector3.up, side = aim*Vector3.right;
        Vector3 torsoRight = figure.right, torsoUp = figure.up, torsoForward = figure.forward;

        // Turn and lean the chest a little into the pose, not the pelvis or legs.
        // The neck counterturns to keep the head facing the character's look direction.
        Torso(frame.ChestYaw,frame.ChestLean+(crouch ? 2f : 0f),frame.ChestRoll,
            Mathf.Clamp(aimPitch,-45f,45f)*raised*.62f,.35f+raised*.55f);
        right.Shoulder(torsoForward,Mathf.Lerp(.12f,.46f,raised));
        left.Shoulder(torsoForward,Mathf.Lerp(.25f,.78f,raised));
        var shoulders = right.Valid && left.Valid
            ? (right.Upper.position+left.Upper.position)*.5f
            : figure.TransformPoint(new Vector3(0,1.35f,0));
        float width = right.Valid && left.Valid
            ? Vector3.Distance(right.Upper.position,left.Upper.position) : .36f;
        float reach = right.Valid ? right.Reach : .58f;
        // Let the lowered weapon travel with the breathing/gait rather than
        // floating rigidly at the chest. Shoulder motion already supplies gait bob.
        float breathe = Mathf.Sin(Time.time*2.7f)*.006f*(1f-raised*.75f)*(1f-moving);
        Vector3 desiredPalm = shoulders + torsoRight*width*frame.Across +
            torsoForward*reach*frame.Ahead - torsoUp*(reach*frame.Down-breathe) - forward*(kick*.035f);
        desiredPalm += torsoUp*(Mathf.Sin(Mathf.Clamp(aimPitch,-60f,50f)*Mathf.Deg2Rad)*reach*.19f*raised);

        // A long fore-end cannot push the supporting arm past its reach. Move
        // the support point back along the model, while keeping the main grip fixed.
        var leftGrip = support;
        float handSpan = Vector3.Dot(support-grip,modelForward);
        if (!pistol && handSpan > reach*.63f)
            leftGrip -= modelForward*(handSpan-reach*.63f);
        Quaternion rotation = aim*Quaternion.Inverse(modelBasis);
        weapon.transform.SetPositionAndRotation(desiredPalm,rotation);
        // Bring the rear of a long prop towards the shoulder as it is raised,
        // without using the same rigid placement for pistols and launchers.
        if (!pistol && right.Valid && spec.Fx != ShotFx.Rocket)
        {
            var rearAnchor=right.Upper.position+torsoForward*reach*.13f+torsoUp*reach*.025f-torsoRight*width*.10f;
            var anchoredPalm=rearAnchor+weapon.transform.TransformVector(grip-stock);
            desiredPalm=Vector3.Lerp(desiredPalm,anchoredPalm,raised*(heavy ? .28f : .48f));
            desiredPalm -= forward*(kick*.018f);
        }
        weapon.transform.position += desiredPalm-weapon.transform.TransformPoint(grip);
        if (!right.Valid || !left.Valid) return;

        Quaternion rightRotation = right.Orientation(forward*.91f-up*.35f,up);
        // The support palm faces the other hand for a pistol, and the underside
        // of a long prop for a long gun. These are different wrist poses.
        Quaternion leftRotation = pistol
            ? left.Orientation(forward*.83f-up*.36f,up+side*.28f)
            : left.Orientation(forward*.57f+side*.54f+up*.20f,-side+up*.35f);
        Vector3 rightPole = right.Upper.position+torsoRight*reach*(Mathf.Lerp(.30f,.44f,raised)+sprinting*.15f)-torsoUp*reach*Mathf.Lerp(.89f,.65f,raised)+torsoForward*reach*.06f;
        Vector3 leftPole = left.Upper.position-torsoRight*reach*(Mathf.Lerp(.32f,.37f,raised)+sprinting*.12f)-torsoUp*reach*Mathf.Lerp(.91f,.74f,raised)+torsoForward*reach*.20f;
        // Keep both wrists inside their reachable spheres. Small translation of
        // the whole prop preserves contact at both grip points.
        FitBoth(grip,rightRotation,rightPole,leftGrip,leftRotation,leftPole);
        // Re-evaluate the wrist cone after adjusting the shared prop position.
        var finalRight = right.ComfortableWrist(weapon.transform.TransformPoint(grip),rightRotation,rightPole,out var rightWristRotation);
        var finalLeft = left.ComfortableWrist(weapon.transform.TransformPoint(leftGrip),leftRotation,leftPole,out var leftWristRotation);
        right.Pose(finalRight,rightWristRotation,rightPole);
        left.Pose(finalLeft,leftWristRotation,leftPole);
    }

    // Sample the original gait before solving the archer's upper body. Both
    // palms are placed in world space so the imported wrist axes cannot roll
    // the bow out of the grip when running or changing direction.
    public void ApplyBow(float pitch,float draw,bool nocked,float speed,float stride)
    {
        if (!weapon || bow == null) return;
        BeginOverlay();
        float dt = Time.deltaTime;
        if (wasNocked && !nocked && bowPull > .15f && right.Valid)
        {
            bowRelease = 1f;
            releaseHand = figure.InverseTransformPoint(bow.DrawPointWorld);
        }
        wasNocked = nocked;
        bowPull = Mathf.MoveTowards(bowPull,nocked ? Mathf.Clamp01(draw) : 0f,
            dt*(nocked ? 3.5f : 20f));
        bowRelease = Mathf.MoveTowards(bowRelease,0f,dt*4.5f);
        float targetRaise = Mathf.Max(nocked ? Mathf.Lerp(.55f,1f,WoodlandEquipmentMotion.Ease(bowPull)) : 0f,bowRelease);
        raised = Mathf.MoveTowards(raised,targetRaise,dt*(targetRaise>raised ? 7f : 4.5f));
        aimPitch = WoodlandEquipmentMotion.Damp(aimPitch,pitch,19f,dt);
        Locomotion(speed);

        var up = figure.up;
        var forward = figure.forward;
        var side = figure.right;
        // Bring the left shoulder forward during the draw; the pelvis still
        // follows the usual walk/sprint and the head still looks at the target.
        Torso(Mathf.Lerp(4f,38f,raised),Mathf.Lerp(2f+moving*3f,4f,raised),
            Mathf.Sin(stride*Mathf.PI*2f)*moving*(1f-raised)*2f,
            Mathf.Clamp(aimPitch,-45f,45f)*raised*.66f,.32f+raised*.55f);
        left.Shoulder(forward,Mathf.Lerp(.20f,.75f,raised));
        right.Shoulder(forward,Mathf.Lerp(.25f,-.20f,raised));
        bool valid = left.Valid && right.Valid;
        var shoulders = valid ? (right.Upper.position+left.Upper.position)*.5f :
            figure.TransformPoint(new Vector3(0,1.35f,0));
        float width = valid ? Vector3.Distance(right.Upper.position,left.Upper.position) : .36f;
        float reach = valid ? left.Reach : .58f;
        float elevation = Mathf.Lerp(-36f,Mathf.Clamp(aimPitch,-65f,60f),raised);
        Quaternion aim = figure.rotation*Quaternion.Euler(-elevation,0f,Mathf.Lerp(-38f,-4f,raised));
        var shot = aim*Vector3.forward;
        var bowUp = aim*Vector3.up;
        var bowSide = aim*Vector3.right;
        float gaitSway=Mathf.Sin(stride*Mathf.PI*2f)*moving*(1f-raised);
        Vector3 lowered = shoulders-side*width*.64f+forward*reach*(.42f+.15f*moving+.09f*sprinting)-up*reach*(.83f+.025f*gaitSway);
        Vector3 lifted = shoulders-side*width*.10f+shot*reach*.82f+up*reach*.18f;
        var palm = Vector3.Lerp(lowered,lifted,raised);
        weapon.transform.SetPositionAndRotation(palm,aim*Quaternion.Inverse(bow.Basis));
        weapon.transform.position += palm-weapon.transform.TransformPoint(bow.Grip);
        bow.Draw(0f,nocked);
        if (nocked)
        {
            // End the draw near the head/cheek instead of using a fixed pull
            // length for every character scale and aim angle.
            var anchor = (head ? head.position : shoulders+up*reach*.36f)+side*width*.25f-up*reach*.15f+forward*reach*.12f;
            float distance = Mathf.Clamp(Vector3.Dot(bow.DrawPointWorld-anchor,shot),reach*.22f,reach*.90f);
            bow.Draw(distance*bowPull,true);
        }
        if (!valid) return;

        var leftRotation = left.Orientation(shot*.85f+bowUp*.20f,bowUp);
        var rightRotation = right.Orientation(shot*.8f-bowSide*.5f,bowUp);
        var leftPole = left.Upper.position-side*reach*(.32f+.12f*moving)-up*reach*.85f+forward*reach*.26f;
        var rightPole = right.Upper.position+side*reach*Mathf.Lerp(.40f,.95f,raised)-
            up*reach*Mathf.Lerp(.95f,.12f,raised)-forward*reach*Mathf.Lerp(-.12f,.40f,raised);
        // Preserve the grip before trying to reach the string. The right
        // hand can relax away from the prop while no arrow is nocked.
        if (nocked) FitBoth(bow.DrawPointLocal,rightRotation,rightPole,bow.Grip,leftRotation,leftPole);
        else for (int i=0;i<6;i++)
        {
            var l = left.ComfortableWrist(weapon.transform.TransformPoint(bow.Grip),leftRotation,leftPole,out _);
            var correction = left.ReachCorrection(l);
            if (correction.sqrMagnitude < .000001f) break;
            weapon.transform.position += correction;
        }
        var rightRest = shoulders+side*width*.72f+forward*reach*(.27f+.15f*moving+.055f*gaitSway)-up*reach*.91f;
        var rightPalm = nocked ? bow.DrawPointWorld : rightRest;
        if (bowRelease > 0f)
        {
            var followThrough = figure.TransformPoint(releaseHand) + (-shot*.09f+side*.07f)*(1f-bowRelease);
            rightPalm = Vector3.Lerp(rightPalm,followThrough,bowRelease);
        }
        var leftWrist = left.ComfortableWrist(weapon.transform.TransformPoint(bow.Grip),leftRotation,leftPole,out var leftHand);
        var rightWrist = right.ComfortableWrist(rightPalm,rightRotation,rightPole,out var rightHand);
        left.Pose(leftWrist,leftHand,leftPole);
        right.Pose(rightWrist,rightHand,rightPole,nocked || bowRelease > 0f ? .8f : .25f);
    }

    // Tool poses share grip IK with the guns and bow, but have their own
    // upper-body keyframes. The locomotion pose is still responsible for feet.
    public void ApplyTool(float phase,float speed,bool crouch,float stride)
    {
        if (!weapon || tool == null) return;
        BeginOverlay();
        Locomotion(speed);
        var frame = WoodlandEquipmentMotion.Tool(tool.Pick,phase);
        var up = figure.up;
        var front = figure.forward;
        var side = figure.right;
        float action=phase>0f && phase<1f ? Mathf.Sin(phase*Mathf.PI) : 0f;
        float sway=Mathf.Sin(stride*Mathf.PI*2f)*moving*(1f-action);
        Torso(frame.Yaw,frame.Lean+sprinting*3f*(1f-action),frame.Roll+sway*2f,tool.Pick ? -12f*action : -3f*action,.55f+action*.28f);
        right.Shoulder(front,Mathf.Lerp(.38f,.06f,frame.Wind));
        left.Shoulder(front,Mathf.Lerp(.25f,.48f,frame.Wind));
        bool valid = right.Valid && left.Valid;
        var centre = valid ? (right.Upper.position+left.Upper.position)*.5f :
            figure.TransformPoint(new Vector3(0,1.35f,0));
        float width = valid ? Vector3.Distance(right.Upper.position,left.Upper.position) : .36f;
        float reach = valid ? right.Reach : .58f;
        // A little extra space in front of the chest while travelling prevents
        // the axe handle and cuffs from crossing the running torso.
        var palm = centre+side*width*(frame.Palm.x+.035f*sway)+up*reach*(frame.Palm.y+.025f*sway)+
            front*reach*(frame.Palm.z+(.09f*moving+.10f*sprinting)*(1f-action));
        var shaft = figure.TransformDirection(frame.Shaft).normalized;
        var edge = Vector3.ProjectOnPlane(figure.TransformDirection(frame.Edge),shaft).normalized;
        if (edge.sqrMagnitude < .001f) edge = Vector3.ProjectOnPlane(front,shaft).normalized;
        if (edge.sqrMagnitude < .001f) edge = Vector3.ProjectOnPlane(side,shaft).normalized;
        weapon.transform.SetPositionAndRotation(palm,Quaternion.LookRotation(edge,shaft)*Quaternion.Inverse(tool.Basis));
        weapon.transform.position += palm-weapon.transform.TransformPoint(tool.Grip);
        if (crouch)
        {
            float clearance = figure.position.y+.10f-weapon.transform.TransformPoint(tool.Tip).y;
            if (clearance > 0f) weapon.transform.position += up*clearance;
        }
        if (!valid) return;

        Quaternion rGrip = right.Orientation(edge*.75f+front*.30f,shaft);
        Quaternion lGrip = left.Orientation(edge*.72f+front*.28f-side*.12f,shaft);
        float high = Mathf.InverseLerp(-.45f,.38f,frame.Palm.y);
        // Left hand holds the handle end, the right holds closer to the head.
        // Do not exchange hands when the tool passes across the body.
        Vector3 supportPoint = Vector3.Lerp(tool.Support,tool.Grip,frame.Wind*.20f);
        var rightPole = right.Upper.position+side*reach*Mathf.Lerp(.43f,.78f,high)-up*reach*Mathf.Lerp(.92f,-.08f,high)+front*reach*.06f;
        var leftPole = left.Upper.position-side*reach*Mathf.Lerp(.45f,.72f,high)-up*reach*Mathf.Lerp(.94f,.18f,high)+front*reach*.21f;
        FitBoth(supportPoint,rGrip,rightPole,tool.Grip,lGrip,leftPole);
        var rightWrist = right.ComfortableWrist(weapon.transform.TransformPoint(supportPoint),rGrip,rightPole,out var rightHand);
        var leftWrist = left.ComfortableWrist(weapon.transform.TransformPoint(tool.Grip),lGrip,leftPole,out var leftHand);
        right.Pose(rightWrist,rightHand,rightPole);
        left.Pose(leftWrist,leftHand,leftPole);
    }

    sealed class ToolVisual
    {
        public readonly Vector3 Grip,Support,Tip;
        public readonly Quaternion Basis;
        public readonly bool Pick;
        public ToolVisual(GameObject model,bool pick)
        {
            Pick = pick;
            if (!TryBody(model,out var bounds,out var points)) bounds = FallbackBounds(model);
            int major = bounds.size.x >= bounds.size.y && bounds.size.x >= bounds.size.z ? 0 :
                bounds.size.y >= bounds.size.z ? 1 : 2;
            var majorAxis = major == 0 ? Vector3.right : major == 1 ? Vector3.up : Vector3.forward;
            float length = Mathf.Max(.001f,bounds.size[major]);
            bool imported = points != null && points.Length > 0;
            float Spread(bool high)
            {
                var section = new Bounds();
                bool found = false;
                foreach (var p in points)
                {
                    if ((high ? bounds.max[major]-p[major] : p[major]-bounds.min[major])>length*.18f) continue;
                    if (!found) { section = new Bounds(p,Vector3.zero); found = true; }
                    else section.Encapsulate(p);
                }
                var span = section.size;
                span[major] = 0f;
                return span.sqrMagnitude;
            }
            // Actual models have off-centre shafts. Find the narrow end and
            // sample cross-section centres at the palms, not the entire mesh box.
            bool headHigh = !imported || Spread(true)>=Spread(false);
            float sign = headHigh ? 1f : -1f;
            float butt = headHigh ? bounds.min[major] : bounds.max[major];
            Vector3 Centre(float fraction)
            {
                float coordinate = butt+sign*length*fraction;
                var result = bounds.center;
                if (imported)
                {
                    float nearest = float.MaxValue;
                    foreach (var p in points) nearest = Mathf.Min(nearest,Mathf.Abs(p[major]-coordinate));
                    var section = new Bounds();
                    bool found = false;
                    foreach (var p in points)
                    {
                        if (Mathf.Abs(p[major]-coordinate)>nearest+length*.045f) continue;
                        if (!found) { section = new Bounds(p,Vector3.zero); found = true; }
                        else section.Encapsulate(p);
                    }
                    if (found) result = section.center;
                }
                result[major] = coordinate;
                return result;
            }
            Grip = Centre(.21f);
            Support = Centre(.46f);
            var shaft = (Centre(.63f)-Centre(.17f)).normalized;
            if (shaft.sqrMagnitude < .001f) shaft = majorAxis*sign;
            int bladeAxis = (major+1)%3;
            if (bounds.size[(major+2)%3]>bounds.size[bladeAxis]) bladeAxis = (major+2)%3;
            Vector3 edge = bladeAxis == 0 ? Vector3.right : bladeAxis == 1 ? Vector3.up : Vector3.forward;
            Tip = Centre(.94f)+edge*bounds.extents[bladeAxis];
            if (imported)
            {
                // The axe's blade and pick's long point are the furthest
                // vertices from the handle near the head. This also handles
                // opposite FBX signs and the different axes of the two models.
                float best = 0f;
                foreach (var p in points)
                {
                    if (sign*(p[major]-butt)<length*.75f) continue;
                    var delta = Vector3.ProjectOnPlane(p-Grip,shaft);
                    if (delta.sqrMagnitude <= best) continue;
                    best = delta.sqrMagnitude;
                    edge = delta.normalized;
                    Tip = p;
                }
            }
            edge = Vector3.ProjectOnPlane(edge,shaft).normalized;
            Basis = Quaternion.LookRotation(edge,shaft);
        }
    }

    // The exported bow has a separate eight-vertex string in the same mesh.
    // Identify its thin connected component rather than assuming an FBX axis
    // sign. Only the equipped instance is changed; dropped bows stay intact.
    sealed class BowVisual
    {
        readonly GameObject model;
        readonly Transform arrow;
        readonly LineRenderer line;
        readonly Mesh ownedMesh;
        readonly Vector3 forward, axisUp, top, bottom, restNock, arrowRear;
        readonly Quaternion arrowRotation;
        Vector3 drawPoint;
        public readonly Vector3 Grip;
        public readonly Quaternion Basis;
        public Vector3 DrawPointWorld => model.transform.TransformPoint(drawPoint);
        public Vector3 DrawPointLocal => drawPoint;

        public BowVisual(GameObject model,Material material)
        {
            this.model = model;
            arrow = model.transform.Find("Nocked");
            if (arrow) arrow.gameObject.SetActive(false);
            MeshFilter filter = null;
            foreach (var f in model.GetComponentsInChildren<MeshFilter>())
                if (f.name == "Mesh" && f.sharedMesh) { filter = f; break; }
            bool imported = TryBody(model,out var bounds,out var points);
            if (!imported) bounds = FallbackBounds(model);
            int heightAxis = Longest(bounds.size);
            axisUp = Axis(heightAxis);
            float height = Mathf.Max(.01f,bounds.size[heightAxis]);
            int depthAxis = (heightAxis+1)%3;
            if (bounds.size[(heightAxis+2)%3] > bounds.size[depthAxis]) depthAxis = (heightAxis+2)%3;
            forward = -Axis(depthAxis);
            Grip = bounds.center;
            Vector3 stringCentre = bounds.center-forward*bounds.size[depthAxis]*.35f;
            float min = bounds.min[heightAxis]+height*.055f, max = bounds.max[heightAxis]-height*.055f;

            if (filter && points != null && points.Length > 0)
            {
                var mesh = filter.sharedMesh;
                var parents = new int[points.Length];
                var unique = new Dictionary<Vector3,int>();
                int Find(int i)
                {
                    while (parents[i] != i) { parents[i] = parents[parents[i]]; i = parents[i]; }
                    return i;
                }
                void Join(int a,int b) { parents[Find(a)] = Find(b); }
                for (int i=0;i<points.Length;i++) parents[i] = i;
                for (int i=0;i<points.Length;i++)
                    if (unique.TryGetValue(points[i],out int other)) Join(i,other);
                    else unique.Add(points[i],i);
                var triangles = new int[mesh.subMeshCount][];
                for (int sub=0;sub<triangles.Length;sub++)
                {
                    var tri = triangles[sub] = mesh.GetTriangles(sub);
                    for (int i=0;i+2<tri.Length;i+=3) { Join(tri[i],tri[i+1]); Join(tri[i],tri[i+2]); }
                }
                var parts = new Dictionary<int,Bounds>();
                for (int i=0;i<points.Length;i++)
                {
                    int root = Find(i);
                    if (!parts.TryGetValue(root,out var part)) part = new Bounds(points[i],Vector3.zero);
                    else part.Encapsulate(points[i]);
                    parts[root] = part;
                }
                int stringId = -1;
                foreach (var part in parts)
                {
                    var size = part.Value.size;
                    if (size[heightAxis] > height*.73f && size[(heightAxis+1)%3]<height*.018f &&
                        size[(heightAxis+2)%3]<height*.018f)
                    { stringId = part.Key; break; }
                }
                if (stringId >= 0)
                {
                    var stringBounds = parts[stringId];
                    stringCentre = stringBounds.center;
                    min = stringBounds.min[heightAxis]; max = stringBounds.max[heightAxis];
                    bool found = false;
                    var gripBounds = new Bounds();
                    for (int i=0;i<points.Length;i++)
                    {
                        if (Find(i) == stringId || Mathf.Abs(points[i][heightAxis]-bounds.center[heightAxis])>height*.045f) continue;
                        if (!found) { gripBounds = new Bounds(points[i],Vector3.zero); found = true; }
                        else gripBounds.Encapsulate(points[i]);
                    }
                    if (found) Grip = gripBounds.center;
                    var difference = Vector3.ProjectOnPlane(Grip-stringCentre,axisUp);
                    if (difference.sqrMagnitude > .00001f) forward = difference.normalized;
                    ownedMesh = Object.Instantiate(mesh);
                    ownedMesh.name = "Equipped bow limbs";
                    for (int sub=0;sub<triangles.Length;sub++)
                    {
                        var keep = new List<int>();
                        var tri = triangles[sub];
                        for (int i=0;i+2<tri.Length;i+=3)
                            if (Find(tri[i]) != stringId) { keep.Add(tri[i]); keep.Add(tri[i+1]); keep.Add(tri[i+2]); }
                        ownedMesh.SetTriangles(keep,sub,false);
                    }
                    filter.sharedMesh = ownedMesh;
                }
            }
            Basis = Quaternion.LookRotation(forward,axisUp);
            var upper = stringCentre; upper[heightAxis] = max;
            var lower = stringCentre; lower[heightAxis] = min;
            top = upper; bottom = lower;
            restNock = Vector3.Lerp(bottom,top,.54f);
            drawPoint = restNock;
            // If the original string could not be separated, avoid two
            // strings; the supplied imported mesh is separable.
            if (material && (ownedMesh || !imported))
            {
                line = new GameObject("Bowstring").AddComponent<LineRenderer>();
                line.transform.SetParent(model.transform,false);
                line.useWorldSpace = false;
                line.positionCount = 3;
                line.startWidth = line.endWidth = .004f;
                line.sharedMaterial = material;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (arrow)
            {
                if (!TryBody(arrow.gameObject,out var a,out _)) a = FallbackBounds(arrow.gameObject);
                int longAxis = Longest(a.size);
                var direction = Axis(longAxis);
                var fletchUp = longAxis == 1 ? Vector3.forward : Vector3.up;
                arrowRotation = Quaternion.LookRotation(forward,axisUp)*Quaternion.Inverse(Quaternion.LookRotation(direction,fletchUp));
                arrowRear = a.center;
                arrowRear[longAxis] = a.min[longAxis];
                arrow.localRotation = arrowRotation;
            }
            Draw(0f,false);
        }

        static int Longest(Vector3 v) => v.x >= v.y && v.x >= v.z ? 0 : v.y >= v.z ? 1 : 2;
        static Vector3 Axis(int index) => index == 0 ? Vector3.right : index == 1 ? Vector3.up : Vector3.forward;

        public void Draw(float distance,bool nocked)
        {
            drawPoint = restNock-forward*distance/Mathf.Max(.001f,Mathf.Abs(model.transform.lossyScale.x));
            if (nocked) drawPoint -= Basis*Vector3.right*.022f;
            if (line)
            {
                line.SetPosition(0,bottom);
                line.SetPosition(1,drawPoint);
                line.SetPosition(2,top);
            }
            if (arrow)
            {
                arrow.localRotation = arrowRotation;
                arrow.localPosition = drawPoint-arrowRotation*Vector3.Scale(arrowRear,arrow.localScale);
                arrow.gameObject.SetActive(nocked);
            }
        }

        public void Dispose()
        {
            if (ownedMesh) Object.Destroy(ownedMesh);
        }
    }

    sealed class Arm
    {
        public readonly Transform Upper;
        readonly Transform lower, hand, clavicle, upperTwist1, upperTwist2, twist1, twist2;
        readonly Quaternion basis, upperBasis, lowerBasis;
        readonly Quaternion upperTwistRest1, upperTwistRest2, twistRest1, twistRest2;
        readonly Vector3 forearmAcross;
        readonly Vector3 palmOffset;
        readonly bool calibrated;
        readonly List<Finger> fingers = new();
        public bool Valid => Upper && lower && hand;
        public bool HasPalm => Valid && calibrated;
        public Vector3 PalmWorld => hand.TransformPoint(palmOffset);
        public float Reach => Valid ? Vector3.Distance(Upper.position,lower.position)+
            Vector3.Distance(lower.position,hand.position) : .58f;

        public Arm(Dictionary<string,Transform> joints,Dictionary<Transform,Matrix4x4> bind,string side,int sign,Vector3 forward,System.Action<Transform> track)
        {
            Transform Bone(string name) => joints.TryGetValue("CC_Base_"+side+"_"+name,out var bone) ? bone : null;
            var index = Bone("Index1");
            var pinky = Bone("Pinky1");
            bool useBind = true;
            foreach (var b in new[] {Bone("Upperarm"),Bone("Forearm"),Bone("Hand"),index,pinky})
                useBind &= b && bind.ContainsKey(b);
            // Never mix the animated world positions of a missing bone with
            // other bind-pose positions. Fall back consistently for that arm.
            Matrix4x4 Rest(Transform bone)
            {
                if (!useBind) return bone.localToWorldMatrix;
                if (bind.TryGetValue(bone,out var matrix)) return matrix;
                return bone.parent ? Rest(bone.parent)*Matrix4x4.TRS(bone.localPosition,bone.localRotation,bone.localScale) : bone.localToWorldMatrix;
            }
            Vector3 RestPoint(Transform bone) => Rest(bone).MultiplyPoint3x4(Vector3.zero);
            Quaternion RestLocal(Transform bone) => !bone ? Quaternion.identity :
                useBind && bind.ContainsKey(bone) && bone.parent && bind.ContainsKey(bone.parent)
                    ? (Rest(bone.parent).inverse*Rest(bone)).rotation : bone.localRotation;
            Upper = Bone("Upperarm");
            lower = Bone("Forearm");
            hand = Bone("Hand");
            clavicle = Bone("Clavicle");
            upperTwist1 = Bone("UpperarmTwist01");
            upperTwist2 = Bone("UpperarmTwist02");
            twist1 = Bone("ForearmTwist01");
            twist2 = Bone("ForearmTwist02");
            upperTwistRest1 = RestLocal(upperTwist1);
            upperTwistRest2 = RestLocal(upperTwist2);
            twistRest1 = RestLocal(twist1);
            twistRest2 = RestLocal(twist2);
            basis = upperBasis = lowerBasis = Quaternion.identity;
            foreach (var bone in new[] {Upper,lower,hand,clavicle,upperTwist1,upperTwist2,twist1,twist2}) track(bone);
            if (!Valid) return;
            if (!index || !pinky) return;
            var knuckles = (RestPoint(index)+RestPoint(pinky))*.5f;
            var along = (knuckles-RestPoint(hand)).normalized;
            var across = (RestPoint(index)-RestPoint(pinky)).normalized;
            if (along.sqrMagnitude < .01f || across.sqrMagnitude < .01f) return;
            // The thumb edge defines the anatomical inside of the elbow in the
            // nearly straight bind pose. Calibrate both segments independently.
            Quaternion SegmentBasis(Transform start, Transform end)
            {
                var direction = (RestPoint(end)-RestPoint(start)).normalized;
                var flex = Vector3.ProjectOnPlane(across,direction);
                if (flex.sqrMagnitude < .001f) flex = Vector3.ProjectOnPlane(forward,direction);
                var inverse = Quaternion.Inverse(Rest(start).rotation);
                return Quaternion.LookRotation(inverse*direction,inverse*flex);
            }
            upperBasis = SegmentBasis(Upper,lower);
            lowerBasis = SegmentBasis(lower,hand);
            calibrated = true;
            var handInverse = Quaternion.Inverse(Rest(hand).rotation);
            basis = Quaternion.LookRotation(handInverse*along,handInverse*across);
            forearmAcross = Quaternion.Inverse(Rest(lower).rotation)*across;
            palmOffset = Rest(hand).inverse.MultiplyPoint3x4(Vector3.Lerp(RestPoint(hand),knuckles,.64f));
            var inward = Vector3.Cross(along,across)*sign;
            foreach (string digit in new[] {"Thumb","Index","Mid","Middle","Ring","Pinky"})
            {
                for (int i=1; i<=3; i++)
                {
                    var joint = Bone(digit+i);
                    if (!joint || joint.childCount == 0) continue;
                    var direction = (RestPoint(joint.GetChild(0))-RestPoint(joint)).normalized;
                    var curl = Vector3.Cross(direction,inward);
                    if (curl.sqrMagnitude < .001f) continue;
                    float angle = digit == "Thumb" ? (i == 1 ? 12f : 19f) :
                        (i == 1 ? 29f : i == 2 ? 43f : 29f)*(digit == "Index" ? .65f : 1f);
                    fingers.Add(new Finger(joint,Quaternion.Inverse(Rest(joint).rotation)*curl.normalized,angle,RestLocal(joint)));
                    track(joint);
                }
            }
        }

        public void Shoulder(Vector3 forward,float amount)
        {
            if (!Valid || !clavicle) return;
            var direction = Upper.position-clavicle.position;
            var desired = direction+forward*(direction.magnitude*amount);
            if (direction.sqrMagnitude < .0001f || desired.sqrMagnitude < .0001f) return;
            clavicle.rotation = Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(direction,desired),12f)*clavicle.rotation;
        }

        public Quaternion Orientation(Vector3 along,Vector3 across) =>
            Quaternion.LookRotation(along,across)*Quaternion.Inverse(basis);

        public Vector3 Wrist(Vector3 palm,Quaternion rotation) =>
            palm-rotation*Vector3.Scale(palmOffset,hand.lossyScale);

        // A fixed palm frame can force the wrist to fold backwards if the
        // elbow is close to the torso. Iteratively align the hand to a cone
        // around the forearm, then reposition the wrist to keep palm contact.
        public Vector3 ComfortableWrist(Vector3 palm,Quaternion gripRotation,Vector3 pole,out Quaternion rotation)
        {
            rotation = gripRotation;
            if (!calibrated) return Wrist(palm,rotation);
            var across = gripRotation*basis*Vector3.up;
            var requested = gripRotation*basis*Vector3.forward;
            for (int i=0; i<5; i++)
            {
                var target = Wrist(palm,rotation);
                if (!Solve(target,pole,out var elbow,out var wrist)) return target;
                var forearm = (wrist-elbow).normalized;
                var comfortable = Vector3.RotateTowards(forearm,requested,36f*Mathf.Deg2Rad,0f);
                var breadth = Vector3.ProjectOnPlane(across,comfortable);
                if (breadth.sqrMagnitude < .0001f) break;
                rotation = Quaternion.LookRotation(comfortable,breadth)*Quaternion.Inverse(basis);
            }
            return Wrist(palm,rotation);
        }

        public Vector3 ReachCorrection(Vector3 target)
        {
            return WoodlandEquipmentMotion.ReachCorrection(Upper.position,target,Reach);
        }

        bool Solve(Vector3 target,Vector3 pole,out Vector3 elbow,out Vector3 wrist)
        {
            // Analytic two-bone IK: keep both original bone lengths, place the
            // elbow on its bend plane, then rotate the wrist to the grip.
            var origin = Upper.position;
            elbow = lower.position;
            wrist = hand.position;
            float a = Vector3.Distance(origin,lower.position);
            float b = Vector3.Distance(lower.position,hand.position);
            if (a < .001f || b < .001f) return false;
            var delta = target-origin;
            float distance = delta.magnitude;
            if (distance < .001f) return false;
            var direction = delta/distance;
            float d = Mathf.Clamp(distance,Mathf.Abs(a-b)+.0001f,a+b-.0001f);
            var bend = Vector3.ProjectOnPlane(pole-origin,direction);
            if (bend.sqrMagnitude < .00001f)
                bend = Vector3.ProjectOnPlane(lower.position-origin,direction);
            if (bend.sqrMagnitude < .00001f)
                bend = Vector3.Cross(direction,Mathf.Abs(direction.y)<.9f ? Vector3.up : Vector3.right);
            bend.Normalize();
            float along = (a*a-b*b+d*d)/(2*d);
            float height = Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            elbow = origin+direction*along+bend*height;
            wrist = origin+direction*d;
            return true;
        }

        public void Pose(Vector3 target,Quaternion handRotation,Vector3 pole,float grasp = 1f)
        {
            if (!Solve(target,pole,out var elbow,out var wrist)) return;
            var origin = Upper.position;
            // Fix the upper-arm roll to the actual bend plane rather than
            // inheriting arbitrary shoulder twist from the running animation.
            var upperDirection = (elbow-origin).normalized;
            var upperFlex = Vector3.ProjectOnPlane(wrist-elbow,upperDirection);
            if (calibrated && upperFlex.sqrMagnitude > .000001f)
                Upper.rotation = Quaternion.LookRotation(upperDirection,upperFlex)*Quaternion.Inverse(upperBasis);
            else Upper.rotation = Quaternion.FromToRotation(lower.position-origin,elbow-origin)*Upper.rotation;
            var lowerDirection = (wrist-elbow).normalized;
            var lowerFlex = Vector3.ProjectOnPlane(-upperDirection,lowerDirection);
            if (calibrated && lowerFlex.sqrMagnitude > .000001f)
                lower.rotation = Quaternion.LookRotation(lowerDirection,lowerFlex)*Quaternion.Inverse(lowerBasis);
            else lower.rotation = Quaternion.FromToRotation(hand.position-lower.position,wrist-lower.position)*lower.rotation;
            // These are auxiliary skin bones, not separate elbows. Reset their
            // locomotion roll so the sleeve follows this solution consistently.
            if (upperTwist1) upperTwist1.localRotation = upperTwistRest1;
            if (upperTwist2) upperTwist2.localRotation = upperTwistRest2;
            if (twist1) twist1.localRotation = twistRest1;
            if (twist2) twist2.localRotation = twistRest2;
            // Share the wrist roll with the forearm and its twist bones instead
            // of producing a sharp rotation only at the cuff.
            var axis = (hand.position-lower.position).normalized;
            var currentAcross = Vector3.ProjectOnPlane(lower.TransformDirection(forearmAcross),axis);
            var goalAcross = Vector3.ProjectOnPlane(handRotation*basis*Vector3.up,axis);
            if (currentAcross.sqrMagnitude > .0001f && goalAcross.sqrMagnitude > .0001f)
            {
                float twist = Mathf.Clamp(Vector3.SignedAngle(currentAcross,goalAcross,axis),-95f,95f);
                lower.rotation = Quaternion.AngleAxis(twist*.25f,axis)*lower.rotation;
                if (twist1) twist1.rotation = Quaternion.AngleAxis(twist*.15f,axis)*twist1.rotation;
                if (twist2) twist2.rotation = Quaternion.AngleAxis(twist*.40f,axis)*twist2.rotation;
            }
            hand.rotation = handRotation;
            GripFingers(grasp);
        }

        public void GripFingers(float grasp)
        {
            foreach (var finger in fingers) finger.Apply(grasp);
        }

        readonly struct Finger
        {
            readonly Transform bone;
            readonly Quaternion rest;
            readonly Vector3 axis;
            readonly float angle;
            public Finger(Transform bone,Vector3 axis,float angle,Quaternion rest)
            { this.bone = bone; this.rest = rest; this.axis = axis; this.angle = angle; }
            public void Apply(float grasp) => bone.localRotation = rest*Quaternion.AngleAxis(angle*grasp,axis);
        }
    }
}
