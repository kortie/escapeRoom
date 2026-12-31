using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EscapeRoom.Content;
using EscapeRoom.Core;
using EscapeRoom.Editor;
using EscapeRoom.Gameplay;
using EscapeRoom.Puzzle;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EscapeRoom.Tests.EditMode
{
    /// <summary>맵 3의 퍼즐 정답이 하나뿐인지, 맵 데이터와 그래픽이 빠짐없는지 본다.</summary>
    [Category("Stage6")]
    public class NewYearRuleTests
    {
        const string Folder = "Assets/_Project/Maps/NewYear";
        static MapDefinition Map => AssetDatabase.LoadAssetAtPath<MapDefinition>(Folder + "/NewYear_Map.asset");
        static void OpenScene() { if (EditorSceneManager.GetActiveScene().path != Folder + "/NewYear.unity") EditorSceneManager.OpenScene(Folder + "/NewYear.unity"); }

        // ---- 퍼즐 ----

        [Test] public void Dolls_FollowTheZodiac()
        {
            // 단서에 적힌 열두 띠에서 말부터 차례로 네 마리를 읽으면 답이다.
            string[] zodiac = Map.clues.First(c => c.id == NewYearContent.ZodiacClue).text.Split('.')[0].Split(',').Select(s => s.Trim()).ToArray();
            Assert.AreEqual(12, zodiac.Distinct().Count());
            var names = new Dictionary<string, string> { ["horse"] = "말", ["sheep"] = "양", ["monkey"] = "원숭이", ["rooster"] = "닭" };
            int first = Array.IndexOf(zodiac, "말");
            CollectionAssert.AreEqual(Enumerable.Range(first, 4).Select(i => zodiac[i]), NewYearContent.DollAnswer.Select(d => names[d]));
        }

        [Test] public void Soup_RecipeAllowsOnlyTheAnswer()
        {
            var fits = new List<string>();
            for (int egg = 0; egg <= 11; egg++) for (int dumpling = 0; egg + dumpling <= 11; dumpling++)
            {
                int cake = 11 - egg - dumpling;
                var r = new MixRule(NewYearContent.SoupAnswer);
                r.Restore($"{egg},{dumpling},{cake}");
                bool fit = egg == 2 && dumpling == egg + 1 && cake == dumpling * 2;
                if (fit) fits.Add($"{egg},{dumpling},{cake}");
                Assert.AreEqual(fit, r.Mix() == MixResult.Solved);
            }
            CollectionAssert.AreEqual(new[] { "2,3,6" }, fits);
        }

        [Test] public void Fireworks_NoteAllowsOnlyTheAnswer()
        {
            // 꽃 바로 다음이 나비, 하트는 나비보다 나중, 해가 맨 마지막.
            string[] all = { "flower", "butterfly", "heart", "sun" };
            var fits = (from a in all from b in all from c in all from d in all
                        let o = new List<string> { a, b, c, d }
                        where o.Distinct().Count() == 4 && o.IndexOf("butterfly") == o.IndexOf("flower") + 1 && o.IndexOf("heart") > o.IndexOf("butterfly") && d == "sun"
                        select string.Join(",", o)).ToArray();
            CollectionAssert.AreEqual(new[] { string.Join(",", NewYearContent.FireAnswer) }, fits);
        }

        [Test] public void Song_UsesEveryBellOnTheRack()
        {
            OpenScene();
            var station = Object.FindAnyObjectByType<ChimeStation>();
            var bird = Object.FindAnyObjectByType<SongBird>();
            CollectionAssert.AreEqual(NewYearContent.Song, new SerializedObject(station).FindProperty("song").Strings());
            CollectionAssert.AreEqual(NewYearContent.Song, new SerializedObject(bird).FindProperty("song").Strings());
            CollectionAssert.IsSubsetOf(NewYearContent.Notes, NewYearContent.Song);
        }

        /// <summary>자물쇠의 답은 마당에 실제로 놓인 개수다.</summary>
        [Test] public void Gate_CountsMatchTheYard()
        {
            OpenScene();
            int lanterns = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Count(l => l.name == "Lantern" && l.transform.position.z is > 7.2f and < 20f);
            int snowmen = Object.FindObjectsByType<MessageObject>(FindObjectsInactive.Exclude).Count(m => m.name.EndsWith("Snowman"));
            CollectionAssert.AreEqual(NewYearContent.GateAnswer.Take(2), new[] { lanterns, snowmen });
            // 장독은 마당 모델에 붙어 있어 build_newyear.py의 목록과 화면으로 확인한다.
        }

        // ---- 맵 데이터 ----

        [Test] public void Map_IsValid() => CollectionAssert.IsEmpty(MapValidator.Validate(Map));

        [Test] public void Hints_CoverWholeMap()
        {
            var facts = new FactStore();
            var hints = new HintSelector(Map, facts);
            foreach (PuzzleEntry p in Map.puzzles)
            {
                Assert.AreEqual(p.id, hints.Current?.id);
                for (int i = 0; i < 3; i++) Assert.AreEqual(p.hints[i], hints.Next(out _, out _));
                facts.Set(FactId.PuzzleSolved(p.id));
            }
            Assert.IsNull(hints.Current);
        }

        [Test] public void Endings_DependOnPouches()
        {
            var facts = new FactStore();
            foreach (ItemEntry c in Map.collectibles) { Assert.AreEqual("newyear.basic", Map.PickEnding(facts).id); facts.Set(FactId.ItemOwned(c.id)); }
            Assert.AreEqual("newyear.true", Map.PickEnding(facts).id);
        }

        [Test] public void Sounds_AnswerEveryCue()
        {
            var ids = new HashSet<string>(Map.sounds.Where(s => !string.IsNullOrEmpty(s.id)).Select(s => s.id));
            foreach (string c in new[] { "jar.slide", "mix.insert", "mix.drop", "mix.pour", "mix.fail", "dial.tick", "lever.stuck", "book.pull", "book.back" }.Concat(NewYearContent.Notes.SelectMany(n => new[] { "chime." + n, "bird." + n }))
                         .Concat(Map.endings.Select(e => "ending." + e.id))) Assert.IsTrue(ids.Contains(c), c);
            Assert.IsEmpty(Map.sounds.Where(s => !s.clip).Select(s => s.id + s.fact), "소리 파일 없음");
            Assert.IsTrue(Map.musicBed && Map.musicTheme && Map.ambience && Map.calmAmbience);
            Assert.AreEqual(Map.musicBed.samples, Map.musicTheme.samples, "두 층의 길이가 다르면 반복할수록 어긋난다");
        }

        [Test] public void EveryLineHasVoice()
        {
            OpenScene();
            List<string> lines = VoiceTools.Collect(Map);
            Assert.Greater(lines.Count, 80);
            Assert.IsEmpty(lines.Where(t => !Map.voices.Find(t)), "음성이 없는 글");
            foreach (string t in lines)
                Assert.That(Map.voices.Find(t).length / t.Count(char.IsLetterOrDigit), Is.InRange(0.08f, 0.45f), "음성 길이가 글과 맞지 않는다: " + t);
        }

        // ---- 씬 ----

        /// <summary>쪽지, 단서, 재료가 다른 물체 속에 묻혀 누를 수 없게 되는 일을 막는다.</summary>
        [Test] public void EverythingCanBeTapped()
        {
            OpenScene();
            Physics.SyncTransforms();
            var buried = new List<string>();
            var walkways = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude).Where(c => c.name == "Walkway").Select(c => c.bounds).ToArray();
            foreach (Interactable item in Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude))
            {
                Collider body = item.GetComponentsInChildren<Collider>().FirstOrDefault(c => c.GetComponentInParent<Interactable>() == item); // 퍼즐 안에 든 다른 물체의 것은 뺀다.
                if (!body) continue;
                Vector3 center = body.bounds.center;
                int seen = 0;
                foreach (float far in new[] { 1.8f, 2.6f, 3.6f, 5f })
                    for (int i = 0; i < 16; i++)
                    {
                        Vector3 foot = center + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * far;
                        foreach (Bounds w in walkways.Where(w => foot.x > w.min.x && foot.x < w.max.x && foot.z > w.min.z && foot.z < w.max.z && Mathf.Abs(center.y - w.max.y) < 7f))
                        {
                            var eye = new Vector3(foot.x, w.max.y + 1.55f, foot.z);
                            if (Physics.CheckSphere(eye, 0.1f)) continue;
                            if (Physics.Raycast(eye, center - eye, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Collide) && hit.collider.GetComponentInParent<Interactable>() == item) seen++;
                        }
                    }
                if (seen < 4) buried.Add($"{item.name}({seen})");
            }
            Assert.IsEmpty(buried, "누를 수 있는 자리가 적은 물건");
        }

        [Test] public void MaterialsAndLightingAreComplete()
        {
            OpenScene();
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                foreach (Material m in r.sharedMaterials)
                {
                    Assert.IsTrue(m, r.name + ": 재질 없음");
                    Assert.AreNotEqual("Hidden/InternalErrorShader", m.shader.name, r.name);
                    Assert.IsFalse(m.name.StartsWith("GB_"), r.name + ": 회색 상자 재질");
                }
            Assert.IsNotEmpty(LightmapSettings.lightmaps);
            Assert.Greater(LightmapSettings.lightProbes.count, 100);
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include).Where(r => GameObjectUtility.AreStaticEditorFlagsSet(r.gameObject, StaticEditorFlags.ContributeGI) && r.receiveGI == ReceiveGI.Lightmaps))
                Assert.That(r.lightmapIndex, Is.InRange(0, LightmapSettings.lightmaps.Length - 1), r.name + ": 라이트맵 없음");
            foreach (ReflectionProbe p in Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Exclude)) Assert.IsTrue(p.bakedTexture, p.name);
            Assert.IsEmpty(Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l.lightmapBakeType != LightmapBakeType.Baked).Select(l => l.name), "실시간 조명");
        }

        /// <summary>한 번에 다 보여도 화면당 예산 30만 안이어야 한다.</summary>
        [Test] public void FitsMobileBudget()
        {
            OpenScene();
            long triangles = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include).Where(f => f.sharedMesh && f.GetComponent<Renderer>())
                .Sum(f => Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(i => (long)f.sharedMesh.GetIndexCount(i) / 3));
            string[] used = AssetDatabase.GetDependencies(Folder + "/NewYear.unity").Where(p => p.StartsWith(Folder)).ToArray();
            long bytes = 0;
            foreach (string path in used)
            {
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
                TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                if (path.StartsWith(Folder + "/Textures/")) Assert.IsTrue(android.overridden && android.format.ToString().StartsWith("ASTC"), path + ": ASTC가 아님");
                var texture = AssetDatabase.LoadAssetAtPath<Texture>(path);
                Assert.LessOrEqual(Mathf.Max(texture.width, texture.height), 2048, path);
                bytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture);
            }
            TestContext.WriteLine($"삼각형 {triangles}, 텍스처 {bytes >> 20}MB, 파일 {used.Sum(p => new FileInfo(p).Length) >> 20}MB");
            Assert.LessOrEqual(triangles, 300000, "맵 전체 삼각형");
            Assert.Less(bytes, 400L << 20, "텍스처 메모리");
            Assert.Less(used.Sum(p => new FileInfo(p).Length), 300L << 20, "맵 크기");
        }
    }

    static class SerializedStrings
    {
        public static string[] Strings(this SerializedProperty list) => Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).stringValue).ToArray();
    }
}
