using System;
using System.Collections.Generic;
using EscapeRoom.Content;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeRoom.UI
{
    /// <summary>앱의 첫 화면. 목록에 있는 맵을 카드로 보여주고 고른 맵의 씬을 연다.</summary>
    public sealed class HomeScreen : MonoBehaviour
    {
        [SerializeField] Font font;
        [SerializeField] MapCatalog catalog;
        [SerializeField] InputSystemUIInputModule uiInput;
        [SerializeField] TextAsset credits;

        RectTransform safe;
        readonly Dictionary<MapCard, Text> notes = new Dictionary<MapCard, Text>();
        Text status;
        RectTransform creditsPanel;
        bool loading;

        public MapCatalog Catalog => catalog;

        /// <summary>맵을 여는 방법. App이 다운로드를 끼워 넣는다. 화면에 보일 말과, 다른 카드를 막을지를 돌려받는다.</summary>
        public static Action<MapCard, Action<string, bool>> Open = (card, report) =>
        {
            report("문을 여는 중…", true);
            SceneManager.LoadSceneAsync(card.scene);
        };

        /// <summary>카드 아래에 덧붙일 말(예: 다운로드 크기). 없으면 null.</summary>
        public static Func<MapCard, string> Note = _ => null;

        void Awake()
        {
            Application.targetFrameRate = 30;
            if (!uiInput.actionsAsset) uiInput.AssignDefaultActions();
            UiFactory.Background(UiFactory.Fill("Backdrop", transform), new Color(0.05f, 0.06f, 0.08f, 1f));
            safe = UiFactory.Fill("SafeArea", transform);
            Text heading = UiFactory.Label("Heading", safe, font, 60, TextAnchor.MiddleCenter, "어디로 들어가 볼까요?");
            UiFactory.Place(heading, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1400f, 100f));
            status = UiFactory.Label("Status", safe, font, 30, TextAnchor.MiddleCenter);
            UiFactory.Place(status, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1400f, 60f));

            RectTransform row = UiFactory.Rect("Cards", safe, Vector2.one / 2, Vector2.one / 2, Vector2.one / 2, new Vector2(0f, -20f), new Vector2(1500f, 600f));
            UiFactory.Stack<HorizontalLayoutGroup>(row, 40f, TextAnchor.MiddleCenter);
            foreach (MapCard card in catalog.maps) BuildCard(row, card);

            Button about = UiFactory.Button("만든 재료", safe, font, "만든 재료", () => creditsPanel.gameObject.SetActive(true));
            UiFactory.Place(about, Vector2.one, new Vector2(-30f, -30f), new Vector2(200f, 80f));
            BuildCredits();
        }

        /// <summary>글꼴 라이선스 전문처럼 앱 안에 꼭 보여야 하는 글.</summary>
        void BuildCredits()
        {
            creditsPanel = UiFactory.Fill("Credits", safe);
            RectTransform backdrop = UiFactory.Fill("Backdrop", creditsPanel);
            UiFactory.Background(backdrop, UiFactory.Backdrop);
            backdrop.offsetMin = Vector2.one * -600f;
            backdrop.offsetMax = Vector2.one * 600f;
            RectTransform window = UiFactory.Fill("Window", creditsPanel);
            window.offsetMin = new Vector2(80f, 150f);
            window.offsetMax = new Vector2(-80f, -40f);
            UiFactory.Background(window, new Color(1f, 1f, 1f, 0.03f));
            window.gameObject.AddComponent<RectMask2D>();
            RectTransform page = UiFactory.Rect("Page", window, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-40f, 0f));
            UiFactory.Stack<VerticalLayoutGroup>(page, 24f, TextAnchor.UpperLeft).childForceExpandWidth = true;
            page.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            // 글자 하나하나가 정점이라 긴 글은 나눠 담는다.
            foreach (string part in credits.text.Replace("\r", "").Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries))
                UiFactory.Label("Part", page, font, 26, TextAnchor.UpperLeft, part.Trim()).supportRichText = false;
            var scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.content = page;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30f;
            Button close = UiFactory.Button("닫기", creditsPanel, font, "닫기", () => creditsPanel.gameObject.SetActive(false), UiFactory.Accent);
            UiFactory.Place(close, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(400f, 96f));
            creditsPanel.gameObject.SetActive(false);
        }

        void BuildCard(RectTransform row, MapCard card)
        {
            Button b = UiFactory.Button("Map " + card.id, row, font, "", () => Choose(card), new Color(0.12f, 0.14f, 0.18f, 1f));
            var size = b.GetComponent<LayoutElement>();
            float width = Mathf.Min(660f, (1500f - 40f * (catalog.maps.Count - 1)) / catalog.maps.Count);
            size.preferredWidth = width;
            size.preferredHeight = 600f;
            RectTransform picture = UiFactory.Rect("Picture", b.transform, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-24f, 330f));
            var image = picture.gameObject.AddComponent<RawImage>();
            image.texture = card.picture;
            // 카드가 좁아지면 그림을 찌그러뜨리지 않고 양옆을 자른다.
            float shown = card.picture ? Mathf.Min(1f, (width - 24f) / 330f * card.picture.height / card.picture.width) : 1f;
            image.uvRect = new Rect((1f - shown) / 2f, 0f, shown, 1f);
            image.raycastTarget = false;
            Line(b.transform, "Name", 42, -356f, 60f, card.title, Color.white);
            Line(b.transform, "Mood", 28, -418f, 40f, Spooky(card.spookiness), new Color(1f, 0.82f, 0.5f));
            Line(b.transform, "Summary", 26, -462f, 84f, card.summary, new Color(1f, 1f, 1f, 0.8f));
            Line(b.transform, "Note", 26, -548f, 40f, Note(card) ?? "", new Color(0.7f, 0.85f, 1f));
            notes[card] = b.transform.Find("Note").GetComponent<Text>();
        }

        void Line(Transform parent, string label, int size, float y, float height, string text, Color color)
        {
            Text t = UiFactory.Label(label, parent, font, size, TextAnchor.MiddleCenter, text);
            t.color = color;
            RectTransform r = t.rectTransform;
            r.anchorMin = new Vector2(0f, 1f);
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(0f, y);
            r.sizeDelta = new Vector2(-40f, height);
        }

        static string Spooky(int level) => level == 0 ? "으스스함: 없음" : "으스스함: " + new string('●', level) + new string('○', 3 - level);

        void Choose(MapCard card)
        {
            if (loading) return;
            Open(card, (message, busy) =>
            {
                if (!this) return; // 받는 사이에 다른 맵으로 들어갔을 수 있다.
                loading = busy;
                status.text = message;
                notes[card].text = Note(card) ?? "";
            });
        }

        void Update()
        {
            if (Screen.width > 0 && Screen.height > 0)
            {
                Rect area = Hud.SafeAreaOverride is Rect fixedArea ? new Rect(fixedArea.x * Screen.width, fixedArea.y * Screen.height, fixedArea.width * Screen.width, fixedArea.height * Screen.height) : Screen.safeArea;
                safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
                safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (creditsPanel.gameObject.activeSelf) creditsPanel.gameObject.SetActive(false);
                else Application.Quit();
            }
        }
    }
}
