using System.Collections.Generic;
using System.IO;
using System.Linq;
using EscapeRoom.Content;
using EscapeRoom.Core;
using EscapeRoom.Gameplay;
using EscapeRoom.Puzzle;
using EscapeRoom.Save;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EscapeRoom.Tests
{
    [Category("Stage1")]
    public class RuleTests
    {
        static readonly string[] Answer = { "snow", "cherry", "maple", "sunflower" };

        [Test] public void Dial_WrapsAndSolvesWithinTolerance()
        {
            var d = new DialRule(720, 220, 2, 719);
            Assert.IsFalse(d.IsSolved);
            d.Turn(1); Assert.AreEqual(0, d.Value);
            d.Turn(-1); Assert.AreEqual(719, d.Value);
            d.Set(222); Assert.IsTrue(d.IsSolved);
            d.Set(223); Assert.IsFalse(d.IsSolved);
        }

        [Test] public void Dial_ToleranceCrossesZero() => Assert.IsTrue(new DialRule(720, 1, 3, 718).IsSolved);

        [Test] public void Dial_StepSnapsToMarks()
        {
            var d = new DialRule(720, 220, 2, 719);
            d.Step(5); Assert.AreEqual(0, d.Value);
            d.Set(63); d.Step(-5); Assert.AreEqual(60, d.Value);
            d.Step(-5); Assert.AreEqual(55, d.Value);
        }

        [Test] public void Dial_ButtonsAloneCanReachAnswer()
        {
            var d = new DialRule(720, 220, 2, 719);
            for (int i = 0; i < 9; i++) d.Step(5);
            for (int i = 0; i < 3; i++) d.Turn(60);
            Assert.AreEqual(220, d.Value);
        }

        [Test] public void Sequence_OnlyOneOfAllOrdersSolves()
        {
            int solved = 0;
            foreach (var order in Permute(Answer.ToList()))
            {
                var r = new SequenceRule(Answer);
                foreach (string id in order) r.Choose(id);
                if (r.IsSolved) solved++; else Assert.IsEmpty(r.Chosen);
            }
            Assert.AreEqual(1, solved);
        }

        static IEnumerable<List<string>> Permute(List<string> items)
        {
            if (items.Count <= 1) { yield return items; yield break; }
            foreach (string head in items)
                foreach (var tail in Permute(items.Where(i => i != head).ToList()))
                    yield return new List<string> { head }.Concat(tail).ToList();
        }

        [Test] public void Sequence_DoesNotRevealMistakeEarlyAndCanUndo()
        {
            var r = new SequenceRule(Answer);
            Assert.AreEqual(SequenceResult.Added, r.Choose("maple"));
            Assert.AreEqual(SequenceResult.Removed, r.Choose("maple"));
            Assert.AreEqual(SequenceResult.Ignored, r.Choose("없는 책"));
        }

        [Test] public void Sequence_RestoreIgnoresBadData()
        {
            var r = new SequenceRule(Answer);
            r.Restore("snow,bogus,snow,cherry", false);
            CollectionAssert.AreEqual(new[] { "snow", "cherry" }, r.Chosen);
            r.Restore("snow,cherry,maple,sunflower", false);
            Assert.AreEqual(3, r.Chosen.Count, "완성된 상태로 갇히면 안 된다");
        }

        [Test] public void Facts_NotifyOnceAndLoadSilently()
        {
            var f = new FactStore(); int n = 0; f.Added += _ => n++;
            Assert.IsTrue(f.Set("a")); Assert.IsFalse(f.Set("a"));
            f.Load(new[] { "b", "", null });
            Assert.AreEqual(1, n); Assert.IsFalse(f.Has("a")); Assert.AreEqual(1, f.Count);
        }

        [Test] public void Item_CanBeUsedOnlyOnce()
        {
            var g = new GameContext();
            Assert.IsFalse(g.UseItem("k")); g.GiveItem("k");
            Assert.IsTrue(g.UseItem("k")); Assert.IsFalse(g.UseItem("k")); g.GiveItem("k"); Assert.IsFalse(g.Owns("k"));
        }

        static MapDefinition Map => AssetDatabase.LoadAssetAtPath<MapDefinition>("Assets/_Project/Maps/Mansion/Mansion_Map.asset");

        [Test] public void Map_IsValid() => CollectionAssert.IsEmpty(MapValidator.Validate(Map));

        [Test] public void Map_ValidatorFindsMistakes()
        {
            MapDefinition bad = Object.Instantiate(Map);
            bad.puzzles[1].requires = new[] { "puzzle.typo.solved" };
            bad.puzzles[0].hints = new string[1];
            bad.items.Add(bad.items[0]);
            Assert.AreEqual(3, MapValidator.Validate(bad).Count);
            Object.DestroyImmediate(bad);
        }

        [Test] public void Hint_EscalatesAndFollowsProgress()
        {
            var g = new GameContext(); var h = new HintSelector(Map, g.Facts);
            for (int i = 1; i <= 4; i++) { h.Next(out int level, out _); Assert.AreEqual(Mathf.Min(i, 3), level); }
            string first = h.Current.id;
            g.Facts.Set(FactId.PuzzleSolved(first));
            Assert.AreNotEqual(first, h.Current.id);
            g.Facts.Set(FactId.PuzzleSolved(h.Current.id));
            Assert.IsNull(h.Next(out _, out _));
        }

        [Test] public void Story_PlaysOnce()
        {
            var g = new GameContext(); int lines = 0; g.Narrated += _ => lines++;
            using var s = new StoryDirector(Map, g);
            s.Evaluate(); int intro = lines; Assert.Greater(intro, 0);
            s.Evaluate(); g.Facts.Set("unrelated"); Assert.AreEqual(intro, lines);
        }

        [Test] public void Save_RoundTripBackupAndCorruption()
        {
            string dir = Path.Combine(Path.GetTempPath(), "escaperoom-test-" + System.Guid.NewGuid());
            try
            {
                var store = new SaveStore(dir, "m");
                Assert.IsFalse(store.Exists);
                var g = new GameContext(); g.GiveItem("k"); g.PuzzleStates["p"] = "123";
                store.Save(SaveData.Capture("m", g, new Vector3(1, 2, 3), 90));
                g.GiveItem("second");
                store.Save(SaveData.Capture("m", g, Vector3.zero, 0));

                Assert.IsTrue(store.TryLoad(out SaveData d));
                var loaded = new GameContext(); d.Apply(loaded);
                Assert.IsTrue(loaded.Owns("k") && loaded.Owns("second")); Assert.AreEqual("123", loaded.PuzzleStates["p"]);

                File.WriteAllText(Path.Combine(dir, "m.save.json"), "{깨진 파일");
                Assert.IsTrue(store.TryLoad(out d), "직전 백업으로 복구해야 한다");
                Assert.AreEqual(90f, d.yaw);
                File.WriteAllText(Path.Combine(dir, "m.save.json.bak"), "{\"version\":999,\"mapId\":\"m\"}");
                Assert.IsFalse(store.TryLoad(out _));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }
    }
}
