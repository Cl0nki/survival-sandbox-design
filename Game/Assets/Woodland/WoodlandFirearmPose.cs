using System.Collections.Generic;
using UnityEngine;

// Visual equipment pose. Firearms are mounted in figure space and both arms
// follow grip points on the imported mesh after the locomotion pose is sampled.
sealed class WoodlandFirearmPose
{
    readonly Transform figure;
    readonly Arm right, left;
    readonly Transform chest, neck;
    readonly List<Transform> overlayBones = new();
    readonly Quaternion[] sampledRotations;
    bool overlayApplied;
    GameObject weapon;
    ArmSpec spec;
    Quaternion modelBasis;
    Vector3 grip, support, modelForward, modelRight;
    bool pistol;
    float raised, moving;

    public WoodlandFirearmPose(Transform figure, GameObject character)
    {
        this.figure = figure;
        var joints = new Dictionary<string, Transform>();
        if (character)
            foreach (var joint in character.GetComponentsInChildren<Transform>(true))
                if (!joints.ContainsKey(joint.name)) joints.Add(joint.name,joint);
        joints.TryGetValue("CC_Base_Spine02",out chest);
        joints.TryGetValue("CC_Base_NeckTwist01",out neck);
        Track(chest);
        Track(neck);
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

    public void SetWeapon(GameObject next, Item kind, Vector3 referenceForward)
    {
        weapon = null;
        raised = moving = 0f;
        if (!next || !WoodlandArms.Try(kind,out spec) || !spec.Firearm) return;
        weapon = next;
        pistol = spec.Fx == ShotFx.Pistol;
        bool imported = TryBody(weapon,out var bounds,out _);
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
        if (pistol)
            support = grip + modelForward*.015f - modelRight*.044f - Vector3.up*.013f;
        else
            support = Point(profile.support,profile.supportHeight,-.018f)-Vector3.up*.025f;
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

    public void Apply(float pitch, float recoil, bool aiming, float speed, bool crouch)
    {
        if (!weapon) return;
        // The overlay is always relative to this frame's locomotion pose.
        for (int i=0; i<overlayBones.Count; i++) sampledRotations[i] = overlayBones[i].localRotation;
        overlayApplied = true;
        float shot = Mathf.Clamp01(recoil);
        float kick = shot*spec.Kick;
        float dt = Time.deltaTime;
        float target = Mathf.Max(aiming ? 1f : 0f,shot*.80f);
        raised = Mathf.Lerp(raised,target,1f-Mathf.Exp(-(target>raised ? 13f : 7f)*dt));
        moving = Mathf.Lerp(moving,Mathf.InverseLerp(.35f,4f,speed),1f-Mathf.Exp(-9f*dt));
        float elevation = Mathf.Lerp(pistol ? -20f : -12f,Mathf.Clamp(pitch,-55f,45f),raised) + kick*7f;
        float carryYaw = pistol ? 0f : Mathf.Lerp(-27f,0f,raised);
        Quaternion aim = figure.rotation*Quaternion.Euler(0,carryYaw,0)*Quaternion.Euler(-elevation,0,0);
        Vector3 forward = aim*Vector3.forward, up = aim*Vector3.up, side = aim*Vector3.right;
        Vector3 torsoRight = figure.right, torsoUp = figure.up, torsoForward = figure.forward;

        // Turn and lean the chest a little into the pose, not the pelvis or legs.
        // The neck counterturns to keep the head facing the character's look direction.
        float yaw = Mathf.Lerp(2f,pistol ? 1f : 12f,raised);
        float lean = Mathf.Lerp(2f+moving*2f,crouch ? 5f : 7f,raised);
        Quaternion chestShift = Quaternion.AngleAxis(yaw,torsoUp)*Quaternion.AngleAxis(lean,torsoRight);
        if (chest) chest.rotation = chestShift*chest.rotation;
        if (neck)
        {
            neck.rotation = Quaternion.Inverse(chestShift)*neck.rotation;
            neck.rotation = Quaternion.AngleAxis(-Mathf.Clamp(pitch,-35f,35f)*raised*.40f,torsoRight)*neck.rotation;
        }
        right.Shoulder(torsoForward,Mathf.Lerp(.10f,.55f,raised));
        left.Shoulder(torsoForward,Mathf.Lerp(.18f,.65f,raised));
        var shoulders = right.Valid && left.Valid
            ? (right.Upper.position+left.Upper.position)*.5f
            : figure.TransformPoint(new Vector3(0,1.35f,0));
        float width = right.Valid && left.Valid
            ? Vector3.Distance(right.Upper.position,left.Upper.position) : .36f;
        float reach = right.Valid ? right.Reach : .58f;
        float ahead = pistol ? Mathf.Lerp(.57f,.86f,raised) : Mathf.Lerp(.53f,.48f,raised);
        float down = pistol ? Mathf.Lerp(.62f,.13f,raised) : Mathf.Lerp(.44f,.12f,raised);
        // Only while travelling: keep a small buffer between the arms and
        // shirt as the pelvis bobs/turns. The approved standing pose is unchanged.
        float travelClearance = moving*Mathf.Lerp(.055f,.095f,Mathf.InverseLerp(4f,6f,speed));
        ahead += travelClearance*(1f-raised*.65f);
        // Let the lowered weapon travel with the breathing/gait rather than
        // floating rigidly at the chest. Shoulder motion already supplies gait bob.
        float breathe = Mathf.Sin(Time.time*2.7f)*.006f*(1f-raised*.75f)*(1f-moving);
        Vector3 desiredPalm = shoulders + torsoRight*width*(pistol ? .12f : .42f) +
            torsoForward*reach*ahead - torsoUp*(reach*down-breathe) - forward*(kick*.035f);
        desiredPalm += torsoUp*(Mathf.Sin(Mathf.Clamp(pitch,-45f,35f)*Mathf.Deg2Rad)*reach*.15f*raised);

        // A long fore-end cannot push the supporting arm past its reach. Move
        // the support point back along the model, while keeping the main grip fixed.
        var leftGrip = support;
        float handSpan = Vector3.Dot(support-grip,modelForward);
        if (!pistol && handSpan > reach*.55f)
            leftGrip -= modelForward*(handSpan-reach*.55f);
        Quaternion rotation = aim*Quaternion.Inverse(modelBasis);
        weapon.transform.SetPositionAndRotation(desiredPalm,rotation);
        weapon.transform.position += desiredPalm-weapon.transform.TransformPoint(grip);
        if (!right.Valid || !left.Valid) return;

        Quaternion rightRotation = right.Orientation(forward*.95f-up*.31f,up);
        // The support palm faces the other hand for a pistol, and the underside
        // of a long prop for a long gun. These are different wrist poses.
        Quaternion leftRotation = pistol
            ? left.Orientation(forward*.82f-up*.55f,up)
            : left.Orientation(forward*.68f+side*.49f+up*.18f,-side+up*.15f);
        Vector3 rightPole = right.Upper.position+torsoRight*reach*(Mathf.Lerp(.07f,.27f,raised)+travelClearance)-torsoUp*reach*.96f+torsoForward*reach*(.02f+travelClearance);
        Vector3 leftPole = left.Upper.position-torsoRight*reach*(Mathf.Lerp(.06f,.23f,raised)+travelClearance)-torsoUp*reach*.96f+torsoForward*reach*(.18f+travelClearance);
        // Keep both wrists inside their reachable spheres. Small translation of
        // the whole prop preserves contact at both grip points.
        for (int i=0; i<6; i++)
        {
            var rightTarget = right.ComfortableWrist(weapon.transform.TransformPoint(grip),rightRotation,rightPole,out _);
            var leftTarget = left.ComfortableWrist(weapon.transform.TransformPoint(leftGrip),leftRotation,leftPole,out _);
            Vector3 shift = right.ReachCorrection(rightTarget) + left.ReachCorrection(leftTarget);
            if (shift.sqrMagnitude < .000001f) break;
            shift *= .5f;
            weapon.transform.position += shift;
        }
        // Re-evaluate the wrist cone after adjusting the shared prop position.
        var finalRight = right.ComfortableWrist(weapon.transform.TransformPoint(grip),rightRotation,rightPole,out var rightWristRotation);
        var finalLeft = left.ComfortableWrist(weapon.transform.TransformPoint(leftGrip),leftRotation,leftPole,out var leftWristRotation);
        right.Pose(finalRight,rightWristRotation,rightPole);
        left.Pose(finalLeft,leftWristRotation,leftPole);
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
            foreach (string digit in new[] {"Index","Mid","Middle","Ring","Pinky"})
            {
                for (int i=1; i<=3; i++)
                {
                    var joint = Bone(digit+i);
                    if (!joint || joint.childCount == 0) continue;
                    var direction = (RestPoint(joint.GetChild(0))-RestPoint(joint)).normalized;
                    var curl = Vector3.Cross(direction,inward);
                    if (curl.sqrMagnitude < .001f) continue;
                    float angle = (i == 1 ? 24f : i == 2 ? 38f : 22f)*(digit == "Index" ? .65f : 1f);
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
                var comfortable = Vector3.RotateTowards(forearm,requested,32f*Mathf.Deg2Rad,0f);
                var breadth = Vector3.ProjectOnPlane(across,comfortable);
                if (breadth.sqrMagnitude < .0001f) break;
                rotation = Quaternion.LookRotation(comfortable,breadth)*Quaternion.Inverse(basis);
            }
            return Wrist(palm,rotation);
        }

        public Vector3 ReachCorrection(Vector3 target)
        {
            var delta = target-Upper.position;
            float length = delta.magnitude, limit = Reach*.96f;
            return length > limit ? -delta*(1f-limit/length) : Vector3.zero;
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

        public void Pose(Vector3 target,Quaternion handRotation,Vector3 pole)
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
            foreach (var finger in fingers) finger.Apply();
        }

        readonly struct Finger
        {
            readonly Transform bone;
            readonly Quaternion rest;
            readonly Vector3 axis;
            readonly float angle;
            public Finger(Transform bone,Vector3 axis,float angle,Quaternion rest)
            { this.bone = bone; this.rest = rest; this.axis = axis; this.angle = angle; }
            public void Apply() => bone.localRotation = rest*Quaternion.AngleAxis(angle,axis);
        }
    }
}
