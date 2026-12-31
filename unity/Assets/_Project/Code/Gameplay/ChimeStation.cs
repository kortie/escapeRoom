using System;
using System.Collections.Generic;
using System.Linq;
using EscapeRoom.Core;
using EscapeRoom.Puzzle;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>풍경을 울려 가락을 따라 하는 퍼즐. 음의 순서만 맞으면 빠르기는 상관없다.</summary>
    public sealed class ChimeStation : FocusStation
    {
        [Serializable]
        public struct Chime
        {
            public string note;
            public string label;
            public Transform body;
            [Tooltip("쉬움에서 다음에 칠 풍경을 알려주는 빛.")] public GameObject glow;
        }

        [SerializeField] string puzzleId;
        [SerializeField] Chime[] chimes;
        [SerializeField] string[] song;
        [SerializeField] SongBird bird;
        [SerializeField, TextArea] string introText, wrongText, solvedText;

        MelodyRule rule;
        FocusAction[] actions;
        float[] swing;
        int misses;

        public string PuzzleId => puzzleId;
        public IReadOnlyList<Chime> Chimes => chimes;
        public IReadOnlyList<string> Song => song;
        public override IReadOnlyList<FocusAction> Actions => actions;
        bool Solved => Game.Facts.Has(FactId.PuzzleSolved(puzzleId));

        protected override void OnBound()
        {
            rule = new MelodyRule(song);
            if (Solved) rule.SetSolved();
            swing = chimes.Select(_ => 9f).ToArray();
            actions = chimes.Select(c => new FocusAction(c.label, () => Ring(c.note))).Append(new FocusAction("새 노래", () => bird.Interact())).ToArray();
            Guide();
        }

        protected override void OnFocus() => Game.Say(Solved ? solvedText : introText);

        public override void Tap(RaycastHit hit)
        {
            foreach (Chime c in chimes)
                if (hit.transform.IsChildOf(c.body)) { Ring(c.note); return; }
            if (hit.transform.IsChildOf(bird.transform)) bird.Interact();
        }

        public void Ring(string note)
        {
            if (bird.Singing) bird.Stop();
            int i = Array.FindIndex(chimes, c => c.note == note);
            if (i < 0) return;
            swing[i] = 0f;
            Game.Cue("chime." + note);
            if (Solved) return;
            if (rule.Play(note))
            {
                Guide();
                Game.Say(solvedText);
                Game.Facts.Set(FactId.PuzzleSolved(puzzleId));
                Game.RequestSave();
                NotifyCompleted();
                return;
            }
            misses = rule.Matched > 0 ? misses : misses + 1;
            if (misses >= rule.Length) { misses = 0; Game.Say(wrongText); }
            Guide();
        }

        void Guide()
        {
            string next = Game.Difficulty == Difficulty.Easy ? rule.Next : null;
            foreach (Chime c in chimes) c.glow.SetActive(c.note == next);
        }

        void Update()
        {
            if (swing == null) return;
            for (int i = 0; i < chimes.Length; i++)
            {
                swing[i] += Time.deltaTime;
                float breeze = 1.2f * Mathf.Sin(Time.time * 0.9f + i * 1.7f);
                chimes[i].body.localRotation = Quaternion.Euler(14f * Mathf.Exp(-swing[i] * 1.3f) * Mathf.Sin(swing[i] * 7f), 0f, breeze);
            }
        }
    }
}
