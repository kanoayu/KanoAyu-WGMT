"""Compose 1920x1080 website promotional banners & Japanese-captioned lineup sheets."""

import json
import os
from typing import List, Tuple

from PIL import Image, ImageDraw, ImageFont, ImageFilter

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ROOT_DIR = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
OUT_DIR = os.path.join(ROOT_DIR, "サイト公開用資材")
CHAR_DIR = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Resources", "Characters")
THUMB_DIR = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Resources", "CarThumbnails")
DATA_DIR = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Resources", "Data")
FONT_JP = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Resources", "Fonts", "NotoSansJP-Bold.ttf")
FONT_NUM = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Resources", "Fonts", "ChakraPetch-BoldItalic.ttf")


def _font(path: str, size: int) -> ImageFont.FreeTypeFont:
    try:
        return ImageFont.truetype(path, size)
    except Exception:
        return ImageFont.load_default()


def build_eyecatch() -> None:
    w, h = 1920, 1080
    bg_path = os.path.join(OUT_DIR, "07_Race_Tollgate_BonnetView.png")
    if os.path.exists(bg_path):
        bg = Image.open(bg_path).convert("RGBA").resize((w, h), Image.LANCZOS)
        # Subtle dark blue gradient veil on left for crisp logo readability
        overlay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        od = ImageDraw.Draw(overlay)
        for x in range(w):
            alpha = int(max(0.0, 1.0 - x / (w * 0.72)) * 215)
            od.line([(x, 0), (x, h)], fill=(6, 10, 24, alpha))
        canvas = Image.alpha_composite(bg, overlay)
    else:
        canvas = Image.new("RGBA", (w, h), (9, 14, 28, 255))

    # Place protagonist + 2 rival portraits on right side as dynamic framed hero cards
    hero_specs = [
        ("char_ep12", (1410, 145), (430, 575), (186, 85, 255, 255)),
        ("char_ep03", (1120, 245), (370, 495), (255, 210, 58, 255)),
        ("char_protagonist", (1235, 90), (500, 665), (46, 208, 255, 255)),
    ]
    draw = ImageDraw.Draw(canvas)
    for cid, (px, py), (pw, ph), border_col in hero_specs:
        cp = os.path.join(CHAR_DIR, f"{cid}.png")
        if not os.path.exists(cp):
            continue
        im = Image.open(cp).convert("RGBA").resize((pw, ph), Image.LANCZOS)
        draw.rectangle([px - 5, py - 5, px + pw + 5, py + ph + 5], fill=(8, 12, 24, 255), outline=border_col, width=5)
        canvas.paste(im, (px, py), im)

    draw = ImageDraw.Draw(canvas)
    # Neon slash accents
    draw.polygon([(0, 820), (1920, 740), (1920, 1080), (0, 1080)], fill=(7, 12, 28, 225))
    draw.line([(0, 820), (1920, 740)], fill=(46, 208, 255, 255), width=6)

    f_sub = _font(FONT_NUM, 68)
    f_title = _font(FONT_NUM, 168)
    f_jp = _font(FONT_JP, 48)
    f_tag = _font(FONT_JP, 28)

    draw.text((86, 170), "KanoAyu", font=f_sub, fill=(46, 208, 255, 255))
    draw.text((80, 238), "WGMT", font=f_title, fill=(255, 255, 255, 255))
    draw.text((90, 445), "東京首都高 深夜最高速バトル", font=f_jp, fill=(255, 192, 48, 255))

    badges = [
        ("全33車種 (Blender 5.3)", (46, 208, 255, 255)),
        ("美少女ライバル全13人", (255, 110, 180, 255)),
        ("Apple Silicon Metal / DX12", (82, 242, 160, 255)),
    ]
    bx = 90
    for text, col in badges:
        draw.rounded_rectangle([bx, 540, bx + 320, 604], radius=10, fill=(14, 22, 42, 235), outline=col, width=3)
        draw.text((bx + 20, 554), text, font=_font(FONT_JP, 23), fill=(245, 250, 255, 255))
        bx += 342

    draw.text((90, 875), "ストーリー12話  ×  アーケード対戦  ×  タイムアタック  ×  キーボード・ゲームパッド両対応", font=f_tag, fill=(230, 242, 255, 255))
    draw.text((90, 935), "Unity 6 URP  |  MIT License  |  v1.0.0 配布版", font=_font(FONT_JP, 24), fill=(150, 198, 240, 255))

    out_path = os.path.join(OUT_DIR, "09_Blog_Eyecatch_Banner.png")
    canvas.convert("RGB").save(out_path, "PNG")
    print("Saved", out_path)


def build_heroines_lineup() -> None:
    w, h = 1920, 1080
    canvas = Image.new("RGB", (w, h), (9, 13, 26))
    draw = ImageDraw.Draw(canvas)

    with open(os.path.join(DATA_DIR, "characters_database.json"), "r", encoding="utf-8") as f:
        chars = json.load(f)["characters"]

    draw.text((54, 28), "登場キャラクター一覧（全13人） — 天宮 凛 ＆ 美少女ライバル", font=_font(FONT_JP, 40), fill=(46, 208, 255))
    draw.text((56, 82), "ストーリー12話の対戦相手 ＆ オプション画面でパートナー切替OK！", font=_font(FONT_JP, 22), fill=(255, 196, 68))

    cols = 5
    tw, th = 356, 294
    x0, y0 = 46, 132
    f_name = _font(FONT_JP, 21)
    f_sub = _font(FONT_JP, 15)

    for i, ch in enumerate(chars):
        r = i // cols
        c = i % cols
        # Center bottom row of 3
        row_offset = 356 if r == 2 else 0
        px = x0 + c * (tw + 14) + row_offset
        py = y0 + r * (th + 14)

        hex_col = ch.get("themeColor", "#33C8FF").lstrip("#")
        border = (int(hex_col[0:2], 16), int(hex_col[2:4], 16), int(hex_col[4:6], 16))
        draw.rounded_rectangle([px, py, px + tw, py + th], radius=10, fill=(16, 23, 42), outline=border, width=3)

        cp = os.path.join(CHAR_DIR, f"{ch['id']}.png")
        if os.path.exists(cp):
            im = Image.open(cp).convert("RGB")
            # Crop slightly to upper body portrait
            cw, ch_h = im.size
            crop = im.crop((0, 0, cw, int(ch_h * 0.88))).resize((tw - 14, 222), Image.LANCZOS)
            canvas.paste(crop, (px + 7, py + 7))

        tag = "主人公" if i == 0 else f"EP.{i:02d}"
        draw.text((px + 12, py + 235), f"[{tag}] {ch['name']}", font=f_name, fill=(255, 255, 255))
        draw.text((px + 12, py + 264), ch["title"], font=f_sub, fill=(190, 222, 255))

    out_path = os.path.join(OUT_DIR, "10_All_13_Heroines_Lineup.png")
    canvas.save(out_path, "PNG")
    print("Saved", out_path)


def build_machines_lineup() -> None:
    w, h = 1920, 1080
    canvas = Image.new("RGB", (w, h), (9, 13, 26))
    draw = ImageDraw.Draw(canvas)

    with open(os.path.join(DATA_DIR, "cars_database.json"), "r", encoding="utf-8") as f:
        cars = json.load(f)["cars"]

    draw.text((48, 22), "収録マシン全33車種ラインナップ（9メーカー オマージュ名称）", font=_font(FONT_JP, 36), fill=(46, 208, 255))
    draw.text((50, 68), "Blender 5.3 制作  |  全車種カラー変更・チューニング（STOCK / 600PS / 840PS）対応", font=_font(FONT_JP, 20), fill=(255, 196, 68))

    cols = 7
    rows = 5
    tw, th = 252, 174
    x0, y0 = 42, 112
    gap_x, gap_y = 12, 14
    f_name = _font(FONT_JP, 13)
    f_code = _font(FONT_NUM, 13)

    for i, car in enumerate(cars):
        r = i // cols
        c = i % cols
        row_offset = int((cols - 5) * (tw + gap_x) * 0.5) if r == rows - 1 else 0
        px = x0 + c * (tw + gap_x) + row_offset
        py = y0 + r * (th + gap_y)

        draw.rounded_rectangle([px, py, px + tw, py + th], radius=6, fill=(16, 22, 38), outline=(58, 98, 148), width=2)
        tp = os.path.join(THUMB_DIR, f"{car['id']}.png")
        if os.path.exists(tp):
            im = Image.open(tp).convert("RGB").resize((tw - 8, 132), Image.LANCZOS)
            canvas.paste(im, (px + 4, py + 4))

        draw.text((px + 8, py + 139), f"{car['make']}  [{car['code']}]", font=f_code, fill=(255, 196, 68))
        draw.text((px + 8, py + 155), car["name"], font=f_name, fill=(235, 244, 255))

    out_path = os.path.join(OUT_DIR, "11_All_33_Machines_Lineup.png")
    canvas.save(out_path, "PNG")
    print("Saved", out_path)


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    build_eyecatch()
    build_heroines_lineup()
    build_machines_lineup()
    print("[WGMT-BANNERS] ALL DONE")


if __name__ == "__main__":
    main()
