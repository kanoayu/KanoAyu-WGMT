"""Blender 5.3 generator for Tokyo Shuto Expressway landmarks & traffic vehicles.

Produces 13 FBX assets (+ saved .blend sources):
1. Shuto_OverheadSignGantry
2. Shuto_StreetLamp_Double
3. Shuto_TollBooth
4. Shuto_TunnelPortal
5. Shuto_ConcretePillar
6. Tokyo_RedTower
7. Tokyo_SuspensionBridge
8. Skyscraper_ShiodomeTower
9. Skyscraper_RoppongiHex
10. Skyscraper_MarunouchiGlass
11. Tokyo_BayGantryCrane
12. Traffic_DeliveryTruck
13. Traffic_CommuterSedan
"""

import math
import os
from typing import List, Tuple

import bpy
import bmesh
from mathutils import Matrix

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ROOT_DIR = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
BLEND_OUT_DIR = os.path.join(ROOT_DIR, "BlenderSource", "blend", "environment")
FBX_OUT_DIR = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Models", "Environment")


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


def _mat(
    name: str,
    color: Tuple[float, float, float, float],
    metallic: float = 0.0,
    roughness: float = 0.5,
    emission: Tuple[float, float, float, float] = (0.0, 0.0, 0.0, 1.0),
    emission_strength: float = 0.0,
) -> bpy.types.Material:
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name=name)
    bsdf = _get_principled(m)
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if "Emission Color" in bsdf.inputs:
        bsdf.inputs["Emission Color"].default_value = emission
    if "Emission Strength" in bsdf.inputs:
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    return m


def _box(
    bm: bmesh.types.BMesh,
    center: Tuple[float, float, float],
    size: Tuple[float, float, float],
    mat_idx: int,
    rot: Tuple[float, float, float] = (0.0, 0.0, 0.0),
) -> None:
    mtx = Matrix.Translation(center)
    mtx = mtx @ Matrix.Rotation(rot[2], 4, "Z")
    mtx = mtx @ Matrix.Rotation(rot[1], 4, "Y")
    mtx = mtx @ Matrix.Rotation(rot[0], 4, "X")
    mtx = mtx @ Matrix.Diagonal((size[0], size[1], size[2], 1.0))
    ret = bmesh.ops.create_cube(bm, size=1.0, matrix=mtx)
    for f in {f for v in ret["verts"] for f in v.link_faces}:
        f.material_index = mat_idx
        f.smooth = False


def _cyl(
    bm: bmesh.types.BMesh,
    center: Tuple[float, float, float],
    r1: float,
    r2: float,
    depth: float,
    mat_idx: int,
    segments: int = 12,
    axis: str = "Z",
) -> None:
    if axis == "X":
        rot = Matrix.Rotation(math.pi * 0.5, 4, "Y")
    elif axis == "Y":
        rot = Matrix.Rotation(math.pi * 0.5, 4, "X")
    else:
        rot = Matrix.Identity(4)
    mtx = Matrix.Translation(center) @ rot
    ret = bmesh.ops.create_cone(
        bm,
        cap_ends=True,
        cap_tris=False,
        segments=segments,
        radius1=r1,
        radius2=r2,
        depth=depth,
        matrix=mtx,
    )
    for f in {f for v in ret["verts"] for f in v.link_faces}:
        f.material_index = mat_idx
        f.smooth = True


def _finish(name: str, bm: bmesh.types.BMesh, mats: List[bpy.types.Material]) -> None:
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(f"{name}_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    for m in mats:
        mesh.materials.append(m)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)

    os.makedirs(BLEND_OUT_DIR, exist_ok=True)
    os.makedirs(FBX_OUT_DIR, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_OUT_DIR, f"{name}.blend"))

    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(FBX_OUT_DIR, f"{name}.fbx"),
        use_selection=True,
        axis_forward="-Z",
        axis_up="Y",
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
    )
    print(f"[WGMT-ENV] Exported: {name}")


def build_sign_gantry() -> None:
    _clear_scene()
    m_steel = _mat("Mat_SteelTruss", (0.28, 0.31, 0.35, 1.0), metallic=0.82, roughness=0.45)
    m_sign = _mat("Mat_ShutoSignGreen", (0.04, 0.38, 0.20, 1.0), roughness=0.35, emission=(0.06, 0.42, 0.22, 1.0), emission_strength=0.9)
    m_border = _mat("Mat_SignWhiteGlow", (0.94, 0.96, 0.98, 1.0), roughness=0.25, emission=(0.95, 0.98, 1.0, 1.0), emission_strength=2.2)
    m_lamp = _mat("Mat_GantryLamp", (1.0, 0.92, 0.72, 1.0), emission=(1.0, 0.90, 0.65, 1.0), emission_strength=6.0)
    bm = bmesh.new()
    span = 16.4
    h = 7.6
    for sx in (-1.0, 1.0):
        _box(bm, (sx * span * 0.5, 0.0, h * 0.5), (0.65, 0.65, h), 0)
        _box(bm, (sx * span * 0.5, 0.0, 0.5), (1.1, 1.1, 1.0), 0)
    # Truss horizontal beams
    _box(bm, (0.0, 0.0, h - 0.3), (span + 0.6, 0.42, 0.42), 0)
    _box(bm, (0.0, 0.0, h - 1.5), (span + 0.6, 0.42, 0.42), 0)
    for k in range(-6, 7):
        _box(bm, (k * 1.2, 0.0, h - 0.9), (0.14, 0.14, 1.25), 0, rot=(0.0, 0.55 if k % 2 == 0 else -0.55, 0.0))
    # Dual green highway signboards
    for ox in (-3.6, 3.6):
        _box(bm, (ox, -0.55, h - 0.9), (5.8, 0.22, 2.3), 1)
        _box(bm, (ox, -0.67, h - 0.9), (5.5, 0.05, 0.12), 2)
        _box(bm, (ox - 2.65, -0.67, h - 0.9), (0.12, 0.05, 2.0), 2)
        _box(bm, (ox + 2.65, -0.67, h - 0.9), (0.12, 0.05, 2.0), 2)
        _box(bm, (ox, -0.95, h - 2.25), (3.6, 0.18, 0.12), 3)
    _finish("Shuto_OverheadSignGantry", bm, [m_steel, m_sign, m_border, m_lamp])


def build_street_lamp() -> None:
    _clear_scene()
    m_pole = _mat("Mat_LampPole", (0.24, 0.27, 0.30, 1.0), metallic=0.80, roughness=0.40)
    m_glow = _mat("Mat_SodiumGlow", (1.0, 0.72, 0.32, 1.0), emission=(1.0, 0.74, 0.32, 1.0), emission_strength=10.0)
    bm = bmesh.new()
    _cyl(bm, (0.0, 0.0, 4.4), 0.13, 0.09, 8.8, 0, segments=10)
    for sx in (-1.0, 1.0):
        _box(bm, (sx * 1.15, 0.0, 8.55), (2.3, 0.12, 0.12), 0, rot=(0.0, -sx * 0.16, 0.0))
        _box(bm, (sx * 2.15, 0.0, 8.72), (0.78, 0.36, 0.14), 0)
        _box(bm, (sx * 2.15, 0.0, 8.63), (0.62, 0.26, 0.06), 1)
    _finish("Shuto_StreetLamp_Double", bm, [m_pole, m_glow])


def build_toll_booth() -> None:
    _clear_scene()
    m_conc = _mat("Mat_Concrete", (0.48, 0.50, 0.52, 1.0), roughness=0.85)
    m_canopy = _mat("Mat_TollCanopy", (0.86, 0.88, 0.90, 1.0), roughness=0.4)
    m_etc = _mat("Mat_ETCPurple", (0.42, 0.12, 0.78, 1.0), emission=(0.50, 0.22, 0.95, 1.0), emission_strength=4.5)
    m_amber = _mat("Mat_TollYellow", (1.0, 0.68, 0.12, 1.0), emission=(1.0, 0.70, 0.14, 1.0), emission_strength=5.0)
    m_glass = _mat("Mat_BoothGlass", (0.14, 0.20, 0.26, 1.0), roughness=0.08, metallic=0.2)
    bm = bmesh.new()
    # Canopy covering 4 toll lanes
    _box(bm, (0.0, 0.0, 7.4), (24.0, 9.0, 1.2), 1)
    _box(bm, (0.0, -4.55, 7.4), (24.0, 0.15, 0.55), 2)
    # 5 toll islands & glass booths
    for k in range(-2, 3):
        ix = k * 5.2
        _box(bm, (ix, 0.0, 0.55), (1.4, 8.2, 1.1), 0)
        _box(bm, (ix, 0.0, 2.2), (1.25, 2.4, 2.2), 4)
        _box(bm, (ix, 0.0, 3.6), (1.35, 2.6, 0.6), 1)
        _box(bm, (ix, -1.25, 5.2), (0.35, 0.35, 4.4), 0)
        _box(bm, (ix, 1.25, 5.2), (0.35, 0.35, 4.4), 0)
        if k in (-1, 0, 1):
            _box(bm, (ix + 2.6, -4.6, 7.4), (2.2, 0.2, 0.8), 2 if k != 1 else 3)
    _finish("Shuto_TollBooth", bm, [m_conc, m_canopy, m_etc, m_amber, m_glass])


def build_tunnel_portal() -> None:
    _clear_scene()
    m_conc = _mat("Mat_TunnelConcrete", (0.30, 0.32, 0.34, 1.0), roughness=0.9)
    m_dark = _mat("Mat_TunnelInterior", (0.08, 0.09, 0.10, 1.0), roughness=0.95)
    m_sodium = _mat("Mat_TunnelSodium", (1.0, 0.68, 0.24, 1.0), emission=(1.0, 0.68, 0.24, 1.0), emission_strength=9.0)
    m_warn = _mat("Mat_HazardYellow", (0.95, 0.72, 0.08, 1.0), roughness=0.4)
    bm = bmesh.new()
    # Heavy portal arch walls & roof
    for sx in (-1.0, 1.0):
        _box(bm, (sx * 9.0, 0.0, 4.4), (2.4, 8.0, 8.8), 0)
        _box(bm, (sx * 7.8, -4.05, 2.2), (0.5, 0.15, 4.0), 3)
    _box(bm, (0.0, 0.0, 8.2), (20.4, 8.0, 2.4), 0)
    # Suspended jet-fan cylinders under portal roof
    for ox in (-3.2, 3.2):
        _cyl(bm, (ox, 1.0, 6.2), 0.62, 0.62, 2.8, 1, segments=14, axis="Y")
    # Overhead sodium light bars
    for sy in (-2.0, 2.0):
        for ox in (-4.8, 4.8):
            _box(bm, (ox, sy, 6.95), (2.2, 0.35, 0.15), 2)
    _finish("Shuto_TunnelPortal", bm, [m_conc, m_dark, m_sodium, m_warn])


def build_concrete_pillar() -> None:
    _clear_scene()
    m_conc = _mat("Mat_ViaductConcrete", (0.38, 0.40, 0.43, 1.0), roughness=0.9)
    bm = bmesh.new()
    _box(bm, (0.0, 0.0, 7.0), (2.6, 2.4, 14.0), 0)
    _box(bm, (0.0, 0.0, 13.8), (11.5, 3.0, 1.8), 0)
    _box(bm, (0.0, 0.0, 0.6), (3.6, 3.4, 1.2), 0)
    _finish("Shuto_ConcretePillar", bm, [m_conc])


def build_tokyo_red_tower() -> None:
    _clear_scene()
    m_red = _mat("Mat_TowerRed", (0.88, 0.22, 0.12, 1.0), metallic=0.35, roughness=0.45, emission=(0.95, 0.26, 0.10, 1.0), emission_strength=1.4)
    m_white = _mat("Mat_TowerWhite", (0.94, 0.92, 0.90, 1.0), metallic=0.3, roughness=0.4, emission=(1.0, 0.94, 0.86, 1.0), emission_strength=1.5)
    m_obs = _mat("Mat_TowerDeck", (1.0, 0.84, 0.56, 1.0), emission=(1.0, 0.78, 0.42, 1.0), emission_strength=4.5)
    bm = bmesh.new()
    # 4 sweeping tapered steel legs (simplified architectural lattice silhouette)
    levels = [
        (0.0, 26.0, 0),
        (28.0, 18.0, 1),
        (56.0, 11.5, 0),
        (88.0, 7.2, 1),
        (124.0, 4.0, 0),
        (165.0, 2.2, 1),
    ]
    for i in range(len(levels) - 1):
        z0, r0, mi = levels[i]
        z1, r1, _ = levels[i + 1]
        zm = (z0 + z1) * 0.5
        dz = z1 - z0
        rm = (r0 + r1) * 0.5
        tilt = math.atan2(r0 - r1, dz)
        for sx in (-1.0, 1.0):
            for sy in (-1.0, 1.0):
                _box(bm, (sx * rm, sy * rm, zm), (2.2, 2.2, dz * 1.04), mi, rot=(sy * tilt, -sx * tilt, 0.0))
        _box(bm, (0.0, r1, z1), (r1 * 2.1, 1.4, 1.4), mi)
        _box(bm, (0.0, -r1, z1), (r1 * 2.1, 1.4, 1.4), mi)
        _box(bm, (r1, 0.0, z1), (1.4, r1 * 2.1, 1.4), mi)
        _box(bm, (-r1, 0.0, z1), (1.4, r1 * 2.1, 1.4), mi)
    # Main & Upper observation decks + glowing spire
    _box(bm, (0.0, 0.0, 62.0), (22.0, 22.0, 8.0), 2)
    _box(bm, (0.0, 0.0, 128.0), (12.0, 12.0, 6.0), 2)
    _cyl(bm, (0.0, 0.0, 192.0), 1.6, 0.35, 58.0, 1, segments=10)
    _finish("Tokyo_RedTower", bm, [m_red, m_white, m_obs])


def build_suspension_bridge() -> None:
    _clear_scene()
    m_white = _mat("Mat_BridgeTower", (0.86, 0.88, 0.92, 1.0), metallic=0.35, roughness=0.45, emission=(0.76, 0.84, 1.0, 1.0), emission_strength=0.6)
    m_cable = _mat("Mat_BridgeCable", (0.72, 0.78, 0.86, 1.0), metallic=0.6, roughness=0.35, emission=(0.86, 0.92, 1.0, 1.0), emission_strength=1.2)
    m_deck = _mat("Mat_BridgeDeck", (0.20, 0.22, 0.26, 1.0), roughness=0.8)
    m_led = _mat("Mat_BridgeBeacon", (1.0, 0.24, 0.18, 1.0), emission=(1.0, 0.20, 0.14, 1.0), emission_strength=8.0)
    bm = bmesh.new()
    # Twin H-towers straddling bridge deck
    for ty in (-65.0, 65.0):
        for sx in (-1.0, 1.0):
            _box(bm, (sx * 16.0, ty, 38.0), (3.6, 3.8, 76.0), 0)
            _box(bm, (sx * 16.0, ty, 77.5), (1.0, 1.0, 3.0), 3)
        for cz in (26.0, 48.0, 68.0):
            _box(bm, (0.0, ty, cz), (32.0, 2.8, 3.2), 0)
    # Main steel deck truss span
    _box(bm, (0.0, 0.0, 18.0), (28.0, 240.0, 3.4), 2)
    # Catenary main suspension cables & vertical hangers
    for sx in (-1.0, 1.0):
        n_seg = 16
        for i in range(n_seg):
            t0 = (i / n_seg) * 2.0 - 1.0
            t1 = ((i + 1) / n_seg) * 2.0 - 1.0
            tm = (t0 + t1) * 0.5
            ym = tm * 65.0
            zm = 24.0 + 46.0 * (tm * tm)
            slope = math.atan2(92.0 * tm, 65.0)
            _box(bm, (sx * 16.0, ym, zm), (0.9, 9.2, 0.9), 1, rot=(slope, 0.0, 0.0))
            _cyl(bm, (sx * 16.0, ym, (zm + 19.0) * 0.5), 0.22, 0.22, max(2.0, zm - 19.0), 1, segments=6)
    _finish("Tokyo_SuspensionBridge", bm, [m_white, m_cable, m_deck, m_led])


def build_skyscraper(name: str, w: float, d: float, h: float, style: str, accent: Tuple[float, float, float, float]) -> None:
    _clear_scene()
    m_body = _mat("Mat_BuildingBody", (0.10, 0.12, 0.16, 1.0), metallic=0.45, roughness=0.45)
    m_win = _mat("Mat_BuildingWindows", (0.28, 0.36, 0.48, 1.0), metallic=0.72, roughness=0.14, emission=accent, emission_strength=2.2)
    m_beacon = _mat("Mat_RoofBeacon", (1.0, 0.12, 0.10, 1.0), emission=(1.0, 0.12, 0.10, 1.0), emission_strength=9.0)
    bm = bmesh.new()
    if style == "stepped":
        _box(bm, (0.0, 0.0, h * 0.35), (w, d, h * 0.70), 0)
        _box(bm, (0.0, 0.0, h * 0.80), (w * 0.76, d * 0.76, h * 0.32), 0)
        _box(bm, (0.0, 0.0, h * 0.98), (w * 0.42, d * 0.42, h * 0.16), 0)
        for fz in range(8, int(h * 0.68), 6):
            for ox in (-w * 0.34, -w * 0.11, w * 0.11, w * 0.34):
                _box(bm, (ox, -d * 0.5 - 0.12, fz), (w * 0.16, 0.20, 2.2), 1)
                _box(bm, (ox, d * 0.5 + 0.12, fz), (w * 0.16, 0.20, 2.2), 1)
            for oy in (-d * 0.30, 0.0, d * 0.30):
                _box(bm, (-w * 0.5 - 0.12, oy, fz), (0.20, d * 0.20, 2.2), 1)
                _box(bm, (w * 0.5 + 0.12, oy, fz), (0.20, d * 0.20, 2.2), 1)
    elif style == "hex":
        _cyl(bm, (0.0, 0.0, h * 0.5), w * 0.58, w * 0.52, h, 0, segments=6)
        for fz in range(10, int(h - 6), 8):
            rad = (w * 0.58) * (1.0 - fz / (h * 8.0)) + 0.22
            _cyl(bm, (0.0, 0.0, fz), rad, rad, 1.35, 1, segments=6)
    else:
        _box(bm, (0.0, 0.0, h * 0.5), (w, d, h), 0)
        for fz in range(8, int(h - 4), 6):
            for ox in (-w * 0.30, 0.0, w * 0.30):
                _box(bm, (ox, -d * 0.5 - 0.12, fz), (w * 0.22, 0.18, 2.6), 1)
                _box(bm, (ox, d * 0.5 + 0.12, fz), (w * 0.22, 0.18, 2.6), 1)
        _box(bm, (0.0, 0.0, h + 1.4), (w * 0.96, d * 0.96, 0.55), 1)
    _cyl(bm, (0.0, 0.0, h + 5.0), 0.35, 0.18, 9.0, 0, segments=6)
    _box(bm, (0.0, 0.0, h + 9.6), (0.8, 0.8, 0.8), 2)
    _finish(name, bm, [m_body, m_win, m_beacon])


def build_gantry_crane() -> None:
    _clear_scene()
    m_red = _mat("Mat_CraneRed", (0.78, 0.16, 0.14, 1.0), metallic=0.45, roughness=0.55)
    m_white = _mat("Mat_CraneWhite", (0.86, 0.86, 0.88, 1.0), metallic=0.35, roughness=0.5)
    m_beacon = _mat("Mat_CraneBeacon", (1.0, 0.25, 0.15, 1.0), emission=(1.0, 0.25, 0.12, 1.0), emission_strength=6.0)
    bm = bmesh.new()
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            _box(bm, (sx * 10.0, sy * 6.0, 17.0), (1.4, 1.4, 34.0), 0)
    _box(bm, (0.0, 0.0, 22.0), (22.0, 13.0, 2.2), 1)
    _box(bm, (-8.0, 0.0, 34.0), (54.0, 3.2, 2.8), 0)
    _box(bm, (-34.0, 0.0, 35.8), (1.2, 1.2, 1.2), 2)
    _finish("Tokyo_BayGantryCrane", bm, [m_red, m_white, m_beacon])


def build_traffic_truck() -> None:
    _clear_scene()
    m_cab = _mat("Mat_TruckCab", (0.88, 0.90, 0.92, 1.0), metallic=0.25, roughness=0.3)
    m_box = _mat("Mat_TruckCargo", (0.78, 0.82, 0.86, 1.0), metallic=0.35, roughness=0.45)
    m_trim = _mat("Mat_BlackTrim", (0.08, 0.09, 0.10, 1.0), roughness=0.7)
    m_hl = _mat("Mat_HeadlightGlow", (1.0, 0.94, 0.82, 1.0), emission=(1.0, 0.92, 0.78, 1.0), emission_strength=6.0)
    m_tl = _mat("Mat_TaillightGlow", (1.0, 0.10, 0.06, 1.0), emission=(1.0, 0.12, 0.06, 1.0), emission_strength=5.5)
    bm = bmesh.new()
    _box(bm, (0.0, -2.55, 1.45), (2.06, 1.75, 1.95), 0)
    _box(bm, (0.0, -3.44, 1.85), (1.92, 0.08, 0.78), 2)
    _box(bm, (0.0, 0.95, 1.95), (2.18, 5.10, 2.45), 1)
    _box(bm, (0.0, 0.40, 0.62), (1.95, 6.40, 0.35), 2)
    for ay in (-2.55, 1.85):
        for sx in (-1.0, 1.0):
            _cyl(bm, (sx * 0.96, ay, 0.42), 0.42, 0.42, 0.28, 2, segments=16, axis="X")
    for sx in (-1.0, 1.0):
        _box(bm, (sx * 0.76, -3.45, 0.90), (0.34, 0.06, 0.18), 3)
        _box(bm, (sx * 0.82, 3.52, 0.88), (0.42, 0.06, 0.18), 4)
    _finish("Traffic_DeliveryTruck", bm, [m_cab, m_box, m_trim, m_hl, m_tl])


def build_traffic_sedan() -> None:
    _clear_scene()
    m_body = _mat("Mat_SedanBody", (0.76, 0.79, 0.82, 1.0), metallic=0.65, roughness=0.25)
    m_trim = _mat("Mat_BlackTrim", (0.07, 0.08, 0.10, 1.0), roughness=0.55)
    m_glass = _mat("Mat_Glass", (0.08, 0.11, 0.16, 1.0), roughness=0.06, metallic=0.2)
    m_hl = _mat("Mat_HeadlightGlow", (1.0, 0.95, 0.86, 1.0), emission=(1.0, 0.94, 0.82, 1.0), emission_strength=6.0)
    m_tl = _mat("Mat_TaillightGlow", (1.0, 0.10, 0.06, 1.0), emission=(1.0, 0.12, 0.06, 1.0), emission_strength=5.5)
    bm = bmesh.new()
    _box(bm, (0.0, 0.0, 0.56), (1.72, 4.42, 0.62), 0)
    _box(bm, (0.0, 0.15, 1.12), (1.44, 2.15, 0.56), 2)
    _box(bm, (0.0, 0.15, 1.38), (1.36, 1.55, 0.08), 0)
    for ay in (-1.32, 1.32):
        for sx in (-1.0, 1.0):
            _cyl(bm, (sx * 0.78, ay, 0.31), 0.31, 0.31, 0.22, 1, segments=16, axis="X")
    for sx in (-1.0, 1.0):
        _box(bm, (sx * 0.62, -2.22, 0.62), (0.34, 0.06, 0.14), 3)
        _box(bm, (sx * 0.62, 2.22, 0.66), (0.38, 0.06, 0.14), 4)
    _finish("Traffic_CommuterSedan", bm, [m_body, m_trim, m_glass, m_hl, m_tl])


def main() -> None:
    build_sign_gantry()
    build_street_lamp()
    build_toll_booth()
    build_tunnel_portal()
    build_concrete_pillar()
    build_tokyo_red_tower()
    build_suspension_bridge()
    build_skyscraper("Skyscraper_ShiodomeTower", 28.0, 22.0, 130.0, "stepped", (0.72, 0.86, 1.0, 1.0))
    build_skyscraper("Skyscraper_RoppongiHex", 32.0, 32.0, 165.0, "hex", (1.0, 0.84, 0.58, 1.0))
    build_skyscraper("Skyscraper_MarunouchiGlass", 24.0, 24.0, 108.0, "glass", (0.62, 0.90, 1.0, 1.0))
    build_gantry_crane()
    build_traffic_truck()
    build_traffic_sedan()
    print("[WGMT-ENV] DONE total=13")


if __name__ == "__main__":
    main()
