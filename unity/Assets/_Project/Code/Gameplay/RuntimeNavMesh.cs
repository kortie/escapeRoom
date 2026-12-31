using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace EscapeRoom.Gameplay
{
    /// <summary>맵의 충돌체로 이동 영역을 만든다. 열리는 문은 제외하고 NavMeshObstacle로 막는다.</summary>
    public sealed class RuntimeNavMesh : MonoBehaviour
    {
        [SerializeField] Transform root;
        [SerializeField] Bounds bounds = new Bounds(Vector3.zero, Vector3.one * 60f);
        NavMeshDataInstance instance;

        public void Build()
        {
            var ignored = new List<NavMeshBuildMarkup>();
            foreach (NavMeshObstacle o in root.GetComponentsInChildren<NavMeshObstacle>(true))
                ignored.Add(new NavMeshBuildMarkup { root = o.transform, ignoreFromBuild = true });
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(root, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, ignored, sources);
            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.28f;
            settings.agentHeight = 1.7f;
            settings.agentClimb = 0.2f;
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            instance.Remove();
            instance = NavMesh.AddNavMeshData(data);
        }

        void OnDestroy() => instance.Remove();
    }
}
