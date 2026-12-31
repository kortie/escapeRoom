using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EscapeRoom.Core;
using EscapeRoom.Gameplay;
using EscapeRoom.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EscapeRoom.Tests
{
    /// <summary>맵 3 전체를 화면을 눌러 진행하고, 두 결말과 난이도, 저장, 몽실이의 자리를 확인한다.</summary>
    [Category("Stage6")]
    public class NewYearComplete : PlayTest
    {
        protected override string Scene => "Assets/_Project/Maps/NewYear/NewYear.unity";

        static readonly string[] Order = { "newyear.p1_dolls", "newyear.p2_soup", "newyear.p3_bells", "newyear.p4_gate", "newyear.p5_fireworks" };
        static readonly string[] Song = { "G", "C", "C", "C", "E", "D" };
        static readonly int[] Gate = { 5, 3, 7 };
        static string Solved(int i) => FactId.PuzzleSolved(Order[i]);

        static string[] After(int solved)
        {
            var facts = new List<string>(Order.Take(solved).Select(FactId.PuzzleSolved)) { FactId.StoryDone("newyear.intro") };
            if (solved >= 2) foreach (string item in new[] { "newyear.ricecake", "newyear.dumpling" }) { facts.Add(FactId.ItemOwned(item)); facts.Add(FactId.ItemUsed(item)); }
            return facts.ToArray();
        }

        static Vector3 Center(string name) => Find(name).GetComponentInChildren<Collider>().bounds.center;

        IEnumerator Collect(string name, string item)
        {
            Vector3 at = Center(name);
            yield return LookAndTap(at);
            Vector3 eye = session.Player.Head.position;
            string hit = Physics.Raycast(eye, at - eye, out RaycastHit h, 20f, ~0, QueryTriggerInteraction.Collide) ? h.collider.transform.parent?.name + "/" + h.collider.name : "없음";
            yield return Until(() => session.Game.Facts.Has(FactId.ItemOwned(item)), $"{item} (눈앞에 있는 것: {hit}, 확대: {session.Control.Focus}, 화면: {session.Player.View.WorldToViewportPoint(at)})");
        }

        IEnumerator Says(string name, string word)
        {
            yield return LookAndTap(Center(name));
            yield return Until(() => session.Hud.CurrentMessage != null && session.Hud.CurrentMessage.Contains(word), name + ": " + word);
        }

        [UnityTest, Timeout(400000)] public IEnumerator PlaysWholeMapToTrueEnding()
        {
            yield return Load();
            Click("새로 시작");
            Time.timeScale = 2f;
            GameContext game = session.Game;
            yield return new WaitForSeconds(0.5f);
            yield return Shot("60_room");

            // 안방
            yield return Walk(-1.4f, 1.4f);
            yield return Collect("LuckyPouch1", "newyear.pouch1");
            yield return Says("SleepingSheep", "오 분만");
            yield return Walk(1f, 5.6f);
            yield return Says("YardDoorL", "마당");
            yield return Walk(-1.6f, 5.2f);
            yield return Open<ClueStation>(Center("Clue_zodiac"));
            Assert.IsTrue(game.Facts.Has(FactId.ClueFound("newyear.zodiac")));
            Click("Back");
            yield return Open<ArrangeStation>(Center("Doll_horse"));
            foreach (string id in new[] { "monkey", "horse" }) { TapFocused(Center("Doll_" + id)); yield return new WaitForSeconds(0.9f); }
            Assert.IsFalse(game.Facts.Has(Solved(0)));
            yield return Shot("61_dolls");
            foreach (string id in new[] { "rooster", "sheep" }) { TapFocused(Center("Doll_" + id)); yield return new WaitForSeconds(0.9f); }
            Assert.IsTrue(game.Facts.Has(Solved(0)));
            Click("Back");
            yield return new WaitForSeconds(1.5f);

            // 부엌
            yield return Walk(6.4f, 5.3f);
            yield return Shot("62_kitchen");
            yield return Collect("RiceCake", "newyear.ricecake");
            yield return Walk(6.6f, 1.7f);
            yield return Collect("Dumpling", "newyear.dumpling");
            yield return Collect("LuckyPouch2", "newyear.pouch2");
            yield return Walk(7.5f, 4.1f);
            yield return Open<ClueStation>(Center("Clue_recipe"));
            Click("Back");
            yield return Open<MixStation>(Center("Bowl1"));
            Assert.IsEmpty(session.Control.Focus.Actions, "재료를 담기 전에는 섞을 수 없다");
            Click("Item newyear.dumpling"); yield return null;
            Click("Item newyear.ricecake"); yield return null;
            for (int i = 0; i < 11; i++) TapFocused(Center("Bowl2"));
            Click("Action 섞기!");
            Assert.IsFalse(game.Facts.Has(Solved(1)));
            yield return null;
            foreach ((int bowl, int count) in new[] { (0, 2), (1, 3), (2, 6) }) for (int i = 0; i < count; i++) { TapFocused(Center("Bowl" + bowl)); yield return null; }
            yield return new WaitForSeconds(1.2f);
            yield return Shot("63_soup");
            Click("Action 섞기!");
            Assert.IsTrue(game.Facts.Has(Solved(1)));
            Click("Back");
            yield return new WaitForSeconds(2f);
            Assert.IsFalse(Find("SleepingSheep").gameObject.activeInHierarchy, "몽실이가 아직 자고 있다");
            Assert.IsTrue(Find("SheepYard").gameObject.activeInHierarchy, "몽실이가 마당에 없다");

            // 마당
            yield return Walk(1.2f, 9f);
            yield return Shot("64_yard");
            yield return Says("SheepYard", "까치");
            yield return Walk(4.4f, 18.3f);
            yield return Says("Plate", "얼어");
            Click("Back");
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(Find("Clue_gate_note").gameObject.activeInHierarchy);
            yield return Walk(9.9f, 14.6f);
            yield return Collect("LuckyPouch4", "newyear.pouch4");
            yield return Walk(-5.4f, 13.4f);
            yield return Collect("LuckyPouch3", "newyear.pouch3");
            yield return Walk(-4.4f, 14.3f);
            yield return LookAndTap(Center("Magpie"));
            var bird = Object.FindAnyObjectByType<SongBird>();
            yield return Until(() => bird.Singing, "까치 노래 시작");
            yield return Until(() => !bird.Singing, "까치 노래 끝", 30f);
            Assert.IsTrue(game.Facts.Has(FactId.ClueFound("newyear.song")));
            yield return Open<ChimeStation>(Center("Bell_C"));
            TapFocused(Center("Bell_E")); yield return new WaitForSeconds(3f);
            yield return Shot("65_bells");
            foreach (string n in Song) { TapFocused(Center("Bell_" + n)); yield return new WaitForSeconds(0.4f); }
            Assert.IsTrue(game.Facts.Has(Solved(2)));
            Click("Back");
            yield return Walk(-0.4f, 18.4f);
            yield return Open<ClueStation>(Center("Clue_gate_note"));
            Click("Back");
            yield return Walk(4.4f, 18.3f);
            yield return Open<CodeStation>(Center("Plate"));
            for (int i = 0; i < 3; i++) for (int k = 0; k < Gate[i]; k++) { TapFocused(Find("Wheel" + i).position); yield return null; }
            yield return new WaitForSeconds(0.8f);
            yield return Shot("66_lock");
            CollectionAssert.AreEqual(Gate, ((CodeStation)session.Control.Focus).Value);
            TapFocused(Center("GateLever"));
            yield return Until(() => game.Facts.Has(Solved(3)), "대문 열기");
            Click("Back");
            yield return new WaitForSeconds(2.5f);

            // 언덕
            yield return Walk(2.2f, 22f);
            yield return Shot("67_hill");
            Assert.IsTrue(Find("SheepHill").gameObject.activeInHierarchy, "몽실이가 언덕에 없다");
            Assert.IsFalse(Find("SheepYard").gameObject.activeInHierarchy, "몽실이가 둘이다");
            yield return Walk(6.5f, 24.9f);
            yield return Says("Bronze", "불꽃놀이가 끝난 뒤");
            yield return Walk(-3.6f, 26f);
            yield return Open<ClueStation>(Center("Clue_fire_note"));
            Click("Back");
            yield return Open<SequenceStation>(Center("Mortar_flower"));
            var fire = (SequenceStation)session.Control.Focus;
            foreach (string id in new[] { "sun", "heart", "flower", "butterfly" }) { TapFocused(Center("Mortar_" + id)); yield return new WaitForSeconds(0.5f); }
            yield return new WaitForSeconds(2f);
            Assert.IsFalse(game.Facts.Has(Solved(4)), "틀린 순서로 풀렸다");
            Assert.AreEqual(0, fire.Chosen.Count);
            foreach (string id in fire.Answer) { TapFocused(Center("Mortar_" + id)); yield return new WaitForSeconds(0.5f); }
            Assert.IsTrue(game.Facts.Has(Solved(4)));
            yield return new WaitForSeconds(2.5f);
            yield return Shot("68_fireworks");
            Click("Back");
            yield return Walk(9.6f, 32.3f);
            yield return Collect("LuckyPouch5", "newyear.pouch5");
            yield return Walk(2f, 23f);
            session.Player.Look(new Vector2(Mathf.DeltaAngle(session.Player.Yaw, 5f), Mathf.DeltaAngle(0f, session.Player.Head.localEulerAngles.x) + 14f));
            yield return new WaitForSeconds(1.5f);
            yield return Shot("68b_sky");
            yield return Walk(6.5f, 24.9f);
            yield return LookAndTap(Center("Bronze"));
            yield return Until(() => session.Hud.EndingShown, "결말", 120f);
            yield return Shot("69_true_ending");
            Assert.IsTrue(game.Facts.Has(FactId.EndingSeen("newyear.true")));
            Click("구역 고르기");
            yield return null;
            Click("부엌");
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(5.6f, session.Player.Position.x, 0.4f);
        }

        [UnityTest, Timeout(120000)] public IEnumerator EndsWithoutPouchesToo()
        {
            yield return Resume("newyear", new Vector3(6.5f, 0f, 24.9f), 0f, Difficulty.Normal, false, After(5));
            Time.timeScale = 4f;
            yield return LookAndTap(Center("Bronze"));
            yield return Until(() => session.Game.Facts.Has(FactId.EndingSeen("newyear.basic")), "기본 결말");
            yield return Until(() => session.Hud.EndingShown, "결말 화면", 240f);
            Click("더 둘러보기");
            for (int i = 1; i <= 5; i++) session.Game.GiveItem("newyear.pouch" + i);
            yield return new WaitForSeconds(0.5f);
            yield return LookAndTap(Center("Bronze"));
            yield return Until(() => session.Game.Facts.Has(FactId.EndingSeen("newyear.true")), "진엔딩");
        }

        [UnityTest, Timeout(120000)] public IEnumerator EveryDifficultyIsSolvable([Values] Difficulty difficulty)
        {
            yield return Resume("newyear", new Vector3(1.6f, 0f, 1f), 0f, difficulty, false);
            GameContext game = session.Game;
            bool easy = difficulty == Difficulty.Easy, hard = difficulty == Difficulty.Hard;
            void At(FocusStation s) { session.Control.LeaveFocus(); session.Control.Use(s); }

            var dolls = Object.FindAnyObjectByType<ArrangeStation>();
            At(dolls);
            Assert.AreEqual(easy, dolls.Order[0] == "horse", "쉬움은 말이 제자리에 있다");
            for (int i = 0; i < 4; i++) if (dolls.Order[i] != dolls.Answer[i]) { string here = dolls.Order[i]; dolls.Pick(here); dolls.Pick(dolls.Answer[i]); }
            Assert.IsTrue(game.Facts.Has(Solved(0)));

            var mix = Object.FindAnyObjectByType<MixStation>();
            At(mix);
            Assert.AreEqual(easy, Find("EasyPicture").gameObject.activeSelf, "쉬움은 개수 그림을 보여 준다");
            foreach (string item in new[] { "newyear.ricecake", "newyear.dumpling" }) { game.GiveItem(item); Assert.IsTrue(mix.TryUseItem(item)); }
            mix.Add(0);
            Assert.AreEqual(!hard, Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Any(t => t.name == "Art_Egg"), "어려움은 넣은 개수를 보여 주지 않는다");
            mix.Mix();
            Assert.IsFalse(game.Facts.Has(Solved(1)));
            mix.Clear();
            for (int i = 0; i < 3; i++) for (int d = 0; d < new[] { 2, 3, 6 }[i]; d++) mix.Add(i);
            mix.Mix();
            Assert.IsTrue(game.Facts.Has(Solved(1)));

            var bells = Object.FindAnyObjectByType<ChimeStation>();
            At(bells);
            Assert.AreEqual(easy ? 1 : 0, bells.Chimes.Count(c => c.glow.activeSelf), "쉬움은 다음 종이 빛난다");
            foreach (string n in Song) { bells.Ring(n); yield return new WaitForSeconds(0.2f); }
            Assert.IsTrue(game.Facts.Has(Solved(2)));

            var code = Object.FindAnyObjectByType<CodeStation>();
            At(code);
            Assert.AreEqual(easy ? 5 : 0, code.Value[0], "쉬움은 등불 수가 맞춰져 있다");
            for (int i = 0; i < 3; i++) for (int k = 0; k < 10 && code.Value[i] != code.Answer[i]; k++) code.Turn(i);
            code.Confirm();
            yield return Until(() => game.Facts.Has(Solved(3)), "대문");

            var fire = Object.FindAnyObjectByType<SequenceStation>();
            At(fire);
            Assert.AreEqual(easy ? 1 : 0, fire.Chosen.Count, "쉬움은 첫 폭죽이 골라져 있다");
            foreach (string id in fire.Answer.Skip(fire.Chosen.Count).ToArray()) fire.Choose(id);
            Assert.IsTrue(game.Facts.Has(Solved(4)));
        }

        [UnityTest, Timeout(120000)] public IEnumerator SaveRestoresEveryZone([Values(0, 1, 2, 3, 4, 5)] int solved)
        {
            (Vector3 at, float yaw, string zone) = solved switch
            {
                0 => (new Vector3(1f, 0f, 2f), 200f, "Room"), 1 => (new Vector3(6f, 0f, 4f), 90f, "Kitchen"), 2 => (new Vector3(2f, 0f, 12f), 0f, "Yard"),
                3 => (new Vector3(-2f, 0f, 14f), 90f, "Yard"), 4 => (new Vector3(1f, 0f, 24f), 10f, "Hill"), _ => (new Vector3(3f, 0f, 30f), 180f, "Hill"),
            };
            yield return Resume("newyear", at, yaw, Difficulty.Normal, false, After(solved));
            Assert.Less((session.Player.Position - at).magnitude, 0.3f, "자리가 바뀌었다");
            Assert.AreEqual(zone, Object.FindAnyObjectByType<ZoneCulling>().CurrentZone);
            bool Here(string name) => Find(name).gameObject.activeInHierarchy;
            CollectionAssert.AreEqual(new[] { solved < 2, solved is 2 or 3, solved >= 4 }, new[] { Here("SleepingSheep"), Here("SheepYard"), Here("SheepHill") }, "몽실이는 늘 한 마리다");
            Assert.AreEqual(solved >= 1, Find("KitchenDoorL").GetComponent<FactMover>().IsOpen);
            Assert.AreEqual(solved >= 2, Find("YardDoorL").GetComponent<FactMover>().IsOpen);
            Assert.AreEqual(solved >= 4, Find("GateL").GetComponentInChildren<FactMover>().IsOpen);
            Assert.AreEqual(solved >= 3, Here("Clue_gate_note"));
            Assert.AreEqual(solved >= 5, Here("Shells"), "불꽃");
            int[] minutes = { 1380, 1395, 1410, 1420, 1430, 1439 };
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
            yield return Resume("newyear", new Vector3(6f, 0f, 4f), 90f, Difficulty.Normal, false, After(1));
            void At(FocusStation s) { session.Control.LeaveFocus(); session.Control.Use(s); }
            var mix = Object.FindAnyObjectByType<MixStation>();
            At(mix);
            foreach (string item in new[] { "newyear.ricecake", "newyear.dumpling" }) { session.Game.GiveItem(item); mix.TryUseItem(item); }
            mix.Add(0); mix.Add(2); mix.Add(2);
            session.Game.RequestSave();
            yield return null; yield return null;
            yield return Load();
            Click("이어하기");
            CollectionAssert.AreEqual(new[] { 1, 0, 2 }, Object.FindAnyObjectByType<MixStation>().Rule.Drops);
        }

        [UnityTest, Timeout(120000)] public IEnumerator GentleModeWorksHereToo()
        {
            yield return Resume("newyear", new Vector3(1.6f, 0f, 1f), -40f, Difficulty.Easy, true);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(session.Game.Gentle);
            Assert.AreEqual(1f, Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Exclude).First(v => v.name == "Gentle").weight);
        }
    }
}
