"""맵 1의 벽 장식, 창문, 문, 책장과 퍼즐 소품을 만든다.

  blender -b --factory-startup --python tools/blender/build_mansion.py -- <출력 폴더>

모든 좌표는 Unity 기준(X 오른쪽, Y 위, Z 앞, 미터)으로 적고 B()에서 Blender 좌표로 바꾼다.
Mansion_Hall/Study.fbx는 제자리에 놓인 건물, Mansion_Parts.fbx는 이름으로 꺼내 쓰는 움직이는 부품이다.
"""
import math, random, sys
from pathlib import Path
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).parent))
from kit import *

out = Path(sys.argv[sys.argv.index("--") + 1])
random.seed(1159)

# ---- 현관홀 ----
hall = [Wall("Hall", "z", -4, 1, 0, 8.9, windows=[(1.6, 2.8, 1.05, 2.95), (7.0, 8.2, 1.05, 2.95)]), Wall("Hall", "z", 4, -1, 0, 8.9),
        Wall("Hall", "x", 0, 1, -4, 4, doors=[(-.9, .9, 2.3)], windows=[(-3.0, -2.0, 1.05, 2.95), (2.0, 3.0, 1.05, 2.95)]), Wall("Hall", "x", 8.9, -1, -4, 4, doors=[(1.4, 2.6, 2.2)])]
for w in hall: w.build()
floor_ceiling("Hall", 0, 8.9, (-1.5, 1.5), (1.5, 3.3, 5.7, 7.5))
# 현관문은 마지막에 열리므로 부품이다. 원점은 경첩.
for name, s in (("Part_EntranceLeft", 1), ("Part_EntranceRight", -1)):
    door_leaf(name, *sorted((s * .004, s * .896)), .005, 2.29, 0, .08); knob(name, s * .806, 1.05, .035, 1); box(name, "brass", (s * .806, 1.05, .038), (.05, .22, .006), .003)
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
         Wall("Study", "x", 9.1, 1, -4, 4, doors=[(1.4, 2.6, 2.2)]), Wall("Study", "x", 16, -1, -4, 4, doors=[(-3.5, -2.3, 2.2)])]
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

# ---- 공방 ----
shop = [Wall("Workshop", "x", 16.2, 1, -4, 4, doors=[(-3.5, -2.3, 2.2)]), Wall("Workshop", "x", 22.4, -1, -4, 4, doors=[(1.4, 2.6, 2.2)]),
        Wall("Workshop", "z", -4, 1, 16.2, 22.4, windows=[(17.0, 18.0, 1.15, 2.75)]), Wall("Workshop", "z", 4, -1, 16.2, 22.4)]
for w in shop: w.plain("plastered_wall_04", "wood_plank_wall", 1.25)
floor("Workshop", "old_planks_02", -4, 4, 16.2, 22.4, 0, 2)
q = 2.4; add("Workshop", "wood_plank_wall", [(-4, H, 16.2), (-4, H, 22.4), (4, H, 22.4), (4, H, 16.2)], [[3, 2, 1, 0]], uv_of=lambda p, i: (p[0] / q, p[2] / q))
for x in (-2.6, 0, 2.6): box("Workshop", "dark_wood", (x, H - .10, 19.3), (.22, .22, 6.2), .02, 2)
for w, s in ((shop[1], -1.9), (shop[1], .4), (shop[1], 3.3), (shop[0], .2), (shop[0], 2.8), (shop[2], 19.0), (shop[3], 21.4)): sconce(w, s)
for x0, x1, z in ((-3.5, -2.3, 16.1), (1.4, 2.6, 22.5)):                                          # 문지방과 문틀 안쪽
    box("Workshop", "dark_wood", ((x0 + x1) / 2, .004, z), (1.2, .012, .22), .003); box("Workshop", "dark_wood", ((x0 + x1) / 2, 2.215, z), (1.26, .03, .22), .003)
    for x in (x0 - .015, x1 + .015): box("Workshop", "dark_wood", (x, 1.1, z), (.03, 2.2, .22), .003)
# 기어 판: 동쪽 벽. 판 중심 (3.93, 1.42, 19.3), 앞면은 -X
def east(x, y, z): return (3.93 + z, 1.42 + y, 19.3 - x)                                         # 판의 (오른쪽, 위, 안쪽) → 방
box("Workshop", "dark_wood", east(0, 0, .02), (.05, 1.05, 1.5), .01, 2)
for y in (-.5, .5): box("Workshop", "brass", east(0, y, -.012), (.02, .035, 1.5), .006)
for x in (-.73, .73): box("Workshop", "brass", east(x, 0, -.012), (.02, 1.0, .035), .006)
box("Workshop", "dark_wood", east(0, -.56, -.12), (.32, .035, 1.5), .008); 
for x in (-.6, .6): box("Workshop", "iron", east(x, -.66, -.06), (.18, .18, .03), .006)
Xw = Matrix.Rotation(math.pi / 2, 3, "Z")
for x in (-.42, -.30, -.084): lathe("Workshop", "iron", east(x, .12, -.005), [(.03, 0), (.03, .008), (.009, .012), (.009, .058), (0, .06)], 16, Xw)
tube("Workshop", "brass", [east(-.084, .12, -.004), east(.18, .12, -.004), east(.34, .30, -.004), east(.42, .44, -.004)], .010, 8)
box("Workshop", "dark_wood", east(.42, .60, -.10), (.22, .03, .30), .008)                          # 새 받침
# 작업대 위 자잘한 부품
rng = random.Random(77)
for i in range(11):
    n = rng.choice((10, 14, 18, 22)); x, z = -3.46 + rng.uniform(-.11, .11), 20.2 + rng.uniform(-.55, .55); a = "brass" if i % 3 else "iron"
    mark = len(groups.get(("Workshop", a), Mesh()).b.verts) if ("Workshop", a) in groups else 0
    gear("Workshop", a, (0, 0, 0), n, .0045, .008, 4); m = groups[("Workshop", a)].b; m.verts.ensure_lookup_table()
    for v in list(m.verts)[mark:]: p = v.co.copy(); ux, uy, uz = -p.x, p.z, -p.y; v.co = B((x + ux, .83 + uz + .001 * i, z + uy))
for i in range(5):                                                                               # 벽에 걸린 큰 톱니바퀴
    n, y, z = ((40, 2.35, 20.9), (28, 2.72, 20.45), (32, 2.05, 21.35), (24, 2.75, 21.35), (20, 1.72, 20.75))[i]; mat = ("brass", "iron")[i % 2]; m = mesh("Workshop", mat).b; mark = len(m.verts); gear("Workshop", mat, (0, 0, 0), n, .010, .03); m.verts.ensure_lookup_table()
    for v in list(m.verts)[mark:]: p = v.co.copy(); ux, uy, uz = -p.x, p.z, -p.y; v.co = B((-3.95 - uz, y + uy, z + ux))

# ---- 안뜰 (실외) ----
yard = [Wall("Courtyard", "x", 22.6, 1, -7, 7, doors=[(1.4, 2.6, 2.2)]), Wall("Courtyard", "x", 35, -1, -7, 7, doors=[(-2.6, -1.4, 2.2)]), Wall("Courtyard", "z", -7, 1, 22.6, 35), Wall("Courtyard", "z", 7, -1, 22.6, 35)]
yard[0].plain("castle_brick_07", "old_stone_wall", 1.0, 5.6, cornice=False); yard[1].plain("castle_brick_07", "old_stone_wall", 1.0, 3.2, cornice=False)
for w in yard[2:]: w.plain("mossy_stone_wall", None, top=3.0, cornice=False)
floor("Courtyard", "cobblestone_floor_08", -7, 7, 22.6, 35, 0, 4)
for w, top in ((yard[1], 3.2), (yard[2], 3.0), (yard[3], 3.0)):                                    # 담 위의 갓돌
    s = w.a
    while s < w.b - .05: e = min(w.b, s + .8); w.box("stone", s + .006, e - .006, top - .02, top + .10, -.30, .07, .015); s = e
box("Courtyard", "stone", (0, 5.65, 22.45), (14.2, .18, .5), .03)
tower = Wall("Courtyard", "x", 35.02, -1, -4.2, 4.2); tower.plain("castle_brick_07", None, top=11.5, y0=3.2, cornice=False)       # 시계탑 바깥
for s in (-4.2, 4.2): box("Courtyard", "stone", (s, 7.35, 35.1), (.35, 8.3, .3), .04)
box("Courtyard", "stone", (0, 11.55, 35.2), (9.0, .35, 1.0), .05)
add("Courtyard", "roof", [(-4.6, 11.7, 34.6), (0, 16.5, 36), (4.6, 11.7, 34.6)], [[0, 1, 2]], [[(0, 0), (1.5, 2), (3, 0)]])
n = 64; add("Courtyard", "dial", [(0, 7.6, 34.94)] + [(1.5 * math.sin(2 * math.pi * i / n), 7.6 + 1.5 * math.cos(2 * math.pi * i / n), 34.94) for i in range(n)], [[0, 1 + i, 1 + (i + 1) % n] for i in range(n)], uv_of=lambda p, i: (.5 + p[0] / 1.5 * .485, .5 + (p[1] - 7.6) / 1.5 * .485))
lathe("Courtyard", "stone", (0, 7.6, 34.98), [(1.48, .02), (1.50, .10), (1.62, .12), (1.72, .08), (1.74, -.02)], 64, Matrix.Rotation(-math.pi / 2, 3, "X"))
for w, s0, s1, top, cnt, sd in ((yard[2], 23.0, 27.0, 2.9, 900, 1), (yard[2], 30.0, 34.5, 2.6, 800, 2), (yard[3], 24.0, 29.0, 2.9, 900, 3), (yard[0], -6.8, -3.2, 5.2, 1100, 4), (yard[1], 2.6, 6.6, 3.1, 900, 5), (tower, 2.4, 4.1, 9.0, 900, 6)): ivy(w, s0, s1, .05 if w is not tower else 3.2, top, cnt, sd)
# 화단
for x0, x1, z0, z1 in ((-6.95, -5.9, 23.4, 27.6), (5.9, 6.95, 23.6, 28.4), (-6.95, -5.9, 30.6, 34.6)):
    for c, s in ((((x0 + x1) / 2, .14, z0), (x1 - x0, .28, .16)), (((x0 + x1) / 2, .14, z1), (x1 - x0, .28, .16)), ((x1 if x0 < 0 else x0, .14, (z0 + z1) / 2), (.16, .28, z1 - z0))): box("Courtyard", "stone", c, s, .02, 2)
    floor("Courtyard", "soil", x0, x1, z0, z1, .20)
# 분수 (0, 0, 28.6)
lathe("Courtyard", "stone", (0, 0, 28.6), [(1.62, 0), (1.62, .10), (1.50, .12), (1.42, .16), (1.38, .30), (1.42, .42), (1.50, .47), (1.50, .53), (1.30, .55), (1.26, .50), (1.24, .20), (0, .20)], 56, uvscale=8)
lathe("Courtyard", "stone", (0, 0, 28.6), [(.34, .2), (.34, .42), (.24, .48), (.17, .56), (.15, .80), (.17, .98), (.26, 1.04), (.30, 1.09), (.30, 1.13), (0, 1.13)], 32, uvscale=2)
n = 48; add("Courtyard", "water", [(0, .43, 28.6)] + [(1.27 * math.sin(2 * math.pi * i / n), .43, 28.6 + 1.27 * math.cos(2 * math.pi * i / n)) for i in range(n)], [[0, 1 + i, 1 + (i + 1) % n] for i in range(n)], uv_of=lambda p, i: (p[0], p[2]))
# 풍경 걸이 (4.3, 0, 33.2), 앞면 -Z
for x in (3.35, 5.25): tube("Courtyard", "iron", [(x, 0, 33.2), (x, 1.2, 33.2), (x, 2.25, 33.2)], .028, 10); lathe("Courtyard", "stone", (x, 0, 33.2), [(.16, 0), (.16, .10), (.10, .14), (.05, .15)], 20); ball("Courtyard", "iron", (x, 2.28, 33.2), .05)
tube("Courtyard", "iron", [(3.35 + 1.9 * i / 12, 2.18 + .14 * math.sin(math.pi * i / 12), 33.2) for i in range(13)], .024, 10)
# 등기둥의 벽등
for w, s in ((yard[0], .6), (yard[0], 3.4), (yard[1], -3.4), (yard[1], -.6)):
    w.box("iron", s - .03, s + .03, 2.05, 2.35, 0, .02, .006); tube("Courtyard", "iron", [w.p(s, 2.30, .02), w.p(s, 2.36, .14), w.p(s, 2.30, .22)], .010, 8)
    for dy in (2.02, 2.28): w.box("iron", s - .07, s + .07, dy, dy + .02, .15, .29, .004)
    for a in (-.06, .06): [w.box("iron", s + a - .006, s + a + .006, 2.03, 2.29, .22 + b - .006, .22 + b + .006, 0) for b in (-.06, .06)]
# 담 너머의 나무
for x, z, h, face, c in ((-10.5, 25, 8.5, 1, 0), (-11, 31, 10, 1, 1), (10.5, 26, 9, -1, 1), (11, 32.5, 8, -1, 0)):
    v = [(x, 1.5, z - h * .45), (x, 1.5 + h, z - h * .45), (x, 1.5 + h, z + h * .45), (x, 1.5, z + h * .45)]; f = [3, 2, 1, 0] if face > 0 else [0, 1, 2, 3]; t = [(c * .5, 0), (c * .5, 1), (c * .5 + .5, 1), (c * .5 + .5, 0)]
    add("Courtyard", "tree", v, [f], [[t[i] for i in f]])

# ---- 시계탑 ----
T = 5.2
keep = [Wall("Tower", "x", 35.2, 1, -3.5, 3.5, doors=[(-2.6, -1.4, 2.2)]), Wall("Tower", "x", 41.2, -1, -3.5, 3.5), Wall("Tower", "z", -3.5, 1, 35.2, 41.2, windows=[(37.3, 38.7, 1.35, 3.6)]), Wall("Tower", "z", 3.5, -1, 35.2, 41.2)]
curtain = Wall.curtain; Wall.curtain = lambda *a: None                                             # 탑에는 커튼이 없다.
glass = Wall.quad; Wall.quad = lambda self, mat, *a, **k: None if mat == "rain_glass" else glass(self, mat, *a, **k)     # 유리 없는 창으로 달빛이 바로 든다.
for w in keep: w.plain("stone_brick_wall_001", "old_stone_wall", 1.0, T, cornice=False)
Wall.curtain, Wall.quad = curtain, glass
floor("Tower", "brown_planks_09", -3.5, 3.5, 35.2, 41.2, 0, 2)
add("Tower", "wood_plank_wall", [(-3.5, T, 35.2), (-3.5, T, 41.2), (3.5, T, 41.2), (3.5, T, 35.2)], [[3, 2, 1, 0]], uv_of=lambda p, i: (p[0] / 2, p[2] / 2))
for z in (36.4, 38.2, 40.0): box("Tower", "dark_wood", (0, T - .14, z), (7, .28, .26), .025, 2)
for x in (-3.3, 3.3): box("Tower", "dark_wood", (x, T / 2, 38.2), (.24, T, .26), .025, 2)
box("Tower", "dark_wood", (-2, .004, 35.1), (1.2, .012, .22), .003); box("Tower", "dark_wood", (-2, 2.215, 35.1), (1.26, .03, .22), .003)
for x in (-2.615, -1.385): box("Tower", "dark_wood", (x, 1.1, 35.1), (.03, 2.2, .22), .003)
for w, s in ((keep[0], 1.0), (keep[1], -2.7), (keep[1], 2.9), (keep[3], 36.4)): sconce(w, s, 2.1)
# 큰 문자판 테두리와 그 아래 기계 상자 (앞면 z 40.75)
lathe("Tower", "brass", (0, 3.35, 41.12), [(.99, .02), (1.00, .05), (1.08, .07), (1.13, .03), (1.14, -.03)], 64, Matrix.Rotation(-math.pi / 2, 3, "X"))
box("Tower", "dark_wood", (0, .45, 40.95), (3.9, .9, .46), .012, 2); box("Tower", "dark_wood", (0, 1.90, 40.95), (3.9, .16, .46), .012, 2)
for x0, x1 in ((-1.95, -.45), (.45, .62), (1.78, 1.95)): box("Tower", "dark_wood", ((x0 + x1) / 2, 1.36, 40.95), (x1 - x0, .94, .46), .008)
box("Tower", "dark_wood", (0, 1.36, 40.97), (.9, .94, .38), .004); box("Tower", "velour_velvet", (1.2, 1.36, 41.12), (1.16, .92, .02), .002)
for y in (.90, 1.82): box("Tower", "brass", (0, y, 40.715), (3.9, .025, .012), .004)
for x in (-1.45, -.95): gear("Tower", "brass", (x, 1.36, 40.71), 30 if x < -1.2 else 24, .0092, .02, 5, 0 if x < -1.2 else math.radians(7.5))
box("Tower", "brass", (0, 1.36, 40.765), (.62, .30, .03), .008, 2); box("Tower", "iron", (0, 1.36, 40.752), (.50, .20, .02), .003)
lathe("Tower", "brass", (1.52, 1.36, 41.10), [(.085, 0), (.085, .02), (.05, .03), (.03, .16), (0, .165)], 28, Matrix.Rotation(-math.pi / 2, 3, "X"))
box("Tower", "dark_wood", (.92, 1.02, 40.98), (.42, .02, .26), .003)
# 창가의 렌즈 받침 (-2.75, 38)
lathe("Tower", "stone", (-2.75, 0, 38), [(.26, 0), (.26, .08), (.18, .12), (.12, .2), (.10, .9), (.14, 1.02), (.22, 1.06), (.22, 1.12), (0, 1.12)], 28)
# 벽을 채운 큰 톱니바퀴 장치 (동쪽)
for n, y, z, mm in ((60, 3.2, 39.6, .022), (36, 3.75, 38.68, .022), (28, 2.5, 38.93, .022)):
    m = mesh("Tower", "iron" if n == 36 else "brass").b; mark = len(m.verts); gear("Tower", "iron" if n == 36 else "brass", (0, 0, 0), n, mm, .05, 6); m.verts.ensure_lookup_table()
    for v in list(m.verts)[mark:]: p = v.co.copy(); ux, uy, uz = -p.x, p.z, -p.y; v.co = B((3.36 + uz, y + uy, z - ux))

# ---- 현관 밖 (마지막에 문이 열리면 보인다) ----
floor("Porch", "cobblestone_floor_08", -2.2, 2.2, -5, -.1); add("Porch", "hedge", [(-6, 0, -5), (-6, 1.5, -5), (6, 1.5, -5), (6, 0, -5)], [[3, 2, 1, 0]], [[(6, 0), (6, 1), (0, 1), (0, 0)]])
for s in (-1, 1): box("Porch", "stone", (s * 1.25, 1.2, -.75), (.34, 2.4, .34), .03, 2); box("Porch", "stone", (s * 1.25, .12, -.75), (.46, .24, .46), .03)
box("Porch", "stone", (0, 2.5, -.6), (3.1, .25, 1.0), .03)

# ---- 움직이는 부품 (원점 기준) ----
door_leaf("Part_StudyDoor", .01, 1.19, .01, 2.195, 0, .08)
box("Part_StudyDoor", "brass", (.6, 1.65, -.045), (.34, .15, .008), .003); box("Part_StudyDoor", "brass", (1.10, 1.05, -.043), (.05, .20, .006), .003); box("Part_StudyDoor", "iron", (1.10, 1.05, -.047), (.018, .03, .004), .001)
box("Part_SecretPanel", "dark_wood", (0, 0, 0), (1.1, .5, .022), .003); box("Part_SecretPanel", "dark_wood", (0, 0, -.012), (.98, .38, .020), .016)
for y in (-.215, .215): box("Part_SecretPanel", "dark_wood", (0, y, -.012), (1.1, .05, .016), .005)
for x in (-.525, .525): box("Part_SecretPanel", "dark_wood", (x, 0, -.012), (.05, .5, .016), .005)
for i in range(4): book(f"Part_Season{i}", i, 0, -.225, 0, .2, .45, .28, atlas="season", cols=4, rows=1)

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

# 공방, 안뜰, 시계탑의 부품
door_leaf("Part_WorkshopDoor", .01, 1.19, .01, 2.195, 0, .08); knob("Part_WorkshopDoor", 1.08, 1.05, -.035, -1); box("Part_WorkshopDoor", "brass", (.6, 1.65, -.045), (.34, .15, .008), .003)
door_leaf("Part_YardDoor", .01, 1.19, .01, 2.195, 0, .08); knob("Part_YardDoor", 1.08, 1.05, -.035, -1); knob("Part_YardDoor", 1.08, 1.05, .035, 1)
for i in range(7): box("Part_TowerDoor", "wood_plank_wall", (.10 + i * .1665, 1.10, 0), (.160, 2.18, .06), .008)
for y in (.35, 1.1, 1.85): box("Part_TowerDoor", "iron", (.6, y, -.036), (1.12, .09, .014), .004); box("Part_TowerDoor", "iron", (.6, y, .036), (1.12, .09, .014), .004)
tube("Part_TowerDoor", "iron", [(1.0 + .06 * math.sin(k * math.pi / 8), .98 - .06 * math.cos(k * math.pi / 8), -.06) for k in range(17)], .010, 6)
for n, mat in ((12, "iron"), (18, "brass"), (24, "brass"), (36, "brass")): gear(f"Part_Gear{n}", mat, (0, 0, 0), n, .008, .022, 3 if n == 12 else 5)
gear("Part_BigGear", "brass", (0, 0, 0), 44, .022, .05, 6)

def bird():
    """앞면이 -Z인 태엽 새. 날개의 원점은 어깨다."""
    g = "Part_Bird"; tilt = Matrix.Rotation(math.radians(-28), 3, "X"); ball(g, "tin_teal", (0, .105, .01), (.060, .072, .088), tilt, 24, 14); ball(g, "tin_cream", (0, .092, -.022), (.045, .056, .062), tilt, 20, 12)
    ball(g, "tin_teal", (0, .195, -.045), .046, None, 22, 14); lathe(g, "brass", (0, .195, -.082), [(.017, 0), (.012, .016), (0, .042)], 14, Matrix.Rotation(-math.pi / 2, 3, "X"))
    for s in (-1, 1): ball(g, "brass", (s * .030, .207, -.075), .0125, None, 12, 8); ball(g, "tin_dark", (s * .034, .208, -.083), .0085, None, 12, 8); tube(g, "brass", [(s * .022, .05, 0), (s * .022, .02, -.004), (s * .022, .004, -.012)], .005, 6); box(g, "brass", (s * .022, .004, -.02), (.018, .006, .045), .002)
    for i in range(5): a = (i - 2) * .16; box(g, "tin_teal" if i % 2 else "brass", (math.sin(a) * .075, .085 + .004 * i, .135), (.024, .005, .13), .002, 1, Matrix.Rotation(-a, 3, "Y") @ Matrix.Rotation(math.radians(-14), 3, "X"))
    for i in range(3): tube(g, "brass", [(0, .235, -.045 + i * .012), (0, .262 + .006 * i, -.035 + i * .022), (0, .275, -.018 + i * .028)], .004, 6)
    tube(g, "brass", [(0, .14, .07), (0, .155, .105)], .005, 8)
    for s in (-1, 1): ball(g, "brass", (s * .017, .163, .115), (.018, .018, .004), None, 14, 8)
    for name, s in (("Part_WingL", -1), ("Part_WingR", 1)):
        for i in range(4): ball(name, "tin_teal" if i % 2 == 0 else "brass", (s * (.010 + .003 * i), -.030 - .010 * i, .010 + .020 * i), (.007, .052 - .004 * i, .024), Matrix.Rotation(math.radians(-38), 3, "X"), 14, 8)
bird()

def doll():
    """앞면이 -Z인 태엽 인형. 키 약 0.58m. 다리의 원점은 엉덩이다."""
    g = "Part_Doll"; lathe(g, "doll_coat", (0, .20, 0), [(.0, .0), (.098, .0), (.105, .02), (.088, .10), (.070, .17), (.078, .22), (.066, .255), (.03, .27), (0, .27)], 28)
    for y in (.27, .32, .37): ball(g, "brass", (0, y, -.082 + .02 * (y - .27) * 4), .0085, None, 10, 6)
    lathe(g, "brass", (0, .355, 0), [(.074, 0), (.076, .008), (.074, .018)], 24); ball(g, "porcelain", (0, .515, 0), (.062, .066, .060), None, 24, 16)
    for s in (-1, 1):
        ball(g, "tin_dark", (s * .022, .522, -.055), .0072, None, 10, 8); ball(g, "doll_coat", (s * .036, .500, -.048), (.010, .007, .004), None, 10, 6)
        ball(g, "doll_coat", (s * .088, .425, 0), .026, None, 12, 8); tube(g, "doll_coat", [(s * .092, .42, 0), (s * .108, .34, -.012), (s * .105, .27, -.035)], [.022, .019, .016], 10); ball(g, "porcelain", (s * .105, .258, -.04), .017, None, 12, 8)
    tube(g, "tin_dark", [(-.016 + .004 * i, .492 - .006 * math.sin(math.pi * i / 8), -.0585) for i in range(9)], .0022, 5)
    lathe(g, "tin_dark", (0, .555, 0), [(.066, 0), (.068, .006), (.052, .012), (.050, .075), (.044, .085), (0, .088)], 24); lathe(g, "brass", (0, .566, 0), [(.053, 0), (.053, .012)], 24)
    for name, s in (("Part_LegL", -1), ("Part_LegR", 1)): tube(name, "tin_dark", [(0, 0, 0), (0, -.10, 0), (0, -.19, 0)], [.024, .021, .020], 10); box(name, "wood_table_001", (0, -.197, -.016), (.042, .026, .085), .008, 2)
    k = "Part_WindKey"; tube(k, "brass", [(0, 0, 0), (0, 0, .05)], .007, 8); [ball(k, "brass", (s * .026, 0, .062), (.028, .022, .006), None, 16, 8) for s in (-1, 1)]
doll()

for i, L in enumerate((1.0, .84, .70, .52)):                                                     # 도, 레, 미, 솔. 매단 곳이 원점이다.
    g = f"Part_Chime{i}"; tube(g, "iron", [(0, 0, 0), (0, -.07, 0), (0, -.14, 0)], .003, 6)
    lathe(g, "verdigris", (0, -.14 - L, 0), [(.026, 0), (.034, 0), (.034, L * .5), (.034, L - .01), (.028, L), (0, L)], 22); lathe(g, "brass", (0, -.20, 0), [(.036, 0), (.038, .008), (.036, .016)], 22)
    u = i / 4; box(g, "dark_wood", (0, -.14 - L * .5, -.040), (.17, .17, .012), .004); card(g, "note", .15, .15, (u, 0, u + .25, 1), (0, -.14 - L * .5, -.0475))
for i in range(4): card(f"Part_Note{i}", "note_glow", .20, .20, (i / 4, 0, i / 4 + .25, 1))
card("Part_Halo", "halo", 1, 1)
lathe("Part_FountainCap", "stone", (0, 0, 0), [(.29, 0), (.30, .02), (.27, .10), (.18, .17), (.09, .20), (.06, .24), (.075, .29), (.05, .34), (0, .36)], 32, uvscale=2)
X = Matrix.Rotation(-math.pi / 2, 3, "X"); lathe("Part_Lens", "brass", (0, 0, .008), [(.075, 0), (.085, .002), (.088, .010), (.085, .018), (.075, .02)], 36, X); lathe("Part_Lens", "lens", (0, 0, .004), [(.076, 0), (.05, .006), (0, .009)], 36, X)
tube("Part_Lens", "brass", [(0, -.085, 0), (0, -.12, 0), (0, -.16, 0)], .008, 8); lathe("Part_Lens", "brass", (0, -.175, 0), [(0, 0), (.04, 0), (.04, .008), (.012, .016)], 20)
g = "Part_Wheel"; n = 60; w = .044; r = .086; v = [(x, r * math.sin(2 * math.pi * (i / n - .05)), -r * math.cos(2 * math.pi * (i / n - .05))) for i in range(n + 1) for x in (-w, w)]
add(g, "digits", v, [[2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1] for i in range(n)], [[(0, i / n), (0, (i + 1) / n), (1, (i + 1) / n), (1, i / n)] for i in range(n)], smooth=True)
for s in (-1, 1): lathe(g, "brass", (s * w, 0, 0), [(r + .003, 0), (r + .003, .006), (0, .006)], 40, Matrix.Rotation(-s * math.pi / 2, 3, "Z"))
g = "Part_Lever"; tube(g, "brass", [(0, 0, 0), (0, .05, -.03), (0, .12, -.05)], .010, 10); ball(g, "doll_coat", (0, .135, -.055), .024)
box("Part_Cover", "dark_wood", (0, 0, 0), (1.17, .93, .022), .003); box("Part_Cover", "dark_wood", (0, 0, -.012), (1.0, .76, .020), .016); lathe("Part_Cover", "brass", (0, 0, -.02), [(.11, 0), (.12, .006), (.10, .014), (0, .016)], 32, X)
n = 64; add("Part_BigDial", "dial", [(0, 0, 0)] + [(math.sin(2 * math.pi * i / n), math.cos(2 * math.pi * i / n), 0) for i in range(n)], [[0, 1 + i, 1 + (i + 1) % n] for i in range(n)], uv_of=lambda p, i: (.5 + p[0] * .485, .5 + p[1] * .485))
card("Part_MoonMarks", "moonmarks", 2, 2); card("Part_Blueprint", "blueprint", .92, .66); card("Part_Letter", "letter", .30, .40)
pieces = [[(-.5, .5), (-.05, .5), (-.15, .1), (-.5, .05)], [(-.05, .5), (.5, .5), (.5, .12), (.2, .05), (-.15, .1)], [(-.5, .05), (-.15, .1), (-.1, -.2), (-.2, -.5), (-.5, -.5)], [(-.15, .1), (.2, .05), (.25, -.25), (-.1, -.2)], [(.2, .05), (.5, .12), (.5, -.5), (-.2, -.5), (-.1, -.2), (.25, -.25)]]
for i, p in enumerate(pieces): add(f"Part_Drawing{i + 1}", "drawing", [(x * .72, y * .54, 0) for x, y in p], [list(range(len(p)))], [[(x + .5, y + .5) for x, y in p]])

export(out, "Mansion")
