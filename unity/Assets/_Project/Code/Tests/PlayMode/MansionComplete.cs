using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EscapeRoom.Content;
using EscapeRoom.Core;
using EscapeRoom.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EscapeRoom.Tests
{
    /// <summary>맵 1 전체를 화면을 눌러 진행하고, 두 결말과 난이도, 저장, 순한 모드를 확인한다.</summary>
    [Category("Stage3")]
    public class MansionComplete : PlayTest
    {
        protected override string Scene => "Assets/_Project/Maps/Mansion/Mansion.unity";

        static readonly string[] Order = { "mansion.p1_clock", "mansion.p2_books", "mansion.workshop_door", "mansion.p3_gears", "mansion.p4_chimes", "mansion.p5_moon", "mansion.p6_minute" };
        static readonly string[] Song = { "sol", "mi", "do", "re", "sol" };
        static string Solved(string id) => FactId.PuzzleSolved(id);

        /// <summary>앞의 퍼즐 n개를 풀고 그때까지 얻은 물건도 가진 상태.</summary>
        static string[] After(int solved, params string[] more)
        {
            var facts = new List<string>(Order.Take(solved).Select(Solved)) { FactId.StoryDone("mansion.intro") };
            void Item(string id, bool used) { facts.Add(FactId.ItemOwned(id)); if (used) facts.Add(FactId.ItemUsed(id)); }
            if (solved >= 1) Item("mansion.minute_hand", true);
            if (solved >= 2) { Item("mansion.workshop_key", solved >= 3); Item("mansion.crank", solved >= 7); }
            if (solved >= 6) Item("mansion.lens", true);
            return facts.Concat(more).ToArray();
        }

        void Take(string name) => TapFocused(Find(name).Find("Visual").GetComponent<Collider>().bounds.center);

        IEnumerator Collect(int number)
        {
            Collider c = Find("Drawing" + number).Find("Visual").GetComponent<Collider>();
            yield return LookAndTap(c.bounds.center);
            yield return Until(() => session.Game.Facts.Has(FactId.ItemOwned("mansion.drawing" + number)), "그림 조각 " + number);
        }

        [UnityTest, Timeout(400000)] public IEnumerator PlaysWholeMapToTrueEnding()
        {
            yield return Load();
            Click("새로 시작");
            Time.timeScale = 2f;
            GameContext game = session.Game;
            yield return new WaitForSeconds(0.5f);

            // 현관홀
            yield return LookAndTap(Find("Entrance").position);
            yield return Until(() => session.Hud.CurrentMessage != null && session.Hud.CurrentMessage.Contains("굳게 잠겼다"), "잠긴 현관문");
            Assert.IsFalse(session.Hud.EndingShown);
            yield return Collect(1);
            yield return LookAndTap(Find("UmbrellaStand").Find("MinuteHand").position);
            yield return Until(() => game.Owns("mansion.minute_hand"), "분침");
            yield return Open<ClockStation>(Find("GrandfatherClock").Find("Face").position);
            Click("Item mansion.minute_hand");
            yield return null;
            for (int i = 0; i < 9; i++) Click("Action +5분");
            for (int i = 0; i < 3; i++) Click("Action +1시간");
            Assert.IsTrue(game.Facts.Has(Solved(Order[0])));
            Click("Back");

            // 서재
            yield return new WaitForSeconds(1.5f);
            yield return Walk(2f, 11f);
            yield return Collect(2);
            yield return Open<SequenceStation>(Find("Book_snow").position);
            foreach (string id in new[] { "snow", "cherry", "maple", "sunflower" }) { TapFocused(Find("Book_" + id).position); yield return null; }
            yield return new WaitForSeconds(1.5f);
            Take("WorkshopKey"); Take("Crank");
            Assert.IsTrue(game.Owns("mansion.workshop_key") && game.Owns("mansion.crank"));
            Click("Back");

            // 공방 문은 열쇠를 가지고 누르면 열린다.
            Assert.IsFalse(session.Player.WalkTo(new Vector3(-2.9f, 0f, 18f)), "열쇠를 쓰기 전에 공방에 갈 수 있다");
            yield return Walk(-1.8f, 14.6f);
            yield return LookAndTap(new Vector3(-2.9f, 1.2f, 16.05f));
            yield return Until(() => game.Facts.Has(Solved(Order[2])), "공방 문");
            yield return new WaitForSeconds(1.5f);
            yield return Walk(-2.9f, 17.6f);
            yield return Walk(1.4f, 18.6f);
            yield return Open<ClueStation>(Find("Blueprint").position);
            yield return Shot("20_blueprint");
            Click("Back");
            yield return Open<GearStation>(Find("GearBoard").position + Vector3.up * 0.3f);
            var gears = (GearStation)session.Control.Focus;
            Assert.IsFalse(Find("Note0").gameObject.activeInHierarchy);
            TapFocused(Find("Gear36").position); yield return null;
            Assert.IsEmpty(gears.Placed, "큰 톱니는 첫 축에 들어가지 않는다");
            yield return new WaitForSeconds(0.9f);
            TapFocused(Find("Gear18").position); yield return new WaitForSeconds(0.9f);
            TapFocused(Find("Gear24").position); yield return new WaitForSeconds(0.9f);
            CollectionAssert.AreEqual(new[] { 18, 24 }, gears.Placed);
            Assert.IsFalse(game.Facts.Has(Solved(Order[3])), "맞물리지 않는 톱니로 풀렸다");
            TapFocused(Find("Gear24").position); yield return new WaitForSeconds(0.9f);
            TapFocused(Find("Gear36").position);
            Assert.IsTrue(game.Facts.Has(Solved(Order[3])));
            yield return new WaitForSeconds(1.7f);
            yield return Shot("21_gears");
            yield return Until(() => game.Facts.Has(FactId.ClueFound("mansion.song")), "새의 노래", 15f);
            Click("Back");
            yield return Walk(-1.6f, 19.6f);
            yield return Collect(3);

            // 안뜰
            yield return Walk(2f, 21.4f);
            yield return Walk(2f, 24f);
            yield return Shot("22_yard");
            yield return Walk(-4f, 28.6f);
            yield return Collect(4);
            yield return Walk(3.4f, 30.6f);
            yield return Open<ChimeStation>(Find("Chime_do").GetComponent<Collider>().bounds.center);
            yield return Shot("23_chimes");
            foreach (string n in Song) { TapFocused(Find("Chime_" + n).GetComponent<Collider>().bounds.center); yield return new WaitForSeconds(0.3f); }
            Assert.IsTrue(game.Facts.Has(Solved(Order[4])));
            Click("Back");
            yield return new WaitForSeconds(3f);
            yield return Walk(0f, 26.4f);
            yield return Shot("24_fountain");
            yield return LookAndTap(Find("Lens").position);
            yield return Until(() => game.Owns("mansion.lens"), "달 렌즈");

            // 시계탑
            yield return Walk(-2f, 33.6f);
            yield return Walk(-1.8f, 36.4f);
            yield return Open<CodeStation>(Find("Wheel0").position);
            Assert.IsEmpty(session.Control.Focus.Actions, "렌즈를 놓기 전에는 숫자를 돌릴 수 없다");
            Click("Back");
            yield return Walk(-1.4f, 37.8f);
            yield return Open<ItemSlot>(Find("LensStand").position);
            Click("Item mansion.lens");
            Assert.IsTrue(game.Facts.Has(FactId.ItemUsed("mansion.lens")));
            yield return Shot("25_lens");
            Click("Back");
            yield return Walk(0.2f, 37.2f);
            session.Player.Look(new Vector2(Mathf.DeltaAngle(session.Player.Yaw, 0f), 0f));
            yield return new WaitForSeconds(0.3f);
            yield return Shot("26_moonmarks");
            yield return Collect(5);
            yield return Open<CodeStation>(Find("Wheel1").position);
            int[] answer = { 1, 4, 9, 7 };
            for (int i = 0; i < 4; i++) for (int k = 0; k < answer[i]; k++) { TapFocused(Find("Wheel" + i).position); yield return null; }
            yield return new WaitForSeconds(1.6f);
            yield return Shot("27_code");
            Assert.IsFalse(game.Facts.Has(Solved(Order[5])), "확인하기 전에는 풀리지 않는다");
            Click("Action 열기");
            Assert.IsTrue(game.Facts.Has(Solved(Order[5])));
            Click("Back");
            yield return new WaitForSeconds(2.2f);
            yield return Open<ClueStation>(Find("Letter").position);
            yield return Shot("28_letter");
            Assert.IsTrue(game.Facts.Has(FactId.ClueFound("mansion.letter")));
            Click("Back");
            yield return Open<CrankStation>(new Vector3(1.55f, 1.2f, 40.9f));
            var crank = (CrankStation)session.Control.Focus;
            Click("Item mansion.crank");
            yield return null;
            Transform handle = Find("CrankHandle"); Camera cam = session.Player.View;
            Vector2 At(float a) => cam.WorldToScreenPoint(handle.parent.TransformPoint(new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad), 0f) * 0.25f));
            for (int a = 0; a < 360; a += 10) crank.Drag(cam, At(a), At(a + 10));
            Assert.That(crank.Progress, Is.InRange(0.45f, 0.55f), "한 바퀴 돌린 만큼만 움직여야 한다");
            yield return Shot("29_crank");
            for (int i = 0; i < 4; i++) { Click("Action 돌리기"); yield return new WaitForSeconds(1f); if (crank.Actions.Count == 0) break; }
            yield return Until(() => game.Facts.Has(Solved(Order[6])), "마지막 1분");
            Click("Back");
            var mood = Object.FindAnyObjectByType<MoodDirector>();
            Assert.Greater(mood.LampCount, 3);
            yield return Until(() => mood.Lit == mood.LampCount, "등불이 모두 켜짐", 20f);
            yield return Shot("30_awake");

            // 온 길을 되돌아 나간다.
            yield return Walk(-2f, 36.2f);
            yield return Walk(-2f, 33.6f);
            yield return Walk(2f, 24f);
            yield return Walk(2f, 21.2f);
            yield return Walk(-2.9f, 17.4f);
            yield return Walk(-2.7f, 15f);
            yield return Walk(2f, 10.4f);
            yield return Walk(1.6f, 7.6f);
            yield return Open<CollectionFrame>(Find("DrawingFrame").position);
            StringAssert.Contains("완성", session.Hud.CurrentMessage);
            yield return Shot("31_frame");
            Click("Back");
            yield return LookAndTap(new Vector3(0f, 1.2f, 0f));
            yield return Until(() => session.Hud.EndingShown, "결말", 90f);
            yield return Shot("32_true_ending");
            Assert.IsTrue(game.Facts.Has(FactId.EndingSeen("mansion.true")));
            Assert.IsFalse(game.Facts.Has(FactId.EndingSeen("mansion.basic")));

            // 클리어한 뒤에는 구역을 골라 갈 수 있다.
            Click("구역 고르기");
            yield return null;
            Click("안뜰");
            yield return new WaitForSeconds(0.3f);
            Assert.That(session.Player.Position.z, Is.InRange(22.7f, 35f));
        }

        [UnityTest, Timeout(120000)] public IEnumerator EndsWithoutDrawingsToo()
        {
            yield return Resume("mansion", new Vector3(0f, 0f, 2.4f), 180f, Difficulty.Normal, false, After(7));
            Time.timeScale = 4f; // 앞 퍼즐들의 대사가 모두 이어서 나온다.
            Click("Menu");
            yield return null;
            Assert.IsFalse(Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).Any(b => b.name == "구역 고르기"), "클리어하기 전에는 구역을 고를 수 없다");
            Click("계속하기");
            yield return LookAndTap(new Vector3(0f, 1.2f, 0f));
            yield return Until(() => session.Game.Facts.Has(FactId.EndingSeen("mansion.basic")), "기본 결말");
            yield return Until(() => session.Hud.EndingShown, "결말 화면", 240f);
            yield return Shot("33_basic_ending");
            // 다시 들어와 그림을 모으면 다른 결말을 볼 수 있다.
            Click("더 둘러보기");
            for (int i = 1; i <= 5; i++) session.Game.GiveItem("mansion.drawing" + i);
            yield return new WaitForSeconds(0.5f);
            yield return LookAndTap(new Vector3(0f, 1.2f, 0f));
            yield return Until(() => session.Game.Facts.Has(FactId.EndingSeen("mansion.true")), "진엔딩");
        }

        [UnityTest, Timeout(120000)] public IEnumerator EveryDifficultyIsSolvable([Values] Difficulty difficulty)
        {
            yield return Resume("mansion", new Vector3(0f, 0f, 2f), 0f, difficulty, false);
            GameContext game = session.Game;
            bool easy = difficulty == Difficulty.Easy;
            void At(FocusStation s) { session.Control.LeaveFocus(); session.Control.Use(s); }

            var clock = Object.FindAnyObjectByType<ClockStation>();
            game.GiveItem("mansion.minute_hand");
            At(clock);
            clock.TryUseItem("mansion.minute_hand");
            for (int i = 0; i < (easy ? 7 : 9); i++) clock.Actions[2].Run(); // 쉬움은 10분 차이까지 봐준다.
            for (int i = 0; i < 3 && clock.Actions.Count > 0; i++) clock.Actions[3].Run();
            Assert.IsTrue(game.Facts.Has(Solved(Order[0])), $"시계 {clock.Minutes}");

            var books = Object.FindAnyObjectByType<SequenceStation>();
            At(books);
            Assert.AreEqual(easy ? 1 : 0, books.Chosen.Count, "쉬움은 첫 책이 나와 있다");
            foreach (string id in books.Answer.ToArray()) books.Choose(id);
            Assert.IsTrue(game.Facts.Has(Solved(Order[1])));
            game.Facts.Set(Solved(Order[2]));

            var gears = Object.FindAnyObjectByType<GearStation>();
            At(gears);
            Assert.AreEqual(easy ? 1 : 0, gears.Placed.Count, "쉬움은 가운데 톱니가 끼워져 있다");
            if (!easy) gears.Toggle(18);
            gears.Toggle(36);
            Assert.IsTrue(game.Facts.Has(Solved(Order[3])));

            var chimes = Object.FindAnyObjectByType<ChimeStation>();
            At(chimes);
            Assert.AreEqual(easy ? 1 : 0, chimes.Chimes.Count(c => c.glow.activeSelf), "쉬움은 다음 풍경이 빛난다");
            foreach (string n in chimes.Song.ToArray()) chimes.Ring(n);
            Assert.IsTrue(game.Facts.Has(Solved(Order[4])));

            game.GiveItem("mansion.lens"); game.UseItem("mansion.lens");
            var code = Object.FindAnyObjectByType<CodeStation>();
            At(code);
            Assert.AreEqual(easy ? 1 : 0, code.Value[0], "쉬움은 첫 숫자가 맞춰져 있다");
            for (int i = 0; i < 4; i++) while (code.Value[i] != code.Answer[i]) code.Turn(i);
            code.Confirm();
            Assert.IsTrue(game.Facts.Has(Solved(Order[5])));

            // 힌트는 어려움에서 정답을 말하지 않는다.
            session.Control.LeaveFocus();
            var last = session.Map.puzzles.First(p => p.id == Order[6]).hints;
            for (int i = 0; i < 3; i++) Click("Hint");
            StringAssert.Contains(difficulty == Difficulty.Hard ? last[1] : last[2], session.Hud.CurrentMessage);
        }

        [UnityTest, Timeout(120000)] public IEnumerator SaveRestoresEveryZone([Values(1, 3, 4, 5, 7)] int solved)
        {
            (Vector3 at, float yaw, string zone) = solved switch
            {
                1 => (new Vector3(1f, 0f, 12.5f), 30f, "Study"), 3 => (new Vector3(0f, 0f, 19f), 60f, "Workshop"), 4 => (new Vector3(3f, 0f, 26f), 10f, "Courtyard"),
                5 => (new Vector3(0f, 0f, 38f), 0f, "Tower"), _ => (new Vector3(0f, 0f, 4f), 180f, "Hall"),
            };
            yield return Resume("mansion", at, yaw, Difficulty.Normal, false, After(solved));
            Assert.Less((session.Player.Position - at).magnitude, 0.3f, "자리가 바뀌었다");
            Assert.AreEqual(zone, Object.FindAnyObjectByType<ZoneCulling>().CurrentZone);
            string[] doors = { "StudyDoor", null, "WorkshopDoor", "YardDoor", "TowerDoor", null, "EntranceLeft" };
            for (int i = 0; i < doors.Length; i++)
                if (doors[i] != null) Assert.AreEqual(i < solved, Find(doors[i]).GetComponent<FactMover>().IsOpen, doors[i]);
            var clock = Object.FindAnyObjectByType<ClockStation>();
            Assert.AreEqual(220, clock.Minutes);
            // 저장했다가 다시 불러와도 같은 상태여야 한다.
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
            yield return Resume("mansion", new Vector3(0f, 0f, 19f), 60f, Difficulty.Normal, false, After(5, FactId.ItemOwned("mansion.lens"), FactId.ItemUsed("mansion.lens")));
            var code = Object.FindAnyObjectByType<CodeStation>();
            code.Turn(1); code.Turn(1); code.Turn(3);
            yield return null; yield return null;
            yield return Load();
            Click("이어하기");
            CollectionAssert.AreEqual(new[] { 0, 2, 0, 1 }, Object.FindAnyObjectByType<CodeStation>().Value);
        }

        /// <summary>소리를 듣지 못해도 새의 문양과 풍경의 문양만으로 풀 수 있어야 한다.</summary>
        [UnityTest, Timeout(120000)] public IEnumerator SongIsShownWithoutSound()
        {
            yield return Resume("mansion", new Vector3(3.6f, 0f, 31f), 0f, Difficulty.Normal, false, After(4));
            var bird = Find("YardBird").GetComponent<SongBird>();
            bird.Interact();
            var seen = new List<string>();
            string last = null;
            float end = Time.time + 10f;
            while (Time.time < end && (bird.Singing || seen.Count == 0))
            {
                yield return null;
                if (bird.Showing != last && bird.Showing != null)
                {
                    seen.Add(bird.Showing);
                    Assert.AreEqual(1, bird.GetComponentsInChildren<Transform>().Count(t => t.parent == bird.transform && t.name.StartsWith("Note")), "문양은 한 번에 하나만 보인다");
                }
                last = bird.Showing;
            }
            CollectionAssert.AreEqual(Song, seen);
        }

        [UnityTest, Timeout(120000)] public IEnumerator GentleModeIsBrighterAndHasCompanion()
        {
            yield return Resume("mansion", new Vector3(0f, 0f, 2f), 0f, Difficulty.Normal, false, After(1));
            Renderer Friend() => Find("Companion").GetComponentInChildren<Renderer>();
            Assert.IsNull(Friend());
            Click("Menu");
            yield return null;
            Click("순한");
            yield return null;
            Click("계속하기");
            Assert.IsNotNull(Friend(), "안내 새가 나타나지 않는다");
            Assert.AreEqual(1f, Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Exclude).First(v => v.name == "Gentle").weight);
            yield return Shot("34_gentle");
            yield return null; yield return null;
            yield return Load();
            Click("이어하기");
            Assert.IsTrue(session.Game.Gentle, "순한 모드가 저장되지 않았다");
        }

        /// <summary>닫힌 문 너머는 그리지 않고, 지금 있는 방은 늘 그린다.</summary>
        [UnityTest, Timeout(120000)] public IEnumerator OnlyVisibleZonesAreDrawn()
        {
            yield return Resume("mansion", new Vector3(0f, 0f, 2f), 0f, Difficulty.Normal, false, After(0));
            var zones = Object.FindAnyObjectByType<ZoneCulling>();
            zones.Refresh();
            CollectionAssert.AreEqual(new[] { true, false, false, false, false, false }, Enumerable.Range(0, 6).Select(zones.IsVisible));
            foreach (string f in After(7)) session.Game.Facts.Set(f);
            foreach (ZoneEntry z in session.Map.zones)
            {
                session.Player.Place(z.entry, z.yaw);
                yield return null; yield return null;
                Assert.AreEqual(z.id, zones.CurrentZone.ToLowerInvariant());
                Assert.IsTrue(zones.IsVisible(session.Map.zones.IndexOf(z)));
            }
        }

        [UnityTest, Timeout(120000)] public IEnumerator SoundsFollowTheStory()
        {
            yield return Resume("mansion", new Vector3(0f, 0f, 19f), 60f, Difficulty.Normal, false, After(3));
            yield return new WaitForSeconds(1f);
            float rain = session.Sound.RainVolume;
            Assert.Greater(rain, 0f);
            Assert.AreEqual(0f, session.Sound.PulseVolume, "초침 소리는 마지막까지 없어야 한다");
            Object.FindAnyObjectByType<GearStation>().Toggle(36);
            Assert.AreEqual("gear.clash", session.Sound.LastCue);
            session.Game.Facts.Set(Solved(Order[3]));
            session.Game.Facts.Set(Solved(Order[6]));
            yield return new WaitForSeconds(6f);
            Assert.AreEqual(0f, session.Sound.RainVolume, "비가 그치지 않는다");
            Assert.Greater(session.Sound.PulseVolume, 0f, "초침이 다시 가지 않는다");
        }
    }
}
