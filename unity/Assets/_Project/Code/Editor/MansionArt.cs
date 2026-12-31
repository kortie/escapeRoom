using System;
using System.Collections.Generic;
using System.Linq;
using EscapeRoom.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace EscapeRoom.Editor
{
    /// <summary>맵 1의 겉모습: 재질, 가구, 조명, 후처리.</summary>
    static class MansionArt
    {
        const string Folder = MansionScene.Folder;
        static readonly Color Warm = new Color(1f, 0.71f, 0.44f), Moon = new Color(0.52f, 0.68f, 1f);
        static readonly Vector3 MoonDirection = new Vector3(1f, -0.78f, 0.22f).normalized;

        static ArtKit kit;
        static Transform world;

        public static ArtKit Kit => kit;
        public static void Begin() => kit = new ArtKit(Folder, "Mansion", Define);

        static Material Define(ArtKit k, string name)
        {
            Material m;
            switch (name)
            {
                case "rain_glass":
                    m = k.Make(name, "EscapeRoom/RainGlass");
                    m.SetTexture("_BaseMap", k.Texture("night_diff"));
                    m.SetTextureScale("_BaseMap", new Vector2(0.55f, 0.75f));
                    m.SetTextureOffset("_BaseMap", new Vector2(0.28f, 0.14f));
                    m.SetFloat("_Brightness", 2.4f);
                    break;
                case "light_shaft": m = k.Make(name, "EscapeRoom/LightShaft"); m.SetColor("_BaseColor", new Color(0.55f, 0.68f, 0.90f, 0.014f)); break;
                case "dust": m = k.Make(name, "EscapeRoom/LightShaft"); m.SetColor("_BaseColor", new Color(0.9f, 0.8f, 0.65f, 0.35f)); m.SetFloat("_Dot", 1f); break;
                case "brass": m = k.Lit(name, new Color(0.62f, 0.42f, 0.17f), 1f, 0.72f); break;
                case "brass_pickup": m = k.Lit(name, new Color(1f, 0.74f, 0.30f), 1f, 0.80f); k.Glow(m, null, new Color(0.10f, 0.06f, 0.015f)); break; // 어두워도 찾을 수 있게
                case "gilt": m = k.Lit(name, new Color(0.62f, 0.45f, 0.20f), 0.7f, 0.45f); break;
                case "iron": m = k.Lit(name, new Color(0.055f, 0.055f, 0.06f), 0.8f, 0.55f); break;
                case "paper": m = k.Lit(name, new Color(0.62f, 0.52f, 0.36f), 0f, 0.15f); break;
                case "umbrella": m = k.Lit(name, new Color(0.035f, 0.05f, 0.09f), 0f, 0.42f); break;
                case "lamp_shade": m = k.Lit(name, new Color(0.9f, 0.75f, 0.5f), 0f, 0.4f); k.Glow(m, null, new Color(1f, 0.60f, 0.27f) * 3.2f); break;
                case "Chandelier_02": m = k.Lit(name, Color.white, 1f, 1f); k.Glow(m, k.Texture(name + "_glow"), new Color(1f, 0.66f, 0.36f) * 1.5f); break;
                case "Chandelier_02_bulb": m = k.Lit(name, Color.white, 0f, 0.3f); k.Glow(m, k.Texture(name + "_diff"), new Color(1f, 0.62f, 0.30f) * 2.6f); break;
                case "brass_candleholders_flame": case "vintage_oil_lamp_flame": m = k.Lit(name, Color.black, 0f, 0f); k.Glow(m, null, new Color(1f, 0.55f, 0.18f) * 7f); break;
                case "herringbone_parquet": m = k.Lit(name, new Color(0.52f, 0.43f, 0.36f), 1f, 1f); // 오래 왁스칠한 짙은 마루
                    m.SetFloat("_WorkflowMode", 0f); m.EnableKeyword("_SPECULAR_SETUP"); m.SetTexture("_SpecGlossMap", k.Texture(name + "_spec")); m.SetFloat("_BumpScale", 0.3f);
                    break;
                case "dark_wood": m = k.Lit(name, new Color(0.72f, 0.64f, 0.58f), 1f, 1f); break;
                case "wood_table_001": m = k.Lit(name, Color.white, 1f, 0.9f); break;
                case "plastered_wall_04": m = k.Lit(name, new Color(0.86f, 0.80f, 0.70f), 1f, 0.6f); break;
                case "velour_velvet": m = k.Lit(name, new Color(0.62f, 0.42f, 0.42f), 1f, 0.8f); break;
                case "brown_leather": m = k.Lit(name, new Color(0.7f, 0.62f, 0.5f), 1f, 1f); break;
                case "Armchair_01": m = k.Lit(name, new Color(0.42f, 0.55f, 0.50f), 1f, 1f); break; // 벽지와 어울리는 초록 천
                case "marble_bust_01": m = k.Lit(name, new Color(0.92f, 0.88f, 0.80f), 1f, 1f); break;
                case "dial": case "diary": case "photo": case "letter": case "drawing": case "blueprint": m = k.Lit(name, Color.white, 0f, 0.25f); k.Glow(m, k.Texture(name + "_diff"), Color.white * 0.10f); break; // 단서는 늘 읽힌다.
                case "note": m = k.Lit(name, Color.white, 1f, 1f); k.Glow(m, k.Texture("note_diff"), Color.white * 0.12f); break;
                case "digits": m = k.Lit(name, Color.white, 0f, 0.35f); k.Glow(m, k.Texture("digits_diff"), Color.white * 0.14f); break;
                case "note_glow": m = k.Additive(name, new Color(1f, 0.78f, 0.42f) * 2.4f); break;
                case "halo": m = k.Additive(name, new Color(1f, 0.72f, 0.34f) * 1.1f); break;
                case "moonmarks": m = k.Additive(name, new Color(0.62f, 0.82f, 1f) * 1.9f); break;
                case "moon_beam": m = k.Make(name, "EscapeRoom/LightShaft"); m.SetColor("_BaseColor", new Color(0.60f, 0.76f, 1f, 0.16f)); break;
                // 꺼진 등과 켜진 등. 저택이 깨어날 때 바꿔 끼운다.
                case "lamp_off": m = k.Lit(name, new Color(0.42f, 0.34f, 0.24f), 0f, 0.45f); break;
                case "lamp_on": m = k.Lit(name, new Color(0.9f, 0.75f, 0.5f), 0f, 0.4f); k.Glow(m, null, new Color(1f, 0.62f, 0.28f) * 4f); break;
                case "verdigris": m = k.Lit(name, new Color(0.25f, 0.44f, 0.38f), 0.65f, 0.5f); break;
                case "tin_teal": m = k.Lit(name, new Color(0.05f, 0.30f, 0.33f), 0.45f, 0.72f); break;
                case "tin_cream": m = k.Lit(name, new Color(0.82f, 0.68f, 0.44f), 0.25f, 0.65f); break;
                case "tin_dark": m = k.Lit(name, new Color(0.03f, 0.03f, 0.035f), 0.2f, 0.7f); break;
                case "doll_coat": m = k.Lit(name, new Color(0.44f, 0.05f, 0.05f), 0.2f, 0.62f); break;
                case "porcelain": m = k.Lit(name, new Color(0.90f, 0.78f, 0.68f), 0f, 0.82f); break;
                case "lens": m = k.Lit(name, new Color(0.62f, 0.80f, 0.95f), 0.9f, 0.97f); k.Glow(m, null, new Color(0.10f, 0.18f, 0.30f)); break;
                case "roof": m = k.Lit(name, new Color(0.045f, 0.05f, 0.06f), 0f, 0.5f); break;
                case "water": m = k.Lit(name, new Color(0.012f, 0.022f, 0.030f), 0f, 0.94f); m.SetFloat("_BumpScale", 0.35f); break;
                case "stone": m = k.Lit(name, new Color(0.72f, 0.74f, 0.76f), 1f, 1.2f); break;
                case "soil": m = k.Lit("farm_soil", new Color(0.5f, 0.45f, 0.4f), 1f, 1f); break;
                case "cobblestone_floor_08": m = k.Lit(name, new Color(0.52f, 0.54f, 0.58f), 1f, 1.7f); break; // 비에 젖은 돌
                case "wood_plank_wall": m = k.Lit(name, new Color(0.62f, 0.54f, 0.46f), 1f, 0.9f); break;
                case "ivy": m = k.Cutout(k.Lit(name, new Color(0.85f, 0.9f, 0.85f), 0f, 0.55f)); break;
                case "hedge": case "tree": m = k.Cutout(k.Lit(name, Color.white, 0f, 0f)); m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); break; // 멀리 있는 그림자가 실내등을 비추지 않게
                case "gothic_statue": m = k.Lit(name, new Color(0.40f, 0.58f, 0.54f), 1f, 0.7f); break; // 비를 맞아 푸르게 녹슨 청동
                case "potted_plant_02_leaves": case "fern_02": case "shrub_03": case "shrub_sorrel_01": m = k.Cutout(k.Lit(name, Color.white, 1f, 1f)); break;
                case "season": m = k.Lit(name, Color.white, 1f, 1f); k.Glow(m, k.Texture("season_diff"), Color.white * 0.12f); break;
                default: m = null; break;
            }
            return m;
        }

        /// <summary>구역의 겉모습을 담을 부모를 고른다. 보이지 않는 구역은 통째로 그리지 않는다.</summary>
        static Transform Zone(string name)
        {
            Transform art = world.Find("Art") ?? SceneKit.Group("Art", world);
            return kit.Root = art.Find(name) ?? SceneKit.Group(name, art);
        }

        /// <summary>움직이거나 사라지는 부품. 손에 넣는 것은 어두워도 보이게 밝은 재질을 쓴다.</summary>
        public static GameObject Part(string name, Transform parent, Vector3 position, Quaternion rotation, float scale = 1f)
        {
            bool pickup = name == "PickupHand" || name == "Key" || name == "Crank" || name == "Lens" || name is "Gear18" or "Gear24" or "Gear36";
            GameObject o = kit.Part(name, parent, position, rotation, m => pickup && (m == "brass" || m == "iron") ? "brass_pickup" : null);
            o.transform.localScale *= scale;
            return o;
        }

        static GameObject Glowing(string name, Transform parent, Vector3 position, float scale)
        {
            GameObject o = Part(name, parent, position, Quaternion.identity, scale);
            foreach (Renderer r in o.GetComponentsInChildren<Renderer>()) kit.Unlit(r, r.sharedMaterial.name);
            return o;
        }

        /// <summary>음 문양 하나와 둘레의 빛 고리.</summary>
        public static GameObject NotePicture(int note, Transform parent, Vector3 position, float scale)
        {
            Transform t = SceneKit.Group("Note" + note, parent);
            t.localPosition = position;
            Glowing("Note" + note, t, Vector3.zero, scale);
            Glowing("Halo", t, new Vector3(0f, 0f, 0.004f), 0.34f * scale);
            return t.gameObject;
        }

        public static GameObject HaloRing(Transform parent, Vector3 position, float scale) => Glowing("Halo", parent, position, scale);
        public static GameObject MoonMarks(Transform parent, Vector3 position) => Glowing("MoonMarks", parent, position, 1f);

        /// <summary>가는 놋쇠 막대.</summary>
        public static void Rod(Transform parent, Vector3 center, float width, float length)
        {
            GameObject o = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            o.name = "Art_Rod";
            UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());
            o.transform.SetParent(parent, false);
            o.transform.localPosition = center;
            o.transform.localScale = new Vector3(width, length / 2f, width);
            var r = o.GetComponent<MeshRenderer>();
            r.sharedMaterial = kit.Mat("brass");
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---- 가구 ----

        public static void Dress(Transform root)
        {
            world = root;
            GameObject rug = kit.Model("Mansion_Parts").transform.Find("Rug").gameObject;
            Zone("Hall");
            kit.Place(kit.Model("Mansion_Hall"), "HallShell", Vector3.zero, 0f, 1f, 1f);

            // 현관홀. 가구의 앞면은 -Z라서 동쪽 벽은 90도, 서쪽 벽은 -90도, 남쪽 벽은 180도 돌린다.
            kit.Place(rug, "HallRug", new Vector3(0f, 0f, 4.5f), 0f, 1f, 1f);
            kit.Prop("Clock", -1f, 0f, 8.65f, 0f, 1.08f, 0.8f);
            kit.Hang("Chandelier2", 0f, 4.5f, 20f, 1.7f);
            kit.Prop("FrameWide", -3.985f, 1.65f, 5f, -90f, 1.8f, 0f, false, m => m == "fancy_picture_frame_01_canvas" ? "paper" : null);
            GameObject photo = Part("Canvas", kit.Root, new Vector3(-3.958f, 1.65f, 5f), Quaternion.Euler(0f, -90f, 0f));
            photo.transform.localScale = new Vector3(0.985f, 0.735f, 1f);
            kit.Prop("Console", 3.66f, 0f, 5f, 90f, 1f, 0.8f, true);
            kit.Prop("Mirror", 3.985f, 1.78f, 5f, 90f, 1.5f);
            kit.Prop("MantelClock", 3.68f, 0.95f, 5f, 90f, 1.15f);
            kit.Prop("Candle3", 3.66f, 0.95f, 5.52f, 90f);
            kit.Prop("CeramicVase", 3.68f, 0.95f, 4.46f);
            kit.Prop("FrameWide", -3.05f, 1.75f, 8.885f, 0f, 1.25f, 0f, false, m => m == "fancy_picture_frame_01_canvas" ? "paper" : null); // 그림 조각이 맞춰지는 액자
            kit.Prop("FrameOval", 3.985f, 1.85f, 3.55f, 90f, 1.15f);
            kit.Prop("FrameOval", 3.985f, 1.85f, 6.45f, 90f, 1.15f);
            kit.Prop("TallTable", -3.55f, 0f, 8.45f, 0f, 1.05f, 0f, true);
            kit.Prop("BrassVase", -3.55f, 0.80f, 8.45f, 30f, 0.75f);
            kit.Prop("Plant", -3.45f, 0f, 0.6f, 140f, 1.35f, 0f, true);
            kit.Prop("Plant", 3.45f, 0f, 8.35f, 20f, 1.2f, 0f, true);

            // 서재
            Zone("Study");
            kit.Place(kit.Model("Mansion_Study"), "StudyShell", Vector3.zero, 0f, 1f, 1f);
            kit.Place(rug, "StudyRug", new Vector3(0.1f, 0f, 12.6f), 0f, 0.95f, 1f);
            kit.Hang("Chandelier2", 0f, 12.6f, 0f, 1.25f);
            kit.Prop("Cabinet", -3.45f, 0f, 14.05f, -90f, 0.95f, 0.8f, true);
            kit.Prop("Commode", 3.68f, 0f, 11.2f, 90f, 1f, 0.8f, true);
            kit.Prop("MantelClock", 3.68f, 1.21f, 11.2f, 90f, 1.3f);
            kit.Prop("ArmChair", 3.15f, 0f, 13.5f, 65f, 1.05f, 0.8f);
            kit.Prop("Ottoman", 2.35f, 0f, 13.15f, 65f, 0.75f, 0.8f, true);
            kit.Prop("TallTable", 3.6f, 0f, 14.65f, 0f, 1f, 0f, true);
            kit.Prop("Bust", 3.6f, 0.76f, 14.65f, 60f);
            kit.Prop("Plant", 3.4f, 0f, 15.45f, 75f, 1.2f, 0f, true);
            kit.Prop("OilLamp", -3.18f, 0.785f, 12.62f, 0f, 1f);
            kit.Prop("Candelabra", -3.2f, 0.785f, 11.35f, 40f, 0.75f);
            kit.Prop("Encyclopedia", -3.27f, 0.785f, 11.75f, -90f, 0.85f);
            kit.Prop("FrameWide", -2.45f, 1.85f, 9.115f, 180f, 1.7f);
            kit.Prop("BrassVase", 1.30f, 0.775f, 15.72f, 0f, 0.6f);
            kit.Prop("CeramicVase", -0.32f, 0.775f, 15.76f, 0f, 0.9f);

            Workshop();
            Courtyard();
            Tower();
            Zone("Porch");
            kit.Place(kit.Model("Mansion_Porch"), "PorchShell", Vector3.zero, 0f, 1f, 0.5f);

            Lights();
            Atmosphere();
            Probes();
        }

        static void Workshop()
        {
            Zone("Workshop");
            kit.Place(kit.Model("Mansion_Workshop"), "WorkshopShell", Vector3.zero, 0f, 1f, 1f);
            kit.Prop("Workbench", -3.62f, 0f, 20.2f, -90f, 1f, 0.8f, true);
            kit.Prop("Vice", -3.50f, 0.83f, 19.72f, 90f, 0.8f);
            kit.Prop("Mallet", -3.40f, 0.845f, 20.62f, 20f).transform.Rotate(90f, 0f, 0f, Space.Self);
            kit.Prop("Saw", -3.95f, 1.50f, 19.45f);
            kit.Prop("Hammer", -3.955f, 1.42f, 20.05f, -90f);
            kit.Prop("Wrench", -3.955f, 1.42f, 20.25f, -90f);
            kit.Prop("Lantern", -3.72f, 0.83f, 20.72f, -60f, 1.1f);
            kit.Prop("AlarmClock", -3.74f, 0.83f, 20.40f, -70f);
            kit.Prop("Stool", -2.95f, 0f, 20.15f, 25f, 1f, 0f, true);
            kit.Prop("WornShelf", -0.7f, 0f, 22.08f, 0f, 1f, 0.8f, true);
            kit.Prop("WallClock", -0.7f, 2.62f, 22.37f, 0f, 1.3f);
            kit.Prop("Drawers", 1.5f, 0f, 16.47f, 180f, 1f, 0.8f, true);
            kit.Prop("AlarmClock", 1.25f, 1.88f, 16.45f, 170f, 1.1f);
            kit.Prop("AlarmClock", 1.75f, 1.88f, 16.42f, 200f, 1.2f);
            kit.Prop("Stove", -0.9f, 0f, 16.62f, 180f, 1f, 0.8f, true);
            kit.Prop("BrassPot", -0.9f, 0.86f, 16.62f, 40f, 0.9f);
            kit.Prop("PhoneClock", 3.35f, 1.62f, 16.30f, 180f, 1.2f);
            kit.Prop("Crate", 3.62f, 0f, 21.5f, 8f, 1f, 0.8f, true);
            kit.Prop("Crate", 3.66f, 0.46f, 21.72f, -4f, 0.75f);
            ShelfGoods();
            kit.Place(kit.Model("Mansion_Parts").transform.Find("Rug").gameObject, "WorkshopRug", new Vector3(0.6f, 0f, 19.3f), 90f, 0.72f, 1f);
        }

        /// <summary>고치다 만 시계와 부품이 놓인 선반.</summary>
        static void ShelfGoods()
        {
            void On(string file, float x, float y, float yaw, float scale) => kit.Prop(file, -0.7f + x, y, 22.05f, 180f + yaw, scale);
            On("BrassPot", -0.40f, 0.11f, 20f, 0.8f); On("WoodLantern", 0.30f, 0.11f, 30f, 0.48f);
            On("AlarmClock", -0.42f, 0.67f, 12f, 1.2f); On("AlarmClock", -0.16f, 0.67f, -14f, 1.05f); On("CeramicVase", 0.36f, 0.67f, 0f, 0.8f);
            On("MantelClock", -0.28f, 0.96f, 6f, 0.95f); On("BrassVase", 0.38f, 0.96f, 40f, 0.6f);
            On("Encyclopedia", 0.20f, 1.28f, 0f, 0.8f); On("AlarmClock", -0.40f, 1.28f, 8f, 1.15f);
            On("OilLamp", -0.32f, 1.66f, 0f, 0.8f); On("AlarmClock", 0.30f, 1.66f, -10f, 1.25f);
        }

        static void Courtyard()
        {
            Zone("Courtyard");
            kit.Place(kit.Model("Mansion_Courtyard"), "CourtyardShell", Vector3.zero, 0f, 1f, 0.6f);
            foreach ((float x, float z, float yaw) in new[] { (-3.9f, 25.2f, 90f), (4.2f, 30.4f, -90f) }) kit.Prop("StreetLamp", x, 0f, z, yaw, 0.92f, 0f, true, Off);
            kit.Prop("YardBench", -5.35f, 0f, 29.15f, -90f, 1.1f);
            kit.Prop("WoodLantern", -5.2f, 0f, 30.15f, 35f, 0.9f, 0f, false, m => Off(m) == null ? null : "lamp_on"); // 벤치 옆에 켜 둔 등
            kit.Prop("GothicStatue", -4.6f, 0f, 33.6f, -20f, 0.95f, 0f, true);
            kit.Prop("PlanterBox", 6.55f, 0f, 30.6f, 90f, 1f, 0f, true);
            kit.Prop("Shrub", 6.5f, 0.36f, 30.6f, 90f, 0.7f);
            foreach ((float x, float z, float s) in new[] { (-6.4f, 24.0f, 0.42f), (-6.35f, 25.6f, 0.5f), (-6.4f, 27.0f, 0.4f), (6.4f, 24.3f, 0.45f), (6.35f, 26.3f, 0.52f), (6.4f, 27.8f, 0.42f), (-6.4f, 31.5f, 0.46f), (-6.4f, 33.3f, 0.44f) })
                kit.Prop("Fern", x, 0.18f, z, x * 97f + z * 53f, s);
            foreach ((float x, float z) in new[] { (-6.4f, 24.8f), (-6.4f, 26.4f), (6.4f, 25.2f), (6.4f, 27.1f), (-6.4f, 32.4f), (-6.4f, 34.2f) }) kit.Prop("Shrub", x, 0.15f, z, 90f + z * 31f, 0.8f);
            for (int i = 0; i < 9; i++) kit.Prop("Sorrel", (i % 2 == 0 ? -6.15f : 6.15f), 0.2f, 23.8f + i * 0.5f, i * 77f, 1.4f);
            kit.Prop("ClayPot", 0.9f, 0f, 22.95f, 30f, 1.3f);
            kit.Prop("Shrub", 0.9f, 0.24f, 22.95f, 10f, 0.45f);
            kit.Prop("ClayPot", 3.15f, 0f, 22.95f, 80f, 1.3f);
            kit.Prop("Shrub", 3.15f, 0.24f, 22.95f, 100f, 0.45f);
        }

        static void Tower()
        {
            Zone("Tower");
            kit.Place(kit.Model("Mansion_Tower"), "TowerShell", Vector3.zero, 0f, 1f, 0.8f, false, m => m == "lamp_shade" ? "lamp_off" : null);
            kit.Prop("Crate", 2.95f, 0f, 36.0f, 12f, 1f, 0.8f, true);
            kit.Prop("Crate", 2.98f, 0.46f, 36.1f, -6f, 0.7f);
            kit.Prop("Stool", 2.3f, 0f, 36.7f, 40f, 1f, 0f, true);
            foreach ((float x, float y, float z, float yaw) in new[] { (2.3f, 0.44f, 36.7f, 20f), (-3.05f, 0f, 40.4f, 60f), (2.7f, 0f, 40.5f, -30f) }) kit.Prop("WoodLantern", x, y, z, yaw, 1f, 0f, false, Off);
            kit.Prop("AlarmClock", -1.6f, 1.98f, 40.95f, 10f, 1.2f);
        }

        static string Off(string material) => material.EndsWith("_glass") || material.EndsWith("_bulb") ? "lamp_off" : null;

        /// <summary>마지막에 차례로 켜질 등.</summary>
        public static (Renderer renderer, int slot)[] SleepingLamps() =>
            (from r in world.GetComponentsInChildren<Renderer>(true)
             from slot in Enumerable.Range(0, r.sharedMaterials.Length)
             where r.sharedMaterials[slot] == kit.Mat("lamp_off")
             orderby -r.bounds.center.z
             select (r, slot)).ToArray();

        // ---- 조명 ----

        static void Lights()
        {
            Material night = kit.Make("night_sky", "Skybox/Panoramic");
            night.SetTexture("_MainTex", kit.Texture("sky_diff"));
            night.SetFloat("_Exposure", 1.1f);
            night.SetFloat("_Rotation", 0f);
            EditorUtility.SetDirty(night);
            RenderSettings.skybox = night;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.06f, 0.085f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.030f, 0.036f, 0.050f);
            RenderSettings.fogDensity = 0.030f;

            kit.Root = SceneKit.Group("Lights", world);
            kit.Bulb("HallChandelier", new Vector3(0f, 2.28f, 4.5f), Warm, 12f, 13f, 0.25f);
            kit.Bulb("HallChandelierUp", new Vector3(0f, 3.12f, 4.5f), Warm, 3.2f, 7f, 0.3f);
            kit.Bulb("StudyChandelier", new Vector3(0f, 2.38f, 12.6f), Warm, 10f, 12f, 0.25f);
            kit.Bulb("StudyChandelierUp", new Vector3(0f, 3.15f, 12.6f), Warm, 2.6f, 7f, 0.3f);
            foreach (Vector3 p in new[]
                     {
                         new Vector3(3.80f, 2.08f, 2.4f), new Vector3(3.80f, 2.08f, 7.4f), new Vector3(-3.80f, 2.08f, 3.9f), new Vector3(-3.80f, 2.08f, 6.1f),
                         new Vector3(-2.05f, 2.08f, 8.70f), new Vector3(0.55f, 2.08f, 8.70f), new Vector3(-1.22f, 2.08f, 0.20f), new Vector3(1.22f, 2.08f, 0.20f),
                         new Vector3(-1.7f, 2.08f, 15.80f), new Vector3(2.5f, 2.08f, 15.80f), new Vector3(3.80f, 2.08f, 11.2f), new Vector3(-0.6f, 2.08f, 9.30f),
                     }) kit.Bulb("Sconce", p, Warm, 2.1f, 6f, 0.06f);
            kit.Bulb("Candle", new Vector3(3.60f, 1.45f, 5.52f), Warm, 0.8f, 4f, 0.03f);
            kit.Bulb("OilLamp", new Vector3(-2.98f, 1.30f, 12.62f), Warm, 1.6f, 5f, 0.04f);
            kit.Bulb("Candelabra", new Vector3(-3.1f, 1.55f, 11.40f), Warm, 1.4f, 5f, 0.05f);

            // 공방
            kit.Bulb("WorkshopLamp", new Vector3(0f, 2.9f, 19.3f), Warm, 7f, 11f, 0.3f);
            kit.Bulb("GearLamp", new Vector3(2.6f, 2.7f, 19.3f), Warm, 4.5f, 5f, 0.15f);
            kit.Bulb("Lantern", new Vector3(-3.45f, 1.12f, 20.72f), Warm, 1.2f, 4f, 0.05f);
            kit.Bulb("Stove", new Vector3(-0.9f, 0.45f, 17.15f), new Color(1f, 0.42f, 0.15f), 2.2f, 4f, 0.1f);
            foreach (Vector3 p in new[] { new Vector3(-1.9f, 2.08f, 22.2f), new Vector3(0.4f, 2.08f, 22.2f), new Vector3(3.3f, 2.08f, 22.2f), new Vector3(0.2f, 2.08f, 16.4f), new Vector3(2.8f, 2.08f, 16.4f), new Vector3(-3.8f, 2.08f, 19f), new Vector3(3.8f, 2.08f, 21.4f) })
                kit.Bulb("Sconce", p, Warm, 1.8f, 6f, 0.06f);
            // 안뜰 벽등
            foreach (Vector3 p in new[] { new Vector3(0.6f, 2.2f, 22.9f), new Vector3(3.4f, 2.2f, 22.9f), new Vector3(-3.4f, 2.2f, 34.7f), new Vector3(-0.6f, 2.2f, 34.7f) }) kit.Bulb("WallLantern", p, Warm, 2.6f, 7f, 0.06f);
            kit.Bulb("BenchLantern", new Vector3(-4.95f, 0.75f, 29.95f), Warm, 2.4f, 5f, 0.08f);
            kit.Bulb("ChimeLight", new Vector3(4.3f, 3.0f, 31.6f), new Color(0.75f, 0.85f, 1f), 3.2f, 5f, 0.3f);
            // 시계탑: 창으로 드는 달빛과 기계 틈의 불씨
            kit.Bulb("TowerGlow", new Vector3(0f, 3.0f, 38.4f), new Color(0.62f, 0.74f, 1f), 3.6f, 9f, 0.6f);
            kit.Bulb("MachineGlow", new Vector3(0f, 1.9f, 39.7f), Warm, 2.4f, 5f, 0.15f);
            kit.Bulb("DialLight", new Vector3(0f, 4.7f, 39.6f), new Color(0.80f, 0.88f, 1f), 2.6f, 5f, 0.25f);
            kit.Bulb("PorchLamp", new Vector3(0f, 2.2f, -1.6f), Warm, 3f, 6f, 0.1f);

            // 서쪽 창으로 비스듬히 드는 달빛. 창살 그림자가 마루에 떨어진다.
            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.transform.SetParent(kit.Root, false);
            moon.transform.rotation = Quaternion.LookRotation(MoonDirection);
            moon.type = LightType.Directional;
            moon.color = Moon;
            moon.intensity = 5f;
            moon.lightmapBakeType = LightmapBakeType.Baked;
            moon.shadows = LightShadows.Soft;
            moon.shadowAngle = 1.5f;
            // 창 전체가 내는 옅은 하늘빛
            foreach ((Vector3 p, float yaw) in new[]
                     {
                         (new Vector3(-3.95f, 2f, 2.2f), 90f), (new Vector3(-3.95f, 2f, 7.6f), 90f), (new Vector3(-2.5f, 2f, 0.05f), 0f), (new Vector3(2.5f, 2f, 0.05f), 0f),
                         (new Vector3(-3.95f, 2f, 12f), 90f), (new Vector3(3.95f, 2f, 13.5f), -90f), (new Vector3(-3.95f, 2f, 17.5f), 90f), (new Vector3(-3.55f, 2.5f, 38f), 90f),
                     })
            {
                var sky = new GameObject("WindowSky").AddComponent<Light>();
                sky.transform.SetParent(kit.Root, false);
                sky.transform.SetPositionAndRotation(p, Quaternion.Euler(12f, yaw, 0f));
                sky.type = LightType.Rectangle;
                sky.areaSize = new Vector2(1f, 1.8f);
                sky.color = Moon;
                sky.intensity = 3f;
                sky.range = 9f;
                sky.lightmapBakeType = LightmapBakeType.Baked;
            }

            // 창으로 드는 달빛은 세야 빛줄기가 보이지만 안뜰에는 너무 밝다. 안뜰은 가리고 같은 방향의 약한 조명을 쓴다.
            var shade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shade.name = "MoonShade";
            UnityEngine.Object.DestroyImmediate(shade.GetComponent<Collider>());
            shade.transform.SetParent(kit.Root, false);
            shade.transform.SetPositionAndRotation(new Vector3(-18f, 14.5f, 25.2f), Quaternion.identity);
            shade.transform.localScale = new Vector3(26f, 0.2f, 16f);
            var cover = shade.GetComponent<MeshRenderer>();
            cover.sharedMaterial = kit.Mat("tin_dark");
            cover.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            cover.receiveGI = ReceiveGI.LightProbes;
            GameObjectUtility.SetStaticEditorFlags(shade, StaticEditorFlags.ContributeGI);
            Light yard = kit.Bulb("YardMoon", new Vector3(0f, 0f, 28.8f) - MoonDirection * 20f, new Color(0.60f, 0.74f, 1f), 1250f, 45f, 0.25f);
            yard.type = LightType.Spot;
            yard.spotAngle = 62f;
            yard.innerSpotAngle = 58f;
            yard.transform.rotation = Quaternion.LookRotation(MoonDirection);
        }

        static void Atmosphere()
        {
            // 달빛 줄기: 창 너비를 따라 세운 얇은 면을 겹쳐 부피처럼 보이게 한다.
            foreach ((float z, string name, string zone) in new[] { (2.2f, "HallShaftA", "Hall"), (7.6f, "HallShaftB", "Hall"), (12f, "StudyShaft", "Study"), (17.5f, "WorkshopShaft", "Workshop") })
            {
                Zone(zone);
                const int slices = 9;
                var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
                for (int i = 0; i < slices; i++)
                {
                    float w = Mathf.Lerp(-0.52f, 0.52f, i / (slices - 1f)), length = 2.9f;
                    int k = vertices.Count;
                    Vector3 low = new Vector3(-3.98f, 1.10f, z + w), high = new Vector3(-3.98f, zone == "Workshop" ? 2.72f : 2.88f, z + w), along = MoonDirection * length;
                    vertices.AddRange(new[] { low, high, high + along, low + along });
                    uvs.AddRange(new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
                    triangles.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
                }
                kit.Shape(name, vertices, uvs, triangles, "light_shaft");
            }
            foreach ((string zone, Vector3 center, Vector3 size) in new[]
                     {
                         ("Hall", new Vector3(0f, 1.6f, 4.5f), new Vector3(7f, 2.8f, 8f)), ("Study", new Vector3(0f, 1.6f, 12.6f), new Vector3(7f, 2.8f, 6f)),
                         ("Workshop", new Vector3(0f, 1.6f, 19.3f), new Vector3(7f, 2.8f, 6f)), ("Tower", new Vector3(0f, 2.2f, 38.2f), new Vector3(6.4f, 4f, 5.4f)),
                     }) { Zone(zone); kit.Dust(center, size); }

            kit.Root = SceneKit.Group("Mood", world);
            kit.Volume("Post", 0f, p =>
            {
                var tone = p.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.Neutral;
                var bloom = p.Add<Bloom>(true); bloom.threshold.value = 1.0f; bloom.intensity.value = 0.55f; bloom.scatter.value = 0.62f; bloom.tint.value = new Color(1f, 0.93f, 0.85f); bloom.highQualityFiltering.value = false;
                var color = p.Add<ColorAdjustments>(true); color.postExposure.value = 0.4f; color.contrast.value = 10f; color.saturation.value = -4f;
                // 그림자는 청록, 밝은 곳은 주황으로 갈라 영화 같은 대비를 만든다.
                var split = p.Add<SplitToning>(true); split.shadows.value = new Color(0.40f, 0.52f, 0.60f); split.highlights.value = new Color(0.60f, 0.50f, 0.40f); split.balance.value = 0f;
                var vignette = p.Add<Vignette>(true); vignette.intensity.value = 0.26f; vignette.smoothness.value = 0.5f;
                var grain = p.Add<FilmGrain>(true); grain.type.value = FilmGrainLookup.Thin1; grain.intensity.value = 0.16f; grain.response.value = 0.8f;
            });
        }

        /// <summary>순한 모드와 저택이 깨어난 뒤에 겹치는 색. 세기는 MoodDirector가 정한다.</summary>
        public static (Volume gentle, Volume wake) Moods()
        {
            kit.Root = world.Find("Mood");
            Volume gentle = kit.Volume("Gentle", 1f, p =>
            {
                var c = p.Add<ColorAdjustments>(); c.postExposure.Override(1.15f); c.contrast.Override(0f); c.saturation.Override(6f);
                p.Add<Vignette>().intensity.Override(0.10f);
                p.Add<FilmGrain>().intensity.Override(0f);
            });
            Volume wake = kit.Volume("Wake", 2f, p =>
            {
                var c = p.Add<ColorAdjustments>(); c.postExposure.Override(1.25f); c.colorFilter.Override(new Color(1f, 0.93f, 0.82f));
                var s = p.Add<SplitToning>(); s.shadows.Override(new Color(0.55f, 0.50f, 0.44f)); s.highlights.Override(new Color(0.62f, 0.52f, 0.38f));
                p.Add<Bloom>().intensity.Override(0.9f);
            });
            return (gentle, wake);
        }

        /// <summary>두 점을 잇는 빛줄기.</summary>
        public static GameObject Beam(string name, Transform parent, Vector3 from, Vector3 to, float w0, float w1, float fade)
        {
            kit.Root = parent;
            Vector3 way = (to - from).normalized, a = Vector3.Cross(way, Vector3.up).normalized, b = Vector3.Cross(way, a);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i < 6; i++)
            {
                float t = i * Mathf.PI / 6f;
                Vector3 side = a * Mathf.Cos(t) + b * Mathf.Sin(t);
                int k = v.Count;
                v.AddRange(new[] { from - side * w0, from + side * w0, to + side * w1, to - side * w1 });
                uv.AddRange(new[] { new Vector2(0f, 0.04f), new Vector2(1f, 0.04f), new Vector2(1f, fade), new Vector2(0f, fade) });
                tri.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            return kit.Shape(name, v, uv, tri, "moon_beam");
        }

        static void Probes()
        {
            kit.Root = SceneKit.Group("Probes", world);
            var at = new List<Vector3>();
            void Fill(float[] xs, float[] zs, float[] ys) { foreach (float x in xs) foreach (float z in zs) foreach (float y in ys) at.Add(new Vector3(x, y, z)); }
            float[] low = { 0.25f, 1.0f, 1.8f, 2.8f };
            Fill(new[] { -3.6f, -1.9f, 0f, 1.9f, 3.6f }, new[] { 0.4f, 2.2f, 4.5f, 6.6f, 8.6f, 9.5f, 11.2f, 12.8f, 14.4f, 15.4f, 16.6f, 18f, 19.3f, 20.8f, 22f }, low);
            Fill(new[] { -6.4f, -3.6f, -1.2f, 1.2f, 3.6f, 6.4f }, new[] { 23f, 25f, 27f, 29.5f, 32f, 34.4f }, new[] { 0.3f, 1.3f, 2.6f, 4.2f });
            Fill(new[] { -3f, -1.5f, 0f, 1.5f, 3f }, new[] { 35.6f, 37f, 38.5f, 40f, 40.6f }, new[] { 0.3f, 1.3f, 2.4f, 3.5f, 4.8f });
            Fill(new[] { -1f, 0f, 1f }, new[] { -2f, -0.8f }, new[] { 0.3f, 1.5f });
            kit.Probes(at);
            kit.Reflection("HallReflection", new Vector3(0f, 1.5f, 4.5f), Box(-4f, 4f, 3.6f, 0f, 9f));
            kit.Reflection("StudyReflection", new Vector3(0f, 1.5f, 12.5f), Box(-4f, 4f, 3.6f, 9f, 16f));
            kit.Reflection("WorkshopReflection", new Vector3(0f, 1.5f, 19.3f), Box(-4f, 4f, 3.6f, 16.2f, 22.4f), 256);
            kit.Reflection("CourtyardReflection", new Vector3(-2.2f, 1.7f, 28.6f), Box(-7f, 7f, 9f, 22.6f, 35f), 256, true);
            kit.Reflection("TowerReflection", new Vector3(0f, 1.7f, 38.2f), Box(-3.5f, 3.5f, 5.2f, 35.2f, 41.2f), 256);
        }

        public static Bounds Box(float x0, float x1, float height, float z0, float z1)
        {
            var b = new Bounds();
            b.SetMinMax(new Vector3(x0, 0f, z0), new Vector3(x1, height, z1));
            return b;
        }

        public static void Bake(Scene scene) => kit.Bake(scene, "HallReflection");
    }
}
