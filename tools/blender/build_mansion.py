"""맵 1의 벽 장식, 창문, 문, 책장과 퍼즐 소품을 만든다.

  blender -b --factory-startup --python tools/blender/build_mansion.py -- <출력 폴더>

모든 좌표는 Unity 기준(X 오른쪽, Y 위, Z 앞, 미터)으로 적고 B()에서 Blender 좌표로 바꾼다.
Mansion_Hall/Study.fbx는 제자리에 놓인 건물, Mansion_Parts.fbx는 이름으로 꺼내 쓰는 움직이는 부품이다.
"""
import bpy, bmesh, math, random, sys
from pathlib import Path
from mathutils import Matrix, Vector

out = Path(sys.argv[sys.argv.index("--") + 1]); out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(1159)
H = 3.6
B = lambda p: Vector((-p[0], -p[2], p[1]))                              # Unity → Blender
TILE = {"dark_wood": 1.6, "wood_table_001": 1.2, "herringbone_parquet": 1.7, "wallpaper": (1.25, 1.9), "plastered_wall_04": 2.4, "velour_velvet": .5, "brass": 1, "iron": 1, "gilt": 1, "paper": 1, "umbrella": 1}
GRAIN_V = {"wood_table_001"}                                            # 나뭇결이 V 방향인 재질
groups, mats = {}, {}


def material(name):
    if name not in mats: mats[name] = bpy.data.materials.new(name)
    return mats[name]


class Mesh:
    """한 오브젝트. 같은 묶음, 같은 재질끼리 합친다."""
    def __init__(self): self.b = bmesh.new(); self.uv = self.b.loops.layers.uv.new("UV0")


def mesh(group, mat): return groups.setdefault((group, mat), Mesh())


def add(group, mat, verts, faces, uvs=None, uv_of=None, smooth=False):
    m = mesh(group, mat); vs = [m.b.verts.new(B(v)) for v in verts]
    for i, f in enumerate(faces):
        face = m.b.faces.new([vs[k] for k in reversed(f)]); face.smooth = smooth     # 손잡이가 바뀌므로 순서를 뒤집는다.
        for l, k in zip(face.loops, reversed(range(len(f)))):
            l[m.uv].uv = uvs[i][k] if uvs else uv_of(verts[f[k]], i)


def tile(mat): t = TILE.get(mat, 1); return t if isinstance(t, tuple) else (t, t)


def box(group, mat, c, s, bevel=.006, seg=1, rot=None):
    """모서리를 깎은 상자. 나뭇결은 가장 긴 변을 따라간다."""
    b = bmesh.new(); bmesh.ops.create_cube(b, size=1); bmesh.ops.scale(b, vec=s, verts=b.verts)
    if bevel: bmesh.ops.bevel(b, geom=list(b.edges), offset=min(bevel, min(s) * .45), segments=seg, profile=.6, affect="EDGES", clamp_overlap=True)
    b.normal_update(); tu, tv = tile(mat); off = (random.random(), random.random()); long = max(range(3), key=lambda i: s[i])
    verts, faces, uvs = [], [], []
    for f in b.faces:
        n = max(range(3), key=lambda i: abs(f.normal[i])); a, d = [i for i in range(3) if i != n]
        if d == long or (long == n and s[d] > s[a]): a, d = d, a                     # a: 결 방향
        if mat in GRAIN_V: a, d = d, a
        idx = []
        for l in f.loops:
            idx.append(len(verts)); verts.append(l.vert.co.copy())
        uvs.append([(verts[k][a] / tu + off[0], verts[k][d] / tv + off[1]) for k in idx]); faces.append(idx)
    R = rot or Matrix.Identity(3); verts = [R @ v + Vector(c) for v in verts]
    m = mesh(group, mat); cache = {}
    def vert(v):
        k = tuple(round(x, 5) for x in v)
        if k not in cache: cache[k] = m.b.verts.new(B(v))
        return cache[k]
    for f, uv in zip(faces, uvs):
        # b는 이미 바깥을 보는 오른손 좌표라 거울 변환에 맞춰 뒤집는다.
        try: face = m.b.faces.new([vert(verts[k]) for k in reversed(f)])
        except ValueError: continue
        for l, t in zip(face.loops, reversed(uv)): l[m.uv].uv = t
    b.free()


def lathe(group, mat, c, profile, seg=28, rot=None, fold=None, uvscale=1):
    """(반지름, 높이) 윤곽을 세로축으로 돌린다. fold(각도, 높이비)는 주름에 쓴다."""
    R = rot or Matrix.Identity(3); verts, faces, uvs = [], [], []
    for j, (r, y) in enumerate(profile):
        for i in range(seg + 1):
            a = 2 * math.pi * i / seg; q = r * (fold(a, j / (len(profile) - 1)) if fold else 1)
            verts.append(R @ Vector((math.sin(a) * q, y, -math.cos(a) * q)) + Vector(c))
    n = seg + 1
    for j in range(len(profile) - 1):
        for i in range(seg):
            f = [j * n + i, (j + 1) * n + i, (j + 1) * n + i + 1, j * n + i + 1]; faces.append(f)
            uvs.append([(i / seg * uvscale, j / len(profile)), (i / seg * uvscale, (j + 1) / len(profile)), ((i + 1) / seg * uvscale, (j + 1) / len(profile)), ((i + 1) / seg * uvscale, j / len(profile))])
    add(group, mat, verts, faces, uvs, smooth=True)


def tube(group, mat, path, r, seg=8):
    path = [Vector(p) for p in path]; verts, faces, uvs = [], [], []
    for i, p in enumerate(path):
        t = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized(); a = t.cross(Vector((0.3, .2, 1))).normalized(); b = t.cross(a)
        rr = r[i] if isinstance(r, (list, tuple)) else r
        verts += [p + (a * math.cos(2 * math.pi * k / seg) + b * math.sin(2 * math.pi * k / seg)) * rr for k in range(seg)]
    for i in range(len(path) - 1):
        for k in range(seg):
            faces.append([i * seg + k, i * seg + (k + 1) % seg, (i + 1) * seg + (k + 1) % seg, (i + 1) * seg + k]); uvs.append([(k / seg, i / 4), ((k + 1) / seg, i / 4), ((k + 1) / seg, (i + 1) / 4), (k / seg, (i + 1) / 4)])
    faces += [list(range(seg))[::-1], [len(verts) - seg + k for k in range(seg)]]; uvs += [[(0, 0)] * seg] * 2
    add(group, mat, verts, faces, uvs, smooth=True)


class Wall:
    """벽 한 면의 좌표계. s는 벽을 따라, y는 위로, d는 방 안쪽으로 잰다."""
    def __init__(self, group, axis, at, inward, a, b, doors=(), windows=()):
        self.g, self.axis, self.at, self.inward, self.a, self.b, self.doors, self.windows = group, axis, at, inward, a, b, doors, windows

    def p(self, s, y, d): return (s, y, self.at + self.inward * d) if self.axis == "x" else (self.at + self.inward * d, y, s)

    def box(self, mat, s0, s1, y0, y1, d0, d1, bevel=.006, seg=1):
        c = self.p((s0 + s1) / 2, (y0 + y1) / 2, (d0 + d1) / 2); w, h, t = abs(s1 - s0), y1 - y0, abs(d1 - d0)
        box(self.g, mat, c, (w, h, t) if self.axis == "x" else (t, h, w), bevel, seg)

    def quad(self, mat, s0, s1, y0, y1, d=0., uv=None):
        flip = (self.inward < 0) == (self.axis == "x")                                     # 방 안쪽에서 볼 때 s가 오른쪽인지
        v = [self.p(s0, y0, d), self.p(s0, y1, d), self.p(s1, y1, d), self.p(s1, y0, d)]; tu, tv = tile(mat)
        t = uv or [(s0 / tu, y0 / tv), (s0 / tu, y1 / tv), (s1 / tu, y1 / tv), (s1 / tu, y0 / tv)]
        f = [0, 1, 2, 3] if flip else [3, 2, 1, 0]
        add(self.g, mat, v, [f], [[t[i] for i in f]])

    def profile(self, mat, s0, s1, pts):
        """(안쪽 깊이, 높이) 윤곽을 벽을 따라 뽑는다."""
        flip = (self.inward < 0) == (self.axis == "x"); tu, tv = tile(mat); run = 0; off = random.random()
        for (d0, y0), (d1, y1) in zip(pts, pts[1:]):
            step = math.hypot(d1 - d0, y1 - y0); v = [self.p(s0, y0, d0), self.p(s0, y1, d1), self.p(s1, y1, d1), self.p(s1, y0, d0)]
            t = [(s0 / tu, run / tv + off), (s0 / tu, (run + step) / tv + off), (s1 / tu, (run + step) / tv + off), (s1 / tu, run / tv + off)]
            if mat in GRAIN_V: t = [(b, a) for a, b in t]                                   # 몰딩의 결은 벽을 따라간다.
            f = [0, 1, 2, 3] if flip else [3, 2, 1, 0]; add(self.g, mat, v, [f], [[t[i] for i in f]]); run += step

    def spans(self, top_only=False):
        """문을 뺀 구간."""
        edges, at = [], self.a
        for d0, d1, _ in sorted(self.doors): edges.append((at, d0 - .13)); at = d1 + .13
        return [e for e in edges + [(at, self.b)] if e[1] - e[0] > .02]

    def build(self):
        holes = [(a, b, 0, t) for a, b, t in self.doors] + list(self.windows)
        cuts = sorted({self.a, self.b, *[x for h in holes for x in h[:2]]})
        for s0, s1 in zip(cuts, cuts[1:]):                                                 # 벽지: 개구부를 뺀 사각형들
            at = .96
            for a, b, y0, y1 in sorted([h for h in holes if h[0] < s1 - .001 and h[1] > s0 + .001], key=lambda h: h[2]):
                if y0 > at: self.quad("wallpaper", s0, s1, at, y0)
                at = max(at, y1)
            if at < H - .1: self.quad("wallpaper", s0, s1, at, H - .05)
        wood = "wood_table_001"
        for s0, s1 in self.spans():
            self.quad(wood, s0, s1, 0, .97, .012)
            self.profile(wood, s0, s1, [(.012, .19), (.028, .185), (.036, .165), (.040, .15), (.040, .0)][::-1])              # 걸레받이
            self.profile(wood, s0, s1, [(.012, .915), (.028, .92), (.034, .94), (.055, .955), (.062, .97), (.062, .99), (.050, 1.0), (.0, 1.0)])   # 허리 몰딩
            n = max(1, round((s1 - s0) / .78)); w = (s1 - s0) / n
            for y0, y1 in ((.185, .27), (.835, .92)): self.box(wood, s0, s1, y0, y1, .0, .034, .005)
            for i in range(n + 1):
                x = s0 + i * w; self.box(wood, max(s0, x - .05), min(s1, x + .05), .265, .84, .0, .034, .005)
            for i in range(n):                                                             # 가운데가 솟은 판
                self.box(wood, s0 + i * w + .075, s0 + (i + 1) * w - .075, .295, .81, -.02, .030, .024)
        self.profile("dark_wood", self.a, self.b, [(.0, H - .30), (.018, H - .295), (.022, H - .27), (.022, H - .25), (.045, H - .235), (.06, H - .20), (.09, H - .16), (.13, H - .13), (.15, H - .10), (.15, H - .07), (.17, H - .06), (.17, H)])
        for a, b, t in self.doors: self.casing(a, b, 0, t)
        for w in self.windows: self.window(*w)

    def casing(self, a, b, y0, y1, w=.12):
        for s0, s1 in ((a - w, a), (b, b + w)):
            self.box("dark_wood", s0, s1, y0, y1 + .01, -.02, .045, .008); self.box("dark_wood", s0 + .025, s1 - .025, y0 + .02, y1, .03, .06, .012)
        self.box("dark_wood", a - w - .02, b + w + .02, y1, y1 + .16, -.02, .055, .008); self.box("dark_wood", a - w - .06, b + w + .06, y1 + .15, y1 + .20, -.02, .10, .014, 2)

    def window(self, a, b, y0, y1):
        g = self.g; wood = "dark_wood"
        for s0, s1 in ((a, a + .05), (b - .05, b)): self.box(wood, s0, s1, y0, y1, -.20, .01)
        self.box(wood, a, b, y1 - .05, y1, -.20, .01); self.box(wood, a - .16, b + .16, y0 - .05, y0 + .012, -.20, .11, .012, 2)
        self.casing(a, b, y0, y1)
        cols, rows = 3, 5; w, h = (b - a - .1) / cols, (y1 - y0 - .1) / rows
        for i in range(1, cols): self.box(wood, a + .05 + i * w - .012, a + .05 + i * w + .012, y0, y1 - .05, -.14, -.105, .004)
        for i in range(1, rows): self.box(wood, a + .05, b - .05, y0 + .05 + i * h - .012, y0 + .05 + i * h + .012, -.14, -.105, .004)
        t = [(0, 0), (0, 1), (1, 1), (1, 0)]
        if not ((self.inward < 0) == (self.axis == "x")): t = [(1, 0), (1, 1), (0, 1), (0, 0)]
        self.quad("rain_glass", a + .03, b - .03, y0 - .02, y1 - .03, -.125, uv=t)
        # 커튼: 주름진 벨벳과 봉
        rod_y = min(y1 + .16, 3.2); tube(g, "brass", [self.p(a - .42, rod_y, .13), self.p((a + b) / 2, rod_y, .13), self.p(b + .42, rod_y, .13)], .014, 10)
        for e in (a - .42, b + .42): lathe(g, "brass", self.p(e, rod_y - .03, .13), [(0, 0), (.022, .008), (.03, .03), (.022, .052), (0, .06)], 12)
        for side, s0, s1 in ((-1, a - .38, a + .06), (1, b - .06, b + .38)): self.curtain(side, s0, s1, .03, rod_y)

    def curtain(self, side, s0, s1, y0, y1):
        nx, ny, folds = 56, 16, 6.5; verts, faces, uvs = [], [], []; ph = random.random() * 6; flip = (self.inward < 0) == (self.axis == "x")
        for j in range(ny + 1):
            v = j / ny; y = y0 + (y1 - y0) * v; tie = math.exp(-((y - 1.15) / .28) ** 2)                      # 허리끈에서 모인다.
            mid = (s0 + s1) / 2 + side * .10 * tie; half = (s1 - s0) / 2 * (1 - .55 * tie + .10 * (1 - v))
            for i in range(nx + 1):
                u = i / nx; w = u * folds * 2 * math.pi + ph + .5 * math.sin(v * 3 + u * 5)
                verts.append(self.p(mid + (u * 2 - 1) * half, y, .13 + (.042 - .012 * tie) * math.sin(w) + .012 * math.sin(2.3 * w + v * 4)))
        n = nx + 1
        for j in range(ny):
            for i in range(nx):
                f = [j * n + i, (j + 1) * n + i, (j + 1) * n + i + 1, j * n + i + 1]; f = f if flip else f[::-1]
                faces.append(f); uvs.append([((k % n) / nx * 2.4, (k // n) / ny * 6) for k in f])
        add(self.g, "velour_velvet", verts, faces, uvs, smooth=True)
        c = self.p((s0 + s1) / 2 + side * .10, 1.15, .13); r = (s1 - s0) * .27
        ring = [(c[0] + (r * math.cos(t) if self.axis == "x" else .065 * math.cos(t)), c[1] - .03 * math.sin(t), c[2] + (.065 * math.sin(t) if self.axis == "x" else r * math.sin(t))) for t in [k * math.pi / 8 for k in range(17)]]
        tube(self.g, "gilt", ring, .012, 6)


def floor_ceiling(g, z0, z1, beams_x, beams_z):
    t = tile("herringbone_parquet")[0]; f = lambda p, i: (p[0] / t, p[2] / t); q = tile("plastered_wall_04")[0]
    add(g, "herringbone_parquet", [(-4, 0, z0), (-4, 0, z1), (4, 0, z1), (4, 0, z0)], [[0, 1, 2, 3]], uv_of=f)
    add(g, "plastered_wall_04", [(-4, H, z0), (-4, H, z1), (4, H, z1), (4, H, z0)], [[3, 2, 1, 0]], uv_of=lambda p, i: (p[0] / q, p[2] / q))
    for x in beams_x: box(g, "dark_wood", (x, H - .08, (z0 + z1) / 2), (.20, .17, z1 - z0), .018, 2)
    for z in beams_z: box(g, "dark_wood", (0, H - .075, z), (8, .15, .18), .018, 2)


def door_leaf(g, x0, x1, y0, y1, z, thick, both=True):
    wood = "dark_wood"; w = x1 - x0; box(g, wood, ((x0 + x1) / 2, (y0 + y1) / 2, z), (w, y1 - y0, thick * .55), .004)
    for sz in ((-1, 1) if both else (1,)):
        zz = z + sz * thick * .36
        for a, b in ((x0, x0 + .11), (x1 - .11, x1)): box(g, wood, ((a + b) / 2, (y0 + y1) / 2, zz), (.11, y1 - y0, thick * .3), .006)
        rows = [y0, y0 + .20, y0 + .86, y0 + .98, y1 - .62, y1 - .52, y1 - .12, y1]
        for a, b in ((rows[0], rows[1]), (rows[2], rows[3]), (rows[4], rows[5]), (rows[6], rows[7])): box(g, wood, ((x0 + x1) / 2, (a + b) / 2, zz), (w - .2, b - a, thick * .3), .006)
        for a, b in ((rows[1], rows[2]), (rows[3], rows[4]), (rows[5], rows[6])): box(g, wood, ((x0 + x1) / 2, (a + b) / 2, z + sz * thick * .30), (w - .27, b - a - .05, thick * .34), .026)


def knob(g, x, y, z, sz):
    R = Matrix.Rotation(-sz * math.pi / 2, 3, "X") if sz < 0 else Matrix.Rotation(math.pi / 2, 3, "X")
    lathe(g, "brass", (x, y, z), [(.034, 0), (.034, .006), (.014, .012), (.012, .035), (.026, .045), (.031, .06), (.024, .073), (0, .078)], 20, R)


def sconce(wall, s, y=1.95):
    """갓을 씌운 벽등. 갓은 발광 재질이다."""
    g = wall.g; wall.box("brass", s - .035, s + .035, y - .13, y + .10, 0, .018, .012, 2)
    tube(g, "brass", [wall.p(s, y - .05, .01), wall.p(s, y - .09, .07), wall.p(s, y - .07, .13), wall.p(s, y + .0, .14)], .009, 8)
    lathe(g, "brass", wall.p(s, y - .01, .14), [(0, 0), (.03, .004), (.034, .014), (.012, .02), (.012, .05)], 16)
    lathe(g, "lamp_shade", wall.p(s, y + .035, .14), [(.078, 0), (.076, .02), (.050, .145), (.048, .15)], 24)


def book(group, cell, x, y, z, w, h, d, tilt=0., atlas="books", cols=8, rows=2):
    """둥근 책등(앞면 -Z)과 종이. cell은 책등 그림의 칸 번호."""
    n = 6; u0 = (cell % cols) / cols; du = 1 / cols; v0 = 1 - (cell // cols + 1) / rows; dv = 1 / rows; R = Matrix.Rotation(tilt, 3, "Z")
    P = lambda px, py, pz: R @ Vector((px, py, pz)) + Vector((x, y, z)); arc = [(-w / 2 + w * i / n, -d / 2 - w * .16 * math.sin(math.pi * i / n)) for i in range(n + 1)]
    verts, faces, uvs = [], [], []
    def quad(a, b, c, e, t): k = len(verts); verts.extend((a, b, c, e)); faces.append([k, k + 1, k + 2, k + 3]); uvs.append(t)
    for i in range(n):
        (xa, za), (xb, zb) = arc[i], arc[i + 1]; ua, ub = u0 + du * (.02 + .96 * i / n), u0 + du * (.02 + .96 * (i + 1) / n)
        quad(P(xa, 0, za), P(xa, h, za), P(xb, h, zb), P(xb, 0, zb), [(ua, v0 + .004), (ua, v0 + dv - .004), (ub, v0 + dv - .004), (ub, v0 + .004)])
    e = [(u0 + du * .06, v0 + dv * .55), (u0 + du * .06, v0 + dv * .63), (u0 + du * .14, v0 + dv * .63), (u0 + du * .14, v0 + dv * .55)]
    quad(P(-w / 2, 0, d / 2), P(-w / 2, h, d / 2), P(-w / 2, h, -d / 2), P(-w / 2, 0, -d / 2), e); quad(P(w / 2, 0, -d / 2), P(w / 2, h, -d / 2), P(w / 2, h, d / 2), P(w / 2, 0, d / 2), e)
    add(group, atlas, verts, faces, uvs)
    t = min(.004, w * .1); q = h - .006
    add(group, "paper", [P(-w / 2 + t, q, -d / 2), P(-w / 2 + t, q, d / 2), P(w / 2 - t, q, d / 2), P(w / 2 - t, q, -d / 2)], [[0, 1, 2, 3]], [[(0, 0), (0, 1), (1, 1), (1, 0)]])


# ---- 현관홀 ----
hall = [Wall("Hall", "z", -4, 1, 0, 8.9, windows=[(1.6, 2.8, 1.05, 2.95), (7.0, 8.2, 1.05, 2.95)]), Wall("Hall", "z", 4, -1, 0, 8.9),
        Wall("Hall", "x", 0, 1, -4, 4, doors=[(-.9, .9, 2.3)], windows=[(-3.0, -2.0, 1.05, 2.95), (2.0, 3.0, 1.05, 2.95)]), Wall("Hall", "x", 8.9, -1, -4, 4, doors=[(1.4, 2.6, 2.2)])]
for w in hall: w.build()
floor_ceiling("Hall", 0, 8.9, (-1.5, 1.5), (1.5, 3.3, 5.7, 7.5))
for x0, x1 in ((-.9, -.004), (.004, .9)): door_leaf("Hall", x0, x1, .005, 2.29, .04, .08, False)
for s in (-1, 1): knob("Hall", s * .09, 1.05, .075, 1); box("Hall", "brass", (s * .09, 1.05, .078), (.05, .22, .006), .003)
for w, s in ((hall[1], 2.4), (hall[1], 7.4), (hall[3], -2.05), (hall[3], .55), (hall[0], 3.9), (hall[0], 6.1)): sconce(w, s)
for s in (-1.22, 1.22): sconce(hall[2], s)
lathe("Hall", "plastered_wall_04", (0, H - .055, 4.5), [(0, 0), (.10, .0), (.16, .012), (.30, .016), (.33, -.0), (.38, .0), (.42, .02), (.55, .03), (.58, .055)], 48)
box("Hall", "dark_wood", (2, .004, 9), (1.2, .012, .22), .003)                                    # 문지방
for x in (1.385, 2.615): box("Hall", "dark_wood", (x, 1.1, 9), (.03, 2.2, .22), .003)
box("Hall", "dark_wood", (2, 2.215, 9), (1.26, .03, .22), .003)

# 우산꽂이와 우산
lathe("Hall", "brass", (3.3, 0, 1.3), [(0, .005), (.20, .005), (.215, .02), (.20, .05), (.185, .08), (.19, .30), (.20, .52), (.215, .56), (.225, .585), (.215, .60), (.20, .59), (.185, .5), (.17, .06), (0, .05)], 36)
for i, (dx, dz, rx, rz) in enumerate(((-.07, -.08, .10, .10), (-.08, .09, -.09, .12), (.09, -.06, .08, -.13))):
    R = Matrix.Rotation(rx, 3, "X") @ Matrix.Rotation(rz, 3, "Z"); c = Vector((3.3 + dx * .5, .07, 1.3 + dz * .5)); at = lambda *p: R @ Vector(p) + c
    lathe("Hall", "umbrella", c, [(.006, .0), (.02, .06), (.042, .25), (.05, .45), (.045, .62), (.02, .70), (.008, .71)], 40, R, lambda a, t: 1 + .16 * math.sin(8 * a + 4 * t))
    hook = [at(0, .68, 0), at(0, .80, 0)] + [at(.035 - .035 * math.cos(k * math.pi / 8), .80 + .04 * math.sin(k * math.pi / 8), 0) for k in range(1, 9)] + [at(.07, .775, 0)]
    tube("Hall", "dark_wood", hook, .010, 8)

# ---- 서재 ----
study = [Wall("Study", "z", -4, 1, 9.1, 16, windows=[(11.4, 12.6, 1.05, 2.95)]), Wall("Study", "z", 4, -1, 9.1, 16, windows=[(12.9, 14.1, 1.05, 2.95)]),
         Wall("Study", "x", 9.1, 1, -4, 4, doors=[(1.4, 2.6, 2.2)]), Wall("Study", "x", 16, -1, -4, 4)]
for w in study: w.build()
floor_ceiling("Study", 9.1, 16, (-1.5, 1.5), (10.8, 12.6, 14.4))
for w, s in ((study[3], -1.7), (study[3], 2.5), (study[1], 11.2), (study[2], -.6)): sconce(w, s)

# 책상: 상판 위 0.78, 방 쪽(+X)에 서랍
wood = "wood_table_001"; box("Study", "dark_wood", (-2.9, .755, 12), (1.0, .05, 1.8), .012, 2); box("Study", "brown_leather", (-2.87, .7815, 12), (.72, .004, 1.45), .001)
for z in (11.40, 12.60):
    box("Study", wood, (-3.0, .365, z), (.70, .73, .50), .006); box("Study", wood, (-3.0, .04, z), (.76, .08, .56), .012, 2)
    for y, h in ((.62, .16), (.43, .18), (.20, .24)):
        box("Study", "dark_wood", (-2.645, y, z), (.024, h, .43), .010, 2); lathe("Study", "brass", (-2.63, y, z), [(.016, 0), (.007, .006), (.007, .016), (.015, .022), (.013, .032), (0, .035)], 14, Matrix.Rotation(-math.pi / 2, 3, "Z"))
box("Study", wood, (-3.25, .45, 12), (.03, .56, .75), .004)

# 책장: 회색 상자의 선반 높이를 그대로 쓴다. 원점은 책장 위치.
bx, bz = .4, 15.75; S = lambda x, y, z: (bx + x, y, bz + z)
box("Study", "dark_wood", S(0, 1.25, .215), (2.4, 2.5, .03), .003)
for x in (-1.2, 1.2):
    box("Study", "dark_wood", S(x, 1.25, 0), (.06, 2.5, .42), .006); box("Study", "dark_wood", S(x, 1.25, -.21), (.085, 2.5, .03), .010, 2)
for y in (.03, .75, 1.3, 1.85, 2.47): box("Study", "dark_wood", S(0, y, 0), (2.36, .05, .42), .007, 2)
box("Study", "dark_wood", S(0, .055, -.015), (2.52, .11, .46), .012, 2); box("Study", "dark_wood", S(0, 2.53, -.02), (2.56, .07, .50), .018, 2); box("Study", "dark_wood", S(0, 2.585, -.03), (2.66, .04, .54), .012, 2)
def shelf(x, end, y, low, high, lean=True):
    while x < end - .03:
        w = random.uniform(.026, .058)
        if x + w > end: break
        book("Study", random.randrange(16), bx + x + w / 2, y, bz - .015 + random.uniform(-.012, .012), w, random.uniform(low, high), .23); x += w + .0015
        if lean and random.random() < .035: x += random.uniform(.03, .09)
shelf(-1.15, 1.15, .115, .36, .52); shelf(-1.15, 1.15, 1.877, .30, .46); shelf(-1.15, -.55, 1.327, .32, .44, False); shelf(.55, 1.15, 1.327, .32, .44, False); shelf(-1.15, -.62, .777, .28, .42); shelf(.95, 1.15, .777, .3, .42, False)
box("Study", "dark_wood", S(0, .895, .02), (1.06, .03, .33), .003); box("Study", "velour_velvet", S(0, .9105, .02), (1.02, .004, .30), .001)
for x in (-.54, .54): box("Study", "dark_wood", S(x, 1.025, .015), (.03, .5, .34), .003)
box("Study", "dark_wood", S(0, .835, -.165), (1.1, .12, .04), .005)
for y in (.82,): box("Study", "dark_wood", S(0, .80, .0), (1.1, .05, .34), .003)

# ---- 움직이는 부품 (원점 기준) ----
door_leaf("Part_StudyDoor", .01, 1.19, .01, 2.195, 0, .08)
box("Part_StudyDoor", "brass", (.6, 1.65, -.045), (.34, .15, .008), .003); box("Part_StudyDoor", "brass", (1.10, 1.05, -.043), (.05, .20, .006), .003); box("Part_StudyDoor", "iron", (1.10, 1.05, -.047), (.018, .03, .004), .001)
box("Part_SecretPanel", "dark_wood", (0, 0, 0), (1.1, .5, .022), .003); box("Part_SecretPanel", "dark_wood", (0, 0, -.012), (.98, .38, .020), .016)
for y in (-.215, .215): box("Part_SecretPanel", "dark_wood", (0, y, -.012), (1.1, .05, .016), .005)
for x in (-.525, .525): box("Part_SecretPanel", "dark_wood", (x, 0, -.012), (.05, .5, .016), .005)
for i in range(4): book(f"Part_Season{i}", i, 0, -.225, 0, .2, .45, .28, atlas="season", cols=4, rows=1)

def flat(group, mat, outline, z, thick):
    """윤곽(왼쪽 절반, 아래에서 위로)을 좌우 대칭으로 뽑은 얇은 판. 앞면은 -Z."""
    left = [(-x, y) for x, y in outline]; right = [(x, y) for x, y in outline]; n = len(outline); verts = [(x, y, z - thick) for x, y in left + right] + [(x, y, z) for x, y in left + right]; faces = []
    for i in range(n - 1):
        faces.append([i, i + 1, n + i + 1, n + i]); faces.append([i, 2 * n + i, 2 * n + i + 1, i + 1]); faces.append([n + i + 1, 3 * n + i + 1, 3 * n + i, n + i])
    add(group, mat, verts, faces, [[(verts[k][0], verts[k][1]) for k in f] for f in faces])
def hand(group, mat, length, w, z, thick, spade):
    k = length; o = [(w * .7, -k * .16), (w * 1.1, -k * .10), (w * .55, -k * .03)]
    o += [(w * 1.5, -w * .9), (w * 1.75, 0), (w * 1.5, w * .9), (w * .55, w * 1.7)]
    o += [(w * .45, k * (.60 if spade else .74)), (w * (1.9 if spade else 1.15), k * (.74 if spade else .82)), (w * (1.5 if spade else .85), k * (.82 if spade else .87)), (w * .35, k * .92), (.0002, k)]
    flat(group, mat, o, z, thick)
# 문자판 반지름 0.16에 맞춘 바늘
hand("Part_HourHand", "iron", .085, .0052, -.004, .0018, True); hand("Part_MinuteHand", "iron", .132, .0036, -.008, .0018, False)
lathe("Part_MinuteHand", "brass", (0, 0, -.0095), [(.007, 0), (.006, .003), (0, .004)], 16, Matrix.Rotation(-math.pi / 2, 3, "X"))
hand("Part_PickupHand", "brass", .56, .017, .004, .008, False)

def key():
    g = "Part_Key"; tube(g, "brass", [(-.035 + .035 * math.cos(t) - .06, .035 * math.sin(t), 0) for t in [k * math.pi / 10 for k in range(21)]], .007, 8)
    tube(g, "brass", [(-.062, 0, 0), (0, 0, 0), (.105, 0, 0)], .0075, 10); lathe(g, "brass", (-.045, 0, 0), [(.0075, 0), (.013, .004), (.013, .010), (.0075, .014)], 14, Matrix.Rotation(-math.pi / 2, 3, "Z"))
    for x, h in ((.070, .032), (.092, .040)): box(g, "brass", (x, -h / 2, 0), (.014, h, .007), .0015)
key()
g = "Part_Crank"; tube(g, "iron", [(-.12, 0, 0), (0, 0, 0), (.12, 0, 0)], [.018, .014, .016], 12); lathe(g, "iron", (-.12, -.025, 0), [(0, 0), (.03, 0), (.032, .01), (.032, .045), (.03, .055), (0, .055)], 20)
lathe(g, "dark_wood", (.12, .01, 0), [(.010, 0), (.018, .01), (.024, .05), (.020, .10), (.024, .125), (.015, .14), (0, .142)], 18)
n = 48; add("Part_Dial", "dial", [(0, 0, 0)] + [(.16 * math.sin(2 * math.pi * i / n), .16 * math.cos(2 * math.pi * i / n), 0) for i in range(n)], [[0, 1 + i, 1 + (i + 1) % n] for i in range(n)], uv_of=lambda p, i: (.5 + p[0] / .16 * .485, .5 + p[1] / .16 * .485))
ring = [(.158, .004), (.162, .010), (.170, .010), (.176, .004), (.178, -.004)]; lathe("Part_Dial", "brass", (0, 0, 0), ring, 48, Matrix.Rotation(-math.pi / 2, 3, "X"))
# 펼친 일기장: 표지 0.6×0.4
box("Part_Diary", "brown_leather", (0, 0, .012), (.62, .42, .012), .004)
nx = 24; prof = [(-.29 + .58 * i / nx, -.012 - .016 * abs(math.sin(math.pi * i / nx * 2)) ** .6) for i in range(nx + 1)]; verts = [(x, y, z) for x, z in prof for y in (-.195, .195)]
add("Part_Diary", "diary", verts, [[2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2] for i in range(nx)], uv_of=lambda p, i: ((p[0] + .29) / .58, (p[1] + .195) / .39), smooth=True)
for y in (-.195, .195): add("Part_Diary", "paper", [(x, y, z) for x, z in prof] + [(x, y, .006) for x, _ in prof], [[i, i + 1, nx + 2 + i, nx + 1 + i] if y < 0 else [nx + 1 + i, nx + 2 + i, i + 1, i] for i in range(nx)], uv_of=lambda p, i: (p[0], p[2]))
add("Part_Canvas", "photo", [(-.5, -.5, 0), (-.5, .5, 0), (.5, .5, 0), (.5, -.5, 0)], [[0, 1, 2, 3]], [[(0, 0), (0, 1), (1, 1), (1, 0)]])

e = .012; add("Part_Rug", "rug", [(-1.3, e, -2.5), (-1.3, e, 2.5), (1.3, e, 2.5), (1.3, e, -2.5)], [[0, 1, 2, 3]], [[(0, 0), (0, 1), (1, 1), (1, 0)]])
for (ax, az), (bx_, bz_) in (((-1.3, -2.5), (1.3, -2.5)), ((1.3, -2.5), (1.3, 2.5)), ((1.3, 2.5), (-1.3, 2.5)), ((-1.3, 2.5), (-1.3, -2.5))):
    add("Part_Rug", "rug", [(ax, 0, az), (ax, e, az), (bx_, e, bz_), (bx_, 0, bz_)], [[0, 1, 2, 3]], [[(.01, .01), (.01, .02), (.02, .02), (.02, .01)]])

# ---- 내보내기 ----
files = {}
for (group, mat), m in groups.items():
    me = bpy.data.meshes.new(f"{group}_{mat}"); m.b.normal_update(); m.b.to_mesh(me); me.materials.append(material(mat))
    o = bpy.data.objects.new(f"{group}_{mat}", me); bpy.context.collection.objects.link(o); files.setdefault(group if not group.startswith("Part_") else "Parts", {}).setdefault(group, []).append(o)
for name, sets in files.items():
    bpy.ops.object.select_all(action="DESELECT"); total = 0
    for group, objs in sets.items():
        if name == "Parts" and len(objs) > 1:
            bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in objs]; bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join(); objs[:] = [objs[0]]
        if name == "Parts": objs[0].name = group[5:]
    bpy.ops.object.select_all(action="DESELECT")
    for objs in sets.values():
        for o in objs: o.select_set(True); o.data.calc_loop_triangles(); total += len(o.data.loop_triangles)
    bpy.ops.export_scene.fbx(filepath=str(out / f"Mansion_{name}.fbx"), use_selection=True, bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", path_mode="STRIP", apply_scale_options="FBX_SCALE_ALL", bake_anim=False)
    print(f"BUILT {name} 삼각형 {total}", {o.name: len(o.data.loop_triangles) for objs in sets.values() for o in objs})
