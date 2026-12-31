using System;
using System.Collections;
using EscapeRoom.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace EscapeRoom.Gameplay
{
    /// <summary>순한 모드의 밝기와, 저택이 깨어나며 등불이 차례로 켜지는 연출.</summary>
    public sealed class MoodDirector : MonoBehaviour, IGameBound
    {
        [Serializable]
        public struct Lamp
        {
            public Renderer renderer;
            public int slot;
            public Material lit;
        }

        [SerializeField] Volume gentle;
        [SerializeField] string wakeFact;
        [SerializeField] Volume wake;
        [SerializeField] Lamp[] lamps;
        [SerializeField, Min(0f)] float interval = 0.35f, fade = 6f;

        GameContext game;

        public int Lit { get; private set; }
        public int LampCount => lamps.Length;

        // 저장된 볼륨은 세기가 1이다. 시작 화면에서부터 평소 색으로 보이게 한다.
        void Awake() => gentle.weight = wake.weight = 0f;

        public void Bind(GameContext context)
        {
            game = context;
            game.GentleChanged += OnGentle;
            game.Facts.Added += OnFact;
            OnGentle(game.Gentle);
            wake.weight = 0f;
            if (!game.Facts.Has(wakeFact)) return;
            wake.weight = 1f;
            while (Lit < lamps.Length) LightNext();
        }

        void OnDestroy()
        {
            if (game == null) return;
            game.GentleChanged -= OnGentle;
            game.Facts.Added -= OnFact;
        }

        void OnGentle(bool on) => gentle.weight = on ? 1f : 0f;
        void OnFact(string fact) { if (fact == wakeFact) StartCoroutine(Wake()); }

        void LightNext()
        {
            Lamp l = lamps[Lit++];
            Material[] all = l.renderer.sharedMaterials;
            all[l.slot] = l.lit;
            l.renderer.sharedMaterials = all;
        }

        IEnumerator Wake()
        {
            float next = 1f;
            for (float t = 0f; t < fade || Lit < lamps.Length; t += Time.deltaTime)
            {
                wake.weight = Mathf.SmoothStep(0f, 1f, t / fade);
                if (t >= next && Lit < lamps.Length) { LightNext(); next += interval; }
                yield return null;
            }
            wake.weight = 1f;
        }
    }
}
