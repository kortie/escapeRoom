using System;
using System.Collections.Generic;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>확대 화면에서 쓰는 보조 버튼. 끌기가 어려운 사람도 같은 조작을 할 수 있게 한다.</summary>
    public readonly struct FocusAction
    {
        public readonly string Label;
        public readonly Action Run;
        public FocusAction(string label, Action run) { Label = label; Run = run; }
    }

    /// <summary>카메라를 고정하고 가까이서 조작하는 물체.</summary>
    public abstract class FocusStation : Interactable
    {
        [SerializeField] Transform view;

        public Transform View => view;
        public virtual IReadOnlyList<FocusAction> Actions => Array.Empty<FocusAction>();
        public event Action ActionsChanged;
        public event Action Completed;

        protected void NotifyActions() => ActionsChanged?.Invoke();
        protected void NotifyCompleted() => Completed?.Invoke();

        public override void Interact() => OnFocus();
        protected virtual void OnFocus() { }
        public virtual void Tap(RaycastHit hit) { }
        public virtual void Drag(Camera camera, Vector2 from, Vector2 to) { }
        public virtual void EndDrag() { }
        public virtual bool TryUseItem(string itemId) => false;
    }
}
