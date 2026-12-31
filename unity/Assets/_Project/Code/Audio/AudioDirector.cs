using EscapeRoom.Content;
using System.Collections;
using System.Collections.Generic;
using EscapeRoom.Core;
using UnityEngine;

namespace EscapeRoom.Audio
{
    /// <summary>음성, 두 층의 배경음악, 주변 소리를 섞는다. 말하는 동안에는 음악을 낮춘다.</summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        const float BedLevel = 0.75f, ThemeLevel = 0.7f, AmbienceLevel = 0.6f, Ducked = 0.4f, FadeIn = 6f, DuckSpeed = 2.5f, PulseLevel = 0.5f;

        AudioSource voice, bed, theme, ambience, calm, pulse;
        readonly List<AudioSource> shots = new List<AudioSource>();
        MapDefinition map;
        GameContext game;
        float calmMix, pulseMix;
        VoiceBank bank;
        float themeMix, duck = 1f;
        bool paused;

        public float VoiceVolume { get; set; } = 1f;
        public float MusicVolume { get; set; } = 0.7f;
        public float SoundVolume { get; set; } = 1f;
        public string LastCue { get; private set; }
        public float RainVolume => ambience.volume;
        public float PulseVolume => pulse.volume;

        /// <summary>이야기가 풀리면 주제 선율이 천천히 들어온다.</summary>
        public bool ThemeOn { get; set; }
        public AudioClip Speaking => voice.isPlaying || paused ? voice.clip : null;
        public float MusicLevel => bed.volume;
        public float ThemeVolume => theme.volume;

        public void Build(MapDefinition definition)
        {
            map = definition;
            bank = map.voices;
            voice = Source("Voice", null, false);
            bed = Source("MusicBed", map.musicBed, true);
            theme = Source("MusicTheme", map.musicTheme, true);
            ambience = Source("Ambience", map.ambience, true);
            calm = Source("Calm", map.calmAmbience, true);
            pulse = Source("Pulse", map.pulse, true);
            for (int i = 0; i < 8; i++) shots.Add(Source("Shot", null, false));
            // 두 층은 박자가 맞아야 하므로 같은 시각에 시작한다.
            double start = AudioSettings.dspTime + 0.2;
            foreach (AudioSource s in new[] { bed, theme, ambience, calm, pulse }) if (s.clip) s.PlayScheduled(start);
        }

        public void Bind(GameContext context)
        {
            game = context;
            game.Cued += OnCue;
            game.Facts.Added += OnFact;
            calmMix = Has(map.calmFact) ? 1f : 0f;
            pulseMix = Has(map.pulseFact) ? 1f : 0f;
        }

        void OnDestroy()
        {
            if (game == null) return;
            game.Cued -= OnCue;
            game.Facts.Added -= OnFact;
        }

        bool Has(string fact) => game != null && !string.IsNullOrEmpty(fact) && game.Facts.Has(fact);

        void OnCue(string id)
        {
            LastCue = id;
            foreach (SoundEntry s in map.sounds) if (s.id == id) StartCoroutine(Shot(s));
        }

        void OnFact(string fact)
        {
            foreach (SoundEntry s in map.sounds) if (!string.IsNullOrEmpty(s.fact) && s.fact == fact) StartCoroutine(Shot(s));
        }

        IEnumerator Shot(SoundEntry s)
        {
            if (s.delay > 0f) yield return new WaitForSeconds(s.delay);
            float volume = s.volume * SoundVolume * (game.Gentle ? s.gentle : 1f);
            if (volume <= 0f || !s.clip) yield break;
            // 빈 것이 없으면 가장 먼저 시작한 것을 끊고 쓴다.
            AudioSource free = shots.Find(a => !a.isPlaying) ?? shots[0];
            shots.Remove(free);
            shots.Add(free);
            free.clip = s.clip;
            free.volume = volume;
            free.Play();
        }

        AudioSource Source(string label, AudioClip clip, bool loop)
        {
            var o = new GameObject(label);
            o.transform.SetParent(transform, false);
            var s = o.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = loop;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        /// <summary>앞선 말을 멈추고 새 글을 읽는다. 읽는 데 걸리는 시간을 돌려준다. 음성이 꺼졌거나 없으면 0이다.</summary>
        public float Speak(string text)
        {
            voice.Stop();
            voice.clip = VoiceVolume > 0f && bank ? bank.Find(text) : null;
            if (!voice.clip) return 0f;
            voice.volume = VoiceVolume;
            voice.Play();
            if (paused) voice.Pause();
            return voice.clip.length;
        }

        /// <summary>메뉴가 열리면 말을 멈췄다가 닫을 때 이어서 한다. 음악은 계속 흐른다.</summary>
        public void SetPaused(bool value)
        {
            if (paused == value) return;
            paused = value;
            if (value) voice.Pause();
            else voice.UnPause();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            themeMix = Mathf.MoveTowards(themeMix, ThemeOn ? 1f : 0f, dt / FadeIn);
            duck = Mathf.MoveTowards(duck, voice.isPlaying ? Ducked : 1f, dt * DuckSpeed);
            voice.volume = VoiceVolume;
            bed.volume = BedLevel * MusicVolume * duck;
            theme.volume = ThemeLevel * MusicVolume * duck * themeMix;
            calmMix = Mathf.MoveTowards(calmMix, Has(map.calmFact) ? 1f : 0f, dt / 5f);
            pulseMix = Mathf.MoveTowards(pulseMix, Has(map.pulseFact) ? 1f : 0f, dt / 4f);
            float air = AmbienceLevel * MusicVolume * Mathf.Lerp(1f, duck, 0.5f);
            ambience.volume = air * (1f - calmMix) * (game != null && game.Gentle ? 0.5f : 1f);
            calm.volume = air * calmMix;
            pulse.volume = PulseLevel * MusicVolume * duck * pulseMix;
        }
    }
}
