"""맵 2의 주방과 부품을 만든다. 1cm를 0.3m로 키운 세계라서 숫자가 크다.

  blender -b --factory-startup --python tools/blender/build_kitchen.py -- <출력 폴더>

방: x -54~54, z -45~45, y 0~72. 조리대는 북쪽 벽(윗면 y=27), 베란다는 동쪽 문 밖, 이모의 실험대는 서쪽(윗면 y=22).
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
from kit import *

TILE.update({"oak_wood_planks": 13, "long_white_tiles": 18, "plaster": 16, "terracotta_floor_tiles": 27, "farm_soil": 5, "rough_linen": 6, "cabinet": 10, "white_paint": 8, "steel": 3, "brass": 3, "ceramic": 4, "grain": 1.2, "sugar": 1.2, "yarn": 1.6, "brushed": 3,
             "robot_body": 3, "robot_dark": 3, "rubber": 2, "red_shell": 2, "black_gloss": 2, "cork": 1.5, "cream": 3, "denim": 2, "skin": 1, "hair": 1, "leaf": 1, "wax": 1})
X90, Z90 = Matrix.Rotation(math.pi / 2, 3, "X"), Matrix.Rotation(math.pi / 2, 3, "Z")
random.seed(30)


def rect(g, mat, corners, uv):
    """네 꼭짓점(안쪽에서 볼 때 왼쪽 아래부터 시계 방향)의 넓은 면."""
    add(g, mat, corners, [[0, 1, 2, 3]], [uv])


def wall(g, mat, axis, at, a, b, y0, y1, inward, cells=4):
    t = tile(mat); n = max(1, round((b - a) / 12)); m = max(1, round((y1 - y0) / 12)); flip = (inward < 0) == (axis == "x")
    P = lambda s, y: (s, y, at) if axis == "x" else (at, y, s)
    for i in range(n):
        for j in range(m):
            s0, s1, h0, h1 = a + (b - a) * i / n, a + (b - a) * (i + 1) / n, y0 + (y1 - y0) * j / m, y0 + (y1 - y0) * (j + 1) / m
            v = [P(s0, h0), P(s0, h1), P(s1, h1), P(s1, h0)]; uv = [(s0 / t[0], h0 / t[1]), (s0 / t[0], h1 / t[1]), (s1 / t[0], h1 / t[1]), (s1 / t[0], h0 / t[1])]
            add(g, mat, v, [[0, 1, 2, 3] if flip else [3, 2, 1, 0]], [uv if flip else uv[::-1]])


def frame(g, mat, x, z0, z1, y0, y1, w=2.2, d=2.4, sill=False):
    """동쪽 벽(x)의 문틀이나 창틀."""
    for z in (z0 - w / 2 + .2, z1 + w / 2 - .2): box(g, mat, (x, (y0 + y1) / 2, z), (d, y1 - y0 + w * 2 - .4, w), .15, 2)
    box(g, mat, (x, y1 + w / 2 - .2, (z0 + z1) / 2), (d, w, z1 - z0 + .4), .15, 2)
    if sill: box(g, mat, (x - .8, y0 - w / 2 + .2, (z0 + z1) / 2), (d + 2.4, w, z1 - z0 + 5), .25, 2)


def shell():
    g = "Shell"
    t = 24.; uv = lambda p, i: ((p[0] - 27) / t + .003, (p[2] + 22) / t + .07)      # 체크무늬 한 칸이 6m이고 로봇의 판과 맞는다.
    xs, zs = [-54 + 9 * i for i in range(13)], [-45 + 9 * i for i in range(11)]
    add(g, "floor_tiles_06", [(x, 0, z) for z in zs for x in xs], [[j * 13 + i, (j + 1) * 13 + i, (j + 1) * 13 + i + 1, j * 13 + i + 1] for j in range(10) for i in range(12)], uv_of=uv)
    q = tile("plaster")[0]; add(g, "plaster", [(-54, 72, -45), (-54, 72, 45), (54, 72, 45), (54, 72, -45)], [[3, 2, 1, 0]], uv_of=lambda p, i: (p[0] / q, p[2] / q))
    wall(g, "long_white_tiles", "x", 45, -54, 54, 27, 48, -1); wall(g, "plaster", "x", 45, -54, 54, 48, 72, -1)
    wall(g, "plaster", "x", -45, -54, 54, 0, 72, 1); wall(g, "plaster", "z", -54, -45, 45, 0, 72, 1)
    for a, b, y0, y1 in ((-45, -20, 0, 72), (-20, 10, 60, 72), (10, 14, 0, 72), (14, 38, 0, 38), (14, 38, 66, 72), (38, 45, 0, 72)): wall(g, "plaster", "z", 54, a, b, y0, y1, -1)
    # 문과 창의 두께
    for a, b, y0, y1 in ((-20, 10, 0, 60), (14, 38, 38, 66)):
        for z in (a, b): box(g, "white_paint", (56, (y0 + y1) / 2, z + (-.5 if z == a else .5)), (4.2, y1 - y0, 1), .05)
        box(g, "white_paint", (56, y1 + .5, (a + b) / 2), (4.2, 1, b - a), .05)
    box(g, "white_paint", (56, 37.5, 26), (4.2, 1, 24), .05); box(g, "steel", (56, -.02, -5), (4.4, .12, 30), .04)
    frame(g, "white_paint", 53.6, -20, 10, 0, 60); frame(g, "white_paint", 53.6, 14, 38, 38, 66, sill=True)
    for z in (22, 30): box(g, "white_paint", (56, 52, z), (1.4, 28, 1.2), .15)
    box(g, "white_paint", (56, 52, 26), (1.4, 1.2, 24), .15)
    box(g, "white_paint", (57, 30, 5.2), (1.6, 60, 9.4), .2, 2)                                                    # 열린 미닫이문
    for axis, at, inward, a, b in (("x", -45, 1, -54, 54), ("z", -54, 1, -45, 27), ("z", 54, -1, -45, -22), ("z", 54, -1, 12, 27)):
        c = ((a + b) / 2, 1.5, at + inward * .35); s = (b - a, 3, .7); box(g, "white_paint", c if axis == "x" else (c[2], c[1], c[0]), s if axis == "x" else (s[2], s[1], s[0]), .2, 2)
    # 아래 수납장과 조리대
    box(g, "cabinet_dark", (0, 1.5, 36.5), (108, 3, 17), 0); box(g, "cabinet", (0, 14.4, 36.6), (108, 22.8, 16.8), 0)
    for i in range(6):
        x = -45 + 18 * i
        for y0, y1 in ((3.4, 19.4), (19.9, 25.6)):
            box(g, "cabinet", (x, (y0 + y1) / 2, 27.9), (17.5, y1 - y0, .8), .12, 2)
            box(g, "cabinet", (x, (y0 + y1) / 2, 27.55), (13.6, y1 - y0 - 3.4, .5), .3, 2)
        for y in (22.7, 17.4): tube(g, "brass", [(x - 2.4, y, 27.4), (x - 2.4, y, 26.5), (x + 2.4, y, 26.5), (x + 2.4, y, 27.4)], .22, 8)
    # 위 수납장
    for x0, n in ((-54, 2), (26, 2)):
        w = 14; box(g, "cabinet", (x0 + w * n / 2, 59.5, 39.7), (w * n, 25, 10.6), .05)
        for i in range(n):
            box(g, "cabinet", (x0 + w * (i + .5), 59.5, 34.2), (w - .5, 24.4, .8), .12, 2); box(g, "cabinet", (x0 + w * (i + .5), 59.5, 33.85), (w - 4, 20.4, .5), .3, 2)
            lathe(g, "brass", (x0 + w * (i + .5) + (4.6 if i == 0 else -4.6), 50.5, 33.8), [(.5, 0), (.3, .4), (.7, .8), (.6, 1.3), (0, 1.5)], 14, Matrix.Rotation(-math.pi / 2, 3, "X"))
    # 냉장고
    box(g, "fridge", (-44, 27, -37), (18, 54, 16), .8, 3); box(g, "fridge", (-44, 37, -28.6), (17.6, 33, 1.4), .5, 3); box(g, "fridge", (-44, 10.2, -28.6), (17.6, 18.6, 1.4), .5, 3)
    for y0, y1 in ((23, 44), (6, 17)): tube(g, "steel", [(-37.4, y0, -28), (-37.4, y0, -26.6), (-37.4, y1, -26.6), (-37.4, y1, -28)], .4, 10)
    # 천장 등
    tube(g, "robot_dark", [(4, 72, -8), (4, 60, -8)], .14, 6); lathe(g, "enamel_green", (4, 54, -8), [(7.4, 0), (7.2, .3), (5.2, 3.2), (2.2, 5.2), (1.0, 6.0), (.6, 7), (0, 7)], 36); lathe(g, "lamp_white", (4, 53.4, -8), [(0, 0), (1.6, .4), (2.2, 1.8), (1.4, 3.2), (.7, 4.4)], 20)
    # 벽시계 테
    lathe(g, "clock_rim", (0, 60, 44.95), [(5.2, 0), (5.25, .8), (5.0, 1.15), (4.7, 1.1), (4.65, .55), (4.65, 0)], 48, Matrix.Rotation(-math.pi / 2, 3, "X"))


def counter():
    g = "Counter"
    box(g, "oak_wood_planks", (0, 26.4, 35.6), (108, 1.2, 18.8), .18, 3)
    # 리넨 행주: 물결 모양으로 구겨진 천
    n, m = 44, 26; v = []
    for j in range(m + 1):
        for i in range(n + 1):
            x, z = 17.2 + 8.6 * i / n, 29.6 + 5.2 * j / m; v.append((x + .15 * math.sin(z * 2), 27.04 + .16 * abs(math.sin(x * 1.1 + .5 * math.sin(z * .9))) ** 2 + .06 * math.sin(z * 2.3 + x), z))
    add(g, "rough_linen", v, [[j * (n + 1) + i, (j + 1) * (n + 1) + i, (j + 1) * (n + 1) + i + 1, j * (n + 1) + i + 1] for j in range(m) for i in range(n)], uv_of=lambda p, i: (p[0] / 3, p[2] / 3), smooth=True)
    # 저울: 받침, 기둥, 눈금
    lathe(g, "brass", (3, 27, 40), [(3.0, 0), (3.0, .25), (2.7, .45), (1.2, .7), (.55, 1.1), (.42, 1.6), (.36, 4), (.36, 7.2), (.6, 7.6), (.36, 7.9), (.3, 8.9), (.55, 9.3), (.0, 9.8)], 36)
    # 포크 사다리: 접시 쪽으로 기대 세운 포크
    fork(g, (-1.2, 27, 32.6), (-1.9, 31.35, 38.5))
    # 흩어진 부스러기
    for _ in range(46):
        x, z, r = random.uniform(-1, 25), random.uniform(28.4, 43.5), random.uniform(.04, .16); ball(g, "crumb", (x, 27 + r * .6, z), (r, r * .7, r * random.uniform(.6, 1)), Matrix.Rotation(random.random() * 6, 3, "Y"), 7, 5)


def fork(g, a, b):
    a, b = Vector(a), Vector(b); up = (b - a).normalized(); L = (b - a).length; side = Vector((0, 1, 0)).cross(up).normalized(); out = side.cross(up); R = Matrix((side, up, out)).transposed()
    P = lambda x, y, z=0: a + R @ Vector((x, y, z))
    for i in range(4):
        x = -.54 + .36 * i; tube(g, "steel", [P(x, L * .02), P(x, L * .2), P(x, L * .42)], [.05, .085, .10], 8)
    for i in range(9): y = L * (.1 + .095 * i); tube(g, "thread", [P(-.66, y, .09), P(.66, y, .09)], .06, 6)                       # 실로 묶은 이쑤시개 발판
    for x in (-.62, .62): tube(g, "oak_wood_planks", [P(x, 0), P(x, L)], .08, 6)


def shelf():
    """조리대 위에 선 양념 선반. 아래 판(윗면 y=31.2)이 걷는 자리다."""
    g = "Shelf"; w = "oak_wood_planks"
    box(g, w, (-22.4, 36.6, 41.6), (.7, 19.2, 6.4), .12, 2)
    for y0, y1 in ((27, 31.1), (38.2, 46.2)): box(g, w, (-3.75, (y0 + y1) / 2, 41.6), (.7, y1 - y0, 6.4), .12, 2)   # 저울 쪽은 드나들 수 있게 뚫려 있다.
    box(g, w, (-3.75, 34.6, 44.4), (.7, 7.4, .7), .08)
    for y in (31.2, 38.8, 45.6): box(g, w, (-13.1, y - .35, 41.6), (18, .7, 6.2), .1, 2)
    box(g, w, (-13.1, 36.5, 44.7), (18.6, 18.6, .3), .05)
    for y in (39.9, 46.6): tube(g, "brass", [(-22, y, 38.7), (-13, y, 38.7), (-4.1, y, 38.7)], .16, 8)
    # 위 칸의 병들
    for x, r, h, m in ((-20, 1.3, 4.2, "ceramic"), (-17, 1.0, 5.0, "enamel_green"), (-14, 1.35, 3.8, "ceramic"), (-10.6, 1.1, 4.6, "red_enamel"), (-7.4, 1.4, 4.0, "ceramic")):
        lathe(g, m, (x, 38.8, 42), [(0, 0), (r * .92, 0), (r, .3), (r, h * .72), (r * .7, h * .84), (r * .66, h)], 26); lathe(g, "cork", (x, 38.8 + h, 42), [(r * .6, -.2), (r * .6, .5), (r * .5, .6), (0, .6)], 18)
    tube(g, "steel", [(-21.6, 32.2, 39), (-21.6, 32.6, 38.2), (-21.6, 31.9, 37.8)], .12, 6)


def floor_zone():
    g = "Floor"
    # 높은 의자: 네 다리 중 둘이 로봇의 판을 막는다.
    top = [(33.4, -8.4), (38.6, -11.6), (37.6, -7.4), (34.4, -12.6)]; foot = [(30, -7), (42, -13), (39, -4), (33, -16)]
    for (tx, tz), (fx, fz) in zip(top, foot):
        tube(g, "red_paint", [(fx, .1, fz), (fx * .75 + tx * .25, 6, fz * .75 + tz * .25), (tx, 23.6, tz)], [.62, .72, .9], 14); lathe(g, "rubber", (fx, 0, fz), [(.8, 0), (.82, .5), (.7, .8)], 16)
    lathe(g, "red_paint", (36, 23.4, -10), [(0, 0), (6.6, 0), (7.0, .4), (7.0, 1.0), (6.6, 1.4), (4, 1.25), (0, 1.1)], 40)
    # 바닥에 떨어진 것들
    for x, z, c in ((13, -3, "button_blue"), (47, 5, "button_red")):
        R = Matrix.Rotation(.0, 3, "X"); lathe(g, c, (x, 0, z), [(1.35, 0), (1.5, .12), (1.5, .3), (1.3, .4), (1.05, .28), (0, .28)], 30, R)
        for dx, dz in ((-.35, -.35), (.35, -.35), (-.35, .35), (.35, .35)): lathe(g, "robot_dark", (x + dx, .285, z + dz), [(.17, 0), (0, .01)], 10)
    for x, z, a in ((20, 4, 0.4), (11.4, -14, 1.3)):                                                           # 병뚜껑
        n = 21; lathe(g, "red_enamel" if x > 15 else "brass", (x, 0, z), [(1.7, 0), (1.6, .35), (1.35, .75), (1.1, .84), (0, .84)], n * 4, None, lambda q, h: 1 + (.045 * math.cos(q * n) * (1 - h)))
    for i, (x, z) in enumerate(((17, -20), (24, 5.5), (50, -26), (14.6, 3.4))): dust(g, (x, .0, z), 1.0 + .25 * (i % 3))
    for _ in range(40):
        x, z, r = random.uniform(9, 52), random.uniform(-28, 9), random.uniform(.04, .13)
        ball(g, "crumb", (x, r * .6, z), (r, r * .7, r), None, 6, 4)
    # 연필
    pencil(g, (9.5, .5, -9), (16.4, .5, -17.5))
    # 이모의 리모컨 받침: 카드가 놓이는 판
    box(g, "robot_body", (39, .18, -25.4), (23.4, .36, 3.6), .15, 2); box(g, "robot_dark", (39, .37, -25.4), (22.6, .06, 2.9), .02)


def pencil(g, a, b):
    a, b = Vector(a), Vector(b); d = (b - a).normalized(); tube6 = lambda m, p, q, r0, r1: tube(g, m, [p, q], [r0, r1], 6)
    L = (b - a).length; tube6("pencil_yellow", a, a + d * L * .86, .5, .5); tube(g, "pencil_wood", [a + d * L * .86, a + d * L * .97], [.5, .12], 14); tube(g, "robot_dark", [a + d * L * .965, b], [.13, .02], 8); tube(g, "steel", [a - d * .9, a], .53, 14); tube(g, "eraser", [a - d * 1.9, a - d * .9], .5, 14)


def dust(g, c, r):
    """먼지 뭉치: 가는 실이 엉킨 모양."""
    for k in range(9):
        p = Vector(c) + Vector((0, r * .55, 0)); path = []; a = Vector((random.gauss(0, 1), random.gauss(0, 1), random.gauss(0, 1))).normalized(); b = a.cross(Vector((.3, .8, .5))).normalized()
        for i in range(12): t = i * .8 + k; path.append(p + (a * math.cos(t) + b * math.sin(t * 1.1) + a.cross(b) * .5 * math.sin(t * .7)) * r * (.35 + .5 * random.random() ** 2) * Vector((1, .6, 1)).length / 1.5)
        tube(g, "dust_grey", [(q.x, max(.05, q.y), q.z) for q in path], .045, 4)


def pot(g, x, z, r, h, mat="terracotta", soil=True, y=0.):
    lathe(g, mat, (x, y, z), [(r * .68, 0), (r * .72, .05 * h), (r * .92, h * .74), (r * 1.06, h * .75), (r * 1.10, h * .96), (r * 1.04, h), (r * .94, h), (r * .90, h * .86), (0, h * .86)], 36)
    if soil: lathe(g, "farm_soil", (x, y + h * .86, z), [(r * .9, 0), (r * .5, .12), (0, .16)], 24)


def smooth(points, n=3):
    """lathe 옆선의 꺾인 곳을 캣멀롬 곡선으로 둥글린다. 가까이서 보는 둥근 열매에 쓴다."""
    p, out = [points[0], *points, points[-1]], []
    for i in range(1, len(p) - 2):
        for k in range(n):
            t = k / n
            out.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)
                             for a, b, c, d in zip(*p[i - 1:i + 3])))
    return [(max(r, 0.), h) for r, h in out] + [points[-1]]


def leaf(g, base, tip, w, bend=.3, mat="leaf"):
    base, tip = Vector(base), Vector(tip); d = tip - base; side = d.cross(Vector((0, 1, 0))).normalized() * w; up = side.cross(d).normalized(); up = up if up.y > 0 else -up; v = []; n = 7
    for i in range(n + 1):
        t = i / n; k = math.sin(math.pi * min(1, .06 + t * .94)) ** .75 * (1 - .15 * t); c = base + d * t + up * d.length * bend * math.sin(math.pi * t) * .5
        v += [c - side * k + up * w * .22 * k, c, c + side * k + up * w * .22 * k]
    f, uv = [], []
    for i in range(n):
        for s in (0, 1): a = i * 3 + s; f.append([a, a + 3, a + 4, a + 1]); uv.append([(s * .5, i / n), (s * .5, (i + 1) / n), (s * .5 + .5, (i + 1) / n), (s * .5 + .5, i / n)])
    add(g, mat, v, f, uv, smooth=True); add(g, mat, v, [q[::-1] for q in f], [q[::-1] for q in uv], smooth=True)


def veranda():
    g = "Veranda"; floor(g, "terracotta_floor_tiles", 58, 92, -34, 20, 0, 6)
    # 난간: 낮은 턱과 살, 손잡이
    for (x0, z0, x1, z1) in ((91, -34, 91, 20), (58, -33.5, 91, -33.5), (58, 19.5, 91, 19.5)):
        L = math.hypot(x1 - x0, z1 - z0); along = (x1 - x0) / L, (z1 - z0) / L; s = lambda y, h, w: ((x1 - x0) or w, h, (z1 - z0) or w)
        box(g, "plaster_out", ((x0 + x1) / 2, 1.5, (z0 + z1) / 2), s(0, 3, 2.2), .15, 2); box(g, "white_paint", ((x0 + x1) / 2, 31, (z0 + z1) / 2), s(0, 1.4, 2), .3, 2)
        for i in range(int(L / 4.5) + 1): x, z = x0 + along[0] * i * 4.5, z0 + along[1] * i * 4.5; box(g, "white_paint", (x, 16.6, z), (.8, 28, .8), .1)
    wall(g, "plaster_out", "z", 58, -34, -20, 0, 80, 1); wall(g, "plaster_out", "z", 58, 10, 20, 0, 80, 1); wall(g, "plaster_out", "z", 58, -20, 10, 60, 80, 1)
    # 화분들. 가운데 셋은 햇빛을 가린다.
    pot(g, 65.6, -12, 1.5, 2.6); pot(g, 86, 8, 5, 8); pot(g, 86.5, -24, 4.5, 7.5); pot(g, 73, 12, 3.4, 5.4); pot(g, 80, 14.5, 2.6, 4); pot(g, 62.5, 14, 3, 5, "enamel_green"); pot(g, 76, -28, 3.6, 5.6); pot(g, 63, -29, 3.0, 4.6, "ceramic")
    for (x, z, y, r, n, h) in ((86, 8, 7, 7.5, 22, 13), (86.5, -24, 6.4, 6.5, 18, 11), (73, 12, 4.6, 4.6, 16, 8), (62.5, 14, 4.2, 4.2, 14, 8), (76, -28, 4.7, 5, 16, 9), (65.6, -12, 2.2, 1.9, 9, 2.6)):
        for i in range(n):
            a = i * 2.4 + random.random() * .4; q = (i + 1) / n; L = r * (.45 + .55 * q); hh = h * (1.05 - .75 * q); b = (x + math.sin(a) * .25 * r * .3, y, z + math.cos(a) * .25 * r * .3); m = (x + math.sin(a) * L * .45, y + hh * .75, z + math.cos(a) * L * .45)
            tube(g, "stem", [b, ((b[0] + m[0]) / 2, y + hh * .45, (b[2] + m[2]) / 2), m], [.13, .10, .07], 5); leaf(g, m, (x + math.sin(a) * L, y + hh * .62, z + math.cos(a) * L), L * .22, .35)
    # 호스와 물뿌리개
    tube(g, "hose", [(80 + math.cos(t) * (4 - .12 * t), .5 + .05 * t, 3 + math.sin(t) * (4 - .12 * t)) for t in [k * .28 for k in range(64)]], .5, 10)
    # 조약돌
    for _ in range(26): x, z, r = random.uniform(60, 89), random.uniform(-31, 17), random.uniform(.12, .42); ball(g, "pebble", (x, r * .4, z), (r, r * .55, r * .8), Matrix.Rotation(random.random() * 6, 3, "Y"), 10, 7)
    # 숟가락을 꽂는 화분과 꽃 화분
    for x, z in ((70, -12), (70, -3), (61, -3)): pot(g, x, z, .95, 1.0)
    pot(g, 61, -12, 1.05, .95, "ceramic")


def bench():
    """이모의 실험대. 윗면 y=22."""
    g = "Bench"; w = "oak_wood_planks"; box(g, w, (-33, 21.3, -3), (27, 1.4, 23), .2, 3)
    for x in (-45, -21):
        for z in (-12.8, 6.8): box(g, w, (x, 10.4, z), (2, 20.6, 2), .2, 2)
    box(g, w, (-33, 19, 6.8), (22, 3.2, .8), .1); box(g, w, (-33, 19, -12.8), (22, 3.2, .8), .1)
    # 실험 장치: 삼발이와 알코올램프
    c = (-34, 22, -1)
    for k in range(3): a = k * 2 * math.pi / 3 + .5; tube(g, "steel", [(c[0] + math.sin(a) * 1.7, 22, c[2] + math.cos(a) * 1.7), (c[0] + math.sin(a) * 1.15, 24.3, c[2] + math.cos(a) * 1.15)], .08, 8)
    tube(g, "steel", [(c[0] + math.sin(t) * 1.2, 24.32, c[2] + math.cos(t) * 1.2) for t in [k * math.pi / 14 for k in range(29)]], .09, 8)
    lathe(g, "glass_blue", c, [(0, 0), (.85, 0), (.95, .25), (.8, .7), (.36, 1.0), (.34, 1.15)], 26); lathe(g, "steel", (c[0], 23.12, c[2]), [(.4, 0), (.4, .18), (.16, .22), (.16, .34)], 18); lathe(g, "flame", (c[0], 23.42, c[2]), [(.06, 0), (.16, .14), (.12, .34), (0, .66)], 12)
    # 병 받침대
    box(g, w, (-34, 22.25, -4.2), (9.4, .5, 2.4), .08, 2)
    # 책 더미와 공책
    for i, (y, ww, d, h, m, t) in enumerate(((22, 9, 6.6, 1.5, "book_blue", .05), (23.5, 8.4, 6.2, 1.1, "book_red", -.08), (24.6, 7.6, 5.8, 1.3, "book_green", .12))):
        R = Matrix.Rotation(t, 3, "Y"); box(g, m, (-41, y + .06, 5), (ww, .12, d), .03, 1, R); box(g, m, (-41, y + h - .06, 5), (ww, .12, d), .03, 1, R); box(g, "pages", (-41, y + h / 2, 5), (ww - .35, h - .2, d - .35), .02, 1, R); box(g, m, tuple(Vector((-41, y + h / 2, 5)) + R @ Vector((0, 0, -d / 2 + .05))), (ww, h, .14), .05, 2, R)
    pencil(g, (-29.5, 22.5, -11.5), (-22, 22.5, -8.4))
    # 골무
    lathe(g, "thimble", (-27.4, 22, 3.6), [(1.22, 0), (1.26, .1), (1.18, .18), (1.05, 1.5), (.92, 2.2), (.6, 2.55), (0, 2.65)], 36)
    # 단추 의자와 실패 탁자: 이모가 살던 흔적
    lathe(g, w, (-25, 22, 6), [(1.1, 0), (1.1, .22), (.6, .32), (.6, 1.5), (1.1, 1.6), (1.1, 1.82), (0, 1.82)], 26); lathe(g, "yarn", (-25, 22.32, 6), [(.62, 0), (.92, .15), (.95, .6), (.92, 1.05), (.62, 1.2)], 26); lathe(g, "button_blue", (-23, 22, 4.2), [(.7, 0), (.76, .08), (.76, .3), (.6, .36), (0, .3)], 22)
    tube(g, "steel", [(-24.9, 23.95, 5.6), (-24.9, 24.0, 6.2)], .05, 6)
    for _ in range(18): x, z, r = random.uniform(-45, -21), random.uniform(-13, 7), random.uniform(.04, .1); ball(g, "sugar", (x, 22 + r * .7, z), r, None, 6, 4)


def parts():
    P = lambda n: "Part_" + n
    # 양팔저울
    g = P("Beam"); tube(g, "brass", [(-5, 0, 0), (-2.5, .30, 0), (0, .42, 0), (2.5, .30, 0), (5, 0, 0)], [.13, .2, .26, .2, .13], 10); ball(g, "brass", (0, .2, 0), .5); box(g, "brass", (0, -.9, -.1), (.12, 1.6, .06), .02)
    for s in (-1, 1): tube(g, "brass", [(s * 5 + .22 * math.sin(t), .1 + .22 * math.cos(t), 0) for t in [k * math.pi / 8 for k in range(17)]], .06, 6)
    g = P("Pan"); lathe(g, "brass", (0, -.12, 0), [(0, -.18), (1.0, -.14), (1.62, .02), (1.75, .22), (1.70, .24), (1.56, .10), (1.0, 0), (0, 0)], 40)
    for k in range(3): a = k * 2 * math.pi / 3 + math.pi / 6; tube(g, "brass", [(math.sin(a) * 1.7, .1, math.cos(a) * 1.7), (0, 4.4, 0)], .035, 5)
    # 재료
    g = P("Sugar"); box(g, "sugar", (0, .36, 0), (.86, .72, .86), .07, 2)
    g = P("Blueberry"); lathe(g, "blueberry", (0, 0, 0), smooth([(0, 0), (.24, .03), (.42, .22), (.46, .42), (.38, .64), (.24, .74), (.21, .80), (.17, .72), (0, .68)]), 24, None, None, 1)
    for k in range(5): a = k * 2 * math.pi / 5; leaf(g, (math.sin(a) * .16, .73, math.cos(a) * .16), (math.sin(a) * .30, .86, math.cos(a) * .30), .07, 0, "blueberry")
    g = P("Almond"); lathe(g, "almond", (0, .24, -.62), [(0, 0), (.2, .12), (.36, .38), (.38, .62), (.26, .95), (.1, 1.18), (0, 1.24)], 22, X90 @ Matrix.Diagonal((1, 1, .64)).to_3x3())
    g = P("Walnut"); lathe(g, "walnut", (0, 0, 0), smooth([(0, 0), (.42, .04), (.85, .34), (1.0, .8), (.92, 1.25), (.55, 1.68), (.16, 1.86), (0, 1.94)]), 30, None, lambda a, h: 1 + .035 * math.sin(a * 7 + h * 9) + .03 * math.sin(a * 13 - h * 7) + .05 * math.exp(-(math.sin(a) / .12) ** 2))
    # 양념통: 유리병, 가루, 뚜껑, 라벨
    for i, m in enumerate(("chili", "turmeric", "parsley", "salt")):
        g = P(f"Jar{i}"); lathe(g, m, (0, .1, 0), [(0, 0), (.62, 0), (.66, .06), (.66, 1.62), (.5, 1.78), (0, 1.9)], 24); lathe(g, "clear_glass", (0, 0, 0), [(0, 0), (.70, 0), (.76, .08), (.76, 1.9), (.62, 2.15), (.58, 2.3)], 28); lathe(g, "steel_lid", (0, 2.24, 0), [(.66, 0), (.68, .05), (.68, .5), (.6, .58), (0, .58)], 30)
        n = 10; v, f, uv = [], [], []
        for k in range(n + 1): a = (k / n - .5) * 1.7; v += [(math.sin(a) * .775, .35, -math.cos(a) * .775), (math.sin(a) * .775, 1.62, -math.cos(a) * .775)]
        for k in range(n): f.append([2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2]); u0, u1 = (i + k / n) / 4, (i + (k + 1) / n) / 4; uv.append([(u0, 0), (u0, 1), (u1, 1), (u1, 0)])
        add(g, "labels", v, f, uv, smooth=True)
    # 별소금 상자와 뚜껑
    g = P("SaltTin"); lathe(g, "enamel_green", (0, 0, 0), [(0, .05), (.95, .05), (1.0, 0), (1.0, .9), (.94, .9), (.92, .15), (0, .15)], 30)
    g = P("SaltLid"); lathe(g, "enamel_green", (0, 0, 0), [(1.05, -.14), (1.05, .06), (.9, .16), (.2, .2), (.16, .34), (.0, .38)], 30)
    g = P("StarSalt")
    for k in range(6):
        a = k * math.pi / 3; box(g, "crystal", (math.sin(a) * .26, math.cos(a) * .26, 0), (.16, .5, .16), .04, 1, Matrix.Rotation(-a, 3, "Z")); box(g, "crystal", (math.sin(a) * .42, math.cos(a) * .42, 0), (.10, .22, .10), .02, 1, Matrix.Rotation(-a + .8, 3, "Z"))
    box(g, "crystal", (0, 0, 0), (.26, .26, .26), .04, 1, Matrix.Rotation(.6, 3, "Z"))
    # 실타래와 밧줄
    g = P("YarnBall"); ball(g, "yarn", (0, 1.5, 0), 1.45, None, 26, 16); rng = random.Random(4)
    for k in range(26):
        a = Vector((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 1))).normalized(); b = a.cross(Vector((.2, .9, .4))).normalized(); c = a.cross(b); s = rng.uniform(-.35, .35); r = 1.52
        tube(g, "yarn", [Vector((0, 1.5, 0)) + a * s * r + (b * math.cos(t) + c * math.sin(t)) * r * math.sqrt(1 - s * s) for t in [i * math.pi / 10 for i in range(21)]], .10, 5)
    # 먼지대장: 지름 4.6m(15cm)의 작은 로봇청소기. 앞은 +Z.
    g = P("Robot"); lathe(g, "robot_body", (0, 0, 0), [(0, .28), (2.1, .28), (2.25, .4), (2.25, 1.5), (2.12, 1.72), (1.7, 1.84), (0, 1.9)], 48); lathe(g, "robot_dark", (0, .45, 0), [(2.28, 0), (2.34, .1), (2.34, .62), (2.28, .72)], 48); lathe(g, "robot_dark", (0, 1.86, 0), [(.95, 0), (.95, .22), (.85, .3), (0, .32)], 32); lathe(g, "red_enamel", (0, 2.14, 0), [(.42, 0), (.42, .1), (.36, .15), (0, .15)], 24)
    for s in (-1, 1): lathe(g, "rubber", (s * 1.5, .45, 0), [(0, -.2), (.45, -.2), (.45, .2), (0, .2)], 18, Z90)
    for k in range(7): a = k * .9; tube(g, "dust_grey", [(-1.7, .16, 1.5), (-1.7 + math.sin(a) * .75, .06, 1.5 + math.cos(a) * .75)], .035, 4)
    n = 12; v, f, uv = [], [], []
    for k in range(n + 1): a = (k / n - .5) * .95; v += [(math.sin(a) * 2.36, .60, math.cos(a) * 2.36), (math.sin(a) * 2.27, 1.52, math.cos(a) * 2.27)]
    for k in range(n): f.append([2 * k + 2, 2 * k + 3, 2 * k + 1, 2 * k]); u0, u1 = 1 - k / n, 1 - (k + 1) / n; uv.append([(u1, 0), (u1, 1), (u0, 1), (u0, 0)])
    add(g, "face", v, f, uv, smooth=True)
    # 먼지대장의 콧수염
    for s in (-1, 1): tube(g, "dust_grey", [(s * .1, .74, 2.42), (s * .5, .82, 2.44), (s * .95, .70, 2.30), (s * 1.15, .86, 2.2)], [.10, .13, .09, .03], 7)
    g = P("Mark"); add(g, "mark", [(-2.6, 0, -2.6), (-2.6, 0, 2.6), (2.6, 0, 2.6), (2.6, 0, -2.6)], [[0, 1, 2, 3]], [[(0, 0), (0, 1), (1, 1), (1, 0)]])
    for i, n in enumerate(("CardForward", "CardLeft", "CardRight")):
        g = P(n); u = i / 3; add(g, "cards", [(-1.3, .1, -1.3), (-1.3, .1, 1.3), (1.3, .1, 1.3), (1.3, .1, -1.3)], [[0, 1, 2, 3]], [[(u, 0), (u, 1), (u + 1 / 3, 1), (u + 1 / 3, 0)]]); box(g, "pages", (0, .04, 0), (2.6, .08, 2.6), .02)
    # 숟가락 거울: 오목한 앞면이 +Z. 손잡이 끝이 원점이다.
    g = P("Spoon"); tube(g, "mirror", [(0, 0, 0), (0, .5, .02), (0, .95, -.02)], [.07, .06, .10], 10); n, m = 26, 10; v, f = [], []
    for j in range(m + 1):
        r = j / m
        for i in range(n + 1): a = 2 * math.pi * i / n; w = .62 * (1 - .10 * math.cos(a)); v.append((math.sin(a) * r * w, 1.72 + math.cos(a) * r * .86, -.30 * (1 - r * r) + .04))
    k = n + 1; q = [[j * k + i, j * k + i + 1, (j + 1) * k + i + 1, (j + 1) * k + i] for j in range(m) for i in range(n)]; uv = [[(v[t][0], v[t][1]) for t in s] for s in q]
    back = [(x, y, z - .05) for x, y, z in v]; add(g, "mirror", v, q, uv, smooth=True); add(g, "mirror", back, [s[::-1] for s in q], [s[::-1] for s in uv], smooth=True); tube(g, "mirror", v[-k:], .035, 6)
    # 꽃봉오리와 핀 꽃
    for name, opened in (("Bud", 0), ("Flower", 1)):
        g = P(name); tube(g, "stem", [(0, .8, 0), (.05, 1.3, .03), (0, 1.75, 0)], .08, 8)
        for a in (0.6, 3.4): leaf(g, (0, .9, 0), (math.sin(a) * 1.1, 1.35, math.cos(a) * 1.1), .30, .4)
        if opened:
            for ring, (c, L, up) in enumerate(((13, 1.25, .12), (11, 1.0, .34))):
                for i in range(c): a = 2 * math.pi * (i + ring * .5) / c; leaf(g, (math.sin(a) * .16, 1.78, math.cos(a) * .16), (math.sin(a) * L, 1.78 + up, math.cos(a) * L), .20, .22, "petal")
            lathe(g, "pollen", (0, 1.72, 0), [(.0, .0), (.30, .04), (.34, .14), (.26, .26), (0, .30)], 22)
        else:
            for i in range(8): a = 2 * math.pi * i / 8; leaf(g, (math.sin(a) * .06, 1.72, math.cos(a) * .06), (math.sin(a + .5) * .10, 2.75, math.cos(a + .5) * .10), .20, -.42, "petal")
            for i in range(5): a = 2 * math.pi * i / 5; leaf(g, (math.sin(a) * .05, 1.68, math.cos(a) * .05), (math.sin(a) * .30, 2.15, math.cos(a) * .30), .13, -.3)
    g = P("Dew"); lathe(g, "dew", (0, 0, 0), [(0, 0), (.20, .05), (.27, .20), (.22, .38), (.10, .54), (0, .66)], 24)
    # 또또: 무당벌레 로봇. 앞은 +Z.
    g = P("Ladybug"); lathe(g, "black_gloss", (0, 0, 0), [(0, .10), (.50, .10), (.55, .22), (.52, .28)], 28); verts = []
    ball(g, "black_gloss", (0, .34, .50), (.30, .26, .24), None, 20, 12)
    for s in (-1, 1):
        ball(g, "eye_white", (s * .14, .44, .66), .11, None, 14, 10); ball(g, "black_gloss", (s * .145, .45, .745), .055, None, 10, 8); tube(g, "brass", [(s * .10, .56, .52), (s * .17, .76, .60), (s * .24, .84, .72)], .018, 6); ball(g, "led_green", (s * .24, .84, .72), .045, None, 10, 8)
        for z in (-.25, .05, .32): tube(g, "brass", [(s * .42, .2, z), (s * .62, .18, z + .03), (s * .70, .0, z + .05)], .03, 6)
    lathe(g, "brass", (0, .30, -.62), [(.05, -.05), (.05, .05)], 10, X90); box(g, "brass", (0, .34, -.70), (.30, .16, .04), .02, 2)
    for s, name in ((-1, "ShellL"), (1, "ShellR")):
        g = P(name); n, m = 14, 9; v, f = [], []
        for j in range(m + 1):
            e = math.pi / 2 * j / m
            for i in range(n + 1): a = math.pi * i / n; v.append((s * math.sin(a) * math.cos(e) * .60, .26 + math.sin(e) * .46, -math.cos(a) * math.cos(e) * .62 + .0))
        k = n + 1; q = [[j * k + i, (j + 1) * k + i, (j + 1) * k + i + 1, j * k + i + 1] for j in range(m) for i in range(n)]; q = [t[::-1] for t in q] if s > 0 else q
        add(g, "red_shell", v, q, [[(v[t][2], v[t][1]) for t in p] for p in q], smooth=True)
        for (a, e, r) in ((.9, .45, .13), (1.7, .75, .12), (2.35, .35, .11)):
            c = Vector((s * math.sin(a) * math.cos(e) * .60, .26 + math.sin(e) * .46, -math.cos(a) * math.cos(e) * .62)); nrm = Vector((c.x / .36, (c.y - .26) / .21, c.z / .38)).normalized(); t1 = nrm.cross(Vector((0, 1, .1))).normalized(); t2 = nrm.cross(t1); pts = [c + nrm * .012] + [c + nrm * .002 + (t1 * math.cos(u) + t2 * math.sin(u)) * r for u in [h * math.pi / 8 for h in range(16)]]
            add(g, "black_gloss", pts, [[0, 1 + h, 1 + (h + 1) % 16] for h in range(16)], uv_of=lambda p, i: (p[0], p[1]), smooth=True)
    # 이모: 단추 눈의 작은 사람. 비커 조각 헬멧과 고글을 썼다. 앞은 -Z.
    g = P("Aunt"); lathe(g, "coat", (0, .42, 0), [(.0, 0), (.36, .0), (.34, .1), (.25, .55), (.22, .80), (.10, .92), (0, .94)], 24); ball(g, "skin", (0, 1.62, 0), (.27, .29, .26), None, 22, 14)
    for s in (-1, 1):
        tube(g, "denim", [(s * .12, .48, 0), (s * .13, .1, 0)], .10, 10); ball(g, "red_enamel", (s * .13, .08, -.05), (.12, .09, .18), None, 14, 8); tube(g, "coat", [(s * .20, 1.24, 0), (s * .42, 1.10, -.10), (s * .50, 1.38, -.18)], [.09, .08, .07], 10); ball(g, "skin", (s * .51, 1.44, -.19), .085, None, 12, 8)
        lathe(g, "brass", (s * .115, 1.66, -.20), [(.115, 0), (.12, .06), (.09, .09)], 18, Matrix.Rotation(-math.pi / 2, 3, "X")); lathe(g, "eye_white", (s * .115, 1.66, -.245), [(.095, 0), (0, .015)], 16, Matrix.Rotation(-math.pi / 2, 3, "X")); ball(g, "black_gloss", (s * .11, 1.66, -.27), (.04, .05, .02), None, 10, 6); ball(g, "cheek", (s * .17, 1.54, -.19), (.05, .035, .02), None, 10, 6)
    tube(g, "mouth", [(-.09, 1.50, -.245), (0, 1.465, -.262), (.09, 1.50, -.245)], .014, 6); tube(g, "leather", [(-.27, 1.67, -.05), (0, 1.69, .275), (.27, 1.67, -.05)], .035, 6)
    lathe(g, "hair", (0, 1.62, .02), [(.30, -.16), (.315, .0), (.29, .14), (.20, .26), (0, .32)], 22, None, lambda a, h: 1 + .05 * math.sin(a * 9))
    for k in range(9): a = k * .7; tube(g, "hair", [(math.sin(a) * .16, 1.86, math.cos(a) * .16), (math.sin(a + .4) * .30, 2.02, math.cos(a + .4) * .30), (math.sin(a + .9) * .24, 2.10, math.cos(a + .9) * .24)], [.05, .04, .015], 6)
    # 비커, 액체, 스포이트 병, 방울 표시, 사탕
    g = P("Beaker"); lathe(g, "clear_glass", (0, 0, 0), [(0, 0), (1.05, 0), (1.15, .1), (1.15, 2.7), (1.24, 2.82)], 34); lathe(g, "clear_glass", (0, 0, 0), [(1.08, 2.75), (1.08, .12), (.98, .06), (0, .06)], 34)
    g = P("Liquid"); lathe(g, "potion", (0, 0, 0), [(0, 0), (1.04, 0), (1.05, .05), (1.05, 1), (0, 1)], 32)
    for i, m in enumerate(("potion_salt", "potion_dew", "potion_honey")):
        g = P(f"Fill{i}"); lathe(g, m, (0, .08, 0), [(0, 0), (.50, 0), (.55, .06), (.55, .95), (0, .96)], 24)
    g = P("Bottle"); lathe(g, "clear_glass", (0, 0, 0), [(0, 0), (.58, 0), (.64, .08), (.64, 1.15), (.34, 1.42), (.30, 1.7), (.36, 1.74)], 28); lathe(g, "rubber", (0, 1.68, 0), [(.34, 0), (.34, .26), (.16, .32), (.15, .42), (.20, .62), (.16, .88), (0, .94)], 20)
    g = P("Drop"); lathe(g, "drop", (0, 0, 0), [(0, 0), (.12, .03), (.16, .13), (.12, .26), (0, .44)], 14)
    g = P("Candy"); ball(g, "candy", (0, .5, 0), .5, None, 30, 20)
    for k in range(3): t0 = k * 2 * math.pi / 3; tube(g, "candy_stripe", [Vector((0, .5, 0)) + .505 * Vector((math.sin(e) * math.cos(t0 + e * 1.4), math.cos(e), math.sin(e) * math.sin(t0 + e * 1.4))) for e in [i * math.pi / 16 for i in range(17)]], .045, 6)
    g = P("Dish"); lathe(g, "ceramic", (0, 0, 0), [(0, 0), (.7, 0), (.8, .06), (1.3, .2), (1.28, .25), (.78, .12), (0, .10)], 34)
    # 쪽지: 그림표의 칸 번호
    for i in range(8):
        g = P(f"Note{i}"); u, v0 = (i % 4) / 4, .5 if i < 4 else 0.; n = 6; v, f, uv = [], [], []
        for k in range(n + 1): t = k / n; z = -.10 * math.sin(math.pi * t) - .03 * t; v += [(-.5, t - .5, z), (.5, t - .5, z * .8)]
        for k in range(n): f.append([2 * k, 2 * k + 2, 2 * k + 3, 2 * k + 1]); uv.append([(u, v0 + .5 * k / n), (u, v0 + .5 * (k + 1) / n), (u + .25, v0 + .5 * (k + 1) / n), (u + .25, v0 + .5 * k / n)])
        add(g, "notes", v, f, uv, smooth=True); add(g, "pages", v, [q[::-1] for q in f], [q[::-1] for q in uv], smooth=True)
    g = P("Ratio"); card(g, "ratio", 3, 2)
    g = P("ClockFace"); v = [(0, 0, 0)] + [(4.65 * math.sin(i * math.pi / 24), 4.65 * math.cos(i * math.pi / 24), 0) for i in range(48)]; add(g, "wallclock", v, [[0, i + 1, (i + 1) % 48 + 1] for i in range(48)], uv_of=lambda p, i: (p[0] / 9.3 + .5, p[1] / 9.3 + .5))
    g = P("ClockHour"); box(g, "robot_dark", (0, 1.0, 0), (.42, 2.7, .08), .03)
    g = P("ClockMinute"); box(g, "robot_dark", (0, 1.6, 0), (.28, 4.0, .08), .03); lathe(g, "red_enamel", (0, 0, .05), [(.34, 0), (.34, .1), (0, .14)], 18, Matrix.Rotation(-math.pi / 2, 3, "X"))
    g = P("Bridge"); box(g, "oak_wood_planks", (0, .06, 0), (2.6, .12, 1.0), .04, 2)
    for x in (-.8, .8): tube(g, "yarn", [(x, .13, -.52), (x, .15, 0), (x, .13, .52)], .05, 6)
    g = P("Foil"); lathe(g, "mirror", (0, 1.5, 0), [(0, .0), (1.0, .06), (1.35, .0), (1.4, -.25)], 40, Z90 @ Matrix.Rotation(-.3, 3, "X"))
    # 바닥으로 늘어진 실
    g = P("Rope"); a, b = Vector((-20, 31.9, 38.2)), Vector((18, .6, -10)); tube(g, "yarn", [a.lerp(b, t) + Vector((0, -7 * math.sin(math.pi * t) * (1 - .4 * t), 0)) if t < 1 else b for t in [i / 48 for i in range(49)]], .16, 7)


for f in (shell, counter, shelf, floor_zone, veranda, bench, parts): f()
export(Path(sys.argv[sys.argv.index("--") + 1]), "Kitchen")
