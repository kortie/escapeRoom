using System.Collections.Generic;
using System.IO;
using System.Linq;
using EscapeRoom.Content;
using EscapeRoom.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EscapeRoom.Tests.EditMode
{
    /// <summary>실사 그래픽, 음성, 음악 에셋이 빠짐없이 들어갔고 모바일 예산 안인지 본다.</summary>
    [Category("Stage2")]
    public class ArtTests
    {
        const string Folder = "Assets/_Project/Maps/Mansion";
        MapDefinition map;

        [OneTimeSetUp] public void Open()
        {
            EditorSceneManager.OpenScene(Folder + "/Mansion.unity");
            map = AssetDatabase.LoadAssetAtPath<MapDefinition>(Folder + "/Mansion_Map.asset");
        }

        static IEnumerable<Renderer> Renderers() => Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);

        [Test] public void EveryLineHasVoice()
        {
            List<string> lines = VoiceTools.Collect(map);
            Assert.Greater(lines.Count, 20);
            Assert.IsEmpty(lines.Where(t => !map.voices.Find(t)), "음성이 없는 글");
            foreach (string t in lines)
            {
                AudioClip clip = map.voices.Find(t);
                float perLetter = clip.length / t.Count(char.IsLetterOrDigit);
                Assert.That(perLetter, Is.InRange(0.08f, 0.45f), $"음성 길이가 글과 맞지 않는다: {t} ({clip.length:0.0}초)");
            }
        }

        [Test] public void MusicLayersStayInStep()
        {
            Assert.IsTrue(map.musicBed && map.musicTheme && map.ambience);
            Assert.AreEqual(map.musicBed.samples, map.musicTheme.samples, "두 층의 길이가 다르면 반복할수록 어긋난다");
            Assert.IsNotEmpty(map.themeFact);
        }

        [Test] public void MaterialsAreComplete()
        {
            foreach (Renderer r in Renderers())
                foreach (Material m in r.sharedMaterials)
                {
                    Assert.IsTrue(m, r.name + ": 재질 없음");
                    Assert.AreNotEqual("Hidden/InternalErrorShader", m.shader.name, r.name);
                    Assert.IsFalse(m.name.StartsWith("GB_"), r.name + ": 회색 상자 재질");
                    if (m.name is "lamp_shade" or "brass_pickup" or "dial" or "diary" or "photo" or "season")
                        Assert.IsTrue(m.IsKeywordEnabled("_EMISSION"), m.name + ": 발광이 꺼져 어두운 곳에서 보이지 않는다");
                }
        }

        [Test] public void LightingIsBaked()
        {
            Assert.IsNotEmpty(LightmapSettings.lightmaps);
            Assert.IsTrue(LightmapSettings.lightProbes && LightmapSettings.lightProbes.count > 100);
            foreach (string shell in new[] { "HallShell", "StudyShell", "WorkshopShell", "CourtyardShell", "TowerShell" })
                foreach (MeshRenderer r in GameObject.Find(shell).GetComponentsInChildren<MeshRenderer>().Where(r => r.receiveGI == ReceiveGI.Lightmaps))
                    Assert.That(r.lightmapIndex, Is.InRange(0, LightmapSettings.lightmaps.Length - 1), r.name + ": 라이트맵 없음");
            foreach (ReflectionProbe p in Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude)) Assert.IsTrue(p.bakedTexture, p.name);
            Assert.IsEmpty(Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.lightmapBakeType != LightmapBakeType.Baked).Select(l => l.name), "실시간 조명");
        }

        [Test] public void FitsMobileBudget()
        {
            // 구역별로 나눠 그리므로 화면당 예산은 3단계의 EveryZoneFitsBudget과 폰 측정이 본다. 여기서는 맵 전체가 터무니없이 커지지 않는지만 본다.
            long triangles = Renderers().Select(r => r.GetComponent<MeshFilter>()).Where(f => f && f.sharedMesh)
                .Sum(f => Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(i => (long)f.sharedMesh.GetIndexCount(i) / 3));
            Assert.LessOrEqual(triangles, 900000, "전체 삼각형");

            long bytes = 0;
            string[] used = AssetDatabase.GetDependencies(Folder + "/Mansion.unity").Where(p => p.StartsWith(Folder)).ToArray();
            foreach (string path in used)
            {
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
                TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                if (path.StartsWith(Folder + "/Textures/")) Assert.IsTrue(android.overridden && android.format.ToString().StartsWith("ASTC"), path + ": ASTC가 아님");
                var texture = AssetDatabase.LoadAssetAtPath<Texture>(path);
                Assert.LessOrEqual(Mathf.Max(texture.width, texture.height), 2048, path);
                bytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture);
            }
            TestContext.WriteLine($"삼각형 {triangles}, 텍스처 {bytes / 1048576}MB");
            Assert.Less(bytes, 400L << 20, "텍스처 메모리");
            Assert.Less(used.Sum(p => new FileInfo(p).Length), 300L << 20, "맵 크기");
        }
    }
}
