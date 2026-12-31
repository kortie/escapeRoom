using System.Collections;
using System.IO;
using System.Linq;
using EscapeRoom.App;
using EscapeRoom.Core;
using EscapeRoom.Gameplay;
using EscapeRoom.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EscapeRoom.Tests
{
    /// <summary>예전 앱에서 올라온 사람과 처음 받은 사람이 모두 문제없이 시작하는지 본다.</summary>
    [Category("Stage5")]
    public class ReleaseTests : PlayTest
    {
        protected override string Scene => "Mansion";

        /// <summary>1단계 앱이 남긴 저장(순한 모드 항목이 없음)을 지금 앱에서 이어 한다.</summary>
        [UnityTest] public IEnumerator OldSaveContinues()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "mansion.save.json"),
                "{\"version\":1,\"mapId\":\"mansion\",\"facts\":[\"clue.mansion.photo.found\",\"item.mansion.minute_hand.owned\",\"item.mansion.minute_hand.used\",\"puzzle.mansion.p1_clock.solved\",\"story.mansion.footsteps.done\",\"story.mansion.intro.done\"]," +
                "\"puzzles\":[{\"id\":\"mansion.p2_books\",\"state\":\"snow\"}],\"position\":{\"x\":2.0,\"y\":0.0,\"z\":11.0},\"yaw\":90.0,\"difficulty\":1}");
            yield return Load();
            Click("이어하기");
            yield return null;
            GameContext game = session.Game;
            Assert.IsFalse(game.Gentle);
            Assert.IsTrue(game.Facts.Has(FactId.PuzzleSolved("mansion.p1_clock")));
            Assert.IsTrue(Find("StudyDoor").GetComponent<FactMover>().IsOpen);
            Assert.AreEqual(11f, session.Player.Position.z, 0.5f);
            yield return LookAndTap(Find("Book_snow").position);
            yield return Until(() => session.Control.Focus is SequenceStation, "책장 확대");
            var books = (SequenceStation)session.Control.Focus;
            Assert.AreEqual(1, books.Chosen.Count, "풀던 자리가 남아 있어야 한다");
            yield return new WaitForSeconds(0.6f);
            foreach (string id in new[] { "cherry", "maple", "sunflower" }) { TapFocused(Find("Book_" + id).position); yield return new WaitForSeconds(0.4f); }
            Assert.IsTrue(game.Facts.Has(FactId.PuzzleSolved(books.PuzzleId)));
        }

        [UnityTest] public IEnumerator HomeShowsLicensesAndOpensBuiltInMap()
        {
            yield return SceneManager.LoadSceneAsync("Home", LoadSceneMode.Single);
            yield return null;
            Click("만든 재료");
            yield return null; yield return null;
            Transform panel = Find("Credits");
            string shown = string.Join("\n", panel.GetComponentsInChildren<Text>().Select(t => t.text));
            foreach (string must in new[] { "AI로 합성한 목소리", "Poly Haven", "SIL OPEN FONT LICENSE", "PERMISSION & CONDITIONS", "TERMINATION", "DISCLAIMER" }) StringAssert.Contains(must, shown);
            Assert.Greater(panel.GetComponentInChildren<ScrollRect>().content.rect.height, 1000f, "전문을 넘겨 볼 수 있어야 한다");
            Click("닫기");
            Assert.IsFalse(panel.gameObject.activeSelf);
            foreach (var card in Object.FindAnyObjectByType<HomeScreen>().Catalog.maps)
                Assert.AreEqual(card.scene, Path.GetFileNameWithoutExtension(Enumerable.Range(0, SceneManager.sceneCountInBuildSettings).Select(SceneUtility.GetScenePathByBuildIndex).First(p => p.EndsWith("/" + card.scene + ".unity"))));
            Click("Map kitchen");
            float end = Time.realtimeSinceStartup + 150f; // PC 에디터는 처음 여는 맵을 준비하느라 오래 걸린다.
            while (SceneManager.GetActiveScene().name != "Kitchen" && Time.realtimeSinceStartup < end) yield return null;
            yield return null;
            session = Object.FindAnyObjectByType<GameSession>();
            Assert.IsNotNull(session, $"맵이 열리지 않았다: 지금 씬 '{SceneManager.GetActiveScene().name}', 안내 '{GameObject.Find("Status")?.GetComponent<Text>().text}'");
            Assert.AreEqual("kitchen", session.Map.id);
        }
    }
}
