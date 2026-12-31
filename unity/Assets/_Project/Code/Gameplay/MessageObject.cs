using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>살펴보면 한마디 하는 물체. 잠긴 문이나 분위기 소품에 쓴다.</summary>
    public sealed class MessageObject : Interactable
    {
        [SerializeField, TextArea] string text;
        [Tooltip("연결된 문이 열리면 더 이상 반응하지 않는다.")]
        [SerializeField] FactMover silentWhenOpen;

        public override bool Available => base.Available && !(silentWhenOpen && silentWhenOpen.IsOpen);
        public override void Interact() => Game.Say(text);
    }
}
