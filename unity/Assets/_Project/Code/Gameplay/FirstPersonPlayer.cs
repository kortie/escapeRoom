using UnityEngine;
using UnityEngine.AI;

namespace EscapeRoom.Gameplay
{
    /// <summary>조이스틱과 눌러서 이동을 모두 NavMeshAgent로 처리해 벽을 통과하지 않게 한다.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class FirstPersonPlayer : MonoBehaviour
    {
        const float MaxPitch = 75f;

        [SerializeField] Transform head;
        [SerializeField] Camera view;
        [SerializeField, Min(0.1f)] float speed = 2.4f;

        NavMeshAgent agent;
        float pitch;

        public Camera View => view;
        public Transform Head => head;
        public float Yaw => transform.eulerAngles.y;
        public Vector3 Position => transform.position;
        public bool Arrived => !agent.pathPending && (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + 0.05f);

        /// <summary>이동 영역을 만든 뒤에 호출한다.</summary>
        public void Place(Vector3 position, float yaw)
        {
            agent = GetComponent<NavMeshAgent>();
            agent.enabled = false;
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 2f, NavMesh.AllAreas)) position = hit.position;
            // 카메라는 몸에 붙어 있다. 몸을 멀리 옮길 때 딸려 가면 탈것에서 내리는 순간 화면이 엉뚱한 곳으로 튄다.
            Transform cam = view.transform;
            Vector3 seen = cam.position;
            Quaternion turn = cam.rotation;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            agent.speed = speed;
            agent.acceleration = 12f;
            agent.angularSpeed = 0f;
            agent.updateRotation = false;
            agent.stoppingDistance = 0f;
            agent.enabled = true;
            pitch = 0f;
            head.localRotation = Quaternion.identity;
            cam.SetPositionAndRotation(seen, turn);
        }

        public bool WalkTo(Vector3 point)
        {
            if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            return agent.SetPath(path);
        }

        public void Stop()
        {
            if (agent.isOnNavMesh) agent.ResetPath();
        }

        public void Walk(Vector2 input)
        {
            if (input.sqrMagnitude < 0.01f) return;
            Stop();
            Vector3 direction = transform.right * input.x + transform.forward * input.y;
            agent.Move(Vector3.ClampMagnitude(direction, 1f) * (speed * Time.deltaTime));
        }

        public void Look(Vector2 degrees)
        {
            transform.Rotate(0f, degrees.x, 0f, Space.World);
            pitch = Mathf.Clamp(pitch - degrees.y, -MaxPitch, MaxPitch);
            head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
