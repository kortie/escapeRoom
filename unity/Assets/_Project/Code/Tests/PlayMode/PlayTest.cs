using System;
using System.Collections;
using System.IO;
using System.Linq;
using EscapeRoom.App;
using EscapeRoom.Core;
using EscapeRoom.Gameplay;
using EscapeRoom.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EscapeRoom.Tests
{
    /// <summary>실제 씬을 열고 화면을 눌러 진행하는 테스트의 공통 도구.</summary>
    public abstract class PlayTest
    {
        protected abstract string Scene { get; }
        protected string dir;
        protected GameSession session;

        [SetUp] public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "escaperoom-play-" + Guid.NewGuid());
            GameSession.SaveDirectoryOverride = dir;
        }

        [TearDown] public void TearDown()
        {
            Time.timeScale = 1f;
            // 폴더를 지운 뒤 남은 판이 저장을 시도하지 않게 먼저 끝낸다.
            if (session) UnityEngine.Object.DestroyImmediate(session.gameObject);
            GameSession.SaveDirectoryOverride = null;
            EscapeRoom.UI.Hud.SafeAreaOverride = null;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        protected IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync(Scene, LoadSceneMode.Single);
            yield return null;
            session = UnityEngine.Object.FindAnyObjectByType<GameSession>();
        }

        protected static void Click(string name)
        {
            Button b = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).FirstOrDefault(x => x.name == name);
            Assert.IsNotNull(b, "버튼이 보이지 않는다: " + name);
            b.onClick.Invoke();
        }

        protected static Transform Find(string name) => UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).First(t => t.name == name);

        protected IEnumerator Until(Func<bool> done, string what, float seconds = 12f)
        {
            float end = Time.time + seconds;
            while (!done() && Time.time < end) yield return null;
            Assert.IsTrue(done(), $"시간 초과: {what} (위치 {session.Player.Position}, 말 '{session.Hud.CurrentMessage}')");
        }

        protected IEnumerator LookAndTap(Vector3 point)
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

        protected void TapFocused(Vector3 point) => session.Control.Tap(session.Player.View.WorldToScreenPoint(point));

        protected IEnumerator Shot(string name)
        {
            string target = Environment.GetEnvironmentVariable("ESCAPEROOM_SHOTS");
            if (string.IsNullOrEmpty(target)) yield break;
            Canvas canvas = session.Hud.GetComponent<Canvas>();
            Camera cam = session.Player.View;
            var rt = new RenderTexture(1920, 1080, 24);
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

        /// <summary>저장 파일을 만들어 두고 이어하기로 시작한다.</summary>
        protected IEnumerator Resume(string mapId, Vector3 at, float yaw, Difficulty difficulty, bool gentle, params string[] facts)
        {
            var game = new GameContext { Difficulty = difficulty, Gentle = gentle };
            foreach (string f in facts) game.Facts.Set(f);
            new SaveStore(dir, mapId).Save(SaveData.Capture(mapId, game, at, yaw));
            yield return Load();
            Click("이어하기");
            yield return null;
        }

        /// <summary>걸어서 옮긴다. 가는 길이 막혀 있으면 실패한다.</summary>
        protected IEnumerator Walk(float x, float z, float y = 0f)
        {
            var to = new Vector3(x, y, z);
            Assert.IsTrue(session.Player.WalkTo(to), $"갈 수 없다: ({x}, {z}), 지금 {session.Player.Position}");
            yield return Until(() => (session.Player.Position - to).sqrMagnitude < 0.2f, $"({x}, {z}) 도착", 25f);
        }

        /// <summary>다가가 확대하고 화면이 멈출 때까지 기다린다.</summary>
        protected IEnumerator Open<T>(Vector3 point) where T : FocusStation
        {
            yield return LookAndTap(point);
            yield return Until(() => session.Control.Focus is T, typeof(T).Name + " 확대");
            yield return new WaitForSeconds(0.6f);
        }

        protected static void AssertNoOverlap(Canvas canvas, string context)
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
    }
}
