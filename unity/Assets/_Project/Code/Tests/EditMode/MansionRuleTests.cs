using System.Collections.Generic;
using System.Linq;
using EscapeRoom.Content;
using EscapeRoom.Core;
using EscapeRoom.Gameplay;
using EscapeRoom.Puzzle;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EscapeRoom.Tests.EditMode
{
    /// <summary>맵 1 뒷부분의 퍼즐 규칙과 맵 데이터.</summary>
    [Category("Stage3")]
    public class MansionRuleTests
    {
        static MapDefinition Map => AssetDatabase.LoadAssetAtPath<MapDefinition>("Assets/_Project/Maps/Mansion/Mansion_Map.asset");

        [Test] public void Gears_OnlyOneArrangementSolves()
        {
            int[] teeth = { 18, 24, 36 };
            var solved = new List<string>();
            foreach (int a in teeth) foreach (int b in teeth)
            {
                var r = new GearTrainRule(12, new[] { 30, 54 }, 3);
                r.Place(a); r.Place(b);
                if (r.IsSolved) solved.Add(a + "," + b);
            }
            CollectionAssert.AreEqual(new[] { "18,36" }, solved);
        }

        [Test] public void Gears_RemovingInnerAlsoRemovesOuter()
        {
            var r = new GearTrainRule(12, new[] { 30, 54 }, 3);
            Assert.AreEqual(GearFit.TooBig, r.Place(24));
            Assert.AreEqual(GearFit.Meshes, r.Place(18));
            Assert.AreEqual(GearFit.TooSmall, r.Place(24));
            Assert.IsTrue(r.Remove(18));
            Assert.IsEmpty(r.Placed);
            r.Restore("18,bogus,99");
            CollectionAssert.AreEqual(new[] { 18 }, r.Placed);
        }

        [Test] public void Melody_AcceptsLeadingMistakesButNotWrongOrder()
        {
            string[] song = { "sol", "mi", "do", "re", "sol" };
            var r = new MelodyRule(song);
            foreach (string n in new[] { "do", "sol", "sol", "mi", "do", "re" }) Assert.IsFalse(r.Play(n));
            Assert.AreEqual("sol", r.Next);
            Assert.IsTrue(r.Play("sol"));

            r = new MelodyRule(song);
            foreach (string n in new[] { "sol", "mi", "re", "do", "sol" }) Assert.IsFalse(r.Play(n));
            Assert.AreEqual(1, r.Matched, "마지막 음부터 다시 이어 갈 수 있다");
        }

        /// <summary>그림 조각이 가구의 충돌체 속에 묻혀 누를 수 없게 되는 일을 막는다.</summary>
        [Test] public void DrawingsCanBeTapped()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Maps/Mansion/Mansion.unity");
            Physics.SyncTransforms();
            foreach (PickupItem item in Object.FindObjectsByType<PickupItem>(FindObjectsInactive.Exclude).Where(p => p.name.StartsWith("Drawing")))
            {
                Vector3 center = item.GetComponentInChildren<Collider>().bounds.center;
                int seen = 0;
                for (int i = 0; i < 16; i++)
                {
                    Vector3 eye = new Vector3(center.x, 1.55f, center.z) + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * 1.3f;
                    if (Physics.Raycast(eye, center - eye, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Collide) && hit.collider.GetComponentInParent<PickupItem>() == item) seen++;
                }
                Assert.GreaterOrEqual(seen, 4, item.name + "을(를) 누를 수 있는 방향이 적다");
            }
        }

        [Test] public void Code_OnlyAnswerSolves()
        {
            int solved = 0;
            for (int n = 0; n < 10000; n++)
            {
                var r = new CodeRule(new[] { 1, 4, 9, 7 });
                r.Restore($"{n / 1000},{n / 100 % 10},{n / 10 % 10},{n % 10}");
                if (r.IsSolved) { solved++; Assert.AreEqual(1497, n); }
            }
            Assert.AreEqual(1, solved);
        }

        [Test] public void Crank_OnlyTurnsForward()
        {
            var r = new CrankRule(720f);
            r.Turn(300f); r.Turn(-200f);
            Assert.AreEqual(300f, r.Turned);
            Assert.AreEqual(420f, r.Turn(1000f));
            Assert.IsTrue(r.IsSolved);
        }

        /// <summary>퍼즐을 차례로 풀면 늘 다음 퍼즐의 힌트가 나온다.</summary>
        [Test] public void Hints_CoverWholeMap()
        {
            var facts = new FactStore();
            var hints = new HintSelector(Map, facts);
            foreach (PuzzleEntry p in Map.puzzles)
            {
                foreach (string f in p.requires.Where(f => f.StartsWith("item."))) facts.Set(f);
                Assert.AreEqual(p.id, hints.Current?.id);
                for (int i = 0; i < 3; i++) Assert.AreEqual(p.hints[i], hints.Next(out _, out _));
                facts.Set(FactId.PuzzleSolved(p.id));
            }
            Assert.IsNull(hints.Current);
        }

        [Test] public void Endings_DependOnDrawings()
        {
            var facts = new FactStore();
            Assert.AreEqual("mansion.basic", Map.PickEnding(facts).id);
            foreach (ItemEntry c in Map.collectibles)
            {
                Assert.AreEqual("mansion.basic", Map.PickEnding(facts).id);
                facts.Set(FactId.ItemOwned(c.id));
            }
            Assert.AreEqual("mansion.true", Map.PickEnding(facts).id);
        }

        /// <summary>코드가 부르는 소리가 모두 맵 데이터에 있어야 한다.</summary>
        [Test] public void Sounds_AnswerEveryCue()
        {
            var ids = new HashSet<string>(Map.sounds.Where(s => !string.IsNullOrEmpty(s.id)).Select(s => s.id));
            string[] cues = { "gear.in", "gear.out", "gear.clash", "dial.tick", "lever.stuck", "crank.insert", "crank.click", "doll.step", "book.pull", "book.back" };
            foreach (string c in cues.Concat(new[] { "do", "re", "mi", "sol" }.SelectMany(n => new[] { "bird." + n, "chime." + n })).Concat(Map.endings.Select(e => "ending." + e.id)))
                Assert.IsTrue(ids.Contains(c), c);
            Assert.AreEqual(Map.musicBed.samples, Map.pulse.samples, "초침은 음악과 박자가 맞아야 한다");
        }

        /// <summary>한 번에 그려지는 것은 지금 있는 방과 열린 문 너머뿐이다. 이웃까지 더해도 예산 안이어야 한다.</summary>
        [Test] public void EveryZoneFitsBudget()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Maps/Mansion/Mansion.unity");
            var zones = Object.FindAnyObjectByType<ZoneCulling>().Zones;
            long Triangles(ZoneCulling.Zone z) => z.roots.SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true)).Where(f => f.sharedMesh)
                .Sum(f => Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(i => (long)f.sharedMesh.GetIndexCount(i) / 3));
            long[] each = zones.Select(Triangles).ToArray();
            for (int i = 0; i < each.Length; i++) TestContext.WriteLine($"{zones[i].id} {each[i]}");
            for (int i = 0; i + 1 < 5; i++) Assert.LessOrEqual(each[i] + each[i + 1], 300000, zones[i].id + "와 다음 방");
            var inside = new HashSet<Renderer>(zones.SelectMany(z => z.roots).SelectMany(r => r.GetComponentsInChildren<Renderer>(true)));
            Assert.IsEmpty(Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include).Where(r => !inside.Contains(r) && r.name != "MoonShade").Select(r => r.name), "어느 구역에도 없어 늘 그려지는 물체");
        }
    }
}
