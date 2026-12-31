using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom.App
{
    /// <summary>개발 빌드를 -perf 인자로 실행하면 정해진 시점을 돌며 성능을 재고 로그 한 줄로 남긴다.
    /// 플레이어의 저장은 건드리지 않는다. tools/verify.py가 읽는다.</summary>
    sealed class PerfProbe : MonoBehaviour
    {
        // 위치(x, z)와 바라보는 방향. 넓게 보이는 곳을 고른다.
        static readonly (string name, float x, float z, float yaw)[] Views =
        {
            ("hall_north", 0f, 1.6f, 0f), ("hall_west", 2.5f, 5f, 270f), ("hall_south", 0f, 7.6f, 180f), ("study_north", 0.5f, 10.2f, 0f), ("study_west", 2.4f, 12.4f, 265f),
        };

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
            yield return new WaitForSeconds(2f);
            var session = FindAnyObjectByType<GameSession>();
            FindObjectsByType<Button>(FindObjectsInactive.Exclude).First(b => b.name == "새로 시작").onClick.Invoke();
            ProfilerRecorder triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            ProfilerRecorder passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            var timing = new FrameTiming[1];
            foreach (var v in Views)
            {
                session.Player.Place(new Vector3(v.x, 0f, v.z), v.yaw);
                yield return new WaitForSeconds(1.5f);
                var frame = new List<float>(); var gpu = new List<float>(); long tris = 0, set = 0;
                for (float t = 0f; t < 4f; t += Time.unscaledDeltaTime)
                {
                    session.Player.Look(new Vector2(Mathf.Sin(t * 1.5f) * 0.6f, 0f));
                    FrameTimingManager.CaptureFrameTimings();
                    yield return null;
                    frame.Add(Time.unscaledDeltaTime * 1000f);
                    if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0) gpu.Add((float)timing[0].gpuFrameTime);
                    tris = Math.Max(tris, triangles.LastValue); set = Math.Max(set, passes.LastValue);
                }
                frame.Sort(); gpu.Sort();
                Debug.Log(FormattableString.Invariant($"PERF view={v.name} frame={frame.Average():0.0} frame95={frame[frame.Count * 95 / 100]:0.0} gpu={(gpu.Count > 0 ? gpu.Average() : 0f):0.0} gpu95={(gpu.Count > 0 ? gpu[gpu.Count * 95 / 100] : 0f):0.0} triangles={tris} setpass={set}"));
            }
            triangles.Dispose(); passes.Dispose();
            Debug.Log("PERF done");
        }
    }
}
