using System;
using System.Collections;
using System.IO;
using System.Linq;
using EscapeRoom.App;
using EscapeRoom.Core;
using EscapeRoom.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EscapeRoom.Tests
{
    /// <summary>실제 씬에서 화면을 눌러 처음부터 1단계 끝까지 진행한다.</summary>
    [Category("Stage1")]
    public class MansionWalkthrough
    {
        const string Scene = "Assets/_Project/Maps/Mansion/Mansion_Graybox.unity";
        string dir;
        GameSession session;

        [SetUp] public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "escaperoom-play-" + Guid.NewGuid());
            GameSession.SaveDirectoryOverride = dir;
        }

        [TearDown] public void TearDown()
        {
            // 폴더를 지운 뒤 남은 판이 저장을 시도하지 않게 먼저 끝낸다.
            if (session) UnityEngine.Object.DestroyImmediate(session.gameObject);
            GameSession.SaveDirectoryOverride = null;
            EscapeRoom.UI.Hud.SafeAreaOverride = null;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync(Scene, LoadSceneMode.Single);
            yield return null;
            session = UnityEngine.Object.FindAnyObjectByType<GameSession>();
        }

        static void Click(string name)
        {
            Button b = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).FirstOrDefault(x => x.name == name);
            Assert.IsNotNull(b, "버튼이 보이지 않는다: " + name);
            b.onClick.Invoke();
        }

        static Transform Find(string name) => UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).First(t => t.name == name);

        IEnumerator Until(Func<bool> done, string what, float seconds = 12f)
        {
            float end = Time.time + seconds;
            while (!done() && Time.time < end) yield return null;
            Assert.IsTrue(done(), $"시간 초과: {what} (위치 {session.Player.Position}, 말 '{session.Hud.CurrentMessage}')");
        }

        IEnumerator LookAndTap(Vector3 point)
        {
            Vector3 d = point - session.Player.Head.position;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            session.Player.Look(new Vector2(Mathf.DeltaAngle(session.Player.Yaw, yaw), 0f));
            float now = Mathf.DeltaAngle(0f, session.Player.Head.localEulerAngles.x);
            session.Player.Look(new Vector2(0f, now - pitch));
            yield return new WaitForSeconds(0.5f);
            session.Control.Tap(session.Player.View.WorldToScreenPoint(point));
        }

        void TapFocused(Vector3 point) => session.Control.Tap(session.Player.View.WorldToScreenPoint(point));

        IEnumerator Shot(string name)
        {
            string target = Environment.GetEnvironmentVariable("ESCAPEROOM_SHOTS");
            if (string.IsNullOrEmpty(target)) yield break;
            Canvas canvas = session.Hud.GetComponent<Canvas>();
            Camera cam = session.Player.View;
            var rt = new RenderTexture(1560, 720, 24);
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 0.06f;
            cam.targetTexture = rt;
            yield return null; yield return null;
            cam.Render();
            RenderTexture.active = rt;
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            File.WriteAllBytes(Path.Combine(target, name + ".png"), image.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            UnityEngine.Object.Destroy(image); rt.Release();
            yield return null;
        }

        [UnityTest, Timeout(170000)] public IEnumerator PlaysFromStartToStageEnd()
        {
            yield return Load();
            yield return Shot("01_title");
            Click("새로 시작");
            GameContext game = session.Game;
            yield return new WaitForSeconds(0.5f);
            yield return Shot("02_hall");

            // 잠긴 서재로는 갈 수 없다.
            Assert.IsFalse(session.Player.WalkTo(new Vector3(2f, 0f, 12f)), "P1을 풀기 전에 서재로 갈 수 있다");

            yield return LookAndTap(Find("FamilyPhoto").position);
            yield return Until(() => session.Control.Focus is ClueStation, "가족사진 확대");
            yield return new WaitForSeconds(0.6f);
            yield return Shot("03_photo");
            Assert.IsTrue(game.Facts.Has("clue.mansion.photo.found"));
            Click("Back");

            yield return LookAndTap(Find("UmbrellaStand").Find("MinuteHand").position);
            yield return Until(() => game.Owns("mansion.minute_hand"), "분침 줍기");

            Transform clock = Find("GrandfatherClock");
            yield return LookAndTap(clock.Find("Face").position);
            yield return Until(() => session.Control.Focus is ClockStation, "시계 확대");
            yield return new WaitForSeconds(0.6f);
            var station = (ClockStation)session.Control.Focus;
            Click("Item mansion.minute_hand");
            Assert.IsFalse(game.Owns("mansion.minute_hand"));
            StringAssert.Contains("딱 맞는다", session.Hud.CurrentMessage, "조작 반응은 바로 보여야 한다");
            yield return null;
            Click("Action +1시간");
            Assert.AreEqual(59, station.Minutes);

            // 긴 바늘을 화면에서 끌어 59분에서 3시 40분까지 돌린다.
            Transform face = clock.Find("Face"); Camera cam = session.Player.View;
            Vector2 At(float m) { float a = m * 6f * Mathf.Deg2Rad; return cam.WorldToScreenPoint(face.TransformPoint(new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * 0.2f)); }
            for (int m = 59; m < 220; m++) station.Drag(cam, At(m), At(m + 1));
            Assert.IsFalse(game.Facts.Has(FactId.PuzzleSolved(station.PuzzleId)), "손을 떼기 전에 풀리면 안 된다");
            yield return Shot("04_clock");
            station.EndDrag();
            Assert.IsTrue(game.Facts.Has(FactId.PuzzleSolved(station.PuzzleId)), "시각 " + station.Minutes);
            Click("Back");

            // 여기서 앱이 종료되어도 이어서 할 수 있어야 한다.
            yield return null; yield return null;
            yield return Load();
            Click("이어하기");
            game = session.Game;
            Assert.IsTrue(game.Facts.Has("puzzle.mansion.p1_clock.solved"));
            Assert.IsTrue(Find("StudyDoor").GetComponent<FactMover>().IsOpen);
            yield return new WaitForSeconds(0.5f);

            Assert.IsTrue(session.Player.WalkTo(new Vector3(2f, 0f, 11f)), "열린 문으로 서재에 갈 수 없다");
            yield return Until(() => session.Player.Position.z > 10.8f, "서재 도착");
            yield return LookAndTap(Find("Diary").position);
            yield return Until(() => session.Control.Focus is ClueStation, "일기 확대");
            yield return new WaitForSeconds(0.6f);
            yield return Shot("05_diary");
            Click("Back");

            yield return LookAndTap(Find("Book_snow").position);
            yield return Until(() => session.Control.Focus is SequenceStation, "책장 확대");
            yield return new WaitForSeconds(0.6f);
            var books = (SequenceStation)session.Control.Focus;
            foreach (string id in new[] { "sunflower", "maple", "cherry", "snow" }) { TapFocused(Find("Book_" + id).position); yield return null; }
            Assert.IsEmpty(books.Chosen, "틀린 순서는 되돌아가야 한다");
            yield return new WaitForSeconds(0.8f);
            foreach (string id in new[] { "snow", "cherry", "maple" }) { TapFocused(Find("Book_" + id).position); yield return null; }
            Assert.AreEqual(3, books.Chosen.Count);
            yield return new WaitForSeconds(0.4f);
            yield return Shot("06_books");
            TapFocused(Find("Book_sunflower").position);
            Assert.IsTrue(game.Facts.Has(FactId.PuzzleSolved(books.PuzzleId)));
            StringAssert.Contains("비밀 칸", session.Hud.CurrentMessage);
            yield return new WaitForSeconds(1.5f);
            yield return Shot("07_secret");
            TapFocused(Find("WorkshopKey").position);
            TapFocused(Find("Crank").position);
            Assert.IsTrue(game.Owns("mansion.workshop_key") && game.Owns("mansion.crank"), "비밀 칸 아이템을 누를 수 없다");
            yield return Until(() => session.Hud.EndingShown, "1단계 완료 화면", 40f);
            yield return Shot("08_end");
        }

        /// <summary>폰, Fold 8 접은 화면, 펼친 화면에서 누르는 요소가 겹치거나 잘리지 않는지 본다.</summary>
        [UnityTest] public IEnumerator ControlsFitScreen([Values("2340x1080", "1972x1248", "2448x1848")] string size)
        {
            // Fold 8 접은 화면에서 잰 카메라 구멍 여백(왼쪽 104/1972)을 모든 비율에 적용한다.
            EscapeRoom.UI.Hud.SafeAreaOverride = new Rect(0.053f, 0f, 0.947f, 1f);
            int[] wh = size.Split('x').Select(int.Parse).ToArray();
            yield return Load();
            Canvas canvas = session.Hud.GetComponent<Canvas>();
            Camera cam = session.Player.View;
            var rt = new RenderTexture(wh[0], wh[1], 24);
            cam.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 0.06f;
            Click("새로 시작");
            foreach (var item in session.Map.items) session.Game.GiveItem(item.id);
            session.Control.TapToMove = false;
            session.Hud.RefreshSettings();
            session.Game.Say("화면 확인");
            yield return null; yield return null;
            AssertNoOverlap(canvas, size + " 이동");

            var clock = UnityEngine.Object.FindAnyObjectByType<ClockStation>();
            session.Control.Use(clock);
            session.Control.UseItem(clock.HandItemId);
            yield return new WaitForSeconds(0.6f);
            AssertNoOverlap(canvas, size + " 확대");

            string target = Environment.GetEnvironmentVariable("ESCAPEROOM_SHOTS");
            if (!string.IsNullOrEmpty(target))
            {
                cam.Render(); RenderTexture.active = rt;
                var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                File.WriteAllBytes(Path.Combine(target, "fit_" + size + ".png"), image.EncodeToPNG());
                RenderTexture.active = null; UnityEngine.Object.Destroy(image);
            }
            cam.targetTexture = null; rt.Release();
        }

        static void AssertNoOverlap(Canvas canvas, string context)
        {
            var root = (RectTransform)canvas.transform;
            Rect Area(RectTransform r)
            {
                Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(root, r);
                return new Rect(b.min, b.size);
            }
            var areas = canvas.GetComponentsInChildren<Selectable>().Select(s => (RectTransform)s.transform)
                .Concat(canvas.GetComponentsInChildren<EscapeRoom.UI.VirtualJoystick>().Select(j => (RectTransform)j.transform))
                .Select(r => (r.name, area: Area(r))).ToList();
            Assert.Greater(areas.Count, 5, context);
            Rect screen = root.rect;
            for (int i = 0; i < areas.Count; i++)
            {
                Rect a = areas[i].area;
                Assert.IsTrue(a.xMin >= screen.xMin - 1 && a.xMax <= screen.xMax + 1 && a.yMin >= screen.yMin - 1 && a.yMax <= screen.yMax + 1,
                    $"{context}: {areas[i].name} 화면 밖 {a} / {screen}");
                for (int j = i + 1; j < areas.Count; j++)
                    Assert.IsFalse(a.Overlaps(areas[j].area), $"{context}: {areas[i].name}과(와) {areas[j].name} 겹침");
            }
        }

        /// <summary>한 프레임 안에 눌렀다 떼는 빠른 탭이 버튼 뒤의 물체까지 누르지 않아야 한다.</summary>
        [UnityTest] public IEnumerator FastTapOnButtonDoesNotReachWorld()
        {
            InputSettings settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var editor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
            try
            {
                yield return Load();
                yield return null;
                Button start = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).First(b => b.name == "새로 시작");
                Vector2 at = RectTransformUtility.WorldToScreenPoint(null, start.transform.TransformPoint(((RectTransform)start.transform).rect.center));
                // 버튼 바로 뒤에 누를 수 있는 물체를 둔다.
                Camera cam = session.Player.View;
                Transform photo = Find("FamilyPhoto");
                photo.SetPositionAndRotation(cam.ScreenPointToRay(at).GetPoint(1.5f), cam.transform.rotation);
                Physics.SyncTransforms();

                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = at });
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = at });
                for (int i = 0; i < 10; i++) yield return null;
                Assert.IsNotNull(session.Game, "실제 터치로 버튼이 눌리지 않았다");
                Assert.IsNull(session.Control.Focus, "버튼을 누른 터치가 뒤쪽 물체까지 눌렀다");

                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 2, phase = UnityEngine.InputSystem.TouchPhase.Began, position = at });
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 2, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = at });
                for (int i = 0; i < 10; i++) yield return null;
                Assert.IsNotNull(session.Control.Focus, "메뉴가 닫힌 뒤의 새 터치는 물체를 눌러야 한다");
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editor;
            }
        }

        [UnityTest] public IEnumerator NewGameAsksBeforeErasing()
        {
            yield return Load();
            Click("새로 시작");
            yield return null; yield return null;
            yield return Load();
            Click("새로 시작");
            Assert.IsNull(session.Game, "확인 없이 저장을 지우면 안 된다");
            Click("새로 시작");
            Assert.IsNotNull(session.Game);
        }
    }
}
