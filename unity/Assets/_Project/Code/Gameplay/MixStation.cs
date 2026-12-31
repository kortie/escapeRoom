using System;
using System.Collections.Generic;
using System.Linq;
using EscapeRoom.Core;
using EscapeRoom.Puzzle;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>재료를 한 방울씩 넣고 섞는 퍼즐. 가방의 재료를 먼저 꽂아야 쓸 수 있다.</summary>
    public sealed class MixStation : FocusStation
    {
        [Serializable]
        public struct Ingredient
        {
            public string label;
            [Tooltip("가방에서 꺼내 꽂는 재료. 비우면 처음부터 있다.")] public string itemId;
            public Transform body;
            public GameObject filled;
            [Tooltip("넣은 만큼 차례로 켜지는 표시.")] public GameObject[] drops;
        }

        [SerializeField] string puzzleId;
        [SerializeField] Ingredient[] ingredients;
        [SerializeField] int[] answer;
        [SerializeField] Transform liquid;
        [SerializeField] float fullHeight = 1f;
        [Tooltip("실패하면 나오는 우스운 거품.")] [SerializeField] ParticleSystem fizz;
        [Tooltip("쉬움에서만 보이는 비율 그림.")] [SerializeField] GameObject easyPicture;
        [SerializeField, TextArea] string missingText, introText, fullText, fewText, solvedText;
        [SerializeField, TextArea] string[] wrongTexts;

        MixRule rule;
        FocusAction[] actions;
        int failures;

        public string PuzzleId => puzzleId;
        public MixRule Rule => rule;
        public override IReadOnlyList<FocusAction> Actions => Solved || !Ready ? Array.Empty<FocusAction>() : actions;
        bool Solved => Game != null && Game.Facts.Has(FactId.PuzzleSolved(puzzleId));
        bool Has(Ingredient i) => string.IsNullOrEmpty(i.itemId) || Game.Facts.Has(FactId.ItemUsed(i.itemId));
        bool Ready => ingredients.All(Has);

        protected override void OnBound()
        {
            rule = new MixRule(answer);
            Game.PuzzleStates.TryGetValue(puzzleId, out string saved);
            rule.Restore(Solved ? string.Join(",", answer) : saved);
            actions = ingredients.Select((x, i) => new FocusAction(x.label, () => Add(i))).Concat(new[] { new FocusAction("비우기", Clear), new FocusAction("섞기!", Mix) }).ToArray();
            easyPicture.SetActive(Game.Difficulty == Difficulty.Easy);
            Refresh();
            liquid.localScale = Level;
        }

        protected override void OnFocus() => Game.Say(Solved ? solvedText : Ready ? introText : missingText);

        public override bool TryUseItem(string item)
        {
            if (!ingredients.Any(i => i.itemId == item) || !Game.UseItem(item)) return false;
            Game.Cue("mix.insert");
            Refresh();
            Game.Say(Ready ? introText : missingText);
            NotifyActions();
            return true;
        }

        public override void Tap(RaycastHit hit)
        {
            for (int i = 0; i < ingredients.Length; i++)
                if (hit.transform.IsChildOf(ingredients[i].body)) { Add(i); return; }
        }

        public void Add(int ingredient)
        {
            if (Solved || !Ready) return;
            if (!rule.Add(ingredient)) { Game.Say(fullText); return; }
            Changed("mix.drop");
        }

        public void Clear()
        {
            if (Solved || rule.Total == 0) return;
            rule.Clear();
            Changed("mix.pour");
        }

        void Changed(string cue)
        {
            Game.Cue(cue);
            Game.PuzzleStates[puzzleId] = rule.Capture();
            Refresh();
            Game.RequestSave();
        }

        public void Mix()
        {
            if (Solved || !Ready) return;
            MixResult result = rule.Mix();
            if (result == MixResult.TooFew) { Game.Say(fewText); return; }
            if (result == MixResult.WrongRatio)
            {
                fizz.Play();
                Game.Say(wrongTexts[failures++ % wrongTexts.Length]);
                rule.Clear();
                Changed("mix.fail");
                return;
            }
            Game.PuzzleStates.Remove(puzzleId);
            Game.Say(solvedText);
            Game.Facts.Set(FactId.PuzzleSolved(puzzleId));
            NotifyActions();
            NotifyCompleted();
            Game.RequestSave();
        }

        void Refresh()
        {
            for (int i = 0; i < ingredients.Length; i++)
            {
                ingredients[i].filled.SetActive(Has(ingredients[i]));
                // 어려움은 몇 방울 넣었는지 스스로 세어야 한다.
                for (int d = 0; d < ingredients[i].drops.Length; d++) ingredients[i].drops[d].SetActive(!Solved && Game.Difficulty != Difficulty.Hard && d < rule.Drops[i]);
            }
        }

        Vector3 Level => new Vector3(1f, Mathf.Max(0.02f, fullHeight * rule.Total / rule.Capacity), 1f);

        void Update()
        {
            if (rule != null) liquid.localScale = Vector3.MoveTowards(liquid.localScale, Level, Time.deltaTime * 0.8f);
        }
    }
}
