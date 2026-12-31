using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace EscapeRoom.Editor
{
    /// <summary>맵 1의 겉모습: 재질, 가구, 조명, 후처리, 조명 굽기.</summary>
    static class MansionArt
    {
        const string Folder = MansionScene.Folder, Models = Folder + "/Models/", Textures = Folder + "/Textures/", Materials = Folder + "/Materials/";
        static readonly Color Warm = new Color(1f, 0.71f, 0.44f), Moon = new Color(0.52f, 0.68f, 1f);

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Transform art;

        public static void Begin()
        {
            materials.Clear();
            foreach (string f in new[] { "Materials", "Lighting" })
                if (!AssetDatabase.IsValidFolder(Folder + "/" + f)) AssetDatabase.CreateFolder(Folder, f);
        }

        // ---- 재질 ----

        /// <summary>모델의 재질 이름으로 URP 재질을 만든다. 그림은 Textures에서 이름으로 찾는다.</summary>
        static Material Mat(string name)
        {
            if (materials.TryGetValue(name, out Material m)) return m;
            switch (name)
            {
                case "rain_glass":
                    m = Make(name, "EscapeRoom/RainGlass");
                    m.SetTexture("_BaseMap", Texture("night_diff"));
                    m.SetTextureScale("_BaseMap", new Vector2(0.55f, 0.75f));
                    m.SetTextureOffset("_BaseMap", new Vector2(0.28f, 0.14f));
                    m.SetFloat("_Brightness", 2.4f);
                    break;
                case "light_shaft": m = Make(name, "EscapeRoom/LightShaft"); m.SetColor("_BaseColor", new Color(0.55f, 0.68f, 0.90f, 0.014f)); break;
                case "dust": m = Make(name, "EscapeRoom/LightShaft"); m.SetColor("_BaseColor", new Color(0.9f, 0.8f, 0.65f, 0.35f)); m.SetFloat("_Dot", 1f); break;
                case "brass": m = Lit(name, new Color(0.62f, 0.42f, 0.17f), 1f, 0.72f); break;
                case "brass_pickup": m = Lit(name, new Color(1f, 0.74f, 0.30f), 1f, 0.80f); Glow(m, null, new Color(0.10f, 0.06f, 0.015f)); break; // 어두워도 찾을 수 있게
                case "gilt": m = Lit(name, new Color(0.62f, 0.45f, 0.20f), 0.7f, 0.45f); break;
                case "iron": m = Lit(name, new Color(0.055f, 0.055f, 0.06f), 0.8f, 0.55f); break;
                case "paper": m = Lit(name, new Color(0.62f, 0.52f, 0.36f), 0f, 0.15f); break;
                case "umbrella": m = Lit(name, new Color(0.035f, 0.05f, 0.09f), 0f, 0.42f); break;
                case "lamp_shade": m = Lit(name, new Color(0.9f, 0.75f, 0.5f), 0f, 0.4f); Glow(m, null, new Color(1f, 0.60f, 0.27f) * 3.2f); break;
                case "Chandelier_02": m = Lit(name, Color.white, 1f, 1f); Glow(m, Texture(name + "_glow"), new Color(1f, 0.66f, 0.36f) * 1.5f); break;
                case "Chandelier_02_bulb": m = Lit(name, Color.white, 0f, 0.3f); Glow(m, Texture(name + "_diff"), new Color(1f, 0.62f, 0.30f) * 2.6f); break;
                case "brass_candleholders_flame": case "vintage_oil_lamp_flame": m = Lit(name, Color.black, 0f, 0f); Glow(m, null, new Color(1f, 0.55f, 0.18f) * 7f); break;
                case "herringbone_parquet": m = Lit(name, new Color(0.52f, 0.43f, 0.36f), 1f, 1f); // 오래 왁스칠한 짙은 마루
                    m.SetFloat("_WorkflowMode", 0f); m.EnableKeyword("_SPECULAR_SETUP"); m.SetTexture("_SpecGlossMap", Texture(name + "_spec")); m.SetFloat("_BumpScale", 0.3f);
                    break;
                case "dark_wood": m = Lit(name, new Color(0.72f, 0.64f, 0.58f), 1f, 1f); break;
                case "wood_table_001": m = Lit(name, Color.white, 1f, 0.9f); break;
                case "plastered_wall_04": m = Lit(name, new Color(0.86f, 0.80f, 0.70f), 1f, 0.6f); break;
                case "velour_velvet": m = Lit(name, new Color(0.62f, 0.42f, 0.42f), 1f, 0.8f); break;
                case "brown_leather": m = Lit(name, new Color(0.7f, 0.62f, 0.5f), 1f, 1f); break;
                case "Armchair_01": m = Lit(name, new Color(0.42f, 0.55f, 0.50f), 1f, 1f); break; // 벽지와 어울리는 초록 천
                case "marble_bust_01": m = Lit(name, new Color(0.92f, 0.88f, 0.80f), 1f, 1f); break;
                case "dial": case "diary": case "photo": m = Lit(name, Color.white, 0f, 0.25f); Glow(m, Texture(name + "_diff"), Color.white * 0.10f); break; // 단서는 늘 읽힌다.
                case "season": m = Lit(name, Color.white, 1f, 1f); Glow(m, Texture("season_diff"), Color.white * 0.12f); break;
                default: m = Lit(name, Color.white, 1f, 1f); break;
            }
            if (name == "potted_plant_02_leaves")
            {
                m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.4f); m.SetFloat("_Cull", (float)CullMode.Off); m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(m);
            return materials[name] = m;
        }

        static Material Make(string name, string shader)
        {
            string path = Materials + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader s = Shader.Find(shader) ?? throw new InvalidOperationException("셰이더가 없습니다: " + shader);
            if (m) { m.shader = s; m.shaderKeywords = Array.Empty<string>(); return m; }
            m = new Material(s);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Texture2D Texture(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + name + ".jpg") ?? AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + name + ".png");

        static Material Lit(string name, Color tint, float metallic, float smoothness)
        {
            Material m = Make(name, "Universal Render Pipeline/Lit");
            Texture2D color = Texture(name + "_diff"), normal = Texture(name + "_nor"), mask = Texture(name + "_mask");
            m.SetColor("_BaseColor", tint);
            m.SetTexture("_BaseMap", color);
            m.SetTexture("_BumpMap", normal);
            m.SetTexture("_MetallicGlossMap", mask);
            m.SetTexture("_OcclusionMap", mask);
            m.SetFloat("_Metallic", mask ? 1f : metallic >= 1f && color ? 0f : metallic);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_SpecularHighlights", 0f); // 실시간 조명이 없어 반사는 프로브가 맡는다.
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            if (normal) m.EnableKeyword("_NORMALMAP");
            if (mask) { m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP"); }
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            m.enableInstancing = false;
            return m;
        }

        static void Glow(Material m, Texture2D map, Color color)
        {
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", map);
            m.SetColor("_EmissionColor", color);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // 이 표시가 없으면 URP가 저장할 때 발광을 끈다.
        }

        // ---- 물체 ----

        static GameObject Model(string file) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(Models + file + ".fbx") ?? throw new InvalidOperationException("모델이 없습니다: " + file);

        static void ApplyMaterials(GameObject o, Func<string, string> rename = null)
        {
            foreach (Renderer r in o.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => Mat(rename?.Invoke(m.name) ?? m.name)).ToArray();
        }

        /// <summary>움직이거나 사라지는 부품. 라이트 프로브로 빛을 받는다.</summary>
        public static GameObject Part(string name, Transform parent, Vector3 position, Quaternion rotation)
        {
            Transform source = Model("Mansion_Parts").transform.Find(name) ?? throw new InvalidOperationException("부품이 없습니다: " + name);
            GameObject o = UnityEngine.Object.Instantiate(source.gameObject, parent, false);
            o.name = "Art_" + name;
            o.transform.localPosition = position;
            o.transform.localRotation = rotation;
            ApplyMaterials(o, m => (name == "PickupHand" || name == "Key" || name == "Crank") && (m == "brass" || m == "iron") ? "brass_pickup" : null);
            foreach (Renderer r in o.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            return o;
        }

        /// <summary>고정된 물체. lightmap이 0이면 라이트 프로브로, 크면 그 배율로 라이트맵을 받는다.</summary>
        static GameObject Place(GameObject source, string name, Vector3 position, float yaw, float scale, float lightmap, bool collide = false, Func<string, string> rename = null)
        {
            GameObject o = UnityEngine.Object.Instantiate(source, art, false);
            o.name = name;
            o.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            o.transform.localScale = source.transform.localScale * scale;
            ApplyMaterials(o, rename);
            foreach (MeshRenderer r in o.GetComponentsInChildren<MeshRenderer>())
            {
                bool glass = r.sharedMaterial == Mat("rain_glass");
                StaticEditorFlags flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic;
                if (!glass) flags |= StaticEditorFlags.ContributeGI; // 유리는 달빛을 막지 않는다.
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags);
                r.receiveGI = lightmap > 0f && !glass ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes;
                r.scaleInLightmap = lightmap;
                r.shadowCastingMode = glass ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
            if (collide)
            {
                Bounds b = o.GetComponentInChildren<MeshRenderer>().bounds;
                foreach (Renderer r in o.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                var box = new GameObject(name + "_Solid").AddComponent<BoxCollider>(); // 회전과 배율에 영향받지 않게 따로 둔다.
                box.transform.SetParent(art, false);
                box.transform.position = b.center;
                box.size = b.size;
            }
            return o;
        }

        static GameObject Prop(string file, float x, float y, float z, float yaw = 0f, float scale = 1f, float lightmap = 0f, bool collide = false, Func<string, string> rename = null) =>
            Place(Model(file), file, new Vector3(x, y, z), yaw, scale, lightmap, collide, rename);

        /// <summary>천장에 매단다.</summary>
        static void Hang(string file, float x, float z, float yaw, float scale)
        {
            GameObject o = Prop(file, x, 0f, z, yaw, scale);
            Renderer[] all = o.GetComponentsInChildren<Renderer>();
            Debug.Log($"{file}: 높이 {all.Min(r => r.bounds.min.y):0.00}~{all.Max(r => r.bounds.max.y):0.00}");
            o.transform.position += Vector3.up * (3.6f - all.Max(r => r.bounds.max.y));
        }

        public static void Dress(Transform world)
        {
            art = MansionScene.Group("Art", world);
            Place(Model("Mansion_Hall"), "HallShell", Vector3.zero, 0f, 1f, 1f);
            Place(Model("Mansion_Study"), "StudyShell", Vector3.zero, 0f, 1f, 1f);
            GameObject rug = Model("Mansion_Parts").transform.Find("Rug").gameObject;

            // 현관홀. 가구의 앞면은 -Z라서 동쪽 벽은 90도, 서쪽 벽은 -90도, 남쪽 벽은 180도 돌린다.
            Place(rug, "HallRug", new Vector3(0f, 0f, 4.5f), 0f, 1f, 1f);
            Prop("Clock", -1f, 0f, 8.65f, 0f, 1.08f, 0.8f);
            Hang("Chandelier2", 0f, 4.5f, 20f, 1.7f);
            Prop("FrameWide", -3.985f, 1.65f, 5f, -90f, 1.8f, 0f, false, m => m == "fancy_picture_frame_01_canvas" ? "paper" : null);
            GameObject photo = Part("Canvas", art, new Vector3(-3.958f, 1.65f, 5f), Quaternion.Euler(0f, -90f, 0f));
            photo.transform.localScale = new Vector3(0.985f, 0.735f, 1f);
            Prop("Console", 3.66f, 0f, 5f, 90f, 1f, 0.8f, true);
            Prop("Mirror", 3.985f, 1.78f, 5f, 90f, 1.5f);
            Prop("MantelClock", 3.68f, 0.95f, 5f, 90f, 1.15f);
            Prop("Candle3", 3.66f, 0.95f, 5.52f, 90f);
            Prop("CeramicVase", 3.68f, 0.95f, 4.46f);
            Prop("FrameTall", -3.05f, 1.85f, 8.89f, 0f, 1.25f);
            Prop("FrameOval", 3.985f, 1.85f, 3.55f, 90f, 1.15f);
            Prop("FrameOval", 3.985f, 1.85f, 6.45f, 90f, 1.15f);
            Prop("TallTable", -3.55f, 0f, 8.45f, 0f, 1.05f, 0f, true);
            Prop("BrassVase", -3.55f, 0.80f, 8.45f, 30f, 0.75f);
            Prop("Plant", -3.45f, 0f, 0.6f, 140f, 1.35f, 0f, true);
            Prop("Plant", 3.45f, 0f, 8.35f, 20f, 1.2f, 0f, true);

            // 서재
            Place(rug, "StudyRug", new Vector3(0.1f, 0f, 12.6f), 0f, 0.95f, 1f);
            Hang("Chandelier2", 0f, 12.6f, 0f, 1.25f);
            Prop("Cabinet", -3.45f, 0f, 14.75f, -90f, 0.95f, 0.8f, true);
            Prop("Commode", 3.68f, 0f, 11.2f, 90f, 1f, 0.8f, true);
            Prop("MantelClock", 3.68f, 1.21f, 11.2f, 90f, 1.3f);
            Prop("ArmChair", 3.15f, 0f, 13.5f, 65f, 1.05f, 0.8f);
            Prop("Ottoman", 2.35f, 0f, 13.15f, 65f, 0.75f, 0.8f, true);
            Prop("TallTable", 3.6f, 0f, 14.65f, 0f, 1f, 0f, true);
            Prop("Bust", 3.6f, 0.76f, 14.65f, 60f);
            Prop("Plant", 3.4f, 0f, 15.45f, 75f, 1.2f, 0f, true);
            Prop("OilLamp", -3.18f, 0.785f, 12.62f, 0f, 1f);
            Prop("Candelabra", -3.2f, 0.785f, 11.35f, 40f, 0.75f);
            Prop("Encyclopedia", -3.27f, 0.785f, 11.75f, -90f, 0.85f);
            Prop("FrameWide", -2.45f, 1.85f, 9.115f, 180f, 1.7f);
            Prop("FrameOval", -3.2f, 1.85f, 15.98f, 0f, 1.2f);
            Prop("BrassVase", 1.30f, 0.775f, 15.72f, 0f, 0.6f);
            Prop("CeramicVase", -0.32f, 0.775f, 15.76f, 0f, 0.9f);

            Lights();
            Atmosphere();
            Probes();
        }

        // ---- 조명 ----

        static Light Bulb(string name, Vector3 position, Color color, float intensity, float range, float radius)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(art, false);
            l.transform.position = position;
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.lightmapBakeType = LightmapBakeType.Baked;
            l.shadows = LightShadows.Soft;
            l.shadowRadius = radius;
            return l;
        }

        static void Lights()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.06f, 0.085f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.030f, 0.036f, 0.050f);
            RenderSettings.fogDensity = 0.030f;

            Bulb("HallChandelier", new Vector3(0f, 2.28f, 4.5f), Warm, 12f, 13f, 0.25f);
            Bulb("HallChandelierUp", new Vector3(0f, 3.12f, 4.5f), Warm, 3.2f, 7f, 0.3f);
            Bulb("StudyChandelier", new Vector3(0f, 2.38f, 12.6f), Warm, 10f, 12f, 0.25f);
            Bulb("StudyChandelierUp", new Vector3(0f, 3.15f, 12.6f), Warm, 2.6f, 7f, 0.3f);
            foreach (Vector3 p in new[]
                     {
                         new Vector3(3.80f, 2.08f, 2.4f), new Vector3(3.80f, 2.08f, 7.4f), new Vector3(-3.80f, 2.08f, 3.9f), new Vector3(-3.80f, 2.08f, 6.1f),
                         new Vector3(-2.05f, 2.08f, 8.70f), new Vector3(0.55f, 2.08f, 8.70f), new Vector3(-1.22f, 2.08f, 0.20f), new Vector3(1.22f, 2.08f, 0.20f),
                         new Vector3(-1.7f, 2.08f, 15.80f), new Vector3(2.5f, 2.08f, 15.80f), new Vector3(3.80f, 2.08f, 11.2f), new Vector3(-0.6f, 2.08f, 9.30f),
                     }) Bulb("Sconce", p, Warm, 2.1f, 6f, 0.06f);
            Bulb("Candle", new Vector3(3.60f, 1.45f, 5.52f), Warm, 0.8f, 4f, 0.03f);
            Bulb("OilLamp", new Vector3(-2.98f, 1.30f, 12.62f), Warm, 1.6f, 5f, 0.04f);
            Bulb("Candelabra", new Vector3(-3.1f, 1.55f, 11.40f), Warm, 1.4f, 5f, 0.05f);

            // 서쪽 창으로 비스듬히 드는 달빛. 창살 그림자가 마루에 떨어진다.
            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.transform.SetParent(art, false);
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
                         (new Vector3(-3.95f, 2f, 12f), 90f), (new Vector3(3.95f, 2f, 13.5f), -90f),
                     })
            {
                var sky = new GameObject("WindowSky").AddComponent<Light>();
                sky.transform.SetParent(art, false);
                sky.transform.SetPositionAndRotation(p, Quaternion.Euler(12f, yaw, 0f));
                sky.type = LightType.Rectangle;
                sky.areaSize = new Vector2(1f, 1.8f);
                sky.color = Moon;
                sky.intensity = 3f;
                sky.range = 9f;
                sky.lightmapBakeType = LightmapBakeType.Baked;
            }
        }

        static readonly Vector3 MoonDirection = new Vector3(1f, -0.78f, 0.22f).normalized;

        static void Atmosphere()
        {
            // 달빛 줄기: 창 너비를 따라 세운 얇은 면을 겹쳐 부피처럼 보이게 한다.
            foreach ((float z, string name) in new[] { (2.2f, "HallShaftA"), (7.6f, "HallShaftB"), (12f, "StudyShaft") })
            {
                const int slices = 9;
                var vertices = new List<Vector3>(); var uvs = new List<Vector2>(); var colors = new List<Color>(); var triangles = new List<int>();
                for (int i = 0; i < slices; i++)
                {
                    float w = Mathf.Lerp(-0.52f, 0.52f, i / (slices - 1f)), length = 2.9f;
                    int k = vertices.Count;
                    Vector3 low = new Vector3(-3.98f, 1.10f, z + w), high = new Vector3(-3.98f, 2.88f, z + w), along = MoonDirection * length;
                    vertices.AddRange(new[] { low, high, high + along, low + along });
                    uvs.AddRange(new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
                    for (int c = 0; c < 4; c++) colors.Add(Color.white);
                    triangles.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
                }
                string path = $"{Folder}/Lighting/{name}.asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (!mesh) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
                mesh.Clear();
                mesh.SetVertices(vertices); mesh.SetUVs(0, uvs); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                var o = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                o.transform.SetParent(art, false);
                o.GetComponent<MeshFilter>().sharedMesh = mesh;
                Unlit(o.GetComponent<MeshRenderer>(), "light_shaft");
            }

            foreach ((Vector3 center, Vector3 size) in new[] { (new Vector3(0f, 1.6f, 4.5f), new Vector3(7f, 2.8f, 8f)), (new Vector3(0f, 1.6f, 12.6f), new Vector3(7f, 2.8f, 6f)) })
            {
                var dust = new GameObject("Dust").AddComponent<ParticleSystem>();
                dust.transform.SetParent(art, false);
                dust.transform.position = center;
                ParticleSystem.MainModule main = dust.main;
                main.maxParticles = 70; main.startLifetime = 12f; main.startSpeed = 0f; main.prewarm = true; main.loop = true;
                main.startSize = new ParticleSystem.MinMaxCurve(0.005f, 0.013f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                ParticleSystem.EmissionModule emission = dust.emission; emission.rateOverTime = 5.5f;
                ParticleSystem.ShapeModule shape = dust.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = size;
                ParticleSystem.NoiseModule noise = dust.noise; noise.enabled = true; noise.strength = 0.035f; noise.frequency = 0.25f; noise.quality = ParticleSystemNoiseQuality.Low;
                ParticleSystem.ColorOverLifetimeModule fade = dust.colorOverLifetime; fade.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
                fade.color = g;
                Unlit(dust.GetComponent<ParticleSystemRenderer>(), "dust");
            }

            string profilePath = Folder + "/Lighting/Mansion_Post.asset";
            AssetDatabase.DeleteAsset(profilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            T Add<T>() where T : VolumeComponent { T c = profile.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, profile); return c; }
            var tone = Add<Tonemapping>(); tone.mode.value = TonemappingMode.Neutral;
            var bloom = Add<Bloom>(); bloom.threshold.value = 1.0f; bloom.intensity.value = 0.55f; bloom.scatter.value = 0.62f; bloom.tint.value = new Color(1f, 0.93f, 0.85f); bloom.highQualityFiltering.value = false;
            var color = Add<ColorAdjustments>(); color.postExposure.value = 0.4f; color.contrast.value = 10f; color.saturation.value = -4f;
            // 그림자는 청록, 밝은 곳은 주황으로 갈라 영화 같은 대비를 만든다.
            var split = Add<SplitToning>(); split.shadows.value = new Color(0.40f, 0.52f, 0.60f); split.highlights.value = new Color(0.60f, 0.50f, 0.40f); split.balance.value = 0f;
            var vignette = Add<Vignette>(); vignette.intensity.value = 0.26f; vignette.smoothness.value = 0.5f;
            var grain = Add<FilmGrain>(); grain.type.value = FilmGrainLookup.Thin1; grain.intensity.value = 0.16f; grain.response.value = 0.8f;
            EditorUtility.SetDirty(profile);
            var volume = new GameObject("Post").AddComponent<Volume>();
            volume.transform.SetParent(art, false);
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        static void Unlit(Renderer r, string material)
        {
            r.sharedMaterial = Mat(material);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        static void Probes()
        {
            var positions = new List<Vector3>();
            foreach (float x in new[] { -3.6f, -1.9f, 0f, 1.9f, 3.6f })
                foreach (float z in new[] { 0.4f, 2.2f, 4.5f, 6.6f, 8.6f, 9.5f, 11.2f, 12.8f, 14.4f, 15.4f })
                    foreach (float y in new[] { 0.25f, 1.0f, 1.8f, 2.8f }) positions.Add(new Vector3(x, y, z));
            var probes = new GameObject("LightProbes").AddComponent<LightProbeGroup>();
            probes.transform.SetParent(art, false);
            probes.probePositions = positions.ToArray();

            foreach ((string name, Vector3 at, float z0, float z1) in new[] { ("HallReflection", new Vector3(0f, 1.5f, 4.5f), 0f, 9f), ("StudyReflection", new Vector3(0f, 1.5f, 12.5f), 9f, 16f) })
            {
                var r = new GameObject(name).AddComponent<ReflectionProbe>();
                r.transform.SetParent(art, false);
                r.transform.position = at;
                r.mode = ReflectionProbeMode.Baked;
                r.resolution = 512;
                r.hdr = true;
                r.boxProjection = true; // 마루에 비친 등과 창이 실제 자리에 맞게 보인다.
                r.size = new Vector3(8f, 3.6f, z1 - z0);
                r.center = new Vector3(0f, 1.8f, (z0 + z1) / 2f) - at;
                r.blendDistance = 0f;
                r.nearClipPlane = 0.1f;
                r.farClipPlane = 30f;
                r.clearFlags = ReflectionProbeClearFlags.SolidColor;
                r.backgroundColor = Color.black;
            }
        }

        /// <summary>조명을 굽는다. ESCAPEROOM_BAKE=draft면 확인용으로 빠르게 굽는다.</summary>
        public static void Bake(Scene scene)
        {
            bool draft = Environment.GetEnvironmentVariable("ESCAPEROOM_BAKE") == "draft";
            string path = Folder + "/Lighting/Mansion_Lighting.lighting";
            var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (!s) { s = new LightingSettings(); AssetDatabase.CreateAsset(s, path); }
            s.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            s.realtimeGI = false;
            s.bakedGI = true;
            s.directionalityMode = LightmapsMode.CombinedDirectional; // 나무와 벽지의 요철이 빛을 받는다.
            s.lightmapResolution = draft ? 14f : 28f;
            s.lightmapPadding = 3;
            s.lightmapMaxSize = draft ? 1024 : 2048;
            s.lightmapCompression = LightmapCompression.HighQuality;
            s.directSampleCount = draft ? 16 : 32;
            s.indirectSampleCount = draft ? 64 : 128;
            s.environmentSampleCount = 32;
            s.maxBounces = 3;
            s.ao = true; s.aoMaxDistance = 0.35f; s.aoExponentIndirect = 1.2f; s.aoExponentDirect = 0.35f;
            s.filteringMode = LightingSettings.FilterMode.Auto;
            EditorUtility.SetDirty(s);
            Lightmapping.lightingSettings = s;
            EditorSceneManager.SaveScene(scene);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            if (!Lightmapping.Bake()) throw new InvalidOperationException("조명을 굽지 못했습니다.");
            // 반사 프로브가 닿지 않는 곳도 검은 반사가 되지 않게 현관홀의 것을 기본으로 쓴다.
            RenderSettings.customReflectionTexture = UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude).First(p => p.name == "HallReflection").bakedTexture;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"조명 굽기 {watch.Elapsed.TotalSeconds:0}초, 라이트맵 {LightmapSettings.lightmaps.Length}장: " + string.Join(", ", LightmapSettings.lightmaps.Select(l => $"{l.lightmapColor.width}x{l.lightmapColor.height}")));
        }
    }
}
