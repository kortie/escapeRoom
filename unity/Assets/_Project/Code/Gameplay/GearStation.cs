using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EscapeRoom.Core;
using EscapeRoom.Puzzle;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>톱니바퀴를 골라 빈 축에 끼우는 퍼즐. 축은 지역 좌표 +X 방향으로 한 줄이다.</summary>
    public sealed class GearStation : FocusStation
    {
        [Serializable]
        public struct Gear
        {
            public int teeth;
            public string label;
            public Transform body;
        }

        const float Speed = 60f;

        [SerializeField] string puzzleId;
        [SerializeField] int driverTeeth = 12, ratio = 3;
        [SerializeField] int[] spacing;
        [SerializeField] Transform driver;
        [SerializeField] Transform[] axles;
        [SerializeField] Gear[] gears;
        [SerializeField, TextArea] string introText, bigText, smallText, fitText, solvedText;

        GearTrainRule rule;
        Vector3[] rest;
        Quaternion[] restTurn;
        FocusAction[] actions;
        float angle;
        int rejected = -1;

        public string PuzzleId => puzzleId;
        public IReadOnlyList<int> Placed => rule.Placed;
        public override IReadOnlyList<FocusAction> Actions => Solved ? Array.Empty<FocusAction>() : actions;
        bool Solved => Game != null && Game.Facts.Has(FactId.PuzzleSolved(puzzleId));

        protected override void OnBound()
        {
            rule = new GearTrainRule(driverTeeth, spacing, ratio);
            rest = gears.Select(g => g.body.localPosition).ToArray();
            restTurn = gears.Select(g => g.body.localRotation).ToArray();
            Game.PuzzleStates.TryGetValue(puzzleId, out string saved);
            if (Solved) saved = string.Join(",", spacing.Select((_, i) => AnswerAt(i)));
            else if (string.IsNullOrEmpty(saved) && Game.Difficulty == Difficulty.Easy) saved = AnswerAt(0).ToString();
            rule.Restore(saved);
            actions = gears.Select(g => new FocusAction(g.label, () => Toggle(g.teeth))).ToArray();
            for (int i = 0; i < gears.Length; i++) Snap(i);
        }

        int AnswerAt(int slot)
        {
            int teeth = driverTeeth;
            for (int i = 0; i <= slot; i++) teeth = spacing[i] - teeth;
            return teeth;
        }

        protected override void OnFocus() => Game.Say(Solved ? solvedText : introText);

        public override void Tap(RaycastHit hit)
        {
            foreach (Gear g in gears)
                if (hit.transform.IsChildOf(g.body)) { Toggle(g.teeth); return; }
        }

        /// <summary>쟁반의 바퀴는 끼우고, 끼운 바퀴는 뺀다.</summary>
        public void Toggle(int teeth)
        {
            if (Solved || rejected >= 0) return;
            if (rule.Remove(teeth)) Game.Cue("gear.out");
            else
            {
                GearFit fit = rule.Place(teeth);
                if (fit == GearFit.NoRoom) return;
                Game.Cue(fit == GearFit.TooBig ? "gear.clash" : "gear.in");
                if (fit == GearFit.TooBig) StartCoroutine(Reject(Array.FindIndex(gears, g => g.teeth == teeth)));
                if (!rule.IsSolved) Game.Say(fit == GearFit.TooBig ? bigText : fit == GearFit.TooSmall ? smallText : fitText);
            }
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

        /// <summary>축까지 가져갔다가 걸려서 돌아오는 모습을 보여준다.</summary>
        IEnumerator Reject(int index)
        {
            rejected = index;
            yield return new WaitForSeconds(0.7f);
            rejected = -1;
        }

        void OnDisable() => rejected = -1;

        void Update()
        {
            if (rule == null) return;
            if (Solved) angle += Speed * Time.deltaTime;
            for (int i = 0; i < gears.Length; i++)
            {
                Transform b = gears[i].body;
                b.localPosition = Vector3.MoveTowards(b.localPosition, Target(i), 1.2f * Time.deltaTime);
                b.localRotation = Turn(i);
            }
            driver.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        void Snap(int i)
        {
            gears[i].body.localPosition = Target(i);
            gears[i].body.localRotation = Turn(i);
        }

        Vector3 Target(int i)
        {
            if (i == rejected) return axles[rule.Placed.Count].localPosition + new Vector3(0f, 0f, -0.06f);
            int slot = SlotOf(i);
            return slot < 0 ? rest[i] : axles[slot].localPosition;
        }

        int SlotOf(int i)
        {
            for (int s = 0; s < rule.Placed.Count; s++) if (rule.Placed[s] == gears[i].teeth) return s;
            return -1;
        }

        /// <summary>앞 바퀴의 톱니가 뒤 바퀴의 골에 들어가도록 각도를 맞춘다. 톱니 하나의 중심이 각도 0이다.</summary>
        Quaternion Turn(int i)
        {
            int slot = SlotOf(i);
            if (slot < 0) return restTurn[i];
            float turn = angle;
            int teeth = driverTeeth;
            for (int s = 0; s <= slot; s++)
            {
                float phase = Mathf.Repeat(-turn * teeth / 360f, 1f); // 앞 바퀴가 맞닿는 곳(0도)에서 톱니의 어디쯤인지
                int next = rule.Placed[s];
                turn = 180f - (0.5f - phase) * 360f / next;
                teeth = next;
            }
            return Quaternion.Euler(0f, 0f, turn);
        }
    }
}
