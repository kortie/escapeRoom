using System;
using System.Collections;
using EscapeRoom.Core;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>노래하는 태엽 새. 음마다 날개의 문양을 펼쳐 소리를 듣지 않아도 순서를 알 수 있다.</summary>
    public sealed class SongBird : Interactable
    {
        [Serializable]
        public struct Emblem
        {
            public string note;
            public GameObject picture;
        }

        const float NoteSeconds = 0.8f;

        [SerializeField] string requiredFact;
        [Tooltip("새가 있는 방을 처음 풀었을 때 스스로 노래한다.")] [SerializeField] bool singsOnFact;
        [SerializeField] string clueId;
        [SerializeField] string[] song;
        [SerializeField] Emblem[] emblems;
        [SerializeField] Transform leftWing, rightWing;
        [SerializeField, TextArea] string text, sleepingText;

        Coroutine singing;

        public bool Singing => singing != null;
        public string Showing { get; private set; }
        public string[] Song => song;

        protected override void OnBound()
        {
            Game.Facts.Added += OnFact;
            Show(null);
        }

        void OnDestroy()
        {
            if (Game != null) Game.Facts.Added -= OnFact;
        }

        void OnFact(string fact)
        {
            if (singsOnFact && fact == requiredFact && isActiveAndEnabled) Sing(1.2f);
        }

        public override void Interact()
        {
            if (!string.IsNullOrEmpty(requiredFact) && !Game.Facts.Has(requiredFact)) { Game.Say(sleepingText); return; }
            Game.Say(text);
            Sing(0f);
        }

        public void Sing(float delay)
        {
            Stop();
            singing = StartCoroutine(Run(delay));
        }

        public void Stop()
        {
            if (singing != null) StopCoroutine(singing);
            singing = null;
            Show(null);
        }

        void OnDisable() { singing = null; Show(null); }

        IEnumerator Run(float delay)
        {
            yield return new WaitForSeconds(delay);
            foreach (string note in song)
            {
                Show(note);
                Game.Cue("bird." + note);
                for (float t = 0f; t < NoteSeconds; t += Time.deltaTime)
                {
                    Spread(Mathf.Sin(Mathf.Clamp01(t / NoteSeconds) * Mathf.PI));
                    if (t > NoteSeconds * 0.85f) Show(null); // 같은 문양이 이어져도 두 번으로 보이게 잠깐 끈다.
                    yield return null;
                }
            }
            Spread(0f);
            singing = null;
            if (!string.IsNullOrEmpty(clueId)) Game.FindClue(clueId);
        }

        void Show(string note)
        {
            Showing = note;
            foreach (Emblem e in emblems) e.picture.SetActive(e.note == note);
            if (note == null) return;
        }

        void Spread(float amount)
        {
            leftWing.localRotation = Quaternion.Euler(0f, 0f, -70f * amount);
            rightWing.localRotation = Quaternion.Euler(0f, 0f, 70f * amount);
        }
    }
}
