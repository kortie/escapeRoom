using System;
using System.Collections.Generic;
using System.Linq;
using EscapeRoom.Core;
using EscapeRoom.Puzzle;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>거울을 45도씩 돌려 햇빛을 목표까지 보내는 퍼즐. 격자 (0,0)은 이 물체의 원점이고 +Y는 지역 +Z다.</summary>
    public sealed class MirrorStation : FocusStation
    {
        [Serializable]
        public struct Mirror
        {
            public string label;
            public int x, y, start;
            public Transform body;
        }

        [SerializeField] string puzzleId;
        [SerializeField] Mirror[] mirrors;
        [SerializeField] int sourceX, sourceY, heading, goalX, goalY;
        [Tooltip("쉬움에서 맞춰 두는 첫 거울의 방향.")] [SerializeField] int easyTurn;
        [SerializeField] int[] answer;
        [SerializeField] float cell = 3f, beamHeight = 1.4f;
        [Tooltip("길이 1m인 빛줄기. 지역 +Z로 뻗는다.")] [SerializeField] Transform[] beams;
        [SerializeField, TextArea] string introText, turnText, solvedText;

        MirrorRule rule;
        FocusAction[] actions;
        float[] shown;

        public string PuzzleId => puzzleId;
        public MirrorRule Rule => rule;
        public IReadOnlyList<int> Answer => answer;
        public override IReadOnlyList<FocusAction> Actions => Solved ? Array.Empty<FocusAction>() : actions;
        bool Solved => Game != null && Game.Facts.Has(FactId.PuzzleSolved(puzzleId));

        protected override void OnBound()
        {
            rule = new MirrorRule(mirrors.Select(m => (m.x, m.y)).ToArray(), (sourceX, sourceY), heading, (goalX, goalY), mirrors.Select(m => m.start).ToArray());
            Game.PuzzleStates.TryGetValue(puzzleId, out string saved);
            rule.Restore(saved);
            if (Solved) for (int i = 0; i < answer.Length; i++) rule.Set(i, answer[i]);
            else if (Game.Difficulty == Difficulty.Easy) rule.Set(0, easyTurn);
            shown = rule.Turn.Select(t => t * 45f).ToArray();
            actions = mirrors.Select((m, i) => new FocusAction(m.label, () => Turn(i))).ToArray();
            ShowBeams();
        }

        protected override void OnFocus() => Game.Say(Solved ? solvedText : introText);

        public override void Tap(RaycastHit hit)
        {
            // 숟가락뿐 아니라 숟가락이 꽂힌 화분을 눌러도 돈다.
            for (int i = 0; i < mirrors.Length; i++)
                if (hit.transform.IsChildOf(mirrors[i].body.parent)) { Turn(i); return; }
        }

        public void Turn(int mirror)
        {
            if (Solved || (mirror == 0 && Game.Difficulty == Difficulty.Easy)) return;
            rule.Rotate(mirror);
            Game.Cue("mirror.turn");
            ShowBeams();
            if (rule.IsSolved)
            {
                Game.PuzzleStates.Remove(puzzleId);
                Game.Say(solvedText);
                Game.Facts.Set(FactId.PuzzleSolved(puzzleId));
                NotifyActions();
                NotifyCompleted();
            }
            else Game.PuzzleStates[puzzleId] = rule.Capture();
            Game.RequestSave();
        }

        void ShowBeams()
        {
            List<(int x, int y)> path = rule.Trace(out _);
            for (int i = 0; i < beams.Length; i++)
            {
                beams[i].gameObject.SetActive(i + 1 < path.Count);
                if (i + 1 >= path.Count) continue;
                Vector3 a = At(path[i]), b = At(path[i + 1]);
                beams[i].localPosition = a;
                beams[i].localRotation = Quaternion.LookRotation(b - a);
                beams[i].localScale = new Vector3(1f, 1f, (b - a).magnitude);
            }
        }

        void Update()
        {
            if (rule == null) return;
            for (int i = 0; i < mirrors.Length; i++)
            {
                shown[i] = Mathf.MoveTowardsAngle(shown[i], rule.Turn[i] * 45f, 240f * Time.deltaTime);
                mirrors[i].body.localRotation = Quaternion.Euler(0f, shown[i], 0f);
            }
        }

        Vector3 At((int x, int y) p) => new Vector3(p.x * cell, beamHeight, p.y * cell);
    }
}
