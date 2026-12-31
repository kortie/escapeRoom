using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace EscapeRoom.Editor
{
    /// <summary>맵의 재질, 모델, 조명을 놓는 도우미. 재질의 색은 맵마다 define이 정한다.</summary>
    sealed class ArtKit
    {
        public readonly string Folder;
        readonly string prefix;
        readonly Func<ArtKit, string, Material> define;
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        string Models => Folder + "/Models/";
        string Textures => Folder + "/Textures/";
        string Materials => Folder + "/Materials/";

        /// <summary>지금부터 놓는 물체의 부모. 구역마다 바꾼다.</summary>
        public Transform Root;

        public ArtKit(string folder, string prefix, Func<ArtKit, string, Material> define)
        {
            Folder = folder;
            this.prefix = prefix;
            this.define = define;
            foreach (string f in new[] { "Materials", "Lighting" })
                if (!AssetDatabase.IsValidFolder(folder + "/" + f)) AssetDatabase.CreateFolder(folder, f);
        }

        // ---- 재질 ----

        /// <summary>모델의 재질 이름으로 URP 재질을 만든다. 그림은 Textures에서 이름으로 찾는다.</summary>
        public Material Mat(string name)
        {
            if (materials.TryGetValue(name, out Material m)) return m;
            m = define(this, name) ?? Lit(name, Color.white, 1f, 1f);
            EditorUtility.SetDirty(m);
            return materials[name] = m;
        }

        /// <summary>빛으로 그린 그림. 뒤에 더해져 어디서나 밝게 보인다.</summary>
        public Material Additive(string name, Color color)
        {
            Material m = Make(name, "EscapeRoom/GlowPicture");
            m.SetTexture("_BaseMap", Texture(name + "_diff"));
            m.SetColor("_BaseColor", color);
            return m;
        }

        /// <summary>잎처럼 모양대로 오려 낸 재질.</summary>
        public Material Cutout(Material m, float cutoff = 0.4f)
        {
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", cutoff); m.SetFloat("_Cull", (float)CullMode.Off); m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)RenderQueue.AlphaTest;
            return m;
        }

        public Material Make(string name, string shader)
        {
            string path = Materials + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader s = Shader.Find(shader) ?? throw new InvalidOperationException("셰이더가 없습니다: " + shader);
            if (m) { m.shader = s; m.shaderKeywords = Array.Empty<string>(); return m; }
            m = new Material(s);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        public Texture2D Texture(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + name + ".jpg") ?? AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + name + ".png");

        public Material Lit(string name, Color tint, float metallic, float smoothness)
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

        /// <summary>크게 늘인 재질을 가까이서 볼 때 덧입히는 잔무늬. repeat는 바탕 그림 한 장에 반복하는 횟수다.</summary>
        public void Detail(Material m, float repeat, float strength)
        {
            m.SetTexture("_DetailAlbedoMap", Texture("detail_diff"));
            m.SetTexture("_DetailNormalMap", Texture("detail_nor"));
            m.SetTextureScale("_DetailAlbedoMap", Vector2.one * repeat);
            m.SetFloat("_DetailAlbedoMapScale", 1f);
            m.SetFloat("_DetailNormalMapScale", strength);
            m.EnableKeyword("_DETAIL_MULX2");
        }

        /// <summary>속이 비치는 유리.</summary>
        public Material Glass(string name, Color tint, float smoothness)
        {
            Material m = Lit(name, tint, 0f, smoothness);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", (float)CullMode.Back);
            m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_BlendModePreserveSpecular", 1f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        public void Glow(Material m, Texture2D map, Color color)
        {
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", map);
            m.SetColor("_EmissionColor", color);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // 이 표시가 없으면 URP가 저장할 때 발광을 끈다.
        }

        // ---- 물체 ----

        public GameObject Model(string file) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(Models + file + ".fbx") ?? throw new InvalidOperationException("모델이 없습니다: " + file);

        public void ApplyMaterials(GameObject o, Func<string, string> rename = null)
        {
            foreach (Renderer r in o.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => Mat(rename?.Invoke(m.name) ?? m.name)).ToArray();
        }

        /// <summary>움직이거나 사라지는 부품. 라이트 프로브로 빛을 받는다.</summary>
        public GameObject Part(string name, Transform parent, Vector3 position, Quaternion rotation, Func<string, string> rename = null)
        {
            Transform source = Model(prefix + "_Parts").transform.Find(name) ?? throw new InvalidOperationException("부품이 없습니다: " + name);
            GameObject o = UnityEngine.Object.Instantiate(source.gameObject, parent, false);
            o.name = "Art_" + name;
            o.transform.localPosition = position;
            o.transform.localRotation = rotation;
            ApplyMaterials(o, rename);
            foreach (Renderer r in o.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            return o;
        }

        /// <summary>고정된 물체. lightmap이 0이면 라이트 프로브로, 크면 그 배율로 라이트맵을 받는다.</summary>
        public GameObject Place(GameObject source, string name, Vector3 position, float yaw, float scale, float lightmap, bool collide = false, Func<string, string> rename = null)
        {
            GameObject o = UnityEngine.Object.Instantiate(source, Root, false);
            o.name = name;
            o.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            o.transform.localScale = source.transform.localScale * scale;
            ApplyMaterials(o, rename);
            foreach (MeshRenderer r in o.GetComponentsInChildren<MeshRenderer>())
            {
                bool glass = r.sharedMaterial == materials.GetValueOrDefault("rain_glass");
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
                box.transform.SetParent(Root, false);
                box.transform.position = b.center;
                box.size = b.size;
            }
            return o;
        }

        public GameObject Prop(string file, float x, float y, float z, float yaw = 0f, float scale = 1f, float lightmap = 0f, bool collide = false, Func<string, string> rename = null) =>
            Place(Model(file), file, new Vector3(x, y, z), yaw, scale, lightmap, collide, rename);

        /// <summary>천장에 매단다.</summary>
        public GameObject Hang(string file, float x, float z, float yaw, float scale, float ceiling = 3.6f)
        {
            GameObject o = Prop(file, x, 0f, z, yaw, scale);
            Renderer[] all = o.GetComponentsInChildren<Renderer>();
            Debug.Log($"{file}: 높이 {all.Min(r => r.bounds.min.y):0.00}~{all.Max(r => r.bounds.max.y):0.00}");
            o.transform.position += Vector3.up * (ceiling - all.Max(r => r.bounds.max.y));
            return o;
        }

        // ---- 조명 ----

        public Light Bulb(string name, Vector3 position, Color color, float intensity, float range, float radius)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(Root, false);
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

        public void Unlit(Renderer r, string material)
        {
            r.sharedMaterial = Mat(material);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        /// <summary>조명을 굽는다. ESCAPEROOM_BAKE=draft면 확인용으로 빠르게 굽는다.</summary>
        public void Bake(Scene scene, string defaultReflection, float texels = 28f, float ao = 0.35f)
        {
            bool draft = Environment.GetEnvironmentVariable("ESCAPEROOM_BAKE") == "draft";
            string path = Folder + "/Lighting/" + prefix + "_Lighting.lighting";
            var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (!s) { s = new LightingSettings(); AssetDatabase.CreateAsset(s, path); }
            s.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            s.realtimeGI = false;
            s.bakedGI = true;
            s.directionalityMode = LightmapsMode.CombinedDirectional; // 나무와 벽지의 요철이 빛을 받는다.
            s.lightmapResolution = draft ? texels / 2f : texels;
            s.lightmapPadding = 3;
            s.lightmapMaxSize = draft ? 1024 : 2048;
            s.lightmapCompression = LightmapCompression.HighQuality;
            s.directSampleCount = draft ? 16 : 32;
            s.indirectSampleCount = draft ? 64 : 128;
            s.environmentSampleCount = 32;
            s.maxBounces = 3;
            s.ao = true; s.aoMaxDistance = ao; s.aoExponentIndirect = 1.2f; s.aoExponentDirect = 0.35f;
            s.filteringMode = LightingSettings.FilterMode.Auto;
            EditorUtility.SetDirty(s);
            Lightmapping.lightingSettings = s;
            EditorSceneManager.SaveScene(scene);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            if (!Lightmapping.Bake()) throw new InvalidOperationException("조명을 굽지 못했습니다.");
            // 반사 프로브가 닿지 않는 곳도 검은 반사가 되지 않게 한 곳의 것을 기본으로 쓴다.
            RenderSettings.customReflectionTexture = UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude).First(p => p.name == defaultReflection).bakedTexture;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"조명 굽기 {watch.Elapsed.TotalSeconds:0}초, 라이트맵 {LightmapSettings.lightmaps.Length}장: " + string.Join(", ", LightmapSettings.lightmaps.Select(l => $"{l.lightmapColor.width}x{l.lightmapColor.height}")));
        }

        // ---- 공통 연출 ----

        /// <summary>떠다니는 먼지.</summary>
        public void Dust(Vector3 center, Vector3 size, string material = "dust")
        {
            var dust = new GameObject("Dust").AddComponent<ParticleSystem>();
            dust.transform.SetParent(Root, false);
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
            Unlit(dust.GetComponent<ParticleSystemRenderer>(), material);
        }

        /// <summary>두 점을 잇는 빛줄기. 얇은 면을 돌려 겹쳐 부피처럼 보이게 한다.</summary>
        public GameObject Beam(string name, Transform parent, Vector3 from, Vector3 to, float w0, float w1, float fade, string material)
        {
            Root = parent;
            Vector3 way = (to - from).normalized, a = Vector3.Cross(way, Mathf.Abs(way.y) > 0.99f ? Vector3.right : Vector3.up).normalized, b = Vector3.Cross(way, a);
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
            return Shape(name, v, uv, tri, material);
        }

        public void Probes(IEnumerable<Vector3> positions)
        {
            var probes = new GameObject("LightProbes").AddComponent<LightProbeGroup>();
            probes.transform.SetParent(Root, false);
            probes.probePositions = positions.ToArray();
        }

        public ReflectionProbe Reflection(string name, Vector3 at, Bounds box, int resolution = 512, bool sky = false, float far = 40f)
        {
            var r = new GameObject(name).AddComponent<ReflectionProbe>();
            r.transform.SetParent(Root, false);
            r.transform.position = at;
            r.mode = ReflectionProbeMode.Baked;
            r.resolution = resolution;
            r.hdr = true;
            r.boxProjection = !sky; // 바닥에 비친 등과 창이 실제 자리에 맞게 보인다.
            r.size = box.size;
            r.center = box.center - at;
            r.blendDistance = 0f;
            r.nearClipPlane = 0.1f;
            r.farClipPlane = far;
            r.clearFlags = sky ? ReflectionProbeClearFlags.Skybox : ReflectionProbeClearFlags.SolidColor;
            r.backgroundColor = Color.black;
            return r;
        }

        /// <summary>후처리 볼륨. 프로필은 파일로 저장한다.</summary>
        public Volume Volume(string name, float priority, Action<VolumeProfile> fill)
        {
            string path = $"{Folder}/Lighting/{prefix}_{name}.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            fill(profile);
            foreach (VolumeComponent c in profile.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, profile); }
            EditorUtility.SetDirty(profile);
            var volume = new GameObject(name).AddComponent<Volume>();
            volume.transform.SetParent(Root, false);
            volume.isGlobal = true;
            volume.priority = priority;
            volume.sharedProfile = profile;
            return volume;
        }

        /// <summary>코드로 만든 모양을 파일로 저장해 쓴다.</summary>
        public GameObject Shape(string name, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles, string material)
        {
            string path = $"{Folder}/Lighting/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) { mesh = new Mesh(); AssetDatabase.CreateAsset(mesh, path); }
            mesh.Clear();
            mesh.SetVertices(vertices); mesh.SetUVs(0, uvs); mesh.SetColors(vertices.Select(_ => Color.white).ToList()); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var o = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            o.transform.SetParent(Root, false);
            o.GetComponent<MeshFilter>().sharedMesh = mesh;
            Unlit(o.GetComponent<MeshRenderer>(), material);
            return o;
        }
    }
}
