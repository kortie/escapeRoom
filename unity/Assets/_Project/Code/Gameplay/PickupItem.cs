using EscapeRoom.Core;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>주울 수 있는 아이템. 조건 사실이 생기기 전에는 보이지 않는다.</summary>
    public sealed class PickupItem : Interactable
    {
        [SerializeField] string itemId;
        [SerializeField] string requiredFact;
        [SerializeField] GameObject visual;
        [SerializeField, TextArea] string pickupText;

        public string ItemId => itemId;
        public override bool Available => base.Available && visual.activeInHierarchy;

        protected override void OnBound()
        {
            Game.Facts.Added += OnFact;
            Refresh();
        }

        void OnDestroy()
        {
            if (Game != null) Game.Facts.Added -= OnFact;
        }

        void OnFact(string fact)
        {
            if (fact == requiredFact || fact == FactId.ItemOwned(itemId)) Refresh();
        }

        void Refresh() => visual.SetActive(
            !Game.Facts.Has(FactId.ItemOwned(itemId)) &&
            (string.IsNullOrEmpty(requiredFact) || Game.Facts.Has(requiredFact)));

        public override void Interact()
        {
            Game.Say(pickupText);
            Game.GiveItem(itemId);
        }
    }
}
