#!/usr/bin/env python3
"""맵 1의 재질 그림을 만든다.

  python tools/art/make_textures.py <Poly Haven 소재 폴더> [출력 폴더]      (numpy, scipy, pillow 필요)

소재 폴더에는 textures/<이름>/<이름>_{diff,nor,arm}.jpg 와 models/<이름>/textures/* 가 있어야 한다.
마스크 PNG는 URP Lit 규칙(R 금속, G AO, A 매끄러움)이다.
"""
import json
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
    tiled = {"herringbone_parquet": 2048, "dark_wood": 1024, "wood_table_001": 1024, "velour_velvet": 512, "brown_leather": 512, "plastered_wall_04": 1024}
    grade = {"dark_wood": (.50, 1.5), "wood_table_001": (.46, 1.8), "velour_velvet": (.80, .85), "herringbone_parquet": (.85, 1.)}    # 채도, 밝기
    for n, size in tiled.items():
        d = SRC / "textures" / n
        s = (size, size); c = load(d / f"{n}_diff.jpg", s); keep, gain = grade.get(n, (1, 1))
        save(f"{n}_diff.jpg", lerp(c.mean(2, keepdims=True), c, keep) * gain); save(f"{n}_nor.jpg", load(d / f"{n}_nor.jpg", s), 90)
        a = load(d / f"{n}_arm.jpg", (size // 2, size // 2)); mask(f"{n}_mask.png", a[..., 2], a[..., 0], 1 - a[..., 1])
        if n == "herringbone_parquet":    # 니스를 두껍게 칠한 마루. 나무보다 다섯 배쯤 강하게 비친다.
            f = np.full(a.shape[:2], .20); save(f"{n}_spec.png", np.dstack([f, f, f, np.clip(1.05 - a[..., 1], 0, .96)]))


def models():
    """glTF가 가리키는 그림을 재질 이름으로 저장한다. 표에 없는 모델은 512로 줄인다."""
    large = {"vintage_grandfather_clock_01", "ArmChair_01", "GothicCabinet_01", "ClassicConsole_01", "fancy_picture_frame_01", "fancy_picture_frame_02", "marble_bust_01", "potted_plant_02"}
    for f in sorted((SRC / "models").glob("*/*.gltf")):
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
        qx, qy = px + np.sin(a) * l, py - np.cos(a) * l; d.line([px, py, qx, qy], fill=255, width=max(1, int(t)))
        if l > 9: [branch(qx, qy, a + rng.uniform(-.6, .6) + s, l * rng.uniform(.66, .82), t * .68) for s in (-.28, .28)]
    for bx, l in ((120, 150), (470, 105), (900, 165)): branch(bx, 860, rng.uniform(-.1, .1), l, 20)
    hedge = 800 + 60 * noise(8, w, 14)[0]; d.polygon([(i, hedge[i]) for i in range(w)] + [(w, h), (0, h)], fill=255)
    tree = gaussian_filter(np.asarray(im) / 255., 1.6)
    c = lerp(sky, rgb(7, 12, 17), np.clip(tree, 0, 1)[..., None] * .96); c = np.dstack([gaussian_filter(c[..., i], 2.2) for i in range(3)])
    save("night_diff.jpg", c, 90)


if __name__ == "__main__":
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(8) as pool:
        for job in [pool.submit(f) for f in (convert, models, photo, wallpaper, rug, dial, books, diary, night)]: job.result()
    print(sum(p.stat().st_size for p in OUT.iterdir()) // 2 ** 20, "MB", len(list(OUT.glob("*.*g"))), "개")
