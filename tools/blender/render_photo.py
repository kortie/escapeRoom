"""벽에 걸린 가족사진을 렌더링한다. 시계는 게임과 같은 모델, 문자판, 바늘을 쓴다.

  blender -b --factory-startup --python tools/blender/render_photo.py -- <모델 폴더> <그림 폴더> <출력 png>
"""
import bpy, math, sys
from mathutils import Vector
models, tex, out = sys.argv[sys.argv.index("--") + 1:][:3]
MINUTES = 3 * 60 + 40                                                  # MansionContent.ClockAnswer와 같아야 한다.
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene

def mat(name, color=(.5, .5, .5), rough=.7, image=None, scale=None, metal=0):
    m = bpy.data.materials.new(name); m.use_nodes = True; n = m.node_tree; b = next(x for x in n.nodes if x.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*color, 1); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    if image:
        t = n.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(f"{tex}/{image}"); n.links.new(t.outputs[0], b.inputs["Base Color"])
        if scale:
            c, p = n.nodes.new("ShaderNodeTexCoord"), n.nodes.new("ShaderNodeMapping"); p.inputs["Scale"].default_value = scale; n.links.new(c.outputs["UV"], p.inputs[0]); n.links.new(p.outputs[0], t.inputs[0])
    return m

def load(file, keep=None):
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f"{models}/{file}.fbx"); new = [o for o in bpy.data.objects if o not in before]
    for o in new:
        if keep and o.name.split(".")[0] not in keep: bpy.data.objects.remove(o)
    return [o for o in bpy.data.objects if o not in before]

# FBX를 다시 읽으면 Blender의 -Y가 Unity의 +Z다. 앞면(-Z)은 +Y를 보므로 카메라를 +Y 쪽에 둔다.
SC = 1.08; wood = mat("c", image="vintage_grandfather_clock_01_diff.jpg", rough=.45); iron, brass, dial = mat("i", (.01, .01, .01), .4), mat("b", (.6, .4, .15), .3, metal=1), mat("d", image="dial_diff.jpg", rough=.5)
clock = load("Clock")[0]; clock.scale *= SC; clock.data.materials[0] = wood
face = Vector((0, .1425 * SC + .004, 1.735 * SC))
parts = {o.name.split(".")[0]: o for o in load("Mansion_Parts", {"Dial", "HourHand", "MinuteHand"})}
for o in parts.values():
    o.location = face
    for s in o.material_slots: s.material = {"dial": dial, "brass": brass}.get(s.material.name.split(".")[0], iron)
def turn(o, deg):                                                      # +Y에서 볼 때 시계 방향
    from mathutils import Matrix
    o.matrix_world = Matrix.Translation(face) @ Matrix.Rotation(-math.radians(deg), 4, "Y") @ o.matrix_world.to_3x3().to_4x4()
bpy.context.view_layer.update(); turn(parts["HourHand"], MINUTES / 2); turn(parts["MinuteHand"], MINUTES % 60 * 6)

def person(x, y, h, coat, hair, skin, child=False):
    """시계를 올려다보는 뒷모습. 단위는 키 h에 대한 비율."""
    def blob(name, els, m, res=.018):
        d = bpy.data.metaballs.new(name); d.resolution = d.render_resolution = res; d.threshold = .4; o = bpy.data.objects.new(name, d); bpy.context.collection.objects.link(o)
        for p, r, s in els:
            e = d.elements.new(type="ELLIPSOID"); e.co = Vector(p) * h; e.radius = r * h * 1.5; e.size_x, e.size_y, e.size_z = s
        o.location = (x, y, 0); bpy.context.view_layer.update(); bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.convert(target="MESH")
        o = bpy.context.view_layer.objects.active; o.data.materials.clear(); o.data.materials.append(m); [setattr(p, "use_smooth", True) for p in o.data.polygons]
        t = bpy.data.textures.new("w", "CLOUDS"); t.noise_scale = .07; q = o.modifiers.new("w", "DISPLACE"); q.texture = t; q.strength = .012 if m is coat else .006; return o
    k = 1.25 if child else 1
    head = .90 if not child else .87
    blob("head", [((0, 0, head), .070 * k, (.86, .95, 1.1)), ((0, -.02, head - .055 * k), .045 * k, (.8, .8, 1)), ((.066 * k, 0, head - .005), .016 * k, (.6, .9, 1.2)), ((-.066 * k, 0, head - .005), .016 * k, (.6, .9, 1.2)), ((0, 0, head - .10 * k), .035, (1, 1, 1.4))], skin, .010)
    hairs = [((0, .012, head + .018), .073 * k, (.93, .98, 1.02))]
    if child: hairs += [((s * .085, .012, head - .055 - .035 * i), .030 - .004 * i, (1, 1, 1.2)) for s in (-1, 1) for i in range(4)]
    blob("hair", hairs, hair, .010)
    w = .115 if not child else .095
    body = [((0, 0, .74), .075, (1.55, .85, .8)), ((s := w, 0, .755), .052, (1, 1, 1)), ((-w, 0, .755), .052, (1, 1, 1)), ((0, 0, .64), .085, (1.35, .85, 1.3)), ((0, 0, .52), .085, (1.3, .9, 1.2)), ((0, 0, .40), .09, (1.35, 1, 1.2)), ((0, 0, .28), .09 * k, (1.35, 1.05, 1.2))]
    arms = [((-w - .025 - .012 * i, 0, .70 - .055 * i), .037 - .002 * i, (1, 1, 1.3)) for i in range(6)]
    arms += [((w + .02 + .028 * i, -.012 * i, .745 + .012 * i), .036 - .002 * i, (1.3, 1, 1)) for i in range(6)] if child else [((w + .03 + .014 * i, -.005 * i, .70 - .045 * i), .037 - .002 * i, (1, 1, 1.3)) for i in range(5)]
    blob("body", body + arms, coat)
    hx = (w + .02 + .028 * 6.4, -.08, .82) if child else (-w - .10, 0, .38)
    blob("hand", [(hx, .024, (1.2, .8, 1))], skin, .010)
    if not child: blob("collar", [((0, .0, .80), .040, (1.2, 1, .6))], mat("shirt", (.75, .72, .66)), .010)

coat, dress = mat("coat", (.045, .04, .045), .9), mat("dress", (.55, .46, .42), .9)
# +Y에서 보면 Blender +X가 왼쪽이다. 사람은 화면 왼쪽(+X), 시계는 오른쪽.
person(1.10, .30, 1.74, coat, mat("grey", (.30, .29, .28), .6), mat("skin", (.55, .34, .25), .6))
felt = mat("felt", (.05, .042, .04), .95)
def hat(x, y, z):
    rings = [(.0, .115), (.050, .125), (.078, .118), (.088, .09), (.092, .03), (.096, .004), (.135, -.006), (.158, .004), (.158, -.004), (.09, -.012)]; n = 40
    v = [(x + r * math.sin(2 * math.pi * i / n) * .95, y + r * math.cos(2 * math.pi * i / n) * 1.12, z + h) for r, h in rings for i in range(n)]
    f = [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(rings) - 1) for i in range(n)]
    me = bpy.data.meshes.new("hat"); me.from_pydata(v, [], f); me.materials.append(felt); [setattr(p, "use_smooth", True) for p in me.polygons]; o = bpy.data.objects.new("hat", me); bpy.context.collection.objects.link(o)
hat(1.10, .315, 1.575)
before = set(bpy.data.objects); person(.0, 0, 1.12, dress, mat("dark", (.03, .02, .015), .45), mat("skin2", (.62, .40, .30), .6), True)
for o in set(bpy.data.objects) - before: o.scale.x *= -1; o.location = (.56, .34, .52)                                   # 의자에 올라서 시계로 손을 뻗는다.
bpy.ops.mesh.primitive_cube_add(size=1, location=(.56, .34, .47)); st = bpy.context.object; st.scale = (.42, .36, .06); st.data.materials.append(wood)

def plane(m, loc, size, rot, uv):
    bpy.ops.mesh.primitive_plane_add(size=1, location=loc, rotation=rot); o = bpy.context.object; o.scale = (*size, 1); o.data.materials.append(m); return o
plane(mat("wall", image="wallpaper_diff.jpg", scale=(4.8, 2.0, 1), rough=.8), (.5, -.235, 1.9), (6, 3.8), (-math.pi / 2, 0, math.pi), None)
plane(mat("floor", (.2, .12, .07), .4), (.5, 2, 0), (6, 6), (0, 0, 0), None)
def light(loc, at, size, power):
    d = bpy.data.lights.new("l", "AREA"); d.size = size; d.energy = power; o = bpy.data.objects.new("l", d); bpy.context.collection.objects.link(o); o.location = loc; o.rotation_euler = (Vector(at) - o.location).to_track_quat("-Z", "Y").to_euler()
light((2.6, 2.4, 2.9), (.3, 0, 1.4), .9, 95); light((-1.8, 2.8, 2.2), (.2, 0, 1.4), 1.6, 34)
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[1].default_value = .22
cam = bpy.data.cameras.new("c"); cam.lens = 50; co = bpy.data.objects.new("c", cam); bpy.context.collection.objects.link(co); target = Vector((.46, 0, 1.50)); co.location = (.46, 2.75, 1.58)
co.rotation_euler = (target - co.location).to_track_quat("-Z", "Y").to_euler(); cam.dof.use_dof = True; cam.dof.focus_distance = 2.62; cam.dof.aperture_fstop = 4; sc.camera = co
sc.render.engine = "CYCLES"; sc.cycles.samples = 48; sc.cycles.use_denoising = True; sc.render.resolution_x, sc.render.resolution_y = 1024, 760; sc.render.threads_mode = "FIXED"; sc.render.threads = 20
sc.view_settings.view_transform = "Standard"; sc.render.filepath = out; bpy.ops.render.render(write_still=True)
