using System;
using System.Collections.Generic;
using System.Linq;
using EscapeRoom.Core;
using EscapeRoom.Puzzle;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>재료를 골라 저울 접시의 칸을 채우는 퍼즐. 왼쪽 접시에 올리고 오른쪽에는 처음부터 무거운 것이 있다.</summary>
    public sealed class BalanceStation : FocusStation
    {
        [Serializable]
        public struct Piece
        {
            public string label;
            public int grams;
            public Transform body;
        }

        [SerializeField] string puzzleId;
        [SerializeField] int targetGrams = 11;
        [SerializeField] Piece[] pieces;
        [Tooltip("쉬움에서 미리 올려 두는 재료.")] [SerializeField] int[] easyPieces;
        [SerializeField] Transform beam, leftPan, rightPan;
        [SerializeField] Transform[] slots;
        [SerializeField] float armLength = 1.5f, panDrop = 1.2f, degreesPerGram = 2.4f, maxTilt = 15f;
        [SerializeField, TextArea] string introText, lightText, heavyText, fullText, solvedText;

        BalanceRule rule;
        FocusAction[] actions;
        Vector3[] rest;
        float tilt;

        public string PuzzleId => puzzleId;
        public BalanceRule Rule => rule;
        public IReadOnlyList<Piece> Pieces => pieces;
        public override IReadOnlyList<FocusAction> Actions => Solved ? Array.Empty<FocusAction>() : actions;
        bool Solved => Game != null && Game.Facts.Has(FactId.PuzzleSolved(puzzleId));
        bool Locked(int i) => Game.Difficulty == Difficulty.Easy && easyPieces.Contains(i);

        protected override void OnBound()
        {
            rule = new BalanceRule(pieces.Select(p => p.grams).ToArray(), slots.Length, targetGrams);
            rest = pieces.Select(p => p.body.position).ToArray();
            Game.PuzzleStates.TryGetValue(puzzleId, out string saved);
            rule.Restore(saved);
            if (Game.Difficulty == Difficulty.Easy || Solved)
                foreach (int i in easyPieces) if (!rule.Placed.Contains(i)) { if (rule.IsFull) rule.Restore(""); rule.Toggle(i); }
            if (Solved) SolveAll();
            // 어려움은 무게를 적지 않는다. 저울이 기우는 정도로 알아내야 한다.
            actions = pieces.Select((p, i) => new FocusAction(Game.Difficulty == Difficulty.Hard ? p.label : $"{p.label} {p.grams}g", () => Toggle(i))).ToArray();
            tilt = Tilt;
            Pose();
            for (int i = 0; i < pieces.Length; i++) pieces[i].body.position = Target(i);
        }

        /// <summary>풀린 뒤에 불러오면 정답인 모습으로 둔다.</summary>
        void SolveAll()
        {
            int n = pieces.Length;
            for (int mask = 0; mask < 1 << n; mask++)
            {
                rule.Restore(string.Join(",", Enumerable.Range(0, n).Where(i => (mask >> i & 1) == 1)));
                if (rule.IsSolved) return;
            }
        }

        protected override void OnFocus() => Game.Say(Solved ? solvedText : introText);

        public override void Tap(RaycastHit hit)
        {
            for (int i = 0; i < pieces.Length; i++)
                if (hit.transform.IsChildOf(pieces[i].body)) { Toggle(i); return; }
        }

        public void Toggle(int piece)
        {
            if (Solved || Locked(piece)) return;
            if (!rule.Toggle(piece)) { Game.Say(fullText); return; }
            Game.Cue(rule.Placed.Contains(piece) ? "scale.put" : "scale.take");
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
                if (rule.IsFull || rule.Difference > 0) Game.Say(rule.Difference > 0 ? heavyText : lightText);
            }
            Game.RequestSave();
        }

        float Tilt => Mathf.Clamp(rule.Difference * degreesPerGram, -maxTilt, maxTilt);

        void Update()
        {
            if (rule == null) return;
            tilt = Mathf.Lerp(tilt, Tilt, 1f - Mathf.Exp(-3f * Time.deltaTime));
            Pose();
            for (int i = 0; i < pieces.Length; i++)
            {
                bool placed = rule.Placed.Contains(i);
                float speed = placed && (pieces[i].body.position - Target(i)).sqrMagnitude < 0.01f ? 100f : 6f; // 올라간 뒤에는 접시에 붙어 다닌다.
                pieces[i].body.position = Vector3.MoveTowards(pieces[i].body.position, Target(i), speed * Time.deltaTime);
            }
        }

        void Pose()
        {
            beam.localRotation = Quaternion.Euler(0f, 0f, tilt);
            leftPan.position = beam.TransformPoint(new Vector3(-armLength, 0f, 0f)) + Vector3.down * panDrop;
            rightPan.position = beam.TransformPoint(new Vector3(armLength, 0f, 0f)) + Vector3.down * panDrop;
        }

        Vector3 Target(int i)
        {
            for (int s = 0; s < rule.Placed.Count; s++) if (rule.Placed[s] == i) return slots[s].position;
            return rest[i];
        }
    }
}
