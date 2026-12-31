using System;
using System.Collections.Generic;
using System.Linq;
using EscapeRoom.Core;
using EscapeRoom.Puzzle;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>숫자 바퀴를 돌려 번호를 맞추는 자물쇠. 바퀴는 지역 X축으로 돌고 숫자마다 36도다.</summary>
    public sealed class CodeStation : FocusStation
    {
        [SerializeField] string puzzleId;
        [Tooltip("이 사실이 있어야 돌릴 수 있다.")] [SerializeField] string requiredFact;
        [SerializeField] int[] answer;
        [SerializeField] Transform[] wheels;
        [SerializeField] Transform lever;
        [SerializeField, TextArea] string blockedText, introText, wrongText, solvedText;

        CodeRule rule;
        FocusAction[] actions;
        float[] shown;
        float pull = 1f;

        public string PuzzleId => puzzleId;
        public IReadOnlyList<int> Answer => answer;
        public IReadOnlyList<int> Value => rule.Value;
        public override IReadOnlyList<FocusAction> Actions => Ready && !Solved ? actions : Array.Empty<FocusAction>();
        bool Solved => Game.Facts.Has(FactId.PuzzleSolved(puzzleId));
        bool Ready => string.IsNullOrEmpty(requiredFact) || Game.Facts.Has(requiredFact);

        protected override void OnBound()
        {
            rule = new CodeRule(answer);
            Game.PuzzleStates.TryGetValue(puzzleId, out string saved);
            rule.Restore(saved);
            if (Solved) rule.RevealAll();
            else if (Game.Difficulty == Difficulty.Easy) rule.Reveal(0);
            shown = rule.Value.Select(v => v * 36f).ToArray();
            string[] names = { "첫째", "둘째", "셋째", "넷째", "다섯째" };
            actions = answer.Select((_, i) => new FocusAction(names[i] + " +1", () => Turn(i))).Append(new FocusAction("열기", Confirm)).ToArray();
        }

        protected override void OnFocus() => Game.Say(Solved ? solvedText : Ready ? introText : blockedText);

        public override void Tap(RaycastHit hit)
        {
            for (int i = 0; i < wheels.Length; i++)
                if (hit.transform.IsChildOf(wheels[i])) { Turn(i); return; }
            if (hit.transform.IsChildOf(lever)) Confirm();
        }

        public void Turn(int digit)
        {
            if (Solved || !Ready || (digit == 0 && Game.Difficulty == Difficulty.Easy)) return;
            rule.Turn(digit, 1);
            Game.Cue("dial.tick");
            Game.PuzzleStates[puzzleId] = rule.Capture();
            Game.RequestSave();
        }

        public void Confirm()
        {
            if (Solved || !Ready) return;
            pull = 0f;
            if (!rule.IsSolved) { Game.Cue("lever.stuck"); Game.Say(wrongText); return; }
            Game.PuzzleStates.Remove(puzzleId);
            Game.Say(solvedText);
            Game.Facts.Set(FactId.PuzzleSolved(puzzleId));
            Game.RequestSave();
            NotifyActions();
            NotifyCompleted();
        }

        void Update()
        {
            if (rule == null) return;
            for (int i = 0; i < wheels.Length; i++)
            {
                shown[i] = Mathf.MoveTowardsAngle(shown[i], rule.Value[i] * 36f, 180f * Time.deltaTime);
                wheels[i].localRotation = Quaternion.Euler(-shown[i], 0f, 0f);
            }
            pull = Mathf.MoveTowards(pull, 1f, Time.deltaTime * 2f);
            lever.localRotation = Quaternion.Euler(35f * Mathf.Sin(pull * Mathf.PI), 0f, 0f);
        }
    }
}
