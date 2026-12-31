"""Poly Haven glTF를 모바일용 FBX로 바꾼다.

  blender -b --factory-startup --python tools/blender/convert_props.py -- <소재 폴더>/models <출력 폴더>

앞면이 Unity의 -Z를 보게 돌리고, 삼각형 수를 줄이고, 원점은 원본(바닥 중앙이나 걸이 위치)을 유지한다.
"""
import bpy, math, sys
from pathlib import Path

src, out = (Path(p) for p in sys.argv[sys.argv.index("--") + 1:][:2])
out.mkdir(parents=True, exist_ok=True)
# 출력 이름: (모델, 목표 삼각형 수 또는 None, 남길 부분 이름, 뺄 부분 이름)
PROPS = {
    "Clock": ("vintage_grandfather_clock_01", None, "Body", None),
    "Chandelier2": ("Chandelier_02", 12000, "", None), "ArmChair": ("ArmChair_01", None, "", None), "Ottoman": ("Ottoman_01", 2500, "", None),
    "Cabinet": ("GothicCabinet_01", None, "", None), "Commode": ("GothicCommode_01", None, "", None), "Console": ("ClassicConsole_01", None, "", None),
    "FrameWide": ("fancy_picture_frame_01", None, "", None), "FrameTall": ("fancy_picture_frame_02", 8000, "", None), "Mirror": ("ornate_mirror_01", 6000, "", None),
    "BrassVase": ("brass_vase_01", 4000, "", None), "CeramicVase": ("antique_ceramic_vase_01", 4000, "", None), "Plant": ("potted_plant_02", 12000, "", None),
    "Candle3": ("brass_candleholders", None, "holder_02", None), "Candelabra": ("brass_candleholders", 9000, "holder_03", None),
    "OilLamp": ("vintage_oil_lamp", None, "", "glass"), "Bust": ("marble_bust_01", 8000, "", None), "MantelClock": ("mantel_clock_01", 7000, "", "glass"),
    "TallTable": ("side_table_tall_01", 3500, "", None), "FrameOval": ("hanging_picture_frame_03", 5000, "", "glass"), "Encyclopedia": ("book_encyclopedia_set_01", 6000, "", None),
}
tris = lambda o: (o.data.calc_loop_triangles(), len(o.data.loop_triangles))[1]

for name, (model, target, keep, drop) in PROPS.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(src / model / f"{model}.gltf"))
    for o in list(bpy.data.objects):
        if o.type != "MESH" or keep not in o.name or (drop and drop in o.name): bpy.data.objects.remove(o)
    parts = list(bpy.data.objects); total = sum(map(tris, parts))
    for o in parts:
        o.data = o.data.copy()
        if target and tris(o) > 100:
            ratio = target / total
            if o.name.endswith("_dirt"): ratio = 1200 / tris(o)         # 화분 흙이 삼각형의 대부분을 차지한다.
            elif model == "potted_plant_02": ratio = min(1, target / 16000)
            if ratio < 1:
                m = o.modifiers.new("d", "DECIMATE"); m.ratio = ratio; m.use_collapse_triangulate = True
    bpy.ops.object.select_all(action="SELECT"); bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.convert(target="MESH")
    if len(parts) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = name
    if "candle" in name.lower():                                       # 묶음 속 위치를 버리고 받침 중앙을 원점으로
        bpy.ops.object.transform_apply(); xs = [v.co.x for v in o.data.vertices]; o.location.x = -(min(xs) + max(xs)) / 2; bpy.ops.object.transform_apply()
    if name == "Clock":                                                # 유리가 불투명하게 보여 문자판을 가린다.
        glass = [i for i, s in enumerate(o.material_slots) if "glass" in s.name]
        import bmesh
        b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.delete(b, geom=[f for f in b.faces if f.material_index in glass], context="FACES"); b.to_mesh(o.data); b.free()
        for i in glass: o.active_material_index = i; bpy.ops.object.material_slot_remove()
    o.rotation_mode = "XYZ"; o.rotation_euler.z += math.pi
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    while len(o.data.uv_layers) > 1: o.data.uv_layers.remove(o.data.uv_layers[-1])
    for s in o.material_slots: s.material.name = s.material.name.split(".")[0]
    bpy.ops.export_scene.fbx(filepath=str(out / f"{name}.fbx"), use_selection=True, bake_space_transform=True, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", use_tspace=False, path_mode="STRIP", apply_scale_options="FBX_SCALE_ALL", bake_anim=False)
    print(f"PROP {name} {total} -> {tris(o)} {[round(x, 2) for x in o.dimensions]} {[s.name for s in o.material_slots]}")
