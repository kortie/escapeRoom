using System.Linq;
using EscapeRoom.Core;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>모은 조각이 맞춰지는 액자.</summary>
    public sealed class CollectionFrame : FocusStation
    {
        [SerializeField] string[] itemIds;
        [SerializeField] GameObject[] pieces;
        [SerializeField, TextArea] string emptyText, partText, fullText;

        public int Found => itemIds.Count(i => Game.Facts.Has(FactId.ItemOwned(i)));

        protected override void OnBound()
        {
            Game.Facts.Added += OnFact;
            Refresh();
        }

        void OnDestroy()
        {
            if (Game != null) Game.Facts.Added -= OnFact;
        }

        void OnFact(string fact) { if (fact.StartsWith("item.")) Refresh(); }

        void Refresh()
        {
            for (int i = 0; i < pieces.Length; i++) pieces[i].SetActive(Game.Facts.Has(FactId.ItemOwned(itemIds[i])));
        }

        protected override void OnFocus() => Game.Say(Found == 0 ? emptyText : Found < itemIds.Length ? partText : fullText);
    }
}
