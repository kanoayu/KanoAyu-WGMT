"""Render studio 3/4 thumbnails for all 33 cars + composite contact sheets + env sheet."""

import math
import os
import sys
from typing import List, Tuple

import bpy
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from car_blueprints import CAR_BLUEPRINTS

ROOT_DIR = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
CAR_BLEND_DIR = os.path.join(ROOT_DIR, "BlenderSource", "blend", "cars")
ENV_BLEND_DIR = os.path.join(ROOT_DIR, "BlenderSource", "blend", "environment")
THUMB_DIR = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Resources", "CarThumbnails")
RENDER_DIR = os.path.join(ROOT_DIR, "BlenderSource", "renders")


def _configure_render(res_x: int = 512, res_y: int = 320, samples: int = 16) -> None:
    scene = bpy.context.scene
    for engine in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        try:
            scene.render.engine = engine
            break
        except Exception:
            continue
    scene.render.resolution_x = res_x
    scene.render.resolution_y = res_y
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    if hasattr(scene, "eevee") and hasattr(scene.eevee, "taa_render_samples"):
        scene.eevee.taa_render_samples = samples
    try:
        scene.view_settings.view_transform = "AgX"
    except Exception:
        pass
    scene.view_settings.exposure = -0.05


def _setup_studio_world() -> None:
    scene = bpy.context.scene
    world = bpy.data.worlds.get("StudioWorld")
    if world is None:
        world = bpy.data.worlds.new("StudioWorld")
    scene.world = world
    world.use_nodes = True
    bg = next((n for n in world.node_tree.nodes if n.bl_idname == "ShaderNodeBackground"), None)
    if bg is not None:
        bg.inputs["Color"].default_value = (0.052, 0.068, 0.105, 1.0)
        bg.inputs["Strength"].default_value = 0.58

    # Reflective dark asphalt studio floor
    bpy.ops.mesh.primitive_plane_add(size=40.0, location=(0.0, 0.0, 0.0))
    floor = bpy.context.active_object
    mat = bpy.data.materials.new("StudioFloor")
    mat.use_nodes = True
    bsdf = next((n for n in mat.node_tree.nodes if n.bl_idname == "ShaderNodeBsdfPrincipled"), None)
    if bsdf is not None:
        bsdf.inputs["Base Color"].default_value = (0.035, 0.042, 0.058, 1.0)
        bsdf.inputs["Metallic"].default_value = 0.35
        bsdf.inputs["Roughness"].default_value = 0.24
    floor.data.materials.append(mat)

    # 3-point neon midnight studio lighting (balanced to preserve rich paint hue)
    lights = [
        ("KeyLight", (5.5, -5.8, 5.2), (1.0, 0.96, 0.90), 290.0, 6.5),
        ("FillCyan", (-6.0, -3.5, 3.4), (0.42, 0.76, 1.0), 205.0, 6.5),
        ("FrontFasciaFill", (0.0, -7.2, 2.0), (0.95, 0.97, 1.0), 175.0, 5.5),
        ("RimBlue", (0.0, 7.2, 5.2), (0.48, 0.76, 1.0), 135.0, 3.5),
    ]
    for lname, loc, col, energy, size in lights:
        ldata = bpy.data.lights.new(name=lname, type="AREA")
        ldata.color = col
        ldata.energy = energy
        ldata.size = size
        lobj = bpy.data.objects.new(name=lname, object_data=ldata)
        lobj.location = loc
        direction = Vector((0.0, 0.0, 0.65)) - Vector(loc)
        lobj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
        bpy.context.collection.objects.link(lobj)


def _add_camera(loc: Tuple[float, float, float], target: Tuple[float, float, float], lens: float = 45.0) -> None:
    cdata = bpy.data.cameras.new("RenderCam")
    cdata.lens = lens
    cdata.clip_end = 1500.0
    cobj = bpy.data.objects.new("RenderCam", cdata)
    cobj.location = loc
    direction = Vector(target) - Vector(loc)
    cobj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    bpy.context.collection.objects.link(cobj)
    bpy.context.scene.camera = cobj


def _render_car_thumbnails() -> None:
    os.makedirs(THUMB_DIR, exist_ok=True)
    for idx, bp in enumerate(CAR_BLUEPRINTS, start=1):
        blend_path = os.path.join(CAR_BLEND_DIR, f"{bp['id']}.blend")
        out_png = os.path.join(THUMB_DIR, f"{bp['id']}.png")
        bpy.ops.wm.open_mainfile(filepath=blend_path)
        _configure_render(512, 320, samples=20)
        _setup_studio_world()

        # Frame tightly according to real vehicle length (handles Subaru 360 to Ferrari F80!)
        dist = max(4.2, bp["length"] * 1.18)
        _add_camera(
            (dist * 0.72, -dist * 0.84, max(1.15, bp["height"] * 1.05)),
            (0.0, 0.08, bp["height"] * 0.42),
            lens=48.0,
        )
        bpy.context.scene.render.filepath = out_png
        bpy.ops.render.render(write_still=True)
        print(f"[WGMT-RENDER] ({idx}/{len(CAR_BLUEPRINTS)}) {bp['id']}")


def _render_env_previews() -> List[Tuple[str, str]]:
    os.makedirs(RENDER_DIR, exist_ok=True)
    env_items = [
        ("Shuto_OverheadSignGantry", (14.0, -18.0, 6.2), (0.0, 0.0, 5.2)),
        ("Shuto_StreetLamp_Double", (7.5, -10.5, 6.2), (0.0, 0.0, 5.2)),
        ("Shuto_TollBooth", (18.0, -24.0, 9.0), (0.0, 0.0, 3.8)),
        ("Shuto_TunnelPortal", (16.0, -22.0, 7.2), (0.0, 0.0, 4.2)),
        ("Tokyo_RedTower", (210.0, -260.0, 125.0), (0.0, 0.0, 105.0)),
        ("Tokyo_SuspensionBridge", (155.0, -185.0, 62.0), (0.0, 0.0, 32.0)),
        ("Skyscraper_ShiodomeTower", (155.0, -195.0, 95.0), (0.0, 0.0, 74.0)),
        ("Skyscraper_RoppongiHex", (195.0, -245.0, 118.0), (0.0, 0.0, 88.0)),
        ("Tokyo_BayGantryCrane", (44.0, -56.0, 26.0), (-6.0, 0.0, 18.0)),
    ]
    out_paths = []
    for name, cam_loc, target in env_items:
        blend_path = os.path.join(ENV_BLEND_DIR, f"{name}.blend")
        out_png = os.path.join(RENDER_DIR, f"env_{name}.png")
        bpy.ops.wm.open_mainfile(filepath=blend_path)
        _configure_render(440, 280, samples=10)
        scene = bpy.context.scene
        world = bpy.data.worlds.new("NightWorld")
        scene.world = world
        world.use_nodes = True
        bg = next((n for n in world.node_tree.nodes if n.bl_idname == "ShaderNodeBackground"), None)
        if bg is not None:
            bg.inputs["Color"].default_value = (0.025, 0.036, 0.068, 1.0)
            bg.inputs["Strength"].default_value = 0.7
        ldata = bpy.data.lights.new("EnvKey", type="SUN")
        ldata.energy = 2.4
        ldata.color = (0.85, 0.90, 1.0)
        lobj = bpy.data.objects.new("EnvKey", ldata)
        lobj.rotation_euler = (math.radians(52), 0.0, math.radians(38))
        bpy.context.collection.objects.link(lobj)
        _add_camera(cam_loc, target, lens=35.0)
        scene.render.filepath = out_png
        bpy.ops.render.render(write_still=True)
        out_paths.append((name, out_png))
    print(f"[WGMT-RENDER] Env previews done: {len(out_paths)}")
    return out_paths


def main() -> None:
    _render_car_thumbnails()
    _render_env_previews()
    print("[WGMT-RENDER] ALL COMPLETE")


if __name__ == "__main__":
    main()
