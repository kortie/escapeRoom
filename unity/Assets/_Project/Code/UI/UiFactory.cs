using System;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom.UI
{
    /// <summary>회색 상자 단계의 UI를 코드로 만든다. 그래픽 단계에서 프리팹으로 바꾼다.</summary>
    static class UiFactory
    {
        public static readonly Color Panel = new Color(0.07f, 0.08f, 0.1f, 0.94f);
        public static readonly Color Backdrop = new Color(0.07f, 0.08f, 0.1f, 0.985f);
        public static readonly Color ButtonColor = new Color(0.2f, 0.24f, 0.3f, 0.95f);
        public static readonly Color Accent = new Color(0.72f, 0.5f, 0.2f, 1f);

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform Fill(string name, Transform parent) =>
            Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        public static Image Background(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text Label(string name, Transform parent, Font font, int size, TextAnchor align, string text = "")
        {
            RectTransform rect = Fill(name, parent);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = align;
            label.color = Color.white;
            label.text = text;
            label.lineSpacing = 1.1f;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        public static void Pad(Graphic graphic, float x, float y)
        {
            graphic.rectTransform.offsetMin = new Vector2(x, y);
            graphic.rectTransform.offsetMax = new Vector2(-x, -y);
        }

        public static Button Button(string name, Transform parent, Font font, string text, Action click, Color? color = null)
        {
            RectTransform rect = Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(200f, 96f));
            Image image = Background(rect, color ?? ButtonColor);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => click());
            Text label = Label("Label", rect, font, 34, TextAnchor.MiddleCenter, text);
            Pad(label, 8f, 4f);
            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 96f;
            layout.preferredWidth = 200f;
            return button;
        }

        public static void Place(Component c, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)c.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static T Stack<T>(RectTransform rect, float spacing, TextAnchor align) where T : HorizontalOrVerticalLayoutGroup
        {
            var group = rect.gameObject.AddComponent<T>();
            group.spacing = spacing;
            group.childAlignment = align;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
            return group;
        }

        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }
    }
}
