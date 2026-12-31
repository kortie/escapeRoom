using System;
using System.Collections.Generic;
using System.Globalization;
using EscapeRoom.Core;
using EscapeRoom.Puzzle;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>손잡이를 꽂고 돌려 시계의 마지막 1분을 흐르게 한다. 어렵지 않고, 돌리는 만큼 바늘이 움직인다.</summary>
    public sealed class CrankStation : FocusStation
    {
        [SerializeField] string puzzleId, crankItemId;
        [SerializeField] Transform crank;
        [SerializeField] Transform hourHand, minuteHand;
        [SerializeField, Min(90f)] float totalDegrees = 720f;
        [SerializeField, TextArea] string missingText, pickText, insertedText, solvedText;

        CrankRule rule;
        FocusAction[] actions;
        float handle, goal, clicked;

        public string PuzzleId => puzzleId;
        public string CrankItemId => crankItemId;
        public float Progress => rule.Progress;
        bool Solved => Game.Facts.Has(FactId.PuzzleSolved(puzzleId));
        bool HasCrank => Game.Facts.Has(FactId.ItemUsed(crankItemId));
        public override IReadOnlyList<FocusAction> Actions => HasCrank && !Solved ? actions : Array.Empty<FocusAction>();

        protected override void OnBound()
        {
            rule = new CrankRule(totalDegrees);
            Game.PuzzleStates.TryGetValue(puzzleId, out string saved);
            if (Solved) rule.SetProgress(1f);
            else if (float.TryParse(saved, NumberStyles.Float, CultureInfo.InvariantCulture, out float p)) rule.SetProgress(Mathf.Min(p, 0.99f));
            handle = goal = rule.Turned;
            actions = new[] { new FocusAction("돌리기", () => goal = Mathf.Max(goal, handle) + 120f) };
            Refresh();
        }

        protected override void OnFocus() => Game.Say(Solved ? solvedText : HasCrank ? insertedText : missingText);

        public override void Tap(RaycastHit hit)
        {
            if (!HasCrank) Game.Say(Game.Owns(crankItemId) ? pickText : missingText);
        }

        public override bool TryUseItem(string itemId)
        {
            if (itemId != crankItemId || HasCrank || !Game.UseItem(itemId)) return false;
            Game.Cue("crank.insert");
            Game.Say(insertedText);
            Refresh();
            NotifyActions();
            return true;
        }

        public override void Drag(Camera camera, Vector2 from, Vector2 to)
        {
            if (!HasCrank || Solved) return;
            Vector2 center = camera.WorldToScreenPoint(crank.position);
            Vector2 a = from - center, b = to - center;
            if (a.sqrMagnitude < 100f || b.sqrMagnitude < 100f) return;
            goal = handle; // 손으로 돌리기 시작하면 버튼의 남은 움직임은 멈춘다.
            Advance(-Vector2.SignedAngle(a, b));
        }

        void Update()
        {
            if (rule == null || Solved || handle >= goal) return;
            Advance(Mathf.Min(goal - handle, 150f * Time.deltaTime));
        }

        void OnDisable() => goal = handle;

        void Advance(float degrees)
        {
            handle += rule.Turn(degrees);
            if (handle - clicked >= 30f) { clicked = handle; Game.Cue("crank.click"); }
            Refresh();
            if (!rule.IsSolved)
            {
                Game.PuzzleStates[puzzleId] = rule.Progress.ToString(CultureInfo.InvariantCulture);
                return;
            }
            Game.PuzzleStates.Remove(puzzleId);
            Game.Say(solvedText);
            Game.Facts.Set(FactId.PuzzleSolved(puzzleId));
            Game.RequestSave();
            NotifyActions();
            NotifyCompleted();
        }

        void Refresh()
        {
            crank.gameObject.SetActive(HasCrank);
            crank.localRotation = Quaternion.Euler(0f, 0f, -handle);
            float minutes = 719f + rule.Progress;
            hourHand.localRotation = Quaternion.Euler(0f, 0f, -minutes * 0.5f);
            minuteHand.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Repeat(minutes, 60f) * 6f);
        }
    }
}
