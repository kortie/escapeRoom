using System;
using System.Collections.Generic;
using System.IO;
using EscapeRoom.Content;
using EscapeRoom.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EscapeRoom.App
{
    public enum PackState { Downloading, Ready, NeedsConsent, Canceled, NoNetwork, NoSpace, Failed }

    /// <summary>맵 팩을 가져오는 곳. 테스트에서는 가짜로 바꾼다.</summary>
    public interface IPackSource
    {
        /// <summary>이미 받은 팩의 폴더. 아직 없으면 null.</summary>
        string Folder(string pack);
        void Download(string pack, Action<PackState, float> report);
        void AskConsent(Action<bool> answer);
        void Cancel(string pack);
    }

    /// <summary>맵을 연다. 앱에 들어 있지 않은 맵은 먼저 내려받고, 끊기면 다시 받을 수 있게 한다.</summary>
    public sealed class MapDelivery
    {
        readonly IPackSource source;
        readonly Action<string, string> load;
        string pack;
        int attempt;

        public MapDelivery(IPackSource source, Action<string, string> load)
        {
            this.source = source;
            this.load = load;
        }

        public bool Busy => pack != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var delivery = new MapDelivery(new PlayPacks(), LoadScene);
            HomeScreen.Open = delivery.Open;
            HomeScreen.Note = delivery.Note;
        }

        public string Note(MapCard card) =>
            InApp(card) || source.Folder(card.pack) != null ? null : $"처음 한 번 내려받아요 (약 {card.packMegabytes}MB)";

        /// <summary>true를 돌려주면 화면은 다른 카드를 받지 않는다. 받는 중에 같은 카드를 다시 누르면 취소한다.</summary>
        public void Open(MapCard card, Action<string, bool> report)
        {
            if (Busy)
            {
                if (pack == card.pack) source.Cancel(pack);
                return;
            }
            if (InApp(card)) { report("문을 여는 중…", true); load(card.scene, null); return; }
            string folder = source.Folder(card.pack);
            if (folder != null) { report("문을 여는 중…", true); load(card.scene, folder); return; }

            pack = card.pack;
            int mine = ++attempt;
            report("내려받기를 준비하고 있어요…", false);
            source.Download(pack, (state, progress) =>
            {
                if (mine == attempt && Busy) Progress(card, state, progress, report);
            });
        }

        void Progress(MapCard card, PackState state, float progress, Action<string, bool> report)
        {
            switch (state)
            {
                case PackState.Downloading:
                    report($"내려받는 중 {Mathf.FloorToInt(Mathf.Clamp01(progress) * 100f)}%  (카드를 다시 누르면 멈춰요)", false);
                    return;
                case PackState.NeedsConsent:
                    report("와이파이가 아니에요. 내려받을지 확인해 주세요.", false);
                    int mine = attempt;
                    source.AskConsent(yes => { if (!yes && mine == attempt && Busy) Stop(report, "내려받기를 멈췄어요. 카드를 누르면 이어서 받아요."); });
                    return;
                case PackState.Ready:
                    string folder = source.Folder(card.pack);
                    if (folder == null) { Stop(report, "파일을 찾지 못했어요. 카드를 눌러 다시 받아 주세요."); return; }
                    pack = null;
                    report("문을 여는 중…", true);
                    load(card.scene, folder);
                    return;
                case PackState.Canceled: Stop(report, "내려받기를 멈췄어요. 카드를 누르면 이어서 받아요."); return;
                case PackState.NoNetwork: Stop(report, "인터넷이 끊겼어요. 연결한 뒤 카드를 누르면 이어서 받아요."); return;
                case PackState.NoSpace: Stop(report, "저장 공간이 모자라요. 공간을 비운 뒤 카드를 눌러 주세요."); return;
                default: Stop(report, "내려받지 못했어요. 잠시 뒤 카드를 다시 눌러 주세요."); return;
            }
        }

        void Stop(Action<string, bool> report, string message)
        {
            pack = null;
            attempt++;
            report(message, false);
        }

        static bool InApp(MapCard card) => string.IsNullOrEmpty(card.pack) || Application.CanStreamedLevelBeLoaded(card.scene);

        static readonly Dictionary<string, AssetBundle> Bundles = new Dictionary<string, AssetBundle>();

        static void LoadScene(string scene, string folder)
        {
            if (folder != null)
            {
                // 팩끼리 파일 이름이 같으면 AAB를 만들 수 없어 씬 이름을 쓴다.
                string file = Path.Combine(folder, scene + ".bundle");
                if (!File.Exists(file)) file = Path.Combine(folder, "assets", scene + ".bundle");
                if (!Bundles.TryGetValue(file, out AssetBundle bundle) || !bundle) Bundles[file] = AssetBundle.LoadFromFile(file);
            }
            if (folder != null) Debug.Log("MAP pack ready " + folder);
            AsyncOperation load = SceneManager.LoadSceneAsync(scene);
            // tools/verify.py가 출시본에서 이 줄을 찾는다.
            if (load != null) load.completed += _ => Debug.Log("MAP opened " + scene);
        }
    }
}
