#!/usr/bin/env python3
"""맵 1의 재질 그림을 만든다.

  python tools/art/make_textures.py <Poly Haven 소재 폴더> [출력 폴더]      (numpy, scipy, pillow 필요)

소재 폴더에는 textures/<이름>/<이름>_{diff,nor,arm}.jpg 와 models/<이름>/textures/* 가 있어야 한다.
마스크 PNG는 URP Lit 규칙(R 금속, G AO, A 매끄러움)이다.
"""
import json
import re
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy.ndimage import gaussian_filter, zoom

ROOT = Path(__file__).resolve().parents[2]
SRC = Path(sys.argv[1])
OUT = Path(sys.argv[2] if len(sys.argv) > 2 else ROOT / "unity/Assets/_Project/Maps/Mansion/Textures")
FONT = str(ROOT / "unity/Assets/_Project/Shared/Fonts/NotoSansKR-Medium.otf")
RNG = np.random.default_rng(1159)
OUT.mkdir(parents=True, exist_ok=True)

lerp = lambda a, b, t: a + (b - a) * t
rgb = lambda *c: np.array(c, float) / 255


def load(path, size=None, mode="RGB"):
    im = Image.open(path).convert(mode)
    return np.asarray(im.resize(size, Image.LANCZOS) if size else im, float) / 255


def save(name, a, quality=88):
    a = (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)
    Image.fromarray(a).save(OUT / name, **({"quality": quality} if name.endswith("jpg") else {"optimize": True}))


def mask(name, metal, ao, smooth):
    m, o, s = np.broadcast_arrays(metal, ao, smooth)
    save(name, np.dstack([m, o, np.zeros_like(m), s]))


def noise(h, w, cells, octaves=4, wrap=True):
    total, amp = np.zeros((h, w)), 1.
    for o in range(octaves):
        ch, cw = max(1, round(cells * h / w)) * 2 ** o, cells * 2 ** o
        g = RNG.random((ch, cw)); g = np.pad(g, 2, mode="wrap")
        z = zoom(g, (h / ch, w / cw), order=3, mode="grid-wrap" if wrap else "nearest")
        y, x = round(2 * h / ch), round(2 * w / cw)
        total += amp * z[y:y + h, x:x + w]; amp *= .5
    lo, hi = np.percentile(total, (1, 99))
    return np.clip((total - lo) / (hi - lo), 0, 1)


def normal(height, strength):
    dy, dx = np.gradient(gaussian_filter(height, .6, mode="wrap"))
    n = np.dstack([-dx * strength, dy * strength, np.ones_like(height)])
    return n / np.linalg.norm(n, axis=2, keepdims=True) * .5 + .5


def convert():
    """받은 재질의 색과 노멀은 크기만 맞추고, ARM은 URP 마스크로 바꾼다."""
    tiled = {"herringbone_parquet": 2048, "dark_wood": 1024, "wood_table_001": 1024, "velour_velvet": 512, "brown_leather": 512, "plastered_wall_04": 1024,
             "wood_plank_wall": 1024, "old_planks_02": 1024, "brown_planks_09": 1024, "cobblestone_floor_08": 2048, "old_stone_wall": 1024, "castle_brick_07": 1024, "stone_brick_wall_001": 1024, "mossy_stone_wall": 1024, "farm_soil": 512}
    grade = {"dark_wood": (.50, 1.5), "wood_table_001": (.46, 1.8), "velour_velvet": (.80, .85), "herringbone_parquet": (.85, 1.), "wood_plank_wall": (.7, .8), "old_planks_02": (.7, .8), "castle_brick_07": (.55, .8), "old_stone_wall": (.6, .85), "stone_brick_wall_001": (.6, .85), "mossy_stone_wall": (.8, .8)}    # 채도, 밝기
    for n, size in tiled.items():
        d = SRC / "textures" / n
        s = (size, size); c = load(d / f"{n}_diff.jpg", s); keep, gain = grade.get(n, (1, 1))
        save(f"{n}_diff.jpg", lerp(c.mean(2, keepdims=True), c, keep) * gain); save(f"{n}_nor.jpg", load(d / f"{n}_nor.jpg", s), 90)
        a = load(d / f"{n}_arm.jpg", (size // 2, size // 2)); mask(f"{n}_mask.png", a[..., 2], a[..., 0], 1 - a[..., 1])
        if n == "herringbone_parquet":    # 니스를 두껍게 칠한 마루. 나무보다 다섯 배쯤 강하게 비친다.
            f = np.full(a.shape[:2], .20); save(f"{n}_spec.png", np.dstack([f, f, f, np.clip(1.05 - a[..., 1], 0, .96)]))


def models(table="PROPS", large=None):
    """glTF가 가리키는 그림을 재질 이름으로 저장한다. large에 없는 모델은 512로 줄인다."""
    large = large or {"vintage_grandfather_clock_01", "ArmChair_01", "GothicCabinet_01", "ClassicConsole_01", "fancy_picture_frame_01", "fancy_picture_frame_02", "marble_bust_01", "potted_plant_02"}
    listed = re.search(rf"^{table} = \{{.*?^\}}", (ROOT / "tools/blender/convert_props.py").read_text(), re.M | re.S).group(); used = set(re.findall(r'\("(\w+)", (?:\d+|None)', listed))
    if table == "PROPS": large |= {"WoodenTable_03", "drawer_cabinet", "barrel_stove", "gothic_statue", "wooden_bookshelf_worn", "street_lamp_01", "shrub_03", "fern_02"}
    for f in sorted((SRC / "models").glob("*/*.gltf")):
        if f.stem not in used: continue
        g = json.loads(f.read_text()); size = (1024, 1024) if f.stem in large else (512, 512); half = (size[0] // 2,) * 2
        img = lambda t: f.parent / g["images"][g["textures"][t["index"]]["source"]]["uri"]
        for m in g["materials"]:
            p, n = m.get("pbrMetallicRoughness", {}), m["name"]
            if "baseColorTexture" not in p or "glass" in n or f.stem == "Chandelier_01": continue
            base = Image.open(img(p["baseColorTexture"])); alpha = m.get("alphaMode", "OPAQUE") != "OPAQUE" and base.mode in ("RGBA", "LA")
            save(f"{n}_diff.{'png' if alpha else 'jpg'}", load(img(p["baseColorTexture"]), size, "RGBA" if alpha else "RGB"))
            if n == "Chandelier_02":    # 밝은 천으로 된 갓만 빛나게 한다.
                c = load(img(p["baseColorTexture"]), size); k = np.clip((c.min(2) - .45) / .15, 0, 1); save(f"{n}_glow.jpg", c * k[..., None])
            if "normalTexture" in m: save(f"{n}_nor.jpg", load(img(m["normalTexture"]), size), 90)
            if "metallicRoughnessTexture" in p:
                path = img(p["metallicRoughnessTexture"]); a = load(path, half); arm = "arm" in path.name
                mask(f"{n}_mask.png", a[..., 2] * p.get("metallicFactor", 1) if arm else p.get("metallicFactor", 0) * 1., a[..., 0] if arm else 1., 1 - a[..., 1])


def photo():
    """Blender가 렌더링한 사진(tools/blender/render_photo.py)을 바랜 인화지로 만든다."""
    raw = SRC / "photo_raw.png"
    if not raw.exists(): return print("photo_raw.png가 없어 사진은 건너뜀")
    g = load(raw, (1024, 760), "L"); h, w = g.shape; g = gaussian_filter(g, .5); g = .18 * gaussian_filter(g, 9) + .82 * g
    y, x = np.mgrid[-1:1:h * 1j, -1:1:w * 1j]; r = np.hypot(x, y); g = np.clip((g - .03) * 1.3, 0, 1) ** .86
    g = g * (1 - .30 * np.clip(r - .55, 0, 1)) + RNG.normal(0, .022, (h, w)); g = lerp(g, .8, .22 * noise(h, w, 3, wrap=False) * np.clip(r - .6, 0, 1) * 2)
    t = np.clip(g, 0, 1)[..., None]; c = np.where(t < .5, lerp(rgb(38, 24, 15), rgb(134, 98, 62), t * 2), lerp(rgb(134, 98, 62), rgb(240, 222, 182), t * 2 - 1))
    im = Image.fromarray((np.clip(c, 0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(im, "RGBA"); rng = np.random.default_rng(5)
    for _ in range(16):
        px, py = rng.uniform(0, w), rng.uniform(0, h); d.line([px, py, px + rng.normal(0, 14), py + rng.uniform(20, 120)], fill=(245, 230, 200, 60), width=1)
    edge = 26; d.rectangle([0, 0, w - 1, h - 1], outline=(232, 214, 178, 255), width=edge); im.save(OUT / "photo_diff.jpg", quality=92)


def wallpaper():
    s = (1024, 1024); d = SRC / "textures/floral_jacquard"
    g = load(d / "floral_jacquard_diff.jpg", s, "L"); g = g - gaussian_filter(g, 60, mode="wrap")
    m = gaussian_filter(g, 1.2, mode="wrap"); lo, hi = np.percentile(m, (12, 88)); m = np.clip((m - lo) / (hi - lo), 0, 1); m = m * m * (3 - 2 * m)
    age = noise(1024, 1024, 3)[..., None]; grain = RNG.normal(0, .010, (1024, 1024, 1))
    base, motif = rgb(43, 66, 66), rgb(92, 112, 98)
    c = lerp(base, motif, m[..., None]) * lerp(.78, 1.1, age) + grain
    save("wallpaper_diff.jpg", c); save("wallpaper_nor.jpg", normal(m, 1.1), 90)
    mask("wallpaper_mask.png", 0, 1, np.asarray(Image.fromarray((lerp(.22, .50, m) * 255).astype(np.uint8)).resize((512, 512))) / 255.)


def rug():
    """실제 직물 사진의 무늬를 필드, 테두리, 가운데 메달리온에 다른 크기와 색으로 짜 넣는다."""
    w, h = 1024, 2048
    g = load(SRC / "textures/floral_jacquard/floral_jacquard_diff.jpg", (1024, 1024), "L"); g = g - gaussian_filter(g, 60, mode="wrap")
    m = gaussian_filter(g, 1.4, mode="wrap"); lo, hi = np.percentile(m, (20, 80)); m = np.clip((m - lo) / (hi - lo), 0, 1); m = m * m * (3 - 2 * m)
    y, x = np.mgrid[0:h, 0:w]; mx, my = np.minimum(x, w - 1 - x), np.minimum(y, h - 1 - y)       # 네 방향 대칭
    tile = lambda s, ox=0: m[(my * s + ox).astype(int) % 1024, (mx * s + ox).astype(int) % 1024][..., None]
    px, py = (w / 2 - mx) * 2.6 / w, (h / 2 - my) * 5 / h; ex, ey = 1.3 - px, 2.5 - py; edge = np.minimum(ex, ey)
    red, wine, navy, ink, gold, cream = rgb(98, 34, 30), rgb(62, 20, 20), rgb(34, 42, 60), rgb(20, 26, 40), rgb(142, 112, 70), rgb(176, 158, 126)
    c = lerp(wine, red, tile(1.5)) ; c = lerp(c, gold, np.clip(tile(1.5) - tile(3.1, 90), 0, 1) * .45)
    a = np.arctan2(py, px); lobes = np.hypot(px / .78, py / 1.35) / (1 + .06 * np.abs(np.cos(8 * a)))
    def put(k, col): c[k] = np.broadcast_to(col, c.shape)[k]
    put(lobes < 1.03, gold); put(lobes < 1.0, lerp(ink, lerp(navy, gold, .55), tile(2.0, 300))); put(lobes < .56, gold); put(lobes < .54, lerp(wine, lerp(red, cream, .45), tile(2.4, 520)))
    corner = np.hypot((1.0 - px) / .52, (2.2 - py) / .80) / (1 + .06 * np.abs(np.cos(6 * np.arctan2(2.2 - py, 1.0 - px)))); put(corner < 1.04, gold); put(corner < 1., lerp(ink, lerp(navy, gold, .5), tile(2.0, 300)))
    put(edge < .30, lerp(ink, lerp(gold, cream, .3), tile(2.6, 700) * .8))
    for at, wide, col in ((.30, .010, gold), (.275, .012, red), (.255, .005, cream), (.075, .005, cream), (.055, .012, red), (.018, .020, wine)): put(np.abs(edge - at) < wide, col)
    fibre = .5 * RNG.random((h, w)) + .5 * gaussian_filter(RNG.random((h, w)), (.4, 2.2)); worn = noise(h, w, 4)[..., None]
    c = np.dstack([gaussian_filter(c[..., i], .7) for i in range(3)])
    c = lerp(c, c.mean(2, keepdims=True), .08 + .25 * worn) * lerp(.70, 1.2, fibre[..., None]) * lerp(1.12, .88, worn)
    small = lambda q: np.asarray(Image.fromarray((np.clip(q, 0, 1) * 255).astype(np.uint8)).resize((512, 1024), Image.LANCZOS)) / 255.
    save("rug_diff.jpg", c, 86); save("rug_nor.jpg", normal(small(fibre), 2.2), 86)


def dial():
    n = 1024; S = 2; N = n * S; im = Image.new("L", (N, N), 0); d = ImageDraw.Draw(im); C = N / 2
    R = N * .485
    def ring(r, w): d.ellipse([C - r, C - r, C + r, C + r], outline=255, width=int(w))
    ring(R * .985, N * .004); ring(R * .925, N * .002)
    for i in range(60):
        a = np.radians(i * 6); big = i % 5 == 0; r0, r1 = R * (.885 if big else .925), R * .985
        d.line([C + np.sin(a) * r0, C - np.cos(a) * r0, C + np.sin(a) * r1, C - np.cos(a) * r1], fill=255, width=int(N * (.010 if big else .0032)))
    font = ImageFont.truetype(FONT, int(N * .092))
    for i in range(1, 13):
        a = np.radians(i * 30); d.text((C + np.sin(a) * R * .755, C - np.cos(a) * R * .755), str(i), font=font, fill=255, anchor="mm")
    ring(R * .33, N * .002); ring(R * .30, N * .0012)
    ink = np.asarray(im.resize((n, n), Image.LANCZOS)) / 255.
    y, x = np.mgrid[0:n, 0:n]; r = np.hypot(x - n / 2, y - n / 2) / (n * .485)
    enamel = lerp(rgb(238, 226, 196), rgb(196, 168, 118), np.clip(r - .45, 0, 1)[..., None] ** 1.5) * lerp(.90, 1.02, noise(n, n, 5)[..., None])
    c = lerp(enamel, rgb(24, 18, 16), ink[..., None] * .96)
    save("dial_diff.jpg", c, 92)


def petals(d, c, r, n, wide, start, fill, tip=0.):
    for i in range(n):
        a = start + i * 2 * np.pi / n; u = np.array([np.sin(a), -np.cos(a)]); s = np.array([u[1], -u[0]])
        t = np.linspace(0, 1, 24); half = wide * r * np.sin(np.pi * t ** .8)
        left = [tuple(c + u * r * q + s * k) for q, k in zip(t, half)]; right = [tuple(c + u * r * q - s * k) for q, k in zip(t, half)]
        if tip: left[-1] = tuple(c + u * r * (1 - tip)); right[-1] = left[-1]
        d.polygon(left + right[::-1], fill=fill)


def emblem(kind, n=512):
    im = Image.new("L", (n, n), 0); d = ImageDraw.Draw(im); c = np.array([n / 2, n / 2]); R = n * .43
    if kind == "snow":
        for i in range(6):
            a = np.radians(i * 60); u = np.array([np.sin(a), -np.cos(a)]); d.line([*c, *(c + u * R)], fill=255, width=22)
            for q, l in ((.42, .30), (.68, .24)):
                for sgn in (-1, 1):
                    b = a + sgn * np.radians(55); p = c + u * R * q; d.line([*p, *(p + np.array([np.sin(b), -np.cos(b)]) * R * l)], fill=255, width=18)
    elif kind == "cherry":
        petals(d, c, R, 5, .33, 0, 255, .16); d.ellipse([*(c - 34), *(c + 34)], fill=0)
        for i in range(10):
            a = np.radians(i * 36 + 18); p = c + np.array([np.sin(a), -np.cos(a)]) * R * .36; d.line([*c, *p], fill=0, width=7); d.ellipse([*(p - 9), *(p + 9)], fill=0)
        d.ellipse([*(c - 18), *(c + 18)], fill=255)
    elif kind == "maple":
        half = [(0, -1), (.10, -.72), (.23, -.80), (.20, -.42), (.50, -.70), (.54, -.52), (.92, -.52), (.80, -.32), (.98, -.18), (.52, .10), (.58, .28), (.10, .22), (.045, .30), (.045, .95)]
        pts = [(c[0] + x * R, c[1] + y * R) for x, y in half] + [(c[0] - x * R, c[1] + y * R) for x, y in half[::-1]]; d.polygon(pts, fill=255)
        for x, y in ((0, -.75), (.55, -.50), (-.55, -.50), (.62, -.12), (-.62, -.12)): d.line([c[0], c[1] + .2 * R, c[0] + x * R, c[1] + y * R], fill=0, width=7)
    elif kind == "drop":
        t = np.linspace(0, 2 * np.pi, 90); d.polygon([(c[0] + R * .62 * np.sin(a) * np.sin(a / 2) ** 1.5, c[1] - R * .95 * np.cos(a)) for a in t], fill=255); d.arc([c[0] - R * .38, c[1] + R * .05, c[0] + R * .38, c[1] + R * .72], 60, 150, fill=0, width=14)
    elif kind == "leaf":
        t = np.linspace(0, 1, 40); half = R * .56 * np.sin(np.pi * t ** .85); y = c[1] - R + 1.65 * R * t; d.polygon([*zip(c[0] + half, y), *zip(c[0] - half[::-1], y[::-1])], fill=255); d.line([c[0], c[1] - R * .7, c[0], c[1] + R], fill=255, width=22); d.line([c[0], c[1] - R * .62, c[0], c[1] + R * .62], fill=0, width=10)
        for q in (-.35, -.02, .30):
            for s in (-1, 1): d.line([c[0], c[1] + q * R, c[0] + s * R * .34, c[1] + (q - .26) * R], fill=0, width=9)
    elif kind == "star":
        d.polygon([(c[0] + np.sin(a) * r, c[1] - np.cos(a) * r) for i in range(10) for a, r in [(i * np.pi / 5, R * (1 if i % 2 == 0 else .42))]], fill=255)
    elif kind == "moon":
        d.ellipse([*(c - R * .92), *(c + R * .92)], fill=255); d.ellipse([c[0] - R * .38, c[1] - R * 1.02, c[0] + R * 1.35, c[1] + R * .62], fill=0)
    else:
        petals(d, c, R, 16, .13, 0, 255); petals(d, c, R * .86, 16, .11, np.pi / 16, 255); d.ellipse([*(c - R * .46), *(c + R * .46)], fill=0); d.ellipse([*(c - R * .40), *(c + R * .40)], fill=255)
        for i in range(60):
            a, q = i * 2.39996, R * .37 * np.sqrt(i / 60); p = c + np.array([np.cos(a), np.sin(a)]) * q; d.ellipse([*(p - 6), *(p + 6)], fill=0)
    return np.asarray(im) / 255.


def books():
    """책등 16칸(8×2). 계절 책 4칸은 따로 만든다."""
    leather = load(SRC / "textures/brown_leather/brown_leather_diff.jpg", (512, 512), "L"); leather = leather / leather.mean()
    def spine(w, h, colour, seed, art=None, label=None):
        rng = np.random.default_rng(seed); tile = np.tile(leather, (h // 512 + 1, w // 512 + 1))[:h, :w]
        c = np.array(colour)[None, None] * tile[..., None] ** 1.4 * np.ones((h, w, 1)); gold = np.zeros((h, w)); x = np.linspace(-1, 1, w)
        bands = [.09, .30, .70, .91] if art is None else [.07, .93]
        for b in bands:
            i = int(b * h); t = max(2, h // 170); c[i - 3 * t:i + 3 * t] *= 1.25; gold[i - 5 * t:i - 4 * t] = 1; gold[i + 4 * t:i + 5 * t] = 1
        im = Image.fromarray((gold * 255).astype(np.uint8)); d = ImageDraw.Draw(im)
        if art is None:                                                         # 읽을 수 없는 낡은 제목 자국
            for k in range(rng.integers(2, 4)):
                yy = h * (.43 + k * .06); ww = w * rng.uniform(.22, .36); d.line([w / 2 - ww, yy, w / 2 + ww, yy], fill=200, width=max(2, h // 90))
            yy = h * .19; r = w * .16; d.regular_polygon((w / 2, yy, r), int(rng.integers(4, 9)), fill=210)
        else:
            e = Image.fromarray((art * 255).astype(np.uint8)).resize((int(w * .84),) * 2, Image.LANCZOS); im.paste(e, (int(w * .08), int(h * .15)))
            size = int(w * (.27 if len(label) < 4 else .21)); d.text((w / 2, h * .74), label, font=ImageFont.truetype(FONT, size), fill=255, anchor="mm")
        g = np.asarray(im) / 255.; g = g * (.80 + .20 * np.random.default_rng(seed + 9).random((h, w)))
        c = lerp(c, rgb(226, 178, 92), g[..., None]); c *= (1 - .35 * np.abs(x) ** 3)[None, :, None]
        return c, g
    colours = [(92, 40, 28), (44, 62, 48), (52, 46, 74), (112, 78, 44), (70, 28, 34), (38, 52, 68), (88, 66, 50), (60, 56, 40), (104, 52, 36), (34, 44, 40), (76, 60, 74), (124, 96, 62), (58, 34, 26), (48, 70, 74), (96, 44, 48), (66, 72, 52)]
    rows = [np.hstack([np.dstack(spine(128, 512, rgb(*colours[r * 8 + i]), r * 8 + i)) for i in range(8)]) for r in (0, 1)]
    a = np.vstack(rows); save("books_diff.jpg", a[..., :3], 90); mask("books_mask.png", a[..., 3] * .8, 1, .34 + .25 * a[..., 3])
    season = [("snow", "눈꽃", (58, 88, 122)), ("cherry", "벚꽃", (150, 78, 98)), ("maple", "단풍", (142, 52, 24)), ("sunflower", "해바라기", (112, 66, 10))]
    a = np.hstack([np.dstack(spine(256, 576, rgb(*col), 40 + i, emblem(k), label)) for i, (k, label, col) in enumerate(season)])
    save("season_diff.jpg", a[..., :3], 92); mask("season_mask.png", a[..., 3] * .8, 1, .34 + .25 * a[..., 3])


def diary():
    w, h = 1024, 700; paper = lerp(rgb(226, 206, 164), rgb(188, 154, 104), noise(h, w, 4, wrap=False)[..., None] ** 2)
    x = np.linspace(-1, 1, w); paper = paper * (1 - .55 * np.exp(-(x / .035) ** 2) - .18 * np.exp(-(x / .16) ** 2))[None, :, None]; paper = paper * (1 - .25 * np.abs(x) ** 6)[None, :, None]
    im = Image.fromarray((np.clip(paper, 0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    for i in range(9):
        for a, b in ((60, 470), (554, 964)): d.line([a, 110 + i * 62, b, 110 + i * 62], fill=(170, 140, 100), width=1)
    f = ImageFont.truetype(FONT, 45); ink = (52, 34, 26)
    left, right = ["서아는", "겨울에 태어나,", "봄에 첫걸음을", "떼고,"], ["가을에 첫 시계를", "고쳤고,", "여름에 떠났다."]
    for lines, x0 in ((left, 74), (right, 566)):
        for i, t in enumerate(lines): d.text((x0, 158 + i * 112), t, font=f, fill=ink, anchor="lm")
    im.save(OUT / "diary_diff.jpg", quality=92)


def night():
    """비 오는 밤의 정원. 유리 너머라 흐리게 보인다."""
    w, h = 1024, 1024; y, x = np.mgrid[0:h, 0:w] / h; cloud = noise(h, w, 3, 6)
    sky = lerp(rgb(20, 34, 54), rgb(58, 84, 112), np.clip(y * 1.3, 0, 1)[..., None]) * lerp(.55, 1.25, cloud[..., None])
    moon = np.exp(-((x - .62) ** 2 + (y - .24) ** 2) / .022) * .9 + np.exp(-((x - .62) ** 2 + (y - .24) ** 2) / .0016) * 1.6
    sky += moon[..., None] * rgb(190, 214, 236) * lerp(.5, 1, cloud[..., None])
    im = Image.new("L", (w, h), 0); d = ImageDraw.Draw(im); rng = np.random.default_rng(3)
    def branch(px, py, a, l, t):
        qx, qy = px + np.sin(a) * l * .5, py - np.cos(a) * l; d.line([px, py, qx, qy], fill=255, width=max(1, int(t)))
        if l > 9: [branch(qx, qy, a + rng.uniform(-.6, .6) + s, l * rng.uniform(.66, .82), t * .68) for s in (-.28, .28)]
    for bx, l in ((120, 150), (470, 105), (900, 165)): branch(bx, 860, rng.uniform(-.1, .1), l, 20)
    hedge = 800 + 60 * noise(8, w, 14)[0]; d.polygon([(i, hedge[i]) for i in range(w)] + [(w, h), (0, h)], fill=255)
    tree = gaussian_filter(np.asarray(im) / 255., 1.6)
    c = lerp(sky, rgb(7, 12, 17), np.clip(tree, 0, 1)[..., None] * .96); c = np.dstack([gaussian_filter(c[..., i], 2.2) for i in range(3)])
    save("night_diff.jpg", c, 90)


NOTES = ("drop", "leaf", "star", "moon")                                  # 도, 레, 미, 솔
small = lambda a, w, h: np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize((w, h), Image.LANCZOS)) / 255.


def stone():
    """이끼와 얼룩이 있는 회색 돌. 분수, 갓돌, 받침에 쓴다."""
    n = 1024; big, fine = noise(n, n, 4, 6), noise(n, n, 60, 3); pits = np.clip((noise(n, n, 40, 2) - .72) * 4, 0, 1); h = .5 * big + .35 * fine - .5 * pits
    c = lerp(rgb(92, 92, 88), rgb(150, 146, 134), (.6 * big + .4 * fine)[..., None]); c = lerp(c, rgb(66, 76, 52), np.clip(noise(n, n, 5, 5) - .62, 0, 1)[..., None] * 1.6) * (1 - .45 * pits[..., None])
    save("stone_diff.jpg", c); save("stone_nor.jpg", normal(h, 5), 90); mask("stone_mask.png", 0., 1 - .5 * small(pits, 512, 512), .30 + .25 * small(1 - fine, 512, 512))


def yard():
    """안뜰: 담쟁이 잎, 울타리, 나무 그림자, 물결, 별이 뜬 하늘."""
    S = 2; n = 256; im = Image.new("L", (n * S, n * S), 0); d = ImageDraw.Draw(im); N = n * S
    half = [(0, -.95), (.16, -.62), (.30, -.42), (.62, -.50), (.92, -.40), (.80, -.10), (.60, .10), (.66, .42), (.40, .56), (.14, .50), (.03, .62)]
    P = lambda x, y: (N / 2 + x * N * .48, N / 2 + y * N * .48); d.polygon([P(x, y) for x, y in half] + [P(-x, y) for x, y in half[::-1]], fill=255); d.line([*P(0, .5), *P(.02, .98)], fill=255, width=9)
    alpha = small(np.asarray(im) / 255., n, n); vein = Image.new("L", (N, N), 0); d = ImageDraw.Draw(vein)
    for x, y in ((0, -.9), (.85, -.36), (-.85, -.36), (.5, .45), (-.5, .45)): d.line([*P(0, .5), *P(x, y)], fill=255, width=6)
    v = small(gaussian_filter(np.asarray(vein) / 255., 1.5), n, n); c = lerp(rgb(34, 58, 26), rgb(66, 92, 40), noise(n, n, 4, wrap=False)[..., None]); c = lerp(c, rgb(120, 138, 84), v[..., None] * .8); save("ivy_diff.png", np.dstack([c, alpha]))
    w, h = 1024, 256; leaf = noise(h, w, 60, 3); y = np.linspace(1, 0, h)[:, None]; top = .72 + .22 * noise(8, w, 22, 3)[0]; a = np.clip((top[None] - y) * 14 + (leaf - .5) * 3, 0, 1); save("hedge_diff.png", np.dstack([lerp(rgb(10, 18, 12), rgb(30, 46, 26), leaf[..., None] ** 2), a]))
    w, h = 1024, 1024; im = Image.new("L", (w * 2, h * 2), 0); d = ImageDraw.Draw(im); rng = np.random.default_rng(12)
    def branch(px, py, a, l, t):
        qx, qy = px + np.sin(a) * l * .5, py - np.cos(a) * l; d.line([px, py, qx, qy], fill=255, width=max(2, int(t)))
        if l > 16: [branch(qx, qy, a + rng.uniform(-.35, .35) + s, l * rng.uniform(.68, .84), t * .68) for s in (-.34, .34)]
    for i in (0, 1): branch(512 + 1024 * i, 2046, 0, 400, 60)
    a = small(np.asarray(im) / 255., w, h); a[:, :6] = a[:, 509:515] = a[:, -6:] = 0; save("tree_diff.png", np.dstack([np.broadcast_to(rgb(16, 20, 26), (h, w, 3)), a]))
    n = 512; save("water_nor.jpg", normal(noise(n, n, 5, 4), 3), 92)
    w, h = 2048, 1024; v, u = np.mgrid[0:h, 0:w]; lat = np.pi / 2 - (v + .5) / h * np.pi; lon = np.pi - (u + .5) / w * 2 * np.pi
    x, y, z = np.cos(lat) * np.cos(lon), np.sin(lat), np.cos(lat) * np.sin(lon); m = np.array([-1, .78, -.22]); m /= np.linalg.norm(m); near = x * m[0] + y * m[1] + z * m[2]; ang = np.degrees(np.arccos(np.clip(near, -1, 1)))
    up = np.clip(y, 0, 1)[..., None]; c = lerp(rgb(30, 46, 74), rgb(7, 12, 26), up ** .6); cloud = np.clip(noise(h, w, 6, 6) - .42, 0, 1) * 1.7 * np.clip(y * 4, 0, 1); lit = np.exp(-ang / 26)
    stars = np.zeros((h, w)); rng = np.random.default_rng(8)
    for _ in range(2600):
        q = np.arcsin(rng.uniform(.02, 1)); i, j = int((np.pi / 2 - q) / np.pi * h), rng.integers(w); stars[i, j] = rng.uniform(.25, 1) ** 2
    stars = np.clip(gaussian_filter(stars, .55) * 3.2, 0, 1); c = c + (stars * np.clip(1 - 1.6 * cloud, 0, 1) * np.clip((ang - 5) / 20, 0, 1))[..., None] * rgb(214, 226, 250)
    c = lerp(c, lerp(rgb(20, 28, 42), rgb(150, 172, 206), lit[..., None]), np.clip(cloud, 0, .85)[..., None]); c += np.exp(-ang / 7)[..., None] * rgb(120, 146, 190) * .55
    k = 180; edge = np.linspace(.5, 0, k)[None, :, None]; left, right = c[:, :k].copy(), c[:, -k:].copy()    # 좌우 끝을 서로 섞어 이음새를 없앤다.
    c[:, :k] = lerp(left, right[:, ::-1], edge); c[:, -k:] = lerp(right, left[:, ::-1], edge[:, ::-1])
    disc = np.clip((1.9 - ang) / .12, 0, 1); face = lerp(.72, 1.0, noise(h, w, 90, 3)); c = lerp(c, rgb(255, 250, 232) * face[..., None], disc[..., None]); save("sky_diff.jpg", c, 95)


def signs():
    """음 문양, 달빛 문양, 숫자 바퀴."""
    pic = {k: small(emblem(k), 256, 256) for k in (*NOTES, "snow", "cherry", "maple", "sunflower")}; w = 256
    wood = load(SRC / "textures/dark_wood/dark_wood_diff.jpg", (1024, 1024))[:w] * 1.2; ink = np.hstack([np.pad(small(pic[k], 200, 200), 28) for k in NOTES]); y, x = np.mgrid[0:w, 0:4 * w]; edge = np.minimum.reduce([x % w, w - 1 - x % w, y, w - 1 - y])
    ink = np.maximum(ink, ((edge > 8) & (edge < 14)) * 1.); save("note_diff.jpg", lerp(wood, rgb(236, 190, 104), ink[..., None]), 92); mask("note_mask.png", ink * .8, 1, .35 + .2 * ink); save("note_glow_diff.jpg", ink[..., None] * np.ones(3), 90)
    glow = np.hstack([np.pad(small(pic[k], 208, 208), 24) for k in NOTES]); g = np.clip(glow + .75 * gaussian_filter(glow, 9), 0, 1); save("note_glow_diff.jpg", g[..., None] * np.ones(3), 92)
    n = 256; y, x = np.mgrid[-1:1:n * 1j, -1:1:n * 1j]; r = np.hypot(x, y); save("halo_diff.jpg", (np.exp(-((r - .72) / .07) ** 2) + .35 * np.exp(-((r - .72) / .2) ** 2) * (r < 1))[..., None] * np.clip((1 - r) * 8, 0, 1)[..., None] * np.ones(3), 92)
    n = 1024; a = np.zeros((n, n))
    for k, hour in (("snow", 1), ("cherry", 4), ("maple", 9), ("sunflower", 7)):
        q = np.radians(hour * 30); s = 190; cx, cy = n / 2 + np.sin(q) * n * .485 * .52, n / 2 - np.cos(q) * n * .485 * .52; i, j = int(cy - s / 2), int(cx - s / 2); a[i:i + s, j:j + s] = np.maximum(a[i:i + s, j:j + s], small(pic[k], s, s))
        yy, xx = np.mgrid[0:n, 0:n]; rr = np.hypot(xx - cx, yy - cy); a = np.maximum(a, np.exp(-((rr - s * .60) / 3) ** 2) * .8)
    a = np.clip(a + .7 * gaussian_filter(a, 10), 0, 1); save("moonmarks_diff.jpg", a[..., None] * np.ones(3), 92)
    w, h = 128, 1280; im = Image.new("L", (w * 2, h * 2), 0); d = ImageDraw.Draw(im); f = ImageFont.truetype(FONT, 190)
    for i in range(10): d.text((w, (9 - i) * 256 + 128), str(i), font=f, fill=255, anchor="mm")
    ink = small(np.asarray(im) / 255., w, h); base = lerp(rgb(232, 220, 190), rgb(206, 186, 146), noise(h, w, 3)[..., None]); line = (np.arange(h) % 128 < 2)[:, None] * .5; save("digits_diff.jpg", lerp(base, rgb(26, 18, 16), np.maximum(ink, line)[..., None] * .95), 94)


def scrawl(d, pts, colour, width, rng, wobble=2.):
    """크레파스처럼 흔들리는 선."""
    pts = np.array(pts, float); out = []
    for a, b in zip(pts, pts[1:]):
        k = max(2, int(np.hypot(*(b - a)) / 9)); out += [tuple(a + (b - a) * i / k + rng.normal(0, wobble, 2)) for i in range(k)]
    out.append(tuple(pts[-1]))
    for p, q in zip(out, out[1:]): d.line([p, q], fill=colour, width=int(width * rng.uniform(.75, 1.2)))
    for p in out: d.ellipse([p[0] - width * .45, p[1] - width * .45, p[0] + width * .45, p[1] + width * .45], fill=colour)


def papers():
    rng = np.random.default_rng(30); aged = lambda h, w, a, b: lerp(rgb(*a), rgb(*b), noise(h, w, 4, wrap=False)[..., None] ** 2)
    img = lambda a: Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))
    # 설계도
    w, h = 1408, 1010; im = img(aged(h, w, (34, 66, 104), (22, 46, 78))); d = ImageDraw.Draw(im); line = (206, 222, 236)
    for i in range(0, w, 44): d.line([i, 0, i, h], fill=(44, 78, 118))
    for i in range(0, h, 44): d.line([0, i, w, i], fill=(44, 78, 118))
    d.rectangle([24, 24, w - 24, h - 24], outline=line, width=3)
    def wheel(cx, cy, r, n, label):
        p = [(cx + np.cos(a) * q, cy + np.sin(a) * q) for i in range(n) for a, q in ((2 * np.pi * (i - .22) / n, r * .93), (2 * np.pi * (i - .14) / n, r * 1.07), (2 * np.pi * (i + .14) / n, r * 1.07), (2 * np.pi * (i + .22) / n, r * .93))]; d.line([*p, p[0]], fill=line, width=3)
        d.ellipse([cx - 9, cy - 9, cx + 9, cy + 9], outline=line, width=3); d.text((cx, cy + r + 38), label, font=ImageFont.truetype(FONT, 34), fill=line, anchor="mm")
    wheel(200, 430, 66, 12, "12"); wheel(200 + 66 + 100, 430, 100, 18, "?"); wheel(366 + 100 + 198, 430, 198, 36, "?")
    d.arc([120, 300, 280, 380], 190, 350, fill=line, width=4); d.text((200, 280), "세 바퀴", font=ImageFont.truetype(FONT, 38), fill=(255, 226, 150), anchor="mm"); d.arc([540, 130, 790, 240], 190, 350, fill=line, width=4); d.text((664, 118), "한 바퀴", font=ImageFont.truetype(FONT, 38), fill=(255, 226, 150), anchor="mm")
    d.line([870, 430, 985, 430], fill=line, width=3)
    d.ellipse([1040, 380, 1210, 520], outline=line, width=4); d.ellipse([1150, 300, 1250, 400], outline=line, width=4); d.polygon([(1246, 340), (1300, 356), (1244, 368)], outline=line); d.ellipse([1206, 330, 1220, 344], fill=line); d.polygon([(1048, 440), (950, 400), (956, 470), (1044, 480)], outline=line); d.arc([1070, 400, 1180, 500], 10, 190, fill=line, width=4)
    for x in (1110, 1150): d.line([x, 518, x, 570], fill=line, width=4)
    for i, (x, y) in enumerate(((1290, 270), (1330, 225))): d.ellipse([x, y, x + 24, y + 18], fill=line); d.line([x + 22, y + 8, x + 22, y - 44], fill=line, width=4)
    d.text((w / 2, 760), "태엽이 세 번 돌면 새는 한 번 운다.", font=ImageFont.truetype(FONT, 58), fill=(255, 240, 200), anchor="mm"); d.text((w / 2, 850), "톱니가 서로 꼭 맞물리는 짝은 하나뿐이다.", font=ImageFont.truetype(FONT, 40), fill=line, anchor="mm"); d.text((w - 60, h - 60), "노래하는 새 · 서아에게", font=ImageFont.truetype(FONT, 30), fill=line, anchor="rm"); im.save(OUT / "blueprint_diff.jpg", quality=92)
    # 편지
    w, h = 768, 1024; im = img(aged(h, w, (236, 222, 188), (206, 178, 130))); d = ImageDraw.Draw(im); ink = (46, 32, 30)
    lines = ["서아에게", "", "네가 ‘오늘 안에는 돌아올게’", "하고 나간 날부터, 이 집의", "오늘은 끝나지 않았다.", "", "늦어도 괜찮다. 등불은 저절로", "켜지고, 태엽 인형이 문까지", "마중을 나갈 거다.", "", "이제 멈춰 둔 1분을", "너에게 돌려주마.", "", "언제나 기다리는 아버지가"]
    for i, t in enumerate(lines): d.text((w - 80 if i == len(lines) - 1 else 80, 100 + i * 62), t, font=ImageFont.truetype(FONT, 42 if i else 50), fill=ink, anchor="rm" if i == len(lines) - 1 else "lm")
    im.save(OUT / "letter_diff.jpg", quality=92)
    # 어린 서아의 그림: 집, 시계, 아빠와 나, 새
    w, h = 1024, 768; im = img(aged(h, w, (244, 236, 214), (224, 206, 168))); d = ImageDraw.Draw(im); red, blue, green, brown, yellow, black, pink = (204, 62, 48), (56, 104, 178), (74, 140, 66), (132, 84, 48), (238, 184, 42), (52, 46, 50), (232, 130, 140)
    for y in range(640, 768, 16): scrawl(d, [(0, y), (1024, y + rng.uniform(-8, 8))], green, 9, rng, 3)
    for i in range(12): a = i * np.pi / 6; scrawl(d, [(140 + 70 * np.cos(a), 130 + 70 * np.sin(a)), (140 + 112 * np.cos(a), 130 + 112 * np.sin(a))], yellow, 9, rng)
    for r in range(8, 60, 11): scrawl(d, [(140 + r * np.cos(a), 130 + r * np.sin(a)) for a in np.linspace(0, 6.3, 22)], yellow, 11, rng)
    for y in range(330, 640, 15): scrawl(d, [(420, y), (800, y)], (222, 176, 130), 9, rng, 3)
    scrawl(d, [(420, 330), (420, 640), (800, 640), (800, 330), (420, 330)], brown, 12, rng); scrawl(d, [(385, 335), (610, 170), (835, 335), (385, 335)], red, 14, rng)
    for i in range(7): scrawl(d, [(430 + i * 26, 318), (610, 188 + i * 8)], red, 10, rng); scrawl(d, [(790 - i * 26, 318), (610, 188 + i * 8)], red, 10, rng)
    for r in (62, 56): scrawl(d, [(610 + r * np.cos(a), 420 + r * np.sin(a)) for a in np.linspace(0, 6.4, 24)], blue, 9, rng)
    scrawl(d, [(610, 420), (610, 376)], black, 8, rng); scrawl(d, [(610, 420), (640, 436)], black, 9, rng); scrawl(d, [(575, 640), (575, 530), (645, 530), (645, 640)], brown, 10, rng)
    def person(x, y, s, body, hair):
        for r in range(6, int(34 * s), 9): scrawl(d, [(x + r * np.cos(a), y + r * np.sin(a)) for a in np.linspace(0, 6.3, 16)], (246, 208, 172), 9, rng)
        scrawl(d, [(x + 36 * s * np.cos(a), y + 36 * s * np.sin(a)) for a in np.linspace(3.3, 6.1, 12)], hair, 14 * s, rng); [d.ellipse([x + q * 12 * s - 4, y - 5, x + q * 12 * s + 4, y + 3], fill=black) for q in (-1, 1)]; scrawl(d, [(x - 13 * s, y + 13 * s), (x, y + 19 * s), (x + 13 * s, y + 13 * s)], red, 5, rng, 1)
        for q in np.linspace(-26, 26, 6): scrawl(d, [(x + q * .5 * s, y + 38 * s), (x + q * s, y + 130 * s)], body, 11, rng)
        for q in (-1, 1): scrawl(d, [(x + q * 14 * s, y + 132 * s), (x + q * 16 * s, y + 190 * s)], black, 9, rng); scrawl(d, [(x + q * 18 * s, y + 58 * s), (x + q * 62 * s, y + 96 * s)], body, 9, rng)
    person(190, 440, 1.05, blue, (120, 120, 126)); person(318, 520, .68, pink, brown)
    scrawl(d, [(880, 250), (905, 226), (930, 250), (955, 226), (980, 250)], blue, 9, rng); d.text((900, 700), "아빠랑 나", font=ImageFont.truetype(FONT, 44), fill=(80, 60, 90), anchor="mm"); im = im.filter(ImageFilter.GaussianBlur(.8)); im.save(OUT / "drawing_diff.jpg", quality=92)


if __name__ == "__main__":
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(8) as pool:
        for job in [pool.submit(f) for f in (convert, models, photo, wallpaper, rug, dial, books, diary, night, stone, yard, signs, papers)]: job.result()
    print(sum(p.stat().st_size for p in OUT.iterdir()) // 2 ** 20, "MB", len(list(OUT.glob("*.*g"))), "개")
