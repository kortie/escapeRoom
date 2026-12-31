using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>가까이서 보면 수첩에 기록되는 단서.</summary>
    public sealed class ClueStation : FocusStation
    {
        [SerializeField] string clueId;
        [SerializeField, TextArea] string text;

        public string ClueId => clueId;

        protected override void OnFocus()
        {
            Game.Say(text);
            Game.FindClue(clueId);
        }
    }
}
