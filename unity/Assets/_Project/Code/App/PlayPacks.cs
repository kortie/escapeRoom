using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace EscapeRoom.App
{
    /// <summary>Google Play의 에셋 팩에서 맵을 받는다.</summary>
    public sealed class PlayPacks : IPackSource
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        public string Folder(string pack)
        {
            string path = AndroidAssetPacks.GetAssetPackPath(pack);
            return string.IsNullOrEmpty(path) ? null : path;
        }

        public void Download(string pack, Action<PackState, float> report)
        {
            AndroidAssetPacks.DownloadAssetPackAsync(new[] { pack }, info =>
            {
                if (info == null || info.name != pack) return;
                float progress = info.size > 0 ? (float)((double)info.bytesDownloaded / info.size) : 0f;
                report(Translate(info.status, info.error), progress);
            });
        }

        public void AskConsent(Action<bool> answer) => AndroidAssetPacks.ShowConfirmationDialogAsync(result => answer(result != null && result.consentGiven));

        public void Cancel(string pack) => AndroidAssetPacks.CancelAssetPackDownload(new[] { pack });

        static PackState Translate(AndroidAssetPackStatus status, AndroidAssetPackError error)
        {
            if (error == AndroidAssetPackError.NetworkError) return PackState.NoNetwork;
            if (error == AndroidAssetPackError.InsufficientStorage) return PackState.NoSpace;
            if (error != AndroidAssetPackError.NoError) return PackState.Failed;
            switch (status)
            {
                case AndroidAssetPackStatus.Completed: return PackState.Ready;
                case AndroidAssetPackStatus.Canceled: return PackState.Canceled;
                case AndroidAssetPackStatus.WaitingForWifi:
                case AndroidAssetPackStatus.RequiresUserConfirmation: return PackState.NeedsConsent;
                case AndroidAssetPackStatus.Failed: return PackState.Failed;
                default: return PackState.Downloading;
            }
        }
#else
        public string Folder(string pack) => null;
        public void Download(string pack, Action<PackState, float> report) => report(PackState.Failed, 0f);
        public void AskConsent(Action<bool> answer) => answer(false);
        public void Cancel(string pack) { }
#endif
    }
}
