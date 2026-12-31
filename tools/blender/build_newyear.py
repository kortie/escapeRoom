"""맵 3의 한옥, 눈 덮인 마당, 종각 언덕과 부품을 만든다. 실제 크기(미터)다.

  blender -b --factory-startup --python tools/blender/build_newyear.py -- <출력 폴더>

안방 x -4~4, z 0~7. 부엌 x 4.2~9.8, z 0~7. 마당 x -8.4~11.4, z 7.2~20. 언덕 x -8~12, z 20.2~34. 바닥은 모두 y=0이다.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
from kit import *

TILE.update({"hinoki_planks": 1.9, "beam": 1.2, "beam_red": 1.2, "clay_plaster": 2.2, "snow_03": 3.2, "plastered_stone_wall": 1.9, "grey_roof_tiles_02": 1.5, "white_plaster_rough_01": 2.0, "hanji": .9, "hanji_glow": .9, "wool_boucle": .30, "rough_linen": .4, "quilt": 1.5,
             "saekdong": .5, "bronze": .8, "onggi": .5, "bark": .6, "stone": 1.2, "scarf": .3, "silk_red": .3, "snow_soft": 1.2, "dancheong": (1.2, .30), "tile_edge": .6})
GRAIN_V.clear()
X90, Y90, Z90 = (Matrix.Rotation(math.pi / 2, 3, a) for a in "XYZ")
random.seed(27)
TOP = 2.9
rot = lambda deg, axis="Y": Matrix.Rotation(math.radians(-deg if axis == "Y" else deg), 3, axis)      # Unity의 요 방향


def grid(g, mat, x0, x1, z0, z1, n, m, h=lambda x, z: 0.):
    """높이가 다른 땅."""
    t = tile(mat)[0]; v = [(x0 + (x1 - x0) * i / n, h(x0 + (x1 - x0) * i / n, z0 + (z1 - z0) * j / m), z0 + (z1 - z0) * j / m) for j in range(m + 1) for i in range(n + 1)]; k = n + 1
    add(g, mat, v, [[j * k + i, (j + 1) * k + i, (j + 1) * k + i + 1, j * k + i + 1] for j in range(m) for i in range(n)], uv_of=lambda p, i: (p[0] / t, p[2] / t), smooth=True)


def lattice(w, s0, s1, y0, y1, glow_out=True, d=0., cols=9, bands=((.0, .16), (.42, .58), (.84, 1.)), leaf=False):
    """띠살 창호: 세로살은 촘촘하고 가로살은 위, 가운데, 아래에 모인다. w는 안쪽 벽의 좌표계다."""
    f = .055; bar = lambda a, b, c, e, t=.026: w.box("beam", a, b, c, e, d - t / 2, d + t / 2, 0)
    for a, b, c, e in ((s0, s0 + f, y0, y1), (s1 - f, s1, y0, y1), (s0, s1, y0, y0 + f), (s0, s1, y1 - f, y1)): w.box("beam", a, b, c, e, d - .024, d + .024, .005)
    w.quad("hanji", s0 + f, s1 - f, y0 + f, y1 - f, d + .002)
    Wall(w.g, w.axis, w.at, -w.inward, 0, 0).quad("hanji_glow" if glow_out else "hanji", s0 + f, s1 - f, y0 + f, y1 - f, -d + .002)
    for i in range(1, cols): x = s0 + (s1 - s0) * i / cols; bar(x - .006, x + .006, y0 + f, y1 - f)
    for lo, hi in bands:
        n = 4
        for k in range(n + 1):
            y = y0 + f + (y1 - y0 - 2 * f) * (lo + (hi - lo) * k / n)
            if y0 + f + .01 < y < y1 - f - .01: bar(s0 + f, s1 - f, y - .006, y + .006, .022)


def face(w, mat, top=TOP, posts=(), base=.16, rails=()):
    """한옥 벽 한 면: 회벽에 기둥과 인방을 두른다. 문과 창은 비운다."""
    holes = [(a, b, 0, t) for a, b, t in w.doors] + list(w.windows); cuts = sorted({w.a, w.b, *[x for h in holes for x in h[:2]]})
    for s0, s1 in zip(cuts, cuts[1:]):
        at = 0.
        for a, b, h0, h1 in sorted([h for h in holes if h[0] < s1 - .001 and h[1] > s0 + .001], key=lambda h: h[2]):
            if h0 > at: w.quad(mat, s0, s1, at, h0)
            at = max(at, h1)
        if at < top: w.quad(mat, s0, s1, at, top)
    edge = w.a
    for a, b in [(d[0], d[1]) for d in sorted(w.doors)] + [(w.b, w.b)]:
        if a - edge > .05: w.box("beam", edge, a, 0, base, -.02, .05, .008)
        edge = b
    w.box("beam", w.a, w.b, top - .22, top, -.02, .07, .012); [w.box("beam", w.a, w.b, y - .05, y + .05, -.02, .04, .008) for y in rails]
    for s in posts: w.box("beam", s - .09, s + .09, 0, top, -.02, .075, .014, 2)
    for a, b, h0, h1 in holes:
        for s0, s1 in ((a - .08, a + .01), (b - .01, b + .08)): w.box("beam", s0, s1, h0, h1 + .08, -.12, .06, .008)
        w.box("beam", a - .08, b + .08, h1 - .01, h1 + .09, -.12, .06, .008)
        if h0 > 0: w.box("beam", a - .10, b + .10, h0 - .09, h0 + .01, -.12, .08, .008)


def rafters(g, x0, x1, z0, z1, y, along="z", step=.42, r=.055):
    a, b = (x0, x1) if along == "z" else (z0, z1); n = round((b - a) / step)
    for i in range(1, n):
        s = a + (b - a) * i / n; tube(g, "beam", [(s, y, z0), (s, y, z1)] if along == "z" else [(x0, y, s), (x1, y, s)], r * random.uniform(.9, 1.1), 8)


def cushion(g, mat, c, w, h, d, yaw=0., puff=.5):
    n = 14; R = rot(yaw); verts, faces, uvs = [], [], []
    for side in (1, -1):
        k0 = len(verts)
        for j in range(n + 1):
            for i in range(n + 1):
                u, v = i / n * 2 - 1, j / n * 2 - 1; k = (1 - u ** 6) ** .5 * (1 - v ** 6) ** .5; verts.append(R @ Vector((u * w / 2, side * h / 2 * (k if puff else 1), v * d / 2)) + Vector(c))
        for j in range(n):
            for i in range(n):
                f = [k0 + j * (n + 1) + i, k0 + (j + 1) * (n + 1) + i, k0 + (j + 1) * (n + 1) + i + 1, k0 + j * (n + 1) + i + 1]; f = f if side > 0 else f[::-1]; faces.append(f); uvs.append([((q - k0) % (n + 1) / n * w / tile(mat)[0], (q - k0) // (n + 1) / n * d / tile(mat)[1]) for q in f])
    add(g, mat, verts, faces, uvs, smooth=True)


def fluff(g, mat, c, r, cells=60, amp=.13, seg=56, rings=34, R=None, seed=1, cut=None):
    """뭉게뭉게한 양털 덩어리."""
    rng = random.Random(seed); pts = []
    for i in range(cells): y = 1 - 2 * (i + .5) / cells; a = i * 2.39996 + rng.uniform(-.12, .12); q = math.sqrt(1 - y * y); pts.append(Vector((math.cos(a) * q, y, math.sin(a) * q)))
    size = math.sqrt(4 * math.pi / cells) * .62; r = r if isinstance(r, tuple) else (r,) * 3; R = R or Matrix.Identity(3); verts, faces, uvs = [], [], []
    for j in range(rings + 1):
        e = math.pi * (j / rings - .5)
        for i in range(seg + 1):
            a = 2 * math.pi * i / seg; p = Vector((math.sin(a) * math.cos(e), math.sin(e), -math.cos(a) * math.cos(e))); d = min((p - q).length for q in pts); k = 1 - amp + amp * math.sqrt(max(0, 1 - (d / size / 1.25) ** 2)); v = R @ Vector((p[0] * r[0] * k, p[1] * r[1] * k, p[2] * r[2] * k)) + Vector(c); verts.append(v if not cut else cut(v))
    n = seg + 1; T = tile(mat)[0]
    for j in range(rings):
        for i in range(seg): f = [j * n + i, (j + 1) * n + i, (j + 1) * n + i + 1, j * n + i + 1]; f = f if j else [i, n + i, n + i + 1]; f = f[:3] if j == rings - 1 else f; faces.append(f); uvs.append([((k % n) / seg * round(2 * math.pi * r[0] / T), (k // n) / rings * math.pi * r[1] / T) for k in f])
    add(g, mat, verts, faces, uvs, smooth=True)


def roof(g, x0, x1, z_eave, z_ridge, y_eave, y_ridge, snow=.55, n=10):
    """기와지붕 한 면. 처마 끝이 살짝 들리고 위쪽에는 눈이 쌓인다."""
    curve = lambda t: y_eave + (y_ridge - y_eave) * t ** 1.25; lift = lambda x: .22 * abs((x - (x0 + x1) / 2) / ((x1 - x0) / 2)) ** 5; m = 12; P = lambda i, j, up=0.: (x0 + (x1 - x0) * i / m, curve(j / n) + lift(x0 + (x1 - x0) * i / m) * (1 - j / n) + up, z_eave + (z_ridge - z_eave) * j / n); L = math.hypot(z_ridge - z_eave, y_ridge - y_eave)
    flip = z_ridge > z_eave; T = tile("grey_roof_tiles_02")[0]
    v = [P(i, j) for j in range(n + 1) for i in range(m + 1)]; F = [[j * (m + 1) + i, (j + 1) * (m + 1) + i, (j + 1) * (m + 1) + i + 1, j * (m + 1) + i + 1] for j in range(n) for i in range(m)]; F = F if flip else [f[::-1] for f in F]
    add(g, "grey_roof_tiles_02", v, F, [[(v[k][0] / T, (k // (m + 1)) / n * L / T) for k in f] for f in F], smooth=True)
    j0 = round(n * (1 - snow)); s = [P(i, j, .07 * min(1, (j - j0) * .8)) for j in range(j0, n + 1) for i in range(m + 1)]; q = n - j0; F = [[j * (m + 1) + i, (j + 1) * (m + 1) + i, (j + 1) * (m + 1) + i + 1, j * (m + 1) + i + 1] for j in range(q) for i in range(m)]; F = F if flip else [f[::-1] for f in F]; add(g, "snow_soft", s, F, uv_of=lambda p, i: (p[0] / 1.2, p[2] / 1.2), smooth=True)
    k = round((x1 - x0) / .30)
    for i in range(k + 1):                                              # 수키와 끝의 막새와 서까래
        x = x0 + (x1 - x0) * i / k; y = y_eave + lift(x); lathe(g, "tile_edge", (x, y + .035, z_eave - (.02 if flip else -.02)), [(0, 0), (.055, .0), (.06, .02), (.06, .10)], 8, rot(90, "X") if flip else rot(-90, "X"))
        if i % 2 == 0: e = (z_ridge - z_eave) * .34; tube(g, "beam", [(x, y - .11, z_eave + (.12 if flip else -.12)), (x, curve(.34) - .13, z_eave + e)], .05, 8)
    under = [P(i, j, -.05) for j in (0, 4) for i in range(m + 1)]; F = [[i, i + 1, m + 2 + i, m + 1 + i] for i in range(m)]; add(g, "white_plaster_rough_01", under, F if flip else [f[::-1] for f in F], uv_of=lambda p, i: (p[0] / 2, p[2] / 2))


def yard_wall(g, axis, at, a, b, top=1.75, skip=()):
    """기와를 얹은 돌담."""
    t = tile("plastered_stone_wall")[0]; edge = a
    for h0, h1 in list(skip) + [(b, b)]:
        s0, s1 = edge, h0; edge = h1
        if s1 - s0 < .05: continue
        n = max(1, round((s1 - s0) / 2.4))
        for i in range(n):
            p, q = s0 + (s1 - s0) * i / n, s0 + (s1 - s0) * (i + 1) / n
            for side in (-1, 1): Wall(g, axis, at + side * .19, side, p, q).quad("plastered_stone_wall", p, q, 0, top, 0)
        for e in (s0, s1):
            W = Wall(g, "z" if axis == "x" else "x", e, -1 if e == s0 else 1, 0, 0); W.quad("plastered_stone_wall", at - .19, at + .19, 0, top, 0)
        P = lambda s, y, d: (s, y, at + d) if axis == "x" else (at + d, y, s)
        for side in (-1, 1):
            v = [P(s0, top - .02, side * .40), P(s0, top + .26, 0), P(s1, top + .26, 0), P(s1, top - .02, side * .40)]; f = [0, 1, 2, 3] if (side < 0) == (axis == "x") else [3, 2, 1, 0]; T = 1.5; L = s1 - s0; add(g, "grey_roof_tiles_02", v, [f], [[[(0, 0), (0, .48 / T), (L / T, .48 / T), (L / T, 0)][k] for k in f]])
            v = [P(s0, top + .10, side * .24), P(s0, top + .33, 0), P(s1, top + .33, 0), P(s1, top + .10, side * .24)]; add(g, "snow_soft", v, [f], [[[(0, 0), (0, .3), (L, .3), (L, 0)][k] for k in f]])
            for i in range(round(L / .30) + 1): lathe(g, "tile_edge", P(s0 + i * .30, top + .01, side * .42), [(0, 0), (.045, 0), (.05, .08)], 6, (rot(90, "X") if side < 0 else rot(-90, "X")) if axis == "x" else Matrix.Rotation(side * math.pi / 2, 3, "Z"))
        v = [P(s0, top - .02, -.40), P(s0, top - .02, .40), P(s1, top - .02, .40), P(s1, top - .02, -.40)]; add(g, "tile_edge", v, [[3, 2, 1, 0] if axis == "x" else [0, 1, 2, 3]], uv_of=lambda p, i: (p[0], p[2]))


def drift(g, x, z, rx, rz, h, seed=0): ball(g, "snow_03", (x, -.02, z), (rx, h, rz), rot(seed * 37), 18, 8)


def onggi(g, x, z, h, y=0., snow=True):
    r = h * .40; lathe(g, "onggi", (x, y, z), [(r * .62, 0), (r * .70, h * .02), (r * .98, h * .38), (r, h * .55), (r * .86, h * .80), (r * .70, h * .90), (r * .76, h * .93), (r * .76, h * .96), (r * .70, h * .97)], 30, uvscale=3)
    lathe(g, "onggi", (x, y + h * .955, z), [(r * .80, 0), (r * .82, h * .03), (r * .70, h * .07), (r * .30, h * .09), (r * .16, h * .10), (r * .16, h * .13), (0, h * .14)], 28, uvscale=2)
    if snow: lathe(g, "snow_soft", (x, y + h * 1.00, z), [(r * .80, 0), (r * .80, h * .05), (r * .62, h * .12), (r * .30, h * .17), (0, h * .185)], 24, fold=lambda a, t: 1 + .04 * math.sin(3 * a + x * 5))


def snowman(g, x, z, h, yaw, hat, scarf):
    R = rot(yaw); P = lambda a, b, c: R @ Vector((a * h, b * h, c * h)) + Vector((x, 0, z))
    ball(g, "snow_03", P(0, .27, 0), (.31 * h, .29 * h, .31 * h), R, 28, 18); ball(g, "snow_03", P(0, .68, 0), (.21 * h, .20 * h, .21 * h), R, 24, 16)
    for s in (-1, 1): ball(g, "coal", P(s * .075, .73, -.185), .022 * h, None, 10, 8); tube(g, "bark", [P(s * .24, .40, 0), P(s * .42, .52, -.04), P(s * .56, .60, -.06)], [.016 * h, .012 * h, .006 * h], 7); tube(g, "bark", [P(s * .42, .52, -.04), P(s * .47, .62, -.03)], [.010 * h, .005 * h], 6)
    for i in range(5): a = math.radians(-44 + 22 * i); ball(g, "coal", P(math.sin(a) * .10, .655 - math.cos(a) * .045, -.195), .012 * h, None, 8, 6)
    for y in (.22, .33, .43): ball(g, "coal", P(0, y, -.305 + abs(y - .29) * .22), .020 * h, None, 10, 8)
    lathe(g, "carrot", P(0, .68, -.19), [(.030 * h, 0), (.026 * h, .06 * h), (.012 * h, .15 * h), (0, .19 * h)], 12, R @ rot(-90, "X"))
    n = 26; tube(g, scarf, [P(math.sin(i * 2 * math.pi / n) * .185, .515 + .01 * math.sin(i * 1.3), -math.cos(i * 2 * math.pi / n) * .185) for i in range(n + 1)], .042 * h, 9); box(g, scarf, P(.10, .38, -.275), (.075 * h, .24 * h, .025 * h), .008, 2, R @ rot(8, "Z"))
    if hat == "gat": lathe(g, "hat_black", P(0, .84, 0), [(.30 * h, 0), (.30 * h, .008 * h), (.13 * h, .018 * h), (.115 * h, .15 * h), (.09 * h, .16 * h), (0, .165 * h)], 30, R @ rot(6, "Z"))
    else: lathe(g, hat, P(0, .81, 0), [(.185 * h, 0), (.19 * h, .045 * h), (.17 * h, .05 * h), (.13 * h, .13 * h), (.05 * h, .19 * h), (0, .20 * h)], 24, R @ rot(-5, "Z")); ball(g, "wool_boucle", P(.02, 1.02, 0), .045 * h, None, 14, 10)


def cheongsa(g, x, y, z, s=1.):
    """청사초롱. y는 매단 고리의 높이다."""
    P = lambda dy: (x, y - dy * s, z); tube(g, "beam", [P(0), P(.12)], .008, 6)
    lathe(g, "lantern_red", P(.40), [(.135 * s, 0), (.155 * s, .10 * s), (.150 * s, .20 * s), (.105 * s, .27 * s)], 24); lathe(g, "lantern_blue", P(.60), [(.105 * s, 0), (.150 * s, .07 * s), (.155 * s, .13 * s), (.135 * s, .20 * s)], 24)
    for d in (.12, .61): lathe(g, "beam", P(d + .02), [(0, 0), (.11 * s, 0), (.115 * s, .02 * s), (.10 * s, .035 * s), (0, .035 * s)], 20)
    tube(g, "silk_red", [P(.63), P(.70)], .012, 6); lathe(g, "silk_red", P(.88), [(.028 * s, 0), (.024 * s, .12 * s), (.010 * s, .18 * s)], 10)


def pine(g, x, z, h, y=0., seed=0, cards=70):
    rng = random.Random(seed); tube(g, "bark", [(x, y, z), (x + .02 * h, y + h * .5, z), (x, y + h * .97, z)], [.035 * h, .022 * h, .006 * h], 8)
    for i in range(cards):
        t = (i + .5) / cards; Y = y + h * (.16 + .82 * t); L = h * .30 * (1 - t) ** .8 + .06 * h; a = i * 2.4 + rng.uniform(-.3, .3); w = L * .62; dr = -.30 * L; u = Vector((math.cos(a), 0, math.sin(a))); s = Vector((-u.z, 0, u.x)); c = Vector((x, Y, z))
        for up, mat in ((0., "tree_needle"), (.022 * h * .4, "tree_snow")):
            if mat == "tree_snow" and i % 3 == 2: continue
            k = 1 if mat == "tree_needle" else .80; o = Vector((0, up, 0)); v = [c - s * w * .5 * k + o, c + u * L * k - s * w * .5 * k + o + Vector((0, dr * k, 0)), c + u * L * k + s * w * .5 * k + o + Vector((0, dr * k, 0)), c + s * w * .5 * k + o]
            add(g, mat, v, [[3, 2, 1, 0]], [[(1, 0), (1, 1), (0, 1), (0, 0)]])


# ---- 안방 ----

def room():
    g = "Room"; floor(g, "hinoki_planks", -4, 4, 0, 7, cells=6); add(g, "white_plaster_rough_01", [(-4, TOP, 0), (-4, TOP, 7), (4, TOP, 7), (4, TOP, 0)], [[3, 2, 1, 0]], uv_of=lambda p, i: (p[0] / 2, p[2] / 2)); rafters(g, -4, 4, 0, 7, TOP - .04)
    for x in (-4 + .13, 0, 4 - .13): box(g, "beam", (x, TOP - .17, 3.5), (.20, .24, 7), .03, 2)
    box(g, "beam", (0, TOP - .24, 3.5), (8, .28, .24), .05, 3)
    s = Wall(g, "x", 0, 1, -4, 4, windows=[(-2.4, .4, .75, 2.05)]); face(s, "white_plaster_rough_01", posts=(-3.91, 1.3, 3.91)); w = Wall(g, "z", -4, 1, 0, 7); face(w, "white_plaster_rough_01", posts=(.09, 3.5, 6.91))
    n = Wall(g, "x", 7, -1, -4, 4, doors=[(.2, 2., 2.15)]); face(n, "white_plaster_rough_01", posts=(-3.91, -.8, 3.91)); e = Wall(g, "z", 4, -1, 0, 7, doors=[(3.2, 4.6, 2.15)]); face(e, "white_plaster_rough_01", posts=(.09, 6.91))
    for a in (-2.4, -1.):  lattice(s, a, a + 1.4, .75, 2.05, d=-.07)
    # 문지방과 문 위의 홈대
    box(g, "beam", (1.1, .015, 7.1), (2.0, .05, .30), .01); box(g, "beam", (4.1, .015, 3.9), (.30, .05, 1.6), .01); box(g, "beam", (1.1, 2.24, 6.86), (4.4, .07, .10), .01); box(g, "beam", (3.86, 2.24, 3.9), (.10, .07, 4.2), .01)
    # 병풍 여섯 폭
    for k in range(6):
        z0, z1 = 1.55 + k * .62, 1.55 + (k + 1) * .62; x0, x1 = (-3.72, -3.52) if k % 2 == 0 else (-3.52, -3.72); v = [(x0, .08, z0), (x0, 1.62, z0), (x1, 1.62, z1), (x1, .08, z1)]
        add(g, "screen", v, [[0, 1, 2, 3]], [[(k / 6, .02), (k / 6, .98), ((k + 1) / 6, .98), ((k + 1) / 6, .02)]]); q = math.degrees(math.atan2(x1 - x0, z1 - z0)); c = ((x0 + x1) / 2 - .018, .84, (z0 + z1) / 2); L = math.hypot(.62, .2)
        for dy, hh in ((-.79, .06), (.79, .06)): box(g, "beam", (c[0], c[1] + dy, c[2]), (.035, hh, L), .006, 1, rot(q))
        for dz in (-L / 2 + .015, L / 2 - .015): a = math.radians(q); box(g, "beam", (c[0] + math.sin(a) * dz, c[1], c[2] + math.cos(a) * dz), (.035, 1.62, .03), .005, 1, rot(q))
        box(g, "silk_red", (c[0] - .008, c[1], c[2]), (.012, 1.54, L - .04), .002, 1, rot(q))
    # 양의 이부자리: 요, 조각보 이불, 베개
    cushion(g, "rough_linen", (-2.55, .09, 3.4), 1.35, .20, 2.05); cushion(g, "saekdong", (-2.55, .28, 4.12), .72, .20, .34)
    # 문갑: 띠 인형을 올려 둔다. 윗면 y=0.62
    box(g, "beam", (-2.4, .60, 6.62), (2.35, .04, .46), .008, 2); box(g, "beam", (-2.4, .31, 6.64), (2.2, .54, .40), .008)
    for i in range(4): x = -3.225 + i * .55; box(g, "wood_light", (x, .31, 6.435), (.50, .42, .02), .012, 2); lathe(g, "brass", (x, .31, 6.425), [(0, 0), (.045, .0), (.045, .006), (.012, .008), (.012, .014), (0, .016)], 20, rot(-90, "X")); tube(g, "brass", [(x - .03, .30, 6.41), (x - .02, .265, 6.405), (x + .02, .265, 6.405), (x + .03, .30, 6.41)], .005, 6)
    for x in (-3.42, -1.38): box(g, "beam", (x, .04, 6.64), (.08, .08, .40), .008)
    box(g, "beam", (-2.4, 1.72, 6.955), (1.14, 1.14, .035), .012, 2); card(g, "zodiac", 1.04, 1.04, c=(-2.4, 1.72, 6.934))
    # 방석, 종이등
    for x, z, m, yaw in ((-.95, 2.9, "silk_blue", 8), (.85, 2.75, "silk_red", -12), (-.1, 4.55, "saekdong", 3)): cushion(g, m, (x, .055, z), .58, .11, .58, yaw)
    for x, z in ((-3.45, .75), (3.45, 6.35)):
        for a, b in ((-1, -1), (-1, 1), (1, -1), (1, 1)): box(g, "beam", (x + a * .15, .42, z + b * .15), (.022, .84, .022), 0)
        for y in (.10, .82): box(g, "beam", (x, y, z), (.34, .025, .34), .004)
        for y in (.34, .58): [box(g, "beam", (x + (a * .152 if b else 0), y, z + (0 if b else a * .152)), (.012, .012, .30) if b else (.30, .012, .012), 0) for a in (-1, 1) for b in (0, 1)]
        box(g, "paper_lamp", (x, .46, z), (.285, .69, .285), 0)
    # 옷걸이 횃대에 건 설빔
    tube(g, "beam", [(3.72, 1.86, 5.35), (3.72, 1.86, 6.15)], .016, 8)
    for z, m1, m2 in ((5.75, "silk_yellow", "silk_red"),):
        v, F, U = [], [], []; prof = ((1.86, .10), (1.80, .24), (1.62, .26), (1.40, .24), (1.36, .24), (1.0, .30), (.72, .36))
        for j, (y, hw) in enumerate(prof):
            for i in range(17): u = i / 8 - 1; v.append((3.70 - .035 - .018 * math.sin(u * 14 + j * .3) * (j > 3) - .03 * (1 - u * u), y, z + u * hw))
        for j in range(len(prof) - 1):
            for i in range(16): F.append([j * 17 + i, j * 17 + i + 1, (j + 1) * 17 + i + 1, (j + 1) * 17 + i])
        top = [f[::-1] for f in F[:48]]; low = [f[::-1] for f in F[48:]]
        for m, q in ((m1, top), (m2, low)): add(g, m, v, q, uv_of=lambda p, i: (p[2] / .3, p[1] / .3), smooth=True); add(g, m, v, [f[::-1] for f in q], uv_of=lambda p, i: (p[2] / .3, p[1] / .3), smooth=True)
        for s in (-1, 1): tube(g, "saekdong", [(3.665, 1.77, z + s * .20), (3.65, 1.62, z + s * .34), (3.65, 1.42, z + s * .44)], [.07, .075, .09], 12)
        tube(g, "silk_red", [(3.62, 1.72, z), (3.60, 1.50, z + .03), (3.60, 1.20, z + .05)], .014, 6)


# ---- 부엌 ----

def kitchen():
    g = "Kitchen"; floor(g, "clay_plaster", 4.2, 9.8, 0, 7, cells=4); add(g, "white_plaster_rough_01", [(4.2, TOP, 0), (4.2, TOP, 7), (9.8, TOP, 7), (9.8, TOP, 0)], [[3, 2, 1, 0]], uv_of=lambda p, i: (p[0] / 2, p[2] / 2)); rafters(g, 4.2, 9.8, 0, 7, TOP - .04)
    box(g, "beam", (7, TOP - .22, 3.5), (5.6, .24, .22), .05, 3)
    s = Wall(g, "x", 0, 1, 4.2, 9.8); face(s, "clay_plaster", posts=(4.29, 7, 9.71), rails=(1.2,)); w = Wall(g, "z", 4.2, 1, 0, 7, doors=[(3.2, 4.6, 2.15)]); face(w, "clay_plaster", posts=(.09, 6.91), rails=())
    n = Wall(g, "x", 7, -1, 4.2, 9.8, windows=[(6.1, 7.5, 1.05, 1.95)]); face(n, "clay_plaster", posts=(4.29, 9.71)); e = Wall(g, "z", 9.8, -1, 0, 7); face(e, "clay_plaster", posts=(.09, 6.91)); lattice(n, 6.1, 7.5, 1.05, 1.95, d=-.07)
    # 부뚜막과 솥. 윗면 y=0.74, 떡국 솥은 (9.18, 4.1)
    box(g, "clay_stove", (9.05, .36, 3.4), (1.5, .72, 3.6), .05, 3); box(g, "stone", (9.05, .73, 3.4), (1.54, .05, 3.64), .015, 2)
    for z in (2.2, 4.1):
        box(g, "coal", (8.292, .26, z), (.02, .36, .46), 0); box(g, "stone", (8.28, .47, z), (.09, .10, .66), .02, 2); [box(g, "stone", (8.28, .22, z + a * .28), (.09, .44, .10), .02, 2) for a in (-1, 1)]
        for k in range(4): a = random.uniform(-.5, .5); tube(g, "bark", [(8.10 + .05 * k, .06 + .02 * k, z - .16 + .10 * k), (8.55, .10 + .02 * k, z - .10 + .07 * k + a * .1)], .032, 7)
        box(g, "ember", (8.33, .10, z), (.05, .07, .36), .02)
        for k in range(5): x = 8.27; q = z - .14 + k * .07; hh = .16 + .10 * math.sin(k * 2.1 + z); v = [(x, .10, q - .05), (x, .10 + hh, q + .01), (x, .10, q + .05)]; add(g, "flame", v, [[2, 1, 0]], uv_of=lambda p, i: (0, 0))
    prof = [(.20, -.10), (.34, .0), (.40, .10), (.41, .16), (.50, .165), (.51, .185), (.42, .20)]; lathe(g, "iron", (9.18, .74, 4.1), prof, 40); lathe(g, "iron", (9.18, .74, 4.1), [(.40, .20), (.38, .10), (.30, .0), (0, -.06)], 40)
    lathe(g, "iron", (9.18, .74, 2.2), prof, 36); lathe(g, "iron", (9.18, .94, 2.2), [(.44, 0), (.43, .03), (.30, .09), (.10, .125), (.05, .13), (.05, .16), (.075, .17), (.06, .20), (0, .205)], 36)
    # 시렁과 그릇
    for y in (1.62, 2.02): box(g, "beam", (9.62, y, 1.7), (.34, .035, 2.4), .008); [box(g, "beam", (9.70, y - .09, z), (.18, .15, .03), .006) for z in (.75, 2.65)]
    for i in range(9): y, z = (1.638, .72 + i * .235) if i < 9 else (2.04, 1); r = .095; lathe(g, "ceramic" if i % 3 else "celadon", (9.60, y, z), [(r * .5, 0), (r * .5, .012), (r * .9, .045), (r, .085), (r * .96, .085), (r * .8, .045), (0, .02)], 26)
    for i in range(5): onggi(g, 9.60, .85 + i * .42, .20 + .05 * (i % 2), 2.038, False)
    # 북쪽 작업대, 남쪽 살강
    for x0, x1, z in ((5.0, 7.0, 6.55),): box(g, "wood_light", ((x0 + x1) / 2, .70, z), (x1 - x0, .06, .66), .012, 2); [box(g, "beam", (x, .335, z + dz), (.08, .67, .08), .01) for x in (x0 + .1, x1 - .1) for dz in (-.24, .24)]; box(g, "beam", ((x0 + x1) / 2, .22, z), (x1 - x0 - .2, .04, .5), .008)
    box(g, "wood_light", (6.1, .58, .52), (1.7, .05, .60), .012, 2); [box(g, "beam", (x, .28, .52 + dz), (.07, .56, .07), .01) for x in (5.36, 6.84) for dz in (-.2, .2)]
    for i, (x, h) in enumerate(((8.1, .62), (8.75, .78), (9.35, .60))): onggi(g, x, .48, h, 0, False)
    # 장작더미
    for r in range(4):
        for k in range(6 - r): c = (4.52, .09 + r * .145, 5.35 + k * .17 + r * .085); lathe(g, "bark", (c[0] - .26, c[1], c[2]), [(.075, 0), (.08, .55)], 10, Matrix.Rotation(-math.pi / 2, 3, "Z")); lathe(g, "wood_cut", (c[0] + .285, c[1], c[2]), [(0, .008), (.078, 0)][::-1], 10, Matrix.Rotation(-math.pi / 2, 3, "Z"))
    # 처마 밑에 매단 곶감과 옥수수
    for k in range(5):
        x = 7.95 + k * .30; tube(g, "straw", [(x, TOP - .25, 6.80), (x, 1.45, 6.80)], .008, 5)
        for j in range(5): lathe(g, "persimmon", (x + .012 * (-1) ** j, 1.45 + j * .20, 6.80), [(0, 0), (.035, .008), (.052, .04), (.045, .075), (.018, .09), (0, .092)], 14)
    for k in range(4): x = 4.75 + k * .22; tube(g, "straw", [(x, 2.6, .12), (x, 2.25, .12)], .010, 5); lathe(g, "corn", (x, 1.98, .12), [(0, 0), (.022, .02), (.034, .08), (.032, .20), (.020, .28), (0, .29)], 14); [tube(g, "straw", [(x, 2.24, .12), (x + s * .05, 2.32, .11), (x + s * .07, 2.22, .10)], [.02, .012, .004], 6) for s in (-1, 1)]


# ---- 마당 ----

def ground(x, z): return .035 * (math.sin(x * .9 + 1) * math.sin(z * .7) + math.sin(x * 2.1) * math.sin(z * 1.7 + 2) * .4) - .02


def yard():
    g = "Yard"; grid(g, "snow_03", -8.4, 11.4, 7.2, 20.2, 28, 18, ground)
    f = Wall(g, "x", 7.2, 1, -4.2, 10, doors=[(.2, 2., 2.15)], windows=[(6.1, 7.5, 1.05, 1.95), (-3.2, -1.6, .85, 1.95)]); face(f, "white_plaster_rough_01", posts=(-4.1, -.8, 3.0, 4.1, 8.6, 9.9), rails=(.62,)); lattice(Wall(g, "x", 7.12, 1, -4.2, 10), -3.2, -1.6, .85, 1.95, glow_out=False, d=0); Wall(g, "x", 7.125, 1, 0, 0).quad("hanji_glow", -3.15, -1.65, .9, 1.9, 0)
    for a, b in ((-4.2, .2), (2., 10)): box(g, "stone", ((a + b) / 2, .12, 7.32), (b - a, .24, .24), .03, 2)
    roof(g, -5.0, 10.8, 8.35, 3.6, 2.74, 4.75, .62); box(g, "tile_edge", (2.9, 4.84, 3.6), (15.8, .26, .30), .06, 2); box(g, "snow_soft", (2.9, 4.99, 3.6), (15.7, .10, .34), .045, 3)
    yard_wall(g, "x", 7.0, -8.6, -4.2); yard_wall(g, "x", 7.0, 10., 11.6); yard_wall(g, "z", -8.6, 7., 20.2); yard_wall(g, "z", 11.6, 7., 20.2); yard_wall(g, "x", 20.0, -8.6, 11.6, skip=[(.9, 3.5)])
    # 대문: 기둥, 문틀, 지붕
    for x in (1.05, 3.35): box(g, "beam", (x, 1.45, 20), (.26, 2.9, .30), .03, 2); box(g, "stone", (x, .08, 20), (.40, .16, .44), .03, 2)
    box(g, "beam", (2.2, 2.42, 20), (2.5, .24, .24), .03, 2); box(g, "beam", (2.2, 2.80, 20), (2.9, .18, .28), .03, 2); box(g, "beam", (2.2, .03, 20), (2.1, .08, .26), .02); add(g, "white_plaster_rough_01", [(1.1, 2.5, 19.95), (1.1, 2.75, 19.95), (3.3, 2.75, 19.95), (3.3, 2.5, 19.95)], [[0, 1, 2, 3]], uv_of=lambda p, i: (p[0] / 2, p[1] / 2))
    for a, b in ((19.05, 20), (20.95, 20)): roof(g, .35, 4.05, a, b, 2.98, 3.62, .6, 6)
    box(g, "tile_edge", (2.2, 3.68, 20), (3.7, .18, .22), .05, 2); box(g, "snow_soft", (2.2, 3.79, 20), (3.65, .08, .26), .035, 3)
    # 디딤돌, 쌓인 눈
    for i in range(8): z = 8.35 + i * 1.42; x = 1.1 + 1.1 * (i / 7) ** 1.3 + .12 * math.sin(i * 2); lathe(g, "stone", (x, -.05, z), [(.44, 0), (.44, .08), (.41, .105), (0, .11)], 14, rot(i * 47), fold=lambda a, t, i=i: 1 + .10 * math.sin(2 * a + i) + .05 * math.sin(5 * a + i * 2))
    for i, (x, z, rx, rz, h) in enumerate(((-8.1, 9, .9, 1.6, .42), (-8.2, 13, .7, 2.4, .34), (-7.9, 18.8, 1.3, 1.2, .5), (-3, 19.7, 2.6, .6, .34), (6.6, 19.7, 2.4, .6, .30), (11.1, 16.5, .8, 2.6, .42), (11.2, 19.2, 1.0, 1.0, .5), (10.9, 8.2, .8, 1.0, .4), (-6.2, 7.6, 1.8, .6, .32))): drift(g, x, z, rx, rz, h, i % 3)
    # 장독대: 장독 일곱
    box(g, "stone", (9.6, .10, 11.4), (2.5, .22, 3.0), .05, 2); [box(g, "snow_soft", (9.6 + a, .215, 11.4 + b), (c, .05, d), .022, 2) for a, b, c, d in ((0, -1.42, 2.4, .14), (0, 1.42, 2.4, .14), (1.16, 0, .16, 2.8))]
    for x, z, h in ((10.25, 10.45, 1.0), (10.25, 11.4, 1.12), (10.25, 12.35, .95), (9.35, 10.30, .62), (9.30, 11.02, .72), (9.30, 11.78, .64), (9.35, 12.50, .74)): onggi(g, x, z, h, .21)
    # 눈사람 셋
    snowman(g, -6.0, 11.0, 1.55, -62, "gat", "silk_red"); snowman(g, -5.35, 9.75, .95, -40, "silk_blue", "silk_yellow"); snowman(g, 8.2, 17.6, 1.15, 28, "silk_red", "silk_blue")
    # 청사초롱 다섯: 처마 둘, 대문 둘, 종틀 하나
    for x, y, z in ((-1.2, 2.62, 8.2), (4.3, 2.62, 8.2), (.75, 2.85, 19.0), (3.65, 2.85, 19.0)): cheongsa(g, x, y, z, 1.05)
    for x in (.75, 3.65): tube(g, "beam", [(x, 2.86, 19.75), (x, 2.90, 18.95)], .022, 7)
    # 종틀 (-4.4, 16.6)
    cx, cz = -4.4, 16.6
    for s in (-1, 1): box(g, "beam_red", (cx + s * 1.05, 1.15, cz), (.12, 2.3, .12), .015, 2); box(g, "stone", (cx + s * 1.05, .06, cz), (.32, .14, .32), .03, 2); box(g, "beam_red", (cx + s * 1.05, .34, cz), (.08, .08, .62), .012); box(g, "beam", (cx + s * .92, 2.02, cz), (.30, .05, .05), .01, 1, rot(s * -45, "Z"))
    box(g, "beam_red", (cx, 2.20, cz), (2.6, .13, .12), .02, 2); box(g, "snow_soft", (cx, 2.29, cz), (2.55, .06, .14), .028, 3); tube(g, "beam", [(cx + 1.22, 2.14, cz), (cx + 1.42, 2.20, cz)], .02, 7); cheongsa(g, cx + 1.42, 2.20, cz, .95)
    # 감나무: 까치밥이 남아 있다.
    rng = random.Random(4); tips = []
    def limb(p, d, L, r, k):
        q = p + d * L; m = p.lerp(q, .5) + Vector((rng.gauss(0, .05), rng.gauss(0, .03), rng.gauss(0, .05))) * L; tube(g, "bark", [p, m, q], [r, r * .85, r * .68], 9 if k > 2 else 6)
        if k <= 2: tube(g, "snow_soft", [v + Vector((0, r * .75, 0)) for v in (p.lerp(q, .1), m, q)], [r * .5, r * .62, r * .4], 6)
        if k == 0: tips.append(q); return
        for i in range(3 if k > 2 else 2): a = rng.uniform(0, 6.28); e = (d + Vector((math.cos(a), rng.uniform(-.1, .5), math.sin(a))) * rng.uniform(.55, .85)).normalized(); limb(q, e, L * rng.uniform(.66, .82), r * .64, k - 1)
    limb(Vector((-7.0, -.05, 14.4)), Vector((.06, 1, 0)).normalized(), 1.5, .17, 4); drift(g, -7.0, 14.4, .75, .75, .20)
    for q in rng.sample(tips, 13): tube(g, "bark", [q, q - Vector((0, .07, 0))], .005, 5); lathe(g, "persimmon", q - Vector((0, .165, 0)), [(0, 0), (.04, .008), (.062, .045), (.056, .08), (.03, .10), (0, .102)], 14); lathe(g, "snow_soft", q - Vector((0, .07, 0)), [(.045, 0), (.035, .02), (0, .03)], 10)
    # 멍석 위의 윷판과 윷가락
    box(g, "straw_mat", (6.7, .03, 12.9), (1.9, .035, 1.4), .012, 2, rot(-8)); R = rot(-8); c = Vector((6.55, .052, 12.9)); v = [R @ Vector((a * .42, 0, b * .42)) + c for a, b in ((-1, -1), (-1, 1), (1, 1), (1, -1))]; add(g, "yutboard", v, [[0, 1, 2, 3]], [[(0, 0), (0, 1), (1, 1), (1, 0)]])
    for i, yaw in enumerate((20, -35, 70, 5)): p = Vector((7.28 + .05 * i, .075, 12.60 + .17 * i)); d = rot(yaw) @ Vector((.10, 0, 0)); tube(g, "wood_light", [p - d, p, p + d], [.018, .022, .018], 9)
    # 불가 통나무 의자는 받은 소품이 맡는다. 줄에 매단 작은 전구
    for a, b, sag in (((-3.9, 2.75, 8.3), (-3.35, 2.25, 16.5), .5), ((3.0, 2.75, 8.3), (3.35, 2.75, 19.2), .75), ((9.8, 2.75, 8.3), (11.4, 2.0, 19.6), .5)):
        a, b = Vector(a), Vector(b); n = 22; pts = [a.lerp(b, i / n) - Vector((0, sag * 4 * (i / n) * (1 - i / n), 0)) for i in range(n + 1)]; tube(g, "coal", pts, .006, 4); [ball(g, "bulb", p - Vector((0, .04, 0)), (.022, .03, .022), None, 8, 6) for p in pts[1:-1]]
    for x, y, z, h, s in ((-10.4, 0, 9.5, 5.2, 1), (-10.8, 0, 13.6, 6.4, 2), (-10.2, 0, 18.4, 5., 3), (13.6, 0, 10.4, 6., 4), (13.2, 0, 15.8, 5.2, 5)): pine("Pines", x, z, h, y, s)


# ---- 종각 언덕 ----

def hill():
    g = "Hill"; grid(g, "snow_03", -8.6, 12.6, 20.2, 34.4, 28, 18, ground)
    drop = lambda x, z: -.02 - .010 * max(0, max(-8.6 - x, x - 12.6, z - 34.4)) ** 2.0 - .25 * min(1, max(0, max(-8.6 - x, x - 12.6, z - 34.4)) / 3)
    grid("Far", "snow_03", -40, -8.6, 7., 62, 10, 16, drop); grid("Far", "snow_03", 12.6, 44, 7., 62, 10, 16, drop); grid("Far", "snow_03", -8.6, 12.6, 34.4, 62, 8, 10, drop)
    for a, b in (((-8.2, 20.6), (-8.2, 34.0)), ((-8.2, 34.0), (12.2, 34.0)), ((12.2, 34.0), (12.2, 20.6))):      # 통나무 난간
        a, b = Vector((a[0], 0, a[1])), Vector((b[0], 0, b[1])); n = round((b - a).length / 1.7)
        for i in range(n + 1): p = a.lerp(b, i / n); tube(g, "bark", [p, p + Vector((0, .95, 0))], .065, 9); lathe(g, "snow_soft", p + Vector((0, .94, 0)), [(.075, 0), (.07, .05), (.03, .08), (0, .085)], 10)
        for y in (.42, .78): tube(g, "bark", [a + Vector((0, y, 0)), b + Vector((0, y, 0))], .045, 8); tube(g, "snow_soft", [a + Vector((0, y + .035, 0)), b + Vector((0, y + .035, 0))], .034, 6)
    # 종각 (6.5, 28)
    cx, cz = 6.5, 28.; box(g, "stone", (cx, .06, cz), (4.9, .16, 4.9), .03, 2); box(g, "stone", (cx, .12, cz), (4.4, .10, 4.4), .02, 2)
    for a in (-1, 1):
        for b in (-1, 1): lathe(g, "stone", (cx + a * 1.7, .16, cz + b * 1.7), [(.26, 0), (.26, .08), (.20, .13), (0, .13)], 18); lathe(g, "beam_red", (cx + a * 1.7, .28, cz + b * 1.7), [(.15, 0), (.155, 1.2), (.14, 2.75)], 20, uvscale=2)
        for m, y, t, h in (("dancheong", 2.86, .16, .30), ("beam_red", 2.58, .12, .12)): box(g, m, (cx, y, cz + a * 1.7), (3.9, h, t), .01 if m != "dancheong" else 0); box(g, m, (cx + a * 1.7, y, cz), (t, h, 3.9), .01 if m != "dancheong" else 0)
        for k in range(7): x = cx - 1.8 + k * .6; [box(g, "dancheong_plain", (x, 3.06, cz + a * 1.72), (.14, .12, .42), .02, 2), box(g, "dancheong_plain", (cx + a * 1.72, 3.06, cz - 1.8 + k * .6), (.42, .12, .14), .02, 2)]
    E, Y0, Y1 = 2.75, 3.08, 4.75; n = 8                                  # 네모지붕: 추녀 끝이 들린다
    for k in range(4):
        R = rot(90 * k); v, F, U, S2 = [], [], [], []
        for j in range(n + 1):
            t = j / n; y = Y0 + (Y1 - Y0) * t ** 1.35; hw = E * (1 - t) + .02
            for i in range(9): u = i / 4 - 1; v.append(R @ Vector((u * hw, y + .34 * abs(u) ** 3.5 * (1 - t) ** 2, -hw)) + Vector((cx, 0, cz)))
        for j in range(n):
            for i in range(8): f = [j * 9 + i, (j + 1) * 9 + i, (j + 1) * 9 + i + 1, j * 9 + i + 1]; F.append(f); U.append([((q % 9 / 4 - 1) * (E * (1 - q // 9 / n) + .02) / 1.5, q // 9 / n * 3.2 / 1.5) for q in f])
        add(g, "grey_roof_tiles_02", v, F, U, smooth=True); add(g, "dancheong_plain", [q - Vector((0, .05, 0)) for q in v], [f[::-1] for f in F], U, smooth=True); s = [q + Vector((0, .06, 0)) for q in v[27:]]; add(g, "snow_soft", s, [[q for q in f] for f in F[:40]], uv_of=lambda p, i: (p[0] / 1.2, p[2] / 1.2), smooth=True)
        for i in range(19): u = i / 9 - 1; p = R @ Vector((u * E, Y0 + .34 * abs(u) ** 3.5 + .03, -E - .02)) + Vector((cx, 0, cz)); lathe(g, "tile_edge", p, [(0, 0), (.05, 0), (.055, .10)], 9, R @ rot(90, "X")); q = R @ Vector((u * (E - .9), Y0 + .16, -E + .95)) + Vector((cx, 0, cz)); tube(g, "beam_red", [p + R @ Vector((0, -.12, .10)), q], .045, 7) if i % 2 == 0 else None
        tube(g, "tile_edge", [R @ Vector((-(E * (1 - t) + .02), Y0 + (Y1 - Y0) * t ** 1.35 + .34 * (1 - t) ** 2 + .04, -(E * (1 - t) + .02))) + Vector((cx, 0, cz)) for t in [i / 8 for i in range(9)]], .08, 8)
    lathe(g, "tile_edge", (cx, Y1, cz), [(.22, -.05), (.22, .08), (.10, .14), (.16, .26), (.10, .40), (.03, .54), (0, .56)], 20); lathe(g, "snow_soft", (cx, Y1 + .06, cz), [(.24, 0), (.20, .06), (.12, .08)], 16)
    box(g, "beam_red", (cx, 2.72, cz), (3.4, .22, .22), .03, 2)
    # 동종. 바닥 y=0.62
    b = [(.60, 0), (.62, .03), (.615, .16), (.60, .20), (.605, .40), (.57, .80), (.50, 1.14), (.49, 1.18), (.44, 1.30), (.30, 1.40), (.10, 1.44), (0, 1.45)]; lathe(g, "bronze", (cx, .66, cz), b, 48, uvscale=4); lathe(g, "bronze", (cx, .66, cz), [(0, 1.38), (.42, 1.26), (.52, .8), (.55, .2), (.60, 0)], 40)
    for y in (.18, 1.16): lathe(g, "bronze", (cx, .66 + y, cz), [(.60 if y < 1 else .49, 0), (.63 if y < 1 else .525, .015), (.60 if y < 1 else .49, .03)], 48)
    for k in range(4): a = math.pi / 4 + k * math.pi / 2; [ball(g, "bronze", (cx + math.sin(a + .16 * i) * .53, .66 + 1.03 - .11 * j, cz + math.cos(a + .16 * i) * .53), .024, None, 8, 6) for i in (-1, 0, 1) for j in range(3)]
    lathe(g, "bronze", (cx - .575, .66 + .42, cz), [(0, .02), (.10, .015), (.13, 0)][::-1], 24, Matrix.Rotation(math.pi / 2, 3, "Z")); tube(g, "bronze", [(cx, 2.08, cz), (cx - .10, 2.24, cz), (cx, 2.40, cz), (cx + .10, 2.24, cz), (cx, 2.08, cz)], .045, 10); [tube(g, "iron", [(cx, 2.36, cz + s * .05), (cx, 2.64, cz + s * .05)], .025, 8) for s in (-1, 1)]
    # 불꽃놀이 안내판 기둥 (-4.35, 27.75)과 대문 옆 게시판 기둥
    for px, pz, top in ((-4.35, 27.80, 1.86),):
        for d in (-.40, .40): box(g, "beam", (px + d, top / 2, pz + .03), (.07, top, .06), .01); box(g, "snow_soft", (px + d, top + .02, pz + .03), (.10, .05, .09), .02, 2)
        box(g, "beam", (px, top - .04, pz + .03), (.98, .06, .05), .01)
    # 폭죽 받침 (-2.2, 27.6)
    x, z = -2.2, 27.6; box(g, "wood_light", (x, .52, z), (2.6, .06, .46), .012, 2); [box(g, "beam", (x + a, .25, z + b), (.08, .52, .08), .012) for a in (-1.15, 1.15) for b in (-.16, .16)]; box(g, "beam", (x, .16, z), (2.3, .05, .06), .01); box(g, "snow_soft", (x, .555, z + .19), (2.5, .035, .06), .015, 2)
    for i in range(4): lathe(g, "iron", (x - .93 + i * .62, .55, z), [(.115, 0), (.115, .10), (.105, .10)], 24)
    for i, (px, pz, rx, rz, h) in enumerate(((-7.6, 23, .9, 2, .4), (-6.8, 32.8, 1.6, 1., .5), (11.2, 22.4, 1.4, 1.4, .5), (11.4, 32.8, 1.2, 1.4, .55), (1.4, 33.4, 2.6, .7, .36), (-5, 20.8, 2.4, .6, .3), (7.6, 20.8, 2.6, .6, .3))): drift(g, px, pz, rx, rz, h, i % 3)
    for px, py, pz, h, s in ((-10.6, -.4, 24.5, 6.4, 6), (-11.5, -.5, 30.6, 5.4, 7), (-6.0, -.5, 37.2, 4.6, 8), (14.6, -.4, 25.6, 6., 9), (14.8, -.6, 31.8, 5.2, 10), (10.4, -.5, 37.0, 4.4, 11), (-5.6, 0, 31.6, 3.4, 12), (10.6, 0, 30.9, 3.8, 13)): pine("Pines", px, pz, h, py, s)


# ---- 부품 ----

def sheep(g, awake):
    """몽실이. 앞은 -Z. 깨어 있으면 서 있고, 자면 엎드려 이불을 덮는다."""
    lift = .30 if awake else .02; W = "wool_boucle"; cut = None if awake else (lambda v: Vector((v[0], max(v[1], .02 + .03 * math.sin(v[0] * 20)), v[2])))
    fluff(g, W, (0, lift + .23, .10), (.27, .245, .36), 90, .15, 64, 40, cut=cut); hy, hz = (lift + .50, -.26) if awake else (.23, -.36); R = Matrix.Identity(3) if awake else rot(16, "Z") @ rot(10, "X"); H = lambda x, y, z: R @ Vector((x, y, z)) + Vector((0, hy, hz))
    ball(g, "sheep_skin", H(0, 0, 0), (.115, .135, .14), R, 28, 20); ball(g, "sheep_skin", H(0, -.045, -.085), (.075, .065, .075), R, 22, 14); fluff(g, W, H(0, .085, .035), (.15, .105, .14), 34, .20, 40, 24, R, 3)
    for s in (-1, 1):
        ball(g, "sheep_skin", H(s * .165, .015, .02), (.075, .026, .045), R @ rot(-s * 22, "Z"), 16, 10); ball(g, "cheek", H(s * .088, -.038, -.088), (.022, .017, .012), R, 12, 8)
        if awake: ball(g, "eye_black", H(s * .060, .022, -.118), (.024, .030, .016), R, 16, 12); ball(g, "eye_white", H(s * .053, .034, -.132), (.0075, .009, .006), R, 10, 8)
        else: tube(g, "eye_black", [H(s * (.060 + .026 * math.cos(t)), .018 - .014 * math.sin(t), -.128 + .012 * abs(math.cos(t))) for t in [i * math.pi / 8 for i in range(9)]], .0042, 6)
        t = [H(s * (.085 + .045 * math.sin(q)), .125 - .045 * math.cos(q) + .03, .02 + .02 * q) for q in [i * .55 for i in range(7)]]; tube(g, "horn", t, [.022, .021, .019, .016, .013, .009, .004], 9)
    ball(g, "nose_pink", H(0, -.028, -.158), (.020, .013, .010), R, 12, 8); tube(g, "mouth", [H(-.024, -.066, -.150), H(-.010, -.073, -.157), H(0, -.064, -.160), H(.010, -.073, -.157), H(.024, -.066, -.150)], .0032, 6)
    n = 22; nk = (lift + .36, -.17) if awake else (.17, -.25); tube(g, "silk_red", [(math.sin(i * 2 * math.pi / n) * .135, nk[0] - .05 * math.cos(i * 2 * math.pi / n), nk[1] - .10 * math.cos(i * 2 * math.pi / n)) for i in range(n + 1)], .028, 9)
    if awake:
        ball(g, "brass", (0, lift + .29, -.30), .034, None, 18, 12); box(g, "silk_red", (.07, lift + .22, -.27), (.055, .17, .02), .006, 2, rot(10, "Z"))
        for a in (-1, 1):
            for b in (-1, 1): tube(g, "sheep_skin", [(a * .13, lift + .10, .10 + b * .20), (a * .135, .16, .10 + b * .20), (a * .135, .05, .10 + b * .20)], [.045, .036, .034], 12); lathe(g, "hoof", (a * .135, 0, .10 + b * .20), [(.040, 0), (.042, .03), (.036, .065), (0, .066)], 14)
    else:
        for a in (-1, 1): tube(g, "sheep_skin", [(a * .10, .05, -.16), (a * .105, .045, -.30), (a * .09, .04, -.39)], [.045, .036, .032], 12); ball(g, "hoof", (a * .09, .04, -.41), (.034, .034, .03), None, 12, 8)
        lathe(g, "silk_blue", H(.02, .16, .04), [(.115, 0), (.12, .03), (.10, .035), (.075, .10), (.035, .17), (0, .19)], 22, R @ rot(-14, "Z")); ball(g, W, H(.065, .345, .04), .028, None, 14, 10)      # 잠잘 때 쓰는 모자
        n = 16; v = []; F = []                                             # 몸을 덮은 조각보 이불
        for j in range(n + 1):
            for i in range(n + 1): u, q = i / n * 2 - 1, j / n; a = u * 1.9; x = math.sin(max(-1.5, min(1.5, a))) * .335 + (abs(a) > 1.5) * math.copysign(abs(a) - 1.5, a) * .5; z = -.06 + q * .82; hh = (.02 + .335 * max(0, math.cos(min(1.57, abs(a)))) * max(0, 1 - ((z - .10) / .56) ** 4) ** .5) + .016 * math.sin(u * 9 + q * 5) + .02; v.append((x * (1 + .06 * math.sin(q * 7)), max(.025, hh), z))
        F = [[j * (n + 1) + i, (j + 1) * (n + 1) + i, (j + 1) * (n + 1) + i + 1, j * (n + 1) + i + 1] for j in range(n) for i in range(n)]; add(g, "quilt", v, F, [[(k % (n + 1) / n * .9, k // (n + 1) / n * .7) for k in f] for f in F], smooth=True)
        tube(g, "saekdong", [v[i] for i in range(n + 1)], .022, 8)
    ball(g, W, (0, lift + .30 if awake else .2, .47), (.06, .055, .06), None, 16, 10) if awake else None


def doll(i, kind):
    """나무로 깎은 띠 인형. 앞면에 이름표가 있다."""
    g = f"Part_Doll{i}"; m = f"doll_{kind}"; lathe(g, m, (0, .0, 0), [(0, 0), (.105, 0), (.125, .02), (.135, .08), (.118, .15), (.085, .19), (0, .20)], 32); lathe(g, ("silk_red", "silk_blue", "silk_yellow", "silk_red")[i], (0, .155, 0), [(.110, 0), (.122, .012), (.110, .03), (.095, .035)], 28)
    h = Vector((0, .275, -.01)); B2 = lambda mat, x, y, z, r, R=None: ball(g, mat, h + Vector((x, y, z)), r, R, 20, 14)
    for s in (-1, 1): B2("eye_black", s * .042, .015, -(.098 if kind != "horse" else .080), .011); B2("cheek", s * .068, -.022, -.082, (.015, .011, .009))
    if kind == "horse":
        B2(m, 0, .0, 0, (.082, .10, .09)); B2("doll_horse2", 0, -.045, -.068, (.056, .048, .056)); [B2("eye_black", s * .022, -.04, -.121, .006) for s in (-1, 1)]; [lathe(g, m, h + Vector((s * .045, .075, .01)), [(.022, 0), (.02, .03), (0, .07)], 12, rot(-s * 10, "Z")) for s in (-1, 1)]; [B2("hair_dark", 0, .105 - .03 * k, -.045 + .035 * k, (.022, .028, .030)) for k in range(5)]
    if kind == "sheep":
        B2("sheep_skin", 0, 0, -.018, (.082, .09, .085)); fluff(g, "wool_boucle", h + Vector((0, .03, .025)), (.115, .10, .10), 34, .22, 36, 22, None, 5); [B2("sheep_skin", s * .115, .005, 0, (.042, .017, .026), rot(-s * 18, "Z")) for s in (-1, 1)]; B2("nose_pink", 0, -.02, -.103, (.013, .009, .007))
    if kind == "monkey": B2(m, 0, 0, 0, .10); B2("doll_monkey2", 0, -.012, -.030, (.076, .072, .078)); [B2("doll_monkey2", s * .104, 0, 0, (.030, .036, .016)) for s in (-1, 1)]; B2("eye_black", 0, -.018, -.107, (.008, .005, .005)); tube(g, "mouth", [h + Vector((x, -.040 - .010 * math.cos(x * 40), -.103)) for x in (-.03, -.015, 0, .015, .03)], .003, 6)
    if kind == "rooster":
        B2(m, 0, 0, 0, (.088, .098, .09)); [B2("comb_red", 0, .10 + .012 * (k == 1), -.04 + .035 * k, (.012, .032, .024)) for k in range(3)]; lathe(g, "beak", h + Vector((0, -.004, -.082)), [(.022, 0), (.014, .025), (0, .048)], 12, rot(-90, "X")); B2("comb_red", 0, -.050, -.088, (.012, .022, .010))
        for s in (-1, 1): ball(g, "comb_red", (s * .128, .10, .01), (.018, .05, .06), rot(s * 8, "Z"), 14, 10)
        [tube(g, "doll_tail", [(0, .10, .11), (.02 * (k - 1), .20 + .02 * k, .17), (.03 * (k - 1), .25 - .01 * k, .23 + .01 * k)], [.022, .018, .006], 8) for k in range(3)]
    box(g, "wood_light", (0, .006, -.10), (.30, .024, .30), .006, 2); R = rot(18, "X"); q = lambda x, y: Vector((x, .068 + y * .95, -.232 + y * .30)); add(g, "dolltag", [q(-.075, -.055), q(-.075, .075), q(.075, .075), q(.075, -.055)], [[0, 1, 2, 3]], [[(i / 4, 0), (i / 4, 1), ((i + 1) / 4, 1), ((i + 1) / 4, 0)]]); box(g, "wood_light", (0, .076, -.222), (.165, .145, .010), .003, 1, rot(17.5, "X"))


def parts():
    P = lambda n: "Part_" + n
    for i, k in enumerate(("horse", "sheep", "monkey", "rooster")): doll(i, k)
    sheep(P("SheepSleep"), False); sheep(P("SheepAwake"), True)
    g = P("SlideDoor"); w = Wall(g, "x", 0, -1, 0, 0); lattice(w, -.46, .46, .04, 2.18, glow_out=True, d=0, cols=8, bands=((.24, .34), (.55, .67), (.88, .98))); w.box("beam", -.42, .42, .08, .52, -.014, .014, .006); w.quad("hanji", -.40, .40, .1, .1001, 0)
    g = P("GateDoor"); box(g, "beam", (.5, 1.18, 0), (1.0, 2.2, .06), .008); [box(g, "wood_plank", (.02 + .16 * (i + .5), 1.18, -.035), (.155, 2.16, .02), .006) for i in range(6)]; [box(g, "beam", (.5, y, -.055), (.96, .10, .035), .01) for y in (.35, 1.9)]
    for y in (.35, 1.9): [lathe(g, "iron", (.10 + .16 * i, y, -.072), [(.024, 0), (.018, .010), (0, .014)], 10, rot(-90, "X")) for i in range(6)]
    lathe(g, "iron", (.88, 1.15, -.05), [(.07, 0), (.07, .008), (.02, .02), (0, .022)], 24, rot(-90, "X")); tube(g, "iron", [(.88 + .055 * math.sin(t), 1.11 - .055 * math.cos(t), -.085) for t in [i * math.pi / 10 for i in range(21)]], .008, 7)
    # 떡국 재료
    g = P("Tteok"); lathe(g, "rice_cake", (0, .012, 0), [(0, -.006), (.026, -.006), (.030, 0), (.026, .006), (0, .006)], 20, fold=lambda a, t: 1 + .22 * math.cos(2 * a))
    g = P("Dumpling"); v, F = [], []; n, m = 18, 6
    for i in range(n + 1):
        a = math.pi * i / n
        for j in range(m + 1): t = j / m; r = .038 * (1 - t) + .044 * t; v.append((-math.cos(a) * r, .004 + math.sin(a) * .036 * t + .010 * (1 - t), -.020 * math.sin(math.pi * .5 * (1 - t)) * math.sin(a) ** .6 + (.003 * math.sin(i * 2.6) if j == m else 0)))
    for s in (1, -1):
        w = [(x, y, z * s) for x, y, z in v]; f = [[i * (m + 1) + j, i * (m + 1) + j + 1, (i + 1) * (m + 1) + j + 1, (i + 1) * (m + 1) + j] for i in range(n) for j in range(m)]; add(g, "dough", w, f if s > 0 else [q[::-1] for q in f], uv_of=lambda p, i: (p[0] * 8, p[1] * 8), smooth=True)
    g = P("Egg"); ball(g, "egg_yellow", (0, .010, 0), (.030, .010, .026), None, 18, 10); ball(g, "egg_white", (0, .006, 0), (.040, .006, .036), None, 18, 8)
    bowl = [(.065, 0), (.065, .015), (.11, .05), (.135, .10), (.130, .10), (.10, .05), (0, .03)]
    for i, (part, n) in enumerate((("egg", 9), ("dough", 12), ("rice_cake", 26))):
        g = P(f"Fill{i}"); rng = random.Random(i)
        for k in range(n):
            r = .085 * math.sqrt((k + .5) / n); a = k * 2.4; p = Vector((math.cos(a) * r, .085 + .028 * (1 - r / .09) + rng.uniform(0, .008), math.sin(a) * r)); R = rot(rng.uniform(0, 360)) @ rot(rng.uniform(-25, 25), "X")
            if i == 0: ball(g, "egg_shell", p + Vector((0, .012, 0)), (.026, .021, .021), R, 14, 10) if k < 6 else None
            if i == 1: ball(g, "dough", p, (.034, .017, .020), R, 14, 8)
            if i == 2: lathe(g, "rice_cake", p, [(0, -.004), (.022, -.004), (.025, 0), (.022, .004), (0, .004)], 14, R, fold=lambda a, t: 1 + .2 * math.cos(2 * a))
    g = P("Bowl"); lathe(g, "celadon", (0, 0, 0), bowl, 36)
    g = P("Broth"); lathe(g, "broth", (0, 0, 0), [(0, 0), (.33, 0), (.38, 1), (0, 1.0)], 40)
    g = P("SoupBowl"); lathe(g, "ceramic", (0, 0, 0), bowl, 36); lathe(g, "broth", (0, .078, 0), [(.12, 0), (0, .002)], 30); rng = random.Random(3)
    for k in range(9): a = k * 2.4; r = .09 * math.sqrt((k + .5) / 9); lathe(g, "rice_cake", (math.cos(a) * r, .085, math.sin(a) * r), [(0, -.004), (.022, -.004), (.025, 0), (.022, .004), (0, .004)], 14, rot(k * 50) @ rot(rng.uniform(-8, 8), "X"), fold=lambda a, t: 1 + .2 * math.cos(2 * a))
    for k in range(5): box(g, "egg_yellow", (-.02 + .012 * k, .094, -.02 + .01 * (k % 2)), (.008, .004, .05), .001, 1, rot(20 * k)); box(g, "green_onion", (.03, .094, .02 + .010 * k), (.012, .004, .008), .001)
    # 종 넷과 까치
    for i in range(4):
        g = P(f"Bell{i}"); s = (1.18, 1.0, .86, .74)[i]; tube(g, "straw", [(0, 0, 0), (0, -.20, 0)], .009, 6); lathe(g, "bronze", (0, -.20 - .27 * s, 0), [(.150 * s, 0), (.155 * s, .012 * s), (.140 * s, .05 * s), (.118 * s, .16 * s), (.098 * s, .225 * s), (.05 * s, .26 * s), (0, .27 * s)], 34, uvscale=2); lathe(g, "bronze", (0, -.20 - .27 * s, 0), [(0, .24 * s), (.09 * s, .20 * s), (.13 * s, .04 * s), (.148 * s, 0)], 28); tube(g, "bronze", [(0, -.17, 0), (-.03, -.19, 0), (0, -.21, 0), (.03, -.19, 0), (0, -.17, 0)], .008, 7)
        ball(g, "iron", (0, -.21 - .27 * s, 0), .024, None, 12, 8); y = -.24 - .27 * s; tube(g, "silk_red", [(0, y, 0), (0, y - .05, 0)], .006, 5); box(g, "wood_light", (0, y - .165, .004), (.23, .23, .012), .004, 1); q = y - .165; add(g, "badges", [(-.105, q - .105, -.004), (-.105, q + .105, -.004), (.105, q + .105, -.004), (.105, q - .105, -.004)], [[0, 1, 2, 3]], [[(i / 4, .5), (i / 4, 1), ((i + 1) / 4, 1), ((i + 1) / 4, .5)]])
        g = P(f"Emblem{i}"); card(g, "emblem", .34, .34, (i / 4, .5, (i + 1) / 4, 1))
    g = P("Magpie"); R = rot(-24, "X"); ball(g, "bird_black", (0, .125, .0), (.058, .062, .095), R, 26, 18); ball(g, "bird_white", (0, .098, -.018), (.052, .048, .078), R, 22, 14); ball(g, "bird_black", (0, .205, -.075), (.042, .040, .046), None, 22, 16); lathe(g, "beak_black", (0, .202, -.112), [(.013, 0), (.010, .02), (0, .046)], 12, rot(-84, "X"))
    for s in (-1, 1): ball(g, "eye_black", (s * .033, .214, -.093), .0085, None, 12, 8); ball(g, "eye_white", (s * .037, .218, -.099), .0042, None, 8, 6); tube(g, "beak_black", [(s * .022, .07, .0), (s * .022, .0, -.01)], .005, 6); [tube(g, "beak_black", [(s * .022, .004, -.01), (s * .022 + .012 * k, .002, -.038)], .0035, 5) for k in (-1, 0, 1)]
    for k in range(5): a = (k - 2) * .10; box(g, "bird_blue" if k % 2 else "bird_black", (math.sin(a) * .15, .105 - .02 * abs(k - 2) * .3, .19), (.028, .006, .21 - .02 * abs(k - 2)), .003, 1, rot(math.degrees(a)) @ rot(10, "X"))
    for name, s in (("WingL", -1), ("WingR", 1)):
        g = P(name)
        for k in range(6): L = .15 - .012 * k; ball(g, "bird_white" if k in (0, 1) else "bird_blue" if k < 5 else "bird_black", (s * (.012 + .006 * k), -.035 - .006 * k, .01 + .018 * k), (.008, .045 - .003 * k, .026 + L * .28), rot(-14, "X"), 12, 8)
    # 폭죽 넷
    for i in range(4):
        g = P(f"Mortar{i}"); m = ("fire_pink", "fire_blue", "fire_red", "fire_orange")[i]; lathe(g, m, (0, 0, 0), [(0, 0), (.088, 0), (.092, .008), (.092, .46), (.080, .47), (.078, .40), (0, .39)], 30); [lathe(g, "gold_paper", (0, y, 0), [(.092, 0), (.095, .004), (.095, .026), (.092, .03)], 30) for y in (.02, .42)]; lathe(g, m, (0, .46, 0), [(.092, 0), (.10, .005), (.004, .17), (0, .175)], 26); ball(g, "gold_paper", (0, .64, 0), .016, None, 12, 8)
        c = i; n = 8; v = []
        for k in range(n + 1): a = math.radians(-52 + 104 * k / n); v += [(math.sin(a) * .0965, .12, -math.cos(a) * .0965), (math.sin(a) * .0965, .31, -math.cos(a) * .0965)]
        add(g, "badges", v, [[2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2] for k in range(n)], [[((c + k / n) / 4, 0), ((c + k / n) / 4, .5), ((c + (k + 1) / n) / 4, .5), ((c + (k + 1) / n) / 4, 0)] for k in range(n)], smooth=True)
    # 대문 자물쇠: 판, 그림, 숫자 바퀴, 손잡이
    g = P("LockPlate"); box(g, "beam", (0, .06, .06), (.86, .62, .08), .014, 2); box(g, "iron", (0, -.09, .03), (.60, .24, .05), .012, 2); [card(g, "gatesign", .17, .17, (i / 3, 0, (i + 1) / 3, 1), (-.19 + i * .19, .19, .010)) for i in range(3)]; [lathe(g, "brass", (x, y, .018), [(.018, 0), (.012, .008), (0, .010)], 10, rot(-90, "X")) for x in (-.40, .40) for y in (-.21, .33)]
    box(g, "snow_soft", (0, .385, .06), (.90, .045, .12), .02, 3)
    g = P("Wheel"); n = 60; w, r = .055, .086; v = [(x, r * math.sin(2 * math.pi * (i / n - .05)), -r * math.cos(2 * math.pi * (i / n - .05))) for i in range(n + 1) for x in (-w, w)]
    add(g, "digits", v, [[2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1] for i in range(n)], [[(0, i / n), (0, (i + 1) / n), (1, (i + 1) / n), (1, i / n)] for i in range(n)], smooth=True); [lathe(g, "brass", (s * w, 0, 0), [(.088, 0), (.090, .004), (.080, .010), (0, .010)], 40, Matrix.Rotation(-s * math.pi / 2, 3, "Z")) for s in (-1, 1)]
    g = P("Lever"); tube(g, "brass", [(0, 0, 0), (0, .05, -.03), (0, .12, -.05)], .010, 10); ball(g, "silk_red", (0, .135, -.055), .026)
    # 복주머니 다섯, 단서 판, 시계, 당목
    for i, m in enumerate(("silk_red", "silk_blue", "silk_yellow", "silk_green", "silk_pink")):
        g = P(f"Pouch{i}"); lathe(g, m, (0, 0, 0), [(0, 0), (.05, .002), (.078, .03), (.080, .065), (.055, .105), (.030, .125), (.034, .135), (.055, .165), (.050, .168), (.02, .14)], 30, None, lambda a, t: 1 + (.10 * math.sin(9 * a) * max(0, t - .45) * 2)); n = 16; tube(g, "gold_paper", [(math.sin(k * 2 * math.pi / n) * .034, .128, -math.cos(k * 2 * math.pi / n) * .034) for k in range(n + 1)], .006, 6)
        for s in (-1, 1): tube(g, "gold_paper", [(s * .005, .128, -.036), (s * .030, .10, -.066), (s * .034, .05, -.086)], .005, 6); lathe(g, "gold_paper", (s * .034, .018, -.088), [(.011, 0), (.009, .024), (.003, .034)], 8)
        [ball(g, "gold_paper", (math.sin(a) * .016, .062 + math.cos(a) * .016, -.079), (.009, .009, .004), None, 10, 6) for a in [k * math.pi * .4 for k in range(5)]]; ball(g, "eye_white", (0, .062, -.082), (.006, .006, .003), None, 8, 6)
    for i in range(4): g = P(f"Clue{i}"); u, v0 = i % 2 / 2, .5 if i < 2 else 0; card(g, "clues", .80, .60, (u, v0, u + .5, v0 + .5)); box(g, "wood_light", (0, 0, .014), (.86, .66, .024), .006, 2)
    g = P("Ratio"); card(g, "ratio", .45, .30); box(g, "wood_light", (0, 0, .010), (.47, .32, .016), .004)
    g = P("ClockFace"); n = 48; v = [(0, 0, 0)] + [(.20 * math.sin(i * 2 * math.pi / n), .20 * math.cos(i * 2 * math.pi / n), 0) for i in range(n)]; add(g, "wallclock", v, [[0, i + 1, (i + 1) % n + 1] for i in range(n)], uv_of=lambda p, i: (p[0] / .4 + .5, p[1] / .4 + .5)); lathe(g, "beam", (0, 0, .02), [(.20, 0), (.20, .035), (.225, .04), (.245, .025), (.245, -.02), (0, -.02)], 44, rot(-90, "X"))
    g = P("ClockHour"); box(g, "coal", (0, .042, 0), (.018, .115, .004), .002); g = P("ClockMinute"); box(g, "coal", (0, .066, 0), (.011, .165, .004), .002); lathe(g, "brass", (0, 0, .002), [(.013, 0), (.013, .005), (0, .007)], 14, rot(-90, "X"))
    g = P("Striker"); lathe(g, "wood_light", (0, 0, 0), [(0, 0), (.085, 0), (.095, .02), (.095, 1.38), (.085, 1.4), (0, 1.4)], 24, Matrix.Rotation(-math.pi / 2, 3, "Z")); [tube(g, "straw", [(x, .08, 0), (x, 1.42, 0)], .012, 6) for x in (.30, 1.1)]; [lathe(g, "straw", (x - .03, 0, 0), [(.098, 0), (.102, .01), (.102, .05), (.098, .06)], 22, Matrix.Rotation(-math.pi / 2, 3, "Z")) for x in (.30, 1.1)]
    g = P("Kite"); card(g, "kite", .62, .78); [tube(g, "wood_light", [(a[0], a[1], .006), (b[0], b[1], .006)], .004, 5) for a, b in (((-.31, -.39), (.31, .39)), ((-.31, .39), (.31, -.39)), ((0, -.39), (0, .39)), ((-.31, .38), (.31, .38)))]; add(g, "hanji", [(-.31, -.39, .004), (-.31, .39, .004), (.31, .39, .004), (.31, -.39, .004)], [[3, 2, 1, 0]], [[(0, 0), (0, 1), (1, 1), (1, 0)]])


for f in (room, kitchen, yard, hill, parts): f()
export(Path(sys.argv[sys.argv.index("--") + 1]), "NewYear")
