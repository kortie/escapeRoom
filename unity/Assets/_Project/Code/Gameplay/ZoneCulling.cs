using System;
using System.Collections.Generic;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>카메라가 있는 구역과, 열린 문 너머로 실제로 보이는 구역만 그린다. 물체는 꺼지지 않아 퍼즐과 연출은 계속된다.</summary>
    [DefaultExecutionOrder(1000)] // 카메라가 움직인 뒤에 판단한다.
    public sealed class ZoneCulling : MonoBehaviour
    {
        [Serializable]
        public struct Zone
        {
            public string id;
            public Bounds bounds;
            public Transform[] roots;
        }

        [Serializable]
        public struct Portal
        {
            public int a, b;
            public Bounds opening;
            public FactMover door;
        }

        [SerializeField] Zone[] zones;
        [SerializeField] Portal[] portals;
        [SerializeField] Camera view;

        List<Renderer>[] renderers;
        List<Renderer>[] doors;
        bool[] visible, was, entered;
        int current;

        public IReadOnlyList<Zone> Zones => zones;
        public string CurrentZone => zones[current].id;
        public bool IsVisible(int zone) => visible[zone];

        void Awake()
        {
            visible = new bool[zones.Length];
            was = new bool[zones.Length];
            entered = new bool[zones.Length];
            renderers = new List<Renderer>[zones.Length];
            doors = new List<Renderer>[portals.Length];
            var shared = new HashSet<Renderer>();
            for (int p = 0; p < portals.Length; p++)
            {
                doors[p] = new List<Renderer>(portals[p].door ? portals[p].door.GetComponentsInChildren<Renderer>(true) : Array.Empty<Renderer>());
                shared.UnionWith(doors[p]);
            }
            for (int z = 0; z < zones.Length; z++)
            {
                renderers[z] = new List<Renderer>();
                foreach (Transform root in zones[z].roots)
                    foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                        if (!shared.Contains(r)) renderers[z].Add(r);
                was[z] = true;
            }
        }

        void LateUpdate() => Refresh();

        public void Refresh()
        {
            Vector3 eye = view.transform.position;
            if (!zones[current].bounds.Contains(eye))
                for (int z = 0; z < zones.Length; z++) if (zones[z].bounds.Contains(eye)) { current = z; break; }
            Array.Clear(visible, 0, visible.Length);
            Visit(current, new Rect(0f, 0f, 1f, 1f));
            for (int z = 0; z < zones.Length; z++)
            {
                if (visible[z] == was[z]) continue;
                foreach (Renderer r in renderers[z]) if (r) r.forceRenderingOff = !visible[z];
                was[z] = visible[z];
            }
            for (int p = 0; p < portals.Length; p++)
                foreach (Renderer r in doors[p]) if (r) r.forceRenderingOff = !visible[portals[p].a] && !visible[portals[p].b];
        }

        void Visit(int zone, Rect window)
        {
            visible[zone] = true;
            entered[zone] = true;
            foreach (Portal p in portals)
            {
                int next = p.a == zone ? p.b : p.b == zone ? p.a : -1;
                if (next < 0 || entered[next] || (p.door && !p.door.IsOpen)) continue;
                if (Clip(p.opening, window, out Rect smaller)) Visit(next, smaller);
            }
            entered[zone] = false;
        }

        /// <summary>문틀이 화면에서 차지하는 자리를 지금 보이는 범위와 겹친다. 일부가 카메라 뒤에 있으면 넉넉히 전체로 본다.</summary>
        bool Clip(Bounds box, Rect window, out Rect result)
        {
            result = window;
            Vector2 min = Vector2.one * 1e9f, max = Vector2.one * -1e9f;
            int behind = 0;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 2) * 2 - 1));
                Vector3 v = view.WorldToViewportPoint(corner);
                if (v.z <= view.nearClipPlane) { behind++; continue; }
                min = Vector2.Min(min, v);
                max = Vector2.Max(max, v);
            }
            if (behind == 8) return false;
            if (behind > 0) return true;
            result = Rect.MinMaxRect(Mathf.Max(window.xMin, min.x), Mathf.Max(window.yMin, min.y), Mathf.Min(window.xMax, max.x), Mathf.Min(window.yMax, max.y));
            return result.width > 0f && result.height > 0f;
        }
    }
}
