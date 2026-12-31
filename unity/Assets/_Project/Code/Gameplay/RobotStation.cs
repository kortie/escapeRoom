using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EscapeRoom.Core;
using EscapeRoom.Puzzle;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>명령 카드를 늘어놓아 로봇청소기를 도착 칸까지 보내는 퍼즐. 판의 첫 칸(A1)은 board의 원점이고 북쪽은 +Z다.</summary>
    public sealed class RobotStation : FocusStation
    {
        [Serializable]
        public struct CardSlot
        {
            public GameObject forward, left, right;
            public void Show(RobotCard? card)
            {
                forward.SetActive(card == RobotCard.Forward);
                left.SetActive(card == RobotCard.Left);
                right.SetActive(card == RobotCard.Right);
            }
        }

        [SerializeField] string puzzleId;
        [SerializeField] int width = 4, height = 4, goalX = 2, goalY = 2;
        [Tooltip("x, y를 번갈아 적는다.")] [SerializeField] int[] blocked;
        [SerializeField] string easyCards;
        [SerializeField] Transform board, robot;
        [SerializeField] float cell = 6f;
        [SerializeField] CardSlot[] slots;
        [Tooltip("지나갈 칸을 보여주는 표시. y * 너비 + x 순서다.")] [SerializeField] GameObject[] marks;
        [SerializeField, TextArea] string introText, fullText, emptyText, bumpText, lostText, solvedText;

        RobotRule rule;
        FocusAction[] actions;
        bool running;

        public string PuzzleId => puzzleId;
        public RobotRule Rule => rule;
        public bool Running => running;
        public override IReadOnlyList<FocusAction> Actions => Solved || running ? Array.Empty<FocusAction>() : actions;
        bool Solved => Game != null && Game.Facts.Has(FactId.PuzzleSolved(puzzleId));

        protected override void OnBound()
        {
            var walls = Enumerable.Range(0, blocked.Length / 2).Select(i => (blocked[i * 2], blocked[i * 2 + 1]));
            rule = new RobotRule(width, height, new RobotPose(0, 0, 0), (goalX, goalY), walls, slots.Length);
            Game.PuzzleStates.TryGetValue(puzzleId, out string saved);
            rule.Restore(string.IsNullOrEmpty(saved) && Game.Difficulty == Difficulty.Easy ? easyCards : saved);
            actions = new[]
            {
                new FocusAction("앞으로", () => Add(RobotCard.Forward)), new FocusAction("왼쪽 돌기", () => Add(RobotCard.Left)), new FocusAction("오른쪽 돌기", () => Add(RobotCard.Right)),
                new FocusAction("하나 빼기", RemoveLast), new FocusAction("출발!", Go),
            };
            Pose(Solved ? new RobotPose(goalX, goalY, 1) : rule.Start);
            Refresh();
        }

        protected override void OnFocus() => Game.Say(Solved ? solvedText : introText);
        void OnDisable() => running = false;

        public void Add(RobotCard card)
        {
            if (Solved || running) return;
            if (!rule.Add(card)) { Game.Say(fullText); return; }
            Changed("card.put");
        }

        public void RemoveLast()
        {
            if (Solved || running || !rule.RemoveLast()) return;
            Changed("card.take");
        }

        void Changed(string cue)
        {
            Game.Cue(cue);
            Game.PuzzleStates[puzzleId] = rule.Capture();
            Refresh();
            Game.RequestSave();
        }

        void Refresh()
        {
            for (int i = 0; i < slots.Length; i++) slots[i].Show(!Solved && i < rule.Cards.Count ? rule.Cards[i] : (RobotCard?)null);
            var seen = new HashSet<int>();
            // 어려움은 어디로 갈지 미리 보여주지 않는다.
            if (!Solved && Game.Difficulty != Difficulty.Hard) foreach (RobotPose p in rule.Run(out _, out _)) seen.Add(p.Y * width + p.X);
            for (int i = 0; i < marks.Length; i++) marks[i].SetActive(seen.Contains(i));
        }

        public void Go()
        {
            if (Solved || running) return;
            if (rule.Cards.Count == 0) { Game.Say(emptyText); return; }
            StartCoroutine(Drive());
        }

        IEnumerator Drive()
        {
            running = true;
            NotifyActions();
            Game.Cue("robot.start");
            List<RobotPose> path = rule.Run(out bool arrived, out bool bumped);
            for (int i = 1; i < path.Count; i++) yield return Move(At(path[i - 1]), Facing(path[i - 1]), At(path[i]), Facing(path[i]), path[i].X == path[i - 1].X && path[i].Y == path[i - 1].Y ? 0.35f : 0.75f);
            running = false;
            if (arrived)
            {
                Game.PuzzleStates.Remove(puzzleId);
                Game.Say(solvedText);
                Game.Facts.Set(FactId.PuzzleSolved(puzzleId));
                Refresh();
                NotifyActions();
                NotifyCompleted();
                Game.RequestSave();
                yield break;
            }
            running = true;
            RobotPose last = path[path.Count - 1];
            if (bumped)
            {
                Vector3 nose = At(last) + Facing(last) * Vector3.forward * (cell * 0.22f);
                yield return Move(At(last), Facing(last), nose, Facing(last), 0.25f);
                Game.Cue("robot.bump");
                Game.Say(bumpText);
                for (float t = 0f; t < 0.6f; t += Time.deltaTime)
                {
                    robot.localRotation = Facing(last) * Quaternion.Euler(0f, 0f, 7f * Mathf.Sin(t * 30f) * (1f - t / 0.6f));
                    yield return null;
                }
            }
            else { Game.Cue("robot.lost"); Game.Say(lostText); }
            yield return new WaitForSeconds(0.5f);
            yield return Move(robot.localPosition, robot.localRotation, At(rule.Start), Facing(rule.Start), 1.2f);
            running = false;
            NotifyActions();
        }

        IEnumerator Move(Vector3 from, Quaternion turn, Vector3 to, Quaternion end, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                robot.localPosition = Vector3.Lerp(from, to, k);
                robot.localRotation = Quaternion.Slerp(turn, end, k);
                yield return null;
            }
            robot.localPosition = to;
            robot.localRotation = end;
        }

        void Pose(RobotPose p)
        {
            robot.localPosition = At(p);
            robot.localRotation = Facing(p);
        }

        /// <summary>로봇은 board의 자식이다.</summary>
        Vector3 At(RobotPose p) => new Vector3(p.X * cell, 0f, p.Y * cell);
        static Quaternion Facing(RobotPose p) => Quaternion.Euler(0f, p.Heading * 90f, 0f);
    }
}
