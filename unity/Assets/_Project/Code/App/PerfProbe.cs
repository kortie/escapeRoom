using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EscapeRoom.Content;
using EscapeRoom.Core;
using EscapeRoom.UI;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeRoom.App
{
    /// <summary>개발 빌드를 -perf 인자로 실행하면 맵마다 모든 문을 연 채 구역을 돌며 성능을 재고 로그 한 줄로 남긴다.
    /// 플레이어의 저장은 건드리지 않는다. tools/verify.py가 읽는다.</summary>
    sealed class PerfProbe : MonoBehaviour
    {
        const float TurnSeconds = 4.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (!Debug.isDebugBuild || Application.isEditor || !Environment.GetCommandLineArgs().Contains("-perf")) return;
            GameSession.SaveDirectoryOverride = Path.Combine(Application.temporaryCachePath, "perf");
            if (Directory.Exists(GameSession.SaveDirectoryOverride)) Directory.Delete(GameSession.SaveDirectoryOverride, true);
            DontDestroyOnLoad(new GameObject("PerfProbe", typeof(PerfProbe)));
        }

        IEnumerator Start()
        {
            yield return new WaitForSeconds(1.5f);
            var home = FindAnyObjectByType<HomeScreen>();
            foreach (MapCard card in home.Catalog.maps)
            {
                yield return SceneManager.LoadSceneAsync(card.scene);
                yield return new WaitForSeconds(1.5f);
                yield return Measure(card.id);
            }
            Debug.Log("PERF done");
        }

        static IEnumerator Measure(string map)
        {
            var session = FindAnyObjectByType<GameSession>();
            FindObjectsByType<Button>(FindObjectsInactive.Exclude).First(b => b.name == "새로 시작").onClick.Invoke();
            foreach (PuzzleEntry p in session.Map.puzzles) session.Game.Facts.Set(FactId.PuzzleSolved(p.id));
            yield return new WaitForSeconds(2f);
            using ProfilerRecorder triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            using ProfilerRecorder passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            var timing = new FrameTiming[1];
            foreach (ZoneEntry zone in session.Map.zones)
            {
                session.Player.Place(zone.entry, zone.yaw);
                yield return new WaitForSeconds(0.7f);
                var frame = new List<float>(); var gpu = new List<float>(); long tris = 0, set = 0;
                for (float t = 0f; t < TurnSeconds; t += Time.unscaledDeltaTime)
                {
                    session.Player.Look(new Vector2(360f / TurnSeconds * Time.unscaledDeltaTime, 0f));
                    FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                    frame.Add(Time.unscaledDeltaTime * 1000f);
                    if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0) gpu.Add((float)timing[0].gpuFrameTime);
                    tris = Math.Max(tris, triangles.LastValue); set = Math.Max(set, passes.LastValue);
                }
                frame.Sort(); gpu.Sort();
                Debug.Log(FormattableString.Invariant($"PERF view={map}.{zone.id} frame={frame.Average():0.0} frame95={frame[frame.Count * 95 / 100]:0.0} gpu={(gpu.Count > 0 ? gpu.Average() : 0f):0.0} gpu95={(gpu.Count > 0 ? gpu[gpu.Count * 95 / 100] : 0f):0.0} triangles={tris} setpass={set}"));
            }
        }
    }
}
