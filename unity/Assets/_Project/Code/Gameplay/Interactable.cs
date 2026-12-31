using EscapeRoom.Core;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>불러오기가 끝난 뒤 게임 상태를 전달받는 씬 오브젝트.</summary>
    public interface IGameBound
    {
        void Bind(GameContext game);
    }

    /// <summary>탭해서 쓰는 물체.</summary>
    public abstract class Interactable : MonoBehaviour, IGameBound
    {
        [SerializeField, Min(0.5f)] float range = 2f;

        protected GameContext Game { get; private set; }
        public float Range => range;
        public virtual bool Available => isActiveAndEnabled;

        public void Bind(GameContext game)
        {
            Game = game;
            OnBound();
        }

        protected virtual void OnBound() { }
        public abstract void Interact();
    }
}
