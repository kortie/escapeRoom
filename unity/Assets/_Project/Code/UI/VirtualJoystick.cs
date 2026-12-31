using UnityEngine;
using UnityEngine.EventSystems;

namespace EscapeRoom.UI
{
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public Vector2 Value { get; private set; }

        public void OnPointerDown(PointerEventData e) => OnDrag(e);

        public void OnDrag(PointerEventData e)
        {
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out Vector2 p)) return;
            float radius = rect.rect.width * 0.5f;
            Value = Vector2.ClampMagnitude((p - rect.rect.center) / radius, 1f);
            knob.anchoredPosition = Value * (radius * 0.6f);
        }

        public void OnPointerUp(PointerEventData e) => ResetInput();
        void OnDisable() => ResetInput();

        void ResetInput()
        {
            Value = Vector2.zero;
            if (knob) knob.anchoredPosition = Vector2.zero;
        }
    }
}
