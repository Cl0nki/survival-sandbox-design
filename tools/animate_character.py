"""Author locomotion clips for the survival character and export an animation FBX.

The source mesh stays unchanged. New actions start from a standing idle pose and
are written next to the character so Unity can play them on the same rig.
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

import bpy
from mathutils import Quaternion, Vector


ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "Game" / "Assets" / "Resources" / "Animpic" / "Survival" / "Character" / "Male_Survival_Unity_SK.fbx"
OUT = ROOT / "Game" / "Assets" / "Resources" / "Animpic" / "Survival" / "Character" / "Male_Survival_Anims.fbx"
PREVIEW = ROOT / "Game" / "Temp" / "charpack"
FPS = 30
IDLE_FRAME = 30
KEEP = {
    "CHR_BaseMale_Head", "CHR_Beard_02", "CHR_Hat_02B", "CHR_Male_Torso_02AOut",
    "CHR_Male_Pant_01A_Long", "CHR_Shoe_01A",
}


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    return "--preview" in argv


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def import_character():
    if not SRC.exists():
        raise SystemExit(f"missing character FBX: {SRC}")
    bpy.ops.import_scene.fbx(filepath=str(SRC))
    arm = next(obj for obj in bpy.data.objects if obj.type == "ARMATURE")
    idle = bpy.data.actions.get("Armature|Idle")
    if idle is None:
        raise SystemExit("character FBX has no Idle action")
    if arm.animation_data is None:
        arm.animation_data_create()
    arm.animation_data.action = idle
    if idle.slots:
        arm.animation_data.action_slot = idle.slots[0]
    bpy.context.scene.render.fps = FPS
    bpy.context.scene.frame_set(IDLE_FRAME)
    bpy.context.view_layer.update()
    return arm


def capture_pose(arm):
    pose = {}
    for bone in arm.pose.bones:
        bone.rotation_mode = "QUATERNION"
        pose[bone.name] = (
            bone.rotation_quaternion.copy(),
            bone.location.copy(),
            bone.scale.copy(),
        )
    return pose


def apply_pose(arm, pose):
    for bone in arm.pose.bones:
        rot, loc, scale = pose[bone.name]
        bone.rotation_mode = "QUATERNION"
        bone.rotation_quaternion = rot
        bone.location = loc
        bone.scale = scale


def add_rot(arm, name, axis, degrees):
    bone = arm.pose.bones[name]
    vector = {"X": (1.0, 0.0, 0.0), "Y": (0.0, 1.0, 0.0), "Z": (0.0, 0.0, 1.0)}[axis]
    bone.rotation_quaternion = bone.rotation_quaternion @ Quaternion(vector, math.radians(degrees))


def add_loc(arm, name, delta):
    arm.pose.bones[name].location = arm.pose.bones[name].location + Vector(delta)


def bind_action(arm, name):
    action = bpy.data.actions.new(name)
    arm.animation_data.action = action
    if not action.slots:
        action.slots.new(id_type="OBJECT", name=arm.name)
    arm.animation_data.action_slot = action.slots[0]
    return action


def key_pose(arm, frame):
    for bone in arm.pose.bones:
        bone.keyframe_insert("rotation_quaternion", frame=frame)
        bone.keyframe_insert("location", frame=frame)
        bone.keyframe_insert("scale", frame=frame)


def gait(arm, pose, phase, swing, bend, arm_swing, bob, lean, crouch):
    apply_pose(arm, pose)
    stride = math.sin(phase)
    left_lift = max(0.0, math.sin(phase + math.pi * 0.5))
    right_lift = max(0.0, math.sin(phase - math.pi * 0.5))
    add_rot(arm, "CC_Base_L_Thigh", "Z", crouch * 34 + swing * stride)
    add_rot(arm, "CC_Base_R_Thigh", "Z", crouch * 34 - swing * stride)
    add_rot(arm, "CC_Base_L_Calf", "Z", -crouch * 52 - bend * left_lift)
    add_rot(arm, "CC_Base_R_Calf", "Z", -crouch * 52 - bend * right_lift)
    add_rot(arm, "CC_Base_L_Foot", "Z", crouch * 16 + 8 * left_lift)
    add_rot(arm, "CC_Base_R_Foot", "Z", crouch * 16 + 8 * right_lift)
    add_rot(arm, "CC_Base_L_Upperarm", "X", crouch * 8 - arm_swing * stride)
    add_rot(arm, "CC_Base_R_Upperarm", "X", crouch * 8 + arm_swing * stride)
    add_rot(arm, "CC_Base_L_Forearm", "X", 10 + crouch * 8 + 6 * max(0.0, -stride))
    add_rot(arm, "CC_Base_R_Forearm", "X", 10 + crouch * 8 + 6 * max(0.0, stride))
    add_rot(arm, "CC_Base_Spine01", "X", lean + crouch * 8)
    add_rot(arm, "CC_Base_Spine02", "X", lean * 0.6 + crouch * 6)
    add_rot(arm, "CC_Base_Spine02", "Y", 5 * stride)
    add_rot(arm, "CC_Base_Hip", "Y", 3 * stride)
    add_loc(arm, "CC_Base_Hip", (0.0, -crouch * 10 + bob * abs(math.sin(phase * 2)), 0.0))


def crouch_idle(arm, pose, phase):
    apply_pose(arm, pose)
    breath = math.sin(phase)
    add_rot(arm, "CC_Base_L_Thigh", "Z", 34)
    add_rot(arm, "CC_Base_R_Thigh", "Z", 34)
    add_rot(arm, "CC_Base_L_Calf", "Z", -52)
    add_rot(arm, "CC_Base_R_Calf", "Z", -52)
    add_rot(arm, "CC_Base_L_Foot", "Z", 16)
    add_rot(arm, "CC_Base_R_Foot", "Z", 16)
    add_rot(arm, "CC_Base_L_Upperarm", "X", 8)
    add_rot(arm, "CC_Base_R_Upperarm", "X", 8)
    add_rot(arm, "CC_Base_L_Forearm", "X", 16)
    add_rot(arm, "CC_Base_R_Forearm", "X", 16)
    add_rot(arm, "CC_Base_Spine01", "X", 8 + breath * 1.4)
    add_rot(arm, "CC_Base_Spine02", "X", 6)
    add_loc(arm, "CC_Base_Hip", (0.0, -10 + breath * 0.6, 0.0))


def swing_pose(arm, pose, t):
    apply_pose(arm, pose)
    # Wind up, chop forward, then settle. t is 0..1.
    if t < 0.28:
        u = t / 0.28
        raise_arm = u
        chop = 0.0
    elif t < 0.62:
        u = (t - 0.28) / 0.34
        raise_arm = 1.0 - u
        chop = u
    else:
        u = (t - 0.62) / 0.38
        raise_arm = 0.0
        chop = 1.0 - u
    add_rot(arm, "CC_Base_R_Upperarm", "X", -48 * raise_arm + 36 * chop)
    add_rot(arm, "CC_Base_R_Upperarm", "Z", 16 * raise_arm - 10 * chop)
    add_rot(arm, "CC_Base_R_Forearm", "X", 22 * raise_arm + 8 * chop)
    add_rot(arm, "CC_Base_L_Upperarm", "X", 10 * raise_arm - 6 * chop)
    add_rot(arm, "CC_Base_Spine02", "Y", -10 * raise_arm + 14 * chop)
    add_rot(arm, "CC_Base_Spine01", "X", 4 * chop)
    add_rot(arm, "CC_Base_R_Thigh", "Z", 6 * chop)
    add_rot(arm, "CC_Base_L_Thigh", "Z", -4 * chop)


def write_cycle(arm, pose, name, frames, sampler):
    bind_action(arm, name)
    for frame in range(frames + 1):
        t = frame / frames
        sampler(t * math.tau if name != "Swing" else t)
        bpy.context.view_layer.update()
        key_pose(arm, frame + 1)
    print("keyed", name, "frames", frames + 1)


def export_anims(arm):
    OUT.parent.mkdir(parents=True, exist_ok=True)
    keep = {"Walk", "Run", "CrouchIdle", "CrouchWalk", "Swing"}
    for action in list(bpy.data.actions):
        if action.name not in keep:
            bpy.data.actions.remove(action)
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=str(OUT),
        use_selection=True,
        object_types={"ARMATURE"},
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        axis_forward="-Z",
        axis_up="Y",
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        armature_nodetype="NULL",
        primary_bone_axis="Y",
        secondary_bone_axis="X",
    )
    print("exported", OUT, OUT.stat().st_size)


def setup_preview():
    for obj in bpy.data.objects:
        if obj.type == "MESH":
            hide = obj.name not in KEEP
            obj.hide_render = hide
            obj.hide_viewport = hide
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.render.resolution_x = 420
    scene.render.resolution_y = 580
    scene.render.image_settings.file_format = "PNG"
    world = bpy.data.worlds.new("World")
    scene.world = world
    world.color = (0.45, 0.5, 0.52)
    light = bpy.data.objects.new("Key", bpy.data.lights.new("Key", "SUN"))
    scene.collection.objects.link(light)
    light.rotation_euler = (math.radians(40), math.radians(25), math.radians(20))
    target = bpy.data.objects.new("Target", None)
    scene.collection.objects.link(target)
    target.location = (0.05, 0.95, 0.0)
    cam = bpy.data.objects.new("Side", bpy.data.cameras.new("Side"))
    scene.collection.objects.link(cam)
    cam.location = (0.05, 0.95, 3.5)
    track = cam.constraints.new("TRACK_TO")
    track.target = target
    track.track_axis = "TRACK_NEGATIVE_Z"
    track.up_axis = "UP_Y"
    scene.camera = cam
    PREVIEW.mkdir(parents=True, exist_ok=True)


def render_action(arm, name, frames):
    action = bpy.data.actions[name]
    arm.animation_data.action = action
    arm.animation_data.action_slot = action.slots[0]
    for frame in frames:
        bpy.context.scene.frame_set(frame)
        bpy.context.view_layer.update()
        path = PREVIEW / f"clip-{name}-{frame:02d}.png"
        bpy.context.scene.render.filepath = str(path)
        bpy.ops.render.render(write_still=True)
        print("preview", path.name)


def main():
    preview = parse_args()
    clear_scene()
    arm = import_character()
    pose = capture_pose(arm)
    arm.animation_data.action = None
    for obj in bpy.data.objects:
        if obj.type == "MESH" and obj.animation_data:
            obj.animation_data.action = None

    write_cycle(arm, pose, "Walk", 24, lambda phase: gait(arm, pose, phase, 24, 28, 18, 1.6, 3, 0))
    write_cycle(arm, pose, "Run", 16, lambda phase: gait(arm, pose, phase, 34, 40, 26, 2.4, 10, 0))
    write_cycle(arm, pose, "CrouchIdle", 40, lambda phase: crouch_idle(arm, pose, phase))
    write_cycle(arm, pose, "CrouchWalk", 28, lambda phase: gait(arm, pose, phase, 16, 18, 10, 1.0, 4, 1))
    write_cycle(arm, pose, "Swing", 20, lambda t: swing_pose(arm, pose, t))

    if preview:
        setup_preview()
        render_action(arm, "Walk", (1, 7, 13, 19))
        render_action(arm, "Run", (1, 5, 9, 13))
        render_action(arm, "CrouchIdle", (1, 20))
        render_action(arm, "CrouchWalk", (1, 8, 15))
        render_action(arm, "Swing", (1, 7, 13, 20))

    export_anims(arm)
    print("character animation export complete")


if __name__ == "__main__":
    main()
