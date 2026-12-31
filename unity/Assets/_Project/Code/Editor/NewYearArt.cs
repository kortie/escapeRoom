using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace EscapeRoom.Editor
{
    /// <summary>맵 3의 겉모습: 재질, 소품, 조명, 후처리. 달빛이 푸른 눈밭에 따뜻한 등불을 켠 섣달그믐 밤이다.</summary>
    static class NewYearArt
    {
        static readonly Color Moon = new Color(0.58f, 0.72f, 1f), Lamp = new Color(1f, 0.72f, 0.42f), Fire = new Color(1f, 0.52f, 0.20f);
        static ArtKit kit;
        static Transform world;

        public static ArtKit Kit => kit;
        public static void Begin() => kit = new ArtKit(NewYearScene.Folder, "NewYear", Define);

        static Material Define(ArtKit k, string name)
        {
            Color C(float r, float g, float b) => new Color(r, g, b);
            Material Plain(float r, float g, float b, float smooth, float metal = 0f) => k.Lit(name, C(r, g, b), metal, smooth);
            Material Shared(string source, Color tint, float smooth, float bump = 1f)
            {
                Material s = k.Lit(name, tint, 0f, smooth);
                s.SetTexture("_BaseMap", k.Texture(source + "_diff")); s.SetTexture("_BumpMap", k.Texture(source + "_nor")); s.SetFloat("_BumpScale", bump);
                if (k.Texture(source + "_nor")) s.EnableKeyword("_NORMALMAP");
                return s;
            }
            Material Lit(Color color, float glow) { Material g = k.Lit(name, Color.white, 0f, 0.15f); k.Glow(g, k.Texture(name + "_diff"), color * glow); return g; }
            Material Glowing(Color tint, Color glow, float smooth = 0.3f) { Material g = k.Lit(name, tint, 0f, smooth); k.Glow(g, null, glow); return g; }
            Material Dot(Color color, float alpha) { Material d = k.Make(name, "EscapeRoom/LightShaft"); d.SetColor("_BaseColor", new Color(color.r, color.g, color.b, alpha)); d.SetFloat("_Dot", 1f); return d; }
            Material m;
            switch (name)
            {
                // 집
                case "hinoki_planks": m = k.Lit(name, C(1f, 0.96f, 0.90f), 1f, 1.1f); k.Detail(m, 9f, 0.3f); break;
                case "beam": m = Shared("japanese_cedar_planks", C(0.66f, 0.52f, 0.40f), 0.28f); break;
                case "beam_red": m = Shared("japanese_cedar_planks", C(0.86f, 0.26f, 0.17f), 0.34f); break;
                case "clay_plaster": m = k.Lit(name, C(1f, 0.92f, 0.82f), 1f, 0.8f); k.Detail(m, 10f, 0.4f); break;
                case "clay_stove": m = Shared("clay_plaster", C(0.86f, 0.70f, 0.56f), 0.12f); break;
                case "white_plaster_rough_01": m = k.Lit(name, C(1f, 0.96f, 0.88f), 1f, 0.7f); break;
                case "plastered_stone_wall": m = k.Lit(name, Color.white, 1f, 0.8f); break;
                case "grey_roof_tiles_02": m = k.Lit(name, C(0.62f, 0.66f, 0.74f), 1f, 1f); break;
                case "tile_edge": m = Shared("detail", C(0.16f, 0.17f, 0.19f) * 1.4f, 0.35f, 0.4f); break;
                case "stone": m = Shared("detail", C(0.50f, 0.50f, 0.50f) * 1.3f, 0.18f, 0.9f); break;
                case "hanji": m = k.Lit(name, C(0.98f, 0.94f, 0.84f), 0f, 0.12f); break;
                case "hanji_glow": m = Shared("hanji", C(1f, 0.92f, 0.78f), 0.12f); k.Glow(m, k.Texture("hanji_diff"), C(1f, 0.62f, 0.30f) * 1.25f); break;
                case "paper_lamp": m = Shared("hanji", C(1f, 0.92f, 0.78f), 0.12f); k.Glow(m, k.Texture("hanji_diff"), C(1f, 0.70f, 0.38f) * 2.6f); break;
                case "dancheong_plain": m = Shared("detail", C(0.12f, 0.42f, 0.34f) * 1.3f, 0.3f, 0.3f); break;
                // 눈과 나무
                case "snow_03": m = k.Lit(name, C(0.94f, 0.97f, 1f), 1f, 0.55f); k.Detail(m, 12f, 0.3f); break;
                case "snow_soft": m = Shared("snow_03", C(1f, 1f, 1f), 0.22f, 0.45f); break;
                case "bark": m = k.Lit(name, C(0.86f, 0.80f, 0.76f), 0f, 0.12f); break;
                case "wood_light": case "wood_plank": m = Shared("hinoki_planks", C(0.92f, 0.76f, 0.56f), 0.25f, 0.7f); break;
                case "wood_cut": m = Shared("hinoki_planks", C(1f, 0.84f, 0.62f), 0.12f, 0.5f); break;
                case "straw": m = Shared("rough_linen", C(0.86f, 0.70f, 0.40f), 0.10f); break;
                case "straw_mat": m = Shared("rough_linen", C(0.80f, 0.64f, 0.36f), 0.08f); break;
                case "tree_needle": m = k.Cutout(k.Lit(name, C(0.62f, 0.80f, 0.74f), 0f, 0.15f)); break;
                case "tree_snow": m = Shared("tree_needle", Color.white, 0.2f); k.Cutout(m); m.SetTexture("_BaseMap", k.Texture("tree_snow_diff")); break;
                // 천
                case "rough_linen": m = k.Lit(name, C(1f, 0.98f, 0.93f), 1f, 0.6f); break;
                case "wool_boucle": m = Shared("wool", C(1f, 0.98f, 0.94f), 0.10f, 1f); break;
                case "quilt": case "saekdong": m = k.Lit(name, Color.white, 0f, 0.28f); break;
                case "silk_red": m = Shared("rough_linen", C(0.80f, 0.09f, 0.10f), 0.42f, 0.35f); break;
                case "silk_blue": m = Shared("rough_linen", C(0.12f, 0.26f, 0.68f), 0.42f, 0.35f); break;
                case "silk_yellow": m = Shared("rough_linen", C(0.98f, 0.72f, 0.14f), 0.42f, 0.35f); break;
                case "silk_green": m = Shared("rough_linen", C(0.14f, 0.52f, 0.28f), 0.42f, 0.35f); break;
                case "silk_pink": m = Shared("rough_linen", C(0.96f, 0.44f, 0.58f), 0.42f, 0.35f); break;
                case "gold_paper": m = Plain(0.95f, 0.70f, 0.26f, 0.72f, 0.9f); break;
                // 금속과 그릇
                case "brass": m = Brushed(C(0.88f, 0.66f, 0.30f), 0.78f); break;
                case "iron": m = Brushed(C(0.20f, 0.20f, 0.21f), 0.52f); break;
                case "bronze": m = k.Lit(name, C(1f, 0.96f, 0.88f), 1f, 1f); break;
                case "onggi": m = k.Lit(name, Color.white, 0f, 0.72f); break;
                case "ceramic": m = Plain(0.92f, 0.91f, 0.87f, 0.86f); break;
                case "celadon": m = Plain(0.55f, 0.70f, 0.62f, 0.88f); break;
                // 먹을 것
                case "rice_cake": m = Plain(0.97f, 0.96f, 0.92f, 0.50f); break;
                case "dough": m = Plain(0.95f, 0.89f, 0.76f, 0.36f); break;
                case "egg_shell": m = Plain(0.90f, 0.68f, 0.50f, 0.45f); break;
                case "egg_yellow": m = Plain(1f, 0.72f, 0.12f, 0.66f); break;
                case "egg_white": m = Plain(0.98f, 0.97f, 0.92f, 0.66f); break;
                case "broth": m = Plain(0.93f, 0.86f, 0.68f, 0.92f); break;
                case "green_onion": m = Plain(0.30f, 0.58f, 0.20f, 0.45f); break;
                case "persimmon": m = Plain(0.93f, 0.36f, 0.07f, 0.62f); break;
                case "corn": m = Shared("detail", C(0.95f, 0.70f, 0.16f) * 1.3f, 0.4f, 0.9f); break;
                case "carrot": m = Plain(0.95f, 0.42f, 0.08f, 0.35f); break;
                // 불
                case "coal": m = Plain(0.05f, 0.05f, 0.055f, 0.30f); break;
                case "ember": m = Glowing(C(0.2f, 0.05f, 0.02f), C(1f, 0.28f, 0.05f) * 3.2f); break;
                case "flame": m = Glowing(Color.black, C(1f, 0.36f, 0.05f) * 1.5f); m.SetFloat("_Cull", 0f); break;
                case "bulb": m = Glowing(C(1f, 0.9f, 0.7f), C(1f, 0.74f, 0.36f) * 4.5f); break;
                case "lantern_red": m = Glowing(C(0.70f, 0.05f, 0.04f), Color.black); k.Glow(m, k.Texture("lantern_diff"), C(1f, 0.055f, 0.02f) * 0.75f); break;
                case "lantern_blue": m = Glowing(C(0.05f, 0.12f, 0.62f), Color.black); k.Glow(m, k.Texture("lantern_diff"), C(0.03f, 0.10f, 1f) * 0.75f); break;
                // 몽실이와 인형
                case "sheep_skin": m = Plain(0.96f, 0.76f, 0.66f, 0.34f); break;
                case "cheek": m = Plain(0.98f, 0.50f, 0.46f, 0.3f); break;
                case "nose_pink": m = Plain(0.90f, 0.40f, 0.44f, 0.5f); break;
                case "mouth": m = Plain(0.36f, 0.12f, 0.12f, 0.3f); break;
                case "eye_black": m = Plain(0.02f, 0.02f, 0.025f, 0.92f); break;
                case "eye_white": m = Plain(0.97f, 0.97f, 0.95f, 0.8f); k.Glow(m, null, Color.white * 0.15f); break;
                case "horn": m = Plain(0.80f, 0.64f, 0.44f, 0.4f); break;
                case "hoof": m = Plain(0.24f, 0.16f, 0.13f, 0.5f); break;
                case "doll_horse": m = Painted(C(0.58f, 0.29f, 0.14f)); break;
                case "doll_horse2": m = Painted(C(0.80f, 0.58f, 0.40f)); break;
                case "doll_sheep": m = Painted(C(0.94f, 0.92f, 0.86f)); break;
                case "doll_monkey": m = Painted(C(0.52f, 0.32f, 0.17f)); break;
                case "doll_monkey2": m = Painted(C(0.96f, 0.76f, 0.58f)); break;
                case "doll_rooster": m = Painted(C(0.97f, 0.94f, 0.88f)); break;
                case "doll_tail": m = Painted(C(0.12f, 0.40f, 0.32f)); break;
                case "comb_red": m = Painted(C(0.86f, 0.12f, 0.08f)); break;
                case "beak": m = Painted(C(0.98f, 0.66f, 0.10f)); break;
                case "hair_dark": m = Plain(0.10f, 0.06f, 0.05f, 0.3f); break;
                case "hat_black": m = Plain(0.05f, 0.05f, 0.055f, 0.3f); break;
                case "bird_black": m = Plain(0.045f, 0.05f, 0.06f, 0.55f); break;
                case "bird_white": m = Plain(0.95f, 0.95f, 0.95f, 0.3f); break;
                case "bird_blue": m = Plain(0.07f, 0.22f, 0.50f, 0.68f); break;
                case "beak_black": m = Plain(0.06f, 0.06f, 0.06f, 0.5f); break;
                case "fire_pink": m = Plain(0.92f, 0.32f, 0.52f, 0.45f); break;
                case "fire_blue": m = Plain(0.24f, 0.40f, 0.86f, 0.45f); break;
                case "fire_red": m = Plain(0.86f, 0.13f, 0.13f, 0.45f); break;
                case "fire_orange": m = Plain(0.97f, 0.52f, 0.10f, 0.45f); break;
                // 읽어야 하는 그림은 밤에도 밝다.
                case "clues": case "ratio": case "gatesign": m = Lit(Color.white, 0.42f); break;
                case "dolltag": case "badges": m = Lit(Color.white, 0.12f); break;
                case "zodiac": case "wallclock": m = Lit(Color.white, 0.12f); break;
                case "digits": m = Lit(Color.white, 0.22f); break;
                case "screen": case "kite": case "yutboard": case "dancheong": m = Lit(Color.white, 0.06f); break;
                case "emblem": m = k.Additive(name, C(1f, 0.80f, 0.36f) * 2.2f); break;
                case "bell_glow": m = Dot(C(1f, 0.74f, 0.25f), 1.1f); break;
                case "dust": m = Dot(C(1f, 0.86f, 0.62f), 0.30f); break;
                case "snowflake": m = Dot(C(0.85f, 0.92f, 1f), 0.75f); break;
                case "steam": m = Dot(C(1f, 0.92f, 0.80f), 0.075f); break;
                case "spark": m = Dot(Color.white, 3.2f); break;
                case "burst": m = Dot(Color.white, 9f); break;
                case "flash": m = Dot(Color.white, 1.1f); break;
                default: m = null; break;
            }
            return m;

            Material Painted(Color c) { Material p = Shared("hinoki_planks", c * 1.15f, 0.55f, 0.25f); p.SetTexture("_BaseMap", null); return p; }
            Material Brushed(Color c, float smooth)
            {
                Material b = k.Lit(name, c, 1f, smooth);
                b.SetFloat("_Metallic", 1f); b.SetTexture("_BumpMap", k.Texture("brushed_nor")); b.SetFloat("_BumpScale", 0.12f); b.EnableKeyword("_NORMALMAP");
                return b;
            }
        }

        static Transform Zone(string name)
        {
            Transform art = world.Find("Art") ?? SceneKit.Group("Art", world);
            return kit.Root = art.Find(name) ?? SceneKit.Group(name, art);
        }

        public static GameObject Part(string name, Transform parent, Vector3 position, Quaternion rotation, float scale = 1f)
        {
            GameObject o = kit.Part(name, parent, position, rotation);
            o.transform.localScale *= scale;
            return o;
        }

        public static GameObject Part(string name, Transform parent, Vector3 position = default, float yaw = 0f, float scale = 1f) => Part(name, parent, position, Quaternion.Euler(0f, yaw, 0f), scale);

        /// <summary>빛으로 그린 문양.</summary>
        public static GameObject Emblem(int note, Transform parent, Vector3 position)
        {
            GameObject o = Part("Emblem" + note, parent, position);
            foreach (Renderer r in o.GetComponentsInChildren<Renderer>()) kit.Unlit(r, "emblem");
            return o;
        }

        /// <summary>쉬움에서 다음에 칠 종을 알려 주는 둥근 빛.</summary>
        public static GameObject Halo(Transform parent, Vector3 position, float size)
        {
            kit.Root = parent;
            float h = size / 2f;
            GameObject o = kit.Shape("Halo", new List<Vector3> { new Vector3(-h, -h, 0f), new Vector3(-h, h, 0f), new Vector3(h, h, 0f), new Vector3(h, -h, 0f) },
                new List<Vector2> { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, new List<int> { 0, 1, 2, 0, 2, 3 }, "bell_glow");
            o.transform.localPosition = position;
            return o;
        }

        static GameObject Put(string file, float x, float y, float z, float yaw = 0f, bool solid = false, float scale = 1f) => kit.Prop(file, x, y, z, yaw, scale, 0f, solid);

        public static void Dress(Transform root)
        {
            world = root;
            foreach (string z in new[] { "Room", "Kitchen", "Yard", "Hill" })
            {
                Zone(z);
                kit.Place(kit.Model("NewYear_" + z), z + "Shell", Vector3.zero, 0f, 1f, z == "Room" || z == "Kitchen" ? 1f : 0.42f);
            }
            Zone("Outside");
            kit.Place(kit.Model("NewYear_Far"), "Far", Vector3.zero, 0f, 1f, 0.05f);
            kit.Place(kit.Model("NewYear_Pines"), "Pines", Vector3.zero, 0f, 1f, 0f);
            RoomProps(); KitchenProps(); YardProps();
            Lights();
            Atmosphere();
            Probes();
        }

        static void RoomProps()
        {
            Zone("Room");
            Put("TeaTable", 0f, 0f, 3.4f, 0f, true, 0.72f);
            Put("BowlA", 0f, 0.36f, 3.4f, 20f); // 과일 그릇
            Put("Pear", 0.05f, 0.385f, 3.44f, 30f); Put("Pear", -0.06f, 0.385f, 3.36f, 160f); Put("Apple", -0.03f, 0.39f, 3.48f, 80f, false, 0.9f); Put("Apple", 0.0f, 0.45f, 3.40f, 10f, false, 0.85f);
            Put("Jug", 0.20f, 0.36f, 3.22f, 200f, false, 0.8f);
            Put("Wardrobe", 3.68f, 0f, 1.7f, 90f, true, 0.76f);
            Put("Vase1", -3.62f, 0f, 6.45f, 0f, true, 1.2f);
            Put("Vase3", -1.36f, 0.62f, 6.66f, 40f, false, 0.85f);
            Put("Basket", 2.85f, 0f, 6.55f, 15f, true, 1.3f);
        }

        static void KitchenProps()
        {
            Zone("Kitchen");
            Put("Barrel", 4.72f, 0f, 1.0f, 30f, true, 0.85f); Put("Bucket", 5.05f, 0f, 1.65f, 70f, true, 0.9f);
            Put("Board", 5.35f, 0.73f, 6.5f, 8f); Put("Onion", 5.30f, 0.77f, 6.48f, 0f); Put("Onion", 5.42f, 0.77f, 6.55f, 140f);
            Put("Basket2", 6.88f, 0.73f, 6.62f, 30f, false, 0.8f);
            Put("Ladle", 8.62f, 0.76f, 2.95f, 70f, false, 1.2f); Put("Broom", 7.7f, 0.12f, 6.86f, 6f);
            Put("Jug", 5.55f, 0.605f, 0.5f, 140f); Put("BowlB", 6.75f, 0.605f, 0.56f, 0f, false, 1.3f);
        }

        static void YardProps()
        {
            Zone("Yard");
            Put("FirePit", 5.2f, 0.12f, 14.4f, 20f, true);
            Put("Stump", 6.2f, 0.05f, 15.5f, 40f, true, 0.55f); Put("Stump", 4.05f, 0.05f, 15.35f, 200f, true, 0.5f);
            Put("Bench", 5.0f, 0f, 16.4f, 180f, true, 1.05f);
            Put("Stump", -7.0f, 0.06f, 9.4f, 120f, true, 0.7f); Put("Axe", -6.95f, 0.42f, 9.4f, 30f);
            Put("Broom", -4.0f, 0.14f, 7.40f, 0f);
        }

        // ---- 조명 ----

        static void Lights()
        {
            Material night = kit.Make("night_sky", "Skybox/Panoramic");
            night.SetTexture("_MainTex", kit.Texture("sky_diff"));
            night.SetFloat("_Exposure", 1.25f); night.SetFloat("_Rotation", 0f);
            UnityEditor.EditorUtility.SetDirty(night);
            RenderSettings.skybox = night;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 2.2f; // 아이가 무서워하지 않게 밤이라도 넉넉히 밝다.
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.075f, 0.105f, 0.20f);
            RenderSettings.fogDensity = 0.011f;

            kit.Root = SceneKit.Group("Lights", world);
            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.transform.SetParent(kit.Root, false);
            moon.transform.rotation = Quaternion.LookRotation(-(Quaternion.Euler(-34f, 38f, 0f) * Vector3.forward)); // 하늘 그림의 달과 같은 자리
            moon.type = LightType.Directional; moon.color = Moon; moon.intensity = 1.35f; moon.lightmapBakeType = LightmapBakeType.Baked; moon.shadows = LightShadows.Soft; moon.shadowAngle = 1.5f;
            void Panel(string name, Vector3 at, Vector2 size, Color color, float intensity, float range)
            {
                var l = new GameObject(name).AddComponent<Light>();
                l.transform.SetParent(kit.Root, false); l.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.down, Vector3.forward));
                l.type = LightType.Rectangle; l.areaSize = size; l.color = color; l.intensity = intensity; l.range = range; l.lightmapBakeType = LightmapBakeType.Baked;
            }
            // 안방: 종이등 둘과 천장에 되비친 빛
            kit.Bulb("RoomLamp1", new Vector3(-3.05f, 0.95f, 1.15f), Lamp, 4.4f, 8f, 0.2f);
            kit.Bulb("RoomLamp2", new Vector3(3.05f, 0.95f, 5.95f), Lamp, 4.4f, 8f, 0.2f);
            Panel("RoomBounce", new Vector3(0f, 2.55f, 3.5f), new Vector2(5f, 4.6f), new Color(1f, 0.90f, 0.76f), 7f, 9f);
            // 부엌: 아궁이 불과 등잔
            foreach (float z in new[] { 2.2f, 4.1f }) kit.Bulb("StoveFire", new Vector3(7.95f, 0.30f, z), Fire, 1.3f, 5f, 0.1f);
            Panel("KitchenBounce", new Vector3(7.4f, 2.5f, 3.8f), new Vector2(3f, 4f), new Color(1f, 0.88f, 0.72f), 8.5f, 9f);
            // 마당: 청사초롱 다섯, 화톳불, 처마 밑 전구
            foreach ((float x, float y, float z) in new[] { (-1.2f, 2.05f, 8.2f), (4.3f, 2.05f, 8.2f), (0.75f, 2.2f, 19f), (3.65f, 2.2f, 19f), (-2.98f, 1.7f, 16.6f) }) kit.Bulb("Lantern", new Vector3(x, y - 0.35f, z - 0.25f), Lamp, 3.4f, 9f, 0.15f);
            kit.Bulb("Campfire", new Vector3(5.2f, 0.62f, 14.4f), Fire, 5.5f, 10f, 0.2f);
            kit.Bulb("StringLeft", new Vector3(-3.8f, 2.3f, 12.4f), Lamp, 3.6f, 10f, 0.8f); kit.Bulb("StringMiddle", new Vector3(3.2f, 2.5f, 12f), Lamp, 2.6f, 9f, 0.8f); kit.Bulb("StringRight", new Vector3(9.4f, 2.5f, 13.6f), Lamp, 4.6f, 10f, 0.8f);
            kit.Bulb("DoorGlow", new Vector3(1.1f, 1.5f, 7.9f), Lamp, 2.2f, 6f, 0.4f);
            // 언덕: 종각 안의 등과 폭죽 받침 앞의 등
            foreach ((float x, float z) in new[] { (5.2f, 26.7f), (7.8f, 26.7f), (5.2f, 29.3f), (7.8f, 29.3f) }) kit.Bulb("Pavilion", new Vector3(x, 2.3f, z), Lamp, 2.6f, 7f, 0.2f);
            kit.Bulb("StandLamp", new Vector3(-2.6f, 1.9f, 26.2f), Lamp, 4.2f, 8f, 0.3f); kit.Bulb("PathLamp", new Vector3(2.4f, 2.2f, 23.2f), Lamp, 3f, 8f, 0.4f);
        }

        static void Atmosphere()
        {
            Zone("Room"); kit.Dust(new Vector3(0f, 1.4f, 3.5f), new Vector3(7f, 2f, 6f));
            Zone("Kitchen"); Steam("PotSteam", kit.Root, new Vector3(9.18f, 0.98f, 4.1f), 0.28f, 8f); Embers(new Vector3(8.2f, 0.2f, 4.1f), 0.12f, 2f);
            Zone("Yard"); Snow(new Vector3(1.5f, 6.5f, 13.6f), new Vector3(20f, 0.2f, 13f), 260);
            Embers(new Vector3(5.2f, 0.4f, 14.4f), 0.3f, 9f);
            Zone("Hill"); Snow(new Vector3(2f, 6.5f, 27f), new Vector3(20f, 0.2f, 14f), 260);

            kit.Root = SceneKit.Group("Mood", world);
            kit.Volume("Post", 0f, p =>
            {
                var tone = p.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.Neutral;
                var bloom = p.Add<Bloom>(true); bloom.threshold.value = 1.05f; bloom.intensity.value = 0.6f; bloom.scatter.value = 0.66f; bloom.tint.value = new Color(1f, 0.92f, 0.80f); bloom.highQualityFiltering.value = false;
                var color = p.Add<ColorAdjustments>(true); color.postExposure.value = 0.45f; color.contrast.value = 10f; color.saturation.value = 12f;
                var white = p.Add<WhiteBalance>(true); white.temperature.value = 0f;
                var vignette = p.Add<Vignette>(true); vignette.intensity.value = 0.18f; vignette.smoothness.value = 0.55f;
            });
        }

        /// <summary>순한 모드는 조금 더 밝게, 불꽃놀이가 시작되면 온 언덕이 환해진다.</summary>
        public static (Volume gentle, Volume wake) Moods()
        {
            kit.Root = world.Find("Mood");
            Volume gentle = kit.Volume("Gentle", 1f, p => { var c = p.Add<ColorAdjustments>(); c.postExposure.Override(0.85f); c.contrast.Override(2f); p.Add<Vignette>().intensity.Override(0.05f); });
            Volume wake = kit.Volume("Wake", 2f, p => { var c = p.Add<ColorAdjustments>(); c.colorFilter.Override(new Color(1f, 0.94f, 0.90f)); c.postExposure.Override(0.75f); p.Add<Bloom>().intensity.Override(0.9f); p.Add<WhiteBalance>().temperature.Override(10f); });
            return (gentle, wake);
        }

        static void Probes()
        {
            kit.Root = SceneKit.Group("Probes", world);
            var at = new List<Vector3>();
            void Fill(float x0, float x1, int nx, float z0, float z1, int nz, params float[] ys)
            {
                for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) foreach (float y in ys) at.Add(new Vector3(Mathf.Lerp(x0, x1, i / (nx - 1f)), y, Mathf.Lerp(z0, z1, j / (nz - 1f))));
            }
            Fill(-3.8f, 3.8f, 7, 0.25f, 6.75f, 6, 0.25f, 1.1f, 2.3f);
            Fill(4.45f, 9.6f, 6, 0.25f, 6.75f, 6, 0.3f, 1.1f, 2.3f);
            Fill(-8.1f, 11.1f, 12, 7.8f, 19.6f, 8, 0.35f, 1.4f, 3.2f);
            Fill(-7.8f, 11.8f, 11, 20.6f, 33.6f, 8, 0.35f, 1.4f, 3.4f);
            Fill(-14f, 16f, 4, 8f, 38f, 4, 5f);
            kit.Probes(at);
            kit.Reflection("RoomReflection", new Vector3(0f, 1.4f, 3f), Box(-4f, 4f, 0f, 2.9f, 0f, 7f), 256);
            kit.Reflection("KitchenReflection", new Vector3(7f, 1.4f, 3.8f), Box(4.2f, 9.8f, 0f, 2.9f, 0f, 7f), 256);
            kit.Reflection("YardReflection", new Vector3(1.5f, 1.6f, 13.5f), Box(-8.6f, 11.6f, 0f, 8f, 7.2f, 20f), 256, true, 100f);
            kit.Reflection("HillReflection", new Vector3(3f, 1.6f, 25f), Box(-8.6f, 12.6f, 0f, 8f, 20f, 34.4f), 256, true, 100f);
        }

        public static Bounds Box(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            var b = new Bounds();
            b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
            return b;
        }

        // ---- 입자 ----

        static ParticleSystem Particles(string name, Transform parent, Vector3 position, string material)
        {
            var p = new GameObject(name).AddComponent<ParticleSystem>();
            p.Stop();
            p.transform.SetParent(parent, false); p.transform.localPosition = position;
            kit.Unlit(p.GetComponent<ParticleSystemRenderer>(), material);
            return p;
        }

        static void Fade(ParticleSystem p, float rise = 0.15f, float fall = 0.7f)
        {
            ParticleSystem.ColorOverLifetimeModule fade = p.colorOverLifetime; fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, rise), new GradientAlphaKey(1f, fall), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
        }

        /// <summary>소리 없이 내리는 눈. 땅에 닿을 즈음 사라진다.</summary>
        static void Snow(Vector3 center, Vector3 size, int count)
        {
            ParticleSystem p = Particles("Snowfall", kit.Root, center, "snowflake");
            ParticleSystem.MainModule main = p.main;
            main.maxParticles = count; main.startLifetime = 11f; main.startSpeed = 0f; main.prewarm = true; main.loop = true; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f);
            ParticleSystem.EmissionModule emission = p.emission; emission.rateOverTime = count / 11f;
            ParticleSystem.ShapeModule shape = p.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = size;
            ParticleSystem.VelocityOverLifetimeModule v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.12f); v.y = new ParticleSystem.MinMaxCurve(-0.68f, -0.46f); v.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            ParticleSystem.NoiseModule noise = p.noise; noise.enabled = true; noise.strength = 0.10f; noise.frequency = 0.3f; noise.quality = ParticleSystemNoiseQuality.Low;
            Fade(p, 0.05f, 0.85f);
        }

        public static void Steam(string name, Transform parent, Vector3 position, float radius, float rate)
        {
            ParticleSystem p = Particles(name, parent, position, "steam");
            p.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem.MainModule main = p.main;
            main.maxParticles = 30; main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.32f); main.startSize = new ParticleSystem.MinMaxCurve(radius * 0.9f, radius * 1.8f); main.loop = true; main.prewarm = true;
            ParticleSystem.EmissionModule emission = p.emission; emission.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = p.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 8f; shape.radius = radius * 0.7f;
            Fade(p, 0.3f, 0.5f);
        }

        static void Embers(Vector3 position, float radius, float rate)
        {
            ParticleSystem p = Particles("Embers", kit.Root, position, "spark");
            p.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem.MainModule main = p.main;
            main.maxParticles = 30; main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 2f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.8f); main.startSize = new ParticleSystem.MinMaxCurve(0.010f, 0.022f); main.startColor = new Color(1f, 0.45f, 0.12f); main.loop = true; main.prewarm = true;
            ParticleSystem.EmissionModule emission = p.emission; emission.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = p.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 14f; shape.radius = radius;
            Fade(p, 0.1f, 0.6f);
        }

        /// <summary>재료를 잘못 넣으면 솟는 김.</summary>
        public static ParticleSystem Fizz(Transform parent, Vector3 position)
        {
            ParticleSystem p = Particles("Fizz", parent, position, "steam");
            p.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem.MainModule main = p.main;
            main.loop = false; main.playOnAwake = false; main.duration = 1.2f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1f); main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.5f); main.maxParticles = 60;
            ParticleSystem.EmissionModule emission = p.emission; emission.rateOverTime = 0f; emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 26), new ParticleSystem.Burst(0.4f, 20) });
            ParticleSystem.ShapeModule shape = p.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 22f; shape.radius = 0.2f;
            Fade(p);
            return p;
        }

        /// <summary>언덕 너머 하늘에서 계속 터지는 불꽃. 폭죽을 고르던 자리에서 그대로 보이는 높이에 둔다.</summary>
        public static void Bursts(Transform parent)
        {
            (Vector3 at, Color color, float speed, float every, float delay, bool ring)[] shells =
            {
                (new Vector3(-9f, 12.2f, 54f), new Color(1f, 0.20f, 0.46f), 11f, 3.1f, 0.1f, false), (new Vector3(4f, 14.8f, 58f), new Color(0.22f, 0.48f, 1f), 13f, 3.7f, 0.8f, false),
                (new Vector3(14f, 11.5f, 54f), new Color(1f, 0.56f, 0.10f), 9f, 2.9f, 1.5f, true), (new Vector3(-19f, 14f, 57f), new Color(0.24f, 1f, 0.40f), 11f, 4.1f, 1.9f, false),
                (new Vector3(-2.5f, 10.4f, 52f), new Color(1f, 0.70f, 0.16f), 9f, 3.4f, 0.4f, true), (new Vector3(-13f, 20f, 60f), new Color(0.72f, 0.34f, 1f), 12f, 4.6f, 2.6f, false), (new Vector3(9f, 21f, 60f), new Color(1f, 0.26f, 0.18f), 12f, 4.3f, 2.2f, false),
            };
            foreach (var s in shells)
            {
                ParticleSystem p = Particles("Shell", parent, s.at, "burst");
                ParticleSystem.MainModule main = p.main;
                main.loop = true; main.playOnAwake = true; main.duration = s.every; main.startDelay = s.delay; main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.4f); main.startSpeed = s.ring ? s.speed : new ParticleSystem.MinMaxCurve(s.speed * 0.55f, s.speed); main.startSize = new ParticleSystem.MinMaxCurve(0.27f, 0.42f);
                main.startColor = new ParticleSystem.MinMaxGradient(s.color, Color.Lerp(s.color, Color.white, 0.35f)); main.gravityModifier = 0.16f; main.maxParticles = 220; main.simulationSpace = ParticleSystemSimulationSpace.World;
                ParticleSystem.EmissionModule emission = p.emission; emission.rateOverTime = 0f; emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(s.ring ? 64 : 170)) });
                ParticleSystem.ShapeModule shape = p.shape; shape.shapeType = s.ring ? ParticleSystemShapeType.Circle : ParticleSystemShapeType.Sphere; shape.radius = 0.3f; shape.radiusThickness = 0f;
                ParticleSystem.LimitVelocityOverLifetimeModule drag = p.limitVelocityOverLifetime; drag.enabled = true; drag.dampen = 0.05f; drag.limit = 1.2f;
                var look = p.GetComponent<ParticleSystemRenderer>(); look.renderMode = ParticleSystemRenderMode.Stretch; look.lengthScale = 1.6f; look.velocityScale = 0.22f;   // 날아가는 쪽으로 꼬리를 끈다.
                Fade(p, 0.02f, 0.5f);

                // 터지는 순간의 섬광
                ParticleSystem f = Particles("Flash", parent, s.at, "flash");
                ParticleSystem.MainModule flash = f.main;
                flash.loop = true; flash.playOnAwake = true; flash.duration = s.every; flash.startDelay = s.delay; flash.startLifetime = 0.7f; flash.startSpeed = 0f; flash.startSize = 17f; flash.startColor = s.color; flash.maxParticles = 2;
                ParticleSystem.EmissionModule once = f.emission; once.rateOverTime = 0f; once.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)1) });
                ParticleSystem.ShapeModule none = f.shape; none.enabled = false;
                Fade(f, 0.05f, 0.12f);
            }
        }

        public static void Bake(Scene scene) => kit.Bake(scene, "YardReflection", 24f, 0.4f);
    }
}
