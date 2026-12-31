using EscapeRoom.Core;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>맵의 출구. 조건이 갖춰지면 결말로 이어진다. 결말을 본 뒤에도 다시 쓸 수 있다.</summary>
    public sealed class ExitDoor : Interactable
    {
        [SerializeField] string requiredFact;
        [SerializeField] string exitFact;
        [SerializeField, TextArea] string lockedText;

        public override void Interact()
        {
            if (!Game.Facts.Has(requiredFact)) { Game.Say(lockedText); return; }
            Game.Facts.Set(exitFact);
            Game.RequestSave();
            Game.Finish();
        }
    }
}
