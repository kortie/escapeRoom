using EscapeRoom.Core;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>사실이나 순한 모드에 따라 물체를 보이거나 숨긴다.</summary>
    public sealed class FactShow : MonoBehaviour, IGameBound
    {
        [Tooltip("비우면 늘 조건이 맞은 것으로 본다.")] [SerializeField] string fact;
        [SerializeField] bool onlyGentle;
        [Tooltip("조건이 맞을 때 숨긴다.")] [SerializeField] bool hide;
        [SerializeField] GameObject target;

        GameContext game;

        public void Bind(GameContext context)
        {
            game = context;
            game.Facts.Added += OnFact;
            game.GentleChanged += OnGentle;
            Refresh();
        }

        void OnDestroy()
        {
            if (game == null) return;
            game.Facts.Added -= OnFact;
            game.GentleChanged -= OnGentle;
        }

        void OnFact(string added) { if (added == fact) Refresh(); }
        void OnGentle(bool _) => Refresh();
        void Refresh() => target.SetActive(((string.IsNullOrEmpty(fact) || game.Facts.Has(fact)) && (!onlyGentle || game.Gentle)) != hide);
    }
}
