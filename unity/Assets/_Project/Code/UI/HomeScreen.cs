using System;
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

        RectTransform safe;
        Text status;
        bool loading;

        public MapCatalog Catalog => catalog;

        /// <summary>맵을 여는 방법. 출시본에서는 App이 다운로드를 끼워 넣는다.</summary>
        public static Func<MapCard, Action<string>, bool> Open = (card, _) =>
        {
            SceneManager.LoadSceneAsync(card.scene);
            return true;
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
        }

        void BuildCard(RectTransform row, MapCard card)
        {
            Button b = UiFactory.Button("Map " + card.id, row, font, "", () => Choose(card), new Color(0.12f, 0.14f, 0.18f, 1f));
            var size = b.GetComponent<LayoutElement>();
            size.preferredWidth = 660f;
            size.preferredHeight = 600f;
            RectTransform picture = UiFactory.Rect("Picture", b.transform, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-24f, 330f));
            var image = picture.gameObject.AddComponent<RawImage>();
            image.texture = card.picture;
            image.raycastTarget = false;
            Line(b.transform, "Name", 42, -356f, 60f, card.title, Color.white);
            Line(b.transform, "Mood", 28, -418f, 40f, Spooky(card.spookiness), new Color(1f, 0.82f, 0.5f));
            Line(b.transform, "Summary", 28, -462f, 80f, card.summary, new Color(1f, 1f, 1f, 0.8f));
            string note = Note(card);
            if (note != null) Line(b.transform, "Note", 26, -548f, 40f, note, new Color(0.7f, 0.85f, 1f));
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

        static string Spooky(int level) => level == 0 ? "으스스함: 없음 (밝고 재미있어요)" : "으스스함: " + new string('●', level) + new string('○', 3 - level);

        void Choose(MapCard card)
        {
            if (loading) return;
            loading = true;
            status.text = "문을 여는 중…";
            loading = Open(card, message => { status.text = message; if (message != null && message.EndsWith("다시 눌러 주세요.")) loading = false; });
        }

        void Update()
        {
            if (Screen.width > 0 && Screen.height > 0)
            {
                Rect area = Hud.SafeAreaOverride is Rect fixedArea ? new Rect(fixedArea.x * Screen.width, fixedArea.y * Screen.height, fixedArea.width * Screen.width, fixedArea.height * Screen.height) : Screen.safeArea;
                safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
                safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Application.Quit();
        }
    }
}
