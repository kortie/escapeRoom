using EscapeRoom.Core;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>아이템 하나를 올려놓는 자리. 놓이면 물체가 나타난다.</summary>
    public sealed class ItemSlot : FocusStation
    {
        [SerializeField] string itemId;
        [SerializeField] GameObject placed;
        [SerializeField] string cue;
        [SerializeField, TextArea] string emptyText;
        [SerializeField, TextArea] string placedText;

        public string ItemId => itemId;
        bool Filled => Game.Facts.Has(FactId.ItemUsed(itemId));

        protected override void OnBound() => placed.SetActive(Filled);
        protected override void OnFocus() => Game.Say(Filled ? placedText : emptyText);

        public override bool TryUseItem(string item)
        {
            if (item != itemId || !Game.UseItem(item)) return false;
            placed.SetActive(true);
            if (!string.IsNullOrEmpty(cue)) Game.Cue(cue);
            Game.Say(placedText);
            NotifyCompleted();
            return true;
        }
    }
}
