using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EscapeRoom.Core;
using EscapeRoom.Puzzle;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>물체를 정해진 순서로 고르는 퍼즐. 맵 1의 책장에 쓴다.</summary>
    public sealed class SequenceStation : FocusStation
    {
        [Serializable]
        public struct Piece
        {
            public string id;
            public string label;
            public Transform body;
        }

        [SerializeField] string puzzleId;
        [SerializeField] Piece[] pieces;
        [SerializeField] string[] answer;
        [SerializeField] Vector3 chosenOffset = new Vector3(0f, 0f, -0.08f);
        [SerializeField, TextArea] string introText;
        [SerializeField, TextArea] string wrongText;
        [SerializeField, TextArea] string solvedText;

        SequenceRule rule;
        Vector3[] rest;
        bool resetting;

        public string PuzzleId => puzzleId;
        public IReadOnlyList<Piece> Pieces => pieces;
        public IReadOnlyList<string> Answer => answer;
        public IReadOnlyList<string> Chosen => rule.Chosen;

        protected override void OnBound()
        {
            rule = new SequenceRule(answer);
            rest = pieces.Select(p => p.body.localPosition).ToArray();
            Game.PuzzleStates.TryGetValue(puzzleId, out string saved);
            rule.Restore(saved, Game.Facts.Has(FactId.PuzzleSolved(puzzleId)));
            StartEasy();
            for (int i = 0; i < pieces.Length; i++) pieces[i].body.localPosition = Target(i);
        }

        /// <summary>쉬움에서는 첫 번째가 늘 골라져 있다.</summary>
        void StartEasy()
        {
            if (Game.Difficulty == Difficulty.Easy && !rule.IsSolved && !rule.Chosen.Contains(answer[0])) rule.Restore(answer[0], false);
        }

        void OnDisable() => resetting = false;

        protected override void OnFocus() => Game.Say(rule.IsSolved ? solvedText : introText);

        public override void Tap(RaycastHit hit)
        {
            foreach (Piece p in pieces)
                if (hit.transform.IsChildOf(p.body)) { Choose(p.id); return; }
        }

        public void Choose(string id)
        {
            if (resetting || (Game.Difficulty == Difficulty.Easy && id == answer[0])) return;
            SequenceResult result = rule.Choose(id);
            if (result == SequenceResult.Ignored) return;
            if (result == SequenceResult.Wrong)
            {
                Game.Say(wrongText);
                StartEasy();
                StartCoroutine(ShowWrong(id));
            }
            if (result == SequenceResult.Solved)
            {
                Game.PuzzleStates.Remove(puzzleId);
                Game.Say(solvedText);
                Game.Facts.Set(FactId.PuzzleSolved(puzzleId));
                NotifyCompleted();
            }
            else
            {
                Game.Cue(result == SequenceResult.Wrong ? "book.back" : "book.pull");
                Game.PuzzleStates[puzzleId] = rule.Capture();
            }
            Game.RequestSave();
        }

        /// <summary>마지막 책도 나온 것을 보여준 뒤 모두 되돌린다.</summary>
        IEnumerator ShowWrong(string last)
        {
            resetting = true;
            int i = Array.FindIndex(pieces, p => p.id == last);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                pieces[i].body.localPosition = Vector3.Lerp(rest[i], rest[i] + chosenOffset, t / 0.25f);
                yield return null;
            }
            resetting = false;
        }

        void Update()
        {
            if (rule == null || resetting) return;
            for (int i = 0; i < pieces.Length; i++)
                pieces[i].body.localPosition = Vector3.MoveTowards(pieces[i].body.localPosition, Target(i), 0.4f * Time.deltaTime);
        }

        Vector3 Target(int i) => rest[i] + (rule.Chosen.Contains(pieces[i].id) ? chosenOffset : Vector3.zero);
    }
}
