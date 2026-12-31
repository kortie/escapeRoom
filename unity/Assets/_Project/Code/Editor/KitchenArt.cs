using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace EscapeRoom.Editor
{
    /// <summary>맵 2의 겉모습: 재질, 소품, 조명, 후처리. 1cm를 0.3m로 키운 세계다.</summary>
    static class KitchenArt
    {
        const float Big = 30f; // 실제 크기 소품에 곱하는 배율
        static readonly Color Sun = new Color(1f, 0.86f, 0.66f), Sky = new Color(0.72f, 0.86f, 1f);
        public static readonly Vector3 SunDirection = new Vector3(-0.75f, -0.55f, 0.35f).normalized;

        static ArtKit kit;
        static Transform world;

        public static ArtKit Kit => kit;
        public static void Begin() => kit = new ArtKit(KitchenScene.Folder, "Kitchen", Define);

        static Material Define(ArtKit k, string name)
        {
            Color C(float r, float g, float b) => new Color(r, g, b);
            Material Plain(float r, float g, float b, float smooth, float metal = 0f) => k.Lit(name, C(r, g, b), metal, smooth);
            Material Shared(string source, Color tint, float smooth, float metal = 0f)
            {
                Material s = k.Lit(name, tint, metal, smooth);
                s.SetTexture("_BaseMap", k.Texture(source + "_diff")); s.SetTexture("_BumpMap", k.Texture(source + "_nor"));
                if (k.Texture(source + "_nor")) s.EnableKeyword("_NORMALMAP");
                return s;
            }
            Material m;
            switch (name)
            {
                // 넓은 면. 가까이서도 흐릿하지 않게 잔무늬를 덧입힌다.
                case "floor_tiles_06": m = k.Lit(name, Color.white, 1f, 1.1f); k.Detail(m, 24f, 0.35f); break;
                case "plaster": m = Shared("plaster", C(1f, 0.95f, 0.84f), 0.12f); k.Detail(m, 14f, 0.3f); break;
                case "plaster_out": m = Shared("plaster", C(0.97f, 0.93f, 0.86f), 0.10f); k.Detail(m, 14f, 0.4f); break;
                case "long_white_tiles": m = k.Lit(name, Color.white, 1f, 1.15f); k.Detail(m, 16f, 0.1f); break;
                case "oak_wood_planks": m = k.Lit(name, C(1f, 0.93f, 0.84f), 1f, 1f); k.Detail(m, 11f, 0.4f); break;
                case "terracotta_floor_tiles": m = k.Lit(name, Color.white, 1f, 0.7f); k.Detail(m, 22f, 0.6f); break;
                case "farm_soil": m = k.Lit(name, C(0.72f, 0.58f, 0.46f), 1f, 1f); break;
                case "rough_linen": m = k.Lit(name, C(0.80f, 0.92f, 1f), 1f, 0.6f); break;
                case "cabinet": m = Shared("detail", C(0.40f, 0.56f, 0.52f) * 1.37f, 0.42f); m.SetFloat("_BumpScale", 0.15f); break; // 차분한 초록 수납장
                case "cabinet_dark": m = Plain(0.10f, 0.12f, 0.12f, 0.3f); break;
                case "white_paint": m = Shared("detail", C(0.93f, 0.92f, 0.88f) * 1.35f, 0.5f); m.SetFloat("_BumpScale", 0.12f); break;
                case "fridge": m = Plain(0.86f, 0.88f, 0.86f, 0.72f); break;
                case "red_paint": m = Shared("detail", C(0.62f, 0.10f, 0.07f) * 1.37f, 0.62f); m.SetFloat("_BumpScale", 0.2f); break;
                case "lamp_white": m = Plain(1f, 0.95f, 0.85f, 0.3f); k.Glow(m, null, C(1f, 0.88f, 0.66f) * 1.6f); break;
                // 금속과 도자기
                case "steel": case "clock_rim": m = Brushed(C(0.78f, 0.79f, 0.80f), 0.80f); break;
                case "steel_lid": m = Brushed(C(0.82f, 0.82f, 0.82f), 0.72f); break;
                case "thimble": m = Brushed(C(0.80f, 0.78f, 0.74f), 0.75f); break;
                case "brass": m = Brushed(C(0.86f, 0.64f, 0.30f), 0.78f); break;
                case "mirror": m = Plain(0.93f, 0.94f, 0.95f, 0.96f, 1f); break;
                case "ceramic": m = Plain(0.92f, 0.90f, 0.84f, 0.86f); break;
                case "enamel_green": m = Plain(0.16f, 0.38f, 0.30f, 0.85f); break;
                case "red_enamel": m = Plain(0.66f, 0.07f, 0.05f, 0.86f); break;
                case "button_blue": m = Plain(0.08f, 0.26f, 0.60f, 0.80f); break;
                case "button_red": m = Plain(0.72f, 0.12f, 0.10f, 0.80f); break;
                case "robot_body": m = Plain(0.86f, 0.87f, 0.86f, 0.70f); break;
                case "robot_dark": m = Plain(0.05f, 0.055f, 0.06f, 0.55f); break;
                case "rubber": m = Plain(0.07f, 0.07f, 0.07f, 0.32f); break;
                case "terracotta": m = Shared("detail", C(0.74f, 0.37f, 0.23f) * 1.3f, 0.16f); m.SetFloat("_BumpScale", 0.6f); break;
                // 먹을 것
                case "sugar": m = Shared("grain", Color.white, 0.42f); break;
                case "salt": m = Shared("grain", C(0.97f, 0.97f, 1f), 0.45f); break;
                case "chili": m = Shared("grain", C(0.70f, 0.08f, 0.03f), 0.12f); break;
                case "turmeric": m = Shared("grain", C(0.93f, 0.56f, 0.05f), 0.10f); break;
                case "parsley": m = Shared("grain", C(0.18f, 0.36f, 0.08f), 0.10f); break;
                case "crumb": m = Shared("grain", C(0.78f, 0.54f, 0.28f), 0.10f); break;
                case "blueberry": m = k.Lit(name, Color.white, 0f, 0.42f); break;
                case "almond": m = k.Lit(name, Color.white, 0f, 0.30f); break;
                case "walnut": m = k.Lit(name, Color.white, 0f, 0.34f); break;
                case "cork": m = Shared("grain", C(0.70f, 0.48f, 0.28f), 0.08f); break;
                // 천, 종이, 나무
                case "yarn": m = k.Lit(name, C(1f, 0.86f, 0.84f), 0f, 0.08f); break;
                case "thread": m = Shared("yarn", C(1f, 0.75f, 0.3f), 0.08f); break;
                case "dust_grey": m = Plain(0.42f, 0.40f, 0.38f, 0.05f); break;
                case "pencil_yellow": m = Plain(0.93f, 0.62f, 0.06f, 0.62f); break;
                case "pencil_wood": m = Shared("oak_wood_planks", C(1f, 0.86f, 0.66f), 0.15f); break;
                case "eraser": m = Plain(0.86f, 0.42f, 0.42f, 0.15f); break;
                case "pages": m = Plain(0.94f, 0.90f, 0.80f, 0.12f); break;
                case "book_blue": m = Shared("detail", C(0.10f, 0.22f, 0.42f) * 1.37f, 0.3f); break;
                case "book_red": m = Shared("detail", C(0.52f, 0.12f, 0.10f) * 1.37f, 0.3f); break;
                case "book_green": m = Shared("detail", C(0.14f, 0.34f, 0.22f) * 1.37f, 0.3f); break;
                // 베란다
                case "leaf": m = k.Lit(name, C(0.86f, 1f, 0.74f), 0f, 0.38f); break;
                case "stem": m = Plain(0.28f, 0.44f, 0.14f, 0.3f); break;
                case "petal": m = k.Lit(name, Color.white, 0f, 0.25f); k.Glow(m, k.Texture("petal_diff"), Color.white * 0.12f); break;
                case "pollen": m = Shared("grain", C(1f, 0.72f, 0.08f), 0.1f); break;
                case "hose": m = Plain(0.10f, 0.42f, 0.30f, 0.60f); break;
                case "pebble": m = Shared("grain", C(0.62f, 0.60f, 0.56f), 0.20f); break;
                // 인물
                case "red_shell": m = Plain(0.80f, 0.06f, 0.03f, 0.90f); break;
                case "black_gloss": m = Plain(0.02f, 0.02f, 0.022f, 0.90f); break;
                case "eye_white": m = Plain(0.96f, 0.96f, 0.94f, 0.85f); k.Glow(m, null, Color.white * 0.12f); break;
                case "led_green": m = Plain(0.2f, 0.9f, 0.3f, 0.7f); k.Glow(m, null, C(0.2f, 1f, 0.35f) * 2.4f); break;
                case "face": m = k.Lit(name, Color.white, 0f, 0.8f); k.Glow(m, k.Texture("face_diff"), Color.white * 1.5f); break;
                case "coat": m = Shared("rough_linen", C(0.98f, 0.97f, 0.94f), 0.12f); break;
                case "denim": m = Shared("rough_linen", C(0.16f, 0.26f, 0.46f), 0.10f); break;
                case "skin": m = Plain(0.94f, 0.70f, 0.56f, 0.38f); break;
                case "cheek": m = Plain(0.96f, 0.48f, 0.42f, 0.3f); break;
                case "mouth": m = Plain(0.58f, 0.14f, 0.12f, 0.4f); break;
                case "hair": m = Shared("yarn", C(0.52f, 0.30f, 0.18f), 0.2f); break;
                case "leather": m = Plain(0.30f, 0.16f, 0.08f, 0.45f); break;
                // 유리와 물약
                case "clear_glass": m = k.Glass(name, new Color(0.88f, 0.96f, 0.97f, 0.07f), 0.95f); break;
                case "glass_blue": m = Plain(0.10f, 0.30f, 0.56f, 0.92f); break;
                case "dew": m = k.Glass(name, new Color(0.62f, 0.88f, 1f, 0.55f), 0.97f); k.Glow(m, null, C(0.10f, 0.20f, 0.28f)); break;
                case "crystal": m = Plain(0.90f, 0.94f, 1f, 0.95f); k.Glow(m, null, C(0.40f, 0.46f, 0.60f)); break;
                case "potion": m = Plain(0.95f, 0.36f, 0.56f, 0.90f); k.Glow(m, null, C(0.42f, 0.08f, 0.18f)); break;
                case "potion_salt": m = Plain(0.90f, 0.92f, 1f, 0.7f); k.Glow(m, null, C(0.14f, 0.15f, 0.20f)); break;
                case "potion_dew": m = Plain(0.30f, 0.66f, 0.95f, 0.9f); k.Glow(m, null, C(0.03f, 0.12f, 0.22f)); break;
                case "potion_honey": m = Plain(0.96f, 0.58f, 0.06f, 0.9f); k.Glow(m, null, C(0.26f, 0.11f, 0.0f)); break;
                case "flame": m = Plain(0f, 0f, 0f, 0f); k.Glow(m, null, C(0.35f, 0.60f, 1f) * 4f); break;
                case "candy": m = Plain(0.98f, 0.46f, 0.62f, 0.93f); k.Glow(m, null, C(0.30f, 0.07f, 0.14f)); break;
                case "candy_stripe": m = Plain(1f, 0.97f, 0.94f, 0.9f); break;
                // 읽어야 하는 그림은 늘 밝다.
                case "notes": case "labels": case "cards": case "ratio": case "wallclock": m = k.Lit(name, Color.white, 0f, 0.15f); k.Glow(m, k.Texture(name + "_diff"), Color.white * 0.16f); break;
                case "mark": m = k.Additive(name, C(0.25f, 0.85f, 1f) * 0.55f); break;
                case "goal": m = k.Make(name, "EscapeRoom/GlowPicture"); m.SetTexture("_BaseMap", k.Texture("mark_diff")); m.SetColor("_BaseColor", C(1f, 0.62f, 0.12f) * 0.8f); break;
                case "sun_beam": m = k.Make(name, "EscapeRoom/LightShaft"); m.SetColor("_BaseColor", new Color(1f, 0.86f, 0.50f, 0.42f)); break;
                case "sun_shaft": m = k.Make(name, "EscapeRoom/LightShaft"); m.SetColor("_BaseColor", new Color(1f, 0.90f, 0.70f, 0.010f)); break;
                case "dust": m = k.Make(name, "EscapeRoom/LightShaft"); m.SetColor("_BaseColor", new Color(1f, 0.92f, 0.76f, 0.45f)); m.SetFloat("_Dot", 1f); break;
                case "bubble": m = k.Make(name, "EscapeRoom/LightShaft"); m.SetColor("_BaseColor", new Color(1f, 0.45f, 0.85f, 0.8f)); m.SetFloat("_Dot", 1f); break;
                // 받은 소품
                case "potted_plant_04": case "flower_gazania": case "crystalline_iceplant": m = k.Cutout(k.Lit(name, Color.white, 1f, 1f)); break;
                default: m = null; break;
            }
            return m;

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

        static GameObject Put(string file, float x, float y, float z, float yaw, bool solid = false, float scale = 1f, float lightmap = 0f) => kit.Prop(file, x, y, z, yaw, Big * scale, lightmap, solid);

        public static void Dress(Transform root)
        {
            world = root;
            Zone("Shell");
            kit.Place(kit.Model("Kitchen_Shell"), "Shell", Vector3.zero, 0f, 1f, 1f);
            Zone("Interior");
            kit.Place(kit.Model("Kitchen_Counter"), "CounterArt", Vector3.zero, 0f, 1f, 1.8f);
            kit.Place(kit.Model("Kitchen_Shelf"), "ShelfArt", Vector3.zero, 0f, 1f, 1.8f);
            kit.Place(kit.Model("Kitchen_Floor"), "FloorArt", Vector3.zero, 0f, 1f, 1.2f);
            kit.Place(kit.Model("Kitchen_Bench"), "BenchArt", Vector3.zero, 0f, 1f, 1.8f);
            CounterProps(); FloorProps(); BenchProps();
            Zone("Veranda");
            kit.Place(kit.Model("Kitchen_Veranda"), "VerandaArt", Vector3.zero, 0f, 1f, 1.1f);
            VerandaProps();
            Lights();
            Atmosphere();
            Probes();
        }

        static void CounterProps()
        {
            Put("Saucer", 13.5f, 27f, 41.2f, 0f, true); Put("Cup", 13.5f, 27.35f, 41.2f, 35f);
            Put("Teapot", 23.5f, 27f, 41.2f, 80f); // 충돌체는 눌러 볼 수 있는 Teabag이 맡는다.
            Put("SugarCup", 8.6f, 27f, 41.9f, 0f, true, 0.8f);
            Put("Lemon", 26.2f, 27f, 37.6f, 40f, true); Put("Apple", 30.5f, 27f, 33.8f, 0f, true); Put("Apple", 32.8f, 27f, 37.4f, 120f, false, 0.94f);
            Put("Bowl", 41f, 27f, 36f, 0f, true); Put("Apple", 39.8f, 28.4f, 35.4f, 70f); Put("Lemon", 42.4f, 28.6f, 37f, 100f); Put("SweetPotato", 41.6f, 29.6f, 34.4f, 20f);
            Put("EnamelPot", 49.5f, 27f, 38.5f, 200f, true, 0.9f);
            Put("Cleaner", 34.4f, 27f, 42.6f, 160f, true);
            Put("HerbPot", -29f, 27f, 39f, 20f, true, 0.9f); Put("HerbPot", -36f, 27f, 40.5f, 140f, true, 0.8f);
            Put("Plate", -44f, 27f, 36f, 0f, true); Put("SweetPotato", -45f, 28f, 35.6f, 30f); Put("SweetPotato", -42.6f, 28f, 36.8f, 80f);
        }

        static void FloorProps()
        {
            Put("KitchenChair", -4f, 0f, -34f, 200f, true); Put("SmallTable", 14f, 0f, -38f, 0f, true, 0.8f);
            Put("Apple", 11f, 0f, 6f, 60f, false, 0.9f); // 충돌체는 FallenApple이 맡는다.
        }

        static void BenchProps()
        {
            Put("HerbPot", -43f, 22f, -10.6f, 60f, true, 0.45f);
            Put("Cup", -24.6f, 22f, -11.6f, 0f, false, 0.55f);
        }

        static void VerandaProps()
        {
            Put("PlanterLong", 86f, 0f, -8f, 90f, true, 0.55f);
            for (int i = 0; i < 6; i++) Put(i % 2 == 0 ? "Gazania" : "Gazania2", 85.6f + 0.8f * (i % 2), 6.4f, -16f + i * 3.2f, i * 67f, false, 0.9f);
            Put("ClayPot", 81f, 0f, -29f, 0f, true, 0.7f); Put("Iceplant", 81f, 4.2f, -29f, 40f, false, 0.6f);
            Put("ClayPot", 67.5f, 0f, 14.6f, 30f, true, 0.6f); Put("Gazania", 67.5f, 3.7f, 14.6f, 80f, false, 1f);
            foreach ((float x, float z, float yaw) in new[] { (75.6f, 1.2f, 20f), (77.4f, -26f, 200f), (60.6f, 8.8f, 90f), (83f, 5.6f, 300f) }) Put("Gazania", x, 0f, z, yaw, false, 0.6f);
        }

        // ---- 조명 ----

        static void Lights()
        {
            Material day = kit.Make("day_sky", "Skybox/Panoramic");
            day.SetTexture("_MainTex", kit.Texture("sky_diff"));
            day.SetFloat("_Exposure", 1.25f); day.SetFloat("_Rotation", 0f);
            UnityEditor.EditorUtility.SetDirty(day);
            RenderSettings.skybox = day;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.1f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.74f, 0.80f, 0.84f);
            RenderSettings.fogDensity = 0.0022f; // 넓은 방이 멀어 보이게 하는 옅은 공기

            kit.Root = SceneKit.Group("Lights", world);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(kit.Root, false);
            sun.transform.rotation = Quaternion.LookRotation(SunDirection);
            sun.type = LightType.Directional; sun.color = Sun; sun.intensity = 4.2f; sun.lightmapBakeType = LightmapBakeType.Baked; sun.shadows = LightShadows.Soft; sun.shadowAngle = 1.2f;
            void Panel(string name, Vector3 at, Quaternion turn, Vector2 size, Color color, float intensity, float range)
            {
                var l = new GameObject(name).AddComponent<Light>();
                l.transform.SetParent(kit.Root, false); l.transform.SetPositionAndRotation(at, turn);
                l.type = LightType.Rectangle; l.areaSize = size; l.color = color; l.intensity = intensity; l.range = range; l.lightmapBakeType = LightmapBakeType.Baked;
            }
            Panel("DoorSky", new Vector3(53.4f, 30f, -5f), Quaternion.LookRotation(Vector3.left), new Vector2(29f, 58f), Sky, 4.6f, 140f);
            Panel("WindowSky", new Vector3(53.4f, 52f, 26f), Quaternion.LookRotation(Vector3.left), new Vector2(23f, 27f), Sky, 5.4f, 120f);
            // 천장에 되비친 빛. 실내 구석이 어둡게 가라앉지 않게 한다.
            Panel("CeilingBounce", new Vector3(2f, 71f, 4f), Quaternion.LookRotation(Vector3.down, Vector3.forward), new Vector2(80f, 60f), new Color(1f, 0.97f, 0.92f), 1.7f, 110f);
            kit.Bulb("ShelfGlow", new Vector3(-13f, 37.4f, 38.6f), new Color(1f, 0.90f, 0.74f), 26f, 16f, 0.8f);
            kit.Bulb("BenchLamp", new Vector3(-31f, 34f, -6f), new Color(1f, 0.90f, 0.76f), 150f, 30f, 1.5f);
        }

        static void Atmosphere()
        {
            // 문과 창으로 비스듬히 드는 햇살
            Zone("Interior");
            foreach ((string name, float z0, float z1, float y0, float y1, float length, int slices) in new[] { ("DoorShaft", -19f, 9f, 0f, 59f, 78f, 9), ("WindowShaft", 15f, 37f, 39f, 65f, 62f, 8) })
            {
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
                for (int i = 0; i < slices; i++)
                {
                    float z = Mathf.Lerp(z0, z1, i / (slices - 1f)); int k = v.Count;
                    Vector3 low = new Vector3(53.5f, y0, z), high = new Vector3(53.5f, y1, z), along = SunDirection * length;
                    v.AddRange(new[] { low, high, high + along, low + along });
                    uv.AddRange(new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
                    tri.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
                }
                kit.Shape(name, v, uv, tri, "sun_shaft");
            }
            foreach ((Vector3 at, Vector3 size) in new[] { (new Vector3(14f, 32f, 35f), new Vector3(26f, 9f, 14f)), (new Vector3(-13f, 34f, 38f), new Vector3(18f, 6f, 8f)), (new Vector3(28f, 5f, -10f), new Vector3(40f, 10f, 34f)), (new Vector3(-33f, 26f, -3f), new Vector3(26f, 8f, 20f)) }) kit.Dust(at, size);
            Zone("Veranda");
            kit.Dust(new Vector3(72f, 5f, -6f), new Vector3(28f, 9f, 34f));

            kit.Root = SceneKit.Group("Mood", world);
            kit.Volume("Post", 0f, p =>
            {
                var tone = p.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.Neutral;
                var bloom = p.Add<Bloom>(true); bloom.threshold.value = 1.15f; bloom.intensity.value = 0.45f; bloom.scatter.value = 0.62f; bloom.tint.value = new Color(1f, 0.95f, 0.86f); bloom.highQualityFiltering.value = false;
                var color = p.Add<ColorAdjustments>(true); color.postExposure.value = 0.2f; color.contrast.value = 10f; color.saturation.value = 10f;
                var white = p.Add<WhiteBalance>(true); white.temperature.value = 2f;
                var vignette = p.Add<Vignette>(true); vignette.intensity.value = 0.16f; vignette.smoothness.value = 0.55f;
            });
        }

        /// <summary>순한 모드는 조금 더 밝게, 사탕이 완성된 뒤에는 노을빛으로 바꾼다.</summary>
        public static (Volume gentle, Volume wake) Moods()
        {
            kit.Root = world.Find("Mood");
            Volume gentle = kit.Volume("Gentle", 1f, p => { var c = p.Add<ColorAdjustments>(); c.postExposure.Override(0.35f); c.contrast.Override(2f); p.Add<Vignette>().intensity.Override(0.05f); });
            Volume wake = kit.Volume("Wake", 2f, p => { var c = p.Add<ColorAdjustments>(); c.colorFilter.Override(new Color(1f, 0.90f, 0.78f)); c.postExposure.Override(0.25f); p.Add<Bloom>().intensity.Override(0.7f); p.Add<WhiteBalance>().temperature.Override(18f); });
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
            Fill(-2.5f, 52f, 12, 27.5f, 44f, 5, 27.6f, 30f, 34f, 38f);
            Fill(-21.5f, -4.4f, 6, 38.7f, 44f, 3, 31.8f, 34f, 37.5f);
            Fill(-50f, -24f, 4, 28f, 44f, 3, 28f, 33f);
            Fill(-50f, 52f, 14, -42f, 26f, 10, 0.6f, 4f, 14f);
            Fill(-45f, -21f, 6, -13.5f, 7.5f, 5, 22.6f, 25f, 29f);
            Fill(58.5f, 89f, 8, -32f, 18f, 9, 0.6f, 3f, 8f);
            Fill(-50f, 50f, 5, -40f, 40f, 5, 45f, 66f);
            kit.Probes(at);
            Bounds room = Box(-54f, 54f, 0f, 72f, -45f, 45f);
            kit.Reflection("CounterReflection", new Vector3(12f, 30.5f, 35f), Box(-3.4f, 54f, 26f, 72f, 26f, 45f), 256, false, 200f);
            kit.Reflection("ShelfReflection", new Vector3(-12f, 33.5f, 37f), Box(-54f, -3.4f, 26f, 72f, 26f, 45f), 256, false, 200f);
            kit.Reflection("FloorReflection", new Vector3(28f, 4f, -10f), room, 256, false, 200f);
            kit.Reflection("BenchReflection", new Vector3(-33f, 26f, -7f), Box(-54f, -15f, 20f, 72f, -45f, 26f), 256, false, 200f);
            kit.Reflection("VerandaReflection", new Vector3(70f, 4f, -6f), Box(54f, 100f, 0f, 60f, -36f, 24f), 256, true, 200f);
        }

        public static Bounds Box(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            var b = new Bounds();
            b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
            return b;
        }

        /// <summary>섞기에 실패하면 솟는 거품.</summary>
        public static ParticleSystem Fizz(Transform parent, Vector3 position)
        {
            var p = new GameObject("Fizz").AddComponent<ParticleSystem>();
            p.Stop();
            p.transform.SetParent(parent, false); p.transform.localPosition = position; p.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem.MainModule main = p.main;
            main.loop = false; main.playOnAwake = false; main.duration = 1.2f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.8f); main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3f); main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.4f); main.maxParticles = 80; main.gravityModifier = -0.05f;
            ParticleSystem.EmissionModule emission = p.emission; emission.rateOverTime = 0f; emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 30), new ParticleSystem.Burst(0.4f, 24) });
            ParticleSystem.ShapeModule shape = p.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 22f; shape.radius = 0.7f;
            kit.Unlit(p.GetComponent<ParticleSystemRenderer>(), "bubble");
            return p;
        }

        public static void Bake(Scene scene) => kit.Bake(scene, "FloorReflection", 6f, 2.2f);
    }
}
