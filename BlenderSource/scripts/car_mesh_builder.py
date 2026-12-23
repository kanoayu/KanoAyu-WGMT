"""High-craft procedural Blender 5.3 vehicle generator for KanoAyu WGMT.

Important Blender 5.3 Japanese-locale safety:
- Always find Principled BSDF by node.bl_idname == 'ShaderNodeBsdfPrincipled'
  instead of nodes['Principled BSDF'].
- Forward axis in Blender is -Y, Up is +Z, tire bottom sits at Z = 0.0.
- FBX export uses axis_forward='-Z', axis_up='Y' so Unity receives +Z forward, +Y up.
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


def _make_mat(
    name: str,
    color: Tuple[float, float, float, float],
    metallic: float = 0.0,
    roughness: float = 0.4,
    coat: float = 0.0,
    coat_rough: float = 0.08,
    transmission: float = 0.0,
    alpha: float = 1.0,
    emission: Tuple[float, float, float, float] = (0.0, 0.0, 0.0, 1.0),
    emission_strength: float = 0.0,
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
    if "Transmission Weight" in bsdf.inputs:
        bsdf.inputs["Transmission Weight"].default_value = transmission
    if "Alpha" in bsdf.inputs:
        bsdf.inputs["Alpha"].default_value = alpha
    if "Emission Color" in bsdf.inputs:
        bsdf.inputs["Emission Color"].default_value = emission
    if "Emission Strength" in bsdf.inputs:
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def _build_materials(bp: Dict[str, Any]) -> Dict[str, bpy.types.Material]:
    return {
        "primary": _make_mat(
            "Mat_BodyPrimary",
            bp["primary"],
            metallic=bp.get("metallic", 0.5),
            roughness=bp.get("roughness", 0.18),
            coat=1.0,
            coat_rough=0.06,
        ),
        "secondary": _make_mat(
            "Mat_BodySecondary",
            bp["secondary"],
            metallic=0.38 if bp.get("two_tone") in ("gtr_stripes", "dtm_stripe") else 0.18,
            roughness=0.22 if bp.get("two_tone") in ("gtr_stripes", "dtm_stripe") else 0.36,
            coat=0.85 if bp.get("two_tone") in ("gtr_stripes", "dtm_stripe", "carbon_roof", "black_canopy") else 0.3,
            coat_rough=0.10,
        ),
        "trim": _make_mat("Mat_BlackTrim", (0.045, 0.048, 0.056, 1.0), metallic=0.12, roughness=0.52),
        "chrome": _make_mat("Mat_Chrome", (0.86, 0.88, 0.92, 1.0), metallic=0.98, roughness=0.09),
        "glass": _make_mat(
            "Mat_Glass",
            (0.03, 0.05, 0.085, 1.0),
            metallic=0.35,
            roughness=0.04,
            coat=1.0,
            coat_rough=0.015,
            transmission=0.0,
        ),
        "interior": _make_mat("Mat_Interior", (0.055, 0.058, 0.065, 1.0), metallic=0.0, roughness=0.78),
        "lens": _make_mat(
            "Mat_HeadlightLens",
            (0.82, 0.88, 0.96, 1.0),
            metallic=0.15,
            roughness=0.06,
            coat=1.0,
            transmission=0.55,
        ),
        "headlight": _make_mat(
            "Mat_HeadlightGlow",
            (0.95, 0.97, 1.0, 1.0),
            roughness=0.1,
            emission=(0.92, 0.96, 1.0, 1.0),
            emission_strength=10.0,
        ),
        "taillight": _make_mat(
            "Mat_TaillightGlow",
            (0.75, 0.04, 0.05, 1.0),
            roughness=0.15,
            emission=(1.0, 0.08, 0.06, 1.0),
            emission_strength=5.0,
        ),
        "brakelight": _make_mat(
            "Mat_BrakelightGlow",
            (0.95, 0.08, 0.06, 1.0),
            roughness=0.15,
            emission=(1.0, 0.12, 0.04, 1.0),
            emission_strength=6.5,
        ),
        "turn": _make_mat(
            "Mat_TurnSignal",
            (0.95, 0.48, 0.05, 1.0),
            roughness=0.22,
            emission=(1.0, 0.50, 0.05, 1.0),
            emission_strength=2.2,
        ),
        "tire": _make_mat("Mat_TireRubber", (0.045, 0.045, 0.05, 1.0), metallic=0.0, roughness=0.80),
        "rim": _make_mat(
            "Mat_WheelRim",
            bp.get("rim", (0.78, 0.80, 0.84, 1.0)),
            metallic=0.88,
            roughness=0.22,
            coat=0.45,
        ),
        "disc": _make_mat("Mat_BrakeDisc", (0.48, 0.50, 0.54, 1.0), metallic=0.92, roughness=0.34),
        "caliper": _make_mat(
            "Mat_BrakeCaliper",
            bp.get("caliper", (0.8, 0.1, 0.1, 1.0)),
            metallic=0.45,
            roughness=0.28,
            coat=0.6,
        ),
    }


def _assign_mat_index(bm: bmesh.types.BMesh, faces: List[bmesh.types.BMFace], mat_idx: int) -> None:
    for f in faces:
        if f.is_valid:
            f.material_index = mat_idx
            f.smooth = True


def _add_box(
    bm: bmesh.types.BMesh,
    center: Tuple[float, float, float],
    size: Tuple[float, float, float],
    mat_idx: int,
    rot_xyz: Tuple[float, float, float] = (0.0, 0.0, 0.0),
    bevel: float = 0.0,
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
    if bevel > 0.0:
        b_ret = bmesh.ops.bevel(
            bm,
            geom=edges,
            offset=bevel,
            segments=2,
            affect="EDGES",
            clamp_overlap=True,
        )
        faces = list({f for f in faces + b_ret.get("faces", []) if f.is_valid})
    _assign_mat_index(bm, faces, mat_idx)
    return faces


def _add_cyl(
    bm: bmesh.types.BMesh,
    center: Tuple[float, float, float],
    radius: float,
    depth: float,
    mat_idx: int,
    segments: int = 18,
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
        bm,
        cap_ends=cap_ends,
        cap_tris=False,
        segments=segments,
        radius1=radius,
        radius2=radius,
        depth=depth,
        matrix=mat,
    )
    verts = ret["verts"]
    faces = list({f for v in verts for f in v.link_faces})
    _assign_mat_index(bm, faces, mat_idx)
    return faces


def _sample_profile(bp: Dict[str, Any], y_front: float, y_rear: float) -> Tuple[List[float], List[Dict[str, float]]]:
    """Compute sculpted longitudinal cross-section stations from nose (-Y) to tail (+Y)."""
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
    flare = bp.get("fender_flare", 0.04)
    sil = bp["silhouette"]

    cab_f = bp["cabin_front"]
    cab_rf = bp["cabin_roof_front"]
    cab_rr = bp["cabin_roof_rear"]
    cab_r = bp["cabin_rear"]

    # High-resolution Y stations including exact wheel-arch samples
    raw_ys = [
        y_front,
        y_front + 0.06,
        y_front + 0.18,
        y_front + 0.36,
        f_axle - wr * 1.18,
        f_axle - wr * 0.65,
        f_axle,
        f_axle + wr * 0.65,
        f_axle + wr * 1.18,
        cab_f,
        cab_f * 0.5 + cab_rf * 0.5,
        cab_rf,
        cab_rf + (cab_rr - cab_rf) * 0.25,
        cab_rf + (cab_rr - cab_rf) * 0.55,
        cab_rr,
        (cab_rr + cab_r) * 0.5,
        cab_r,
        r_axle - wr * 1.18,
        r_axle - wr * 0.65,
        r_axle,
        r_axle + wr * 0.65,
        r_axle + wr * 1.18,
        y_rear - 0.34,
        y_rear - 0.14,
        y_rear - 0.04,
        y_rear,
    ]
    ys = sorted(set(round(max(y_front, min(y_rear, v)), 4) for v in raw_ys))

    stations: List[Dict[str, float]] = []
    is_exotic = sil in ("f40_wedge", "f50_barchetta", "f1_nose_hyper", "laferrari_hyper", "bb_tribute_coupe", "f80_visor_hyper")
    is_open = bool(bp.get("open_top", False))

    for y in ys:
        t_all = (y - y_front) / max(0.01, y_rear - y_front)

        # Base width envelope (tapers smoothly at nose and tail)
        w = half_w
        if y < f_axle - wr * 0.8:
            tn = (y - y_front) / max(0.05, (f_axle - wr * 0.8) - y_front)
            tip_scale = 0.78 if sil in ("f1_nose_hyper", "laferrari_hyper", "micro_beetle") else 0.86
            w *= tip_scale + (1.0 - tip_scale) * math.sin(min(1.0, max(0.0, tn)) * math.pi * 0.5) ** 0.75
        elif y > r_axle + wr * 0.8:
            tr = (y_rear - y) / max(0.05, y_rear - (r_axle + wr * 0.8))
            tip_scale = 0.82 if sil == "micro_beetle" else 0.90
            w *= tip_scale + (1.0 - tip_scale) * math.sin(min(1.0, max(0.0, tr)) * math.pi * 0.5) ** 0.72

        # Muscular fender flare bulge around front and rear axles
        d_fa = abs(y - f_axle) / (wr * 1.45)
        d_ra = abs(y - r_axle) / (wr * 1.45)
        arch_bulge = 0.0
        if d_fa < 1.0:
            arch_bulge = max(arch_bulge, flare * (0.5 + 0.5 * math.cos(d_fa * math.pi)))
        if d_ra < 1.0:
            arch_bulge = max(arch_bulge, flare * 1.25 * (0.5 + 0.5 * math.cos(d_ra * math.pi)))

        # Side waist pinch for hypercars & curvy 90s coupes
        if is_exotic and f_axle + wr < y < r_axle - wr * 1.05:
            tm = (y - (f_axle + wr)) / max(0.1, (r_axle - wr * 1.05) - (f_axle + wr))
            w -= 0.08 * math.sin(tm * math.pi)
        elif sil in ("organic_coupe", "gt_fastback") and f_axle + wr * 1.1 < y < r_axle - wr * 1.1:
            tm = (y - (f_axle + wr * 1.1)) / max(0.1, (r_axle - wr * 1.1) - (f_axle + wr * 1.1))
            w -= 0.032 * math.sin(tm * math.pi)

        # Lower sill height rises cleanly around wheel arches to form real wheel wells
        z_bot = gc
        if y < y_front + 0.14:
            z_bot += 0.03 * (1.0 - (y - y_front) / 0.14)
        elif y > y_rear - 0.18:
            z_bot += 0.05 * ((y - (y_rear - 0.18)) / 0.18)

        # Sculpted wheel arch cutout lift — clear upper tire rim cleanly without spiking above beltline
        arch_cut = 0.0
        if abs(y - f_axle) < wr * 1.12:
            ang = abs(y - f_axle) / (wr * 1.12)
            arch_cut = max(arch_cut, math.sqrt(max(0.0, 1.0 - ang * ang)) * (wr * 1.55))
        if abs(y - r_axle) < wr * 1.12:
            ang = abs(y - r_axle) / (wr * 1.12)
            arch_cut = max(arch_cut, math.sqrt(max(0.0, 1.0 - ang * ang)) * (wr * 1.55))

        # Beltline height curve
        if y < cab_f:
            t = (y - y_front) / max(0.05, cab_f - y_front)
            if sil == "micro_beetle":
                z_belt = nose + (belt - nose) * (t ** 0.55)
            elif is_exotic:
                z_belt = nose + (belt - nose) * (t ** 0.72)
            else:
                z_belt = nose + (belt - nose) * (t ** 0.62)
        elif y <= cab_r:
            t = (y - cab_f) / max(0.05, cab_r - cab_f)
            z_belt = belt + (tail - belt) * (t ** 1.1)
        else:
            t = (y - cab_r) / max(0.05, y_rear - cab_r)
            z_belt = tail - 0.03 * t

        # Nose tip drop for rounded bumper curvature
        if y < y_front + 0.10:
            z_belt -= 0.09 * (1.0 - (y - y_front) / 0.10) ** 1.4
        if y > y_rear - 0.08:
            z_belt -= 0.05 * ((y - (y_rear - 0.08)) / 0.08) ** 1.4

        # Haunch curve over rear wheel arches on coupes / hypercars
        if abs(y - f_axle) < wr * 1.25 and is_exotic:
            da = abs(y - f_axle) / (wr * 1.25)
            z_belt += 0.075 * (0.5 + 0.5 * math.cos(da * math.pi))
        if abs(y - r_axle) < wr * 1.35 and (is_exotic or sil in ("gt_fastback", "organic_coupe")):
            da = abs(y - r_axle) / (wr * 1.35)
            z_belt += 0.045 * (0.5 + 0.5 * math.cos(da * math.pi))

        # Roof / greenhouse top height & inward tumblehome width
        cab_w_ratio = 0.74 if not is_exotic else 0.66
        if sil in ("wagon", "sedan", "kei_fastback", "shooting_brake"):
            cab_w_ratio = 0.78
        elif sil == "micro_beetle":
            cab_w_ratio = 0.72

        if y < cab_f:
            z_top = z_belt + (0.04 if not is_exotic else 0.02)
            top_w = (w + arch_bulge) * 0.88
            in_cabin = 0.0
        elif y < cab_rf:
            tc = (y - cab_f) / max(0.05, cab_rf - cab_f)
            tc_s = math.sin(tc * math.pi * 0.5) if sil == "micro_beetle" else tc
            z_top = z_belt + (roof - z_belt) * tc_s
            top_w = (w * 0.90) * (1.0 - tc) + (w * cab_w_ratio) * tc
            in_cabin = 1.0 if not is_open else 0.85
        elif y <= cab_rr:
            tc = (y - cab_rf) / max(0.05, cab_rr - cab_rf)
            crown = math.sin(tc * math.pi) * (0.06 if sil == "micro_beetle" else 0.022)
            z_top = (belt + 0.04) if (is_open and y > cab_rf + 0.14) else (roof + crown)
            if sil == "wagon" or sil == "shooting_brake":
                z_top -= 0.04 * tc * tc
            top_w = w * cab_w_ratio
            in_cabin = 1.0
        elif y <= cab_r:
            tc = (y - cab_rr) / max(0.05, cab_r - cab_rr)
            if sil == "micro_beetle":
                tc_s = 1.0 - math.sin(tc * math.pi * 0.5)
            elif sil in ("f40_wedge", "f50_barchetta", "f1_nose_hyper", "laferrari_hyper", "f80_visor_hyper"):
                tc_s = (1.0 - tc) ** 0.75
            else:
                tc_s = 1.0 - tc
            deck_ref = belt + 0.04 if is_open else roof
            z_top = z_belt + (deck_ref - z_belt) * tc_s
            top_w = (w * cab_w_ratio) * (1.0 - tc) + (w * 0.86) * tc
            in_cabin = 0.75 if sil not in ("f40_wedge", "f50_barchetta") else 0.35
        else:
            z_top = z_belt + 0.015
            top_w = w * 0.88
            in_cabin = 0.0

        # Keep hood center crown slightly higher than fender bevel
        hood_crown = 0.0
        if y < cab_f and not is_exotic:
            hood_crown = 0.025 * math.sin(min(1.0, (y - y_front) / max(0.1, cab_f - y_front)) * math.pi)

        stations.append({
            "y": y,
            "w_low": w + arch_bulge * 0.65,
            "w_mid": w + arch_bulge,
            "w_belt": w * 0.94 + arch_bulge * 0.55,
            "w_top": top_w,
            "z_bot": z_bot,
            "z_arch": max(z_bot, min(z_belt - 0.14, arch_cut)),
            "z_mid": max(z_bot + 0.14, min(z_belt - 0.07, max(arch_cut + 0.02, z_belt * 0.56 + z_bot * 0.44))),
            "z_belt": z_belt,
            "z_top": max(z_belt + 0.01, z_top),
            "hood_crown": hood_crown,
            "in_cabin": in_cabin,
            "t_all": t_all,
        })

    return ys, stations


def _build_body_shell(
    bm: bmesh.types.BMesh,
    bp: Dict[str, Any],
    mats: Dict[str, int],
    y_front: float,
    y_rear: float,
) -> None:
    """Loft a multi-station symmetrical contoured vehicle shell."""
    _, stations = _sample_profile(bp, y_front, y_rear)
    two_tone = bp.get("two_tone", "")
    is_open = bool(bp.get("open_top", False))

    rings: List[List[bmesh.types.BMVert]] = []
    # Cross-section ring (counter-clockwise looking from rear +Y toward front -Y):
    # 0: underbody center, 1: right lower sill, 2: right mid flank, 3: right shoulder/belt,
    # 4: right roof/hood edge, 5: center top, 6: left roof/hood edge,
    # 7: left shoulder/belt, 8: left mid flank, 9: left lower sill
    for st in stations:
        y = st["y"]
        z_bot = st["z_bot"]
        z_sill = max(z_bot + 0.015, st["z_arch"])
        z_mid = max(z_sill + 0.04, st["z_mid"])
        z_belt = max(z_mid + 0.05, st["z_belt"])
        z_top = max(z_belt + 0.01, st["z_top"])
        z_c_top = z_top + st["hood_crown"]
        if is_open and st["y"] > bp["cabin_roof_front"] + 0.06 and st["y"] < bp["cabin_roof_rear"] - 0.05:
            z_c_top = bp["belt_height"] - 0.24
            z_top = bp["belt_height"] - 0.02

        wl = st["w_low"] * 0.94
        wm = st["w_mid"]
        wb = st["w_belt"]
        wt = st["w_top"]

        pts = [
            Vector((0.0, y, z_bot)),
            Vector((-wl, y, z_sill)),
            Vector((-wm, y, z_mid)),
            Vector((-wb, y, z_belt)),
            Vector((-wt, y, z_top)),
            Vector((0.0, y, z_c_top)),
            Vector((wt, y, z_top)),
            Vector((wb, y, z_belt)),
            Vector((wm, y, z_mid)),
            Vector((wl, y, z_sill)),
        ]
        rings.append([bm.verts.new(p) for p in pts])

    n_ring = len(rings[0])
    for i in range(len(rings) - 1):
        r0 = rings[i]
        r1 = rings[i + 1]
        st0 = stations[i]
        st1 = stations[i + 1]
        y_mid = (st0["y"] + st1["y"]) * 0.5

        for j in range(n_ring):
            jn = (j + 1) % n_ring
            try:
                f = bm.faces.new((r0[j], r0[jn], r1[jn], r1[j]))
            except ValueError:
                continue

            f.smooth = True
            # Assign material slot per panel zone
            is_under = j in (0, 9)
            is_lower_flank = j in (1, 8)
            is_greenhouse_side = j in (3, 6)
            is_top_center = j in (4, 5)

            if is_under:
                f.material_index = mats["trim"]
            elif two_tone in ("panda_lower", "boxer_lower") and is_lower_flank:
                f.material_index = mats["secondary"]
            elif two_tone == "black_canopy" and (is_greenhouse_side or is_top_center):
                if bp["cabin_front"] - 0.04 <= y_mid <= bp["cabin_rear"] + 0.04:
                    f.material_index = mats["glass"] if is_greenhouse_side and not is_open else mats["secondary"]
                else:
                    f.material_index = mats["primary"]
            elif two_tone == "carbon_roof" and is_top_center and bp["cabin_roof_front"] <= y_mid <= bp["cabin_roof_rear"]:
                f.material_index = mats["secondary"]
            elif is_greenhouse_side and (bp["cabin_front"] + 0.04 <= y_mid <= bp["cabin_rear"] - 0.06) and not is_open:
                f.material_index = mats["glass"]
            elif is_top_center and (bp["cabin_front"] + 0.04 <= y_mid <= bp["cabin_roof_front"] + 0.04):
                f.material_index = mats["glass"]
            elif is_top_center and (bp["cabin_roof_rear"] - 0.04 <= y_mid <= bp["cabin_rear"] - 0.06):
                if bp.get("silhouette") in ("f40_wedge", "f50_barchetta", "f1_nose_hyper", "laferrari_hyper", "f80_visor_hyper"):
                    f.material_index = mats["trim"]
                elif is_open:
                    f.material_index = mats["interior"]
                else:
                    f.material_index = mats["glass"]
            elif is_open and is_top_center and bp["cabin_roof_front"] <= y_mid <= bp["cabin_roof_rear"]:
                f.material_index = mats["interior"]
            else:
                f.material_index = mats["primary"]

    # Cap front nose and rear tail cleanly
    try:
        f_front = bm.faces.new(rings[0][::-1])
        f_front.material_index = mats["trim"] if bp.get("satin_bumpers") else mats["primary"]
        f_front.smooth = True
    except ValueError:
        pass
    try:
        f_rear = bm.faces.new(rings[-1])
        f_rear.material_index = mats["trim"] if bp.get("satin_bumpers") else mats["primary"]
        f_rear.smooth = True
    except ValueError:
        pass


def _build_wheelhouses(bm: bmesh.types.BMesh, bp: Dict[str, Any], mats: Dict[str, int], f_axle: float, r_axle: float) -> None:
    """Create dark inner wheel-well backing walls INSIDE the tires so rims & calipers stay crisp."""
    wr = bp["wheel_radius"]
    half_w = bp["width"] * 0.5
    depth = 0.06
    for ay in (f_axle, r_axle):
        for sx in (-1.0, 1.0):
            # Placed well inboard of the tire center so it never clips outside the wheel
            cx = sx * (half_w - bp["wheel_width"] - 0.09)
            _add_cyl(bm, (cx, ay, wr), wr * 1.04, depth, mats["trim"], segments=18, axis="X")


def _build_interior(bm: bmesh.types.BMesh, bp: Dict[str, Any], mats: Dict[str, int]) -> None:
    """Add visible bucket seats, dashboard, steering wheel, and optional rollcage."""
    zc = bp["ground_clearance"] + 0.24
    seat_y = (bp["cabin_roof_front"] + bp["cabin_roof_rear"]) * 0.42
    half_w = bp["width"] * 0.5
    for sx in (-1.0, 1.0):
        # Bucket seat base & backrest
        _add_box(bm, (sx * half_w * 0.36, seat_y, zc), (0.38, 0.46, 0.14), mats["interior"], bevel=0.02)
        _add_box(
            bm,
            (sx * half_w * 0.36, seat_y + 0.18, zc + 0.30),
            (0.36, 0.11, 0.54),
            mats["interior"],
            rot_xyz=(-0.22, 0.0, 0.0),
            bevel=0.02,
        )
    # Dashboard & steering wheel (RHD for Japanese cars, LHD for European/DMC)
    dash_y = bp["cabin_front"] + 0.32
    _add_box(bm, (0.0, dash_y, zc + 0.32), (bp["width"] * 0.72, 0.38, 0.22), mats["interior"], bevel=0.03)
    steer_x = -half_w * 0.35 if bp["make"] in ("PLEIADES", "NISSEI", "MATSUKAZE", "TOYOKAZE") else half_w * 0.35
    _add_cyl(bm, (steer_x, dash_y + 0.24, zc + 0.34), 0.145, 0.035, mats["trim"], segments=16, axis="Y")

    # Side window pillar dividers (A/B/C pillars) for crisp realistic greenhouse!
    for sx in (-1.0, 1.0):
        px = sx * (bp["width"] * 0.425)
        b_y = (bp["cabin_roof_front"] + bp["cabin_roof_rear"]) * 0.46
        p_h = max(0.24, bp["roof_height"] - bp["belt_height"])
        p_z = bp["belt_height"] + p_h * 0.5
        if not bp.get("open_top"):
            _add_box(bm, (px, b_y, p_z), (0.045, 0.085, p_h), mats["trim"], rot_xyz=(0.0, sx * 0.30, 0.0))

    # Open-top roll hoops for ND Roadster / F50
    if bp.get("open_top"):
        for sx in (-1.0, 1.0):
            _add_cyl(bm, (sx * half_w * 0.36, seat_y + 0.32, bp["belt_height"] + 0.14), 0.15, 0.07, mats["trim"], segments=14, axis="Y")

    # Rollcage bars for E46 M3 GTR / DTM
    if bp.get("rollcage"):
        for sx in (-1.0, 1.0):
            _add_cyl(bm, (sx * half_w * 0.50, seat_y + 0.35, bp["roof_height"] - 0.30), 0.024, 0.65, mats["chrome"], segments=8, axis="Z")
        _add_cyl(bm, (0.0, seat_y + 0.35, bp["roof_height"] - 0.14), 0.024, bp["width"] * 0.62, mats["chrome"], segments=8, axis="X")


def _build_side_mirrors(bm: bmesh.types.BMesh, bp: Dict[str, Any], mats: Dict[str, int]) -> None:
    half_w = bp["width"] * 0.5
    my = bp["cabin_front"] + 0.24
    mz = bp["belt_height"] + 0.07
    mirror_mat = mats["secondary"] if bp.get("two_tone") in ("black_canopy", "carbon_roof") else mats["primary"]
    for sx in (-1.0, 1.0):
        _add_box(bm, (sx * (half_w + 0.04), my, mz - 0.03), (0.09, 0.06, 0.035), mats["trim"], bevel=0.008)
        _add_box(bm, (sx * (half_w + 0.10), my + 0.02, mz), (0.13, 0.10, 0.085), mirror_mat, bevel=0.02)


def _build_front_fascia(bm: bmesh.types.BMesh, bp: Dict[str, Any], mats: Dict[str, int], y_front: float) -> None:
    """Signature motif-accurate headlights, grilles, splitters, intercoolers & fog lamps."""
    hw = bp["width"] * 0.5
    nh = bp["nose_height"]
    gc = bp["ground_clearance"]
    style = bp["front_style"]

    # Front chin / splitter
    if bp.get("front_splitter") or bp["silhouette"] in ("super_coupe", "f40_wedge", "f50_barchetta", "f1_nose_hyper", "laferrari_hyper", "f80_visor_hyper", "gt_race_widebody"):
        ext = 0.09 if bp.get("front_splitter") else 0.045
        _add_box(bm, (0.0, y_front - ext * 0.4, gc + 0.025), (bp["width"] * 0.96, 0.24 + ext, 0.035), mats["trim"], bevel=0.01)

    # Exposed front-mount intercooler for Skyline GT-R / tuned legends
    if bp.get("intercooler"):
        _add_box(bm, (0.0, y_front - 0.012, gc + 0.18), (hw * 0.92, 0.06, 0.19), mats["chrome"], bevel=0.006)
        _add_box(bm, (0.0, y_front + 0.015, gc + 0.18), (hw * 1.05, 0.05, 0.21), mats["trim"])

    # Classic chrome bumperettes (Subaru 360)
    if bp.get("chrome_bumpers"):
        _add_box(bm, (0.0, y_front - 0.04, gc + 0.17), (bp["width"] * 0.92, 0.09, 0.075), mats["chrome"], bevel=0.025)

    # Satin dark front bumper fascia (DeLorean)
    if bp.get("satin_bumpers"):
        _add_box(bm, (0.0, y_front + 0.01, gc + 0.19), (bp["width"] * 0.96, 0.16, 0.22), mats["trim"], bevel=0.03)

    # Specific iconic headlight & grille signatures
    if style == "f80_visor":
        # Unmistakable black horizontal Daytona-style visor across front nose
        _add_box(bm, (0.0, y_front + 0.03, nh - 0.04), (bp["width"] * 0.90, 0.15, 0.115), mats["trim"], bevel=0.015)
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.68, y_front - 0.025, nh - 0.04), (hw * 0.26, 0.05, 0.035), mats["headlight"], bevel=0.006)
        _add_box(bm, (0.0, y_front + 0.01, gc + 0.13), (hw * 1.48, 0.08, 0.12), mats["trim"])

    elif style in ("alfa_scudetto_rect", "alfa_6eye"):
        # Iconic inverted triangular Alfa Scudetto V-shield grille
        _add_box(bm, (0.0, y_front - 0.015, nh - 0.16), (0.28, 0.06, 0.26), mats["chrome"], rot_xyz=(0.12, 0.0, 0.0), bevel=0.015)
        _add_box(bm, (0.0, y_front - 0.022, nh - 0.16), (0.22, 0.045, 0.22), mats["trim"], rot_xyz=(0.12, 0.0, 0.0))
        if style == "alfa_6eye":
            # Brera / 159 unmistakable triple round projector eyes per side
            for sx in (-1.0, 1.0):
                _add_box(bm, (sx * hw * 0.62, y_front + 0.015, nh - 0.07), (hw * 0.42, 0.09, 0.11), mats["trim"], bevel=0.015)
                for k in range(3):
                    lx = sx * (hw * 0.46 + k * 0.105)
                    _add_cyl(bm, (lx, y_front - 0.02, nh - 0.07), 0.036, 0.04, mats["headlight"], segments=12, axis="Y")
        else:
            for sx in (-1.0, 1.0):
                _add_box(bm, (sx * hw * 0.60, y_front - 0.01, nh - 0.09), (hw * 0.34, 0.06, 0.095), mats["headlight"], bevel=0.01)
                _add_box(bm, (sx * hw * 0.80, y_front - 0.008, nh - 0.09), (0.08, 0.06, 0.09), mats["turn"], bevel=0.008)

    elif style in ("bmw_kidney_e46", "bmw_kidney_e92"):
        # Twin kidney grille + angel-eye quad headlamps
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * 0.16, y_front - 0.018, nh - 0.11), (0.23, 0.055, 0.155), mats["chrome"], bevel=0.02)
            _add_box(bm, (sx * 0.16, y_front - 0.025, nh - 0.11), (0.185, 0.045, 0.12), mats["trim"], bevel=0.01)
            hl_z = nh - 0.085
            _add_box(bm, (sx * hw * 0.65, y_front + 0.01, hl_z), (hw * 0.36, 0.08, 0.11), mats["trim"], bevel=0.015)
            _add_cyl(bm, (sx * (hw * 0.56), y_front - 0.02, hl_z), 0.038, 0.04, mats["headlight"], segments=12, axis="Y")
            _add_cyl(bm, (sx * (hw * 0.72), y_front - 0.02, hl_z), 0.038, 0.04, mats["headlight"], segments=12, axis="Y")
        _add_box(bm, (0.0, y_front + 0.01, gc + 0.15), (hw * 1.15, 0.06, 0.15), mats["trim"])

    elif style == "dmc_quadrect":
        # Quad recessed rectangular DeLorean headlamps + central black grille
        _add_box(bm, (0.0, y_front - 0.01, nh - 0.09), (bp["width"] * 0.88, 0.08, 0.115), mats["trim"], bevel=0.008)
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.52, y_front - 0.028, nh - 0.09), (0.16, 0.04, 0.085), mats["headlight"], bevel=0.005)
            _add_box(bm, (sx * hw * 0.73, y_front - 0.028, nh - 0.09), (0.16, 0.04, 0.085), mats["headlight"], bevel=0.005)

    elif style == "bugeye_chrome":
        # Subaru 360 proud chrome-ring round bug-eye lamps
        for sx in (-1.0, 1.0):
            _add_cyl(bm, (sx * hw * 0.66, y_front + 0.02, nh + 0.03), 0.095, 0.09, mats["chrome"], segments=16, axis="Y")
            _add_cyl(bm, (sx * hw * 0.66, y_front - 0.02, nh + 0.03), 0.078, 0.04, mats["headlight"], segments=16, axis="Y")
            _add_cyl(bm, (sx * hw * 0.66, y_front - 0.005, nh - 0.09), 0.03, 0.04, mats["turn"], segments=10, axis="Y")

    elif style == "retro_round2":
        _add_box(bm, (0.0, y_front - 0.008, nh - 0.09), (bp["width"] * 0.86, 0.06, 0.15), mats["trim"], bevel=0.01)
        for sx in (-1.0, 1.0):
            _add_cyl(bm, (sx * hw * 0.68, y_front - 0.028, nh - 0.09), 0.068, 0.04, mats["headlight"], segments=14, axis="Y")

    elif style == "levin_fixed":
        # AE86 Levin signature FIXED rectangular headlights + amber corner lamps + center slatted grille
        _add_box(bm, (0.0, y_front - 0.012, nh - 0.09), (hw * 0.80, 0.055, 0.11), mats["trim"], bevel=0.008)
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.56, y_front - 0.025, nh - 0.09), (hw * 0.30, 0.045, 0.105), mats["headlight"], bevel=0.008)
            _add_box(bm, (sx * hw * 0.80, y_front - 0.018, nh - 0.09), (0.085, 0.05, 0.105), mats["turn"], bevel=0.008)

    elif style in ("f40_lexan", "f50_curved", "enzo_f1nose", "laf_suspended", "sp12_eggcrate"):
        # Exotic mid-engine front treatments
        if style == "enzo_f1nose":
            _add_box(bm, (0.0, y_front - 0.07, nh - 0.08), (0.28, 0.24, 0.16), mats["primary"], bevel=0.03)
            for sx in (-1.0, 1.0):
                _add_box(bm, (sx * hw * 0.54, y_front + 0.02, gc + 0.14), (hw * 0.52, 0.12, 0.15), mats["trim"])
                _add_box(bm, (sx * hw * 0.68, y_front + 0.04, nh + 0.02), (hw * 0.22, 0.18, 0.075), mats["headlight"], bevel=0.015)
        elif style == "laf_suspended":
            _add_box(bm, (0.0, y_front - 0.03, gc + 0.13), (0.14, 0.18, 0.14), mats["primary"], bevel=0.02)
            _add_box(bm, (0.0, y_front + 0.04, gc + 0.14), (bp["width"] * 0.84, 0.12, 0.16), mats["trim"])
            for sx in (-1.0, 1.0):
                _add_box(bm, (sx * hw * 0.68, y_front + 0.06, nh + 0.04), (0.11, 0.28, 0.065), mats["headlight"], bevel=0.015)
        elif style == "sp12_eggcrate":
            # Silver egg-crate grille paying homage to 512 BB
            _add_box(bm, (0.0, y_front - 0.012, gc + 0.16), (hw * 1.15, 0.06, 0.13), mats["chrome"], bevel=0.012)
            _add_box(bm, (0.0, y_front + 0.01, gc + 0.16), (hw * 1.22, 0.06, 0.15), mats["trim"])
            for sx in (-1.0, 1.0):
                _add_box(bm, (sx * hw * 0.67, y_front + 0.07, nh + 0.04), (0.13, 0.30, 0.065), mats["headlight"], bevel=0.018)
        else:
            _add_box(bm, (0.0, y_front + 0.01, gc + 0.14), (hw * 1.38, 0.09, 0.14), mats["trim"])
            for sx in (-1.0, 1.0):
                _add_box(bm, (sx * hw * 0.65, y_front + 0.06, nh + 0.01), (hw * 0.28, 0.16, 0.065), mats["lens"], bevel=0.012)
                _add_box(bm, (sx * hw * 0.65, y_front + 0.05, nh + 0.01), (hw * 0.22, 0.12, 0.042), mats["headlight"], bevel=0.008)
                _add_box(bm, (sx * hw * 0.65, y_front - 0.02, gc + 0.21), (0.16, 0.04, 0.04), mats["turn"], bevel=0.006)

    elif style in ("popup_80s", "popup_fd"):
        # Clean closed/semi-raised pop-up lamp seam + thin bumper marker lamps
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.64, y_front + 0.14, nh + 0.02), (hw * 0.28, 0.22, 0.03), mats["trim"], bevel=0.006)
            _add_box(bm, (sx * hw * 0.64, y_front + 0.02, nh - 0.01), (hw * 0.24, 0.05, 0.045), mats["headlight"], bevel=0.008)
            _add_box(bm, (sx * hw * 0.62, y_front - 0.015, gc + 0.22), (0.18, 0.04, 0.05), mats["turn"], bevel=0.008)
        _add_box(bm, (0.0, y_front + 0.01, gc + 0.16), (hw * 1.15, 0.08, 0.16), mats["trim"])

    elif style == "gtr_r35_mouth":
        _add_box(bm, (0.0, y_front - 0.015, gc + 0.23), (hw * 0.88, 0.08, 0.34), mats["trim"], bevel=0.015)
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.67, y_front + 0.08, nh + 0.02), (hw * 0.26, 0.26, 0.07), mats["headlight"], rot_xyz=(0.0, 0.0, -sx * 0.22), bevel=0.012)
            _add_box(bm, (sx * hw * 0.72, y_front - 0.005, gc + 0.22), (0.16, 0.06, 0.20), mats["trim"])

    elif style in ("rally_gc8", "hex_hawkeye"):
        _add_box(bm, (0.0, y_front - 0.012, nh - 0.09), (hw * 0.62, 0.06, 0.12), mats["trim"], bevel=0.015)
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.64, y_front - 0.005, nh - 0.08), (hw * 0.34, 0.08, 0.095), mats["headlight"], bevel=0.012)
        if bp.get("has_fog_lights"):
            for sx in (-1.0, 1.0):
                _add_cyl(bm, (sx * hw * 0.64, y_front - 0.02, gc + 0.20), 0.082, 0.04, mats["headlight"], segments=14, axis="Y")

    elif style in ("supra_a80", "nd_cateye", "rx8_smile", "gt86_wide", "calibra_slit"):
        _add_box(bm, (0.0, y_front + 0.01, gc + 0.17), (hw * 1.15, 0.08, 0.18), mats["trim"], bevel=0.02)
        for sx in (-1.0, 1.0):
            hl_w = hw * 0.34 if style != "calibra_slit" else hw * 0.42
            hl_h = 0.055 if style in ("nd_cateye", "calibra_slit") else 0.088
            _add_box(bm, (sx * hw * 0.63, y_front + 0.03, nh - 0.03), (hl_w, 0.14, hl_h), mats["lens"], bevel=0.018)
            _add_box(bm, (sx * hw * 0.63, y_front + 0.015, nh - 0.03), (hl_w * 0.84, 0.08, hl_h * 0.68), mats["headlight"], bevel=0.01)

    else:
        # Clean JDM 90s / Skyline R32-R34 / AE92 / AE111 sharp rectangular lamps
        _add_box(bm, (0.0, y_front - 0.012, nh - 0.09), (hw * 0.68, 0.06, 0.10), mats["trim"], bevel=0.01)
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.62, y_front - 0.012, nh - 0.09), (hw * 0.35, 0.065, 0.09), mats["headlight"], bevel=0.01)
            _add_box(bm, (sx * hw * 0.80, y_front - 0.005, nh - 0.09), (0.08, 0.06, 0.085), mats["turn"], bevel=0.008)

    if bp.get("has_fog_lights") and style not in ("rally_gc8", "hex_hawkeye"):
        for sx in (-1.0, 1.0):
            _add_cyl(bm, (sx * hw * 0.66, y_front - 0.012, gc + 0.18), 0.045, 0.04, mats["turn"], segments=12, axis="Y")


def _build_hood_features(bm: bmesh.types.BMesh, bp: Dict[str, Any], mats: Dict[str, int], y_front: float) -> None:
    scoop = bp.get("hood_scoop", "none")
    y_hood = (y_front + bp["cabin_front"]) * 0.48
    z_hood = bp["nose_height"] + (bp["belt_height"] - bp["nose_height"]) * 0.48 + 0.02

    if scoop in ("wide_subaru", "rally_vents"):
        _add_box(bm, (0.0, y_hood, z_hood + 0.03), (0.56, 0.42, 0.085), mats["primary"], bevel=0.02)
        _add_box(bm, (0.0, y_hood - 0.19, z_hood + 0.035), (0.44, 0.08, 0.048), mats["trim"])
        if scoop == "rally_vents":
            for sx in (-1.0, 1.0):
                _add_box(bm, (sx * 0.44, y_hood - 0.06, z_hood + 0.005), (0.20, 0.24, 0.03), mats["trim"], bevel=0.005)
    elif scoop == "fc_offset":
        _add_box(bm, (-0.18, y_hood, z_hood + 0.025), (0.34, 0.36, 0.065), mats["primary"], bevel=0.018)
        _add_box(bm, (-0.18, y_hood - 0.16, z_hood + 0.025), (0.26, 0.06, 0.035), mats["trim"])
    elif scoop == "sc_small":
        _add_box(bm, (0.0, y_hood, z_hood + 0.02), (0.32, 0.28, 0.055), mats["primary"], bevel=0.015)
    elif scoop == "twin_naca":
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * 0.28, y_hood, z_hood + 0.01), (0.18, 0.28, 0.028), mats["trim"], bevel=0.005)
    elif scoop in ("center_naca", "f80_sduct"):
        w = 0.62 if scoop == "f80_sduct" else 0.26
        _add_box(bm, (0.0, y_hood - 0.08, z_hood + 0.01), (w, 0.30, 0.03), mats["trim"], bevel=0.008)
    elif scoop == "f50_nostrils":
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * 0.26, y_hood - 0.08, z_hood + 0.012), (0.22, 0.34, 0.032), mats["trim"], bevel=0.008)
    elif scoop == "power_dome":
        _add_box(bm, (0.0, y_hood + 0.04, z_hood + 0.028), (0.48, 0.68, 0.06), mats["primary"], bevel=0.025)
    elif scoop == "gtr_louvers":
        _add_box(bm, (0.0, y_hood - 0.04, z_hood + 0.015), (0.64, 0.42, 0.035), mats["trim"], bevel=0.008)
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * 0.44, y_hood + 0.14, z_hood + 0.01), (0.22, 0.26, 0.03), mats["trim"], bevel=0.005)


def _build_livery_and_louvers(bm: bmesh.types.BMesh, bp: Dict[str, Any], mats: Dict[str, int], y_front: float, y_rear: float) -> None:
    """Signature race stripes (BMW M3 GTR, Alfa 155 DTM), rear engine louvers, side vents."""
    hw = bp["width"] * 0.5
    two_tone = bp.get("two_tone", "")

    if two_tone == "gtr_stripes":
        # Royal blue twin center stripes + lower side fender stripes (iconic E46 M3 GTR race livery)
        for sx in (-1.0, 1.0):
            _add_box(
                bm,
                (sx * 0.18, (y_front + bp["cabin_front"]) * 0.5, (bp["nose_height"] + bp["belt_height"]) * 0.5 + 0.025),
                (0.16, abs(bp["cabin_front"] - y_front) * 0.90, 0.022),
                mats["secondary"],
                rot_xyz=(0.18, 0.0, 0.0),
            )
            _add_box(
                bm,
                (sx * (hw + 0.018), 0.12, bp["belt_height"] - 0.28),
                (0.032, 1.48, 0.22),
                mats["secondary"],
                rot_xyz=(0.06, 0.0, 0.0),
            )
            _add_box(
                bm,
                (sx * 0.18, (bp["cabin_roof_front"] + bp["cabin_roof_rear"]) * 0.5, bp["roof_height"] + 0.016),
                (0.16, (bp["cabin_roof_rear"] - bp["cabin_roof_front"]) * 0.95, 0.02),
                mats["secondary"],
            )
    elif two_tone == "dtm_stripe":
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * (hw + 0.01), 0.1, bp["belt_height"] - 0.26), (0.03, bp["length"] * 0.72, 0.09), mats["secondary"])

    if bp.get("rear_louvers"):
        n_slats = 7 if bp["id"] in ("dmc_delorean_dmc12", "ferrari_f40") else 5
        y0 = bp["cabin_roof_rear"] + 0.10
        y1 = bp["cabin_rear"] - 0.10
        for k in range(n_slats):
            t = k / max(1, n_slats - 1)
            ly = y0 + (y1 - y0) * t
            lz = bp["roof_height"] - (bp["roof_height"] - bp["tail_height"]) * t + 0.01
            _add_box(
                bm,
                (0.0, ly, lz),
                (bp["width"] * 0.62, 0.085, 0.022),
                mats["trim"],
                rot_xyz=(0.24, 0.0, 0.0),
            )

    if bp.get("belt_stripe"):
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * (hw + 0.008), 0.0, bp["belt_height"] - 0.14), (0.02, bp["length"] * 0.66, 0.035), mats["trim"])

    if bp.get("side_vents"):
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * (hw + 0.005), 0.35, bp["belt_height"] - 0.28), (0.045, 0.42, 0.22), mats["trim"], bevel=0.01)


def _build_rear_fascia(bm: bmesh.types.BMesh, bp: Dict[str, Any], mats: Dict[str, int], y_rear: float) -> None:
    hw = bp["width"] * 0.5
    th = bp["tail_height"]
    gc = bp["ground_clearance"]
    style = bp["rear_style"]

    if bp.get("chrome_bumpers"):
        _add_box(bm, (0.0, y_rear + 0.04, gc + 0.18), (bp["width"] * 0.90, 0.09, 0.075), mats["chrome"], bevel=0.025)
    elif bp.get("satin_bumpers"):
        _add_box(bm, (0.0, y_rear - 0.01, gc + 0.22), (bp["width"] * 0.95, 0.16, 0.24), mats["trim"], bevel=0.03)

    # Rear diffuser on performance / modern cars
    if bp["silhouette"] not in ("micro_beetle", "kei_fastback", "hatch_80s"):
        _add_box(bm, (0.0, y_rear - 0.01, gc + 0.09), (bp["width"] * 0.84, 0.16, 0.15), mats["trim"], bevel=0.015)

    if style in ("quad_round", "quad_round_asym", "f40_mesh_quad", "enzo_proud_quad", "a80_pods"):
        if style == "f40_mesh_quad":
            _add_box(bm, (0.0, y_rear - 0.01, th - 0.14), (bp["width"] * 0.86, 0.06, 0.22), mats["trim"])
        for sx in (-1.0, 1.0):
            r_out = 0.062 if style != "quad_round_asym" else 0.068
            r_in = 0.056 if style != "quad_round_asym" else 0.050
            y_off = 0.03 if style == "enzo_proud_quad" else 0.012
            _add_cyl(bm, (sx * hw * 0.72, y_rear + y_off, th - 0.13), r_out, 0.045, mats["brakelight"], segments=16, axis="Y")
            _add_cyl(bm, (sx * hw * 0.50, y_rear + y_off, th - 0.13), r_in, 0.045, mats["taillight"], segments=16, axis="Y")

    elif style in ("laf_round2_rain", "twin_round_pro"):
        for sx in (-1.0, 1.0):
            _add_cyl(bm, (sx * hw * 0.70, y_rear + 0.015, th - 0.12), 0.068, 0.05, mats["brakelight"], segments=16, axis="Y")
        if style == "laf_round2_rain":
            _add_box(bm, (0.0, y_rear + 0.01, gc + 0.18), (0.07, 0.04, 0.10), mats["brakelight"])

    elif style == "f80_slit_led":
        _add_box(bm, (0.0, y_rear + 0.01, th - 0.10), (bp["width"] * 0.90, 0.06, 0.085), mats["trim"])
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.62, y_rear + 0.025, th - 0.10), (hw * 0.42, 0.04, 0.028), mats["brakelight"], bevel=0.005)

    elif style == "dmc_grid":
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.62, y_rear + 0.012, th - 0.14), (hw * 0.46, 0.045, 0.15), mats["trim"])
            for k in range(3):
                gx = sx * (hw * 0.46 + k * 0.115)
                _add_box(bm, (gx, y_rear + 0.025, th - 0.14), (0.085, 0.03, 0.055), mats["brakelight"] if k > 0 else mats["turn"])

    elif style in ("bar_smoked", "bar_retro"):
        _add_box(bm, (0.0, y_rear + 0.01, th - 0.13), (bp["width"] * 0.88, 0.05, 0.115), mats["trim"], bevel=0.01)
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.62, y_rear + 0.022, th - 0.13), (hw * 0.40, 0.04, 0.075), mats["brakelight"], bevel=0.006)
        _add_box(bm, (0.0, y_rear + 0.02, th - 0.13), (hw * 0.34, 0.035, 0.05), mats["taillight"])

    elif style == "alfa_slit":
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.62, y_rear + 0.015, th - 0.11), (hw * 0.42, 0.055, 0.065), mats["brakelight"], bevel=0.015)

    elif style == "tentou_rear":
        for sx in (-1.0, 1.0):
            _add_cyl(bm, (sx * hw * 0.66, y_rear + 0.015, th - 0.10), 0.045, 0.04, mats["brakelight"], segments=12, axis="Y")

    else:
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.64, y_rear + 0.014, th - 0.12), (hw * 0.38, 0.055, 0.095), mats["brakelight"], bevel=0.012)
            _add_box(bm, (sx * hw * 0.46, y_rear + 0.018, th - 0.12), (0.09, 0.05, 0.065), mats["turn"], bevel=0.008)

    # Rear exhaust tips
    ex = bp.get("exhaust_style", "single_cannon")
    ez = gc + 0.095
    if ex == "triple_center":
        for ox in (-0.09, 0.0, 0.09):
            _add_cyl(bm, (ox, y_rear + 0.03, ez), 0.032, 0.10, mats["chrome"], segments=12, axis="Y")
    elif ex == "quad_ti" or ex == "quad_dual" or ex == "quad_m" or ex == "quad_dtm":
        offsets = (-0.54, -0.44, 0.44, 0.54) if ex != "quad_m" else (-0.28, -0.18, 0.18, 0.28)
        for ox in offsets:
            _add_cyl(bm, (ox, y_rear + 0.03, ez), 0.038, 0.11, mats["chrome"], segments=12, axis="Y")
    elif ex == "twin_wide" or ex == "twin_dual":
        for sx in (-1.0, 1.0):
            _add_cyl(bm, (sx * hw * 0.58, y_rear + 0.03, ez), 0.044, 0.11, mats["chrome"], segments=12, axis="Y")
    elif ex == "twin_right":
        for ox in (hw * 0.46, hw * 0.56):
            _add_cyl(bm, (ox, y_rear + 0.03, ez), 0.038, 0.10, mats["chrome"], segments=12, axis="Y")
    elif ex == "twin_left":
        for ox in (-hw * 0.56, -hw * 0.46):
            _add_cyl(bm, (ox, y_rear + 0.03, ez), 0.038, 0.10, mats["chrome"], segments=12, axis="Y")
    elif ex == "side_exit_race":
        for sx in (-1.0, 1.0):
            _add_cyl(bm, (sx * (hw + 0.01), 0.48, gc + 0.08), 0.042, 0.12, mats["chrome"], segments=12, axis="X")
    elif ex == "single_center_oval":
        _add_box(bm, (0.0, y_rear + 0.03, ez + 0.06), (0.22, 0.10, 0.08), mats["chrome"], bevel=0.025)
    elif ex == "single_small":
        _add_cyl(bm, (hw * 0.48, y_rear + 0.02, ez), 0.028, 0.09, mats["chrome"], segments=10, axis="Y")
    else:
        _add_cyl(bm, (hw * 0.56, y_rear + 0.035, ez), 0.056, 0.12, mats["chrome"], segments=14, axis="Y")


def _build_wing(bm: bmesh.types.BMesh, bp: Dict[str, Any], mats: Dict[str, int], y_rear: float) -> None:
    ws = bp.get("wing_style", "none")
    if ws == "none":
        return

    w = bp["width"]
    hw = w * 0.5
    th = bp["tail_height"]
    wy = y_rear - 0.18

    if ws in ("sti_tall", "r34_twinblade", "dtm_high", "gt_race_tower", "f40_integral", "f50_hoop", "a80_hoop"):
        h = 0.25 if ws in ("sti_tall", "f40_integral", "a80_hoop") else (0.31 if ws in ("dtm_high", "gt_race_tower") else 0.22)
        span = w * (1.02 if ws in ("gt_race_tower", "dtm_high") else 0.90)
        blade_mat = mats["trim"] if ws in ("gt_race_tower", "dtm_high", "r34_twinblade") else mats["primary"]

        # Main airfoil blade
        _add_box(bm, (0.0, wy, th + h), (span, 0.24, 0.036), blade_mat, rot_xyz=(-0.10, 0.0, 0.0), bevel=0.01)

        # Uprights / side endplates
        for sx in (-1.0, 1.0):
            if ws in ("f40_integral", "f50_hoop", "a80_hoop"):
                _add_box(bm, (sx * hw * 0.88, wy + 0.02, th + h * 0.5), (0.06, 0.28, h), mats["primary"], bevel=0.015)
            else:
                _add_box(bm, (sx * hw * 0.52, wy - 0.02, th + h * 0.5), (0.045, 0.18, h), blade_mat, bevel=0.008)
                _add_box(bm, (sx * span * 0.5, wy, th + h), (0.028, 0.30, 0.13), blade_mat, bevel=0.005)

    elif ws in ("gc8_mid", "r32_bridge", "r33_deck", "r35_wing", "fd_curved", "a70_wrap", "f80_active"):
        h = 0.14 if ws != "f80_active" else 0.16
        blade_mat = mats["trim"] if ws == "f80_active" else mats["primary"]
        _add_box(bm, (0.0, wy, th + h), (w * 0.88, 0.19, 0.032), blade_mat, rot_xyz=(-0.08, 0.0, 0.0), bevel=0.01)
        for sx in (-1.0, 1.0):
            _add_box(bm, (sx * hw * 0.72, wy, th + h * 0.5), (0.055, 0.18, h), blade_mat, bevel=0.01)

    elif ws == "roof_lip":
        _add_box(bm, (0.0, bp["cabin_roof_rear"] + 0.12, bp["roof_height"] + 0.01), (w * 0.68, 0.20, 0.04), mats["primary"], bevel=0.012)

    elif ws in ("low_lip", "fc_lip", "ducktail"):
        h = 0.065 if ws == "ducktail" else 0.038
        _add_box(bm, (0.0, y_rear - 0.10, th + h * 0.5), (w * 0.84, 0.14, h), mats["primary"], rot_xyz=(-0.35, 0.0, 0.0), bevel=0.01)


def _create_wheel_and_caliper(
    name_suffix: str,
    pos: Vector,
    radius: float,
    width: float,
    rim_style: str,
    mats_list: List[bpy.types.Material],
    mat_idx: Dict[str, int],
    side_sign: float,
    parent: bpy.types.Object,
) -> None:
    """Create separate Wheel_<suffix> and Caliper_<suffix> objects aligned cleanly at world axle center."""
    bm_w = bmesh.new()
    # Crisp flush tire outer face & deep-dish spoke geometry
    _add_cyl(bm_w, (0.0, 0.0, 0.0), radius, width, mat_idx["tire"], segments=28, axis="X")
    rim_r = radius * 0.70
    # Outer metallic rim lip ring (stays crisp while leaving dark barrel recess behind spokes)
    _add_cyl(bm_w, (side_sign * (width * 0.14), 0.0, 0.0), rim_r, width * 0.70, mat_idx["trim"], segments=24, axis="X")
    _add_cyl(bm_w, (side_sign * (width * 0.45), 0.0, 0.0), rim_r * 1.02, 0.035, mat_idx["rim"], segments=24, axis="X")
    # Dark inner wheel recess directly behind spokes so spokes pop cleanly!
    _add_cyl(bm_w, (side_sign * (width * 0.42), 0.0, 0.0), rim_r * 0.90, 0.04, mat_idx["trim"], segments=22, axis="X")
    # Brake rotor visible inside rim
    _add_cyl(bm_w, (side_sign * (width * 0.38), 0.0, 0.0), rim_r * 0.68, 0.032, mat_idx["disc"], segments=20, axis="X")

    # Rim spoke pattern
    n_spokes = 5
    if "8" in rim_style:
        n_spokes = 8
    elif "10" in rim_style or "multi" in rim_style or "mesh" in rim_style or "turbine" in rim_style:
        n_spokes = 10
    elif "6" in rim_style:
        n_spokes = 6
    elif "teledial" in rim_style:
        n_spokes = 7

    spoke_w = 0.042 if n_spokes <= 6 else 0.028
    for k in range(n_spokes):
        ang = (k / n_spokes) * math.pi * 2.0
        sy = math.cos(ang) * rim_r * 0.50
        sz = math.sin(ang) * rim_r * 0.50
        _add_box(
            bm_w,
            (side_sign * (width * 0.46), sy, sz),
            (0.038, rim_r * 0.86, spoke_w),
            mat_idx["rim"],
            rot_xyz=(ang, 0.0, 0.0),
            bevel=0.005,
        )

    # Center hub cap / centerlock nut
    _add_cyl(bm_w, (side_sign * (width * 0.48), 0.0, 0.0), rim_r * 0.22, 0.042, mat_idx["chrome"] if "centerlock" in rim_style else mat_idx["rim"], segments=12, axis="X")

    mesh_w = bpy.data.meshes.new(f"Wheel_{name_suffix}_Mesh")
    bm_w.to_mesh(mesh_w)
    bm_w.free()
    for m in mats_list:
        mesh_w.materials.append(m)

    obj_w = bpy.data.objects.new(f"Wheel_{name_suffix}", mesh_w)
    obj_w.location = pos
    obj_w.parent = parent
    bpy.context.collection.objects.link(obj_w)

    # Separate non-spinning Brake Caliper object positioned at axle
    bm_c = bmesh.new()
    _add_box(
        bm_c,
        (side_sign * (width * 0.20), radius * 0.34, radius * 0.14),
        (0.068, 0.11, 0.17),
        mat_idx["caliper"],
        bevel=0.012,
    )
    mesh_c = bpy.data.meshes.new(f"Caliper_{name_suffix}_Mesh")
    bm_c.to_mesh(mesh_c)
    bm_c.free()
    for m in mats_list:
        mesh_c.materials.append(m)

    obj_c = bpy.data.objects.new(f"Caliper_{name_suffix}", mesh_c)
    obj_c.location = pos
    obj_c.parent = parent
    bpy.context.collection.objects.link(obj_c)


def build_single_car(bp: Dict[str, Any], export_fbx: bool = True, save_blend: bool = True) -> bpy.types.Object:
    """Build one complete sculpted vehicle, optionally save .blend and export .fbx."""
    _clear_scene()
    mats_dict = _build_materials(bp)
    mat_order = [
        "primary", "secondary", "trim", "chrome", "glass", "interior",
        "lens", "headlight", "taillight", "brakelight", "turn",
        "tire", "rim", "disc", "caliper",
    ]
    mats_list = [mats_dict[k] for k in mat_order]
    mat_idx = {k: i for i, k in enumerate(mat_order)}

    # Root empty object
    root = bpy.data.objects.new(bp["id"], None)
    bpy.context.collection.objects.link(root)

    half_len = bp["length"] * 0.5
    y_front = -half_len
    y_rear = half_len
    f_axle = y_front + bp["front_overhang"]
    r_axle = f_axle + bp["wheelbase"]
    wr = bp["wheel_radius"]
    ww = bp["wheel_width"]
    track_half = bp["width"] * 0.5 - ww * 0.26 + bp.get("fender_flare", 0.04) * 0.35

    bm = bmesh.new()
    _build_body_shell(bm, bp, mat_idx, y_front, y_rear)
    _build_wheelhouses(bm, bp, mat_idx, f_axle, r_axle)
    _build_interior(bm, bp, mat_idx)
    _build_side_mirrors(bm, bp, mat_idx)
    _build_front_fascia(bm, bp, mat_idx, y_front)
    _build_hood_features(bm, bp, mat_idx, y_front)
    _build_livery_and_louvers(bm, bp, mat_idx, y_front, y_rear)
    _build_rear_fascia(bm, bp, mat_idx, y_rear)
    _build_wing(bm, bp, mat_idx, y_rear)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    body_mesh = bpy.data.meshes.new(f"{bp['id']}_Body_Mesh")
    bm.to_mesh(body_mesh)
    bm.free()
    for m in mats_list:
        body_mesh.materials.append(m)

    body_obj = bpy.data.objects.new("Body", body_mesh)
    body_obj.parent = root
    bpy.context.collection.objects.link(body_obj)

    # Apply subtle bevel & smooth normals on Body via Shade Auto Smooth
    bpy.ops.object.select_all(action="DESELECT")
    body_obj.select_set(True)
    bpy.context.view_layer.objects.active = body_obj
    try:
        bpy.ops.object.shade_auto_smooth(use_auto_smooth=True, angle=math.radians(42.0))
    except Exception:
        bpy.ops.object.shade_smooth()

    # Build 4 separate wheel + caliper pairs resting exactly at Z = 0.0
    wheel_specs = [
        ("FL", Vector((track_half, f_axle, wr)), 1.0),
        ("FR", Vector((-track_half, f_axle, wr)), -1.0),
        ("RL", Vector((track_half, r_axle, wr)), 1.0),
        ("RR", Vector((-track_half, r_axle, wr)), -1.0),
    ]
    for suffix, pos, side_sign in wheel_specs:
        _create_wheel_and_caliper(suffix, pos, wr, ww, bp["rim_style"], mats_list, mat_idx, side_sign, root)

    if save_blend:
        _ensure_dir(BLEND_OUT_DIR)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_OUT_DIR, f"{bp['id']}.blend"))

    if export_fbx:
        _ensure_dir(FBX_OUT_DIR)
        bpy.ops.object.select_all(action="SELECT")
        fbx_path = os.path.join(FBX_OUT_DIR, f"{bp['id']}.fbx")
        bpy.ops.export_scene.fbx(
            filepath=fbx_path,
            use_selection=True,
            axis_forward="-Z",
            axis_up="Y",
            apply_unit_scale=True,
            apply_scale_options="FBX_SCALE_UNITS",
            mesh_smooth_type="FACE",
            use_tspace=True,
            add_leaf_bones=False,
            path_mode="AUTO",
        )

    return root


def main() -> None:
    only_ids = None
    if "--" in sys.argv:
        extra = sys.argv[sys.argv.index("--") + 1:]
        if extra:
            only_ids = set(extra)

    count = 0
    for bp in CAR_BLUEPRINTS:
        if only_ids is not None and bp["id"] not in only_ids:
            continue
        build_single_car(bp, export_fbx=True, save_blend=True)
        count += 1
        print(f"[WGMT-CAR] Built ({count}): {bp['id']} -> {bp['make']} {bp['name']} [{bp['code']}]")

    print(f"[WGMT-CAR] DONE total={count}")


if __name__ == "__main__":
    main()
