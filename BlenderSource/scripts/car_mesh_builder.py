"""High-realism procedural Blender 5.3 vehicle generator for KanoAyu WGMT.

Upgrades over v1 slab mesh:
- Two-phase build:
  1. Compound-curved BodyShell (16-vertex cross-section x 28+ stations, wrapped 3D bumpers,
     physically recessed greenhouse glass) with Blender 5.3 crease_edge + SUBSURF(level=1) applied.
  2. Precision beveled BodyDetails joined onto Body: 3D flared wheel-arch eyebrow lips,
     recessed multi-element headlights/taillights with clear lens covers, honeycomb grilles,
     planar UV-mapped JDM license plates, rear diffuser fins, rolled exhaust tips, door seams,
     3D door handles, windshield wipers, sculpted mirrors, airfoil wings.
- Multi-piece profiled tires (rounded shoulders + cylindrical tread UV), concave deep-dish rims,
  lug nuts, cross-drilled rotor UV discs, sculpted calipers.

Blender axes: Forward = -Y, Rear = +Y, Up = +Z, Tire bottom = Z=0.0.
Export FBX: axis_forward='-Z', axis_up='Y'.
"""

import math
import os
import sys
from typing import Dict, Any, List, Tuple

import bpy
import bmesh
from mathutils import Vector, Matrix

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from car_blueprints import CAR_BLUEPRINTS

ROOT_DIR = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
BLEND_OUT_DIR = os.path.join(ROOT_DIR, "BlenderSource", "blend", "cars")
FBX_OUT_DIR = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Models", "Cars")
TEX_DIR = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Resources", "Textures")


def _ensure_dir(path: str) -> None:
    os.makedirs(path, exist_ok=True)


def _clear_scene() -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)


def _get_principled(mat: bpy.types.Material):
    if mat.node_tree is None:
        mat.use_nodes = True
    bsdf = next(
        (n for n in mat.node_tree.nodes if n.bl_idname == "ShaderNodeBsdfPrincipled"),
        None,
    )
    if bsdf is None:
        bsdf = mat.node_tree.nodes.new("ShaderNodeBsdfPrincipled")
    out_node = next(
        (n for n in mat.node_tree.nodes if n.bl_idname == "ShaderNodeOutputMaterial"),
        None,
    )
    if out_node is None:
        out_node = mat.node_tree.nodes.new("ShaderNodeOutputMaterial")
    if not bsdf.outputs["BSDF"].links:
        mat.node_tree.links.new(bsdf.outputs["BSDF"], out_node.inputs["Surface"])
    return bsdf


def _link_tex(mat: bpy.types.Material, bsdf, tex_filename: str, input_name: str = "Base Color") -> None:
    path = os.path.join(TEX_DIR, tex_filename)
    if not os.path.exists(path):
        return
    img = bpy.data.images.load(path, check_existing=True)
    node = mat.node_tree.nodes.new("ShaderNodeTexImage")
    node.image = img
    if input_name in bsdf.inputs:
        mat.node_tree.links.new(node.outputs["Color"], bsdf.inputs[input_name])


def _make_mat(
    name: str,
    color: Tuple[float, float, float, float],
    metallic: float = 0.0,
    roughness: float = 0.4,
    coat: float = 0.0,
    coat_rough: float = 0.06,
    alpha: float = 1.0,
    emission: Tuple[float, float, float, float] = (0.0, 0.0, 0.0, 1.0),
    emission_strength: float = 0.0,
    tex_file: str = "",
) -> bpy.types.Material:
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name=name)
    bsdf = _get_principled(mat)
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if "Coat Weight" in bsdf.inputs:
        bsdf.inputs["Coat Weight"].default_value = coat
    if "Coat Roughness" in bsdf.inputs:
        bsdf.inputs["Coat Roughness"].default_value = coat_rough
    if "Alpha" in bsdf.inputs:
        bsdf.inputs["Alpha"].default_value = alpha
    if alpha < 0.999 and hasattr(mat, "surface_render_method"):
        mat.surface_render_method = "BLENDED"
    if "Emission Color" in bsdf.inputs:
        bsdf.inputs["Emission Color"].default_value = emission
    if "Emission Strength" in bsdf.inputs:
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    if tex_file:
        _link_tex(mat, bsdf, tex_file)
    return mat


def _build_materials(bp: Dict[str, Any]) -> Dict[str, bpy.types.Material]:
    return {
        "primary": _make_mat(
            "Mat_BodyPrimary", bp["primary"],
            metallic=bp.get("metallic", 0.58), roughness=bp.get("roughness", 0.16),
            coat=1.0, coat_rough=0.04,
        ),
        "hood_primary": _make_mat(
            "Mat_HoodPrimary", bp["primary"],
            metallic=bp.get("metallic", 0.58), roughness=bp.get("roughness", 0.16),
            coat=1.0, coat_rough=0.04,
        ),
        "secondary": _make_mat(
            "Mat_BodySecondary", bp["secondary"],
            metallic=0.45 if bp.get("two_tone") in ("gtr_stripes", "dtm_stripe") else 0.18,
            roughness=0.20 if bp.get("two_tone") in ("gtr_stripes", "dtm_stripe") else 0.34,
            coat=0.9 if bp.get("two_tone") in ("gtr_stripes", "dtm_stripe", "carbon_roof", "black_canopy") else 0.35,
            coat_rough=0.08,
        ),
        "trim": _make_mat("Mat_BlackTrim", (0.04, 0.044, 0.052, 1.0), metallic=0.14, roughness=0.46, coat=0.2),
        "grille": _make_mat("Mat_GrilleMesh", (0.10, 0.11, 0.13, 1.0), metallic=0.65, roughness=0.42, tex_file="Grille_Honeycomb_Albedo.png"),
        "chrome": _make_mat("Mat_Chrome", (0.90, 0.92, 0.95, 1.0), metallic=0.99, roughness=0.06, coat=0.6),
        "glass": _make_mat("Mat_Glass", (0.032, 0.056, 0.095, 1.0), metallic=0.35, roughness=0.04, coat=1.0, coat_rough=0.01, alpha=0.52),
        "interior": _make_mat("Mat_Interior", (0.048, 0.052, 0.062, 1.0), metallic=0.04, roughness=0.78),
        "engine_bay": _make_mat("Mat_EngineBay", (0.58, 0.60, 0.64, 1.0), metallic=0.72, roughness=0.34, tex_file="Engine_Bay_Mechanical_Albedo.png"),
        "lens": _make_mat("Mat_HeadlightLens", (0.86, 0.92, 1.0, 1.0), metallic=0.2, roughness=0.04, coat=1.0, coat_rough=0.01, alpha=0.38),
        "headlight": _make_mat("Mat_HeadlightGlow", (0.96, 0.98, 1.0, 1.0), roughness=0.08, emission=(0.94, 0.97, 1.0, 1.0), emission_strength=14.0),
        "taillight": _make_mat("Mat_TaillightGlow", (0.80, 0.04, 0.05, 1.0), roughness=0.12, emission=(1.0, 0.08, 0.05, 1.0), emission_strength=6.5),
        "brakelight": _make_mat("Mat_BrakelightGlow", (1.0, 0.08, 0.05, 1.0), roughness=0.12, emission=(1.0, 0.12, 0.04, 1.0), emission_strength=8.5),
        "turn": _make_mat("Mat_TurnSignal", (0.96, 0.50, 0.05, 1.0), roughness=0.18, emission=(1.0, 0.52, 0.06, 1.0), emission_strength=3.0),
        "plate": _make_mat("Mat_LicensePlate", (0.92, 0.94, 0.92, 1.0), metallic=0.15, roughness=0.30, coat=0.5, tex_file="License_Plate_JDM.png"),
        "tire": _make_mat("Mat_TireRubber", (0.045, 0.046, 0.052, 1.0), metallic=0.0, roughness=0.76, tex_file="Tire_Rubber_Albedo.png"),
        "rim": _make_mat("Mat_WheelRim", bp.get("rim", (0.80, 0.82, 0.86, 1.0)), metallic=0.92, roughness=0.18, coat=0.55),
        "disc": _make_mat("Mat_BrakeDisc", (0.62, 0.65, 0.70, 1.0), metallic=0.94, roughness=0.28, tex_file="Brake_Rotor_Albedo.png"),
        "caliper": _make_mat("Mat_BrakeCaliper", bp.get("caliper", (0.82, 0.10, 0.10, 1.0)), metallic=0.52, roughness=0.24, coat=0.75),
        "valvecover": _make_mat("Mat_EngineValveCover", (0.72, 0.08, 0.09, 1.0), metallic=0.35, roughness=0.42, coat=0.25),
    }


def _uv_layer(bm: bmesh.types.BMesh):
    return bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")


def _assign(bm: bmesh.types.BMesh, faces: List[bmesh.types.BMFace], mat_idx: int, smooth: bool = True) -> None:
    for f in faces:
        if f.is_valid:
            f.material_index = mat_idx
            f.smooth = smooth


def _add_box(
    bm: bmesh.types.BMesh,
    center: Tuple[float, float, float],
    size: Tuple[float, float, float],
    mat_idx: int,
    rot_xyz: Tuple[float, float, float] = (0.0, 0.0, 0.0),
    bevel: float = 0.0,
    segments: int = 2,
    box_uv: bool = False,
) -> List[bmesh.types.BMFace]:
    mat = Matrix.Translation(center)
    mat = mat @ Matrix.Rotation(rot_xyz[2], 4, "Z")
    mat = mat @ Matrix.Rotation(rot_xyz[1], 4, "Y")
    mat = mat @ Matrix.Rotation(rot_xyz[0], 4, "X")
    mat = mat @ Matrix.Diagonal((size[0], size[1], size[2], 1.0))
    ret = bmesh.ops.create_cube(bm, size=1.0, matrix=mat)
    verts = ret["verts"]
    edges = list({e for v in verts for e in v.link_edges})
    faces = list({f for v in verts for f in v.link_faces})
    _assign(bm, faces, mat_idx)
    if bevel > 0.0:
        b_ret = bmesh.ops.bevel(bm, geom=edges, offset=bevel, segments=segments, affect="EDGES", clamp_overlap=True)
        b_verts = b_ret.get("verts", [])
        faces = list({f for v in b_verts for f in v.link_faces if f.is_valid} | {f for f in b_ret.get("faces", []) if f.is_valid})
        _assign(bm, faces, mat_idx)
    if box_uv:
        uv = _uv_layer(bm)
        for f in faces:
            if not f.is_valid:
                continue
            n = f.normal
            for loop in f.loops:
                co = loop.vert.co
                if abs(n.y) >= abs(n.x) and abs(n.y) >= abs(n.z):
                    loop[uv].uv = (co.x * 2.5, co.z * 2.5)
                elif abs(n.x) >= abs(n.z):
                    loop[uv].uv = (co.y * 2.5, co.z * 2.5)
                else:
                    loop[uv].uv = (co.x * 2.5, co.y * 2.5)
    return faces


def _add_plate_quad(
    bm: bmesh.types.BMesh,
    center: Tuple[float, float, float],
    width: float,
    height: float,
    mat_idx: int,
    facing: str = "rear",
) -> None:
    """Create closed thin 3D JDM license plate box with un-mirrored [0..1] UVs."""
    uv = _uv_layer(bm)
    hw, hh, hd = width * 0.5, height * 0.5, 0.009
    cx, cy, cz = center

    f_bl = bm.verts.new((cx - hw, cy - hd, cz - hh))
    f_br = bm.verts.new((cx + hw, cy - hd, cz - hh))
    f_tr = bm.verts.new((cx + hw, cy - hd, cz + hh))
    f_tl = bm.verts.new((cx - hw, cy - hd, cz + hh))

    b_bl = bm.verts.new((cx - hw, cy + hd, cz - hh))
    b_br = bm.verts.new((cx + hw, cy + hd, cz - hh))
    b_tr = bm.verts.new((cx + hw, cy + hd, cz + hh))
    b_tl = bm.verts.new((cx - hw, cy + hd, cz + hh))

    # Front (-Y) face: viewed from front (-Y looking +Y), left is -X (u=0), right is +X (u=1)
    f_front = bm.faces.new((f_bl, f_br, f_tr, f_tl))
    f_front.material_index = mat_idx
    f_front.smooth = False
    for loop, uv_co in zip(f_front.loops, [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]):
        loop[uv].uv = uv_co

    # Rear (+Y) face: viewed from rear (+Y looking -Y), left is +X (u=0), right is -X (u=1)
    f_rear = bm.faces.new((b_br, b_bl, b_tl, b_tr))
    f_rear.material_index = mat_idx
    f_rear.smooth = False
    for loop, uv_co in zip(f_rear.loops, [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]):
        loop[uv].uv = uv_co

    for q in [
        (b_bl, f_bl, f_tl, b_tl),
        (f_br, b_br, b_tr, f_tr),
        (f_tl, f_tr, b_tr, b_tl),
        (b_bl, b_br, f_br, f_bl),
    ]:
        fs = bm.faces.new(q)
        fs.material_index = mat_idx
        fs.smooth = False


def _ray_front(shell: bpy.types.Object, x: float, z: float, fallback_y: float) -> Tuple[float, float]:
    """Cast rays along +Y across a 3x3 patch onto body front; returns (min hit_y, yaw)."""
    best_y = None
    best_nrm = None
    for dx in (-0.12, 0.0, 0.12):
        for dz in (-0.07, 0.0, 0.07):
            origin = Vector((x + dx, fallback_y - 1.5, z + dz))
            ok, loc, nrm, _ = shell.ray_cast(origin, Vector((0.0, 1.0, 0.0)))
            if ok and (best_y is None or loc.y < best_y):
                best_y = loc.y
                best_nrm = nrm
    if best_y is None or best_nrm is None:
        return fallback_y, 0.0
    yaw = math.atan2(best_nrm.x, max(0.30, -best_nrm.y)) * 0.55
    return best_y, max(-0.34, min(0.34, yaw))


def _ray_rear(shell: bpy.types.Object, x: float, z: float, fallback_y: float) -> Tuple[float, float]:
    """Cast rays along -Y across a 3x3 patch onto body rear; returns (max hit_y, yaw)."""
    best_y = None
    best_nrm = None
    for dx in (-0.12, 0.0, 0.12):
        for dz in (-0.07, 0.0, 0.07):
            origin = Vector((x + dx, fallback_y + 1.5, z + dz))
            ok, loc, nrm, _ = shell.ray_cast(origin, Vector((0.0, -1.0, 0.0)))
            if ok and (best_y is None or loc.y > best_y):
                best_y = loc.y
                best_nrm = nrm
    if best_y is None or best_nrm is None:
        return fallback_y, 0.0
    yaw = -math.atan2(best_nrm.x, max(0.30, best_nrm.y)) * 0.55
    return best_y, max(-0.34, min(0.34, yaw))


def _ray_side(shell: bpy.types.Object, sx: float, y: float, z: float, fallback_x: float) -> float:
    """Cast ray inward along -sx onto body side flank to keep vents flush."""
    origin = Vector((sx * (abs(fallback_x) + 1.0), y, z))
    ok, loc, _, _ = shell.ray_cast(origin, Vector((-sx, 0.0, 0.0)))
    return loc.x if ok else fallback_x


def _ray_top(shell: bpy.types.Object, x: float, y: float, fallback_z: float) -> Tuple[float, float]:
    """Cast ray along -Z onto body top surface; returns (hit_z, pitch)."""
    origin = Vector((x, y, fallback_z + 1.2))
    direction = Vector((0.0, 0.0, -1.0))
    ok, loc, nrm, _ = shell.ray_cast(origin, direction)
    if not ok:
        return fallback_z, 0.0
    pitch = math.atan2(-nrm.y, max(0.25, nrm.z)) * 0.85
    return loc.z, max(-0.65, min(0.65, pitch))


def _add_arch_strip(
    bm: bmesh.types.BMesh,
    sx: float,
    x_outer: float,
    ay: float,
    wr: float,
    gc: float,
    thick_x: float,
    mat_idx: int,
) -> None:
    """Create a single continuous smooth wheel-arch eyebrow molding with zero segment gaps."""
    lip_r_in = wr * 1.035
    lip_r_out = wr * 1.095
    x_in = x_outer - sx * thick_x
    n_seg = 20
    rings = []

    for k in range(n_seg + 1):
        ang = math.radians(-6.0 + (k / n_seg) * 192.0)
        ca, sa = math.cos(ang), math.sin(ang)
        y_in = ay + ca * lip_r_in
        z_in = max(gc + 0.02, wr + sa * lip_r_in)
        y_out = ay + ca * lip_r_out
        z_out = max(gc + 0.02, wr + sa * lip_r_out)

        v0 = bm.verts.new((x_in, y_in, z_in))
        v1 = bm.verts.new((x_outer, y_in, z_in))
        v2 = bm.verts.new((x_outer, y_out, z_out))
        v3 = bm.verts.new((x_in, y_out, z_out))
        rings.append((v0, v1, v2, v3))

    for k in range(n_seg):
        r0, r1 = rings[k], rings[k + 1]
        for j in range(4):
            jn = (j + 1) % 4
            f = bm.faces.new((r0[j], r0[jn], r1[jn], r1[j]))
            f.material_index = mat_idx
            f.smooth = True

    f_start = bm.faces.new(rings[0][::-1])
    f_start.material_index = mat_idx
    f_start.smooth = False
    f_end = bm.faces.new(rings[-1])
    f_end.material_index = mat_idx
    f_end.smooth = False


def _add_cyl(
    bm: bmesh.types.BMesh,
    center: Tuple[float, float, float],
    r1: float,
    r2: float,
    depth: float,
    mat_idx: int,
    segments: int = 20,
    axis: str = "Y",
    cap_ends: bool = True,
) -> List[bmesh.types.BMFace]:
    if axis == "X":
        rot = Matrix.Rotation(math.pi * 0.5, 4, "Y")
    elif axis == "Y":
        rot = Matrix.Rotation(math.pi * 0.5, 4, "X")
    else:
        rot = Matrix.Identity(4)
    mat = Matrix.Translation(center) @ rot
    ret = bmesh.ops.create_cone(
        bm, cap_ends=cap_ends, cap_tris=False, segments=segments,
        radius1=r1, radius2=r2, depth=depth, matrix=mat,
    )
    faces = list({f for v in ret["verts"] for f in v.link_faces})
    _assign(bm, faces, mat_idx)
    return faces


def _sample_stations(bp: Dict[str, Any], y_front: float, y_rear: float) -> List[Dict[str, float]]:
    half_w = bp["width"] * 0.5
    gc = bp["ground_clearance"]
    belt = bp["belt_height"]
    roof = bp["roof_height"]
    nose = bp["nose_height"]
    tail = bp["tail_height"]
    wb = bp["wheelbase"]
    f_axle = y_front + bp["front_overhang"]
    r_axle = f_axle + wb
    wr = bp["wheel_radius"]
    flare = bp.get("fender_flare", 0.045)
    sil = bp["silhouette"]
    cab_f = bp["cabin_front"]
    cab_rf = bp["cabin_roof_front"]
    cab_rr = bp["cabin_roof_rear"]
    cab_r = bp["cabin_rear"]

    arch = bp.get("body_arch", "curvy_gt_90s")
    is_exotic = arch in ("mid_wedge_f40", "mid_hyper_canopy") or sil in ("f40_wedge", "f50_barchetta", "f1_nose_hyper", "laferrari_hyper", "bb_tribute_coupe", "f80_visor_hyper")
    is_notch = arch == "notchback_3box"
    is_wagon = arch == "wagon_2box"
    is_wedge80 = arch in ("hatch_wedge_80s", "origami_planar")
    is_ladybug = arch == "micro_ladybug"
    is_open = bool(bp.get("open_top", False))

    raw_ys = [
        y_front,
        y_front + 0.04,
        y_front + 0.12,
        y_front + 0.24,
        y_front + 0.42,
        f_axle - wr * 1.18,
        f_axle - wr * 0.72,
        f_axle - wr * 0.28,
        f_axle,
        f_axle + wr * 0.28,
        f_axle + wr * 0.72,
        f_axle + wr * 1.18,
        cab_f - 0.05,
        cab_f + 0.02,
        cab_f * 0.5 + cab_rf * 0.5,
        cab_rf,
        cab_rf + (cab_rr - cab_rf) * 0.30,
        cab_rf + (cab_rr - cab_rf) * 0.65,
        cab_rr,
        (cab_rr + cab_r) * 0.5,
        cab_r - 0.02,
        cab_r + 0.05,
        r_axle - wr * 1.18,
        r_axle - wr * 0.72,
        r_axle - wr * 0.28,
        r_axle,
        r_axle + wr * 0.28,
        r_axle + wr * 0.72,
        r_axle + wr * 1.18,
        y_rear - 0.36,
        y_rear - 0.16,
        y_rear - 0.05,
        y_rear,
    ]
    ys = sorted(set(round(max(y_front, min(y_rear, v)), 4) for v in raw_ys))

    stations: List[Dict[str, float]] = []
    for y in ys:
        w = half_w
        if y < f_axle - wr * 0.7:
            tn = (y - y_front) / max(0.05, (f_axle - wr * 0.7) - y_front)
            tip_scale = 0.76 if sil in ("f1_nose_hyper", "laferrari_hyper", "micro_beetle") else 0.85
            w *= tip_scale + (1.0 - tip_scale) * math.sin(min(1.0, max(0.0, tn)) * math.pi * 0.5) ** 0.72
        elif y > r_axle + wr * 0.7:
            tr = (y_rear - y) / max(0.05, y_rear - (r_axle + wr * 0.7))
            tip_scale = 0.80 if sil == "micro_beetle" else 0.89
            w *= tip_scale + (1.0 - tip_scale) * math.sin(min(1.0, max(0.0, tr)) * math.pi * 0.5) ** 0.70

        # Fender flares & sculpted coke-bottle waist
        d_fa = abs(y - f_axle) / (wr * 1.48)
        d_ra = abs(y - r_axle) / (wr * 1.48)
        arch_bulge = 0.0
        if d_fa < 1.0:
            arch_bulge = max(arch_bulge, flare * (0.5 + 0.5 * math.cos(d_fa * math.pi)))
        if d_ra < 1.0:
            arch_bulge = max(arch_bulge, flare * 1.45 * (0.5 + 0.5 * math.cos(d_ra * math.pi)))

        door_sc = 0.0
        if f_axle + wr * 1.05 < y < r_axle - wr * 1.05:
            tm = (y - (f_axle + wr * 1.05)) / max(0.1, (r_axle - wr * 1.05) - (f_axle + wr * 1.05))
            door_sc = (0.085 if is_exotic else 0.036) * math.sin(tm * math.pi)
            w -= door_sc

        # v3: real wheel-arch recess -- narrow the flanks at both axles so
        # wheels sit in a cutout, not under an add-on molding.
        arch_rec = 0.0
        if d_fa < 1.0:
            arch_rec = max(arch_rec, 0.030 * (0.5 + 0.5 * math.cos(d_fa * math.pi)))
        if d_ra < 1.0:
            arch_rec = max(arch_rec, 0.034 * (0.5 + 0.5 * math.cos(d_ra * math.pi)))
        w -= arch_rec
        arch_bulge = max(0.0, arch_bulge - arch_rec * 0.35)

        # v3: blueprint nose_shape taper (pointed/wedge/blunt) ahead of axle.
        nose_shape = bp.get("nose_shape", "rounded")
        if y < f_axle - wr * 0.7 and nose_shape != "rounded":
            tn = max(0.0, min(1.0, (f_axle - wr * 0.7 - y) / max(0.05, f_axle - wr * 0.7 - y_front)))
            taper = {"pointed": 0.16, "wedge": 0.11, "blunt": 0.05}.get(nose_shape, 0.0)
            w *= 1.0 - taper * (1.0 - math.sin(tn * math.pi * 0.5)) ** 0.8
        if y > r_axle + wr * 0.7 and bp.get("tail_shape", "") == "decklid":
            w *= 1.0 - 0.04 * ((y - (r_axle + wr * 0.7)) / max(0.05, y_rear - (r_axle + wr * 0.7)))

        # Wheel arch cutout height
        arch_cut = 0.0
        if abs(y - f_axle) < wr * 1.12:
            ang = abs(y - f_axle) / (wr * 1.12)
            arch_cut = max(arch_cut, math.sqrt(max(0.0, 1.0 - ang * ang)) * (wr * 1.62))
        if abs(y - r_axle) < wr * 1.12:
            ang = abs(y - r_axle) / (wr * 1.12)
            arch_cut = max(arch_cut, math.sqrt(max(0.0, 1.0 - ang * ang)) * (wr * 1.62))

        z_bot = gc
        z_sill = gc + 0.015
        if y < y_front + 0.18:
            tn_bot = 1.0 - (y - y_front) / 0.18
            z_bot += 0.055 * tn_bot
            z_sill += 0.085 * tn_bot
        elif y > r_axle + wr * 0.72:
            # v6: Realistic rear departure angle kick-up so the bottom ~45% of rear tires
            # is clearly visible from the chase camera (no hovercraft / drooping skirt!).
            tr_bot = min(1.0, (y - (r_axle + wr * 0.72)) / max(0.08, y_rear - (r_axle + wr * 0.72)))
            tr_s = tr_bot ** 0.85
            if is_exotic:
                z_bot_target = max(gc + 0.16, wr * 0.90)
                z_sill_target = max(gc + 0.22, wr * 1.05)
            elif is_ladybug or sil == "kei_fastback":
                z_bot_target = max(gc + 0.10, wr * 0.86)
                z_sill_target = max(gc + 0.14, wr * 0.96)
            else:
                z_bot_target = max(gc + 0.14, wr * 0.82)
                z_sill_target = max(gc + 0.19, wr * 0.96)
            z_bot = gc + (z_bot_target - gc) * tr_s
            z_sill = (gc + 0.015) + (z_sill_target - (gc + 0.015)) * tr_s

        if y < cab_f:
            t = (y - y_front) / max(0.05, cab_f - y_front)
            if is_notch or is_wagon:
                # v6: Sporty sloped bonnet instead of vertical wall nose (t**0.36)
                z_belt = nose + (belt - nose) * (t ** bp.get("hood_rise", 0.62))
            elif is_wedge80:
                z_belt = nose + (belt - nose) * (t ** 0.85)
            elif is_ladybug:
                z_belt = nose + (belt - nose) * (t ** 0.65)
            elif is_exotic:
                z_belt = nose + (belt - nose) * (t ** 0.92)
            else:
                z_belt = nose + (belt - nose) * (t ** 0.58)
        elif y <= cab_r:
            t = (y - cab_f) / max(0.05, cab_r - cab_f)
            if is_notch or is_wagon:
                z_belt = belt + (tail - belt) * t
            else:
                z_belt = belt + (tail - belt) * (t ** bp.get("deck_fall", 1.05))
        else:
            t = (y - cab_r) / max(0.05, y_rear - cab_r)
            # 3-box notchbacks keep a flat horizontal trunk deck right to the rear fascia!
            z_belt = tail - (0.012 * t if is_notch else 0.028 * t)

        # Keep front nose tall & crisp on notchback/wedge cars (no jellybean pillow drop!)
        if y < y_front + 0.08:
            drop_t = (1.0 - (y - y_front) / 0.08) ** 1.4
            if is_notch or is_wagon or is_wedge80:
                z_belt -= 0.025 * drop_t
            else:
                z_belt -= 0.055 * drop_t
        if y > y_rear - 0.08 and not is_notch:
            z_belt -= 0.026 * ((y - (y_rear - 0.08)) / 0.08) ** 1.3

        # Muscular front & rear fender haunch swells
        fender_peak = 0.0
        if abs(y - f_axle) < wr * 1.32 and (is_exotic or arch in ("curvy_gt_90s", "open_roadster")):
            pk = 0.5 + 0.5 * math.cos(abs(y - f_axle) / (wr * 1.32) * math.pi)
            z_belt += (0.068 if is_exotic else 0.036) * pk
            fender_peak = (0.048 if is_exotic else 0.028) * pk
        if abs(y - r_axle) < wr * 1.38 and (is_exotic or arch in ("curvy_gt_90s", "open_roadster")):
            z_belt += (0.058 if is_exotic else 0.038) * (0.5 + 0.5 * math.cos(abs(y - r_axle) / (wr * 1.38) * math.pi))

        cab_w_ratio = 0.60 if is_exotic else (0.82 if is_ladybug else (0.76 if is_wagon else (0.73 if is_notch else 0.70)))

        in_window = 0.0
        if y < cab_f:
            z_top = z_belt + (0.024 if (is_notch or is_wedge80) else 0.018)
            top_w = (w + arch_bulge) * 0.90
        elif y < cab_rf:
            tc = (y - cab_f) / max(0.05, cab_rf - cab_f)
            tc_s = math.sin(tc * math.pi * 0.5) if is_ladybug else (tc ** (0.85 if is_notch else (1.15 if is_exotic else 1.0)))
            eff_roof = (bp["belt_height"] + (roof - bp["belt_height"]) * 0.72) if is_ladybug else roof
            z_top = z_belt + (eff_roof - z_belt) * tc_s
            top_w = (w * 0.90) * (1.0 - tc) + (w * cab_w_ratio) * tc
            in_window = 1.0 if not is_open else 0.5
        elif y <= cab_rr:
            tc = (y - cab_rf) / max(0.05, cab_rr - cab_rf)
            crown = math.sin(tc * math.pi) * (0.050 if is_ladybug else (0.018 if is_wedge80 else 0.026))
            eff_roof = (bp["belt_height"] + (roof - bp["belt_height"]) * 0.72) if is_ladybug else roof
            z_top = (belt + 0.03) if (is_open and y > cab_rf + 0.14) else (eff_roof + crown)
            if is_wagon:
                z_top -= 0.036 * tc * tc
            top_w = w * cab_w_ratio
            in_window = 1.0 if not is_open else 0.0
        elif y <= cab_r:
            tc = (y - cab_rr) / max(0.05, cab_r - cab_rr)
            if is_ladybug:
                tc_s = 1.0 - math.sin(tc * math.pi * 0.5)
            elif is_notch:
                # Crisp steep sedan rear window dropping cleanly onto flat trunk deck
                tc_s = (1.0 - tc) ** 0.92
            elif is_exotic:
                tc_s = (1.0 - tc) ** 0.72
            else:
                tc_s = 1.0 - tc
            eff_roof = (bp["belt_height"] + (roof - bp["belt_height"]) * 0.72) if is_ladybug else roof
            deck_ref = belt + 0.03 if is_open else eff_roof
            z_top = z_belt + (deck_ref - z_belt) * tc_s
            top_w = (w * cab_w_ratio) * (1.0 - tc) + (w * 0.87) * tc
            in_window = 0.8 if (not is_open and not is_exotic) else 0.0
        else:
            z_top = z_belt + 0.012
            top_w = w * 0.89

        hood_crown = 0.018 * math.sin(min(1.0, (y - y_front) / max(0.1, cab_f - y_front)) * math.pi) if (y < cab_f and not is_exotic and not is_wedge80) else 0.0

        z_bump_top = max(z_sill + 0.05, min(z_belt - 0.10, (tail - 0.22 if y > r_axle else nose - 0.10)))
        stations.append({
            "y": y,
            "w_low": w + arch_bulge * 0.62,
            "w_rocker": w + arch_bulge * 0.88,
            "w_mid": w + arch_bulge,
            "w_shoulder": w * 0.96 + arch_bulge * 0.76,
            "w_belt": w * 0.92 + arch_bulge * 0.48,
            "w_top": top_w,
            "z_bot": z_bot,
            "z_sill": max(z_bot + 0.015, z_sill),
            "z_arch": max(z_bot, min(z_belt - 0.14, arch_cut)),
            "z_bump_top": z_bump_top,
            "z_mid": max(z_bot + 0.14, min(z_belt - 0.07, max(arch_cut + 0.025, z_belt * 0.54 + z_bot * 0.46))),
            "z_belt": z_belt,
            "z_top": max(z_belt + 0.010, z_top),
            "hood_crown": hood_crown,
            "fender_peak": fender_peak,
            "in_window": in_window,
            "door_sc": door_sc,
        })
    return stations


def _build_subsurf_body(bp: Dict[str, Any], mats_list: List[bpy.types.Material], mat_idx: Dict[str, int], y_front: float, y_rear: float) -> bpy.types.Object:
    """Build compound-curved 16-vertex cross-section BodyShell with edge creases & Catmull-Clark SUBSURF."""
    bm = bmesh.new()
    crease_layer = bm.edges.layers.float.get("crease_edge") or bm.edges.layers.float.new("crease_edge")
    stations = _sample_stations(bp, y_front, y_rear)
    arch = bp.get("body_arch", "curvy_gt_90s")
    two_tone = bp.get("two_tone", "")
    is_open = bool(bp.get("open_top", False))
    is_origami = arch == "origami_planar"
    sharp_wedge = is_origami or arch in ("hatch_wedge_80s", "mid_wedge_f40") or bp["silhouette"] in ("dtm_box_sedan", "f80_visor_hyper")
    is_notch = arch == "notchback_3box"
    is_wagon = arch == "wagon_2box"
    is_ladybug = arch == "micro_ladybug"
    sil = bp["silhouette"]
    is_exotic = arch in ("mid_wedge_f40", "mid_hyper_canopy") or sil in ("f40_wedge", "f50_barchetta", "f1_nose_hyper", "laferrari_hyper", "bb_tribute_coupe", "f80_visor_hyper")
    black_canopy = two_tone in ("black_canopy", "carbon_roof")

    rings: List[List[bmesh.types.BMVert]] = []
    # v6 18-vertex contoured cross-section (sleek 6% pillars, wide 88% glass, 3D bumper shelf!)
    for st in stations:
        y = st["y"]
        z_bot = st["z_bot"]
        z_sill = st["z_sill"]
        z_arch = max(st["z_arch"], z_sill) if y > bp["cabin_rear"] else st["z_arch"]
        z_mid = st["z_mid"]
        z_bump_top = st["z_bump_top"]
        z_belt = st["z_belt"]
        z_top = st["z_top"]
        fp = st.get("fender_peak", 0.0)
        z_ctop = z_top + st["hood_crown"] - (fp * 0.85 if y < bp["cabin_front"] else 0.0)
        if is_open and y > bp["cabin_roof_front"] + 0.05 and y < bp["cabin_roof_rear"] - 0.05:
            z_ctop = bp["belt_height"] - 0.28
            z_top = bp["belt_height"] - 0.04

        glass_inset = 0.010 * st["in_window"]
        w_glass = max(0.30, st["w_top"] - glass_inset)
        w_roof_paint = max(0.32, st["w_top"] - 0.006)
        in_roof = bp["cabin_roof_front"] - 0.02 <= y <= bp["cabin_roof_rear"] + 0.02 and not is_open
        crown_w = w_roof_paint if in_roof else w_glass

        z_crown_side = z_top + (z_ctop - z_top) * 0.56
        z_lower_edge = max(z_sill, z_arch)
        z_shelf = max(z_lower_edge + 0.04, min(z_belt - 0.08, z_bump_top))
        z_upper_mid = z_shelf * 0.42 + z_belt * 0.58

        pts = [
            Vector((0.0, y, z_bot)),
            Vector((-st["w_low"] * 0.92, y, z_lower_edge)),
            Vector((-st["w_rocker"] * 0.98, y, min(z_shelf - 0.01, max(z_lower_edge + 0.02, z_mid * 0.55 + z_lower_edge * 0.45)))),
            Vector((-st["w_mid"], y, z_shelf)),
            Vector((-st["w_shoulder"], y, z_upper_mid)),
            Vector((-st["w_belt"], y, z_belt)),
            Vector((-w_glass, y, z_top)),
            Vector((-crown_w * 0.88, y, z_crown_side)),
            Vector((-crown_w * 0.44, y, z_ctop - 0.004)),
            Vector((0.0, y, z_ctop)),
            Vector((crown_w * 0.44, y, z_ctop - 0.004)),
            Vector((crown_w * 0.88, y, z_crown_side)),
            Vector((w_glass, y, z_top)),
            Vector((st["w_belt"], y, z_belt)),
            Vector((st["w_shoulder"], y, z_upper_mid)),
            Vector((st["w_mid"], y, z_shelf)),
            Vector((st["w_rocker"] * 0.98, y, min(z_shelf - 0.01, max(z_lower_edge + 0.02, z_mid * 0.55 + z_lower_edge * 0.45)))),
            Vector((st["w_low"] * 0.92, y, z_lower_edge)),
        ]
        rings.append([bm.verts.new(p) for p in pts])

    # Apply gentle plan-view nose/tail corner sweep & crisp 3D protruding bumper shelf step
    for i, st in enumerate(stations):
        y = st["y"]
        w_ref = max(0.35, st["w_mid"])
        z_shelf_ref = st["z_bump_top"]
        for j, v in enumerate(rings[i]):
            x_norm = min(1.0, abs(v.co.x) / w_ref)
            if y < y_front + 0.40:
                tn = max(0.0, 1.0 - (y - y_front) / 0.40)
                sweep_amt = 0.045 if (is_notch or is_wagon or is_origami) else (0.140 if is_exotic else (0.115 if is_ladybug else 0.090))
                dy_sweep = sweep_amt * tn * (x_norm ** 1.85)
                b_amt = 0.025 if is_origami else (0.042 if (is_notch or is_wagon) else (0.022 if is_ladybug else 0.036))
                dy_bump = -b_amt * (tn ** 1.05) if j in (0, 1, 2, 3, 15, 16, 17) else 0.0
                v.co.y += dy_sweep + dy_bump
            elif y > y_rear - 0.36:
                tr = max(0.0, 1.0 - (y_rear - y) / 0.36)
                sweep_r = 0.035 if (is_notch or is_origami) else (0.098 if is_exotic else (0.095 if is_ladybug else 0.068))
                dy_sweep = -sweep_r * tr * (x_norm ** 1.85)
                b_amt_r = 0.048 if (is_notch or is_wagon or two_tone == "panda_lower") else (0.024 if is_ladybug else 0.042)
                dy_bump = b_amt_r * (tr ** 1.05) if (j in (0, 1, 2, 3, 15, 16, 17) and v.co.z <= z_shelf_ref + 0.02) else 0.0
                v.co.y += dy_sweep + dy_bump

    n_ring = len(rings[0])
    pillar_mat = mat_idx["secondary"] if black_canopy else mat_idx["primary"]
    roof_mat = mat_idx["secondary"] if (black_canopy or two_tone == "ladybug_roof") else mat_idx["primary"]

    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        y_mid = (stations[i]["y"] + stations[i + 1]["y"]) * 0.5
        for j in range(n_ring):
            jn = (j + 1) % n_ring
            try:
                f = bm.faces.new((r0[j], r0[jn], r1[jn], r1[j]))
            except ValueError:
                continue
            f.smooth = not is_origami

            is_under = j in (0, 17)
            is_lower_flank = j in (1, 2, 15, 16)
            is_side_win = j in (5, 12)
            is_pillar_rail = j in (6, 11)
            is_center_glass = j in (7, 8, 9, 10)
            is_top_any = j in (6, 7, 8, 9, 10, 11)

            c_pillar_cut = 0.14 if is_wagon else 0.20
            if is_under:
                f.material_index = mat_idx["trim"]
            elif two_tone in ("panda_lower", "boxer_lower") and is_lower_flank:
                f.material_index = mat_idx["secondary"]
            elif two_tone == "panda_lower" and (y_mid > y_rear - 0.30 or y_mid < y_front + 0.30) and j in (0, 1, 2, 3, 14, 15, 16, 17):
                f.material_index = mat_idx["secondary"]
            elif is_side_win and bp["cabin_front"] + 0.08 <= y_mid <= bp["cabin_rear"] - c_pillar_cut and not is_open:
                f.material_index = mat_idx["glass"]
            elif is_center_glass and bp["cabin_front"] + 0.04 <= y_mid <= bp["cabin_roof_front"] + 0.02:
                # Wide 88% windshield framed by crisp body-colored A-pillars (j=6, 11)!
                f.material_index = mat_idx["glass"]
            elif is_pillar_rail and bp["cabin_front"] + 0.04 <= y_mid <= bp["cabin_rear"] - 0.04:
                f.material_index = mat_idx["interior"] if is_open and bp["cabin_roof_front"] <= y_mid <= bp["cabin_roof_rear"] else pillar_mat
            elif is_center_glass and bp["cabin_roof_rear"] - 0.02 <= y_mid <= bp["cabin_rear"] - 0.04:
                if is_open:
                    f.material_index = mat_idx["interior"]
                else:
                    # Wide 88% rear window / mid-engine glass!
                    f.material_index = mat_idx["glass"]
            elif is_top_any and bp["cabin_roof_front"] <= y_mid <= bp["cabin_roof_rear"]:
                f.material_index = mat_idx["interior"] if is_open else roof_mat
            elif two_tone == "ladybug_roof" and bp["cabin_roof_front"] - 0.04 <= y_mid <= bp["cabin_roof_rear"] + 0.06 and is_top_any:
                f.material_index = mat_idx["secondary"]
            elif is_center_glass and y_front + 0.08 <= y_mid <= bp["cabin_front"] - 0.04:
                # Dedicated Mat_HoodPrimary slot for custom carbon/vented hoods!
                f.material_index = mat_idx["hood_primary"]
            else:
                f.material_index = mat_idx["primary"]

    # Crisp front nose & rear bumper caps (NO balloon z-pinch!)
    f_cap = bm.faces.new(rings[0][::-1])
    f_cap.material_index = mat_idx["secondary"] if two_tone == "panda_lower" else (mat_idx["trim"] if bp.get("satin_bumpers") else mat_idx["primary"])
    f_cap.smooth = not is_origami
    f_ext = bmesh.ops.extrude_face_region(bm, geom=[f_cap])
    f_verts = [g for g in f_ext["geom"] if isinstance(g, bmesh.types.BMVert)]
    for v in f_verts:
        v.co.y -= 0.016 if (is_notch or is_origami) else 0.024
        v.co.x *= 0.96 if (is_notch or is_origami) else 0.93
    _assign(bm, [g for g in f_ext["geom"] if isinstance(g, bmesh.types.BMFace)], f_cap.material_index)

    r_cap = bm.faces.new(rings[-1])
    r_cap.material_index = mat_idx["secondary"] if two_tone == "panda_lower" else (mat_idx["trim"] if bp.get("satin_bumpers") else mat_idx["primary"])
    r_cap.smooth = not is_origami
    r_ext = bmesh.ops.extrude_face_region(bm, geom=[r_cap])
    r_verts = [g for g in r_ext["geom"] if isinstance(g, bmesh.types.BMVert)]
    for v in r_verts:
        v.co.y += 0.015 if (is_notch or is_origami) else 0.022
        v.co.x *= 0.965 if (is_notch or is_origami) else 0.94
    _assign(bm, [g for g in r_ext["geom"] if isinstance(g, bmesh.types.BMFace)], r_cap.material_index)

    # Selective longitudinal creases including crisp horizontal bumper shelf edge (j=3, 15)!
    lon_edge_j = {}
    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        for j in range(n_ring):
            e_l = bm.edges.get((r0[j], r1[j]))
            if e_l is not None:
                lon_edge_j[e_l] = j

    for e in bm.edges:
        v0, v1 = e.verts
        ym = (v0.co.y + v1.co.y) * 0.5

        if e in lon_edge_j:
            j = lon_edge_j[e]
            if j in (2, 16):
                e[crease_layer] = 0.72
            elif j in (3, 15):
                # Crisp bumper shelf step
                e[crease_layer] = 0.84 if (ym > y_rear - 0.36 or ym < y_front + 0.40) else 0.42
            elif j in (5, 13):
                e[crease_layer] = 0.86 if (is_notch or is_wagon or sharp_wedge) else (0.38 if is_ladybug else 0.64)
            elif j in (6, 12):
                e[crease_layer] = 0.74 if (is_notch or is_wagon or sharp_wedge) else (0.28 if is_ladybug else 0.52)
            elif j in (4, 14) and (is_notch or is_wagon or sharp_wedge):
                e[crease_layer] = 0.62 if (is_notch or sharp_wedge) else 0.36
            else:
                e[crease_layer] = 0.0

        if is_notch and v0.co.z > bp["ground_clearance"] + 0.25 and (abs(ym - bp["cabin_rear"]) < 0.06 or abs(ym - (y_front + 0.05)) < 0.06):
            e[crease_layer] = max(e[crease_layer], 0.86)

        if any(f.material_index == mat_idx["glass"] for f in e.link_faces) and any(f.material_index != mat_idx["glass"] for f in e.link_faces):
            e[crease_layer] = max(e[crease_layer], 0.92)

        if two_tone in ("panda_lower", "boxer_lower") and any(f.material_index == mat_idx["secondary"] for f in e.link_faces) and any(f.material_index == mat_idx["primary"] for f in e.link_faces):
            e[crease_layer] = max(e[crease_layer], 0.94)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(f"{bp['id']}_Shell_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    for m in mats_list:
        mesh.materials.append(m)

    obj = bpy.data.objects.new("Body", mesh)
    bpy.context.collection.objects.link(obj)
    if is_origami:
        # DeLorean DMC-12 stays razor-flat brushed stainless wedge with crisp edge bevels!
        bev = obj.modifiers.new("Bevel", "BEVEL")
        bev.width = 0.012
        bev.segments = 1
        bev.angle_limit = math.radians(32.0)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier="Bevel")
    else:
        sub = obj.modifiers.new("Subsurf", "SUBSURF")
        sub.levels = 2
        sub.render_levels = 2
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier="Subsurf")
    return obj


def _build_details_bmesh(
    bp: Dict[str, Any],
    body_shell: bpy.types.Object,
    mat_idx: Dict[str, int],
    y_front: float,
    y_rear: float,
) -> bmesh.types.BMesh:
    bm = bmesh.new()
    hw = bp["width"] * 0.5
    gc = bp["ground_clearance"]
    f_axle = y_front + bp["front_overhang"]
    r_axle = f_axle + bp["wheelbase"]
    wr = bp["wheel_radius"]
    ww = bp["wheel_width"]
    flare = bp.get("fender_flare", 0.045)

    # 1. Continuous smooth 3D wheel-arch eyebrow molding + deep dark inner wheelhouse drums
    arch_mat = mat_idx["primary"] if bp.get("two_tone") != "panda_lower" else mat_idx["secondary"]
    is_micro = bp.get("id") == "subaru_360_k111"
    for ay in (f_axle, r_axle):
        for sx in (-1.0, 1.0):
            drum_w = ww + 0.14
            drum_x = sx * (hw - drum_w * 0.5 + 0.01)
            _add_cyl(bm, (drum_x, ay, wr), wr * 1.04, wr * 1.04, drum_w, mat_idx["trim"], segments=22, axis="X", cap_ends=False)
            _add_cyl(bm, (sx * (hw - ww - 0.11), ay, wr), wr * 1.04, wr * 1.04, 0.055, mat_idx["trim"], segments=22, axis="X")
            arch_thick = 0.030 if is_micro else (0.048 + flare * 0.42)
            _add_arch_strip(bm, sx, sx * (hw + flare * 0.46), ay, wr, gc, arch_thick, arch_mat)

    # 2. Raised 3D B-Pillars & Open-Top Cockpit (seats, roll hoops, windshield arch, steering wheel)
    if bp.get("open_top"):
        seat_y = (bp["cabin_roof_front"] + bp["cabin_roof_rear"]) * 0.45
        for sx in (-1.0, 1.0):
            # Sport bucket seat cushion, backrest & headrest
            _add_box(bm, (sx * hw * 0.36, seat_y, bp["belt_height"] - 0.12), (0.34, 0.38, 0.10), mat_idx["interior"], bevel=0.02)
            _add_box(bm, (sx * hw * 0.36, seat_y + 0.18, bp["belt_height"] + 0.05), (0.32, 0.10, 0.36), mat_idx["interior"], rot_xyz=(-0.18, 0.0, 0.0), bevel=0.02)
            _add_box(bm, (sx * hw * 0.36, seat_y + 0.22, bp["belt_height"] + 0.27), (0.20, 0.09, 0.14), mat_idx["interior"], bevel=0.025)
            # Twin roll hoops behind seats
            _add_cyl(bm, (sx * hw * 0.36, bp["cabin_roof_rear"] - 0.04, bp["belt_height"] + 0.14), 0.14, 0.14, 0.04, mat_idx["chrome"], segments=14, axis="Y")
        # Steering wheel & dashboard cowl
        _add_box(bm, (0.0, bp["cabin_front"] + 0.26, bp["belt_height"] - 0.02), (bp["width"] * 0.70, 0.30, 0.12), mat_idx["interior"], bevel=0.02)
        _add_cyl(bm, (-hw * 0.36, bp["cabin_front"] + 0.44, bp["belt_height"] + 0.06), 0.14, 0.14, 0.026, mat_idx["trim"], segments=14, axis="Y")
        # Windshield top frame arch snapped flush to windshield top edge
        wz_top, _ = _ray_top(body_shell, 0.0, bp["cabin_roof_front"], bp["belt_height"] + 0.35)
        _add_box(bm, (0.0, bp["cabin_roof_front"] + 0.02, wz_top + 0.01), (bp["width"] * 0.62, 0.045, 0.028), mat_idx["trim"], bevel=0.006)
    else:
        eff_roof = (bp["belt_height"] + (bp["roof_height"] - bp["belt_height"]) * 0.72) if bp.get("body_arch") == "micro_ladybug" else bp["roof_height"]
        for sx in (-1.0, 1.0):
            p_h = max(0.20, eff_roof - bp["belt_height"])
            b_y = (bp["cabin_roof_front"] + bp["cabin_roof_rear"]) * 0.46
            top_x = sx * (hw * 0.68)
            bot_x = sx * (hw * 0.86)
            mid_x = (top_x + bot_x) * 0.5
            roll_tilt = -sx * math.atan2(abs(bot_x - top_x), p_h)
            bpx = _ray_side(body_shell, sx, b_y, bp["belt_height"] + p_h * 0.46, mid_x)
            _add_box(bm, (bpx + sx * 0.002, b_y, bp["belt_height"] + p_h * 0.46), (0.028, 0.078, p_h * 0.84), mat_idx["trim"], rot_xyz=(0.0, roll_tilt, 0.0), bevel=0.006)
            _add_box(bm, (sx * (hw * 0.88), b_y, bp["belt_height"] + 0.015), (0.032, (bp["cabin_rear"] - bp["cabin_front"]) * 0.78, 0.022), mat_idx["trim"], bevel=0.006)

    # v3: gullwing upper-door glass band only (removed floating roof/C-pillar/header sticks)
    if not bp.get("open_top") and bp.get("gullwing"):
        for sx in (-1.0, 1.0):
            gx = _ray_side(body_shell, sx, bp["cabin_roof_front"] + 0.08, bp["belt_height"] + 0.09, sx * hw)
            _add_box(bm, (gx + sx * 0.004, bp["cabin_roof_front"] + 0.08, bp["belt_height"] + 0.10), (0.020, 0.20, 0.19), mat_idx["glass"], rot_xyz=(0.12, 0.0, 0.0), bevel=0.008)
            _add_box(bm, (gx + sx * 0.004, bp["cabin_roof_front"] + 0.30, bp["belt_height"] + 0.10), (0.020, 0.20, 0.19), mat_idx["glass"], rot_xyz=(0.12, 0.0, 0.0), bevel=0.008)

    # v3: door shutlines tucked safely inside mid-flank (never poke below curved rocker sill!)
    dsy = bp.get("door_shutline_y")
    if dsy is not None:
        z_sh_lo = gc + 0.22
        z_sh_hi = bp["belt_height"] - 0.05
        sh_h = max(0.20, z_sh_hi - z_sh_lo)
        z_sh_mid = (z_sh_lo + z_sh_hi) * 0.5
        for sx in (-1.0, 1.0):
            for y_sh in (dsy + 0.08, dsy + 0.85):
                hx = _ray_side(body_shell, sx, y_sh, z_sh_mid, sx * hw)
                _add_box(bm, (hx - sx * 0.004, y_sh, z_sh_mid), (0.010, 0.010, sh_h), mat_idx["trim"], bevel=0.002)
        # Door handle near the rear edge of the front door (one per flank).
        for sx in (-1.0, 1.0):
            hy = dsy + 0.76
            hx = _ray_side(body_shell, sx, hy, bp["belt_height"] - 0.10, sx * hw)
            _add_box(bm, (hx + sx * 0.002, hy, bp["belt_height"] - 0.10), (0.020, 0.145, 0.028), mat_idx["trim"], bevel=0.006)
            _add_box(bm, (hx + sx * 0.006, hy, bp["belt_height"] - 0.10), (0.016, 0.120, 0.018), mat_idx["primary"], bevel=0.005)
    else:
        for sx in (-1.0, 1.0):
            hx = _ray_side(body_shell, sx, 0.18, bp["belt_height"] - 0.11, sx * hw)
            _add_box(bm, (hx + sx * 0.004, 0.18, bp["belt_height"] - 0.11), (0.022, 0.145, 0.028), mat_idx["trim"], bevel=0.006)
            _add_box(bm, (hx + sx * 0.008, 0.18, bp["belt_height"] - 0.11), (0.018, 0.120, 0.018), mat_idx["primary"], bevel=0.005)
            _add_box(bm, (sx * (hw + 0.012), (f_axle + r_axle) * 0.5, gc + 0.032), (0.065, (r_axle - f_axle) - wr * 2.1, 0.048), mat_idx["trim"], bevel=0.010)

    # (Removed floating straight hood/trunk shutline sticks that projected past curved surfaces.)

    # v3: windshield wipers conforming to windshield pitch.
    wy_base = bp["cabin_front"] + 0.06
    wz, wpitch = _ray_top(body_shell, 0.0, wy_base, bp["belt_height"] + 0.15)
    for ox in (-0.28, 0.18):
        _add_box(bm, (ox, wy_base, wz + 0.012), (0.42, 0.022, 0.016), mat_idx["trim"], rot_xyz=(wpitch, 0.0, 0.14), bevel=0.004)

    # v3: roof antenna: one short upright blade on the roof centerline.
    if bp.get("has_antenna") and not bp.get("open_top"):
        ay = bp["cabin_roof_rear"] - 0.12
        az, _ = _ray_top(body_shell, 0.0, ay, bp["roof_height"] + 0.05)
        # Vertical, unpitched blade; base sunk into the roof so no gap shows.
        _add_box(bm, (0.0, ay, az + 0.018), (0.014, 0.075, 0.05), mat_idx["trim"], bevel=0.003)

    # Sculpted aerodynamic side mirrors with reflective chrome glass
    my = bp["cabin_front"] + 0.24
    mz = bp["belt_height"] + 0.075
    m_mat = mat_idx["secondary"] if bp.get("two_tone") in ("black_canopy", "carbon_roof") else mat_idx["primary"]
    for sx in (-1.0, 1.0):
        _add_box(bm, (sx * (hw + 0.04), my, mz - 0.032), (0.09, 0.055, 0.032), mat_idx["trim"], bevel=0.008)
        _add_box(bm, (sx * (hw + 0.11), my + 0.02, mz), (0.145, 0.105, 0.088), m_mat, bevel=0.022)
        _add_box(bm, (sx * (hw + 0.11), my + 0.068, mz), (0.115, 0.014, 0.065), mat_idx["chrome"], bevel=0.004)

    # Full 3D interior cabin + seats + mid-engine bay visible through tinted semi-transparent glass!
    _add_interior_cabin(bm, bp, mat_idx, y_rear)

    # 3. Recessed Multi-Element Front Fascia, Honeycomb Grille & JDM Plate
    _add_front_details(bm, bp, body_shell, mat_idx, y_front)

    # 4. Rear Fascia: Diffuser Fins, Recessed Multi-Element Taillights, JDM Plate, Rolled Exhaust Tips
    _add_rear_details(bm, bp, body_shell, mat_idx, y_front, y_rear)

    # 5. Hood Scoops, Vents, Louvers, Race Liveries & Airfoil Rear Wing
    _add_aero_and_livery(bm, bp, body_shell, mat_idx, y_front, y_rear)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def _add_parody_badge(
    bm: bmesh.types.BMesh,
    bp: Dict[str, Any],
    pos: Tuple[float, float, float],
    mat_idx: Dict[str, int],
    is_rear: bool = False,
) -> None:
    """Small 3D parody manufacturer emblem badge on nose or trunk lid."""
    cx, cy, cz = pos
    cid = bp.get("id", "")
    out_dir = 1.0 if is_rear else -1.0
    by = cy + out_dir * 0.016

    if cid.startswith("ferrari"):
        _add_box(bm, (cx, by, cz), (0.056, 0.018, 0.066), mat_idx["turn"], bevel=0.008)
        _add_box(bm, (cx, by + out_dir * 0.008, cz), (0.036, 0.010, 0.044), mat_idx["trim"], bevel=0.004)
        return

    if cid.startswith("bmw"):
        _add_cyl(bm, (cx, by, cz), 0.038, 0.038, 0.016, mat_idx["chrome"], segments=16, axis="Y")
        _add_cyl(bm, (cx, by + out_dir * 0.006, cz), 0.028, 0.028, 0.012, mat_idx["secondary"], segments=12, axis="Y")
        return

    if cid.startswith("alfa"):
        _add_cyl(bm, (cx, by, cz), 0.038, 0.038, 0.016, mat_idx["chrome"], segments=16, axis="Y")
        _add_cyl(bm, (cx, by + out_dir * 0.006, cz), 0.026, 0.026, 0.012, mat_idx["brakelight"], segments=12, axis="Y")
        return

    # Generic sleek chrome oval / winged parody badge (Pleiades, Nissei, Matsukaze, Toyokaze, Chrono, Russel)
    _add_box(bm, (cx, by, cz), (0.095, 0.016, 0.044), mat_idx["chrome"], bevel=0.014)
    _add_box(bm, (cx, by + out_dir * 0.006, cz), (0.068, 0.010, 0.024), mat_idx["trim"], bevel=0.008)


def _add_interior_cabin(
    bm: bmesh.types.BMesh,
    bp: Dict[str, Any],
    mat_idx: Dict[str, int],
    y_rear: float,
) -> None:
    """Full 3D dark interior cabin tub + twin bucket seats + dash + steering wheel + mid-engine bay."""
    hw = bp["width"] * 0.5
    belt = bp["belt_height"]
    cab_f = bp["cabin_front"]
    cab_r = bp["cabin_rear"]
    cab_mid = (bp["cabin_roof_front"] + bp["cabin_roof_rear"]) * 0.52
    tub_len = max(1.0, (cab_r - cab_f) * 0.88)

    # Dark floor tub + low rear bulkhead wall (keeps interior enclosed without poking through sloping decks!)
    _add_box(bm, (0.0, cab_mid, belt - 0.34), (hw * 1.40, tub_len * 0.90, 0.08), mat_idx["interior"], bevel=0.015)
    if bp.get("id") != "subaru_360_k111":
        _add_box(bm, (0.0, cab_r - 0.22, belt - 0.20), (hw * 1.28, 0.07, 0.28), mat_idx["interior"], bevel=0.015)

    # Dashboard cowl + center console + instrument binnacle
    _add_box(bm, (0.0, cab_f + 0.32, belt - 0.06), (hw * 1.42, 0.36, 0.22), mat_idx["interior"], bevel=0.03)
    _add_box(bm, (0.0, cab_mid, belt - 0.18), (0.20, tub_len * 0.65, 0.22), mat_idx["interior"], bevel=0.02)
    _add_box(bm, (hw * 0.34, cab_f + 0.36, belt + 0.06), (0.32, 0.22, 0.10), mat_idx["trim"], bevel=0.02)

    # Steering wheel on RHD Japanese expressway driver side (+X looking toward -Y)
    _add_cyl(bm, (hw * 0.34, cab_f + 0.52, belt + 0.03), 0.145, 0.145, 0.026, mat_idx["trim"], segments=16, axis="Y")

    # Twin sport bucket seats + side bolsters + headrests (clearly visible from rear/3/4!)
    seat_y = cab_mid + 0.08
    for sx in (-1.0, 1.0):
        _add_box(bm, (sx * hw * 0.36, seat_y, belt - 0.22), (0.38, 0.40, 0.10), mat_idx["interior"], bevel=0.02)
        _add_box(bm, (sx * hw * 0.36, seat_y + 0.16, belt - 0.02), (0.36, 0.10, 0.40), mat_idx["interior"], rot_xyz=(-0.22, 0.0, 0.0), bevel=0.022)
        _add_box(bm, (sx * hw * 0.36, seat_y + 0.22, belt + 0.21), (0.20, 0.085, 0.16), mat_idx["interior"], bevel=0.028)

    # Visible 3D V8/V12 mid-engine bay plenum beneath rear deck glass on Ferraris!
    if bp.get("id", "").startswith("ferrari") or bp.get("body_arch") in ("mid_wedge_f40", "mid_hyper_canopy"):
        ey = (bp["cabin_roof_rear"] + y_rear) * 0.48
        ez = bp["tail_height"] - 0.06
        e_faces = _add_box(bm, (0.0, ey, ez), (hw * 0.92, 0.88, 0.16), mat_idx["engine_bay"], bevel=0.02, box_uv=True)
        uv = _uv_layer(bm)
        for f in e_faces:
            if not f.is_valid:
                continue
            for loop in f.loops:
                co = loop.vert.co
                loop[uv].uv = ((co.x / max(0.2, hw * 0.92)) + 0.5, ((co.y - ey) / 0.88) + 0.5)
        # Sculpted aluminum intake plenum & non-emissive matte crimson Ferrari valve covers + cross braces
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * 0.18, ey, ez + 0.10), (0.14, 0.64, 0.055), mat_idx["valvecover"], bevel=0.014)
        _add_box(bm, (0.0, ey, ez + 0.12), (0.16, 0.72, 0.07), mat_idx["chrome"], bevel=0.015)
        for dy in (-0.22, 0.0, 0.22):
            _add_box(bm, (0.0, ey + dy, ez + 0.16), (hw * 0.84, 0.028, 0.022), mat_idx["chrome"], bevel=0.006)


def _add_ring_taillight(
    bm: bmesh.types.BMesh,
    pos: Tuple[float, float, float],
    outer_diam: float,
    mat_idx: Dict[str, int],
    yaw: float = 0.0,
) -> None:
    """Hollow glowing concentric ring taillight (Skyline/GT-R/Ferrari/Supra/FD3S style)."""
    cx, cy, cz = pos
    r_out = outer_diam * 0.5
    r_ring_in = r_out * 0.56
    r_ring_out = r_out * 0.92

    # Dark gunmetal recessed bucket housing
    _add_cyl(bm, (cx, cy - 0.008, cz), r_out * 1.12, r_out * 1.12, 0.044, mat_idx["trim"], segments=20, axis="Y")
    # Recessed dark inner disc + warm amber/clear reverse center core
    _add_cyl(bm, (cx, cy + 0.012, cz), r_ring_in * 0.98, r_ring_in * 0.98, 0.022, mat_idx["trim"], segments=16, axis="Y")
    _add_cyl(bm, (cx, cy + 0.020, cz), r_ring_in * 0.52, r_ring_in * 0.52, 0.016, mat_idx["turn"], segments=14, axis="Y")

    # True glowing hollow red annular ring (18 segments)
    n_seg = 18
    rot = Matrix.Rotation(yaw, 4, "Z")
    y_ring = cy + 0.024
    v_in = []
    v_out = []
    for k in range(n_seg):
        a = (k / n_seg) * math.pi * 2.0
        ca, sa = math.cos(a), math.sin(a)
        p_in = rot @ Vector((ca * r_ring_in, 0.0, sa * r_ring_in)) + Vector((cx, y_ring, cz))
        p_out = rot @ Vector((ca * r_ring_out, 0.0, sa * r_ring_out)) + Vector((cx, y_ring, cz))
        v_in.append(bm.verts.new(p_in))
        v_out.append(bm.verts.new(p_out))
    for k in range(n_seg):
        kn = (k + 1) % n_seg
        f = bm.faces.new((v_in[k], v_out[k], v_out[kn], v_in[kn]))
        f.material_index = mat_idx["brakelight"]
        f.smooth = True


def _add_recessed_lamp(
    bm: bmesh.types.BMesh,
    pos: Tuple[float, float, float],
    size: Tuple[float, float, float],
    mat_idx: Dict[str, int],
    lamp_key: str,
    round_lamp: bool = False,
    is_rear: bool = False,
    yaw: float = 0.0,
) -> None:
    """Create dark housing bucket inward + chrome reflector + glowing core outward + clear lens."""
    cx, cy, cz = pos
    sx, sy, sz = size
    out_dir = 1.0 if is_rear else -1.0

    if round_lamp:
        r = sx * 0.5
        _add_cyl(bm, (cx, cy - out_dir * 0.010, cz), r * 1.12, r * 1.12, sy, mat_idx["trim"], segments=18, axis="Y")
        _add_cyl(bm, (cx, cy, cz), r * 0.94, r * 0.94, sy * 0.65, mat_idx["chrome"], segments=18, axis="Y")
        _add_cyl(bm, (cx, cy + out_dir * 0.012, cz), r * 0.82, r * 0.82, 0.028, mat_idx[lamp_key], segments=18, axis="Y")
        return

    rot = (0.0, 0.0, yaw)
    _add_box(bm, (cx, cy - out_dir * 0.008, cz), (sx + 0.022, sy, sz + 0.020), mat_idx["trim"], rot_xyz=rot, bevel=0.008)
    _add_box(bm, (cx, cy + out_dir * 0.016, cz), (sx * 0.88, sy * 0.65, sz * 0.78), mat_idx[lamp_key], rot_xyz=rot, bevel=0.006)
    _add_box(bm, (cx, cy + out_dir * 0.028, cz), (sx + 0.006, 0.010, sz + 0.008), mat_idx["lens"], rot_xyz=rot, bevel=0.004)


def _seg_lamp(bm, pos, size, mat_idx, yaw=0.0, is_rear=False, signature="segmented") -> None:
    """v3 segmented lamp: housing + projector + indicator + DRL strip."""
    cx, cy, cz = pos
    sx, sy, sz = size
    out = 1.0 if is_rear else -1.0
    glow = "brakelight" if is_rear else "headlight"
    _add_box(bm, (cx, cy - out * 0.010, cz), (sx + 0.018, sy, sz + 0.016), mat_idx["trim"], rot_xyz=(0.0, 0.0, yaw), bevel=0.008)
    _add_box(bm, (cx, cy + out * 0.012, cz), (sx * 0.72, sy * 0.62, sz * 0.72), mat_idx["chrome"], rot_xyz=(0.0, 0.0, yaw), bevel=0.006)
    _add_box(bm, (cx, cy + out * 0.024, cz), (sx * 0.50, 0.016, sz * 0.52), mat_idx[glow], rot_xyz=(0.0, 0.0, yaw), bevel=0.005)
    _add_box(bm, (cx + sx * 0.34, cy + out * 0.020, cz - sz * 0.22), (sx * 0.18, 0.016, sz * 0.30), mat_idx["turn"], rot_xyz=(0.0, 0.0, yaw), bevel=0.004)
    _add_box(bm, (cx, cy + out * 0.030, cz + sz * 0.38), (sx * 0.90, 0.010, 0.016), mat_idx["headlight"] if not is_rear else mat_idx["brakelight"], rot_xyz=(0.0, 0.0, yaw), bevel=0.003)


def _add_front_details(
    bm: bmesh.types.BMesh,
    bp: Dict[str, Any],
    shell: bpy.types.Object,
    mat_idx: Dict[str, int],
    y_front: float,
) -> None:
    hw = bp["width"] * 0.5
    nh = bp["nose_height"]
    gc = bp["ground_clearance"]
    style = bp["front_style"]

    # Honeycomb radiator lower intake proud of front nose curve
    gy, _ = _ray_front(shell, 0.0, gc + 0.165, y_front)
    _add_box(bm, (0.0, gy - 0.008, gc + 0.165), (hw * 0.96, 0.045, 0.155), mat_idx["grille"], bevel=0.012, box_uv=True)

    # Front carbon lip splitter hugging nose width (no protruding slabs)
    if bp.get("front_splitter") or bp["silhouette"] in ("super_coupe", "f40_wedge", "f50_barchetta", "f1_nose_hyper", "laferrari_hyper", "f80_visor_hyper", "gt_race_widebody"):
        ext = 0.065 if bp.get("front_splitter") else 0.035
        sy_lip, _ = _ray_front(shell, 0.0, gc + 0.06, y_front)
        _add_box(bm, (0.0, sy_lip + 0.08 - ext * 0.5, gc + 0.026), (bp["width"] * 0.84, 0.24 + ext, 0.034), mat_idx["trim"], bevel=0.010)

    # Exposed front-mount intercooler core & end tanks
    if bp.get("intercooler"):
        iy, _ = _ray_front(shell, 0.0, gc + 0.17, y_front)
        _add_box(bm, (0.0, iy - 0.020, gc + 0.17), (hw * 0.78, 0.045, 0.15), mat_idx["chrome"], bevel=0.01)

    # Iconic front lamp & grille styles snapped directly onto Subsurf body shell
    if style == "hex_hawkeye":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.62, nh - 0.07
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _add_recessed_lamp(bm, (lx, ly - 0.008, lz), (hw * 0.42, 0.052, 0.098), mat_idx, "headlight", yaw=yaw)
            _seg_lamp(bm, (lx, ly - 0.014, lz + 0.060), (hw * 0.40, 0.042, 0.030), mat_idx, yaw=yaw)
        gy, _ = _ray_front(shell, 0.0, nh - 0.13, y_front)
        _add_box(bm, (0.0, gy - 0.014, nh - 0.13), (hw * 0.72, 0.052, 0.13), mat_idx["grille"], box_uv=True)
    elif style == "rally_gc8":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.56, nh - 0.075
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _add_recessed_lamp(bm, (lx, ly - 0.008, lz), (hw * 0.36, 0.052, 0.112), mat_idx, "headlight", yaw=yaw)
            tx = sx * hw * 0.79
            ty, tyaw = _ray_front(shell, tx, lz, y_front)
            _add_box(bm, (tx, ty - 0.010, lz), (0.098, 0.046, 0.106), mat_idx["turn"], rot_xyz=(0.0, 0.0, tyaw), bevel=0.008)
            # Signature big round GC8 rally bumper fog lamps
            fx, fz = sx * hw * 0.62, gc + 0.185
            fy, fyaw = _ray_front(shell, fx, fz, y_front)
            _add_recessed_lamp(bm, (fx, fy - 0.022, fz), (0.148, 0.056, 0.148), mat_idx, "headlight", round_lamp=True, yaw=fyaw)
        gy, _ = _ray_front(shell, 0.0, nh - 0.135, y_front)
        _add_box(bm, (0.0, gy - 0.014, nh - 0.135), (hw * 0.72, 0.052, 0.125), mat_idx["grille"], box_uv=True)
    elif style == "r32_nismo":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.59, nh - 0.08
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _add_recessed_lamp(bm, (lx, ly - 0.016, lz), (hw * 0.44, 0.054, 0.115), mat_idx, "headlight", yaw=yaw)
            _add_box(bm, (sx * hw * 0.82, ly - 0.018, lz), (0.088, 0.044, 0.108), mat_idx["turn"], rot_xyz=(0.0, 0.0, yaw), bevel=0.006)
        gy, _ = _ray_front(shell, 0.0, nh - 0.135, y_front)
        _add_box(bm, (0.0, gy - 0.016, nh - 0.135), (hw * 0.70, 0.054, 0.12), mat_idx["grille"], box_uv=True)
        for ox in (-0.22, 0.0, 0.22):
            sy_n, _ = _ray_front(shell, ox, nh - 0.25, y_front)
            _add_box(bm, (ox, sy_n - 0.018, nh - 0.25), (0.14, 0.042, 0.046), mat_idx["trim"], bevel=0.005)
    elif style == "r33_aero":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.61, nh - 0.08
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _seg_lamp(bm, (lx, ly - 0.016, lz), (hw * 0.46, 0.054, 0.106), mat_idx, yaw=yaw)
        gy, _ = _ray_front(shell, 0.0, nh - 0.135, y_front)
        _add_box(bm, (0.0, gy - 0.016, nh - 0.135), (hw * 0.70, 0.052, 0.115), mat_idx["grille"], box_uv=True)
    elif style == "r34_xenon":
        # Wide aggressive BN-34 angular housings wrapping to outer corners + larger twin xenon rings!
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.60, nh - 0.075
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _add_box(bm, (lx, ly - 0.010, lz), (hw * 0.48, 0.056, 0.118), mat_idx["trim"], rot_xyz=(0.0, 0.0, yaw), bevel=0.010)
            _add_recessed_lamp(bm, (lx - sx * 0.095, ly - 0.024, lz), (0.098, 0.044, 0.098), mat_idx, "headlight", round_lamp=True, yaw=yaw)
            _add_recessed_lamp(bm, (lx + sx * 0.025, ly - 0.024, lz), (0.098, 0.044, 0.098), mat_idx, "headlight", round_lamp=True, yaw=yaw)
            _add_box(bm, (sx * hw * 0.82, ly - 0.022, lz), (0.082, 0.040, 0.102), mat_idx["turn"], rot_xyz=(0.0, 0.0, yaw), bevel=0.006)
        gy, _ = _ray_front(shell, 0.0, nh - 0.135, y_front)
        _add_box(bm, (0.0, gy - 0.016, nh - 0.135), (hw * 0.72, 0.054, 0.125), mat_idx["grille"], box_uv=True)
        for sx in (-1.0, 1.0):
            iy_d, _ = _ray_front(shell, sx * hw * 0.66, gc + 0.17, y_front)
            _add_box(bm, (sx * hw * 0.66, iy_d - 0.018, gc + 0.17), (0.32, 0.048, 0.155), mat_idx["trim"], bevel=0.008)
    elif style == "gtr_r35_mouth":
        # Iconic full-height matte-black V-motion mouth + swept fender-top L-boomerang lamps!
        gy, _ = _ray_front(shell, 0.0, gc + 0.24, y_front)
        _add_box(bm, (0.0, gy - 0.018, gc + 0.24), (hw * 0.92, 0.062, 0.30), mat_idx["trim"], bevel=0.014)
        _add_box(bm, (0.0, gy - 0.028, gc + 0.23), (hw * 0.78, 0.048, 0.26), mat_idx["grille"], bevel=0.010, box_uv=True)
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.64, nh - 0.04
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _seg_lamp(bm, (lx, ly - 0.014, lz), (hw * 0.28, 0.054, 0.095), mat_idx, yaw=yaw)
            _add_box(bm, (lx, ly + 0.16, lz + 0.05), (0.11, 0.26, 0.036), mat_idx["headlight"], rot_xyz=(-0.18, 0.0, yaw * 0.5), bevel=0.008)
    elif style == "rx8_smile":
        gy, _ = _ray_front(shell, 0.0, nh - 0.12, y_front)
        _add_box(bm, (0.0, gy - 0.014, nh - 0.12), (bp["width"] * 0.80, 0.060, 0.125), mat_idx["trim"], bevel=0.014)
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.62, nh - 0.06
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _seg_lamp(bm, (lx, ly - 0.008, lz), (hw * 0.40, 0.052, 0.095), mat_idx, yaw=yaw)
    elif style == "nd_cateye":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.60, nh - 0.07
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _add_box(bm, (lx, ly - 0.010, lz), (hw * 0.36, 0.048, 0.082), mat_idx["trim"], rot_xyz=(0.0, 0.0, yaw), bevel=0.010)
            _add_box(bm, (lx, ly - 0.022, lz), (hw * 0.28, 0.016, 0.050), mat_idx["headlight"], rot_xyz=(0.0, 0.0, yaw), bevel=0.006)
    elif style == "ae92_fixed":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.58, nh - 0.08
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _seg_lamp(bm, (lx, ly - 0.008, lz), (hw * 0.38, 0.052, 0.098), mat_idx, yaw=yaw)
    elif style == "ae111_multi":
        for sx in (-1.0, 1.0):
            for k in range(2):
                lx, lz = sx * (hw * 0.46 + k * 0.115), nh - 0.08
                ly, yaw = _ray_front(shell, lx, lz, y_front)
                _add_recessed_lamp(bm, (lx, ly - 0.008, lz), (0.102, 0.050, 0.102), mat_idx, "headlight", round_lamp=True, yaw=yaw)
    elif style == "gt86_wide":
        gy, _ = _ray_front(shell, 0.0, nh - 0.12, y_front)
        _add_box(bm, (0.0, gy - 0.014, nh - 0.12), (bp["width"] * 0.82, 0.06, 0.145), mat_idx["trim"], bevel=0.014)
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.62, nh - 0.06
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _seg_lamp(bm, (lx, ly - 0.008, lz), (hw * 0.40, 0.052, 0.092), mat_idx, yaw=yaw)
    elif style == "supra_a80":
        # Rounded JZA80 twin smiling bumper pods & wide sleek headlamps
        gy_a80, _ = _ray_front(shell, 0.0, gc + 0.16, y_front)
        _add_box(bm, (0.0, gy_a80 - 0.014, gc + 0.16), (hw * 0.86, 0.052, 0.165), mat_idx["trim"], bevel=0.020)
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.62, nh - 0.08
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _seg_lamp(bm, (lx, ly - 0.008, lz), (hw * 0.42, 0.054, 0.104), mat_idx, yaw=yaw)
            _add_box(bm, (lx, ly - 0.022, lz + 0.060), (hw * 0.34, 0.014, 0.024), mat_idx["headlight"], rot_xyz=(0.0, 0.0, yaw), bevel=0.003)
            tx, tz = sx * hw * 0.66, gc + 0.18
            ty, tyaw = _ray_front(shell, tx, tz, y_front)
            _add_box(bm, (tx, ty - 0.020, tz), (0.20, 0.036, 0.062), mat_idx["turn"], rot_xyz=(0.0, 0.0, tyaw), bevel=0.014)
    elif style == "calibra_slit":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.60, nh - 0.06
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _add_box(bm, (lx, ly - 0.012, lz), (hw * 0.32, 0.045, 0.055), mat_idx["trim"], rot_xyz=(0.0, 0.0, yaw), bevel=0.008)
            _add_box(bm, (lx, ly - 0.024, lz), (hw * 0.28, 0.012, 0.030), mat_idx["headlight"], rot_xyz=(0.0, 0.0, yaw), bevel=0.003)
    elif style == "f40_lexan":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.58, nh - 0.06
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _add_box(bm, (lx, ly - 0.012, lz), (hw * 0.28, 0.05, 0.09), mat_idx["trim"], rot_xyz=(0.0, 0.0, yaw), bevel=0.008)
            _add_box(bm, (lx, ly - 0.024, lz), (hw * 0.22, 0.014, 0.06), mat_idx["lens"], rot_xyz=(0.0, 0.0, yaw), bevel=0.004)
            _add_box(bm, (lx, ly - 0.028, lz), (hw * 0.18, 0.014, 0.045), mat_idx["headlight"], rot_xyz=(0.0, 0.0, yaw), bevel=0.004)
            # Signature F40 twin amber/clear bumper driving lamp clusters
            fx, fz = sx * hw * 0.62, gc + 0.175
            fy, fyaw = _ray_front(shell, fx, fz, y_front)
            _add_box(bm, (fx, fy - 0.018, fz), (0.24, 0.040, 0.072), mat_idx["trim"], rot_xyz=(0.0, 0.0, fyaw), bevel=0.008)
            _add_box(bm, (fx - sx * 0.052, fy - 0.028, fz), (0.095, 0.022, 0.052), mat_idx["headlight"], rot_xyz=(0.0, 0.0, fyaw), bevel=0.004)
            _add_box(bm, (fx + sx * 0.052, fy - 0.028, fz), (0.095, 0.022, 0.052), mat_idx["turn"], rot_xyz=(0.0, 0.0, fyaw), bevel=0.004)
    elif style in ("enzo_f1nose", "laf_suspended"):
        # Unmistakable central F1 nose cone flanked by twin split radiator intakes!
        ny, _ = _ray_front(shell, 0.0, gc + 0.20, y_front)
        _add_box(bm, (0.0, ny - 0.046, nh - 0.09), (0.30, 0.20, 0.14), mat_idx["primary"], rot_xyz=(0.20, 0.0, 0.0), bevel=0.024)
        for sx in (-1.0, 1.0):
            iy_s, _ = _ray_front(shell, sx * hw * 0.54, gc + 0.17, y_front)
            _add_box(bm, (sx * hw * 0.54, iy_s - 0.015, gc + 0.17), (hw * 0.62, 0.065, 0.20), mat_idx["trim"], bevel=0.012)
            _add_box(bm, (sx * hw * 0.54, iy_s - 0.024, gc + 0.17), (hw * 0.54, 0.048, 0.16), mat_idx["grille"], box_uv=True)
            lx, lz = sx * hw * 0.64, nh - 0.02
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _seg_lamp(bm, (lx, ly - 0.008, lz), (hw * 0.28, 0.052, 0.082), mat_idx, yaw=yaw)
    elif style in ("f50_curved", "sp12_eggcrate"):
        gy, _ = _ray_front(shell, 0.0, nh - 0.12, y_front)
        _add_box(bm, (0.0, gy - 0.014, nh - 0.12), (bp["width"] * 0.78, 0.058, 0.13), mat_idx["grille"], bevel=0.014, box_uv=True)
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.60, nh - 0.05
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _seg_lamp(bm, (lx, ly - 0.008, lz), (hw * 0.28, 0.052, 0.086), mat_idx, yaw=yaw)
    elif style == "f80_visor":
        vy, _ = _ray_front(shell, 0.0, nh - 0.04, y_front)
        _add_box(bm, (0.0, vy + 0.01, nh - 0.04), (bp["width"] * 0.82, 0.09, 0.105), mat_idx["trim"], bevel=0.016)
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.62, nh - 0.04
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _add_box(bm, (lx, ly - 0.018, lz), (hw * 0.26, 0.032, 0.032), mat_idx["headlight"], rot_xyz=(0.0, 0.0, yaw), bevel=0.006)
    elif style in ("alfa_scudetto_rect", "alfa_6eye"):
        # Tall iconic V-tapered chrome Alfa Scudetto shield!
        sy_sc, _ = _ray_front(shell, 0.0, nh - 0.15, y_front)
        _add_box(bm, (0.0, sy_sc - 0.020, nh - 0.09), (0.30, 0.052, 0.14), mat_idx["chrome"], rot_xyz=(0.12, 0.0, 0.0), bevel=0.014)
        _add_box(bm, (0.0, sy_sc - 0.020, nh - 0.21), (0.20, 0.052, 0.15), mat_idx["chrome"], rot_xyz=(0.12, 0.0, 0.0), bevel=0.012)
        _add_box(bm, (0.0, sy_sc - 0.028, nh - 0.15), (0.22, 0.04, 0.22), mat_idx["grille"], rot_xyz=(0.12, 0.0, 0.0), box_uv=True)
        for sx in (-1.0, 1.0):
            if style == "alfa_6eye":
                for k in range(3):
                    lx, lz = sx * (hw * 0.44 + k * 0.098), nh - 0.075
                    ly, yaw = _ray_front(shell, lx, lz, y_front)
                    _add_recessed_lamp(bm, (lx, ly - 0.012, lz), (0.076, 0.048, 0.076), mat_idx, "headlight", round_lamp=True, yaw=yaw)
            else:
                lx, lz = sx * hw * 0.58, nh - 0.085
                ly, yaw = _ray_front(shell, lx, lz, y_front)
                _add_recessed_lamp(bm, (lx, ly - 0.012, lz), (hw * 0.30, 0.056, 0.088), mat_idx, "headlight", yaw=yaw)
    elif style in ("bmw_kidney_e46", "bmw_kidney_e92"):
        for sx in (-1.0, 1.0):
            ky, _ = _ray_front(shell, sx * 0.18, nh - 0.11, y_front)
            _add_box(bm, (sx * 0.18, ky - 0.012, nh - 0.11), (0.26, 0.052, 0.155), mat_idx["chrome"], bevel=0.020)
            _add_box(bm, (sx * 0.18, ky - 0.020, nh - 0.11), (0.20, 0.040, 0.120), mat_idx["grille"], box_uv=True)
            hx, hz = sx * hw * 0.62, nh - 0.08
            hy, hyaw = _ray_front(shell, hx, hz, y_front)
            _add_box(bm, (hx, hy - 0.006, hz), (hw * 0.44, 0.048, 0.110), mat_idx["trim"], rot_xyz=(0.0, 0.0, hyaw), bevel=0.010)
            for off_r in (0.50, 0.70):
                lx, lz = sx * hw * off_r, nh - 0.08
                ly, yaw = _ray_front(shell, lx, lz, y_front)
                _add_recessed_lamp(bm, (lx, ly - 0.014, lz), (0.095, 0.048, 0.095), mat_idx, "headlight", round_lamp=True, yaw=yaw)
    elif style == "bugeye_chrome":
        # v6 Classic Subaru 360: split chrome bumperettes + fender-embedded round headlamps
        by, _ = _ray_front(shell, 0.0, gc + 0.16, y_front)
        _add_box(bm, (0.0, by - 0.008, gc + 0.16), (0.34, 0.036, 0.064), mat_idx["grille"], bevel=0.010, box_uv=True)
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.62, by - 0.040, gc + 0.16), (hw * 0.54, 0.050, 0.058), mat_idx["chrome"], bevel=0.018)
            _add_box(bm, (sx * 0.25, by - 0.054, gc + 0.17), (0.042, 0.050, 0.098), mat_idx["chrome"], bevel=0.012)
            lx, ly_f = sx * hw * 0.60, y_front + 0.16
            lz_top, _ = _ray_top(shell, lx, ly_f, nh + 0.06)
            lz = max(nh - 0.01, lz_top - 0.03)
            _add_cyl(bm, (lx, ly_f - 0.015, lz), 0.092, 0.092, 0.068, mat_idx["chrome"], segments=20, axis="Y")
            _add_recessed_lamp(bm, (lx, ly_f - 0.038, lz), (0.142, 0.044, 0.142), mat_idx, "headlight", round_lamp=True)
    elif style == "retro_round2":
        # Full-width dark recessed bezel housing twin round headlamps (Rex K-21)
        ry, _ = _ray_front(shell, 0.0, nh - 0.09, y_front)
        _add_box(bm, (0.0, ry - 0.006, nh - 0.09), (bp["width"] * 0.86, 0.052, 0.165), mat_idx["trim"], bevel=0.014)
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.58, nh - 0.09
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _add_recessed_lamp(bm, (lx, ly - 0.018, lz), (0.145, 0.050, 0.145), mat_idx, "headlight", round_lamp=True, yaw=yaw)
    elif style == "dmc_quadrect":
        dy, _ = _ray_front(shell, 0.0, nh - 0.09, y_front)
        _add_box(bm, (0.0, dy - 0.005, nh - 0.09), (bp["width"] * 0.80, 0.060, 0.12), mat_idx["grille"], box_uv=True)
        for sx in (-1.0, 1.0):
            for off_x in (0.48, 0.68):
                lx, lz = sx * hw * off_x, nh - 0.09
                ly, yaw = _ray_front(shell, lx, lz, y_front)
                _add_recessed_lamp(bm, (lx, ly - 0.008, lz), (0.15, 0.04, 0.082), mat_idx, "headlight", yaw=yaw)
    elif style == "levin_fixed":
        # Unmistakable AE-86 JDM protruding black front bumper shelf + continuous 80s face!
        by_b, _ = _ray_front(shell, 0.0, gc + 0.22, y_front)
        _add_box(bm, (0.0, by_b - 0.048, gc + 0.22), (bp["width"] * 0.96, 0.135, 0.135), mat_idx["secondary"], bevel=0.014)
        ly_g, _ = _ray_front(shell, 0.0, nh - 0.09, y_front)
        _add_box(bm, (0.0, ly_g - 0.014, nh - 0.09), (hw * 0.74, 0.054, 0.115), mat_idx["grille"], box_uv=True)
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.55, nh - 0.09
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _add_recessed_lamp(bm, (lx, ly - 0.016, lz), (hw * 0.36, 0.054, 0.114), mat_idx, "headlight", yaw=yaw)
            tx = sx * hw * 0.81
            ty, tyaw = _ray_front(shell, tx, lz, y_front)
            _add_box(bm, (tx, ty - 0.018, lz), (0.11, 0.048, 0.108), mat_idx["turn"], rot_xyz=(0.0, 0.0, tyaw), bevel=0.008)
    elif style in ("popup_80s", "popup_fd"):
        for sx in (-1.0, 1.0):
            px, py_p = sx * hw * 0.56, y_front + 0.18
            pz, _ = _ray_top(shell, px, py_p, nh + 0.04)
            if bp.get("popup") == "raised":
                # FD-3S: pop-up lids raised, lamp face visible.
                _add_box(bm, (px, py_p, pz + 0.05), (hw * 0.25, 0.20, 0.025), mat_idx["trim"], rot_xyz=(-0.55, 0.0, 0.0), bevel=0.006)
                _add_box(bm, (px, py_p - 0.08, pz + 0.035), (hw * 0.22, 0.045, 0.06), mat_idx["headlight"], bevel=0.006)
            else:
                # FC-3S: pop-up lids flat, flush with bonnet.
                _add_box(bm, (px, py_p, pz + 0.008), (hw * 0.25, 0.20, 0.025), mat_idx["trim"], bevel=0.006)
            lx, lz = sx * hw * 0.56, nh - 0.04
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _add_recessed_lamp(bm, (lx, ly - 0.004, lz), (hw * 0.22, 0.045, 0.052), mat_idx, "headlight", yaw=yaw)
            tx, tz = sx * hw * 0.56, gc + 0.22
            ty, tyaw = _ray_front(shell, tx, tz, y_front)
            _add_box(bm, (tx, ty - 0.010, tz), (0.16, 0.036, 0.046), mat_idx["turn"], rot_xyz=(0.0, 0.0, tyaw), bevel=0.008)
    else:
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.54, nh - 0.08
            ly, yaw = _ray_front(shell, lx, lz, y_front)
            _add_recessed_lamp(bm, (lx, ly - 0.016, lz), (hw * 0.28, 0.052, 0.082), mat_idx, "headlight", yaw=yaw)
            if bp.get("has_fog_lights"):
                fx, fz = sx * hw * 0.56, gc + 0.19
                fy, fyaw = _ray_front(shell, fx, fz, y_front)
                _add_recessed_lamp(bm, (fx, fy - 0.016, fz), (0.095, 0.052, 0.095), mat_idx, "headlight", round_lamp=True, yaw=fyaw)

    # Front JDM license plate: per-motif authentic mounting (no Ferrari nose blocker, Alfa offset, BMW low)
    cid = bp.get("id", "")
    if not cid.startswith("ferrari"):
        if cid.startswith("alfa"):
            plate_x, plate_z, pw_f, ph_f = 0.44, gc + 0.18, 0.31, 0.155
        elif cid.startswith("bmw"):
            plate_x, plate_z, pw_f, ph_f = 0.0, gc + 0.140, 0.33, 0.160
        elif cid == "subaru_360_k111":
            plate_x, plate_z, pw_f, ph_f = 0.0, gc + 0.112, 0.25, 0.125
        elif bp.get("intercooler"):
            plate_x, plate_z, pw_f, ph_f = -0.34, gc + 0.168, 0.32, 0.160
        else:
            plate_x, plate_z, pw_f, ph_f = 0.0, gc + 0.175, 0.33, 0.165
        py_p, pyaw = _ray_front(shell, plate_x, plate_z, y_front)
        _add_plate_quad(bm, (plate_x, py_p - 0.038, plate_z), pw_f, ph_f, mat_idx["plate"], facing="front")

    # Front nose parody manufacturer emblem badge
    by_em, _ = _ray_front(shell, 0.0, nh - 0.035, y_front)
    _add_parody_badge(bm, bp, (0.0, by_em - 0.008, nh - 0.035), mat_idx, is_rear=False)


def _add_rear_details(
    bm: bmesh.types.BMesh,
    bp: Dict[str, Any],
    shell: bpy.types.Object,
    mat_idx: Dict[str, int],
    y_front: float,
    y_rear: float,
) -> None:
    r_axle = y_front + bp["front_overhang"] + bp["wheelbase"]
    wr = bp["wheel_radius"]
    hw = bp["width"] * 0.5
    th = bp["tail_height"]
    gc = bp["ground_clearance"]
    style = bp["rear_style"]

    # v6: Sleek rear diffuser tucked flush inside the kicked-up departure angle (never blocks rear tires!)
    if bp["silhouette"] not in ("micro_beetle", "kei_fastback"):
        z_diff = max(gc + 0.14, wr * 0.80)
        dy, _ = _ray_rear(shell, 0.0, z_diff + 0.04, y_rear)
        _add_box(bm, (0.0, dy - 0.11, z_diff + 0.02), (bp["width"] * 0.64, 0.16, 0.085), mat_idx["trim"], bevel=0.010)
        for fx in (-0.32, -0.19, -0.06, 0.06, 0.19, 0.32):
            _add_box(bm, (fx * hw, dy - 0.05, z_diff + 0.01), (0.018, 0.09, 0.072), mat_idx["trim"], bevel=0.004)
    if bp.get("two_tone") == "panda_lower":
        # Flush matte-black panda rear bumper trim band (matches body width cleanly)
        by_r, _ = _ray_rear(shell, 0.0, max(gc + 0.28, wr * 0.96), y_rear)
        _add_box(bm, (0.0, by_r + 0.008, th - 0.26), (bp["width"] * 0.84, 0.045, 0.11), mat_idx["secondary"], bevel=0.012)

    # Recessed Multi-Element Taillights (outward +Y so bright red cores are clearly visible!)
    if style == "sedan_90s":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.62, th - 0.12
            ly, yaw = _ray_rear(shell, lx, lz, y_rear)
            _seg_lamp(bm, (lx, ly + 0.008, lz), (hw * 0.32, 0.045, 0.085), mat_idx, yaw=yaw, is_rear=True)
    elif style == "sedan_sport":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.62, th - 0.12
            ly, yaw = _ray_rear(shell, lx, lz, y_rear)
            _seg_lamp(bm, (lx, ly + 0.008, lz), (hw * 0.34, 0.045, 0.09), mat_idx, yaw=yaw, is_rear=True)
            _add_box(bm, (lx, ly + 0.022, lz - 0.055), (hw * 0.24, 0.014, 0.022), mat_idx["brakelight"], rot_xyz=(0.0, 0.0, yaw), bevel=0.003)
    elif style == "wagon_twin":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.60, th - 0.12
            ly, yaw = _ray_rear(shell, lx, lz, y_rear)
            _seg_lamp(bm, (lx, ly + 0.008, lz), (hw * 0.32, 0.045, 0.085), mat_idx, yaw=yaw, is_rear=True)
    elif style == "kei_retro":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.58, th - 0.11
            ly, yaw = _ray_rear(shell, lx, lz, y_rear)
            _add_recessed_lamp(bm, (lx, ly + 0.008, lz), (0.12, 0.044, 0.12), mat_idx, "brakelight", round_lamp=True, is_rear=True, yaw=yaw)
    elif style == "tentou_rear":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.58, th - 0.10
            ly, yaw = _ray_rear(shell, lx, lz, y_rear)
            _add_recessed_lamp(bm, (lx, ly + 0.008, lz), (0.11, 0.042, 0.11), mat_idx, "brakelight", round_lamp=True, is_rear=True, yaw=yaw)
    elif style == "rx8_twin":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.62, th - 0.12
            ly, yaw = _ray_rear(shell, lx, lz, y_rear)
            _seg_lamp(bm, (lx, ly + 0.008, lz), (hw * 0.30, 0.045, 0.085), mat_idx, yaw=yaw, is_rear=True)
    elif style == "gt86_rear":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.62, th - 0.12
            ly, yaw = _ray_rear(shell, lx, lz, y_rear)
            _add_box(bm, (lx, ly + 0.006, lz), (hw * 0.34, 0.044, 0.10), mat_idx["trim"], rot_xyz=(0.0, 0.0, yaw), bevel=0.010)
            _add_ring_taillight(bm, (lx + sx * 0.04, ly + 0.014, lz), 0.108, mat_idx, yaw=yaw)
            _add_box(bm, (lx - sx * 0.08, ly + 0.018, lz), (0.085, 0.024, 0.048), mat_idx["chrome"], rot_xyz=(0.0, 0.0, yaw), bevel=0.006)
        # Signature GN-6 center inverted-triangle rear fog lamp
        fy_t, _ = _ray_rear(shell, 0.0, max(gc + 0.26, wr * 0.88), y_rear)
        _add_box(bm, (0.0, fy_t + 0.016, max(gc + 0.26, wr * 0.88)), (0.12, 0.032, 0.075), mat_idx["brakelight"], bevel=0.008)
    elif style == "fd_capsule":
        ty, _ = _ray_rear(shell, 0.0, th - 0.11, y_rear)
        _add_box(bm, (0.0, ty - 0.004, th - 0.11), (bp["width"] * 0.86, 0.042, 0.120), mat_idx["trim"], bevel=0.014)
        for sx in (-1.0, 1.0):
            for ox in (0.48, 0.70):
                lx, lz = sx * hw * ox, th - 0.11
                ly, yaw = _ray_rear(shell, lx, lz, y_rear)
                _add_ring_taillight(bm, (lx, ly + 0.016, lz), 0.118, mat_idx, yaw=yaw)
    elif style == "nd_roundblade":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.62, th - 0.12
            ly, yaw = _ray_rear(shell, lx, lz, y_rear)
            _add_ring_taillight(bm, (lx, ly + 0.010, lz), 0.128, mat_idx, yaw=yaw)
    elif style == "alfa_slit":
        ty, _ = _ray_rear(shell, 0.0, th - 0.12, y_rear)
        _add_box(bm, (0.0, ty + 0.004, th - 0.12), (bp["width"] * 0.80, 0.046, 0.07), mat_idx["trim"], bevel=0.010)
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.60, th - 0.12
            ly, yaw = _ray_rear(shell, lx, lz, y_rear)
            _add_box(bm, (lx, ly + 0.020, lz), (hw * 0.34, 0.016, 0.030), mat_idx["brakelight"], rot_xyz=(0.0, 0.0, yaw), bevel=0.004)
    elif style == "bmw_l_shape":
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.62, th - 0.12
            ly, yaw = _ray_rear(shell, lx, lz, y_rear)
            _add_box(bm, (lx, ly + 0.010, lz), (hw * 0.28, 0.04, 0.10), mat_idx["trim"], rot_xyz=(0.0, 0.0, yaw), bevel=0.008)
            _add_box(bm, (lx, ly + 0.022, lz), (hw * 0.22, 0.016, 0.05), mat_idx["brakelight"], rot_xyz=(0.0, 0.0, yaw), bevel=0.005)
            _add_box(bm, (lx + sx * hw * 0.11, ly + 0.022, lz - 0.04), (0.028, 0.016, 0.09), mat_idx["brakelight"], rot_xyz=(0.0, 0.0, yaw), bevel=0.004)
    elif style in ("quad_round", "quad_round_asym", "f40_mesh_quad", "enzo_proud_quad", "a80_pods"):
        if style == "f40_mesh_quad":
            my, _ = _ray_rear(shell, 0.0, th - 0.14, y_rear)
            _add_box(bm, (0.0, my + 0.002, th - 0.14), (bp["width"] * 0.86, 0.048, 0.22), mat_idx["grille"], box_uv=True)
        for sx in (-1.0, 1.0):
            r_out = 0.155 if style != "quad_round_asym" else 0.168
            r_in = 0.142 if style != "quad_round_asym" else 0.126
            x_out, x_in, lz = sx * hw * 0.70, sx * hw * 0.45, th - 0.13
            yo, yawo = _ray_rear(shell, x_out, lz, y_rear)
            yi, yawi = _ray_rear(shell, x_in, lz, y_rear)
            _add_ring_taillight(bm, (x_out, yo + 0.014, lz), r_out, mat_idx, yaw=yawo)
            _add_ring_taillight(bm, (x_in, yi + 0.014, lz), r_in, mat_idx, yaw=yawi)
    elif style in ("laf_round2_rain", "twin_round_pro"):
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.68, th - 0.12
            ly, yaw = _ray_rear(shell, lx, lz, y_rear)
            _add_ring_taillight(bm, (lx, ly + 0.012, lz), 0.162, mat_idx, yaw=yaw)
        if style == "laf_round2_rain":
            ry, _ = _ray_rear(shell, 0.0, max(gc + 0.20, wr * 0.90), y_rear)
            _add_box(bm, (0.0, ry + 0.008, max(gc + 0.20, wr * 0.90)), (0.055, 0.028, 0.068), mat_idx["brakelight"])
    elif style == "f80_slit_led":
        ty, _ = _ray_rear(shell, 0.0, th - 0.10, y_rear)
        _add_box(bm, (0.0, ty + 0.004, th - 0.10), (bp["width"] * 0.84, 0.048, 0.082), mat_idx["trim"], bevel=0.01)
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.58, th - 0.10
            ly, yaw = _ray_rear(shell, lx, lz, y_rear)
            _add_box(bm, (lx, ly + 0.022, lz), (hw * 0.42, 0.032, 0.028), mat_idx["brakelight"], rot_xyz=(0.0, 0.0, yaw), bevel=0.006)
    elif style in ("bar_smoked", "bar_retro"):
        ty, _ = _ray_rear(shell, 0.0, th - 0.13, y_rear)
        _add_box(bm, (0.0, ty + 0.004, th - 0.13), (bp["width"] * 0.82, 0.044, 0.115), mat_idx["trim"], bevel=0.012)
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.58, th - 0.13
            ly, yaw = _ray_rear(shell, lx, lz, y_rear)
            _add_recessed_lamp(bm, (lx, ly + 0.012, lz), (hw * 0.36, 0.040, 0.076), mat_idx, "brakelight", is_rear=True, yaw=yaw)
        _add_box(bm, (0.0, ty + 0.024, th - 0.13), (hw * 0.32, 0.030, 0.05), mat_idx["taillight"])
    elif style == "dmc_grid":
        for sx in (-1.0, 1.0):
            gy_r, _ = _ray_rear(shell, sx * hw * 0.58, th - 0.14, y_rear)
            _add_box(bm, (sx * hw * 0.58, gy_r + 0.006, th - 0.14), (hw * 0.42, 0.042, 0.14), mat_idx["trim"])
            for k in range(3):
                _add_box(bm, (sx * (hw * 0.44 + k * 0.108), gy_r + 0.024, th - 0.14), (0.080, 0.028, 0.056), mat_idx["brakelight"] if k > 0 else mat_idx["turn"])
    else:
        for sx in (-1.0, 1.0):
            lx, lz = sx * hw * 0.60, th - 0.12
            ly, yaw = _ray_rear(shell, lx, lz, y_rear)
            _add_recessed_lamp(bm, (lx, ly + 0.010, lz), (hw * 0.34, 0.046, 0.090), mat_idx, "brakelight", is_rear=True, yaw=yaw)
            _add_box(bm, (sx * hw * 0.40, ly + 0.018, lz), (0.085, 0.038, 0.062), mat_idx["turn"], rot_xyz=(0.0, 0.0, yaw), bevel=0.008)

    # Rear JDM License Plate recess pocket, lamp bar & un-mirrored plate proud of rear bumper
    z_plate = max(gc + 0.36, wr * 1.18) if bp["silhouette"] not in ("micro_beetle", "kei_fastback") else max(gc + 0.24, wr * 1.12)
    py_r, _ = _ray_rear(shell, 0.0, z_plate, y_rear)
    _add_box(bm, (0.0, py_r + 0.016, z_plate), (0.56, 0.036, 0.23), mat_idx["trim"], bevel=0.014)
    _add_box(bm, (0.0, py_r + 0.036, z_plate + 0.105), (0.28, 0.016, 0.018), mat_idx["headlight"], bevel=0.004)
    _add_plate_quad(bm, (0.0, py_r + 0.048, z_plate - 0.005), 0.35, 0.175, mat_idx["plate"], facing="rear")

    # Rear trunk parody manufacturer emblem badge & chrome garnish bar
    ey_r, _ = _ray_rear(shell, 0.0, th - 0.03, y_rear)
    _add_parody_badge(bm, bp, (0.0, ey_r + 0.008, th - 0.03), mat_idx, is_rear=True)
    if style in ("quad_round", "quad_round_asym", "a80_pods"):
        _add_box(bm, (0.0, ey_r + 0.004, th - 0.125), (hw * 0.50, 0.030, 0.024), mat_idx["chrome"], bevel=0.006)

    # v3: muffler + pipe run inward through the bumper, then tips proud
    # of it, so every tip visibly intersects the rear face.
    ex = bp.get("exhaust_style", "single_cannon")
    ez = max(gc + 0.14, wr * 0.84)
    if ex == "side_exit_race":
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.55, r_axle + wr * 0.5, gc + 0.09), (0.24, 0.16, 0.11), mat_idx["trim"], bevel=0.02)
            _add_cyl(bm, (sx * (hw + 0.015), r_axle + wr * 0.5, gc + 0.09), 0.038, 0.038, 0.22, mat_idx["chrome"], segments=14, axis="X")
            _add_cyl(bm, (sx * (hw + 0.06), r_axle + wr * 0.5, gc + 0.09), 0.028, 0.028, 0.04, mat_idx["trim"], segments=12, axis="X")
        return
    if ex == "triple_center":
        tips = (-0.095, 0.0, 0.095)
    elif ex == "single_center_oval":
        tips = (0.0,)
    elif ex in ("quad_ti", "quad_dual", "quad_dtm"):
        tips = (-0.54, -0.43, 0.43, 0.54)
    elif ex == "quad_m":
        tips = (-0.28, -0.17, 0.17, 0.28)
    elif ex in ("twin_wide", "twin_dual"):
        tips = (-hw * 0.58, hw * 0.58)
    elif ex == "twin_right":
        tips = (hw * 0.45, hw * 0.56)
    elif ex == "twin_left":
        tips = (-hw * 0.56, -hw * 0.45)
    elif bp.get("id", "").startswith("nissan_skyline"):
        # Authentic left-exit GT-R cannon exhaust!
        tips = (-hw * 0.52,)
    else:
        tips = (hw * 0.52,)
    for ox in tips:
        _add_cyl(bm, (ox, y_rear - 0.20, ez), 0.030, 0.030, 0.42, mat_idx["chrome"], segments=14, axis="Y")
        _add_cyl(bm, (ox, y_rear - 0.08, ez), 0.052 if len(tips) == 1 else 0.044, 0.052 if len(tips) == 1 else 0.044, 0.14, mat_idx["trim"], segments=16, axis="Y")
        _add_cyl(bm, (ox, y_rear + 0.035, ez), 0.046 if len(tips) == 1 else 0.038, 0.046 if len(tips) == 1 else 0.038, 0.14, mat_idx["chrome"], segments=16, axis="Y")
        _add_cyl(bm, (ox, y_rear + 0.105, ez), 0.034 if len(tips) == 1 else 0.028, 0.034 if len(tips) == 1 else 0.028, 0.035, mat_idx["trim"], segments=14, axis="Y")


def _add_aero_and_livery(
    bm: bmesh.types.BMesh,
    bp: Dict[str, Any],
    shell: bpy.types.Object,
    mat_idx: Dict[str, int],
    y_front: float,
    y_rear: float,
) -> None:
    hw = bp["width"] * 0.5
    th = bp["tail_height"]
    scoop = bp.get("hood_scoop", "none")
    y_hood = (y_front + bp["cabin_front"]) * 0.48
    z_hood_fb = bp["nose_height"] + (bp["belt_height"] - bp["nose_height"]) * 0.48 + 0.035
    z_hood, _ = _ray_top(shell, 0.0, y_hood, z_hood_fb)

    if scoop in ("wide_subaru", "rally_vents"):
        _add_box(bm, (0.0, y_hood, z_hood + 0.026), (0.54, 0.40, 0.082), mat_idx["hood_primary"], bevel=0.024)
        _add_box(bm, (0.0, y_hood - 0.18, z_hood + 0.030), (0.42, 0.08, 0.045), mat_idx["grille"], box_uv=True)
    elif scoop == "fc_offset":
        zh_l, _ = _ray_top(shell, -0.18, y_hood, z_hood_fb)
        _add_box(bm, (-0.18, y_hood, zh_l + 0.022), (0.34, 0.36, 0.064), mat_idx["hood_primary"], bevel=0.02)
    elif scoop == "power_dome":
        _add_box(bm, (0.0, y_hood + 0.04, z_hood + 0.022), (0.48, 0.66, 0.056), mat_idx["hood_primary"], bevel=0.026)
    elif scoop in ("twin_naca", "center_naca", "f80_sduct", "f50_nostrils", "gtr_louvers"):
        _add_box(bm, (0.0, y_hood - 0.04, z_hood + 0.012), (0.50, 0.32, 0.028), mat_idx["grille"], bevel=0.008, box_uv=True)

    # Side vents & GTR stripes
    if bp.get("two_tone") == "gtr_stripes":
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * 0.18, y_hood, z_hood + 0.014), (0.16, abs(bp["cabin_front"] - y_front) * 0.86, 0.020), mat_idx["secondary"], rot_xyz=(0.16, 0.0, 0.0), bevel=0.005)
            _add_box(bm, (sx * (hw + 0.018), 0.12, bp["belt_height"] - 0.28), (0.032, 1.48, 0.22), mat_idx["secondary"], rot_xyz=(0.06, 0.0, 0.0), bevel=0.006)
            _add_box(bm, (sx * 0.18, (bp["cabin_roof_front"] + bp["cabin_roof_rear"]) * 0.5, bp["roof_height"] + 0.026), (0.16, (bp["cabin_roof_rear"] - bp["cabin_roof_front"]) * 0.94, 0.02), mat_idx["secondary"], bevel=0.004)
    elif bp.get("two_tone") == "dtm_stripe":
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * (hw + 0.012), 0.1, bp["belt_height"] - 0.26), (0.03, bp["length"] * 0.72, 0.09), mat_idx["secondary"])

    if bp.get("rear_louvers"):
        if bp["id"] in ("subaru_360_k111", "subaru_rex_k21"):
            # Flush tiny cooling vent slats on lower rear engine lid (never floating planks on glass!)
            for k in range(4):
                ly = bp["cabin_rear"] - 0.14 + k * 0.065
                lz, pitch = _ray_top(shell, 0.0, ly, bp["tail_height"] + 0.08)
                _add_box(bm, (0.0, ly, lz + 0.004), (bp["width"] * 0.44, 0.022, 0.008), mat_idx["trim"], rot_xyz=(pitch, 0.0, 0.0), bevel=0.002)
        else:
            n_slats = 7 if bp["id"] in ("dmc_delorean_dmc12", "ferrari_f40") else 5
            y0 = bp["cabin_roof_rear"] + 0.10
            y1 = bp["cabin_rear"] - 0.10
            for k in range(n_slats):
                t = k / max(1, n_slats - 1)
                ly = y0 + (y1 - y0) * t
                lz_fb = bp["roof_height"] - (bp["roof_height"] - bp["tail_height"]) * t
                lz, pitch = _ray_top(shell, 0.0, ly, lz_fb + 0.12)
                _add_box(bm, (0.0, ly, lz + 0.004), (bp["width"] * 0.54, 0.064, 0.010), mat_idx["trim"], rot_xyz=(pitch, 0.0, 0.0), bevel=0.002)

    if bp.get("side_vents"):
        # Front-fender inset only: thin recessed vent + slats, sunk into
        # the flank. A door-sized block read as a floating box.
        f_axle = y_front + bp["front_overhang"]
        vy = f_axle - bp["wheel_radius"] * 1.18
        vz = bp["belt_height"] - 0.18
        for sx in (-1.0, 1.0):
            vx = _ray_side(shell, sx, vy, vz, sx * hw)
            _add_box(bm, (vx - sx * 0.002, vy, vz), (0.014, 0.22, 0.11), mat_idx["grille"], bevel=0.004, box_uv=True)
            for dz in (-0.035, 0.0, 0.035):
                _add_box(bm, (vx - sx * 0.002, vy, vz + dz), (0.014, 0.20, 0.018), mat_idx["trim"], bevel=0.003)

    # F40/F50/SP-12EC: large side intake scoops behind front wheel arch.
    if bp.get("side_intakes"):
        f_axle = y_front + bp["front_overhang"]
        iy = f_axle + bp["wheel_radius"] * 1.35
        iz = bp["belt_height"] - 0.12
        for sx in (-1.0, 1.0):
            ix = _ray_side(shell, sx, iy, iz, sx * hw)
            _add_box(bm, (ix + sx * 0.004, iy, iz), (0.03, 0.34, 0.24), mat_idx["grille"], bevel=0.01, box_uv=True)
            _add_box(bm, (ix + sx * 0.004, iy, iz + 0.09), (0.034, 0.30, 0.03), mat_idx["trim"], bevel=0.006)

    # Airfoil rear wing is now exported as separate 'FactoryWing' child object for dress-up customization!


def _build_factory_wing_obj(
    bp: Dict[str, Any],
    mats_list: List[bpy.types.Material],
    mat_idx: Dict[str, int],
    y_rear: float,
) -> bpy.types.Object | None:
    ws = bp.get("wing_style", "none")
    if ws == "none":
        return None
    bm = bmesh.new()
    hw = bp["width"] * 0.5
    th = bp["tail_height"]
    w = bp["width"]
    wy = y_rear - 0.18
    if ws in ("sti_tall", "r34_twinblade", "dtm_high", "gt_race_tower", "f40_integral", "f50_hoop", "a80_hoop"):
        h = 0.26 if ws in ("sti_tall", "f40_integral", "a80_hoop") else (0.32 if ws in ("dtm_high", "gt_race_tower") else 0.23)
        span = w * (1.03 if ws in ("gt_race_tower", "dtm_high") else 0.92)
        b_mat = mat_idx["trim"] if ws in ("gt_race_tower", "dtm_high", "r34_twinblade") else mat_idx["primary"]
        _add_box(bm, (0.0, wy, th + h), (span, 0.26, 0.038), b_mat, rot_xyz=(-0.10, 0.0, 0.0), bevel=0.014)
        for sx in (-1.0, 1.0):
            if ws in ("f40_integral", "f50_hoop", "a80_hoop"):
                _add_box(bm, (sx * hw * 0.88, wy + 0.02, th + h * 0.5), (0.065, 0.28, h), mat_idx["primary"], bevel=0.018)
            else:
                _add_box(bm, (sx * hw * 0.52, wy - 0.02, th + h * 0.5), (0.045, 0.18, h), b_mat, bevel=0.01)
                _add_box(bm, (sx * span * 0.5, wy, th + h), (0.026, 0.32, 0.14), b_mat, bevel=0.008)
    elif ws in ("gc8_mid", "r32_bridge", "r33_deck", "r35_wing", "fd_curved", "a70_wrap", "f80_active"):
        h = 0.145 if ws != "f80_active" else 0.165
        b_mat = mat_idx["trim"] if ws == "f80_active" else mat_idx["primary"]
        _add_box(bm, (0.0, wy, th + h), (w * 0.89, 0.21, 0.035), b_mat, rot_xyz=(-0.08, 0.0, 0.0), bevel=0.014)
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.72, wy, th + h * 0.5), (0.055, 0.19, h), b_mat, bevel=0.012)
    elif ws == "roof_lip":
        _add_box(bm, (0.0, bp["cabin_roof_rear"] + 0.12, bp["roof_height"] + 0.022), (w * 0.68, 0.20, 0.04), mat_idx["primary"], bevel=0.014)
    else:
        h = 0.068 if ws == "ducktail" else 0.042
        _add_box(bm, (0.0, y_rear - 0.10, th + h * 0.5), (w * 0.85, 0.15, h), mat_idx["primary"], rot_xyz=(-0.35, 0.0, 0.0), bevel=0.012)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(f"{bp['id']}_FactoryWing_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    for m in mats_list:
        mesh.materials.append(m)
    obj = bpy.data.objects.new("FactoryWing", mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def _create_wheel_and_caliper(
    suffix: str,
    pos: Vector,
    radius: float,
    width: float,
    rim_style: str,
    mats_list: List[bpy.types.Material],
    mat_idx: Dict[str, int],
    side_sign: float,
    parent: bpy.types.Object,
    bp: Dict[str, Any] | None = None,
) -> None:
    bm_w = bmesh.new()
    uv = _uv_layer(bm_w)

    # Profiled rounded tire tread + sidewall curve (revolved 32 segments)
    n_seg = 32
    rim_r = radius * 0.69
    hw = width * 0.5
    profile = [
        (-hw * 0.88, rim_r),
        (-hw * 1.02, radius * 0.85),
        (-hw * 0.90, radius),
        (0.0, radius * 1.006),
        (hw * 0.90, radius),
        (hw * 1.02, radius * 0.85),
        (hw * 0.88, rim_r),
    ]
    rings = []
    for k in range(n_seg):
        a = (k / n_seg) * math.pi * 2.0
        ca, sa = math.cos(a), math.sin(a)
        rings.append([bm_w.verts.new((px, ca * pr, sa * pr)) for (px, pr) in profile])
    for k in range(n_seg):
        kn = (k + 1) % n_seg
        for j in range(len(profile) - 1):
            f = bm_w.faces.new((rings[k][j], rings[kn][j], rings[kn][j + 1], rings[k][j + 1]))
            f.material_index = mat_idx["tire"]
            f.smooth = True
            u0 = (k / n_seg) * 4.0
            u1 = ((k + 1) / n_seg) * 4.0
            v0 = j / (len(profile) - 1)
            v1 = (j + 1) / (len(profile) - 1)
            for loop, uv_co in zip(f.loops, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]):
                loop[uv].uv = uv_co

    # Open barrel only (no solid dark cap behind the spokes): the lip
    # ring, rim-coloured barrel and rotor stay visible between spokes.
    _add_cyl(bm_w, (side_sign * (width * 0.08), 0.0, 0.0), rim_r * 0.94, rim_r * 0.94, width * 0.52, mat_idx["rim"], segments=28, axis="X", cap_ends=False)
    _add_cyl(bm_w, (side_sign * (width * 0.44), 0.0, 0.0), rim_r * 1.02, rim_r * 1.02, 0.055, mat_idx["chrome"], segments=28, axis="X", cap_ends=False)
    _add_cyl(bm_w, (side_sign * (width * 0.28), 0.0, 0.0), rim_r * 0.88, rim_r * 0.88, 0.02, mat_idx["rim"], segments=24, axis="X", cap_ends=False)

    # Cross-drilled brake rotor with planar [0..1] UVs clearly visible behind spokes
    disc_faces = _add_cyl(bm_w, (side_sign * (width * 0.30), 0.0, 0.0), rim_r * 0.72, rim_r * 0.72, 0.032, mat_idx["disc"], segments=24, axis="X")
    for f in disc_faces:
        if f.is_valid:
            for loop in f.loops:
                co = loop.vert.co
                loop[uv].uv = (co.y / (rim_r * 1.44) + 0.5, co.z / (rim_r * 1.44) + 0.5)

    # v3: sidewall rings + valve stem, then spokes from blueprint fields.
    _add_cyl(bm_w, (side_sign * (width * 0.34), 0.0, 0.0), rim_r * 0.92, rim_r * 0.92, 0.012, mat_idx["tire"], segments=24, axis="X", cap_ends=False)
    _add_cyl(bm_w, (side_sign * (width * 0.44), rim_r * 0.78, 0.0), 0.011, 0.011, width * 0.16, mat_idx["chrome"], segments=6, axis="X")

    n_spokes = int(bp.get("spoke_count", 5)) if bp is not None else 5
    dish = float(bp.get("dish_depth", 0.05)) if bp is not None else 0.05
    # Few spokes: thick, widely spaced. Many: thin split spokes.
    # dish_depth visibly insets the spoke plane behind the lip ring.
    spoke_w = 0.052 if n_spokes <= 6 else (0.038 if n_spokes <= 8 else 0.028)
    spoke_x = side_sign * max(width * 0.18, width * 0.42 - dish * 0.35)
    for k in range(n_spokes):
        ang = (k / n_spokes) * math.pi * 2.0
        _add_box(bm_w, (spoke_x, math.cos(ang) * rim_r * 0.52, math.sin(ang) * rim_r * 0.52), (0.040, rim_r * 0.96, spoke_w), mat_idx["rim"], rot_xyz=(ang, 0.0, 0.0), bevel=0.005)
    # Hub ring at the spoke plane makes the dish step readable.
    _add_cyl(bm_w, (spoke_x, 0.0, 0.0), rim_r * 0.22, rim_r * 0.22, 0.036, mat_idx["rim"], segments=16, axis="X")
    for k in range(5):
        ang = (k / 5.0) * math.pi * 2.0
        _add_cyl(bm_w, (side_sign * (width * 0.46), math.cos(ang) * rim_r * 0.24, math.sin(ang) * rim_r * 0.24), 0.015, 0.015, 0.022, mat_idx["chrome"], segments=6, axis="X")
    _add_cyl(bm_w, (side_sign * (width * 0.46), 0.0, 0.0), rim_r * 0.15, rim_r * 0.13, 0.034, mat_idx["chrome"], segments=12, axis="X")

    mesh_w = bpy.data.meshes.new(f"Wheel_{suffix}_Mesh")
    bm_w.to_mesh(mesh_w)
    bm_w.free()
    for m in mats_list:
        mesh_w.materials.append(m)
    obj_w = bpy.data.objects.new(f"Wheel_{suffix}", mesh_w)
    obj_w.location = pos
    obj_w.parent = parent
    bpy.context.collection.objects.link(obj_w)

    # v3: caliper clamps at different angles front (inboard) vs rear.
    bm_c = bmesh.new()
    if suffix[0] == "F":
        _add_box(bm_c, (side_sign * (width * 0.26), radius * 0.38, radius * 0.16), (0.075, 0.125, 0.185), mat_idx["caliper"], rot_xyz=(-0.45, 0.0, 0.0), bevel=0.016)
    else:
        _add_box(bm_c, (side_sign * (width * 0.26), radius * 0.30, radius * 0.18), (0.075, 0.125, 0.185), mat_idx["caliper"], rot_xyz=(0.45, 0.0, 0.0), bevel=0.016)
    mesh_c = bpy.data.meshes.new(f"Caliper_{suffix}_Mesh")
    bm_c.to_mesh(mesh_c)
    bm_c.free()
    for m in mats_list:
        mesh_c.materials.append(m)
    obj_c = bpy.data.objects.new(f"Caliper_{suffix}", mesh_c)
    obj_c.location = pos
    obj_c.parent = parent
    bpy.context.collection.objects.link(obj_c)


def build_single_car(bp: Dict[str, Any]) -> None:
    _clear_scene()
    mats_dict = _build_materials(bp)
    mat_order = [
        "primary", "hood_primary", "secondary", "trim", "grille", "chrome", "glass", "interior", "engine_bay",
        "lens", "headlight", "taillight", "brakelight", "turn", "plate",
        "tire", "rim", "disc", "caliper", "valvecover",
    ]
    mats_list = [mats_dict[k] for k in mat_order]
    mat_idx = {k: i for i, k in enumerate(mat_order)}

    root = bpy.data.objects.new(bp["id"], None)
    bpy.context.collection.objects.link(root)

    half_len = bp["length"] * 0.5
    y_front, y_rear = -half_len, half_len
    f_axle = y_front + bp["front_overhang"]
    r_axle = f_axle + bp["wheelbase"]
    wr, ww = bp["wheel_radius"], bp["wheel_width"]
    track_half = bp["width"] * 0.5 + bp.get("fender_flare", 0.045) * 0.52 - ww * 0.46

    body_shell = _build_subsurf_body(bp, mats_list, mat_idx, y_front, y_rear)
    bpy.context.view_layer.update()

    bm_det = _build_details_bmesh(bp, body_shell, mat_idx, y_front, y_rear)
    det_mesh = bpy.data.meshes.new(f"{bp['id']}_Details_Mesh")
    bm_det.to_mesh(det_mesh)
    bm_det.free()
    for m in mats_list:
        det_mesh.materials.append(m)
    det_obj = bpy.data.objects.new("BodyDetails", det_mesh)
    bpy.context.collection.objects.link(det_obj)

    # Join crisp hardware onto Body so Unity receives Body + separate FactoryWing + 4 Wheels + 4 Calipers
    bpy.ops.object.select_all(action="DESELECT")
    body_shell.select_set(True)
    det_obj.select_set(True)
    bpy.context.view_layer.objects.active = body_shell
    bpy.ops.object.join()
    body_shell.parent = root

    wing_obj = _build_factory_wing_obj(bp, mats_list, mat_idx, y_rear)
    if wing_obj is not None:
        wing_obj.parent = root

    for suffix, pos, side_sign in [
        ("FL", Vector((track_half, f_axle, wr)), 1.0),
        ("FR", Vector((-track_half, f_axle, wr)), -1.0),
        ("RL", Vector((track_half, r_axle, wr)), 1.0),
        ("RR", Vector((-track_half, r_axle, wr)), -1.0),
    ]:
        _create_wheel_and_caliper(suffix, pos, wr, ww, bp["rim_style"], mats_list, mat_idx, side_sign, root, bp)

    _ensure_dir(BLEND_OUT_DIR)
    _ensure_dir(FBX_OUT_DIR)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_OUT_DIR, f"{bp['id']}.blend"))

    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(FBX_OUT_DIR, f"{bp['id']}.fbx"),
        use_selection=True, axis_forward="-Z", axis_up="Y",
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
        mesh_smooth_type="FACE", use_tspace=True, add_leaf_bones=False,
    )


def _selected_blueprints() -> List[Dict[str, Any]]:
    # WGMT_CAR_FILTER=nissan_skyline_r34,subaru_impreza_gc8 builds only those.
    raw = os.environ.get("WGMT_CAR_FILTER", "").strip()
    if not raw:
        return CAR_BLUEPRINTS
    wanted = {s.strip() for s in raw.split(",") if s.strip()}
    return [bp for bp in CAR_BLUEPRINTS if bp["id"] in wanted]


def main() -> None:
    selected = _selected_blueprints()
    count = 0
    for bp in selected:
        build_single_car(bp)
        count += 1
        print(f"[WGMT-CAR-V2] ({count}/{len(selected)}) {bp['id']}")
    print(f"[WGMT-CAR-V2] DONE total={count}")


if __name__ == "__main__":
    main()
