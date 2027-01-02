"""
Saves what is open in Blender as the FBX the game loads. After changing saber_dark.blend by hand:

    blender -b Art/Blender/saber_dark.blend -P Art/Blender/export.py
"""
import os
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))


def export(kind):
    folder = os.path.join(HERE, "..", "..", "Assets", "Resources", "SaberDuel")
    os.makedirs(folder, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in bpy.data.objects:
        o.select_set(o.type in ("MESH", "ARMATURE"))
    bpy.ops.export_scene.fbx(
        filepath=os.path.normpath(os.path.join(folder, kind + ".fbx")), use_selection=True, object_types={"MESH", "ARMATURE"},
        axis_forward="-Z", axis_up="Y", apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=False,
        use_mesh_modifiers=True, mesh_smooth_type="OFF", colors_type="SRGB", prioritize_active_color=True, use_tspace=False,
        add_leaf_bones=False, bake_anim=False, path_mode="STRIP")


if __name__ == "__main__":
    export(os.path.splitext(os.path.basename(bpy.data.filepath))[0].replace("saber_", "").title())
