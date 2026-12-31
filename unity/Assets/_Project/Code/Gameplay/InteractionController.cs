using System;
using System.Collections.Generic;
using EscapeRoom.Content;
using EscapeRoom.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace EscapeRoom.Gameplay
{
    /// <summary>터치를 이동, 시점, 상호작용, 확대 조작으로 나눈다.</summary>
    // UI(EventSystem은 -1000)보다 먼저 터치의 시작을 판정한다. 나중에 하면 버튼이 메뉴를 닫은 뒤 같은 터치가 뒤쪽 물체를 누른다.
    [DefaultExecutionOrder(-2000)]
    public sealed class InteractionController : MonoBehaviour
    {
        enum Role { Ignored, World }

        struct Gesture
        {
            public Role role;
            public Vector2 start;
            public double time;
            public bool dragging;
        }

        const float TapSeconds = 0.4f, FocusSeconds = 0.35f;

        [SerializeField] FirstPersonPlayer player;
        [SerializeField, Min(1f)] float rayLength = 30f;

        readonly Dictionary<int, Gesture> gestures = new Dictionary<int, Gesture>();
        readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        readonly List<Collider> parts = new List<Collider>();
        GameContext game;
        Interactable pending;
        float blend;

        public FocusStation Focus { get; private set; }
        public event Action<FocusStation> FocusChanged;

        /// <summary>메뉴가 열린 동안에는 월드 입력을 받지 않는다.</summary>
        public bool Paused { get; set; } = true;
        public bool TapToMove { get; set; } = true;
        public float Sensitivity { get; set; } = 1f;
        public Vector2 MoveInput { get; set; }

        public void Bind(GameContext context) => game = context;

        void OnEnable()
        {
            EnhancedTouchSupport.Enable();
#if UNITY_EDITOR || UNITY_STANDALONE
            TouchSimulation.Enable();
#endif
        }

        void OnDisable()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            TouchSimulation.Disable();
#endif
            EnhancedTouchSupport.Disable();
        }

        void Update()
        {
            foreach (Touch t in Touch.activeTouches) Handle(t);
            if (Paused || game == null) return;
            if (!Focus)
            {
                if (MoveInput.sqrMagnitude > 0.01f) pending = null;
                player.Walk(MoveInput);
                UpdatePending();
            }
        }

        void LateUpdate()
        {
            Transform cam = player.View.transform;
            blend = Mathf.MoveTowards(blend, Focus ? 1f : 0f, Time.deltaTime / FocusSeconds);
            if (!Focus)
            {
                float k = blend <= 0f ? 1f : 1f - blend;
                cam.SetPositionAndRotation(Vector3.Lerp(cam.position, player.Head.position, k),
                    Quaternion.Slerp(cam.rotation, player.Head.rotation, k));
                return;
            }
            float s = Mathf.SmoothStep(0f, 1f, blend);
            cam.SetPositionAndRotation(Vector3.Lerp(player.Head.position, Focus.View.position, s),
                Quaternion.Slerp(player.Head.rotation, Focus.View.rotation, s));
        }

        void Handle(Touch t)
        {
            int id = t.touchId;
            if (t.phase == TouchPhase.Began)
            {
                gestures[id] = new Gesture
                {
                    role = Paused || OverUi(t.screenPosition) ? Role.Ignored : Role.World,
                    start = t.screenPosition,
                    time = t.time,
                };
                return;
            }
            if (!gestures.TryGetValue(id, out Gesture g)) return;
            bool ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            if (g.role == Role.World && !Paused)
            {
                if (!g.dragging && (t.screenPosition - g.start).magnitude > DragThreshold) g.dragging = true;
                if (g.dragging)
                {
                    if (Focus) Focus.Drag(player.View, t.screenPosition - t.delta, t.screenPosition);
                    else player.Look(t.delta * (Sensitivity * 110f / Screen.height));
                }
                if (ended && g.dragging && Focus) Focus.EndDrag();
                if (t.phase == TouchPhase.Ended && !g.dragging && t.time - g.time <= TapSeconds) Tap(t.screenPosition);
            }
            if (ended) gestures.Remove(id);
            else gestures[id] = g;
        }

        static float DragThreshold => Mathf.Max(8f, (Screen.dpi > 0f ? Screen.dpi : 160f) * 0.06f);

        bool OverUi(Vector2 position)
        {
            EventSystem events = EventSystem.current;
            if (!events) return false;
            uiHits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = position }, uiHits);
            return uiHits.Count > 0;
        }

        public void Tap(Vector2 screen)
        {
            pending = null;
            Ray ray = player.View.ScreenPointToRay(screen);
            if (!Physics.Raycast(ray, out RaycastHit hit, rayLength, ~0, QueryTriggerInteraction.Collide)) return;
            var target = hit.collider.GetComponentInParent<Interactable>();
            if (Focus)
            {
                // 확대 화면에서 드러난 아이템은 바로 주울 수 있다.
                if (target is PickupItem item && item.Available) item.Interact();
                else Focus.Tap(hit);
                return;
            }
            if (target && target.Available) { Approach(target, hit.point); return; }
            if (TapToMove && hit.normal.y > 0.7f) player.WalkTo(hit.point);
        }

        /// <summary>멀리 있는 물체를 누르면 걸어가서 쓴다.</summary>
        void Approach(Interactable target, Vector3 point)
        {
            if (InRange(target)) { Use(target); return; }
            Vector3 toPlayer = Vector3.ProjectOnPlane(player.Position - point, Vector3.up).normalized;
            for (float distance = 0.5f; distance <= target.Range; distance += 0.3f)
            {
                Vector3 floor = new Vector3(point.x, player.Position.y, point.z) + toPlayer * distance;
                if (!player.WalkTo(floor)) continue;
                pending = target;
                return;
            }
            game.Say(CommonLines.OutOfReach);
        }

        void UpdatePending()
        {
            if (!pending) return;
            if (!pending.Available) { pending = null; return; }
            if (InRange(pending))
            {
                Interactable target = pending;
                player.Stop();
                Use(target);
            }
            else if (player.Arrived)
            {
                pending = null;
                game.Say(CommonLines.ComeCloser);
            }
        }

        bool InRange(Interactable target)
        {
            Vector3 eye = player.Head.position;
            // 저울과 그 앞의 재료처럼 여러 조각으로 된 물체는 가장 가까운 조각까지 잰다.
            target.GetComponentsInChildren(parts);
            if (parts.Count == 0) return Flat(target.transform.position - eye) <= target.Range;
            foreach (Collider c in parts) if (c.GetComponentInParent<Interactable>() == target && Flat(c.bounds.ClosestPoint(eye) - eye) <= target.Range) return true;
            return false;
            static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        }

        public void Use(Interactable target)
        {
            pending = null;
            if (target is FocusStation station) SetFocus(station);
            target.Interact();
        }

        public void LeaveFocus()
        {
            if (Focus) SetFocus(null);
        }

        void SetFocus(FocusStation station)
        {
            player.Stop();
            Focus = station;
            FocusChanged?.Invoke(station);
        }

        public void UseItem(string itemId)
        {
            if (!game.Owns(itemId)) return;
            if (!Focus) game.Say(CommonLines.PickPlaceFirst);
            else if (!Focus.TryUseItem(itemId)) game.Say(CommonLines.WrongItem);
        }
    }
}
