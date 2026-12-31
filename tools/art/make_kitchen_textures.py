#!/usr/bin/env python3
"""맵 2의 재질 그림을 만든다.

  python tools/art/make_kitchen_textures.py <Poly Haven 소재 폴더> [출력 폴더]      (numpy, scipy, pillow, opencv 없이 .hdr을 읽는다)

소재 폴더의 구성은 make_textures.py와 같고, hdris/kloofendal_48d_partly_cloudy_puresky가 더 필요하다.
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve()
if len(sys.argv) < 3: sys.argv.append(str(HERE.parents[2] / "unity/Assets/_Project/Maps/Kitchen/Textures"))
sys.path.insert(0, str(HERE.parent))
import make_textures as base
from make_textures import *

SUN = np.array([.75, .55, -.35])                                        # 해가 있는 쪽. KitchenArt의 햇빛 방향과 반대다.
hand = lambda n: ImageFont.truetype(FONT, n)
img = lambda a: Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))


def surfaces():
    """색 그림은 크기와 색만 맞추고, ARM은 URP 마스크로 바꾼다."""
    grade = {"floor_tiles_06": (2048, .75, 1.32), "long_white_tiles": (1024, .45, 1.32), "oak_wood_planks": (2048, .72, 1.30), "terracotta_floor_tiles": (1024, .80, 1.75), "farm_soil": (1024, .9, .9), "rough_linen": (512, .75, .95)}
    for n, (size, keep, gain) in grade.items():
        d = SRC / "textures" / n; s = (size, size); c = load(d / f"{n}_diff.jpg", s); save(f"{n}_diff.jpg", lerp(c.mean(2, keepdims=True), c, keep) * gain, 90)
        save(f"{n}_nor.jpg", load(d / f"{n}_nor.jpg", s), 90); a = load(d / f"{n}_arm.jpg", (size // 2,) * 2); mask(f"{n}_mask.png", a[..., 2], a[..., 0], 1 - a[..., 1])
    d = SRC / "textures/white_plaster_02"; save("plaster_nor.jpg", load(d / "white_plaster_02_nor.jpg", (1024, 1024)), 90)
    c = load(d / "white_plaster_02_diff.jpg", (1024, 1024)).mean(2); c = c - gaussian_filter(c, 60, mode="wrap") + .5; save("plaster_diff.jpg", (.90 + (c - .5) * .5)[..., None] * rgb(255, 246, 228))
    # 크게 늘린 재질을 가까이서 볼 때 덧입히는 잔무늬
    n = 512; g = .6 * noise(n, n, 40, 3) + .4 * noise(n, n, 9, 3); save("detail_diff.jpg", (.735 + (g - g.mean()) * .10)[..., None] * np.ones(3), 92); save("detail_nor.jpg", normal(g, 1.4), 92)    # URP는 선형 0.5를 기준으로 두 배 하므로 평균이 sRGB 0.735여야 밝기가 그대로다.


def sky():
    """받은 낮하늘을 해의 방향에 맞춰 돌리고, 지평선 아래에 멀리 보이는 나무와 지붕을 그린다."""
    path = SRC / "hdris/kloofendal_48d_partly_cloudy_puresky/kloofendal_48d_partly_cloudy_puresky.hdr"; raw = path.read_bytes(); at = raw.index(b"\n\n") + 2; end = raw.index(b"\n", at); h, w = (int(x) for x in raw[at:end].split()[1::2]); p = end + 1; rows = np.zeros((h, w, 4), np.uint8)
    for y in range(h):                                                  # Radiance RLE
        if raw[p:p + 2] != b"\x02\x02": raise ValueError("RLE가 아닌 .hdr")
        p += 4
        for ch in range(4):
            x = 0
            while x < w:
                k = raw[p]
                if k > 128: rows[y, x:x + k - 128, ch] = raw[p + 1]; x += k - 128; p += 2
                else: rows[y, x:x + k, ch] = np.frombuffer(raw, np.uint8, k, p + 1); x += k; p += k + 1
    c = rows[..., :3] * np.exp2(rows[..., 3:].astype(float) - 136); lum = gaussian_filter(c.mean(2), 4); u = np.unravel_index(lum.argmax(), lum.shape)[1]
    want = int((np.pi - np.arctan2(SUN[2], SUN[0])) / (2 * np.pi) * w) % w; c = np.roll(c, want - u, 1)
    c = np.stack([zoom(c[..., i], (1024 / h, 2048 / w), order=1) for i in range(3)], 2); h, w = 1024, 2048
    c = c / np.percentile(c[:h // 2].mean(2), 55) * .52; c = (c * (1 + c / 9)) / (1 + c); c = np.clip(c, 0, 1) ** (1 / 2.2); c = lerp(c.mean(2, keepdims=True), c, 1.12)
    el = 90 - (np.arange(h) + .5) / h * 180; prof = lambda cells, seed: noise(16, w, cells, 4)[8]
    for low, amp, a, b in ((3.5, 5, (150, 170, 176), (170, 186, 188)), (1.5, 6, (92, 122, 84), (122, 150, 98)), (-1.5, 6, (58, 88, 46), (96, 126, 60))):   # 먼 산, 숲, 앞 나무
        top = low + amp * prof(9 if low > 3 else 34, 0); k = np.clip((top[None] - el[:, None]) / .35, 0, 1)[..., None]; leaf = noise(h, w, 170 if low < 3 else 20, 3)[..., None]; c = lerp(c, lerp(rgb(*a), rgb(*b), leaf), k)
    im = img(c); d = ImageDraw.Draw(im); rng = np.random.default_rng(3)
    for _ in range(26):                                                 # 나무 사이로 보이는 지붕
        x = rng.integers(0, w); y = int(h / 2 + rng.uniform(2, 14)); q = int(rng.uniform(14, 34)); wall = tuple(int(v) for v in rng.uniform(190, 232) * np.array([1, .97, .90])); roof = [(150, 84, 62), (120, 104, 98), (164, 110, 72)][rng.integers(3)]
        d.rectangle([x, y, x + q, y + 26], fill=wall); d.polygon([(x - 3, y), (x + q + 3, y), (x + q - 4, y - q * .35), (x + 4, y - q * .35)], fill=roof)
        for i in range(2): d.rectangle([x + 4 + i * q // 2, y + 5, x + 7 + i * q // 2, y + 11], fill=(96, 110, 122))
    save("sky_diff.jpg", np.asarray(im.filter(ImageFilter.GaussianBlur(1.1)), float) / 255, 93)


def grains():
    """설탕, 소금, 향신료 가루와 견과의 겉면."""
    n = 512; g = noise(n, n, 90, 2); c = np.clip(.84 + .32 * (g - .5), 0, 1); save("grain_diff.jpg", c[..., None] * np.ones(3), 90); save("grain_nor.jpg", normal(g, 3.), 90)
    big = noise(n, n, 14, 4); a = lerp(rgb(28, 34, 74), rgb(66, 78, 128), big[..., None]); dust = np.clip(noise(n, n, 5, 5) - .35, 0, 1)[..., None]; save("blueberry_diff.jpg", lerp(a, rgb(142, 156, 194), dust * .7), 92); save("blueberry_nor.jpg", normal(noise(n, n, 40, 3), .8), 90)
    y, x = np.mgrid[0:n, 0:n] / n; rib = np.abs(np.sin(2 * np.pi * (x * 13 + .22 * noise(n, n, 5, 3)))) ** .6; c = lerp(rgb(98, 52, 26), rgb(184, 116, 62), (.7 * rib + .3 * big)[..., None]); save("almond_diff.jpg", c, 92); save("almond_nor.jpg", normal(rib + .4 * big, 2.4), 90)
    f = np.abs(noise(n, n, 7, 4) - .5) * 2; ridge = np.clip(1 - f * 2.2, 0, 1); seam = np.exp(-((np.minimum(x, 1 - x)) / .02) ** 2) + np.exp(-((x - .5) / .02) ** 2); t = np.clip(.75 * (1 - ridge) + .5 * seam, 0, 1); save("walnut_diff.jpg", lerp(rgb(96, 62, 34), rgb(206, 164, 110), t[..., None]), 92); save("walnut_nor.jpg", normal(t * 2, 5.), 90)
    k = 8; s = (x * k + y * k * 1.6) % 1; ply = np.sin(np.pi * s) ** .7; fibre = noise(n, n, 60, 2); save("yarn_diff.jpg", lerp(rgb(150, 34, 40), rgb(236, 98, 88), (ply * .75 + fibre * .25)[..., None]), 92); save("yarn_nor.jpg", normal(ply + .25 * fibre, 6.), 90)
    v = y[::-1]; line = np.clip(np.abs(np.sin(np.pi * x * 11)) ** 8 * .3, 0, 1); save("petal_diff.jpg", np.where(v[..., None] < .22, rgb(150, 54, 16), lerp(rgb(255, 122, 20), rgb(255, 212, 60), np.clip((v - .22) / .78, 0, 1)[..., None])) * (1 - line[..., None] * .5), 92)
    vein = np.clip(np.exp(-((x - .5) / .012) ** 2) + .6 * np.exp(-((((v * 7 - np.abs(x - .5) * 6) % 1) - .5) / .06) ** 2), 0, 1); save("leaf_diff.jpg", lerp(lerp(rgb(54, 104, 34), rgb(104, 156, 58), noise(n, n, 6)[..., None]), rgb(170, 202, 112), vein[..., None] * .7), 92); save("leaf_nor.jpg", normal(-vein, 2.), 90)
    st = noise(n, n, 200, 2); c = np.tile(st.mean(0, keepdims=True), (n, 1)); save("brushed_nor.jpg", normal(lerp(c, st, .1), .7), 90)


NOTE = {                                                                # 이모가 아주 작은 글씨로 쓴 쪽지. 앞의 다섯 장은 모으는 쪽지다.
    0: ("첫째 쪽지", ["콩알 사탕은 성공이야!", "그런데 되돌리는 사탕을", "아직 안 만들었네. 하하."]), 1: ("둘째 쪽지", ["큰일이다. 연필이", "통나무만 하다.", "글씨가 작아도 이해해 줘."]),
    2: ("셋째 쪽지", ["먼지대장이 의자 밑에서", "길을 잃었어. 무섭게", "생겼지만 순한 친구야."]), 3: ("넷째 쪽지", ["또또는 내가 조종해.", "네가 잘 따라와 줘서", "얼마나 든든한지 몰라."]),
    4: ("다섯째 쪽지", ["골무 뒤는 아늑하다.", "사탕이 완성되면", "제일 먼저 뛰어나갈게!"]), 5: ("양념통 정리법", ["빨강은 노랑의 바로 왼쪽.", "초록은 양 끝이 아님.", "하양은 초록보다 오른쪽."]),
    6: ("되돌림 사탕", ["이슬은 별소금의 두 배.", "꿀은 그 둘을 합친 만큼.", "모두 열두 방울!"]), 7: ("저울 다리", ["한쪽엔 11g 호두.", "빈 접시 네 칸을 모두", "채우면 다리가 된다!"]),
}


def notes():
    w, h = 512, 512; sheet = Image.new("RGB", (w * 4, h * 2)); colours = [(252, 238, 150), (250, 206, 196), (200, 230, 214), (206, 220, 246), (246, 224, 190), (252, 238, 150), (240, 214, 240), (214, 236, 178)]
    for i, (title, lines) in NOTE.items():
        t = noise(h, w, 4, wrap=False)[..., None]; c = np.array(colours[i]) / 255; im = img(lerp(c, c * .90, t)); d = ImageDraw.Draw(im); ink = (44, 52, 92)
        d.text((w / 2, 74), title, font=hand(50), fill=(176, 54, 58), anchor="mm"); d.line([60, 112, w - 60, 112], fill=(176, 54, 58), width=3)
        for k, s in enumerate(lines): d.text((w / 2, 180 + k * 66), s, font=hand(39), fill=ink, anchor="mm")
        d.text((w - 44, h - 48), "이모가", font=hand(30), fill=ink, anchor="rm")
        if i == 6:                                                      # 쉬움의 방울 그림은 따로 놓인다.
            for k, col in enumerate(((236, 240, 250), (120, 190, 236), (240, 170, 40))): d.ellipse([60 + k * 44, h - 86, 90 + k * 44, h - 52], fill=col, outline=ink, width=3)
        sheet.paste(im, (i % 4 * w, i // 4 * h))
    sheet.save(OUT / "notes_diff.jpg", quality=93)
    # 쉬움용 비율 그림: 방울 2, 4, 6개
    w, h = 768, 512; im = Image.new("RGB", (w, h), (252, 250, 238)); d = ImageDraw.Draw(im)
    for r, (name, n, col) in enumerate((("별소금", 2, (206, 214, 236)), ("이슬", 4, (104, 182, 236)), ("꿀", 6, (242, 168, 36)))):
        y = 96 + r * 158; d.text((130, y), name, font=hand(62), fill=(52, 48, 60), anchor="mm")
        for k in range(n): x = 280 + k * 78; d.ellipse([x - 28, y - 14, x + 28, y + 42], fill=col, outline=(70, 70, 90), width=4); d.polygon([(x - 22, y), (x, y - 48), (x + 22, y)], fill=col)
    im.save(OUT / "ratio_diff.jpg", quality=93)
    # 로봇에게 주는 명령 카드: 앞으로, 왼쪽, 오른쪽
    w = 384; im = Image.new("RGB", (w * 3, w), (250, 248, 240)); d = ImageDraw.Draw(im)
    for i, (name, col) in enumerate((("앞으로", (52, 132, 82)), ("왼쪽", (46, 104, 188)), ("오른쪽", (210, 104, 40)))):
        x = i * w; d.rounded_rectangle([x + 12, 12, x + w - 12, w - 12], 40, outline=col, width=14); c = x + w / 2
        if i == 0: d.polygon([(c, 44), (c + 88, 156), (c + 34, 156), (c + 34, 262), (c - 34, 262), (c - 34, 156), (c - 88, 156)], fill=col)
        else:
            s = -1 if i == 1 else 1; d.line([(c - s * 50, 264), (c - s * 50, 140), (c + s * 30, 140)], fill=col, width=56, joint="curve"); d.polygon([(c + s * 24, 62), (c + s * 116, 140), (c + s * 24, 218)], fill=col)
        d.text((c, w - 66), name, font=hand(62), fill=col, anchor="mm")
    im.save(OUT / "cards_diff.jpg", quality=93)


def labels():
    """양념통 라벨: 색 이름, 재료 이름, 재료 그림을 함께 적어 색을 구별하지 못해도 알 수 있다."""
    w, h = 512, 512; sheet = Image.new("RGB", (w * 4, h))
    for i, (colour, name, col) in enumerate((("빨강", "고추", (196, 40, 32)), ("노랑", "강황", (226, 160, 22)), ("초록", "파슬리", (64, 128, 52)), ("하양", "소금", (120, 132, 150)))):
        im = Image.new("RGB", (w, h), (250, 244, 228)); d = ImageDraw.Draw(im); d.rectangle([0, 0, w, 116], fill=col); d.text((w / 2, 58), colour, font=hand(86), fill=(255, 255, 255) , anchor="mm"); d.rectangle([14, 130, w - 14, h - 14], outline=col, width=7); d.text((w / 2, h - 74), name, font=hand(82), fill=(50, 42, 40), anchor="mm"); cx, cy = w / 2, 264
        if i == 0: d.polygon([(cx - 110, cy - 40), (cx - 40, cy - 62), (cx + 60, cy - 30), (cx + 126, cy + 58), (cx + 20, cy + 40), (cx - 90, cy + 22)], fill=col); d.line([(cx - 104, cy - 8), (cx - 150, cy - 56)], fill=(70, 120, 50), width=18)
        if i == 1:
            for a in (-60, 0, 60): d.ellipse([cx + a - 58, cy - 34 - abs(a) * .3, cx + a + 58, cy + 40 - abs(a) * .3], fill=col, outline=(150, 96, 12), width=6)
            for a in (-70, -20, 30, 80): d.line([(cx + a, cy - 26), (cx + a + 6, cy + 22)], fill=(150, 96, 12), width=5)
        if i == 2:
            d.line([(cx, cy + 80), (cx, cy - 10)], fill=col, width=14)
            for dx, dy, r in ((-62, 0, 46), (62, 0, 46), (0, -44, 54), (-36, -34, 40), (36, -34, 40)): d.ellipse([cx + dx - r, cy + dy - r, cx + dx + r, cy + dy + r], fill=col)
        if i == 3:
            for a, b, r in ((-70, 18, 34), (0, -26, 44), (72, 22, 36), (-8, 48, 28)): d.rectangle([cx + a - r, cy + b - r, cx + a + r, cy + b + r], fill=(236, 240, 246), outline=col, width=7)
        sheet.paste(im, (i * w, 0))
    sheet.save(OUT / "labels_diff.jpg", quality=93)
    # 벽시계
    n = 1024; im = Image.new("RGB", (n, n), (250, 247, 238)); d = ImageDraw.Draw(im); c = n / 2
    for i in range(60):
        a = np.radians(i * 6); r = .86 if i % 5 else .80; d.line([(c + np.sin(a) * c * r, c - np.cos(a) * c * r), (c + np.sin(a) * c * .91, c - np.cos(a) * c * .91)], fill=(40, 60, 70), width=16 if i % 5 == 0 else 6)
    for i in range(1, 13): a = np.radians(i * 30); d.text((c + np.sin(a) * c * .66, c - np.cos(a) * c * .66), str(i), font=hand(118), fill=(196, 62, 48) if i == 6 else (40, 60, 70), anchor="mm")
    im.save(OUT / "wallclock_diff.jpg", quality=92)
    # 로봇청소기의 얼굴: 표시등 두 개와 입
    w, h = 512, 256; y, x = np.mgrid[0:h, 0:w]; g = np.zeros((h, w))
    for cx in (156, 356): g = np.maximum(g, np.clip((44 - np.hypot(x - cx, (y - 104) * .8)) / 4, 0, 1))
    r = np.hypot(x - 256, y - 120); g = np.maximum(g, np.clip((7 - np.abs(r - 84)) / 3, 0, 1) * (y > 168)); g = np.clip(g + .5 * gaussian_filter(g, 12), 0, 1); save("face_diff.jpg", g[..., None] * rgb(120, 236, 255) + (1 - g[..., None]) * rgb(8, 12, 18), 93)
    n = 256; y, x = np.mgrid[-1:1:n * 1j, -1:1:n * 1j]; save("mark_diff.jpg", (np.clip(1 - np.abs(np.maximum(np.abs(x), np.abs(y)) - .78) / .1, 0, 1) + .25 * (np.maximum(np.abs(x), np.abs(y)) < .78))[..., None] * np.ones(3), 92)


if __name__ == "__main__":
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(6) as pool:
        for job in [pool.submit(f, *a) for f, *a in ((surfaces,), (sky,), (grains,), (notes,), (labels,), (base.models, "KITCHEN", {"food_apple_01", "lemon", "planter_box_02", "potted_plant_04", "small_wooden_table_01", "wooden_cutting_board", "wooden_spoon", "tea_set_01", "flower_gazania"}))]: job.result()
    print(sum(p.stat().st_size for p in OUT.iterdir()) // 2 ** 20, "MB", len(list(OUT.glob("*.*g"))), "개")
