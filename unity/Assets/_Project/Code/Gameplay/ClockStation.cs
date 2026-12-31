using System;
using System.Collections.Generic;
using System.Globalization;
using EscapeRoom.Core;
using EscapeRoom.Puzzle;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>빠진 분침을 끼우고 시각을 맞추는 시계. 문자판은 로컬 -Z를 향한다.</summary>
    public sealed class ClockStation : FocusStation
    {
        const int MinutesPerTurn = 60, DialMinutes = 720, easyTolerance = 10;

        [SerializeField] string puzzleId;
        [SerializeField] string handItemId;
        [SerializeField, Range(0, DialMinutes - 1)] int startMinutes = 719;
        [SerializeField, Range(0, DialMinutes - 1)] int targetMinutes = 220;
        [SerializeField, Range(0, 10)] int tolerance = 2;
        [Tooltip("이 사실이 생기면 바늘이 자정으로 간다.")] [SerializeField] string midnightFact;
        [SerializeField] Transform face;
        [SerializeField] Transform hourHand;
        [SerializeField] Transform minuteHand;
        [SerializeField, TextArea] string missingText;
        [SerializeField, TextArea] string pickHandText;
        [SerializeField, TextArea] string insertedText;
        [SerializeField, TextArea] string solvedText;

        DialRule rule;
        FocusAction[] actions;
        float remainder;

        public string PuzzleId => puzzleId;
        public string HandItemId => handItemId;
        public int Minutes => rule.Value;
        bool HasHand => Game.Facts.Has(FactId.ItemUsed(handItemId));
        bool Solved => Game.Facts.Has(FactId.PuzzleSolved(puzzleId));

        public override IReadOnlyList<FocusAction> Actions =>
            HasHand && !Solved ? actions : Array.Empty<FocusAction>();

        protected override void OnBound()
        {
            int value = startMinutes;
            int allowed = Game.Difficulty == Difficulty.Easy ? easyTolerance : Game.Difficulty == Difficulty.Hard ? 1 : tolerance;
            if (Solved) value = targetMinutes;
            else if (Game.PuzzleStates.TryGetValue(puzzleId, out string saved) &&
                     int.TryParse(saved, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)) value = parsed;
            rule = new DialRule(DialMinutes, targetMinutes, allowed, value);
            actions = new[]
            {
                new FocusAction("-1시간", () => Step(() => rule.Turn(-60))),
                new FocusAction("-5분", () => Step(() => rule.Step(-5))),
                new FocusAction("+5분", () => Step(() => rule.Step(5))),
                new FocusAction("+1시간", () => Step(() => rule.Turn(60))),
            };
            Refresh();
            shown = Midnight ? DialMinutes : rule.Value;
            Pose(hourHand, minuteHand, Mathf.RoundToInt(shown));
        }

        bool Midnight => !string.IsNullOrEmpty(midnightFact) && Game.Facts.Has(midnightFact);
        float shown;

        /// <summary>저택이 깨어나면 멈춰 있던 바늘이 자정까지 흘러간다.</summary>
        void Update()
        {
            if (Game == null || !Midnight || shown >= DialMinutes) return;
            shown = Mathf.MoveTowards(shown, DialMinutes, 120f * Time.deltaTime);
            Pose(hourHand, minuteHand, Mathf.RoundToInt(shown));
        }

        protected override void OnFocus()
        {
            if (Solved) Game.Say(solvedText);
            else if (!HasHand) Game.Say(missingText);
        }

        public override void Tap(RaycastHit hit)
        {
            if (!HasHand) Game.Say(Game.Owns(handItemId) ? pickHandText : missingText);
        }

        public override bool TryUseItem(string itemId)
        {
            if (itemId != handItemId || HasHand || !Game.UseItem(itemId)) return false;
            Refresh();
            Game.Say(insertedText);
            NotifyActions();
            return true;
        }

        public override void Drag(Camera camera, Vector2 from, Vector2 to)
        {
            if (!HasHand || Solved || !TryAngle(camera, from, out float a) || !TryAngle(camera, to, out float b)) return;
            remainder += Mathf.DeltaAngle(a, b) * MinutesPerTurn / 360f;
            int whole = (int)remainder;
            if (whole == 0) return;
            remainder -= whole;
            rule.Turn(whole);
            Refresh();
        }

        public override void EndDrag()
        {
            remainder = 0f;
            if (HasHand && !Solved) Commit();
        }

        void Step(Action turn)
        {
            if (!HasHand || Solved) return;
            turn();
            Refresh();
            Commit();
        }

        /// <summary>손을 뗀 순간에만 판정해, 돌리다가 정답을 스쳐 풀리는 일을 막는다.</summary>
        void Commit()
        {
            Game.PuzzleStates[puzzleId] = rule.Value.ToString(CultureInfo.InvariantCulture);
            if (!rule.IsSolved)
            {
                Game.RequestSave();
                return;
            }
            rule.Set(targetMinutes);
            Refresh();
            Game.PuzzleStates.Remove(puzzleId);
            Game.Say(solvedText);
            Game.Facts.Set(FactId.PuzzleSolved(puzzleId));
            Game.RequestSave();
            NotifyActions();
            NotifyCompleted();
        }

        void Refresh()
        {
            minuteHand.gameObject.SetActive(HasHand);
            Pose(hourHand, minuteHand, rule.Value);
        }

        /// <summary>시계 바늘을 시각에 맞춘다. 사진 속 시계도 같은 함수를 써서 단서와 정답이 어긋나지 않는다.</summary>
        public static void Pose(Transform hour, Transform minute, int minutes)
        {
            hour.localRotation = Quaternion.Euler(0f, 0f, -minutes * 360f / DialMinutes);
            minute.localRotation = Quaternion.Euler(0f, 0f, -(minutes % 60) * 6f);
        }

        /// <summary>화면 위치를 12시 기준 시계 방향 각도로 바꾼다. 중심 근처는 각도가 불안정해 무시한다.</summary>
        bool TryAngle(Camera camera, Vector2 screen, out float angle)
        {
            angle = 0f;
            Ray ray = camera.ScreenPointToRay(screen);
            if (!new Plane(face.forward, face.position).Raycast(ray, out float distance)) return false;
            Vector3 p = face.InverseTransformPoint(ray.GetPoint(distance));
            if (p.x * p.x + p.y * p.y < 0.0009f) return false;
            angle = Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg;
            return true;
        }
    }
}
