using System;
using System.Collections;
using EscapeRoom.Core;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>탈것이나 밧줄을 타고 다른 구역으로 간다. 타는 동안은 확대 화면과 같아서 화면을 끌어 둘러볼 수 있고,
    /// 뒤로를 누르면 바로 도착한다.</summary>
    public sealed class Ride : FocusStation
    {
        [Tooltip("이 사실이 있어야 탈 수 있다.")] [SerializeField] string requiredFact;
        [SerializeField, TextArea] string lockedText, rideText;
        [SerializeField] FirstPersonPlayer player;
        [SerializeField] InteractionController control;
        [Tooltip("지나는 자리. 마지막은 도착한 뒤의 눈높이다.")] [SerializeField] Transform[] path;
        [SerializeField, Min(0.5f)] float seconds = 5f;
        [Tooltip("함께 움직이는 탈것. 없어도 된다.")] [SerializeField] Transform vehicle;
        [SerializeField] Vector3 vehicleOffset;
        [Tooltip("도착한 뒤 설 자리와 방향.")] [SerializeField] Transform arrival;
        [SerializeField] string cue;

        Vector3 home;
        Quaternion homeTurn;
        Vector2 look;
        bool riding;

        public bool Riding => riding;
        public Transform Arrival => arrival;
        bool Ready => string.IsNullOrEmpty(requiredFact) || Game.Facts.Has(requiredFact);

        public override void Interact()
        {
            if (!Ready) { Game.Say(lockedText); control.LeaveFocus(); return; }
            if (riding) return;
            Game.Say(rideText);
            if (!string.IsNullOrEmpty(cue)) Game.Cue(cue);
            StartCoroutine(Travel());
        }

        IEnumerator Travel()
        {
            riding = true;
            look = Vector2.zero;
            if (vehicle) { home = vehicle.position; homeTurn = vehicle.rotation; } // 퍼즐이 풀리면 자리가 바뀌므로 탈 때마다 기억한다.
            Vector3 lastWay = path[1].position - path[0].position;
            Transform eye = View;
            eye.SetPositionAndRotation(path[0].position, path[0].rotation);
            yield return new WaitForSeconds(0.4f);
            for (float t = 0f; t < seconds && control.Focus == this; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds) * (path.Length - 1);
                int i = Mathf.Min((int)k, path.Length - 2);
                Vector3 at = Curve(i, k - i), way = Curve(i, k - i + 0.02f) - at;
                if (way.sqrMagnitude > 1e-6f) lastWay = way;
                Quaternion turn = Quaternion.Slerp(path[i].rotation, path[i + 1].rotation, Mathf.SmoothStep(0f, 1f, k - i));
                eye.SetPositionAndRotation(at, Quaternion.Euler(0f, look.x, 0f) * turn * Quaternion.Euler(look.y, 0f, 0f));
                Vector3 flat = Vector3.ProjectOnPlane(lastWay, Vector3.up);
                if (vehicle) vehicle.SetPositionAndRotation(at + vehicleOffset, flat.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(flat) : vehicle.rotation);
                yield return null;
            }
            Finish();
        }

        void Finish()
        {
            riding = false;
            player.Place(arrival.position, arrival.eulerAngles.y);
            if (vehicle) vehicle.SetPositionAndRotation(home, homeTurn);
            if (control.Focus == this) control.LeaveFocus();
            Game.RequestSave();
        }

        /// <summary>모든 점을 지나는 부드러운 곡선(Catmull-Rom).</summary>
        Vector3 Curve(int i, float t)
        {
            Vector3 P(int n) => path[Mathf.Clamp(n, 0, path.Length - 1)].position;
            Vector3 a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2);
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }

        public override void Drag(Camera camera, Vector2 from, Vector2 to)
        {
            Vector2 d = (to - from) * (110f / Screen.height);
            look = new Vector2(Mathf.Clamp(look.x + d.x, -120f, 120f), Mathf.Clamp(look.y - d.y, -50f, 50f));
        }

        void OnDisable()
        {
            if (riding) riding = false;
        }
    }
}
