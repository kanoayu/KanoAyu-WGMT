"""Generate high-detail realistic PBR textures, authentic Japanese Shuto signage, JDM plates,
tire/rotor/grille/paint-flake normal maps, plus synthesized engine/SFX WAVs & 3 BGM tracks.

Pure Python using numpy + Pillow + stdlib wave + local SIL OFL fonts.
"""

import math
import os
import wave

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ROOT_DIR = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
TEX_DIR = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Textures")
RES_TEX_DIR = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Resources", "Textures")
AUDIO_DIR = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Resources", "Audio")
FONT_JP = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Resources", "Fonts", "NotoSansJP-Bold.ttf")
FONT_NUM = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Resources", "Fonts", "ChakraPetch-BoldItalic.ttf")

SR = 44100


def _ensure_dirs() -> None:
    os.makedirs(TEX_DIR, exist_ok=True)
    os.makedirs(RES_TEX_DIR, exist_ok=True)
    os.makedirs(AUDIO_DIR, exist_ok=True)


def _font(path: str, size: int) -> ImageFont.FreeTypeFont:
    try:
        return ImageFont.truetype(path, size)
    except Exception:
        return ImageFont.load_default()


def _save_tex(img: Image.Image, name: str, also_resources: bool = True) -> None:
    img.save(os.path.join(TEX_DIR, name))
    if also_resources:
        img.save(os.path.join(RES_TEX_DIR, name))


def _normal_from_height(h: np.ndarray, strength: float = 2.0) -> Image.Image:
    gy, gx = np.gradient(h.astype(np.float32) * strength)
    nx = -gx
    ny = -gy
    nz = np.ones_like(nx)
    norm = np.sqrt(nx * nx + ny * ny + nz * nz) + 1e-6
    rgb = np.stack([(nx / norm) * 0.5 + 0.5, (ny / norm) * 0.5 + 0.5, (nz / norm) * 0.5 + 0.5], axis=-1)
    return Image.fromarray(np.clip(rgb * 255.0, 0, 255).astype(np.uint8), mode="RGB")


def _generate_road_and_barrier(rng: np.random.Generator) -> None:
    # 1. Realistic wet-night Tokyo expressway asphalt with lane aggregate & tire polish
    w, h = 1024, 1024
    noise_fine = rng.normal(0.0, 0.042, (h, w)).astype(np.float32)
    noise_coarse = np.array(
        Image.fromarray(np.clip(rng.uniform(0, 255, (96, 96)).astype(np.uint8), 0, 255))
        .resize((w, h), resample=Image.BILINEAR)
    ).astype(np.float32) / 255.0
    base = 0.14 + (noise_coarse - 0.5) * 0.055 + noise_fine
    xs = np.linspace(0.0, 1.0, w)[None, :]
    for lane_c in (0.18, 0.50, 0.82):
        base -= 0.032 * np.exp(-((xs - (lane_c - 0.055)) / 0.028) ** 2)
        base -= 0.032 * np.exp(-((xs - (lane_c + 0.055)) / 0.028) ** 2)

    rgb = np.stack([base * 0.96, base * 0.99, base * 1.08], axis=-1)
    asphalt = Image.fromarray(np.clip(rgb * 255.0, 0, 255).astype(np.uint8), mode="RGB")
    draw = ImageDraw.Draw(asphalt)
    draw.rectangle([28, 0, 44, h], fill=(218, 224, 232))
    draw.rectangle([w - 44, 0, w - 28, h], fill=(218, 224, 232))
    for y in range(0, h, 64):
        draw.rectangle([8, y, 22, y + 36], fill=(230, 152, 30))
        draw.rectangle([w - 22, y, w - 8, y + 36], fill=(230, 152, 30))
    for lx in (int(w * 0.333), int(w * 0.666)):
        for y in range(0, h, 256):
            draw.rectangle([lx - 6, y + 20, lx + 6, y + 150], fill=(228, 232, 240))
    draw.rectangle([0, 505, w, 519], fill=(28, 30, 36))
    draw.rectangle([0, 519, w, 524], fill=(64, 68, 76))
    _save_tex(asphalt, "Road_Asphalt_Albedo.png")
    smooth_h = np.array(
        Image.fromarray(np.clip(base * 255.0, 0, 255).astype(np.uint8)).filter(
            ImageFilter.GaussianBlur(radius=0.8)
        ),
        dtype=np.float32,
    ) / 255.0
    _save_tex(_normal_from_height(smooth_h, strength=0.45), "Road_Asphalt_Normal.png")

    # 2. Concrete sound barrier with weathering & chevron hazard reflectors
    bw, bh = 512, 256
    c_noise = rng.normal(0.45, 0.048, (bh, bw)).astype(np.float32)
    streak = np.array(
        Image.fromarray(np.clip(rng.uniform(0, 255, (16, bw)).astype(np.uint8), 0, 255))
        .resize((bw, bh), resample=Image.BILINEAR)
    ).astype(np.float32) / 255.0
    c_val = np.clip(c_noise - 0.08 * streak, 0.22, 0.72)
    c_rgb = np.stack([c_val * 0.98, c_val * 0.99, c_val * 1.03], axis=-1)
    barrier = Image.fromarray(np.clip(c_rgb * 255.0, 0, 255).astype(np.uint8), mode="RGB")
    bd = ImageDraw.Draw(barrier)
    for x in range(-bh, bw + bh, 64):
        bd.polygon([(x, 128), (x + 32, 128), (x + 64, 178), (x + 32, 178)], fill=(238, 180, 24))
        bd.polygon([(x + 32, 128), (x + 64, 128), (x + 96, 178), (x + 64, 178)], fill=(24, 26, 30))
    bd.rectangle([0, 0, bw, 18], fill=(82, 86, 94))
    bd.rectangle([0, 218, bw, bh], fill=(52, 54, 60))
    _save_tex(barrier, "Barrier_Concrete_Albedo.png")
    _save_tex(_normal_from_height(c_val, strength=2.6), "Barrier_Concrete_Normal.png")


def _generate_automotive_pbr(rng: np.random.Generator) -> None:
    # 3. License Plate (Authentic Japanese homage plate)
    pw, ph = 512, 256
    plate = Image.new("RGB", (pw, ph), (236, 240, 236))
    dp = ImageDraw.Draw(plate)
    dp.rounded_rectangle([8, 8, pw - 8, ph - 8], radius=18, outline=(18, 88, 52), width=8)
    dp.ellipse([86, 26, 108, 48], fill=(160, 166, 172), outline=(90, 96, 102), width=2)
    dp.ellipse([pw - 108, 26, pw - 86, 48], fill=(160, 166, 172), outline=(90, 96, 102), width=2)
    dp.text((155, 22), "品川 330", font=_font(FONT_JP, 54), fill=(18, 88, 52))
    dp.text((48, 122), "りん", font=_font(FONT_JP, 66), fill=(18, 88, 52))
    dp.ellipse([198, 152, 218, 172], fill=(18, 88, 52))
    dp.text((230, 92), "3 24", font=_font(FONT_NUM, 114), fill=(18, 88, 52))
    _save_tex(plate, "License_Plate_JDM.png")

    # 4. Honeycomb Radiator Grille Mesh
    gw, gh = 256, 256
    g_h = np.zeros((gh, gw), dtype=np.float32)
    g_img = Image.new("RGB", (gw, gh), (10, 12, 16))
    dg = ImageDraw.Draw(g_img)
    h_img = Image.new("L", (gw, gh), 0)
    dh = ImageDraw.Draw(h_img)
    r = 12
    dx = int(r * 1.732)
    dy = int(r * 1.5)
    for row in range(-1, gh // dy + 2):
        for col in range(-1, gw // dx + 2):
            cx = col * dx + (dx // 2 if row % 2 else 0)
            cy = row * dy
            pts = [(cx + math.cos(math.radians(60 * k + 30)) * r, cy + math.sin(math.radians(60 * k + 30)) * r) for k in range(6)]
            dg.polygon(pts, fill=(8, 9, 12), outline=(62, 68, 78))
            dh.polygon(pts, fill=20, outline=220)
    g_h = np.array(h_img, dtype=np.float32) / 255.0
    _save_tex(g_img, "Grille_Honeycomb_Albedo.png")
    _save_tex(_normal_from_height(g_h, strength=4.2), "Grille_Honeycomb_Normal.png")

    # 5. Sport Tire Tread & Sidewall Normal Map
    tw, th = 512, 512
    t_h = np.full((th, tw), 0.72, dtype=np.float32)
    t_img = Image.new("RGB", (tw, th), (24, 25, 29))
    dt = ImageDraw.Draw(t_img)
    dh = ImageDraw.Draw(Image.fromarray((t_h * 255).astype(np.uint8)))
    th_img = Image.new("L", (tw, th), 190)
    dth = ImageDraw.Draw(th_img)
    for gx in (130, 215, 297, 382):
        dt.rectangle([gx - 10, 0, gx + 10, th], fill=(10, 11, 13))
        dth.rectangle([gx - 10, 0, gx + 10, th], fill=30)
    for y in range(-64, th + 64, 48):
        dt.line([(40, y), (240, y + 36)], fill=(12, 13, 16), width=8)
        dt.line([(472, y), (272, y + 36)], fill=(12, 13, 16), width=8)
        dth.line([(40, y), (240, y + 36)], fill=45, width=8)
        dth.line([(472, y), (272, y + 36)], fill=45, width=8)
    _save_tex(t_img, "Tire_Rubber_Albedo.png")
    _save_tex(_normal_from_height(np.array(th_img, dtype=np.float32) / 255.0, strength=3.6), "Tire_Rubber_Normal.png")

    # 6. Cross-Drilled & Slotted Brake Rotor
    rw = 512
    yy, xx = np.mgrid[-1:1:rw * 1j, -1:1:rw * 1j]
    rad = np.sqrt(xx * xx + yy * yy)
    ang = np.arctan2(yy, xx)
    brushed = 0.60 + 0.06 * np.sin(rad * 160.0) + rng.normal(0.0, 0.015, (rw, rw))
    ring_mask = (rad > 0.36) & (rad < 0.94)
    val = np.where(ring_mask, brushed, np.where(rad <= 0.36, 0.22, 0.14))
    r_rgb = np.stack([val * 0.96, val * 0.98, val * 1.03], axis=-1)
    rotor_img = Image.fromarray(np.clip(r_rgb * 255.0, 0, 255).astype(np.uint8), mode="RGB")
    h_rot = (val * 220.0).astype(np.uint8)
    rot_h_img = Image.fromarray(h_rot, mode="L")
    dr = ImageDraw.Draw(rotor_img)
    drh = ImageDraw.Draw(rot_h_img)
    cx, cy = rw // 2, rw // 2
    for i in range(12):
        base_a = i * (2.0 * math.pi / 12.0)
        for rr in (0.48, 0.63, 0.78):
            aa = base_a + rr * 0.28
            px = cx + math.cos(aa) * rr * (rw * 0.5)
            py = cy + math.sin(aa) * rr * (rw * 0.5)
            dr.ellipse([px - 6, py - 6, px + 6, py + 6], fill=(18, 20, 24))
            drh.ellipse([px - 6, py - 6, px + 6, py + 6], fill=10)
        # Slot groove
        sa = base_a + 0.26
        x0 = cx + math.cos(sa) * 0.42 * (rw * 0.5)
        y0 = cy + math.sin(sa) * 0.42 * (rw * 0.5)
        x1 = cx + math.cos(sa + 0.16) * 0.89 * (rw * 0.5)
        y1 = cy + math.sin(sa + 0.16) * 0.89 * (rw * 0.5)
        dr.line([(x0, y0), (x1, y1)], fill=(28, 30, 34), width=5)
        drh.line([(x0, y0), (x1, y1)], fill=20, width=5)
    _save_tex(rotor_img, "Brake_Rotor_Albedo.png")
    _save_tex(_normal_from_height(np.array(rot_h_img, dtype=np.float32) / 255.0, strength=3.0), "Brake_Rotor_Normal.png")

    # 7. Car Paint Micro-Metallic Flake Normal & Brushed Stainless Hairline Normal
    flake = rng.normal(0.5, 0.12, (256, 256)).astype(np.float32)
    _save_tex(_normal_from_height(flake, strength=0.35), "CarPaint_Flake_Normal.png")

    hair = rng.normal(0.5, 0.08, (256, 16)).astype(np.float32)
    hair_full = np.array(Image.fromarray(np.clip(hair * 255, 0, 255).astype(np.uint8)).resize((256, 256), Image.BILINEAR)).astype(np.float32) / 255.0
    _save_tex(_normal_from_height(hair_full, strength=1.15), "Brushed_Metal_Normal.png")


def _generate_skyline_and_signs(rng: np.random.Generator) -> None:
    # 8. High-Resolution Architectural Glass Curtain-Wall Skyscraper Windows (1024x1024)
    sw, sh = 1024, 1024
    alb = Image.new("RGB", (sw, sh), (16, 22, 34))
    emi = Image.new("RGB", (sw, sh), (0, 0, 0))
    da = ImageDraw.Draw(alb)
    de = ImageDraw.Draw(emi)

    cell_w, cell_h = 32, 48
    for row in range(sh // cell_h):
        floor_lit_prob = float(rng.uniform(0.18, 0.72))
        warm_floor = rng.random() > 0.45
        y0 = row * cell_h
        # Dark horizontal concrete spandrel band
        da.rectangle([0, y0, sw, y0 + 11], fill=(12, 16, 24))
        for col in range(sw // cell_w):
            x0 = col * cell_w
            # Vertical metallic mullion bar
            da.rectangle([x0, y0, x0 + 3, y0 + cell_h], fill=(24, 32, 46))
            if rng.random() < floor_lit_prob:
                if warm_floor or rng.random() < 0.25:
                    base_c = (255, 214, 148)
                else:
                    base_c = (158, 218, 255)
                sc = float(rng.uniform(0.42, 1.0))
                ec = (int(base_c[0] * sc), int(base_c[1] * sc), int(base_c[2] * sc))
                da.rectangle([x0 + 4, y0 + 12, x0 + cell_w - 2, y0 + cell_h - 3], fill=ec)
                de.rectangle([x0 + 4, y0 + 12, x0 + cell_w - 2, y0 + cell_h - 3], fill=ec)
                # Subtle blind / desk silhouette stripe inside lit window
                if rng.random() > 0.55:
                    blind_y = y0 + int(rng.uniform(16, 28))
                    dim_c = (ec[0] // 2, ec[1] // 2, ec[2] // 2)
                    da.rectangle([x0 + 4, y0 + 12, x0 + cell_w - 2, blind_y], fill=dim_c)
                    de.rectangle([x0 + 4, y0 + 12, x0 + cell_w - 2, blind_y], fill=dim_c)
            else:
                da.rectangle([x0 + 4, y0 + 12, x0 + cell_w - 2, y0 + cell_h - 3], fill=(24, 38, 58))
    _save_tex(alb, "Skyscraper_Windows_Albedo.png")
    _save_tex(emi, "Skyscraper_Windows_Emission.png")

    # 9. Authentic Tokyo Shuto Expressway Green Directional Signs with Kanji (1024x512)
    def make_shuto_sign(fname: str, code: str, line_jp: str, dest_jp: str, dest_en: str, arrows: str) -> None:
        sig = Image.new("RGB", (1024, 512), (8, 96, 52))
        ds = ImageDraw.Draw(sig)
        ds.rounded_rectangle([18, 18, 1006, 494], radius=22, outline=(244, 248, 246), width=14)
        ds.rounded_rectangle([54, 60, 260, 266], radius=28, fill=(244, 248, 246))
        ds.text((88 if len(code) == 2 else 118, 96), code, font=_font(FONT_NUM, 118), fill=(8, 86, 46))
        ds.text((302, 62), line_jp, font=_font(FONT_JP, 62), fill=(252, 212, 46))
        ds.text((302, 152), dest_jp, font=_font(FONT_JP, 86), fill=(248, 252, 250))
        ds.text((306, 270), dest_en, font=_font(FONT_NUM, 44), fill=(214, 244, 226))
        ds.rectangle([54, 354, 970, 366], fill=(248, 252, 250))
        ds.text((360, 382), arrows, font=_font(FONT_JP, 76), fill=(252, 252, 252))
        _save_tex(sig, fname)

    make_shuto_sign("Sign_Shuto_C1.png", "C1", "都心環状線", "銀座・江戸橋", "GINZA / EDOBASHI / KANDABASHI", "↓　　↓")
    make_shuto_sign("Sign_Shuto_C1_Shiba.png", "C1", "都心環状線", "芝公園・浜崎橋", "SHIBA PARK / HAMAZAKIBASHI", "↓　　↓")
    make_shuto_sign("Sign_Shuto_C1_Kasumi.png", "C1", "都心環状線", "霞が関・代官町", "KASUMIGASEKI / DAIKANCHO", "↓　　↓")
    make_shuto_sign("Sign_Shuto_Wangan.png", "B", "湾岸線", "お台場・辰巳", "ODAIBA / TATSUMI / ARIAKE", "↓　↓　↓")
    make_shuto_sign("Sign_Shuto_Wangan_Haneda.png", "B", "湾岸線", "大井・羽田空港", "OI / HANEDA / KAWASAKI", "↓　↓　↓")
    make_shuto_sign("Sign_Shuto_Wangan_Rainbow.png", "B11", "台場線・湾岸", "芝浦・レインボー橋", "RAINBOW BRIDGE / SHIBAURA", "↓　↓　↓")

    # 9b. Authentic Shuto Expressway Ceramic Tiled Tunnel Wall (with safety orange waist stripe!)
    tt_w, tt_h = 512, 512
    t_wall = Image.new("RGB", (tt_w, tt_h), (206, 202, 188))
    dtw = ImageDraw.Draw(t_wall)
    for y in range(0, tt_h, 32):
        shade_v = 1.0 - (y / tt_h) * 0.24
        for x in range(0, tt_w, 64):
            off = 32 if (y // 32) % 2 else 0
            x0 = (x + off) % tt_w
            v_jit = float(rng.uniform(-6, 6))
            c = (
                int(max(60, min(230, (206 + v_jit) * shade_v))),
                int(max(60, min(228, (202 + v_jit) * shade_v))),
                int(max(60, min(220, (186 + v_jit) * shade_v))),
            )
            dtw.rectangle([x0, y, x0 + 62, y + 30], fill=c, outline=(126, 122, 112))
    # Dark concrete ceiling edge + classic Shuto orange horizontal reflector band + lower curb band
    dtw.rectangle([0, 0, tt_w, 64], fill=(64, 66, 70))
    dtw.rectangle([0, 290, tt_w, 326], fill=(232, 112, 24))
    dtw.rectangle([0, 326, tt_w, 338], fill=(42, 44, 48))
    dtw.rectangle([0, tt_h - 68, tt_w, tt_h], fill=(82, 80, 76))
    _save_tex(t_wall, "Tunnel_Tile_Albedo.png")

    # 9c. Authentic Shuto Metallic Louvered Acoustic Sound Wall (NO fake Tron cyan!)
    sw_w, sw_h = 512, 512
    sw_img = Image.new("RGB", (sw_w, sw_h), (82, 92, 98))
    dsw = ImageDraw.Draw(sw_img)
    # Upper smoked-slate acoustic polycarbonate glazing strip
    dsw.rectangle([0, 0, sw_w, 120], fill=(94, 112, 124))
    dsw.rectangle([0, 116, sw_w, 128], fill=(56, 62, 68))
    # Horizontal brushed aluminum acoustic louver slats
    for y in range(128, sw_h, 16):
        dsw.rectangle([0, y, sw_w, y + 6], fill=(104, 114, 118))
        dsw.rectangle([0, y + 6, sw_w, y + 12], fill=(68, 76, 82))
        dsw.rectangle([0, y + 12, sw_w, y + 16], fill=(44, 50, 56))
    # Vertical galvanized H-beam steel posts every 128px
    for x in range(0, sw_w, 128):
        dsw.rectangle([x, 0, x + 16, sw_h], fill=(122, 128, 134))
        dsw.rectangle([x + 16, 0, x + 22, sw_h], fill=(52, 58, 64))
    _save_tex(sw_img, "SoundWall_Acoustic_Albedo.png")

    # 9d. Original Parody Tokyo Ginza / Shimbashi Rooftop & Facade Billboard Atlas (1024x1024)
    bb = Image.new("RGB", (1024, 1024), (16, 20, 28))
    dbb = ImageDraw.Draw(bb)
    ads = [
        ("かのあゆ電機", "KANOAYU ELECTRONICS", (18, 62, 148), (255, 224, 68)),
        ("首都高珈琲", "MIDNIGHT ROAST", (92, 42, 18), (255, 232, 188)),
        ("ひよりんバーガー", "FRESH & HOT 24H", (168, 28, 36), (255, 248, 220)),
        ("東京ベイホテル", "BAYVIEW TOWER", (24, 48, 88), (190, 230, 255)),
        ("湾岸テクノ", "PORT LOGISTICS", (16, 86, 68), (220, 255, 236)),
        ("深夜ラーメン 凛", "TONKOTSU TOKYO", (128, 22, 18), (255, 210, 90)),
        ("ミライ不動産", "GINZA REAL ESTATE", (42, 34, 88), (242, 226, 255)),
        ("スターライン損保", "HIGHWAY SUPPORT", (18, 72, 106), (255, 255, 255)),
    ]
    for idx, (jp, en, bg_c, fg_c) in enumerate(ads):
        col = idx % 2
        row = idx // 2
        x0, y0 = col * 512 + 12, row * 256 + 12
        x1, y1 = col * 512 + 500, row * 256 + 244
        dbb.rounded_rectangle([x0, y0, x1, y1], radius=16, fill=bg_c, outline=(240, 242, 246), width=8)
        dbb.text((x0 + 28, y0 + 38), jp, font=_font(FONT_JP, 58), fill=fg_c)
        dbb.text((x0 + 32, y0 + 132), en, font=_font(FONT_NUM, 38), fill=(242, 246, 252))
        dbb.rectangle([x0 + 24, y1 - 36, x1 - 24, y1 - 22], fill=fg_c)
    _save_tex(bb, "Tokyo_Billboard_Atlas.png")

    # 10. ETC Tollgate Illuminated Banner (1024x256)
    etc = Image.new("RGB", (1024, 256), (48, 20, 108))
    de_t = ImageDraw.Draw(etc)
    de_t.rectangle([8, 8, 1016, 248], outline=(192, 168, 255), width=8)
    de_t.rounded_rectangle([32, 36, 300, 220], radius=20, fill=(246, 246, 255))
    de_t.text((62, 74), "ETC", font=_font(FONT_NUM, 106), fill=(52, 18, 128))
    de_t.text((342, 42), "本線料金所  専用レーン", font=_font(FONT_JP, 56), fill=(255, 255, 255))
    de_t.text((346, 134), "BAYSHORE MAINLINE TOLLGATE  20km/h", font=_font(FONT_NUM, 34), fill=(255, 210, 68))
    _save_tex(etc, "Sign_ETC_Toll.png")

    # 11. Carbon Weave UI & Automotive Trim Tile
    cw = 128
    carbon = Image.new("RGB", (cw, cw), (14, 17, 23))
    dc = ImageDraw.Draw(carbon)
    for y in range(0, cw, 16):
        for x in range(0, cw, 16):
            alt = ((x // 16) + (y // 16)) % 2 == 0
            c1 = (28, 34, 44) if alt else (16, 20, 26)
            c2 = (44, 52, 66) if alt else (24, 30, 40)
            dc.rectangle([x, y, x + 15, y + 7], fill=c1)
            dc.rectangle([x, y + 8, x + 15, y + 15], fill=c2)
    _save_tex(carbon, "UI_CarbonWeave.png")

    # 12. Soft Glow & Spark Particle Textures
    size = 128
    yy, xx = np.mgrid[-1:1:size * 1j, -1:1:size * 1j]
    rr = np.sqrt(xx * xx + yy * yy)
    glow = np.clip(np.exp(-rr * rr * 5.2), 0.0, 1.0)
    glow_rgba = np.stack([np.ones_like(glow) * 255, np.ones_like(glow) * 255, np.ones_like(glow) * 255, glow * 255], axis=-1).astype(np.uint8)
    _save_tex(Image.fromarray(glow_rgba, mode="RGBA"), "Particle_SoftGlow.png")

    spark = np.clip(np.exp(-(xx * xx * 18.0 + yy * yy * 2.5)), 0.0, 1.0)
    spark_rgba = np.stack([np.ones_like(spark) * 255, np.clip(210 + spark * 45, 0, 255), np.clip(120 + spark * 135, 0, 255), spark * 255], axis=-1).astype(np.uint8)
    _save_tex(Image.fromarray(spark_rgba, mode="RGBA"), "Particle_Spark.png")

    # 13. Radial Speed Lines overlay
    sl = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    dsl = ImageDraw.Draw(sl)
    for i in range(64):
        ang = (i / 64.0) * math.pi * 2.0 + float(rng.uniform(-0.02, 0.02))
        r0 = float(rng.uniform(145, 200))
        a = int(rng.uniform(45, 130))
        dsl.line([(256 + math.cos(ang) * r0, 256 + math.sin(ang) * r0), (256 + math.cos(ang) * 270.0, 256 + math.sin(ang) * 270.0)], fill=(195, 232, 255, a), width=2)
    _save_tex(sl.filter(ImageFilter.GaussianBlur(radius=0.8)), "UI_SpeedLines.png")

    # 14. WMMT-homage Yellow Express Delivery Box Truck Texture (1024x512)
    tw, th = 1024, 512
    truck = Image.new("RGB", (tw, th), (244, 198, 22))
    dtr = ImageDraw.Draw(truck)
    # Corrugated vertical panel ribs
    for x in range(0, tw, 32):
        dtr.rectangle([x, 0, x + 3, th], fill=(214, 168, 14))
        dtr.rectangle([x + 3, 0, x + 6, th], fill=(252, 214, 58))
    # Aluminum perimeter frame
    dtr.rectangle([0, 0, tw, 24], fill=(196, 202, 212))
    dtr.rectangle([0, th - 26, tw, th], fill=(176, 184, 196))
    dtr.rectangle([0, 0, 20, th], fill=(190, 196, 206))
    dtr.rectangle([tw - 20, 0, tw, th], fill=(190, 196, 206))
    # Bold crimson express diagonal accent stripe
    dtr.polygon([(20, 360), (tw - 20, 300), (tw - 20, 355), (20, 415)], fill=(208, 28, 32))
    # Original cute round star-cat mascot medallion (left-center)
    mx, my = 185, 208
    dtr.ellipse([mx - 92, my - 92, mx + 92, my + 92], fill=(255, 248, 218), outline=(196, 36, 26), width=10)
    dtr.polygon([(mx - 62, my - 46), (mx - 36, my - 94), (mx - 12, my - 56)], fill=(255, 168, 36), outline=(120, 48, 16))
    dtr.polygon([(mx + 62, my - 46), (mx + 36, my - 94), (mx + 12, my - 56)], fill=(255, 168, 36), outline=(120, 48, 16))
    dtr.ellipse([mx - 58, my - 52, mx + 58, my + 54], fill=(255, 214, 78), outline=(120, 48, 16), width=5)
    dtr.ellipse([mx - 30, my - 18, mx - 12, my + 4], fill=(38, 26, 20))
    dtr.ellipse([mx + 12, my - 18, mx + 30, my + 4], fill=(38, 26, 20))
    dtr.arc([mx - 18, my + 4, mx + 18, my + 30], start=10, end=170, fill=(180, 42, 32), width=5)
    # Express branding lettering
    dtr.text((310, 96), "KANOAYU", font=_font(FONT_NUM, 112), fill=(196, 24, 28))
    dtr.text((318, 214), "EXPRESS", font=_font(FONT_NUM, 78), fill=(26, 36, 56))
    dtr.text((322, 304), "首都高深夜急便", font=_font(FONT_JP, 50), fill=(24, 34, 52))
    # Rear/side red & white safety reflector tape along bottom edge
    for x in range(28, tw - 28, 64):
        dtr.rectangle([x, th - 58, x + 32, th - 36], fill=(232, 32, 28))
        dtr.rectangle([x + 32, th - 58, x + 64, th - 36], fill=(244, 246, 248))
    _save_tex(truck, "Truck_KanoAyuExpress_Albedo.png")

    # 15. Rear Mid-Engine Bay Mechanical Texture (512x512)
    ew, eh = 512, 512
    eng = Image.new("RGB", (ew, eh), (18, 20, 24))
    de = ImageDraw.Draw(eng)
    # Carbon weave side walls
    for y in range(0, eh, 16):
        for x in range(0, ew, 16):
            de.rectangle([x, y, x + 15, y + 7], fill=(28, 30, 36) if ((x + y) // 16) % 2 == 0 else (20, 22, 26))
    # Twin crimson Ferrari-style crackle valve covers
    de.rounded_rectangle([62, 76, 198, 430], radius=16, fill=(176, 22, 24), outline=(228, 232, 238), width=4)
    de.rounded_rectangle([314, 76, 450, 430], radius=16, fill=(176, 22, 24), outline=(228, 232, 238), width=4)
    # Silver intake plenum ribs & runners across center
    de.rounded_rectangle([206, 62, 306, 444], radius=12, fill=(168, 174, 184), outline=(88, 94, 104), width=4)
    for ry in range(96, 420, 52):
        de.rectangle([168, ry, 344, ry + 18], fill=(208, 214, 224))
        de.ellipse([104, ry + 2, 124, ry + 22], fill=(214, 220, 228))
        de.ellipse([388, ry + 2, 408, ry + 22], fill=(214, 220, 228))
    # Twin X-brace aluminum strut bars
    de.line([(20, 36), (492, 476)], fill=(210, 216, 224), width=10)
    de.line([(492, 36), (20, 476)], fill=(210, 216, 224), width=10)
    _save_tex(eng, "Engine_Bay_Mechanical_Albedo.png")


def _write_wav(path: str, samples: np.ndarray) -> None:
    peak = np.max(np.abs(samples)) + 1e-6
    norm = np.clip(samples / max(1.0, peak) * 0.92, -1.0, 1.0)
    pcm = (norm * 32767.0).astype(np.int16)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())


def generate_textures() -> None:
    rng = np.random.default_rng(42)
    _generate_road_and_barrier(rng)
    _generate_automotive_pbr(rng)
    _generate_skyline_and_signs(rng)
    print("[WGMT-GEN] High-detail PBR textures, kanji signs & JDM plates created OK")


def main() -> None:
    _ensure_dirs()
    generate_textures()
    print("[WGMT-GEN] DONE")


if __name__ == "__main__":
    main()
