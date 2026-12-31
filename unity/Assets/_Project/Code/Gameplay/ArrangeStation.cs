using System;
using System.Collections.Generic;
using System.Linq;
using EscapeRoom.Core;
using EscapeRoom.Puzzle;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>한 줄로 선 물건을 두 개씩 눌러 자리를 바꾸는 퍼즐.</summary>
    public sealed class ArrangeStation : FocusStation
    {
        [Serializable]
        public struct Piece
        {
            public string id;
            public string label;
            public Transform body;
        }

        [SerializeField] string puzzleId;
        [Tooltip("처음 놓인 순서대로 왼쪽부터 적는다.")] [SerializeField] Piece[] pieces;
        [SerializeField] string[] answer;
        [SerializeField] float lift = 0.35f, speed = 3.5f;
        [SerializeField, TextArea] string introText, pickText, swapText, lockedText, solvedText;

        ArrangeRule rule;
        FocusAction[] actions;
        Vector3[] places;
        string held;

        public string PuzzleId => puzzleId;
        public IReadOnlyList<string> Order => rule.Order;
        public IReadOnlyList<string> Answer => answer;
        public override IReadOnlyList<FocusAction> Actions => Solved ? Array.Empty<FocusAction>() : actions;
        bool Solved => Game != null && Game.Facts.Has(FactId.PuzzleSolved(puzzleId));

        protected override void OnBound()
        {
            rule = new ArrangeRule(answer, pieces.Select(p => p.id).ToArray());
            places = pieces.Select(p => p.body.localPosition).ToArray();
            Game.PuzzleStates.TryGetValue(puzzleId, out string saved);
            rule.Restore(saved);
            if (Solved) rule.FixAll();
            else if (Game.Difficulty == Difficulty.Easy) rule.Fix(0);
            actions = pieces.Select(p => new FocusAction(p.label, () => Pick(p.id))).ToArray();
            foreach (Piece p in pieces) p.body.localPosition = Target(p.id);
        }

        protected override void OnFocus() => Game.Say(Solved ? solvedText : introText);
        void OnDisable() => held = null;

        public override void Tap(RaycastHit hit)
        {
            foreach (Piece p in pieces)
                if (hit.transform.IsChildOf(p.body)) { Pick(p.id); return; }
        }

        /// <summary>하나를 고르고 다른 하나를 고르면 자리를 바꾼다. 같은 것을 다시 고르면 내려놓는다.</summary>
        public void Pick(string id)
        {
            if (Solved) return;
            if (Game.Difficulty == Difficulty.Easy && id == answer[0]) { Game.Say(lockedText); return; }
            Game.Cue("jar.slide");
            if (held == null) { held = id; Game.Say(pickText); return; }
            if (held == id) { held = null; return; }
            rule.Swap(held, id);
            held = null;
            if (rule.IsSolved)
            {
                Game.PuzzleStates.Remove(puzzleId);
                Game.Say(solvedText);
                Game.Facts.Set(FactId.PuzzleSolved(puzzleId));
                NotifyActions();
                NotifyCompleted();
            }
            else
            {
                Game.PuzzleStates[puzzleId] = rule.Capture();
                Game.Say(swapText);
            }
            Game.RequestSave();
        }

        void Update()
        {
            if (rule == null) return;
            foreach (Piece p in pieces) p.body.localPosition = Vector3.MoveTowards(p.body.localPosition, Target(p.id), speed * Time.deltaTime);
        }

        Vector3 Target(string id)
        {
            for (int i = 0; i < places.Length; i++) if (rule.Order[i] == id) return places[i] + (held == id ? Vector3.up * lift : Vector3.zero);
            return Vector3.zero;
        }
    }
}
