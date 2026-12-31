using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EscapeRoom.Core;
using EscapeRoom.Gameplay;
using EscapeRoom.Puzzle;
using EscapeRoom.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace EscapeRoom.Tests
{
    /// <summary>맵 2 전체를 화면을 눌러 진행하고, 두 결말과 난이도, 저장, 탈것을 확인한다.</summary>
    [Category("Stage4")]
    public class KitchenComplete : PlayTest
    {
        protected override string Scene => "Assets/_Project/Maps/Kitchen/Kitchen.unity";
        const float Counter = 27f, Deck = 31.2f, Desk = 22f;

        static readonly string[] Order = { "kitchen.p1_scale", "kitchen.p2_spices", "kitchen.p3_robot", "kitchen.p4_mirrors", "kitchen.p5_candy" };
        static string Solved(int i) => FactId.PuzzleSolved(Order[i]);

        static string[] After(int solved, params string[] more)
        {
            var facts = new List<string>(Order.Take(solved).Select(FactId.PuzzleSolved)) { FactId.StoryDone("kitchen.intro") };
            foreach ((string item, int from) in new[] { ("kitchen.star_salt", 2), ("kitchen.dew", 4) })
                if (solved >= from) { facts.Add(FactId.ItemOwned(item)); if (solved >= 5) facts.Add(FactId.ItemUsed(item)); }
            return facts.Concat(more).ToArray();
        }

        static Vector3 Center(string name) => Find(name).GetComponentInChildren<Collider>().bounds.center;

        IEnumerator Collect(string name, string item)
        {
            yield return LookAndTap(Center(name));
            yield return Until(() => session.Game.Facts.Has(FactId.ItemOwned(item)), item);
        }

        /// <summary>탈것을 눌러 끝까지 타고 간다.</summary>
        IEnumerator Travel(string name, float arriveY, string shot = null)
        {
            Collider body = Find(name).GetComponent<Collider>();
            var ride = body.GetComponent<Ride>();
            yield return LookAndTap(body.bounds.center);
            yield return Until(() => ride.Riding, name + " 출발");
            if (shot != null) { yield return new WaitForSeconds(2.6f); yield return Shot(shot); }
            yield return Until(() => !ride.Riding, name + " 도착", 20f);
            yield return null;
            Assert.IsNull(session.Control.Focus);
            Assert.Less(Vector3.Distance(session.Player.View.transform.position, session.Player.Head.position), 2f, name + " 도착할 때 화면이 튄다");
            Assert.AreEqual(arriveY, session.Player.Position.y, 0.4f, name + " 도착 높이");
            Assert.Less(Vector3.Distance(session.Player.Position, ride.Arrival.position), 1f, name + " 도착 자리");
        }

        [UnityTest, Timeout(400000)] public IEnumerator PlaysWholeMapToTrueEnding()
        {
            yield return Load();
            Click("새로 시작");
            Time.timeScale = 2f;
            GameContext game = session.Game;
            yield return new WaitForSeconds(0.5f);
            yield return Shot("40_counter");

            // 조리대
            yield return Walk(17.4f, 37f, Counter);
            yield return Collect("Note1", "kitchen.note1");
            yield return Walk(10f, 35.9f, Counter);
            yield return Open<ClueStation>(Center("Clue_7"));
            yield return Shot("41_scale_note");
            Assert.IsTrue(game.Facts.Has(FactId.ClueFound("kitchen.scale_note")));
            Click("Back");
            yield return Walk(0.6f, 31.2f, Counter);
            yield return LookAndTap(Center("ForkLadder"));
            yield return Until(() => session.Hud.CurrentMessage != null && session.Hud.CurrentMessage.Contains("기울어서"), "잠긴 사다리");
            Assert.AreEqual(Counter, session.Player.Position.y, 0.4f);
            yield return Walk(4f, 32f, Counter);
            yield return Open<BalanceStation>(Center("Piece1"));
            var scale = (BalanceStation)session.Control.Focus;
            foreach (int i in new[] { 0, 1, 2, 3 }) { TapFocused(Center("Piece" + i)); yield return new WaitForSeconds(0.9f); }
            Assert.IsFalse(game.Facts.Has(Solved(0)), "12그램으로 풀렸다");
            yield return Shot("42_scale");
            TapFocused(Center("Piece3")); yield return new WaitForSeconds(1.6f);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, scale.Rule.Placed);
            TapFocused(Center("Piece4"));
            Assert.IsTrue(game.Facts.Has(Solved(0)));
            Click("Back");
            yield return Walk(0.6f, 31.2f, Counter);
            yield return Travel("ForkLadder", Deck);

            // 선반
            yield return Shot("43_shelf");
            yield return Walk(-13.1f, 40f, Deck);
            yield return Open<ClueStation>(Center("Clue_5"));
            Click("Back");
            yield return Open<ArrangeStation>(Center("Jar_white"));
            var jars = (ArrangeStation)session.Control.Focus;
            foreach (string id in new[] { "green", "red", "white", "yellow" }) { TapFocused(Center("Jar_" + id)); yield return new WaitForSeconds(0.9f); }
            Assert.IsFalse(game.Facts.Has(Solved(1)));
            yield return Shot("44_spices");
            TapFocused(Center("Jar_white")); yield return new WaitForSeconds(0.5f);
            TapFocused(Center("Jar_green"));
            CollectionAssert.AreEqual(jars.Answer, jars.Order);
            Assert.IsTrue(game.Facts.Has(Solved(1)));
            Click("Back");
            yield return new WaitForSeconds(1.5f);
            yield return Walk(-7.4f, 40.6f, Deck);
            yield return Collect("StarSalt", "kitchen.star_salt");
            yield return Walk(-19.6f, 41.4f, Deck);
            yield return Collect("Note2", "kitchen.note2");
            // 조리대로 내려갔다가 다시 올라올 수 있다.
            yield return Walk(-6.6f, 40f, Deck);
            yield return Travel("Bridge", Counter);
            yield return Walk(0.6f, 31.2f, Counter);
            yield return Travel("ForkLadder", Deck);
            yield return Walk(-17.6f, 40.2f, Deck);
            yield return Travel("Zipline", 0f, "45_zipline");

            // 바닥
            yield return Shot("46_floor");
            yield return Travel("YarnClimb", Deck);
            yield return Walk(-17.6f, 40.2f, Deck);
            yield return Travel("Zipline", 0f);
            yield return Walk(27f, -14.6f);
            yield return LookAndTap(Center("Robot"));
            yield return Until(() => session.Hud.CurrentMessage != null && session.Hud.CurrentMessage.Contains("콧수염"), "로봇청소기");
            yield return Walk(38f, -21.6f);
            yield return Open<RobotStation>(Center("Tray"));
            var robot = (RobotStation)session.Control.Focus;
            Click("Action 앞으로"); Click("Action 앞으로"); Click("Action 출발!");
            yield return Until(() => !robot.Running, "부딪히고 돌아오기", 15f);
            Assert.IsFalse(game.Facts.Has(Solved(2)));
            Click("Action 하나 빼기");
            foreach (string card in new[] { "오른쪽 돌기", "앞으로", "왼쪽 돌기", "앞으로", "오른쪽 돌기", "앞으로" }) Click("Action " + card);
            yield return null;
            yield return Shot("47_robot");
            Click("Action 출발!");
            yield return Until(() => game.Facts.Has(Solved(2)), "먼지대장 도착", 20f);
            Click("Back");
            yield return Walk(46f, 2.4f);
            yield return Collect("Note3", "kitchen.note3");
            yield return Walk(42f, -3.6f);
            yield return Travel("Robot", 0f, "48_ride");
            Assert.Greater(session.Player.Position.x, 57f);

            // 베란다
            yield return Shot("49_garden");
            yield return Walk(60.6f, 1f);
            yield return Travel("DoorSill", 0f);
            yield return Walk(42f, -3.6f);
            yield return Travel("Robot", 0f);
            yield return Walk(80.4f, -1.6f);
            yield return Collect("Note4", "kitchen.note4");
            yield return Walk(69f, -14.6f);
            yield return Open<MirrorStation>(Center("SpoonPot0"));
            var mirrors = (MirrorStation)session.Control.Focus;
            for (int i = 0; i < 3; i++)
                for (int k = 0; mirrors.Rule.Turn[i] != mirrors.Answer[i]; k++)
                {
                    Assert.Less(k, 8);
                    TapFocused(Center("SpoonPot" + i));
                    yield return new WaitForSeconds(0.3f);
                }
            Assert.IsTrue(game.Facts.Has(Solved(3)));
            yield return Shot("50_mirrors");
            Click("Back");
            yield return Walk(62.6f, -14.6f);
            yield return Collect("Dew", "kitchen.dew");
            yield return Shot("51_flower");
            yield return Walk(64.4f, -19f);
            yield return Travel("LadybugRide", Desk, "52_fly");

            // 실험대
            yield return Shot("53_bench");
            yield return Walk(-24.6f, 3.4f, Desk);
            yield return Collect("Note5", "kitchen.note5");
            yield return Walk(-40f, -2f, Desk);
            yield return Open<ClueStation>(Center("Clue_6"));
            Click("Back");
            yield return Walk(-34f, -7f, Desk);
            yield return Open<MixStation>(Center("Bottle1"));
            Assert.IsEmpty(session.Control.Focus.Actions, "재료를 꽂기 전에는 섞을 수 없다");
            Click("Item kitchen.star_salt"); yield return null;
            Click("Item kitchen.dew"); yield return null;
            for (int i = 0; i < 12; i++) TapFocused(Center("Bottle2"));
            Click("Action 섞기!");
            Assert.IsFalse(game.Facts.Has(Solved(4)));
            yield return null;
            foreach ((int bottle, int drops) in new[] { (0, 2), (1, 4), (2, 6) }) for (int i = 0; i < drops; i++) { TapFocused(Center("Bottle" + bottle)); yield return null; }
            yield return new WaitForSeconds(1.2f);
            yield return Shot("54_mix");
            Click("Action 섞기!");
            Assert.IsTrue(game.Facts.Has(Solved(4)));
            Click("Back");
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Find("Art_Aunt").gameObject.activeInHierarchy, "이모가 나오지 않았다");

            // 다시 베란다에 다녀올 수 있다.
            yield return Walk(-23.6f, -7f, Desk);
            yield return Travel("BenchLadybug", 0f);
            yield return Walk(64.4f, -19f);
            yield return Travel("LadybugRide", Desk);
            yield return Walk(-28f, -7.6f, Desk);
            yield return Shot("55_aunt");
            yield return LookAndTap(Center("CandyDish"));
            yield return Until(() => session.Hud.EndingShown, "결말", 120f);
            yield return Shot("56_true_ending");
            Assert.IsTrue(game.Facts.Has(FactId.EndingSeen("kitchen.true")));
            Click("구역 고르기");
            yield return null;
            Click("양념 선반");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(Deck, session.Player.Position.y, 0.4f);
        }

        [UnityTest, Timeout(120000)] public IEnumerator EndsWithoutNotesToo()
        {
            yield return Resume("kitchen", new Vector3(-28f, Desk, -8f), 0f, Difficulty.Normal, false, After(5));
            Time.timeScale = 4f;
            yield return LookAndTap(Center("CandyDish"));
            yield return Until(() => session.Game.Facts.Has(FactId.EndingSeen("kitchen.basic")), "기본 결말");
            yield return Until(() => session.Hud.EndingShown, "결말 화면", 240f);
            Click("더 둘러보기");
            for (int i = 1; i <= 5; i++) session.Game.GiveItem("kitchen.note" + i);
            yield return new WaitForSeconds(0.5f);
            yield return LookAndTap(Center("CandyDish"));
            yield return Until(() => session.Game.Facts.Has(FactId.EndingSeen("kitchen.true")), "진엔딩");
        }

        [UnityTest, Timeout(120000)] public IEnumerator EveryDifficultyIsSolvable([Values] Difficulty difficulty)
        {
            yield return Resume("kitchen", new Vector3(20f, Counter, 37.5f), 0f, difficulty, false);
            GameContext game = session.Game;
            bool easy = difficulty == Difficulty.Easy, hard = difficulty == Difficulty.Hard;
            void At(FocusStation s) { session.Control.LeaveFocus(); session.Control.Use(s); }

            var scale = Object.FindAnyObjectByType<BalanceStation>();
            At(scale);
            Assert.AreEqual(easy ? 2 : 0, scale.Rule.Placed.Count, "쉬움은 각설탕 둘이 올라가 있다");
            Assert.AreEqual(!hard, scale.Actions[0].Label.Contains("g"), "어려움은 무게를 적지 않는다");
            foreach (int i in easy ? new[] { 2, 4 } : new[] { 0, 1, 2, 4 }) scale.Toggle(i);
            Assert.IsTrue(game.Facts.Has(Solved(0)));

            var jars = Object.FindAnyObjectByType<ArrangeStation>();
            At(jars);
            Assert.AreEqual(easy, jars.Order[0] == "red", "쉬움은 빨강이 제자리에 있다");
            for (int i = 0; i < 4; i++) if (jars.Order[i] != jars.Answer[i]) { string here = jars.Order[i]; jars.Pick(here); jars.Pick(jars.Answer[i]); }
            Assert.IsTrue(game.Facts.Has(Solved(1)));

            var robot = Object.FindAnyObjectByType<RobotStation>();
            At(robot);
            Assert.AreEqual(easy ? 4 : 0, robot.Rule.Cards.Count, "쉬움은 카드 네 장이 놓여 있다");
            foreach (char c in "FRFLFRF".Substring(robot.Rule.Cards.Count)) robot.Add((RobotCard)c);
            Assert.AreEqual(hard, !Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Any(t => t.name == "Art_Mark"), "어려움은 지나갈 길을 미리 보여 주지 않는다");
            Time.timeScale = 4f;
            robot.Go();
            yield return Until(() => game.Facts.Has(Solved(2)), "로봇 도착", 30f);

            var mirrors = Object.FindAnyObjectByType<MirrorStation>();
            At(mirrors);
            Assert.AreEqual(easy, mirrors.Rule.Turn[0] == mirrors.Answer[0], "쉬움은 첫 숟가락이 맞춰져 있다");
            for (int i = 0; i < 3; i++) for (int k = 0; k < 8 && mirrors.Rule.Turn[i] != mirrors.Answer[i]; k++) mirrors.Turn(i);
            Assert.IsTrue(game.Facts.Has(Solved(3)));

            var mix = Object.FindAnyObjectByType<MixStation>();
            At(mix);
            Assert.AreEqual(easy, Find("EasyPicture").gameObject.activeSelf, "쉬움은 비율 그림을 보여 준다");
            foreach (string item in new[] { "kitchen.star_salt", "kitchen.dew" }) { game.GiveItem(item); Assert.IsTrue(mix.TryUseItem(item)); }
            mix.Add(0);
            Assert.AreEqual(!hard, Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Any(t => t.name == "Art_Drop"), "어려움은 방울 수를 보여 주지 않는다");
            mix.Mix();
            Assert.IsFalse(game.Facts.Has(Solved(4)));
            mix.Clear();
            for (int i = 0; i < 3; i++) for (int d = 0; d < new[] { 2, 4, 6 }[i]; d++) mix.Add(i);
            mix.Mix();
            Assert.IsTrue(game.Facts.Has(Solved(4)));
        }

        [UnityTest, Timeout(120000)] public IEnumerator SaveRestoresEveryZone([Values(0, 1, 2, 3, 4, 5)] int solved)
        {
            (Vector3 at, float yaw) = solved switch
            {
                0 => (new Vector3(14f, Counter, 32f), 200f), 1 => (new Vector3(-12f, Deck, 40f), 30f), 2 => (new Vector3(24f, 0f, -10f), 90f),
                3 => (new Vector3(70f, 0f, -6f), 10f), _ => (new Vector3(-30f, Desk, -8f), 0f),
            };
            yield return Resume("kitchen", at, yaw, Difficulty.Normal, false, After(solved));
            Assert.Less((session.Player.Position - at).magnitude, 0.3f, "자리가 바뀌었다");
            Assert.AreEqual(solved == 3 ? "Veranda" : "Interior", Object.FindAnyObjectByType<ZoneCulling>().CurrentZone);
            var scale = Object.FindAnyObjectByType<BalanceStation>();
            Assert.AreEqual(solved >= 1, scale.Rule.IsSolved);
            Assert.AreEqual(solved >= 1, Mathf.Abs(Find("LeftPan").position.y - Deck) < 0.15f, "저울 접시 높이");
            Assert.AreEqual(solved >= 2, Object.FindAnyObjectByType<ArrangeStation>().Order.SequenceEqual(new[] { "red", "yellow", "green", "white" }));
            Assert.AreEqual(solved >= 4, Find("Flower").Find("OpenHolder").GetChild(0).gameObject.activeInHierarchy, "핀 꽃");
            Assert.AreEqual(solved >= 5, Find("Art_Candy").gameObject.activeInHierarchy, "사탕");
            int[] minutes = { 960, 985, 1010, 1030, 1055, 1075 };
            Assert.AreEqual(minutes[solved], Object.FindAnyObjectByType<StoryClock>().Minutes);
            string[] before = session.Game.Facts.All.OrderBy(f => f).ToArray();
            session.Game.RequestSave();
            yield return null; yield return null;
            yield return Load();
            Click("이어하기");
            CollectionAssert.AreEqual(before, session.Game.Facts.All.OrderBy(f => f).ToArray());
            Assert.Less((session.Player.Position - at).magnitude, 0.3f);
        }

        [UnityTest, Timeout(120000)] public IEnumerator HalfDonePuzzlesAreRemembered()
        {
            yield return Resume("kitchen", new Vector3(14f, Counter, 32f), 0f, Difficulty.Normal, false, After(4));
            void At(FocusStation s) { session.Control.LeaveFocus(); session.Control.Use(s); }
            var mix = Object.FindAnyObjectByType<MixStation>();
            At(mix);
            mix.TryUseItem("kitchen.star_salt"); mix.TryUseItem("kitchen.dew");
            mix.Add(0); mix.Add(2); mix.Add(2);
            session.Game.RequestSave();
            yield return null; yield return null;
            yield return Load();
            Click("이어하기");
            CollectionAssert.AreEqual(new[] { 1, 0, 2 }, Object.FindAnyObjectByType<MixStation>().Rule.Drops);
        }

        /// <summary>모든 탈것의 도착 자리에서 걸을 수 있고, 중간에 내리면 바로 도착한다.</summary>
        [UnityTest, Timeout(120000)] public IEnumerator RidesArriveOnWalkableGround()
        {
            yield return Resume("kitchen", new Vector3(20f, Counter, 37.5f), 0f, Difficulty.Normal, false, After(5));
            Ride[] rides = Object.FindObjectsByType<Ride>(FindObjectsInactive.Include);
            Assert.AreEqual(8, rides.Length);
            foreach (Ride r in rides)
            {
                Assert.IsTrue(NavMesh.SamplePosition(r.Arrival.position, out NavMeshHit hit, 0.5f, NavMesh.AllAreas), r.name);
                session.Control.Use(r);
                yield return new WaitForSeconds(1.2f);
                Assert.IsTrue(r.Riding, r.name);
                session.Control.LeaveFocus();
                yield return null; yield return null;
                Assert.IsFalse(r.Riding, r.name);
                Assert.Less(Vector3.Distance(session.Player.Position, r.Arrival.position), 0.6f, r.name);
            }
        }

        /// <summary>두 맵을 번갈아 해도 저장이 섞이지 않는다.</summary>
        [UnityTest, Timeout(120000)] public IEnumerator TwoMapsKeepSeparateSaves()
        {
            var other = new GameContext();
            other.Facts.Set(FactId.PuzzleSolved("mansion.p1_clock"));
            var store = new SaveStore(dir, "mansion");
            store.Save(SaveData.Capture("mansion", other, new Vector3(1f, 0f, 4f), 90f));
            string before = Snapshot("mansion");
            yield return Resume("kitchen", new Vector3(14f, Counter, 32f), 0f, Difficulty.Normal, false, After(1));
            Assert.IsFalse(session.Game.Facts.All.Any(f => f.Contains("mansion")));
            session.Game.GiveItem("kitchen.note1");
            session.Game.RequestSave();
            yield return null; yield return null;
            Assert.AreEqual(before, Snapshot("mansion"), "맵 1의 저장이 바뀌었다");
        }

        string Snapshot(string map) => string.Join("\n", System.IO.Directory.GetFiles(dir, "*", System.IO.SearchOption.AllDirectories).Where(p => System.IO.Path.GetFileName(p).StartsWith(map)).OrderBy(p => p).Select(System.IO.File.ReadAllText));

        [UnityTest, Timeout(120000)] public IEnumerator GentleModeWorksHereToo()
        {
            yield return Resume("kitchen", new Vector3(20f, Counter, 37.5f), -80f, Difficulty.Easy, true);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(session.Game.Gentle);
            Assert.AreEqual(1f, Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Exclude).First(v => v.name == "Gentle").weight);
        }
    }
}
