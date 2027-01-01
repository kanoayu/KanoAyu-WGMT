"""Blender 5.3 generator for Tokyo Shuto Expressway landmarks & traffic vehicles.

Produces 16 FBX assets (+ saved .blend sources):
1. Shuto_OverheadSignGantry
2. Shuto_OverheadSignGantry2 (Shiba Park / Haneda variant)
3. Shuto_StreetLamp_Double
4. Shuto_TollBooth
5. Shuto_TunnelPortal
6. Shuto_ConcretePillar
7. Tokyo_RedTower
8. Tokyo_SuspensionBridge
9. Tokyo_OdaibaFerrisWheel (115m Palette Town homage)
10. Tokyo_OdaibaSphereBldg (Odaiba TV station sphere grid homage)
11. Skyscraper_ShiodomeTower
12. Skyscraper_RoppongiHex
13. Skyscraper_MarunouchiGlass
14. Tokyo_BayGantryCrane
15. Traffic_DeliveryTruck
16. Traffic_CommuterSedan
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


TEX_DIR = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Resources", "Textures")


def _uv_layer(bm: bmesh.types.BMesh):
    return bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")


def _link_tex(mat: bpy.types.Material, bsdf, tex_filename: str, input_name: str = "Base Color") -> None:
    path = os.path.join(TEX_DIR, tex_filename)
    if not os.path.exists(path):
        return
    img = bpy.data.images.load(path, check_existing=True)
    node = mat.node_tree.nodes.new("ShaderNodeTexImage")
    node.image = img
    if input_name in bsdf.inputs:
        mat.node_tree.links.new(node.outputs["Color"], bsdf.inputs[input_name])


def _sign_board_box(
    bm: bmesh.types.BMesh,
    center: Tuple[float, float, float],
    w: float,
    h: float,
    depth: float,
    mat_idx: int,
    edge_mat_idx: int,
) -> None:
    """Create closed 3D signboard box with outward UVs on both -Y and +Y faces."""
    uv = _uv_layer(bm)
    hw, hh, hd = w * 0.5, h * 0.5, depth * 0.5
    cx, cy, cz = center

    # Front (-Y) ring and back (+Y) ring
    f_bl = bm.verts.new((cx - hw, cy - hd, cz - hh))
    f_br = bm.verts.new((cx + hw, cy - hd, cz - hh))
    f_tr = bm.verts.new((cx + hw, cy - hd, cz + hh))
    f_tl = bm.verts.new((cx - hw, cy - hd, cz + hh))

    b_bl = bm.verts.new((cx - hw, cy + hd, cz - hh))
    b_br = bm.verts.new((cx + hw, cy + hd, cz - hh))
    b_tr = bm.verts.new((cx + hw, cy + hd, cz + hh))
    b_tl = bm.verts.new((cx - hw, cy + hd, cz + hh))

    # Front (-Y) face: left-to-right when viewed from approaching traffic (-Y looking +Y)
    f_front = bm.faces.new((f_bl, f_br, f_tr, f_tl))
    f_front.material_index = mat_idx
    f_front.smooth = False
    for loop, uv_co in zip(f_front.loops, [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]):
        loop[uv].uv = uv_co

    # Back (+Y) face: left-to-right when viewed from behind (+Y looking -Y)
    f_back = bm.faces.new((b_br, b_bl, b_tl, b_tr))
    f_back.material_index = mat_idx
    f_back.smooth = False
    for loop, uv_co in zip(f_back.loops, [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]):
        loop[uv].uv = uv_co

    # Thin side trim faces
    side_quads = [
        (b_bl, f_bl, f_tl, b_tl),
        (f_br, b_br, b_tr, f_tr),
        (f_tl, f_tr, b_tr, b_tl),
        (b_bl, b_br, f_br, f_bl),
    ]
    for q in side_quads:
        fs = bm.faces.new(q)
        fs.material_index = edge_mat_idx
        fs.smooth = False


def _apply_box_uv(bm: bmesh.types.BMesh, scale_u: float = 0.032, scale_v: float = 0.025) -> None:
    uv = _uv_layer(bm)
    for f in bm.faces:
        n = f.normal
        for loop in f.loops:
            co = loop.vert.co
            if abs(n.y) >= abs(n.x) and abs(n.y) >= abs(n.z):
                loop[uv].uv = (co.x * scale_u, co.z * scale_v)
            elif abs(n.x) >= abs(n.z):
                loop[uv].uv = (co.y * scale_u, co.z * scale_v)
            else:
                loop[uv].uv = (co.x * scale_u, co.y * scale_u)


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
    m_sign_c1 = _mat("Mat_SignC1Kanji", (1.0, 1.0, 1.0, 1.0), roughness=0.28, emission=(0.85, 0.95, 0.88, 1.0), emission_strength=0.65)
    _link_tex(m_sign_c1, _get_principled(m_sign_c1), "Sign_Shuto_C1.png", "Base Color")
    _link_tex(m_sign_c1, _get_principled(m_sign_c1), "Sign_Shuto_C1.png", "Emission Color")
    m_sign_w = _mat("Mat_SignWanganKanji", (1.0, 1.0, 1.0, 1.0), roughness=0.28, emission=(0.85, 0.95, 0.88, 1.0), emission_strength=0.65)
    _link_tex(m_sign_w, _get_principled(m_sign_w), "Sign_Shuto_Wangan.png", "Base Color")
    _link_tex(m_sign_w, _get_principled(m_sign_w), "Sign_Shuto_Wangan.png", "Emission Color")
    m_lamp = _mat("Mat_GantryLamp", (1.0, 0.92, 0.72, 1.0), emission=(1.0, 0.90, 0.65, 1.0), emission_strength=6.0)
    bm = bmesh.new()
    span = 16.4
    h = 7.6
    for sx in (-1.0, 1.0):
        _box(bm, (sx * span * 0.5, 0.0, h * 0.5), (0.65, 0.65, h), 0)
        _box(bm, (sx * span * 0.5, 0.0, 0.5), (1.1, 1.1, 1.0), 0)
    _box(bm, (0.0, 0.25, h - 0.3), (span + 0.6, 0.42, 0.42), 0)
    _box(bm, (0.0, 0.25, h - 1.5), (span + 0.6, 0.42, 0.42), 0)
    for k in range(-6, 7):
        _box(bm, (k * 1.2, 0.25, h - 0.9), (0.14, 0.14, 1.25), 0, rot=(0.0, 0.55 if k % 2 == 0 else -0.55, 0.0))
    # Dual unobstructed double-sided UV-mapped green Japanese expressway signboards
    for ox, smi in ((-3.5, 1), (3.5, 2)):
        _box(bm, (ox, -0.30, h - 0.9), (5.88, 0.16, 2.82), 0)
        _sign_board_box(bm, (ox, -0.52, h - 0.9), 5.65, 2.65, 0.14, smi, 0)
        _box(bm, (ox, -0.92, h - 2.38), (3.8, 0.16, 0.10), 3)
    _finish("Shuto_OverheadSignGantry", bm, [m_steel, m_sign_c1, m_sign_w, m_lamp])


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
    m_etc = _mat("Mat_SignETCKanji", (1.0, 1.0, 1.0, 1.0), roughness=0.25, emission=(0.88, 0.78, 1.0, 1.0), emission_strength=1.1)
    _link_tex(m_etc, _get_principled(m_etc), "Sign_ETC_Toll.png", "Base Color")
    _link_tex(m_etc, _get_principled(m_etc), "Sign_ETC_Toll.png", "Emission Color")
    m_amber = _mat("Mat_TollYellow", (1.0, 0.68, 0.12, 1.0), emission=(1.0, 0.70, 0.14, 1.0), emission_strength=5.0)
    m_glass = _mat("Mat_BoothGlass", (0.14, 0.20, 0.26, 1.0), roughness=0.08, metallic=0.2)
    bm = bmesh.new()
    # Canopy covering 4 toll lanes
    _box(bm, (0.0, 0.0, 7.4), (24.0, 9.0, 1.4), 1)
    _sign_board_box(bm, (0.0, -4.62, 7.4), 18.0, 1.38, 0.16, 2, 1)
    # 5 toll islands & glass booths
    for k in range(-2, 3):
        ix = k * 5.2
        _box(bm, (ix, 0.0, 0.55), (1.4, 8.2, 1.1), 0)
        _box(bm, (ix, 0.0, 2.2), (1.25, 2.4, 2.2), 4)
        _box(bm, (ix, 0.0, 3.6), (1.35, 2.6, 0.6), 1)
        _box(bm, (ix, -1.25, 5.2), (0.35, 0.35, 4.4), 0)
        _box(bm, (ix, 1.25, 5.2), (0.35, 0.35, 4.4), 0)
        if k in (-1, 0, 1):
            _box(bm, (ix + 2.6, -4.62, 6.2), (2.2, 0.16, 0.5), 3)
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
    m_body = _mat("Mat_BuildingBody", (0.07, 0.09, 0.13, 1.0), metallic=0.55, roughness=0.38)
    m_win = _mat("Mat_SkyscraperCurtainWall", (0.85, 0.90, 1.0, 1.0), metallic=0.65, roughness=0.14, emission=(1.0, 1.0, 1.0, 1.0), emission_strength=1.4)
    _link_tex(m_win, _get_principled(m_win), "Skyscraper_Windows_Albedo.png", "Base Color")
    _link_tex(m_win, _get_principled(m_win), "Skyscraper_Windows_Emission.png", "Emission Color")
    m_beacon = _mat("Mat_RoofBeacon", (1.0, 0.12, 0.10, 1.0), emission=(1.0, 0.12, 0.10, 1.0), emission_strength=10.0)
    bm = bmesh.new()
    if style == "stepped":
        _box(bm, (0.0, 0.0, h * 0.35), (w, d, h * 0.70), 1)
        _box(bm, (0.0, 0.0, h * 0.80), (w * 0.76, d * 0.76, h * 0.32), 1)
        _box(bm, (0.0, 0.0, h * 0.98), (w * 0.42, d * 0.42, h * 0.16), 0)
        # Architectural dark corner mullions
        for sx in (-1.0, 1.0):
            for sy in (-1.0, 1.0):
                _box(bm, (sx * w * 0.5, sy * d * 0.5, h * 0.35), (1.4, 1.4, h * 0.71), 0)
    elif style == "hex":
        _cyl(bm, (0.0, 0.0, h * 0.5), w * 0.58, w * 0.52, h, 1, segments=6)
        _cyl(bm, (0.0, 0.0, h + 1.8), w * 0.50, w * 0.46, 3.6, 0, segments=6)
    else:
        _box(bm, (0.0, 0.0, h * 0.5), (w, d, h), 1)
        for sx in (-1.0, 1.0):
            for sy in (-1.0, 1.0):
                _box(bm, (sx * w * 0.5, sy * d * 0.5, h * 0.5), (1.2, 1.2, h + 1.0), 0)
        _box(bm, (0.0, 0.0, h + 1.4), (w * 0.94, d * 0.94, 2.8), 0)
    _apply_box_uv(bm, scale_u=0.036, scale_v=0.022)
    _cyl(bm, (0.0, 0.0, h + 6.0), 0.35, 0.18, 9.0, 0, segments=6)
    _box(bm, (0.0, 0.0, h + 10.6), (0.8, 0.8, 0.8), 2)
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
    """Detailed WMMT-homage yellow express cab-over box truck (KANOAYU EXPRESS)."""
    _clear_scene()
    m_cab = _mat("Mat_TruckCab", (0.94, 0.95, 0.96, 1.0), metallic=0.28, roughness=0.24)
    m_box = _mat("Mat_TruckCargoBox", (0.96, 0.80, 0.14, 1.0), metallic=0.18, roughness=0.38)
    _link_tex(m_box, _get_principled(m_box), "Truck_KanoAyuExpress_Albedo.png", "Base Color")
    m_trim = _mat("Mat_BlackTrim", (0.06, 0.065, 0.075, 1.0), roughness=0.58)
    m_chrome = _mat("Mat_Chrome", (0.88, 0.90, 0.94, 1.0), metallic=0.95, roughness=0.12)
    m_glass = _mat("Mat_Glass", (0.04, 0.07, 0.12, 1.0), metallic=0.35, roughness=0.05)
    m_tire = _mat("Mat_TireRubber", (0.045, 0.048, 0.054, 1.0), roughness=0.78)
    m_rim = _mat("Mat_WheelRim", (0.76, 0.78, 0.82, 1.0), metallic=0.88, roughness=0.22)
    m_hl = _mat("Mat_HeadlightGlow", (1.0, 0.95, 0.84, 1.0), emission=(1.0, 0.92, 0.78, 1.0), emission_strength=6.5)
    m_tl = _mat("Mat_TaillightGlow", (1.0, 0.09, 0.05, 1.0), emission=(1.0, 0.10, 0.05, 1.0), emission_strength=6.0)
    m_turn = _mat("Mat_TurnSignal", (1.0, 0.54, 0.06, 1.0), emission=(1.0, 0.52, 0.06, 1.0), emission_strength=3.8)
    m_plate = _mat("Mat_LicensePlate", (0.92, 0.94, 0.92, 1.0), roughness=0.32)
    _link_tex(m_plate, _get_principled(m_plate), "License_Plate_JDM.png", "Base Color")

    bm = bmesh.new()
    # Sculpted cab-over cabin (white/silver) + sloped windshield + side windows
    _box(bm, (0.0, -2.55, 1.48), (2.06, 1.78, 1.88), 0)
    _box(bm, (0.0, -2.42, 2.58), (1.98, 1.38, 0.42), 0, rot=(0.30, 0.0, 0.0))  # Aero roof wind deflector
    _box(bm, (0.0, -3.45, 1.92), (1.90, 0.08, 0.74), 4)  # Windshield
    for sx in (-1.0, 1.0):
        _box(bm, (sx * 1.04, -2.62, 1.88), (0.06, 1.12, 0.66), 4)  # Side window
        # Tubular commercial side mirrors
        _box(bm, (sx * 1.18, -3.05, 1.94), (0.28, 0.05, 0.05), 2)
        _box(bm, (sx * 1.28, -3.05, 1.78), (0.08, 0.14, 0.36), 2)
    # Chrome front radiator grille & steel bumper
    _box(bm, (0.0, -3.46, 1.24), (1.58, 0.08, 0.36), 3)
    _box(bm, (0.0, -3.48, 0.78), (2.10, 0.18, 0.28), 2)
    _box(bm, (0.0, -3.57, 0.78), (0.36, 0.03, 0.18), 10)

    # Corrugated Yellow Cargo Box (UV-mapped nicely to KANOAYU EXPRESS artwork)
    _box(bm, (0.0, 1.02, 2.02), (2.22, 5.12, 2.52), 1)
    uv = bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        if f.material_index != 1:
            continue
        n = f.normal
        for loop in f.loops:
            co = loop.vert.co
            if abs(n.x) > 0.7:
                u = (co.y - (-1.54)) / 5.12
                if n.x < 0:
                    u = 1.0 - u
                v = (co.z - 0.76) / 2.52
                loop[uv].uv = (max(0.0, min(1.0, u)), max(0.0, min(1.0, v)))
            elif abs(n.y) > 0.7:
                # Rear shutter face: clean yellow/silver frame with safety strip (no mirrored side logo!)
                u = 0.04 + ((co.x + 1.11) / 2.22) * 0.06
                v = (co.z - 0.76) / 2.52
                loop[uv].uv = (max(0.0, min(1.0, u)), max(0.0, min(1.0, v)))
            else:
                loop[uv].uv = (0.05, 0.05)

    # Aluminum frame trim rails, rear bumper & amber roof marker LEDs
    _box(bm, (0.0, 0.38, 0.62), (1.92, 6.45, 0.30), 2)
    _box(bm, (0.0, 3.60, 0.66), (2.18, 0.14, 0.24), 3)
    _box(bm, (0.0, 3.68, 0.88), (0.36, 0.03, 0.18), 10)
    for sx in (-1.0, 1.0):
        _box(bm, (sx * 1.06, 0.95, 0.56), (0.08, 3.10, 0.08), 3)  # Side underrun guard
        _box(bm, (sx * 0.96, 3.59, 3.18), (0.14, 0.06, 0.09), 9)  # Rear top amber markers
        _box(bm, (sx * 0.78, -3.49, 0.98), (0.36, 0.07, 0.20), 7)  # Headlamps
        _box(bm, (sx * 0.98, -3.49, 0.98), (0.10, 0.07, 0.20), 9)  # Front blinkers
        # Rear 3-chamber brake/tail/turn lamp pods
        _box(bm, (sx * 0.78, 3.60, 0.88), (0.48, 0.08, 0.20), 2)
        _box(bm, (sx * 0.72, 3.65, 0.88), (0.26, 0.04, 0.14), 8)
        _box(bm, (sx * 0.93, 3.65, 0.88), (0.12, 0.04, 0.14), 9)
        # Rear roll-up shutter vertical frame bars
        _box(bm, (sx * 0.42, 3.59, 2.02), (0.045, 0.04, 2.28), 3)

    # 6 Detailed wheels (dual rear axle)
    for ay, dual in [(-2.55, False), (1.88, True)]:
        for sx in (-1.0, 1.0):
            xs = (sx * 0.76, sx * 1.02) if dual else (sx * 0.98,)
            for wx in xs:
                _cyl(bm, (wx, ay, 0.42), 0.42, 0.42, 0.22, 5, segments=20, axis="X")
                _cyl(bm, (wx + sx * 0.02, ay, 0.42), 0.24, 0.24, 0.24, 6, segments=16, axis="X")

    _finish("Traffic_DeliveryTruck", bm, [m_cab, m_box, m_trim, m_chrome, m_glass, m_tire, m_rim, m_hl, m_tl, m_turn, m_plate])


def build_traffic_sedan() -> None:
    """Detailed 3-box Tokyo highway commuter sedan / night taxi with glass, interior & alloy rims."""
    _clear_scene()
    m_body = _mat("Mat_SedanBody", (0.78, 0.82, 0.86, 1.0), metallic=0.68, roughness=0.22)
    m_trim = _mat("Mat_BlackTrim", (0.06, 0.068, 0.082, 1.0), roughness=0.52)
    m_chrome = _mat("Mat_Chrome", (0.90, 0.92, 0.96, 1.0), metallic=0.95, roughness=0.10)
    m_glass = _mat("Mat_Glass", (0.04, 0.07, 0.12, 1.0), roughness=0.04, metallic=0.35)
    m_tire = _mat("Mat_TireRubber", (0.045, 0.048, 0.054, 1.0), roughness=0.78)
    m_rim = _mat("Mat_WheelRim", (0.80, 0.82, 0.86, 1.0), metallic=0.90, roughness=0.20)
    m_hl = _mat("Mat_HeadlightGlow", (1.0, 0.95, 0.86, 1.0), emission=(1.0, 0.94, 0.82, 1.0), emission_strength=6.8)
    m_tl = _mat("Mat_TaillightGlow", (1.0, 0.08, 0.04, 1.0), emission=(1.0, 0.10, 0.05, 1.0), emission_strength=6.5)
    m_turn = _mat("Mat_TurnSignal", (1.0, 0.56, 0.06, 1.0), emission=(1.0, 0.54, 0.06, 1.0), emission_strength=3.6)
    m_plate = _mat("Mat_LicensePlate", (0.92, 0.94, 0.92, 1.0), roughness=0.32)
    _link_tex(m_plate, _get_principled(m_plate), "License_Plate_JDM.png", "Base Color")

    bm = bmesh.new()
    # Sculpted 3-box body with beveled edges & sloped greenhouse (no raw 90-deg cube!)
    def _bev_box(center, size, mat_i, rot=(0.0, 0.0, 0.0), bev=0.045):
        m = Matrix.Translation(center) @ Matrix.Rotation(rot[2], 4, "Z") @ Matrix.Rotation(rot[1], 4, "Y") @ Matrix.Rotation(rot[0], 4, "X") @ Matrix.Diagonal((size[0], size[1], size[2], 1.0))
        ret = bmesh.ops.create_cube(bm, size=1.0, matrix=m)
        verts = ret["verts"]
        edges = list({e for v in verts for e in v.link_edges})
        faces = list({f for v in verts for f in v.link_faces})
        for f in faces:
            f.material_index = mat_i
            f.smooth = True
        b_ret = bmesh.ops.bevel(bm, geom=edges, offset=bev, segments=2, affect="EDGES", clamp_overlap=True)
        for v in b_ret.get("verts", []):
            for f in v.link_faces:
                if f.is_valid:
                    f.material_index = mat_i
                    f.smooth = True

    _bev_box((0.0, 0.0, 0.56), (1.76, 4.46, 0.50), 0, bev=0.075)
    _bev_box((0.0, -1.44, 0.78), (1.68, 1.40, 0.22), 0, rot=(0.08, 0.0, 0.0), bev=0.055)
    _bev_box((0.0, 1.54, 0.82), (1.68, 1.16, 0.24), 0, rot=(-0.03, 0.0, 0.0), bev=0.055)
    # Tapered glass greenhouse (sloped windshield + sloped rear window)
    g_ret = bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Translation((0.0, 0.14, 1.12)) @ Matrix.Diagonal((1.44, 2.24, 0.52, 1.0)))
    for v in g_ret["verts"]:
        if v.co.z > 1.12:
            v.co.x *= 0.88
            v.co.y = v.co.y * 0.70 + 0.16
    for f in {f for v in g_ret["verts"] for f in v.link_faces}:
        f.material_index = 3
        f.smooth = True
    _bev_box((0.0, 0.16, 1.39), (1.30, 1.54, 0.07), 0, bev=0.025)
    # Subtle Tokyo taxi glowing roof lantern + side mirrors + B-pillars
    _bev_box((0.0, 0.18, 1.47), (0.24, 0.14, 0.09), 8, bev=0.02)
    for sx in (-1.0, 1.0):
        _bev_box((sx * 0.94, -0.58, 0.94), (0.16, 0.12, 0.09), 0, bev=0.025)
        _box(bm, (sx * 0.70, 0.16, 1.14), (0.04, 0.08, 0.50), 1)
    # Subtle Tokyo grille, wrap-around lamps & wide rear light cluster
    _box(bm, (0.0, -2.26, 0.56), (0.82, 0.08, 0.22), 2)
    _box(bm, (0.0, -2.28, 0.56), (0.72, 0.06, 0.16), 1)
    _box(bm, (0.0, -2.29, 0.36), (0.34, 0.03, 0.17), 9)
    _box(bm, (0.0, 2.27, 0.62), (0.34, 0.03, 0.17), 9)
    _box(bm, (0.0, 2.26, 0.80), (1.62, 0.08, 0.05), 2)
    for sx in (-1.0, 1.0):
        _box(bm, (sx * 0.62, -2.24, 0.64), (0.48, 0.09, 0.15), 6)
        _box(bm, (sx * 0.62, 2.24, 0.70), (0.54, 0.09, 0.16), 7)
        _box(bm, (sx * 0.42, 2.27, 0.70), (0.14, 0.05, 0.07), 8)
    # 4 Multi-spoke wheels
    for ay in (-1.36, 1.36):
        for sx in (-1.0, 1.0):
            _cyl(bm, (sx * 0.80, ay, 0.32), 0.32, 0.32, 0.22, 4, segments=20, axis="X")
            _cyl(bm, (sx * 0.83, ay, 0.32), 0.21, 0.21, 0.20, 5, segments=16, axis="X")

    _finish("Traffic_CommuterSedan", bm, [m_body, m_trim, m_chrome, m_glass, m_tire, m_rim, m_hl, m_tl, m_turn, m_plate])


def build_sign_gantry2() -> None:
    _clear_scene()
    m_steel = _mat("Mat_SteelTruss", (0.28, 0.31, 0.35, 1.0), metallic=0.82, roughness=0.45)
    m_sign_c1s = _mat("Mat_SignC1ShibaKanji", (1.0, 1.0, 1.0, 1.0), roughness=0.28, emission=(0.85, 0.95, 0.88, 1.0), emission_strength=0.65)
    _link_tex(m_sign_c1s, _get_principled(m_sign_c1s), "Sign_Shuto_C1_Shiba.png", "Base Color")
    _link_tex(m_sign_c1s, _get_principled(m_sign_c1s), "Sign_Shuto_C1_Shiba.png", "Emission Color")
    m_sign_wh = _mat("Mat_SignWanganHanedaKanji", (1.0, 1.0, 1.0, 1.0), roughness=0.28, emission=(0.85, 0.95, 0.88, 1.0), emission_strength=0.65)
    _link_tex(m_sign_wh, _get_principled(m_sign_wh), "Sign_Shuto_Wangan_Haneda.png", "Base Color")
    _link_tex(m_sign_wh, _get_principled(m_sign_wh), "Sign_Shuto_Wangan_Haneda.png", "Emission Color")
    m_lamp = _mat("Mat_GantryLamp", (1.0, 0.92, 0.72, 1.0), emission=(1.0, 0.90, 0.65, 1.0), emission_strength=6.0)
    bm = bmesh.new()
    span = 16.4
    h = 7.6
    for sx in (-1.0, 1.0):
        _box(bm, (sx * span * 0.5, 0.0, h * 0.5), (0.65, 0.65, h), 0)
        _box(bm, (sx * span * 0.5, 0.0, 0.5), (1.1, 1.1, 1.0), 0)
    _box(bm, (0.0, 0.25, h - 0.3), (span + 0.6, 0.42, 0.42), 0)
    _box(bm, (0.0, 0.25, h - 1.5), (span + 0.6, 0.42, 0.42), 0)
    for k in range(-6, 7):
        _box(bm, (k * 1.2, 0.25, h - 0.9), (0.14, 0.14, 1.25), 0, rot=(0.0, 0.55 if k % 2 == 0 else -0.55, 0.0))
    for ox, smi in ((-3.5, 1), (3.5, 2)):
        _box(bm, (ox, -0.30, h - 0.9), (5.88, 0.16, 2.82), 0)
        _sign_board_box(bm, (ox, -0.52, h - 0.9), 5.65, 2.65, 0.14, smi, 0)
        _box(bm, (ox, -0.92, h - 2.38), (3.8, 0.16, 0.10), 3)
    _finish("Shuto_OverheadSignGantry2", bm, [m_steel, m_sign_c1s, m_sign_wh, m_lamp])


def build_odaiba_ferris_wheel() -> None:
    """115m Odaiba Giant Ferris Wheel homage (twin white A-frame towers + glowing neon rim + gondolas)."""
    _clear_scene()
    m_steel = _mat("Mat_FerrisWhite", (0.90, 0.92, 0.96, 1.0), metallic=0.40, roughness=0.35)
    m_neon = _mat("Mat_FerrisNeon", (0.98, 0.56, 0.82, 1.0), emission=(1.0, 0.52, 0.86, 1.0), emission_strength=4.8)
    m_gold = _mat("Mat_FerrisGold", (1.0, 0.82, 0.36, 1.0), emission=(1.0, 0.78, 0.30, 1.0), emission_strength=5.5)
    m_base = _mat("Mat_FerrisBase", (0.20, 0.22, 0.26, 1.0), roughness=0.82)
    bm = bmesh.new()
    hub_z = 66.0
    radius = 52.0
    # Concrete base plinth
    _box(bm, (0.0, 0.0, 4.0), (64.0, 28.0, 8.0), 3)
    # Twin A-frame support legs
    for sy in (-7.5, 7.5):
        for sx in (-1.0, 1.0):
            leg_cx = sx * 16.0
            leg_cz = hub_z * 0.5 + 3.0
            tilt = sx * math.atan2(32.0, hub_z)
            _box(bm, (leg_cx, sy, leg_cz), (2.4, 2.4, 72.0), 0, rot=(0.0, tilt, 0.0))
    # Central axle hub
    _cyl(bm, (0.0, 0.0, hub_z), 4.2, 4.2, 18.0, 0, segments=16, axis="Y")
    # Rim rings + 24 radial spokes + glowing inner/outer neon bands + gondola pods
    n_seg = 24
    for i in range(n_seg):
        a0 = (i / n_seg) * math.pi * 2.0
        a1 = ((i + 1) / n_seg) * math.pi * 2.0
        am = (a0 + a1) * 0.5
        seg_len = 2.0 * radius * math.sin(math.pi / n_seg) * 1.04
        px = math.cos(am) * radius
        pz = hub_z + math.sin(am) * radius
        rim_mat = 1 if i % 2 == 0 else 2
        _box(bm, (px, -2.6, pz), (1.4, 1.4, seg_len), rim_mat, rot=(0.0, -am, 0.0))
        _box(bm, (px, 2.6, pz), (1.4, 1.4, seg_len), rim_mat, rot=(0.0, -am, 0.0))
        # Inner glowing accent ring at 0.62 radius
        pi_x = math.cos(am) * radius * 0.62
        pi_z = hub_z + math.sin(am) * radius * 0.62
        _box(bm, (pi_x, 0.0, pi_z), (1.1, 3.6, seg_len * 0.64), 2 if i % 2 == 0 else 1, rot=(0.0, -am, 0.0))
        # Spoke wire & gondola pod
        sx_mid = math.cos(a0) * radius * 0.5
        sz_mid = hub_z + math.sin(a0) * radius * 0.5
        _box(bm, (sx_mid, 0.0, sz_mid), (radius, 0.5, 0.5), 0, rot=(0.0, -a0, 0.0))
        gx = math.cos(a0) * (radius + 2.4)
        gz = hub_z + math.sin(a0) * (radius + 2.4)
        _box(bm, (gx, 0.0, gz), (3.8, 3.8, 4.2), 2 if i % 3 == 0 else 1)
    _finish("Tokyo_OdaibaFerrisWheel", bm, [m_steel, m_neon, m_gold, m_base])


def build_odaiba_sphere_bldg() -> None:
    """Odaiba futuristic TV station grid building homage with iconic giant suspended titanium sphere."""
    _clear_scene()
    m_grid = _mat("Mat_SphereFrame", (0.76, 0.80, 0.85, 1.0), metallic=0.65, roughness=0.32)
    m_sphere = _mat("Mat_SphereSilver", (0.86, 0.89, 0.94, 1.0), metallic=0.92, roughness=0.14, emission=(0.42, 0.52, 0.72, 1.0), emission_strength=0.45)
    m_win = _mat("Mat_SkyscraperCurtainWall", (0.85, 0.90, 1.0, 1.0), metallic=0.65, roughness=0.14, emission=(1.0, 1.0, 1.0, 1.0), emission_strength=1.2)
    _link_tex(m_win, _get_principled(m_win), "Skyscraper_Windows_Albedo.png", "Base Color")
    _link_tex(m_win, _get_principled(m_win), "Skyscraper_Windows_Emission.png", "Emission Color")
    m_led = _mat("Mat_SphereBeacon", (1.0, 0.20, 0.16, 1.0), emission=(1.0, 0.18, 0.14, 1.0), emission_strength=8.0)
    bm = bmesh.new()
    # Lower podium
    _box(bm, (0.0, 0.0, 12.0), (142.0, 48.0, 24.0), 2)
    # Twin vertical wings
    _box(bm, (-52.0, 0.0, 62.0), (38.0, 32.0, 76.0), 2)
    _box(bm, (52.0, 0.0, 62.0), (38.0, 32.0, 76.0), 2)
    # Upper lattice sky corridors framing the floating sphere
    for cz in (50.0, 74.0, 98.0):
        _box(bm, (0.0, 13.0, cz), (140.0, 6.0, 4.8), 0)
        _box(bm, (0.0, -13.0, cz), (140.0, 6.0, 4.8), 0)
    for cx in (-22.0, 0.0, 22.0):
        _box(bm, (cx, 13.0, 74.0), (4.2, 6.0, 52.0), 0)
        _box(bm, (cx, -13.0, 74.0), (4.2, 6.0, 52.0), 0)
    _apply_box_uv(bm, scale_u=0.025, scale_v=0.022)
    # Iconic 32m diameter suspended titanium observation sphere
    ret = bmesh.ops.create_uvsphere(bm, u_segments=28, v_segments=18, radius=16.5, matrix=Matrix.Translation((0.0, 0.0, 76.0)))
    for f in {f for v in ret["verts"] for f in v.link_faces}:
        f.material_index = 1
        f.smooth = True
    # Rooftop aviation beacons
    for bx in (-58.0, 58.0):
        _box(bm, (bx, 0.0, 102.0), (1.8, 1.8, 2.2), 3)
    _finish("Tokyo_OdaibaSphereBldg", bm, [m_grid, m_sphere, m_win, m_led])


def main() -> None:
    build_sign_gantry()
    build_sign_gantry2()
    build_street_lamp()
    build_toll_booth()
    build_tunnel_portal()
    build_concrete_pillar()
    build_tokyo_red_tower()
    build_suspension_bridge()
    build_odaiba_ferris_wheel()
    build_odaiba_sphere_bldg()
    build_skyscraper("Skyscraper_ShiodomeTower", 28.0, 22.0, 130.0, "stepped", (0.72, 0.86, 1.0, 1.0))
    build_skyscraper("Skyscraper_RoppongiHex", 32.0, 32.0, 165.0, "hex", (1.0, 0.84, 0.58, 1.0))
    build_skyscraper("Skyscraper_MarunouchiGlass", 24.0, 24.0, 108.0, "glass", (0.62, 0.90, 1.0, 1.0))
    build_gantry_crane()
    build_traffic_truck()
    build_traffic_sedan()
    print("[WGMT-ENV] DONE total=16")


if __name__ == "__main__":
    main()
