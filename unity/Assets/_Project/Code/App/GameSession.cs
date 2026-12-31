using System;
using System.IO;
using System.Linq;
using EscapeRoom.Audio;
using EscapeRoom.Content;
using EscapeRoom.Core;
using EscapeRoom.Gameplay;
using EscapeRoom.Save;
using EscapeRoom.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace EscapeRoom.App
{
    /// <summary>모듈을 조립하고 한 판의 시작, 저장, 종료를 맡는다.</summary>
    public sealed class GameSession : MonoBehaviour
    {
        const string MoveKey = "settings.tapToMove", SensitivityKey = "settings.sensitivity", VoiceKey = "settings.voice", MusicKey = "settings.music";

        /// <summary>테스트가 실제 저장을 건드리지 않도록 경로를 바꿀 때만 쓴다.</summary>
        public static string SaveDirectoryOverride;

        [SerializeField] MapDefinition map;
        [SerializeField] FirstPersonPlayer player;
        [SerializeField] InteractionController control;
        [SerializeField] RuntimeNavMesh navigation;
        [SerializeField] Hud hud;
        [SerializeField] AudioDirector sound;
        [SerializeField] InputSystemUIInputModule uiInput;
        [SerializeField] Transform spawn;

        SaveStore store;
        StoryDirector story;
        bool dirty;

        public GameContext Game { get; private set; }
        public Hud Hud => hud;
        public AudioDirector Sound => sound;
        public InteractionController Control => control;
        public FirstPersonPlayer Player => player;
        public MapDefinition Map => map;

        void Awake()
        {
            Application.targetFrameRate = 30;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (!uiInput.actionsAsset) uiInput.AssignDefaultActions();
            store = new SaveStore(SaveDirectoryOverride ?? Path.Combine(Application.persistentDataPath, "saves"), map.id);

            navigation.Build();
            player.Place(spawn.position, spawn.eulerAngles.y);
            control.TapToMove = PlayerPrefs.GetInt(MoveKey, 1) == 1;
            control.Sensitivity = PlayerPrefs.GetFloat(SensitivityKey, 1f);

            sound.Build(map);
            sound.VoiceVolume = hud.VoiceVolume = PlayerPrefs.GetFloat(VoiceKey, 1f);
            sound.MusicVolume = hud.MusicVolume = PlayerPrefs.GetFloat(MusicKey, 0.7f);
            hud.Speak = sound.Speak;

            hud.Build(map, control);
            hud.NewGame += () => Begin(null);
            hud.ContinueGame += () => Begin(store.TryLoad(out SaveData data) ? data : null);
            hud.ToTitle += ReturnToTitle;
            hud.SettingsChanged += SaveSettings;
            hud.ShowTitle(store.Exists);
        }

        public void Begin(SaveData data)
        {
            if (Game != null) throw new InvalidOperationException("이미 시작한 판입니다. 씬을 다시 불러와야 합니다.");
            Game = new GameContext();
            if (data != null)
            {
                data.Apply(Game);
                player.Place(data.position, data.yaw);
            }
            foreach (IGameBound bound in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).OfType<IGameBound>())
                bound.Bind(Game);
            control.Bind(Game);
            hud.Bind(Game);
            Game.SaveRequested += () => dirty = true;
            story = new StoryDirector(map, Game);
            story.Evaluate();
            dirty = true;
        }

        void LateUpdate()
        {
            if (dirty) SaveNow();
            sound.SetPaused(control.Paused);
            sound.ThemeOn = Game != null && Game.Facts.Has(map.themeFact);
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) hud.Back();
        }

        void SaveNow()
        {
            dirty = false;
            if (Game == null) return;
            try
            {
                store.Save(SaveData.Capture(map.id, Game, player.Position, player.Yaw));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError("저장하지 못했습니다: " + e.Message);
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused || Game == null) return;
            SaveNow();
            hud.PauseIfPlaying();
        }

        void OnApplicationQuit() => SaveNow();
        void OnDestroy() => story?.Dispose();

        void ReturnToTitle()
        {
            SaveNow();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void SaveSettings()
        {
            PlayerPrefs.SetInt(MoveKey, control.TapToMove ? 1 : 0);
            PlayerPrefs.SetFloat(SensitivityKey, control.Sensitivity);
            PlayerPrefs.SetFloat(VoiceKey, sound.VoiceVolume = hud.VoiceVolume);
            PlayerPrefs.SetFloat(MusicKey, sound.MusicVolume = hud.MusicVolume);
            PlayerPrefs.Save();
        }
    }
}
