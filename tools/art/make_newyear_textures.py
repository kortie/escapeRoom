#!/usr/bin/env python3
"""맵 3의 재질 그림을 만든다.

  python tools/art/make_newyear_textures.py <Poly Haven 소재 폴더> [출력 폴더]      (numpy, scipy, pillow)

소재 폴더의 구성은 make_textures.py와 같다. 하늘은 hdris/rogland_clear_night를 쓴다.
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve()
if len(sys.argv) < 3: sys.argv.append(str(HERE.parents[2] / "unity/Assets/_Project/Maps/NewYear/Textures"))
sys.path.insert(0, str(HERE.parent))
import make_textures as base
from make_textures import *

hand = lambda n: ImageFont.truetype(FONT, n)
img = lambda a: Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))
INK = (52, 44, 48)


def surfaces():
    """색 그림은 크기와 색만 맞추고, ARM은 URP 마스크로 바꾼다. (크기, 채도, 밝기, 물들일 색)"""
    grade = {"hinoki_planks": (2048, .9, .80, (255, 206, 150)), "japanese_cedar_planks": (1024, .8, .62, (255, 206, 168)), "clay_plaster": (1024, .8, 1.05, None), "plastered_stone_wall": (1024, .7, .95, None),
             "grey_roof_tiles_02": (1024, .4, .62, (206, 220, 240)), "rough_linen": (512, .3, 1.2, None), "white_plaster_rough_01": (1024, .5, 1.05, (255, 248, 234))}
    for n, (size, keep, gain, tint) in grade.items():
        d = SRC / "textures" / n; s = (size, size); c = load(d / f"{n}_diff.jpg", s); c = lerp(c.mean(2, keepdims=True), c, keep) * gain * (rgb(*tint) if tint else 1)
        save(f"{n}_diff.jpg", c, 90); save(f"{n}_nor.jpg", load(d / f"{n}_nor.jpg", s), 90); a = load(d / f"{n}_arm.jpg", (size // 2,) * 2); mask(f"{n}_mask.png", a[..., 2], a[..., 0], 1 - a[..., 1])
    # 갓 내린 눈: 요철은 사진에서 가져오고 흙이 비치는 색은 덮는다.
    d, s = SRC / "textures/snow_03", (2048, 2048); c = load(d / "snow_03_diff.jpg", s).mean(2, keepdims=True); c = np.clip((c - c.mean()) * .28 + .86 + .05 * (noise(2048, 2048, 7, 3)[..., None] - .5), 0, 1) * rgb(240, 247, 255); save("snow_03_diff.jpg", c, 90)
    save("snow_03_nor.jpg", load(d / "snow_03_nor.jpg", s), 90); a = load(d / "snow_03_arm.jpg", (1024, 1024)); mask("snow_03_mask.png", a[..., 2] * 0, .78 + .22 * a[..., 0], .22 + .18 * noise(1024, 1024, 120, 2))
    # 양털: 동글동글 말린 털 뭉치
    n = 1024; w = lambda k, o: 1 - np.abs(2 * np.clip((noise(n, n, k, o) - .5) * 1.5 + .5, 0, 1) - 1); g = .6 * w(9, 2) + .3 * w(20, 2) + .1 * noise(n, n, 120, 2); save("wool_diff.jpg", lerp(rgb(214, 200, 182), rgb(255, 251, 242), np.clip(g * 1.25, 0, 1)[..., None]), 90); save("wool_nor.jpg", normal(g, 5), 90)
    # 청사초롱: 대나무 살이 비치는 비단
    y = np.arange(512) / 512; t = .62 + .38 * np.abs(np.sin(np.pi * y * 26)) ** .35; save("lantern_diff.jpg", t[:, None, None] * (.90 + .10 * noise(512, 512, 60, 3)[..., None]) * np.ones(3), 90)
    n = 512; g = .6 * noise(n, n, 40, 3) + .4 * noise(n, n, 9, 3); save("detail_diff.jpg", (.735 + (g - g.mean()) * .10)[..., None] * np.ones(3), 92); save("detail_nor.jpg", normal(g, 1.4), 92)
    # 창호지: 닥나무 섬유가 비친다.
    n = 1024; im = Image.new("L", (n, n), 0); d = ImageDraw.Draw(im); rng = np.random.default_rng(5)
    for _ in range(1500):
        x, y, a, l = rng.uniform(0, n), rng.uniform(0, n), rng.uniform(0, 6.28), rng.uniform(14, 70); b = a + rng.normal(0, .8); d.line([(x, y), (x + np.cos(a) * l, y + np.sin(a) * l), (x + np.cos(a) * l + np.cos(b) * l * .6, y + np.sin(a) * l + np.sin(b) * l * .6)], fill=int(rng.uniform(60, 220)), width=1)
    f = gaussian_filter(np.asarray(im, float) / 255, .8, mode="wrap"); c = (.90 + .07 * noise(n, n, 6)[..., None] - .20 * f[..., None]) * rgb(255, 246, 226); save("hanji_diff.jpg", c, 90); save("hanji_nor.jpg", normal(f + .3 * noise(n, n, 90, 2), 1.2), 88)
    t = np.tile(noise(4, n, 60, 3).mean(0, keepdims=True), (n, 1)); save("brushed_nor.jpg", normal(lerp(t, noise(n, n, 200, 2), .1), .7), 90)
    g = noise(n, n, 70, 3); r = noise(n, n, 6, 4); c = lerp(rgb(74, 92, 78), rgb(150, 118, 62), np.clip(r * 1.3 - .2, 0, 1)[..., None]) * (.8 + .4 * g[..., None]); save("bronze_diff.jpg", c); save("bronze_nor.jpg", normal(g * .5 + r, 1.6), 90); mask("bronze_mask.png", .85, 1., .35 + .35 * base.small(r, 512, 512))
    b = noise(n, n, 8, 4); e = noise(n, n, 50, 3); c = lerp(rgb(62, 34, 22), rgb(112, 66, 40), (.6 * b + .4 * e)[..., None]); save("onggi_diff.jpg", c); save("onggi_nor.jpg", normal(b * .5 + e * .2, 1.5), 90)
    y, x = np.mgrid[0:n, 0:n] / n; rib = noise(n, 64, 40, 4); rib = np.asarray(img(np.dstack([noise(n, n, 22, 4)] * 3)).resize((n, n)))[..., 0] / 255.; crack = np.abs(np.sin(2 * np.pi * (x * 9 + .5 * noise(n, n, 5, 4)))) ** .5; c = lerp(rgb(46, 34, 28), rgb(128, 104, 84), (.55 * crack + .45 * rib)[..., None]); save("bark_diff.jpg", c); save("bark_nor.jpg", normal(crack + .5 * rib, 4), 90)
    im = Image.new("L", (512, 512), 0); d = ImageDraw.Draw(im)                                                                                      # 솔잎 다발
    for i in range(70): a = np.radians(rng.uniform(-80, 80)); l = rng.uniform(300, 490); d.line([(256, 505), (256 + np.sin(a) * l * .52, 505 - np.cos(a) * l)], fill=255, width=4)
    a = np.asarray(im, float) / 255; c = np.dstack([lerp(rgb(24, 52, 34), rgb(84, 122, 72), noise(512, 512, 30, 2)[..., None]), a]); save("tree_needle_diff.png", c)
    save("tree_snow_diff.png", np.dstack([lerp(rgb(176, 192, 220), rgb(246, 250, 255), noise(512, 512, 24, 3)[..., None]), a]))                      # 눈 덮인 솔잎


def cloth():
    """조각보 이불, 색동 천, 복주머니 비단."""
    n = 1024; rng = np.random.default_rng(8); weave = .93 + .07 * noise(n, n, 200, 2); pal = [(214, 74, 78), (240, 180, 66), (64, 128, 112), (74, 98, 160), (238, 226, 206), (196, 122, 156), (142, 172, 96), (232, 142, 96)]
    im = Image.new("RGB", (n, n)); d = ImageDraw.Draw(im); H = np.zeros((n, n)); last = None
    def split(x0, y0, x1, y1, k):
        nonlocal last
        w, h = x1 - x0, y1 - y0
        if k == 0 or min(w, h) < 120:
            c = pal[rng.integers(len(pal))]
            while c == last: c = pal[rng.integers(len(pal))]
            last = c; d.rectangle([x0, y0, x1, y1], fill=c); d.rectangle([x0 + 9, y0 + 9, x1 - 9, y1 - 9], outline=tuple(int(v * .82) for v in c), width=2); yy, xx = np.mgrid[y0:y1, x0:x1]; H[y0:y1, x0:x1] = np.minimum(1, np.minimum(np.minimum(xx - x0, x1 - xx), np.minimum(yy - y0, y1 - yy)) / 26) ** .5; return
        q = rng.uniform(.36, .64)
        if w > h: m = int(x0 + w * q); split(x0, y0, m, y1, k - 1); split(m, y0, x1, y1, k - 1)
        else: m = int(y0 + h * q); split(x0, y0, x1, m, k - 1); split(x0, m, x1, y1, k - 1)
    split(0, 0, n, n, 6); save("quilt_diff.jpg", np.asarray(im, float) / 255 * weave[..., None], 92); save("quilt_nor.jpg", normal(H * 3 + .6 * noise(n, n, 12, 3) + .1 * noise(n, n, 200, 1), 2.4), 90)
    s = np.array([(198, 40, 52), (246, 200, 60), (52, 116, 92), (246, 240, 228), (58, 84, 156), (226, 120, 150)]) / 255; m = 512; i = (np.arange(m) * 12 // m) % 6; save("saekdong_diff.jpg", np.tile(s[i][None], (m, 1, 1)) * (.94 + .06 * noise(m, m, 120, 2))[..., None], 92)
    # 다섯 봉우리와 해와 달: 병풍 여섯 폭에 이어지는 그림
    w, h = 2048, 1024; y, x = np.mgrid[0:h, 0:w]; silk = noise(h, w, 3, 5); c = lerp(rgb(206, 188, 150), rgb(236, 222, 188), silk[..., None]); im = img(c); d = ImageDraw.Draw(im)
    for cx, col in ((430, (196, 52, 40)), (1610, (246, 240, 222))): d.ellipse([cx - 84, 110, cx + 84, 278], fill=col, outline=(120, 90, 60), width=3)
    peaks = [(230, 420, 330), (610, 330, 320), (1024, 210, 400), (1440, 330, 320), (1820, 420, 330)]
    for cx, top, half in peaks:
        for k in range(26):
            q = k / 26; col = tuple(int(v) for v in lerp(np.array((38, 84, 116)), np.array((92, 138, 98)), q) * (1 if k % 2 else .86)); y0 = top + (820 - top) * q; ww = half * (1 - q) ** 1.0
            pts = [(cx + (half * (yy ** 1.25)) * s + 9 * np.sin(yy * 40 + cx), top + (840 - top) * yy) for s, ys in ((-1, np.linspace(q, 1, 24)), (1, np.linspace(1, q, 24))) for yy in ys]; d.polygon(pts, fill=col)
    for k in range(9):
        for i in range(-1, 26): r = 48; cx, cy = i * 84 + (k % 2) * 42, 846 + k * 26; d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(228, 232, 222)); [d.arc([cx - r + e, cy - r + e, cx + r - e, cy + r - e], 180, 360, fill=(56, 104, 134), width=4) for e in (0, 13, 26)]
    for cx, s in ((90, 1), (1958, -1)):
        d.line([(cx, 850), (cx + 26 * s, 640), (cx - 10 * s, 470), (cx + 30 * s, 330)], fill=(132, 66, 48), width=26)
        for bx, by in ((-60, 500), (70, 430), (-20, 350), (60, 310), (110, 560)): d.ellipse([cx + bx * s - 78, by - 34, cx + bx * s + 78, by + 34], fill=(46, 92, 62), outline=(28, 62, 44), width=3)
    c = np.asarray(im.filter(ImageFilter.GaussianBlur(.8)), float) / 255; save("screen_diff.jpg", c * (.88 + .16 * silk[..., None]) * (.96 + .05 * noise(h, w, 300, 1)[..., None]), 92)
    # 단청: 처마 밑 부재에 두르는 무늬
    w, h = 1024, 256; im = Image.new("RGB", (w, h), (34, 104, 88)); d = ImageDraw.Draw(im); d.rectangle([0, 0, w, 20], fill=(168, 46, 36)); d.rectangle([0, h - 20, w, h], fill=(168, 46, 36)); d.rectangle([0, 22, w, 28], fill=(240, 226, 196)); d.rectangle([0, h - 28, w, h - 22], fill=(240, 226, 196))
    for i in range(4):
        cx = 128 + i * 256
        for r, col in ((86, (240, 226, 196)), (78, (196, 60, 44)), (62, (240, 180, 70)), (48, (44, 74, 140)), (34, (240, 226, 196)), (24, (196, 60, 44))):
            for k in range(8): a = k * np.pi / 4; qx, qy = cx + np.cos(a) * r * .5, 128 + np.sin(a) * r * .5; d.ellipse([qx - r * .42, qy - r * .42, qx + r * .42, qy + r * .42], fill=col)
        for s in (-1, 1): q = cx + s * 128; d.polygon([(q, 60), (q + 26, 128), (q, 196), (q - 26, 128)], fill=(240, 180, 70)); d.polygon([(q, 84), (q + 16, 128), (q, 172), (q - 16, 128)], fill=(44, 74, 140))
    save("dancheong_diff.jpg", np.asarray(im, float) / 255 * (.80 + .22 * noise(h, w, 30, 4)[..., None]), 92)


def animal(d, cx, cy, r, kind, face=None):
    """띠 동물 얼굴. 귀와 뿔, 주둥이로 구별한다."""
    col = {"쥐": (158, 158, 170), "소": (176, 112, 66), "호랑이": (240, 156, 44), "토끼": (250, 240, 238), "용": (62, 150, 104), "뱀": (128, 176, 70), "말": (150, 88, 52), "양": (250, 246, 236), "원숭이": (146, 92, 58), "닭": (250, 248, 240), "개": (222, 180, 120), "돼지": (246, 170, 176)}[kind]
    dark = tuple(int(v * .62) for v in col); E = lambda x, y, a, b, c, o=None: d.ellipse([cx + (x - a) * r, cy + (y - b) * r, cx + (x + a) * r, cy + (y + b) * r], fill=c, outline=o, width=max(1, int(r * .035))); P = lambda pts, c: d.polygon([(cx + x * r, cy + y * r) for x, y in pts], fill=c)
    L = lambda pts, c, w: d.line([(cx + x * r, cy + y * r) for x, y in pts], fill=c, width=max(1, int(w * r)), joint="curve")
    for s in (-1, 1):
        if kind == "쥐": E(s * .62, -.58, .36, .36, col, dark); E(s * .62, -.58, .20, .20, (246, 190, 196))
        if kind == "소": P([(s * .30, -.62), (s * .92, -1.02), (s * .62, -.42)], (238, 226, 198)); E(s * .84, -.22, .26, .15, col, dark)
        if kind == "호랑이": E(s * .60, -.64, .25, .25, col, dark); E(s * .60, -.62, .12, .12, (252, 240, 226))
        if kind == "토끼": E(s * .28, -1.02, .17, .52, col, dark); E(s * .28, -1.0, .08, .38, (250, 184, 192))
        if kind == "용": P([(s * .22, -.66), (s * .52, -1.12), (s * .46, -.86), (s * .76, -.98), (s * .50, -.50)], (240, 190, 70)); L([(s * .34, .30), (s * .80, .10), (s * 1.08, .32)], (240, 190, 70), .06)
        if kind == "말": P([(s * .22, -.72), (s * .40, -1.12), (s * .56, -.62)], col)
        if kind == "양": E(s * .84, -.10, .30, .15, (240, 206, 186), dark)
        if kind == "원숭이": E(s * .84, -.05, .26, .28, (240, 200, 166), dark)
        if kind == "개": E(s * .74, -.18, .22, .46, (150, 104, 60), dark)
        if kind == "돼지": P([(s * .28, -.66), (s * .74, -.96), (s * .72, -.42)], (236, 142, 152))
    if kind == "닭":
        for x in (-.2, 0, .2): E(x, -.86, .16, .22, (212, 44, 38))
    if kind == "양":
        for k in range(12): a = k * np.pi / 6; E(np.cos(a) * .66, np.sin(a) * .62 - .10, .30, .30, col, (214, 204, 188))
        E(0, .02, .74, .70, col); E(0, .10, .54, .60, (242, 208, 188), dark); [E(x, -.52, .24, .20, col, (214, 204, 188)) for x in (-.26, 0, .26)]
    elif kind == "말": E(0, -.18, .52, .62, col, dark); E(0, .42, .40, .42, (188, 132, 92), dark); P([(-.16, -.86), (.18, -.84), (.12, -.30), (-.10, -.24)], (58, 36, 28))
    elif kind == "뱀": E(0, 0, .60, .66, col, dark); L([(0, .48), (0, .86)], (208, 50, 50), .06); L([(-.10, .98), (0, .84), (.10, .98)], (208, 50, 50), .05)
    else: E(0, 0, .78, .74, col, dark)
    if kind == "호랑이":
        for y in (-.60, -.44): L([(-.18, y), (.18, y)], (60, 40, 32), .08)
        L([(0, -.66), (0, -.34)], (60, 40, 32), .08); [L([(s * .74, y), (s * .46, y + .03)], (60, 40, 32), .07) for s in (-1, 1) for y in (0, .18)]; E(0, .34, .34, .26, (252, 240, 226))
    if kind == "원숭이": E(0, .14, .56, .52, (244, 206, 172))
    if kind == "소": E(0, .40, .48, .28, (244, 206, 186), dark); [E(x, .40, .07, .08, INK) for x in (-.2, .2)]
    if kind == "돼지": E(0, .24, .32, .22, (236, 142, 152), dark); [E(x, .24, .06, .09, (150, 70, 84)) for x in (-.11, .11)]
    if kind == "용": E(0, .36, .46, .26, (126, 196, 140), dark); [E(x, .28, .06, .05, INK) for x in (-.16, .16)]
    if kind == "닭": P([(-.18, .10), (.18, .10), (0, .42)], (244, 170, 40)); E(0, .56, .13, .18, (212, 44, 38))
    ey = {"말": -.16, "양": .0, "닭": -.12}.get(kind, -.10); ex = {"양": .22, "말": .30, "원숭이": .24}.get(kind, .30)
    for s in (-1, 1): E(s * ex, ey, .095, .115, INK); E(s * ex + .03, ey - .04, .032, .036, (255, 255, 255)); E(s * (ex + .20), ey + .28, .10, .07, (244, 150, 140)) if kind not in ("소", "용", "뱀", "말") else None
    if kind in ("쥐", "토끼", "호랑이", "개"): E(0, .22, .09, .07, (92, 52, 56)); L([(-.12, .40), (0, .32), (.12, .40)], INK, .035)
    if kind == "양": E(0, .26, .07, .05, (190, 110, 110)); L([(-.09, .42), (0, .35), (.09, .42)], INK, .03)
    if kind == "말": [E(x, .46, .05, .07, INK) for x in (-.15, .15)]; L([(-.14, .66), (.14, .66)], INK, .03)
    if kind == "원숭이": L([(-.18, .34), (0, .42), (.18, .34)], INK, .04)


def zodiac():
    """열두 띠 그림: 쥐부터 시계 방향으로 돈다."""
    n = 1024; c = lerp(rgb(240, 226, 196), rgb(252, 244, 222), noise(n, n, 5, 5)[..., None]); im = img(c); d = ImageDraw.Draw(im); m = n / 2; d.rectangle([14, 14, n - 14, n - 14], outline=(156, 48, 44), width=9); d.ellipse([m - 186, m - 186, m + 186, m + 186], outline=(156, 48, 44), width=5)
    for i, k in enumerate("쥐 소 호랑이 토끼 용 뱀 말 양 원숭이 닭 개 돼지".split()):
        a = np.radians(i * 30); x, y = m + np.sin(a) * 396, m - np.cos(a) * 396; animal(d, x, y - 6, 58, k); d.text((m + np.sin(a) * 268, m - np.cos(a) * 262), k, font=hand(38), fill=(120, 40, 40), anchor="mm")
        b = np.radians(i * 30 + 15); q = lambda rr, t: (m + np.sin(b + t) * rr, m - np.cos(b + t) * rr); d.polygon([q(400, .05), q(388, -.035), q(412, -.035)], fill=(156, 48, 44))
    d.text((m, m - 58), "열두 띠", font=hand(76), fill=(120, 40, 40), anchor="mm"); d.text((m, m + 28), "해마다 한 동물씩", font=hand(38), fill=INK, anchor="mm"); d.text((m, m + 82), "화살표를 따라 돌아요", font=hand(34), fill=INK, anchor="mm"); save("zodiac_diff.jpg", np.asarray(im, float) / 255, 94)
    s = 384; im = Image.new("RGB", (s * 4, s), (250, 244, 228)); d = ImageDraw.Draw(im)                                                              # 인형 받침의 이름표
    for i, (k, col) in enumerate((("말", (176, 92, 48)), ("양", (92, 140, 176)), ("원숭이", (150, 104, 60)), ("닭", (200, 60, 52)))): d.rectangle([i * s + 10, 10, i * s + s - 10, s - 10], outline=col, width=12); animal(d, i * s + s / 2, 170, 104, k); d.text((i * s + s / 2, 320), k, font=hand(74), fill=col, anchor="mm")
    im.save(OUT / "dolltag_diff.jpg", quality=93)


def shape(d, cx, cy, r, kind, col, back):
    E = lambda x, y, a, b, c=col: d.ellipse([cx + (x - a) * r, cy + (y - b) * r, cx + (x + a) * r, cy + (y + b) * r], fill=c)
    if kind == "눈꽃":
        for k in range(6):
            a = np.radians(60 * k + 30); p = lambda q, t=0: (cx + np.sin(a) * q * r + np.cos(a) * t * r, cy - np.cos(a) * q * r + np.sin(a) * t * r); w = int(r * .13); d.line([(cx, cy), p(.95)], fill=col, width=w); d.line([p(.80, .24), p(.54), p(.80, -.24)], fill=col, width=w, joint="curve")
    if kind == "달": E(-.05, 0, .82, .82); E(.32, -.14, .70, .70, back)
    if kind == "별": d.polygon([(cx + np.sin(np.pi * i / 5) * r * (.98 if i % 2 == 0 else .42), cy - np.cos(np.pi * i / 5) * r * (.98 if i % 2 == 0 else .42)) for i in range(10)], fill=col)
    if kind == "구름": [E(x, y, a, a) for x, y, a in ((-.46, .16, .38), (.46, .18, .36), (0, -.12, .52), (-.1, .24, .34), (.2, .24, .34))]
    if kind == "꽃": [E(np.cos(a) * .55, np.sin(a) * .55, .40, .40) for a in np.arange(5) * np.pi * .4 - np.pi / 2]; E(0, 0, .28, .28, back); E(0, 0, .18, .18)
    if kind == "나비":
        for s in (-1, 1): E(s * .50, -.30, .44, .46); E(s * .40, .42, .32, .36); E(s * .50, -.30, .18, .20, back); d.line([(cx, cy - .4 * r), (cx + s * .30 * r, cy - .95 * r)], fill=col, width=int(r * .07))
        E(0, .02, .10, .60)
    if kind == "하트": E(-.42, -.26, .47, .47); E(.42, -.26, .47, .47); d.polygon([(cx - .84 * r, cy - .02 * r), (cx + .84 * r, cy - .02 * r), (cx, cy + .95 * r)], fill=col)
    if kind == "해": E(0, 0, .52, .52); [d.polygon([(cx + np.cos(a - .15) * r * .62, cy + np.sin(a - .15) * r * .62), (cx + np.cos(a) * r, cy + np.sin(a) * r), (cx + np.cos(a + .15) * r * .62, cy + np.sin(a + .15) * r * .62)], fill=col) for a in np.arange(10) * np.pi / 5]
    if kind == "등불": E(0, .0, .56, .52); d.rectangle([cx - .30 * r, cy - .66 * r, cx + .30 * r, cy - .48 * r], fill=(90, 50, 40)); d.rectangle([cx - .30 * r, cy + .46 * r, cx + .30 * r, cy + .60 * r], fill=(90, 50, 40)); d.rectangle([cx - .50 * r, cy - .02 * r, cx + .50 * r, cy + .46 * r], fill=(52, 84, 168)); d.line([(cx, cy + .6 * r), (cx, cy + .98 * r)], fill=(200, 50, 50), width=int(r * .12)); d.line([(cx, cy - .95 * r), (cx, cy - .6 * r)], fill=(90, 50, 40), width=int(r * .06))
    if kind == "눈사람": E(0, .36, .58, .56); E(0, -.40, .42, .40); E(-.15, -.48, .055, .06, INK); E(.15, -.48, .055, .06, INK); d.polygon([(cx - .02 * r, cy - .40 * r), (cx + .34 * r, cy - .32 * r), (cx - .02 * r, cy - .28 * r)], fill=(238, 130, 40)); d.rectangle([cx - .42 * r, cy - .10 * r, cx + .42 * r, cy + .06 * r], fill=(206, 52, 52))
    if kind == "장독": E(0, .14, .66, .62); d.rectangle([cx - .40 * r, cy - .60 * r, cx + .40 * r, cy - .36 * r], fill=col); d.rounded_rectangle([cx - .52 * r, cy - .78 * r, cx + .52 * r, cy - .56 * r], int(.1 * r), fill=tuple(int(v * .7) for v in col)); d.arc([cx - .5 * r, cy - .2 * r, cx + .5 * r, cy + .4 * r], 20, 160, fill=tuple(int(v * .7) for v in col), width=int(r * .06))


def signs():
    s = 256; black = (0, 0, 0)
    im = Image.new("RGB", (s * 4, s * 2), black); d = ImageDraw.Draw(im)                                                                              # 빛으로 띄우는 문양: 위 종, 아래 폭죽
    for i, k in enumerate(("눈꽃", "달", "별", "구름")): shape(d, i * s + 128, 128, 96, k, (255, 255, 255), black)
    for i, k in enumerate(("꽃", "나비", "하트", "해")): shape(d, i * s + 128, 384, 96, k, (255, 255, 255), black)
    a = np.asarray(im, float) / 255; save("emblem_diff.jpg", np.clip(a + .35 * np.dstack([gaussian_filter(a[..., i], 9) for i in range(3)]), 0, 1), 94)
    r = 384; back = (250, 242, 222); im = Image.new("RGB", (r * 4, r * 2), back); d = ImageDraw.Draw(im)                                              # 종과 폭죽에 붙은 그림
    cols = [("눈꽃", (80, 150, 206)), ("달", (226, 160, 40)), ("별", (206, 74, 62)), ("구름", (110, 128, 168)), ("꽃", (222, 82, 130)), ("나비", (76, 108, 200)), ("하트", (212, 44, 52)), ("해", (240, 132, 28))]
    for i, (k, col) in enumerate(cols): x, y = i % 4 * r, i // 4 * r; d.rectangle([x + 12, y + 12, x + r - 12, y + r - 12], outline=col, width=11); shape(d, x + r / 2, y + 158, 112, k, col, back); d.text((x + r / 2, y + 322), k, font=hand(68), fill=col, anchor="mm")
    im.save(OUT / "badges_diff.jpg", quality=93)
    im = Image.new("RGB", (r * 3, r), (250, 242, 222)); d = ImageDraw.Draw(im)                                                                        # 대문 자물쇠의 세 그림
    for i, (k, col) in enumerate((("등불", (208, 48, 48)), ("눈사람", (176, 200, 224)), ("장독", (134, 78, 46)))): shape(d, i * r + r / 2, 164, 128, k, col, back); d.text((i * r + r / 2, 334), k, font=hand(64), fill=INK, anchor="mm"); d.rectangle([i * r + 8, 8, i * r + r - 8, r - 8], outline=(150, 60, 46), width=8)
    im.save(OUT / "gatesign_diff.jpg", quality=93)
    # 단서 네 장: 떡국, 대문, 폭죽 + 까치 악보 자리
    w, h = 1024, 768; sheet = Image.new("RGB", (w * 2, h * 2))
    def page(i, title, lines, extra=None, size=62):
        t = noise(h, w, 5, 5)[..., None]; im = img(lerp(rgb(238, 222, 188), rgb(252, 244, 220), t)); d = ImageDraw.Draw(im); d.rectangle([20, 20, w - 20, h - 20], outline=(156, 48, 44), width=8); d.text((w / 2, 104), title, font=hand(84), fill=(156, 48, 44), anchor="mm"); d.line([120, 168, w - 120, 168], fill=(156, 48, 44), width=4)
        for k, q in enumerate(lines): d.text((w / 2, 250 + k * 100), q, font=hand(size), fill=INK, anchor="mm")
        if extra: extra(d)
        sheet.paste(im, (i % 2 * w, i // 2 * h))
    page(0, "할머니의 떡국", ["달걀은 두 개.", "만두는 달걀보다 하나 더.", "떡은 만두의 두 배!", "모두 합쳐 열한 개."])
    page(1, "대문 여는 법", ["마당을 천천히 둘러보고", "등불, 눈사람, 장독을", "하나하나 세어 보렴."], lambda d: [shape(d, 300 + i * 212, 630, 78, k, c, (246, 234, 206)) for i, (k, c) in enumerate((("등불", (208, 48, 48)), ("눈사람", (170, 196, 222)), ("장독", (134, 78, 46))))])
    page(2, "불꽃놀이 순서", ["꽃이 피면 바로 다음에 나비가 온다.", "하트는 나비보다 나중에.", "맨 마지막은 새해를 여는 해님!"], lambda d: [shape(d, 230 + i * 188, 624, 76, k, c, (246, 234, 206)) for i, (k, c) in enumerate((("해", (240, 132, 28)), ("나비", (76, 108, 200)), ("꽃", (222, 82, 130)), ("하트", (212, 44, 52))))], 54)
    page(3, "새해 복 많이 받으세요", ["새해에는", "웃을 일만", "가득하기를!"])
    sheet.save(OUT / "clues_diff.jpg", quality=93)
    w, h = 768, 512; im = Image.new("RGB", (w, h), (252, 248, 232)); d = ImageDraw.Draw(im)                                                            # 쉬움용 떡국 그림: 달걀 2, 만두 3, 떡 6
    for r0, (name, n, col) in enumerate((("달걀", 2, (246, 196, 60)), ("만두", 3, (238, 216, 184)), ("떡", 6, (250, 250, 246)))):
        y = 96 + r0 * 158; d.text((120, y), name, font=hand(66), fill=INK, anchor="mm")
        for k in range(n):
            x = 260 + k * 84; b = [x - 32, y - 28, x + 32, y + 30]
            if r0 == 1: d.pieslice([x - 36, y - 34, x + 36, y + 44], 180, 360, fill=col, outline=(120, 90, 60), width=4); [d.line([(x + q, y - 24), (x + q, y - 8)], fill=(120, 90, 60), width=3) for q in (-16, 0, 16)]
            else: d.ellipse(b, fill=col, outline=(120, 100, 80), width=4)
    im.save(OUT / "ratio_diff.jpg", quality=93)


def faces():
    """벽시계 문자판, 숫자 바퀴, 연, 윷판."""
    n = 1024; c = lerp(rgb(238, 224, 192), rgb(252, 244, 222), noise(n, n, 4, 5)[..., None]); im = img(c); d = ImageDraw.Draw(im); m = n / 2; d.ellipse([20, 20, n - 20, n - 20], outline=(150, 48, 44), width=16)
    for i in range(60): a = np.radians(i * 6); q = .84 if i % 5 else .79; d.line([(m + np.sin(a) * m * q, m - np.cos(a) * m * q), (m + np.sin(a) * m * .90, m - np.cos(a) * m * .90)], fill=INK, width=14 if i % 5 == 0 else 5)
    for i in range(1, 13): a = np.radians(i * 30); d.text((m + np.sin(a) * m * .64, m - np.cos(a) * m * .64), str(i), font=hand(118), fill=(190, 44, 40) if i == 12 else INK, anchor="mm")
    save("wallclock_diff.jpg", np.asarray(im, float) / 255, 92)
    im = Image.new("RGB", (128, 1280), (242, 228, 196)); d = ImageDraw.Draw(im)
    for i in range(10): d.text((64, 1280 - (i * 128 + 64)), str(i), font=hand(104), fill=(150, 36, 34), anchor="mm"); d.line([0, i * 128, 128, i * 128], fill=(178, 150, 110), width=3)
    im.save(OUT / "digits_diff.jpg", quality=94)
    n = 768; im = Image.new("RGB", (n, n), (250, 246, 234)); d = ImageDraw.Draw(im); d.rectangle([0, 0, n, 190], fill=(206, 50, 52)); d.rectangle([0, n - 190, n, n], fill=(48, 86, 160)); d.ellipse([n / 2 - 120, n / 2 - 120, n / 2 + 120, n / 2 + 120], fill=(30, 40, 60)); d.ellipse([n / 2 - 88, n / 2 - 88, n / 2 + 88, n / 2 + 88], fill=(250, 246, 234)); d.text((n / 2, 96), "새해 소원", font=hand(110), fill=(250, 246, 234), anchor="mm"); d.text((n / 2, n - 98), "하늘 높이", font=hand(110), fill=(250, 246, 234), anchor="mm")
    save("kite_diff.jpg", np.asarray(im, float) / 255 * (.94 + .06 * noise(n, n, 40, 3)[..., None]), 92)
    n = 1024; im = img(lerp(rgb(224, 204, 160), rgb(242, 226, 188), noise(n, n, 6, 5)[..., None])); d = ImageDraw.Draw(im); red = (160, 48, 44); a, b = 130, n - 130; d.line([a, a, b, a, b, b, a, b, a, a], fill=red, width=7); d.line([a, a, b, b], fill=red, width=6); d.line([b, a, a, b], fill=red, width=6)
    pts = {(a + (b - a) * i / 5, y) for i in range(6) for y in (a, b)} | {(x, a + (b - a) * i / 5) for i in range(6) for x in (a, b)} | {(a + (b - a) * i / 6, a + (b - a) * j / 6) for i in range(7) for j in (i, 6 - i)}
    for x, y in pts: r = 44 if (x in (a, b) and y in (a, b)) or abs(x - n / 2) + abs(y - n / 2) < 4 else 28; d.ellipse([x - r, y - r, x + r, y + r], fill=(250, 240, 214), outline=red, width=7)
    save("yutboard_diff.jpg", np.asarray(im, float) / 255, 92)


def read_hdr(path):
    raw = path.read_bytes(); at = raw.index(b"\n\n") + 2; end = raw.index(b"\n", at); h, w = (int(x) for x in raw[at:end].split()[1::2]); p = end + 1; rows = np.zeros((h, w, 4), np.uint8)
    for y in range(h):                                                  # Radiance RLE
        if raw[p:p + 2] != b"\x02\x02": raise ValueError("RLE가 아닌 .hdr")
        p += 4
        for ch in range(4):
            x = 0
            while x < w:
                k = raw[p]
                if k > 128: rows[y, x:x + k - 128, ch] = raw[p + 1]; x += k - 128; p += 2
                else: rows[y, x:x + k, ch] = np.frombuffer(raw, np.uint8, k, p + 1); x += k; p += k + 1
    return rows[..., :3] * np.exp2(rows[..., 3:].astype(float) - 136)


def sky():
    """별이 뜬 겨울밤. 지평선에는 눈 덮인 산과 불 켜진 마을을 그린다. 북쪽(+Z)은 그림의 가운데다."""
    c = read_hdr(SRC / "hdris/rogland_clear_night/rogland_clear_night.hdr"); h0, w0 = c.shape[:2]; h, w = 1024, 2048; c = np.stack([zoom(c[..., i], (h / h0, w / w0), order=1) for i in range(3)], 2)
    q = c[:h // 2 - 60].mean(2); c = c / np.percentile(q, 60) * .055; c = c / (1 + c); el = 90 - (np.arange(h) + .5) / h * 180; t = np.clip(el / 60, 0, 1)[:, None, None]
    air = lerp(rgb(66, 88, 146), rgb(12, 20, 54), t ** .6) ** 2.2; c = np.clip(c * 1.1 + air, 0, 1) ** (1 / 2.2); x, y = np.mgrid[0:w, 0:h].transpose(0, 2, 1); az = (x + .5) / w * 360 - 180; e2 = el[:, None]
    rng = np.random.default_rng(12); star = np.zeros((h, w)); sy, sx = rng.integers(0, h // 2 - 30, 1500), rng.integers(0, w, 1500); star[sy, sx] = rng.uniform(.2, 1, 1500) ** 3 * 5; c = c + gaussian_filter(star, .8)[..., None] * rgb(226, 234, 255)
    mx, my = 38., 34.; r = np.hypot((az - mx) * np.cos(np.radians(my)), e2 - my); c = c + (np.exp(-(r / 7) ** 1.2) * .30)[..., None] * rgb(200, 216, 255); disc = np.clip((2.3 - r) / .18, 0, 1)[..., None]; c = lerp(c, rgb(255, 250, 232) * (1 - .16 * noise(h, w, 90, 3)[..., None]), disc)
    def ridge(rows, cells, octaves):
        """산줄기처럼 뾰족한 잡음."""
        out, amp = 0., 1.
        for o in range(octaves): out = out + amp * (1 - np.abs(2 * noise(rows, w, cells * 2 ** o, 1) - 1)) ** 1.6; amp *= .5
        return out / 2
    for low, amp, cells, dark, lit in ((5.0, 10, 8, (44, 60, 104), (118, 142, 196)), (1.8, 7, 16, (30, 43, 80), (112, 138, 190)), (-1.6, 4, 32, (22, 32, 58), (92, 116, 164))):          # 먼 산에서 가까운 언덕으로
        top = low + amp * ridge(16, cells, 5)[8]; k = np.clip((top[None] - e2) / .16, 0, 1)[..., None]; g = gaussian_filter(ridge(h, cells * 4, 3), 1.2); side = np.clip(.42 + (np.roll(g, -4, 1) - g) * 5.5, 0, 1); deep = np.clip((top[None] - e2) / (amp * 1.1), 0, 1); snow = np.clip(side * (1.1 - .55 * deep), 0, 1)[..., None]
        c = lerp(c, lerp(lerp(rgb(*dark), rgb(*lit), snow), rgb(58, 78, 130), .30 * deep[..., None]), k)
    im = img(c); d = ImageDraw.Draw(im); glow = Image.new("RGB", (w, h)); g = ImageDraw.Draw(glow)
    for _ in range(260):                                                # 언덕 아래 마을의 불빛
        x0 = rng.normal(w / 2, 330) % w; y0 = h / 2 + rng.uniform(5, 44); s = rng.uniform(1.8, 3.4) * (1 + (y0 - h / 2) / 60); d.rectangle([x0, y0, x0 + s * 2.4, y0 + s * 1.1], fill=(34, 36, 56)); d.polygon([(x0 - 2, y0), (x0 + s * 2.4 + 2, y0), (x0 + s * 1.9, y0 - s * .8), (x0 + s * .5, y0 - s * .8)], fill=(132, 150, 190))
        for i in range(2): b = [x0 + s * (.35 + i * 1.1), y0 + s * .35, x0 + s * (.35 + i * 1.1) + s * .45, y0 + s * .8]; d.rectangle(b, fill=(255, 196, 104)); g.rectangle(b, fill=(255, 160, 60))
    c = np.asarray(im.filter(ImageFilter.GaussianBlur(.5)), float) / 255 + sum(np.asarray(glow.filter(ImageFilter.GaussianBlur(s)), float) / 255 * k for s, k in ((3, .5), (12, .5))); save("sky_diff.jpg", np.roll(np.clip(c, 0, 1), -w // 4, 1), 94)      # Unity 파노라마는 +Z가 왼쪽 4분의 1 자리다.


if __name__ == "__main__":
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(7) as pool:
        for job in [pool.submit(f, *a) for f, *a in ((surfaces,), (cloth,), (zodiac,), (signs,), (faces,), (sky,), (base.models, "NEWYEAR", {"chinese_cabinet"}))]: job.result()
    print(sum(p.stat().st_size for p in OUT.iterdir()) // 2 ** 20, "MB", len(list(OUT.glob("*.*g"))), "개")
