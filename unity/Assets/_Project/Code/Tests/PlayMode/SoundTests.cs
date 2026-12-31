using System;
using System.Collections;
using System.IO;
using System.Linq;
using EscapeRoom.App;
using EscapeRoom.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EscapeRoom.Tests
{
    /// <summary>자막을 소리로도 듣고, 음악이 이야기와 설정을 따르는지 본다.</summary>
    [Category("Stage2")]
    public class SoundTests
    {
        static readonly string[] Keys = { "settings.voice", "settings.music" };
        float?[] kept;
        string dir;
        GameSession session;

        [SetUp] public void SetUp()
        {
            kept = Keys.Select(k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetFloat(k) : (float?)null).ToArray();
            foreach (string k in Keys) PlayerPrefs.DeleteKey(k);
            dir = Path.Combine(Path.GetTempPath(), "escaperoom-sound-" + Guid.NewGuid());
            GameSession.SaveDirectoryOverride = dir;
        }

        [TearDown] public void TearDown()
        {
            if (session) UnityEngine.Object.DestroyImmediate(session.gameObject);
            GameSession.SaveDirectoryOverride = null;
            for (int i = 0; i < Keys.Length; i++)
                if (kept[i] is float v) PlayerPrefs.SetFloat(Keys[i], v); else PlayerPrefs.DeleteKey(Keys[i]);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Maps/Mansion/Mansion.unity", LoadSceneMode.Single);
            yield return null;
            session = UnityEngine.Object.FindAnyObjectByType<GameSession>();
        }

        static void Click(string name) => UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).First(b => b.name == name).onClick.Invoke();

        AudioClip ClipOf(string text) => session.Map.voices.Find(text);

        [UnityTest] public IEnumerator SubtitlesAreSpoken()
        {
            yield return Load();
            Assert.IsNull(session.Sound.Speaking, "시작 전에는 말하지 않는다");
            Click("새로 시작");
            string first = session.Hud.CurrentMessage;
            Assert.IsNotNull(ClipOf(first), first);
            Assert.AreSame(ClipOf(first), session.Sound.Speaking, "첫 자막을 읽지 않는다");

            Click("Message"); // 넘기면 앞말을 끊고 다음 말로 간다.
            string second = session.Hud.CurrentMessage;
            Assert.AreNotEqual(first, second);
            Assert.AreSame(second == null ? null : ClipOf(second), session.Sound.Speaking);

            // 가장 긴 말도 끝날 때까지 자막이 남아 있어야 한다.
            string longest = session.Map.voices.lines.OrderByDescending(l => l.clip.length).First().text;
            session.Game.Say(longest);
            yield return new WaitForSeconds(ClipOf(longest).length - 0.3f);
            Assert.AreEqual(longest, session.Hud.CurrentMessage, "말이 끝나기 전에 자막이 사라졌다");
        }

        [UnityTest] public IEnumerator MenuPausesVoice()
        {
            yield return Load();
            Click("새로 시작");
            AudioSource voice = session.Sound.transform.Find("Voice").GetComponent<AudioSource>();
            yield return new WaitForSeconds(0.4f);
            Click("Menu");
            yield return null; yield return null;
            float at = voice.time;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(at, voice.time, 0.05f, "메뉴를 열어도 말이 계속된다");
            Click("계속하기");
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(voice.isPlaying && voice.time > at + 0.2f, "메뉴를 닫아도 말이 이어지지 않는다");
        }

        [UnityTest] public IEnumerator VolumesAreSeparateAndRemembered()
        {
            yield return Load();
            Click("새로 시작");
            yield return null;
            Click("Menu");
            yield return null;
            Click("음성"); // 크게 → 끔
            yield return null;
            Assert.AreEqual(0f, session.Sound.VoiceVolume);
            Assert.Greater(session.Sound.MusicLevel, 0f, "음성을 껐는데 음악도 꺼졌다");
            Click("계속하기");
            session.Game.Say(session.Map.voices.lines[0].text);
            Assert.AreEqual(session.Map.voices.lines[0].text, session.Hud.CurrentMessage, "음성을 꺼도 자막은 나와야 한다");
            Assert.IsNull(session.Sound.Speaking);
            Click("Menu");
            yield return null;
            Click("음악"); Click("음악"); // 보통 → 크게 → 끔
            yield return null;
            Assert.AreEqual(0f, session.Sound.MusicLevel);

            yield return Load();
            Assert.AreEqual(0f, session.Sound.VoiceVolume, "음성 설정이 저장되지 않았다");
            Assert.AreEqual(0f, session.Sound.MusicVolume, "음악 설정이 저장되지 않았다");
        }

        [UnityTest] public IEnumerator ThemeEntersWhenClockIsSolved()
        {
            yield return Load();
            Click("새로 시작");
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0f, session.Sound.ThemeVolume, "주제 선율이 너무 일찍 나온다");
            float speaking = session.Sound.MusicLevel;
            while (session.Hud.CurrentMessage != null) { Click("Message"); yield return null; }
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(session.Sound.MusicLevel, speaking * 1.5f, "말하는 동안 음악이 낮아지지 않는다");
            session.Game.Facts.Set(session.Map.themeFact);
            yield return new WaitForSeconds(2f);
            Assert.Greater(session.Sound.ThemeVolume, 0f, "시계를 풀어도 선율이 나오지 않는다");
        }

        /// <summary>항목이 늘어난 메뉴가 접은 화면과 펼친 화면, 일반 폰에서 잘리지 않아야 한다.</summary>
        [UnityTest] public IEnumerator MenuFitsScreen([Values("2340x1080", "1972x1248", "2448x1848")] string size)
        {
            int[] wh = size.Split('x').Select(int.Parse).ToArray();
            yield return Load();
            var canvas = session.Hud.GetComponent<Canvas>();
            var rt = new RenderTexture(wh[0], wh[1], 24);
            session.Player.View.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = session.Player.View; canvas.planeDistance = 0.06f;
            Click("새로 시작");
            Click("Menu");
            yield return null; yield return null;
            var root = (RectTransform)canvas.transform;
            var panel = canvas.GetComponentsInChildren<RectTransform>().First(r => r.name == "Pause");
            var parts = panel.GetComponentsInChildren<Button>().Select(b => (RectTransform)b.transform)
                .Concat(panel.GetComponentsInChildren<Text>().Where(t => t.name is "Heading" or "Notice").Select(t => (RectTransform)t.transform))
                .Select(r => { Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(root, r); return (r.name, area: new Rect(b.min, b.size)); }).ToList();
            Assert.AreEqual(12, parts.Count); // 버튼 10개(구역 고르기는 클리어 뒤에 나온다)와 제목, 안내문
            for (int i = 0; i < parts.Count; i++)
            {
                Rect a = parts[i].area;
                Assert.IsTrue(a.xMin >= root.rect.xMin - 1 && a.xMax <= root.rect.xMax + 1 && a.yMin >= root.rect.yMin - 1 && a.yMax <= root.rect.yMax + 1, $"{size}: {parts[i].name} 화면 밖");
                for (int j = i + 1; j < parts.Count; j++) Assert.IsFalse(a.Overlaps(parts[j].area), $"{size}: {parts[i].name}과(와) {parts[j].name} 겹침");
            }
            session.Player.View.targetTexture = null; rt.Release();
        }
    }
}
