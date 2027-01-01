"""Render front 3/4 + rear 3/4 verification sheets for v5 car models and new Odaiba landmarks."""

import os
import sys
import math
import bpy
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from car_blueprints import CAR_BLUEPRINTS, get_car_blueprint

ROOT_DIR = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
CAR_BLEND_DIR = os.path.join(ROOT_DIR, "BlenderSource", "blend", "cars")
ENV_BLEND_DIR = os.path.join(ROOT_DIR, "BlenderSource", "blend", "environment")
RENDER_DIR = os.path.join(ROOT_DIR, "BlenderSource", "renders")

SAMPLE_IDS = [
    "nissan_skyline_r34",
    "nissan_gtr_r35",
    "mazda_rx7_fd3s",
    "toyota_supra_jza80",
    "toyota_levin_ae86",
    "subaru_impreza_gc8",
    "subaru_360_k111",
    "ferrari_f40",
    "ferrari_enzo",
    "ferrari_laferrari",
    "alfa_159",
    "bmw_m3_e46",
]


def _setup_studio(rear: bool = False):
    scene = bpy.context.scene
    for engine in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        try:
            scene.render.engine = engine
            break
        except Exception:
            continue
    scene.render.resolution_x = 512
    scene.render.resolution_y = 320
    scene.render.image_settings.file_format = "PNG"
    if hasattr(scene, "eevee") and hasattr(scene.eevee, "taa_render_samples"):
        scene.eevee.taa_render_samples = 14
    try:
        scene.view_settings.view_transform = "AgX"
    except Exception:
        pass
    scene.view_settings.exposure = 0.0

    world = bpy.data.worlds.new("StudioVerify")
    scene.world = world
    bg = next((n for n in world.node_tree.nodes if n.bl_idname == "ShaderNodeBackground"), None)
    if bg:
        bg.inputs["Color"].default_value = (0.055, 0.070, 0.110, 1.0)
        bg.inputs["Strength"].default_value = 0.72

    bpy.ops.mesh.primitive_plane_add(size=40.0, location=(0.0, 0.0, 0.0))
    fl = bpy.context.active_object
    m = bpy.data.materials.new("Fl")
    bsdf = next((n for n in m.node_tree.nodes if n.bl_idname == "ShaderNodeBsdfPrincipled"), None)
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (0.04, 0.048, 0.065, 1.0)
        bsdf.inputs["Roughness"].default_value = 0.25
    fl.data.materials.append(m)

    sign = 1.0 if rear else -1.0
    for lname, loc, col, energy in [
        ("Key", (5.5, sign * 5.8, 5.2), (1.0, 0.97, 0.92), 320.0),
        ("Fill", (-6.0, sign * 3.8, 3.6), (0.60, 0.82, 1.0), 220.0),
        ("Rim", (0.0, -sign * 7.0, 4.8), (0.70, 0.85, 1.0), 160.0),
    ]:
        ld = bpy.data.lights.new(lname, "AREA")
        ld.color = col
        ld.energy = energy
        ld.size = 6.0
        lo = bpy.data.objects.new(lname, ld)
        lo.location = loc
        lo.rotation_euler = (Vector((0, 0, 0.6)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        bpy.context.collection.objects.link(lo)


def _cam(loc, target, lens=46.0):
    cd = bpy.data.cameras.new("Cam")
    cd.lens = lens
    cd.clip_end = 1500.0
    co = bpy.data.objects.new("Cam", cd)
    co.location = loc
    co.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    bpy.context.collection.objects.link(co)
    bpy.context.scene.camera = co


def main():
    os.makedirs(RENDER_DIR, exist_ok=True)
    for cid in SAMPLE_IDS:
        bp = get_car_blueprint(cid)
        dist = max(4.2, bp["length"] * 1.18)
        for tag, sy in (("front", -1.0), ("rear", 1.0)):
            bpy.ops.wm.open_mainfile(filepath=os.path.join(CAR_BLEND_DIR, f"{cid}.blend"))
            _setup_studio(rear=(sy > 0))
            _cam((dist * 0.68, sy * dist * 0.86, max(1.12, bp["height"] * 0.98)), (0.0, -sy * 0.08, bp["height"] * 0.42))
            bpy.context.scene.render.filepath = os.path.join(RENDER_DIR, f"v6_{tag}_{cid}.png")
            bpy.ops.render.render(write_still=True)

    # Render straight-behind chase-camera rear view for ALL 33 cars!
    chase_dir = os.path.join(RENDER_DIR, "v6_chase_rear")
    os.makedirs(chase_dir, exist_ok=True)
    for bp in CAR_BLUEPRINTS:
        cid = bp["id"]
        dist = max(4.6, bp["length"] * 1.16)
        bpy.ops.wm.open_mainfile(filepath=os.path.join(CAR_BLEND_DIR, f"{cid}.blend"))
        _setup_studio(rear=True)
        _cam((0.0, dist * 1.04, max(1.16, bp["height"] * 0.94)), (0.0, 0.0, bp["height"] * 0.46), lens=44.0)
        bpy.context.scene.render.filepath = os.path.join(chase_dir, f"{cid}.png")
        bpy.ops.render.render(write_still=True)

    # Render Odaiba landmarks check
    for name, loc, tgt in [
        ("Tokyo_OdaibaFerrisWheel", (130.0, -175.0, 72.0), (0.0, 0.0, 62.0)),
        ("Tokyo_OdaibaSphereBldg", (130.0, -210.0, 68.0), (0.0, 0.0, 52.0)),
        ("Shuto_OverheadSignGantry2", (14.0, -18.0, 6.2), (0.0, 0.0, 5.2)),
    ]:
        bpy.ops.wm.open_mainfile(filepath=os.path.join(ENV_BLEND_DIR, f"{name}.blend"))
        _setup_studio(rear=False)
        ld = bpy.data.lights.new("Sun", "SUN")
        ld.energy = 2.6
        lo = bpy.data.objects.new("Sun", ld)
        lo.rotation_euler = (math.radians(52), 0.0, math.radians(38))
        bpy.context.collection.objects.link(lo)
        _cam(loc, tgt, lens=35.0)
        bpy.context.scene.render.filepath = os.path.join(RENDER_DIR, f"v5_env_{name}.png")
        bpy.ops.render.render(write_still=True)

    print("[WGMT-V5-VERIFY] DONE")


if __name__ == "__main__":
    main()
