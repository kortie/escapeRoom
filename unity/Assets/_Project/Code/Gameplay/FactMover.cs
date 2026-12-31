using System.Collections;
using EscapeRoom.Core;
using UnityEngine;
using UnityEngine.AI;

namespace EscapeRoom.Gameplay
{
    /// <summary>사실이 생기면 물체를 옮기거나 돌린다. 문, 서랍, 비밀 칸에 쓴다.</summary>
    public sealed class FactMover : MonoBehaviour, IGameBound
    {
        [SerializeField] string fact;
        [SerializeField] Vector3 openOffset;
        [SerializeField] Vector3 openEuler;
        [SerializeField, Min(0.01f)] float duration = 1.2f;
        [SerializeField] NavMeshObstacle blocker;

        GameContext game;
        Vector3 closedPosition;
        Quaternion closedRotation;

        public bool IsOpen { get; private set; }

        public void Bind(GameContext context)
        {
            game = context;
            closedPosition = transform.localPosition;
            closedRotation = transform.localRotation;
            game.Facts.Added += OnFact;
            if (game.Facts.Has(fact)) { Unblock(); Apply(1f); }
        }

        void OnDestroy()
        {
            if (game != null) game.Facts.Added -= OnFact;
        }

        void OnFact(string added)
        {
            if (added != fact || IsOpen) return;
            Unblock();
            StartCoroutine(Open());
        }

        void Unblock()
        {
            IsOpen = true;
            if (blocker) blocker.enabled = false;
        }

        IEnumerator Open()
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                Apply(Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            Apply(1f);
        }

        void Apply(float t)
        {
            transform.localPosition = closedPosition + openOffset * t;
            transform.localRotation = closedRotation * Quaternion.Euler(openEuler * t);
        }
    }
}
