"""Poly Haven glTF를 모바일용 FBX로 바꾼다.

  blender -b --factory-startup --python tools/blender/convert_props.py -- <소재 폴더>/models <출력 폴더> [이름 ...]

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
    "FrameWide": ("fancy_picture_frame_01", None, "", None), "Mirror": ("ornate_mirror_01", 6000, "", None),
    "BrassVase": ("brass_vase_01", 4000, "", None), "CeramicVase": ("antique_ceramic_vase_01", 4000, "", None), "Plant": ("potted_plant_02", 12000, "", None),
    "Candle3": ("brass_candleholders", None, "holder_02", None), "Candelabra": ("brass_candleholders", 9000, "holder_03", None),
    "OilLamp": ("vintage_oil_lamp", None, "", "glass"), "Bust": ("marble_bust_01", 8000, "", None), "MantelClock": ("mantel_clock_01", 7000, "", "glass"),
    "TallTable": ("side_table_tall_01", 3500, "", None), "FrameOval": ("hanging_picture_frame_03", 5000, "", "glass"), "Encyclopedia": ("book_encyclopedia_set_01", 6000, "", None),
    # 공방
    "Workbench": ("WoodenTable_03", 5000, "", None), "Vice": ("bench_vice_01", 5000, "", None), "Saw": ("handsaw_wood", 1500, "", None), "Mallet": ("wooden_hammer_01", 1200, "", None),
    "Hammer": ("cross_pein_hammer", 1200, "", None), "Wrench": ("adjustable_wrench", 1500, "", None), "WornShelf": ("wooden_bookshelf_worn", 5000, "", None),
    "Stool": ("wooden_stool_01", 2500, "", None), "Lantern": ("Lantern_01", 3200, "", "glass"), "AlarmClock": ("alarm_clock_01", 2400, "", "glass"), "WallClock": ("wall_clock", 2400, "", "glass"),
    "Drawers": ("drawer_cabinet", 4000, "", None), "Stove": ("barrel_stove", 4000, "", None), "Crate": ("wooden_crate_02", 1500, "", None), "BrassPot": ("brass_pot_01", 3000, "", None), "PhoneClock": ("vintage_telephone_wall_clock", 3200, "", "glass"),
    # 안뜰
    "Fern": ("fern_02", 5000, "", None), "Shrub": ("shrub_03", 4000, "", None), "Sorrel": ("shrub_sorrel_01", 2500, "", None), "PlanterBox": ("planter_box_01", 2500, "", None), "StreetLamp": ("street_lamp_01", 3500, "", "glass"),
    "GothicStatue": ("gothic_statue", 6500, "", None), "ClayPot": ("planter_pot_clay", 1500, "", None),
    "WoodLantern": ("wooden_lantern_01", 4000, "", "glass"), "YardBench": ("painted_wooden_bench", 4000, "", None),
}
# 맵 2. 1cm를 0.3m로 키워 쓰므로 Unity에서 30배로 놓는다.
KITCHEN = {
    "Apple": ("food_apple_01", 5000, "", None), "Lemon": ("lemon", 3000, "", None), "SweetPotato": ("sweet_potato", None, "", None), "CuttingBoard": ("wooden_cutting_board", 2500, "", None), "WoodenSpoon": ("wooden_spoon", 3500, "", None),
    "Pan": ("brass_pan_01", 3500, "", None), "EnamelPot": ("pot_enamel_01", 7000, "", None), "FishKnife": ("fish_knife", 1500, "", None), "Plate": ("carved_wooden_plate", None, "", None), "SmallTable": ("small_wooden_table_01", 2500, "", None),
    "KitchenChair": ("painted_wooden_chair_01", None, "", None), "HerbPot": ("potted_plant_04", 8000, "", None), "PlanterLong": ("planter_box_02", 6000, "", None), "Cleaner": ("multi_cleaner_bottle", 4000, "", None), "Bowl": ("wooden_bowl_01", 4000, "", None),
    "Teapot": ("tea_set_01", 5000, "teapot", None), "Cup": ("tea_set_01", 3000, "cup_small_01", None), "Saucer": ("tea_set_01", 2000, "saucer_circular_03", None), "SugarCup": ("tea_set_01", 3500, "sugar_cup", None),
    "Gazania": ("flower_gazania", 5000, "flower_gazania_a", None), "Gazania2": ("flower_gazania", 5000, "flower_gazania_c", None), "Iceplant": ("crystalline_iceplant", 4000, "iceplant_a", None), "ClayPot": ("planter_pot_clay", 1500, "", None),
}
# 맵 3. 실제 크기로 쓴다.
NEWYEAR = {
    "TeaTable": ("chinese_tea_table", 3000, "", None), "Wardrobe": ("chinese_cabinet", 6000, "", None), "Vase1": ("ceramic_vase_01", 2500, "", None), "Vase3": ("ceramic_vase_03", 2500, "", None),
    "Jug": ("jug_01", 2500, "", None), "BowlA": ("wooden_bowl_01", 1800, "", None), "BowlB": ("wooden_bowl_02", 1800, "", None), "Pear": ("food_pears_asian_01", 2500, "", None), "Apple": ("food_apple_01", 1600, "", None), "Ladle": ("wooden_spoon", 1000, "", None),
    "Basket": ("wicker_basket_01", 3600, "", None), "Basket2": ("wicker_basket_02", 3600, "", None), "Bucket": ("wooden_bucket_01", 2200, "", None), "Barrel": ("wooden_barrels_01", 3000, "barrel01", None), "Board": ("wooden_cutting_board", 1200, "", None),
    "FirePit": ("stone_fire_pit", 3900, "", None), "Broom": ("wooden_broom", 2000, "", None), "Stump": ("tree_stump_01", 2800, "", None), "Axe": ("wooden_axe", 1500, "", None), "Bench": ("painted_wooden_bench", 3000, "", None),
    "Onion": ("yellow_onion", 2000, "", None),
}
CENTER = {"Pear", "Onion", "Barrel", "Teapot", "Cup", "Saucer", "SugarCup", "Gazania", "Gazania2", "Iceplant", "SweetPotato", "Lemon"}      # 묶음 속 위치를 버리고 바닥 가운데를 원점으로
if "Kitchen" in str(out): PROPS = KITCHEN
if "NewYear" in str(out): PROPS = NEWYEAR
only = sys.argv[sys.argv.index("--") + 3:]                             # 이름을 더 적으면 그것만 바꾼다.
tris = lambda o: (o.data.calc_loop_triangles(), len(o.data.loop_triangles))[1]

for name, (model, target, keep, drop) in PROPS.items():
    if only and name not in only: continue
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
    if name in CENTER:
        bpy.ops.object.transform_apply(); lo, hi = ([f(v.co[i] for v in o.data.vertices) for i in range(3)] for f in (min, max)); o.location = (-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, -lo[2]); bpy.ops.object.transform_apply()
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
