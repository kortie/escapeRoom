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
    /// <summary>맵 2의 퍼즐 정답이 하나뿐인지, 맵 데이터와 그래픽이 빠짐없는지 본다.</summary>
    [Category("Stage4")]
    public class KitchenRuleTests
    {
        const string Folder = "Assets/_Project/Maps/Kitchen";
        static MapDefinition Map => AssetDatabase.LoadAssetAtPath<MapDefinition>(Folder + "/Kitchen_Map.asset");
        static void OpenScene() { if (EditorSceneManager.GetActiveScene().path != Folder + "/Kitchen.unity") EditorSceneManager.OpenScene(Folder + "/Kitchen.unity"); }

        // ---- 퍼즐 ----

        [Test] public void Scale_OnlyOneMixtureBalances()
        {
            int[] grams = { 4, 4, 2, 2, 1, 1 };
            var answers = new HashSet<string>();
            for (int mask = 0; mask < 64; mask++)
            {
                var r = new BalanceRule(grams, 4, 11);
                foreach (int i in Enumerable.Range(0, 6).Where(i => (mask >> i & 1) == 1)) r.Toggle(i);
                if (r.IsSolved) answers.Add(string.Join(",", r.Placed.Select(i => grams[i]).OrderByDescending(g => g)));
            }
            CollectionAssert.AreEqual(new[] { "4,4,2,1" }, answers);
        }

        [Test] public void Scale_KeepsSlotsAndIgnoresBadSave()
        {
            var r = new BalanceRule(new[] { 4, 4, 2, 2, 1, 1 }, 4, 11);
            for (int i = 2; i < 6; i++) Assert.IsTrue(r.Toggle(i));
            Assert.IsFalse(r.Toggle(0), "칸이 다 차면 더 올릴 수 없다");
            Assert.IsTrue(r.Toggle(2));
            r.Restore("9,-1,abc,0,0");
            Assert.That(r.Placed, Is.All.InRange(0, 5));
            CollectionAssert.AllItemsAreUnique(r.Placed);
        }

        [Test] public void Spices_NoteAllowsOnlyTheAnswer()
        {
            string[] jars = { "red", "yellow", "green", "white" };
            var fits = (from a in jars from b in jars from c in jars from d in jars
                        let o = new List<string> { a, b, c, d }
                        where o.Distinct().Count() == 4 && o.IndexOf("red") + 1 == o.IndexOf("yellow") && o.IndexOf("green") is 1 or 2 && o.IndexOf("white") > o.IndexOf("green")
                        select string.Join(",", o)).ToArray();
            CollectionAssert.AreEqual(new[] { "red,yellow,green,white" }, fits);
        }

        [Test] public void Spices_SwapSolves()
        {
            var r = new ArrangeRule(new[] { "red", "yellow", "green", "white" }, new[] { "green", "white", "yellow", "red" });
            r.Swap("green", "red"); r.Swap("white", "yellow");
            Assert.IsFalse(r.IsSolved);
            r.Restore(r.Capture());
            r.Swap("white", "green");
            Assert.IsTrue(r.IsSolved);
            r.Restore("red,red,green,white");
            Assert.IsTrue(r.IsSolved, "잘못된 저장은 무시한다");
        }

        static RobotRule Robot() => new RobotRule(4, 4, new RobotPose(0, 0, 0), (2, 2), new[] { (0, 2), (2, 1) }, 7);

        [Test] public void Robot_NeedsAllSevenCards()
        {
            var solved = new List<string>();
            void Try(string cards)
            {
                RobotRule r = Robot();
                r.Restore(cards);
                r.Run(out bool arrived, out _);
                if (arrived) solved.Add(cards);
                else if (cards.Length < 7) foreach (char c in "FLR") Try(cards + c);
            }
            Try("");
            TestContext.WriteLine(string.Join(" ", solved));
            CollectionAssert.Contains(solved, "FRFLFRF", "힌트와 쉬움에서 쓰는 길");
            // 의자 다리 사이로 난 길은 하나뿐이고, 어느 쪽으로 돌아도 카드를 다 써야 한다.
            Assert.IsTrue(solved.All(s => s.Length == 7), "카드가 남는 지름길이 있다");
        }

        [Test] public void Robot_StopsAtWalls()
        {
            RobotRule r = Robot();
            r.Restore("FFF");
            List<RobotPose> path = r.Run(out bool arrived, out bool bumped);
            Assert.IsTrue(bumped); Assert.IsFalse(arrived);
            Assert.IsTrue(path.All(p => r.IsOpen(p.X, p.Y)));
        }

        [Test] public void Mirrors_OnlyAnswerReachesFlower()
        {
            var s = new[] { (2, 0), (2, 3), (-1, 3) };
            var hits = new List<string>();
            for (int n = 0; n < 512; n++)
            {
                var r = new MirrorRule(s, (5, 0), 6, (-1, 0), new[] { n / 64, n / 8 % 8, n % 8 });
                if (r.IsSolved) hits.Add(r.Capture());
            }
            TestContext.WriteLine(string.Join(" / ", hits));
            // 숟가락은 앞뒤가 모두 비치므로 반 바퀴 돌린 것은 같은 답이다.
            CollectionAssert.AreEqual(new[] { "1,1,3" }, hits.Select(h => string.Join(",", h.Split(',').Select(v => int.Parse(v) % 4))).Distinct());
            Assert.IsFalse(new MirrorRule(s, (5, 0), 6, (-1, 0), new[] { 4, 2, 7 }).IsSolved, "처음부터 풀려 있다");
        }

        [Test] public void Candy_RecipeAllowsOnlyTheAnswer()
        {
            var fits = new List<string>();
            for (int salt = 0; salt <= 12; salt++) for (int dew = 0; salt + dew <= 12; dew++)
            {
                int honey = 12 - salt - dew;
                var r = new MixRule(KitchenContent.CandyAnswer);
                r.Restore($"{salt},{dew},{honey}");
                Assert.AreEqual(salt == 2 && dew == 4 && honey == 6, r.Mix() == MixResult.Solved);
                if (dew == 2 * salt && honey == salt + dew) fits.Add($"{salt},{dew},{honey}");
            }
            CollectionAssert.AreEqual(new[] { "2,4,6" }, fits);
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

        [Test] public void Endings_DependOnNotes()
        {
            var facts = new FactStore();
            foreach (ItemEntry c in Map.collectibles) { Assert.AreEqual("kitchen.basic", Map.PickEnding(facts).id); facts.Set(FactId.ItemOwned(c.id)); }
            Assert.AreEqual("kitchen.true", Map.PickEnding(facts).id);
        }

        [Test] public void Sounds_AnswerEveryCue()
        {
            var ids = new HashSet<string>(Map.sounds.Where(s => !string.IsNullOrEmpty(s.id)).Select(s => s.id));
            foreach (string c in new[] { "scale.put", "scale.take", "jar.slide", "card.put", "card.take", "robot.start", "robot.bump", "robot.lost", "mirror.turn", "mix.insert", "mix.drop", "mix.pour", "mix.fail", "ride.climb", "ride.slide", "ride.robot", "ride.fly" }
                         .Concat(Map.endings.Select(e => "ending." + e.id))) Assert.IsTrue(ids.Contains(c), c);
            Assert.IsEmpty(Map.sounds.Where(s => !s.clip).Select(s => s.id + s.fact), "소리 파일 없음");
            Assert.IsTrue(Map.musicBed && Map.musicTheme && Map.ambience && Map.calmAmbience);
            Assert.AreEqual(Map.musicBed.samples, Map.musicTheme.samples, "두 층의 길이가 다르면 반복할수록 어긋난다");
        }

        [Test] public void EveryLineHasVoice()
        {
            OpenScene();
            List<string> lines = VoiceTools.Collect(Map);
            Assert.Greater(lines.Count, 90);
            Assert.IsEmpty(lines.Where(t => !Map.voices.Find(t)), "음성이 없는 글");
            foreach (string t in lines)
                Assert.That(Map.voices.Find(t).length / t.Count(char.IsLetterOrDigit), Is.InRange(0.08f, 0.45f), "음성 길이가 글과 맞지 않는다: " + t);
        }

        /// <summary>새 맵은 앱 코드를 고치지 않고 더한다. 앱과 공용 코드가 특정 맵을 알면 안 된다.</summary>
        [Test] public void AppAndCoreKnowNoMap()
        {
            foreach (string dir in new[] { "App", "Core", "UI", "Save", "Content", "Audio" })
                foreach (string file in Directory.GetFiles("Assets/_Project/Code/" + dir, "*.cs", SearchOption.AllDirectories))
                {
                    string text = string.Join("\n", File.ReadAllLines(file).Where(l => !l.TrimStart().StartsWith("//")));
                    foreach (string word in new[] { "\"kitchen", "\"mansion", "\"newyear", "Kitchen", "Mansion", "NewYear" }) StringAssert.DoesNotContain(word, text, file);
                }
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
            string[] used = AssetDatabase.GetDependencies(Folder + "/Kitchen.unity").Where(p => p.StartsWith(Folder)).ToArray();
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
}
