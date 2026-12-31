#!/usr/bin/env python3
"""앱 아이콘과 스토어 대표 그림을 만든다. 열쇠 구멍 너머로 두 맵이 반씩 보인다.
  make_icon.py <저장소 루트>"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageEnhance
ROOT = Path(sys.argv[1]); HOME = ROOT / 'unity/Assets/_Project/Shared/Home'; STORE = ROOT / 'docs/store'
STORE.mkdir(parents=True, exist_ok=True)
N = 1024

def cover(img, w, h, cx=0.5):
    s = max(w / img.width, h / img.height); img = img.resize((round(img.width * s), round(img.height * s)), Image.LANCZOS)
    x = round((img.width - w) * cx); y = (img.height - h) // 2
    return img.crop((x, y, x + w, y + h))

def keyhole(size, cx, cy, r):
    m = Image.new('L', (size[0] * 2, size[1] * 2)); d = ImageDraw.Draw(m); cx, cy, r = cx * 2, cy * 2, r * 2
    d.ellipse((cx - r, cy - r * 1.35, cx + r, cy + r * 0.65), fill=255)
    d.polygon([(cx - r * .42, cy + r * .2), (cx + r * .42, cy + r * .2), (cx + r * .8, cy + r * 1.75), (cx - r * .8, cy + r * 1.75)], fill=255)
    return m.resize(size, Image.LANCZOS)

def door(w, h):
    """어두운 나무 문. 가운데가 밝다."""
    import random; random.seed(4)
    base = Image.new('RGB', (w, h), (30, 34, 46)); d = ImageDraw.Draw(base)
    for i in range(0, w, w // 6 if w <= N else N // 6):
        d.rectangle((i, 0, i + 5, h), fill=(17, 19, 27))
    for _ in range(900):
        x, y = random.randrange(w), random.randrange(h); d.line((x, y, x, y + random.randrange(60, 300)), fill=random.choice([(36, 41, 55), (25, 28, 39)]), width=2)
    return base.filter(ImageFilter.GaussianBlur(1.2))

def scene(w, h, cx):
    a = ImageEnhance.Brightness(Image.open(HOME / 'mansion.jpg').convert('RGB')).enhance(1.35); b = ImageEnhance.Color(Image.open(HOME / 'kitchen.jpg').convert('RGB')).enhance(1.15)
    out = Image.new('RGB', (w, h)); out.paste(cover(a, w // 2, h, .5), (0, 0)); out.paste(cover(b, w - w // 2, h, .5), (w // 2, 0))
    return out

def front(size, cx, cy, r):
    out = Image.new('RGBA', size)
    m = keyhole(size, cx, cy, r); plate = keyhole(size, cx, cy, r * 1.0).filter(ImageFilter.MaxFilter(3))
    ring = m
    for _ in range(max(1, round(r / 26))): ring = ring.filter(ImageFilter.MaxFilter(9))
    glow = ring.filter(ImageFilter.GaussianBlur(r * .22)).point(lambda v: v * 0.55)
    out.paste((255, 176, 72, 255), (0, 0), glow)
    gold = Image.new('RGBA', size, (214, 158, 74, 255)); g = ImageDraw.Draw(gold)
    for y in range(size[1]):
        k = max(0.0, min(1.0, (y - cy + 1.6 * r) / (3.4 * r))); g.line((0, y, size[0], y), fill=(round(246 - 100 * k), round(200 - 100 * k), round(112 - 72 * k), 255))
    out.paste(gold, (0, 0), ring)
    w, h = round(r * 2.2), round(r * 3.3); s = scene(w, h, .5); layer = Image.new('RGBA', size); layer.paste(s, (round(cx - w / 2), round(cy - r * 1.42)))
    out.paste(layer, (0, 0), m)
    return out

back = door(N, N); back.save(HOME / 'icon_back.png')
f = front((N, N), N / 2, N * .475, N * .155); f.save(HOME / 'icon_front.png')     # 적응형 아이콘은 가운데 66%만 항상 보인다
big = Image.alpha_composite(door(N, N).convert('RGBA'), front((N, N), N / 2, N * .46, N * .25)).convert('RGB')
big.save(HOME / 'icon.png'); big.resize((512, 512), Image.LANCZOS).save(STORE / 'icon-512.png')
W, H = 1024, 500
fg = Image.alpha_composite(door(W, H).convert('RGBA'), front((W, H), 760, 225, 125)).convert('RGB'); d = ImageDraw.Draw(fg)
font = lambda n: ImageFont.truetype(str(ROOT / 'unity/Assets/_Project/Shared/Fonts/NotoSansKR-Medium.otf'), n)
d.text((70, 150), '방탈출', font=font(110), fill=(250, 226, 178)); d.text((74, 300), '으스스한 저택, 커다란 주방', font=font(36), fill=(225, 228, 236))
d.text((74, 372), 'juanstudio', font=font(26), fill=(214, 158, 74))
fg.save(STORE / 'feature-1024x500.png')

# 켜질 때 2초 보이는 제작자 로고
sp = Image.new('RGBA', (1400, 700)); sp.alpha_composite(front((1400, 700), 700, 235, 125)); d = ImageDraw.Draw(sp)
d.text((700, 590), 'juanstudio', font=font(110), fill=(250, 226, 178), anchor='mm'); sp.save(HOME / 'splash.png')
