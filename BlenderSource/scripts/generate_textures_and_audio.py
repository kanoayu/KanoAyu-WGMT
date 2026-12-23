"""Generate PBR highway textures, signage, UI textures, synthesized engine/SFX WAVs, and 3 BGM tracks.

Pure Python using numpy + Pillow + stdlib wave (zero external copyrighted audio).
"""

import math
import os
import wave
from typing import Tuple

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ROOT_DIR = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
TEX_DIR = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Textures")
RES_TEX_DIR = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Resources", "Textures")
AUDIO_DIR = os.path.join(ROOT_DIR, "UnityProject", "Assets", "Resources", "Audio")

SR = 44100


def _ensure_dirs() -> None:
    os.makedirs(TEX_DIR, exist_ok=True)
    os.makedirs(RES_TEX_DIR, exist_ok=True)
    os.makedirs(AUDIO_DIR, exist_ok=True)


def _save_tex(img: Image.Image, name: str, also_resources: bool = False) -> None:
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


def generate_textures() -> None:
    rng = np.random.default_rng(42)

    # 1. Highway Asphalt (3-lane dark Japanese Shuto wet-night tarmac)
    w, h = 1024, 1024
    noise_fine = rng.normal(0.0, 0.035, (h, w)).astype(np.float32)
    noise_coarse = np.array(
        Image.fromarray(np.clip(rng.uniform(0, 255, (128, 128)).astype(np.uint8), 0, 255))
        .resize((w, h), resample=Image.BILINEAR)
    ).astype(np.float32) / 255.0
    base = 0.145 + (noise_coarse - 0.5) * 0.045 + noise_fine
    # Subtle darker tire-track grooves across 3 lanes
    xs = np.linspace(0.0, 1.0, w)[None, :]
    for lane_c in (0.19, 0.50, 0.81):
        base -= 0.025 * np.exp(-((xs - (lane_c - 0.055)) / 0.028) ** 2)
        base -= 0.025 * np.exp(-((xs - (lane_c + 0.055)) / 0.028) ** 2)

    rgb = np.stack([base * 0.96, base * 0.98, base * 1.06], axis=-1)
    asphalt = Image.fromarray(np.clip(rgb * 255.0, 0, 255).astype(np.uint8), mode="RGB")
    draw = ImageDraw.Draw(asphalt)
    # Continuous solid white edge lines
    draw.rectangle([28, 0, 44, h], fill=(215, 220, 228))
    draw.rectangle([w - 44, 0, w - 28, h], fill=(215, 220, 228))
    # Amber shoulder rumble strips
    for y in range(0, h, 64):
        draw.rectangle([8, y, 22, y + 36], fill=(225, 148, 32))
        draw.rectangle([w - 22, y, w - 8, y + 36], fill=(225, 148, 32))
    # Dashed white lane dividers (3 lanes at 1/3 and 2/3)
    for lx in (int(w * 0.333), int(w * 0.666)):
        for y in range(0, h, 256):
            draw.rectangle([lx - 6, y + 24, lx + 6, y + 150], fill=(224, 228, 236))
    # Subtle expansion joint across deck
    draw.rectangle([0, 506, w, 518], fill=(32, 34, 40))

    _save_tex(asphalt, "Road_Asphalt_Albedo.png", also_resources=True)
    _save_tex(_normal_from_height(base + noise_fine * 2.5, strength=3.0), "Road_Asphalt_Normal.png", also_resources=True)

    # 2. Shuto Concrete Barrier with yellow/black chevron hazard strip
    bw, bh = 512, 256
    c_noise = rng.normal(0.46, 0.04, (bh, bw)).astype(np.float32)
    c_rgb = np.stack([c_noise * 0.98, c_noise * 0.99, c_noise * 1.02], axis=-1)
    barrier = Image.fromarray(np.clip(c_rgb * 255.0, 0, 255).astype(np.uint8), mode="RGB")
    bd = ImageDraw.Draw(barrier)
    for x in range(-bh, bw + bh, 64):
        bd.polygon([(x, 128), (x + 32, 128), (x + 64, 178), (x + 32, 178)], fill=(235, 178, 24))
        bd.polygon([(x + 32, 128), (x + 64, 128), (x + 96, 178), (x + 64, 178)], fill=(28, 30, 34))
    bd.rectangle([0, 0, bw, 16], fill=(95, 98, 105))
    bd.rectangle([0, 220, bw, bh], fill=(60, 62, 68))
    _save_tex(barrier, "Barrier_Concrete_Albedo.png", also_resources=True)
    _save_tex(_normal_from_height(c_noise, strength=2.2), "Barrier_Concrete_Normal.png", also_resources=True)

    # 3. Skyscraper Illuminated Night Window Grid
    sw, sh = 512, 512
    sky_albedo = Image.new("RGB", (sw, sh), (18, 24, 34))
    sky_emis = Image.new("RGB", (sw, sh), (0, 0, 0))
    da = ImageDraw.Draw(sky_albedo)
    de = ImageDraw.Draw(sky_emis)
    for gy in range(0, sh, 32):
        for gx in range(0, sw, 24):
            lit = rng.random()
            if lit > 0.56:
                warm = rng.random() > 0.42
                col = (255, 222, 168) if warm else (155, 212, 255)
                scale = float(rng.uniform(0.45, 1.0))
                ec = (int(col[0] * scale), int(col[1] * scale), int(col[2] * scale))
                da.rectangle([gx + 3, gy + 6, gx + 19, gy + 24], fill=ec)
                de.rectangle([gx + 3, gy + 6, gx + 19, gy + 24], fill=ec)
            else:
                da.rectangle([gx + 3, gy + 6, gx + 19, gy + 24], fill=(24, 34, 48))
    _save_tex(sky_albedo, "Skyscraper_Windows_Albedo.png", also_resources=True)
    _save_tex(sky_emis, "Skyscraper_Windows_Emission.png", also_resources=True)

    # 4. Carbon Weave UI Tile
    cw = 128
    carbon = Image.new("RGB", (cw, cw), (14, 17, 23))
    dc = ImageDraw.Draw(carbon)
    for y in range(0, cw, 16):
        for x in range(0, cw, 16):
            alt = ((x // 16) + (y // 16)) % 2 == 0
            c1 = (26, 32, 42) if alt else (19, 23, 30)
            c2 = (38, 46, 58) if alt else (28, 34, 44)
            dc.rectangle([x, y, x + 15, y + 7], fill=c1)
            dc.rectangle([x, y + 8, x + 15, y + 15], fill=c2)
    _save_tex(carbon, "UI_CarbonWeave.png", also_resources=True)

    # 5. Soft Glow & Spark Particle Textures
    size = 128
    yy, xx = np.mgrid[-1:1:size * 1j, -1:1:size * 1j]
    rr = np.sqrt(xx * xx + yy * yy)
    glow = np.clip(np.exp(-rr * rr * 5.2), 0.0, 1.0)
    glow_rgba = np.stack([
        np.ones_like(glow) * 255,
        np.ones_like(glow) * 255,
        np.ones_like(glow) * 255,
        glow * 255,
    ], axis=-1).astype(np.uint8)
    _save_tex(Image.fromarray(glow_rgba, mode="RGBA"), "Particle_SoftGlow.png", also_resources=True)

    spark = np.clip(np.exp(-(xx * xx * 18.0 + yy * yy * 2.5)), 0.0, 1.0)
    spark_rgba = np.stack([
        np.ones_like(spark) * 255,
        np.clip(210 + spark * 45, 0, 255),
        np.clip(120 + spark * 135, 0, 255),
        spark * 255,
    ], axis=-1).astype(np.uint8)
    _save_tex(Image.fromarray(spark_rgba, mode="RGBA"), "Particle_Spark.png", also_resources=True)

    # 6. Expressway Green Signs (clean vector graphic style)
    for fname, badge, label_top, label_bot in [
        ("Sign_Shuto_C1.png", "C1", "INNER LOOP", "GINZA / SHIBUYA"),
        ("Sign_Shuto_Wangan.png", "B", "BAYSHORE", "DAIBA / HANEDA"),
        ("Sign_ETC_Toll.png", "ETC", "MAINLINE GATE", "CLEAR 300+"),
    ]:
        sig = Image.new("RGB", (512, 256), (12, 102, 58) if badge != "ETC" else (48, 22, 108))
        ds = ImageDraw.Draw(sig)
        ds.rectangle([10, 10, 502, 246], outline=(242, 248, 245), width=8)
        ds.rounded_rectangle([28, 36, 150, 160], radius=16, fill=(242, 248, 245))
        ds.text((54, 82), badge, fill=(12, 82, 48) if badge != "ETC" else (58, 24, 128))
        ds.text((178, 66), label_top, fill=(245, 250, 248))
        ds.text((178, 128), label_bot, fill=(210, 242, 224))
        ds.rectangle([28, 186, 484, 214], fill=(245, 198, 42))
        _save_tex(sig, fname, also_resources=True)

    # 7. Radial Speed Lines overlay
    sl = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    dsl = ImageDraw.Draw(sl)
    cx, cy = 256, 256
    for i in range(64):
        ang = (i / 64.0) * math.pi * 2.0 + float(rng.uniform(-0.02, 0.02))
        r0 = float(rng.uniform(145, 200))
        r1 = 270.0
        a = int(rng.uniform(45, 130))
        dsl.line(
            [(cx + math.cos(ang) * r0, cy + math.sin(ang) * r0),
             (cx + math.cos(ang) * r1, cy + math.sin(ang) * r1)],
            fill=(195, 232, 255, a),
            width=2,
        )
    sl = sl.filter(ImageFilter.GaussianBlur(radius=0.8))
    _save_tex(sl, "UI_SpeedLines.png", also_resources=True)
    print("[WGMT-GEN] Textures created OK")


def _write_wav(path: str, samples: np.ndarray) -> None:
    peak = np.max(np.abs(samples)) + 1e-6
    norm = np.clip(samples / max(1.0, peak) * 0.92, -1.0, 1.0)
    pcm = (norm * 32767.0).astype(np.int16)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())


def _engine_loop(name: str, base_hz: float, harmonics, rumble_hz: float = 0.0, dur: float = 2.0) -> None:
    t = np.linspace(0.0, dur, int(SR * dur), endpoint=False)
    sig = np.zeros_like(t)
    for mult, amp in harmonics:
        f = round(base_hz * mult * dur) / dur
        sig += amp * np.sin(2.0 * math.pi * f * t)
    if rumble_hz > 0.0:
        rf = round(rumble_hz * dur) / dur
        sig *= 0.80 + 0.20 * np.sin(2.0 * math.pi * rf * t)
    sig = np.tanh(sig * 1.45) * 0.72
    _write_wav(os.path.join(AUDIO_DIR, name), sig)


def generate_sfx_and_engines() -> None:
    # Distinct multi-harmonic engine loop signatures per architecture
    _engine_loop("Engine_Idle.wav", 42.0, [(1, 0.55), (2, 0.35), (3, 0.16), (4, 0.08)], rumble_hz=12.0)
    _engine_loop("Engine_Boxer4.wav", 95.0, [(0.5, 0.48), (1, 0.52), (1.5, 0.32), (2, 0.36), (3, 0.18)], rumble_hz=22.0)
    _engine_loop("Engine_Inline6_Turbo.wav", 132.0, [(1, 0.45), (1.5, 0.28), (2, 0.42), (3, 0.30), (6, 0.16), (12, 0.08)])
    _engine_loop("Engine_Rotary13B.wav", 185.0, [(1, 0.52), (2, 0.38), (3, 0.26), (4, 0.22), (5, 0.10)])
    _engine_loop("Engine_Inline4_DOHC.wav", 118.0, [(1, 0.50), (2, 0.36), (3, 0.22), (4, 0.18)])
    _engine_loop("Engine_Exotic_V8_V12.wav", 168.0, [(1, 0.42), (2, 0.40), (3, 0.35), (4, 0.24), (5, 0.18), (6, 0.12)])

    rng = np.random.default_rng(100)

    # Turbo Blow-Off Valve ("Stu-tu-tu-psh!")
    d = 0.55
    t = np.linspace(0.0, d, int(SR * d), endpoint=False)
    noise = rng.normal(0.0, 1.0, len(t))
    flutter = 0.45 + 0.55 * np.maximum(0.0, np.sin(2.0 * math.pi * 16.0 * t))
    env = np.exp(-t * 6.5) * flutter
    whistle = np.sin(2.0 * math.pi * (2400.0 - 1100.0 * t) * t) * np.exp(-t * 9.0) * 0.35
    _write_wav(os.path.join(AUDIO_DIR, "Turbo_BOV.wav"), noise * env * 0.6 + whistle)

    # Exhaust Afterfire pop/bang
    d = 0.22
    t = np.linspace(0.0, d, int(SR * d), endpoint=False)
    pop = (rng.normal(0.0, 1.0, len(t)) * 0.8 + np.sin(2.0 * math.pi * 92.0 * t) * 0.5) * np.exp(-t * 24.0)
    _write_wav(os.path.join(AUDIO_DIR, "Exhaust_Afterfire.wav"), np.tanh(pop * 2.2) * 0.85)

    # Tire Screech loop
    d = 1.2
    t = np.linspace(0.0, d, int(SR * d), endpoint=False)
    screech = (
        np.sin(2.0 * math.pi * 1180.0 * t + np.sin(2.0 * math.pi * 14.0 * t) * 0.4) * 0.35
        + np.sin(2.0 * math.pi * 1540.0 * t) * 0.22
        + rng.normal(0.0, 0.25, len(t))
    )
    _write_wav(os.path.join(AUDIO_DIR, "Tire_Screech.wav"), screech * 0.6)

    # Guardrail scrape metallic crunch
    d = 0.65
    t = np.linspace(0.0, d, int(SR * d), endpoint=False)
    scrape = rng.normal(0.0, 1.0, len(t)) * (0.4 + 0.6 * np.sin(2.0 * math.pi * 42.0 * t)) * np.exp(-t * 3.2)
    ring = np.sin(2.0 * math.pi * 680.0 * t) * np.exp(-t * 7.0) * 0.35
    _write_wav(os.path.join(AUDIO_DIR, "Wall_Scrape.wav"), np.tanh((scrape + ring) * 1.8) * 0.7)

    # Gear shift mechanical clunk
    d = 0.14
    t = np.linspace(0.0, d, int(SR * d), endpoint=False)
    shift = (np.sin(2.0 * math.pi * 190.0 * t) * 0.6 + np.sin(2.0 * math.pi * 520.0 * t) * 0.3) * np.exp(-t * 38.0)
    _write_wav(os.path.join(AUDIO_DIR, "Gear_Shift.wav"), shift * 0.75)

    # Rotary redline warning chime
    d = 0.24
    t = np.linspace(0.0, d, int(SR * d), endpoint=False)
    chime = np.sin(2.0 * math.pi * 1760.0 * t) * np.exp(-t * 14.0) * 0.55
    _write_wav(os.path.join(AUDIO_DIR, "Redline_Chime.wav"), chime)

    # UI Move / Confirm / Countdown / GO
    t = np.linspace(0.0, 0.08, int(SR * 0.08), endpoint=False)
    _write_wav(os.path.join(AUDIO_DIR, "UI_Move.wav"), np.sin(2.0 * math.pi * 880.0 * t) * np.exp(-t * 45.0) * 0.45)

    t = np.linspace(0.0, 0.18, int(SR * 0.18), endpoint=False)
    conf = (np.sin(2.0 * math.pi * 660.0 * t) + np.sin(2.0 * math.pi * 1320.0 * t) * 0.5) * np.exp(-t * 20.0)
    _write_wav(os.path.join(AUDIO_DIR, "UI_Confirm.wav"), conf * 0.45)

    t = np.linspace(0.0, 0.28, int(SR * 0.28), endpoint=False)
    _write_wav(os.path.join(AUDIO_DIR, "Race_Countdown.wav"), np.sin(2.0 * math.pi * 523.25 * t) * np.exp(-t * 9.0) * 0.6)

    t = np.linspace(0.0, 0.55, int(SR * 0.55), endpoint=False)
    go = (np.sin(2.0 * math.pi * 1046.5 * t) + np.sin(2.0 * math.pi * 1568.0 * t) * 0.5) * np.exp(-t * 4.5)
    _write_wav(os.path.join(AUDIO_DIR, "Race_Go.wav"), go * 0.6)
    print("[WGMT-GEN] Engines & SFX created OK")


def _synth_bgm(name: str, bpm: float, root_midi: int, bars: int, bright: float) -> None:
    beat_sec = 60.0 / bpm
    total_sec = beat_sec * 4.0 * bars
    n = int(SR * total_sec)
    t = np.linspace(0.0, total_sec, n, endpoint=False)
    out = np.zeros(n, dtype=np.float32)

    def mtof(m: float) -> float:
        return 440.0 * (2.0 ** ((m - 69.0) / 12.0))

    prog = [0, 0, -4, -4, -2, -2, -5, -5]
    arp_notes = [0, 7, 12, 15, 12, 7, 10, 12]

    # Driving 4-on-the-floor kick + offbeat hi-hat + punchy octave bassline + lead arp
    n_beats = bars * 4
    for b in range(n_beats):
        start = int(b * beat_sec * SR)
        klen = min(int(0.22 * SR), n - start)
        kt = np.linspace(0.0, klen / SR, klen, endpoint=False)
        kf = 140.0 * np.exp(-kt * 26.0) + 48.0
        kick = np.sin(2.0 * math.pi * np.cumsum(kf) / SR) * np.exp(-kt * 13.0)
        out[start:start + klen] += kick * 0.55

        # Offbeat hi-hat
        hat_start = int((b + 0.5) * beat_sec * SR)
        if hat_start < n:
            hlen = min(int(0.07 * SR), n - hat_start)
            ht = np.linspace(0.0, hlen / SR, hlen, endpoint=False)
            rng = np.random.default_rng(b + 10)
            out[hat_start:hat_start + hlen] += rng.normal(0.0, 1.0, hlen) * np.exp(-ht * 55.0) * 0.16

        # 16th-note Euro-trance / synthwave bass & lead arpeggio
        chord_off = prog[(b // 2) % len(prog)]
        for s in range(4):
            ss = int((b + s * 0.25) * beat_sec * SR)
            slen = min(int(beat_sec * 0.24 * SR), n - ss)
            if slen <= 0:
                continue
            st = np.linspace(0.0, slen / SR, slen, endpoint=False)
            bf = mtof(root_midi - 12 + chord_off + (12 if s % 2 == 1 else 0))
            bass = (np.sign(np.sin(2.0 * math.pi * bf * st)) * 0.4 + np.sin(2.0 * math.pi * bf * st) * 0.6)
            out[ss:ss + slen] += bass * np.exp(-st * 11.0) * 0.22

            af = mtof(root_midi + 12 + chord_off + arp_notes[(b * 4 + s) % len(arp_notes)])
            lead = np.sin(2.0 * math.pi * af * st) * 0.55 + np.sin(4.0 * math.pi * af * st) * 0.28 * bright
            out[ss:ss + slen] += lead * np.exp(-st * 7.5) * 0.20 * bright

    # Pad wash across bar boundaries
    bar_idx = (t / (beat_sec * 4.0)).astype(np.int32)
    for bar in range(bars):
        mask = bar_idx == bar
        if not np.any(mask):
            continue
        f1 = mtof(root_midi + prog[(bar * 2) % len(prog)])
        f2 = mtof(root_midi + prog[(bar * 2) % len(prog)] + 7)
        out[mask] += (np.sin(2.0 * math.pi * f1 * t[mask]) + np.sin(2.0 * math.pi * f2 * t[mask])) * 0.08

    _write_wav(os.path.join(AUDIO_DIR, name), np.tanh(out * 1.15) * 0.78)


def generate_bgm() -> None:
    _synth_bgm("BGM_Garage_Midnight.wav", 124.0, 45, 8, bright=0.65)
    _synth_bgm("BGM_C1_MaximumPulse.wav", 156.0, 48, 8, bright=1.0)
    _synth_bgm("BGM_Wangan_320kmh.wav", 162.0, 50, 8, bright=1.15)
    print("[WGMT-GEN] BGM tracks created OK")


def main() -> None:
    _ensure_dirs()
    generate_textures()
    generate_sfx_and_engines()
    generate_bgm()
    print("[WGMT-GEN] ALL DONE")


if __name__ == "__main__":
    main()
