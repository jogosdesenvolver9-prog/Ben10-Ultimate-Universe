"""Export the user-provided Omnitrix .blend file to a Unity FBX model.

Run with Blender 4.0+:
  blender -b "Assets/Art/Source/Omnitrix Ben10.blend" --python Tools/export_omnitrix.py -- \
    --output Assets/Art/Models/Omnitrix_Ben10.fbx

The script exports actual mesh/armature objects from the source scene. It does not
create substitute geometry, repair topology, invent textures, or claim that the
model matches any official franchise reference.
"""
import argparse
import os
import sys
import bpy


def parse_args():
    values = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", default="Assets/Art/Models/Omnitrix_Ben10.fbx")
    return parser.parse_args(values)


def main():
    args = parse_args()
    output = os.path.abspath(args.output)
    os.makedirs(os.path.dirname(output), exist_ok=True)

    mesh_objects = [obj for obj in bpy.context.scene.objects
                    if obj.type in {"MESH", "ARMATURE", "EMPTY"} and obj.visible_get()]
    mesh_count = sum(1 for obj in mesh_objects if obj.type == "MESH")
    armature_count = sum(1 for obj in mesh_objects if obj.type == "ARMATURE")

    if mesh_count == 0:
        raise RuntimeError("No visible mesh objects were found in the supplied .blend file.")
    if bpy.context.object and bpy.context.object.mode != "OBJECT":
        bpy.ops.object.mode_set(mode="OBJECT")

    bpy.ops.object.select_all(action="DESELECT")
    for obj in mesh_objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_objects[0]

    bpy.ops.export_scene.fbx(
        filepath=output,
        use_selection=True,
        object_types={"MESH", "ARMATURE", "EMPTY"},
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        use_space_transform=True,
        bake_space_transform=False,
        use_mesh_modifiers=True,
        use_mesh_modifiers_render=True,
        mesh_smooth_type="FACE",
        use_tspace=True,
        use_triangles=False,
        use_custom_props=True,
        add_leaf_bones=False,
        use_armature_deform_only=False,
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=True,
        bake_anim_use_all_actions=True,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=1.0,
        path_mode="COPY",
        embed_textures=True,
        axis_forward="-Z",
        axis_up="Y",
    )

    if not os.path.isfile(output) or os.path.getsize(output) < 4096:
        raise RuntimeError("FBX export failed or generated an unexpectedly small file.")

    print("Omnitrix FBX export complete")
    print("Output:", output)
    print("Meshes:", mesh_count, "| Armatures:", armature_count)
    print("Review the exported FBX in Unity: scale, origin, materials, UVs and rig were not automatically certified.")


if __name__ == "__main__":
    main()
