using EscapeRoom.Core;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>맞는 열쇠를 가지고 누르면 열리는 문. 여는 움직임은 FactMover가 맡는다.</summary>
    public sealed class KeyDoor : Interactable
    {
        [SerializeField] string puzzleId;
        [SerializeField] string keyItemId;
        [SerializeField, TextArea] string lockedText;
        [SerializeField, TextArea] string openText;

        public override bool Available => base.Available && Game != null && !Game.Facts.Has(FactId.PuzzleSolved(puzzleId));

        public override void Interact()
        {
            if (!Game.UseItem(keyItemId)) { Game.Say(lockedText); return; }
            Game.Say(openText);
            Game.Facts.Set(FactId.PuzzleSolved(puzzleId));
            Game.RequestSave();
        }
    }
}
