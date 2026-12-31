using EscapeRoom.Core;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>두 지점을 오가며 또각또각 걷는 태엽 인형. 앞면은 -Z다.</summary>
    public sealed class Walker : MonoBehaviour, IGameBound
    {
        [SerializeField] string fact;
        [SerializeField] Vector3 from, to;
        [SerializeField, Min(0.05f)] float speed = 0.35f;
        [SerializeField] Transform leftLeg, rightLeg, key;

        const float Stride = 0.16f, Hearing = 6f;
        GameContext game;
        Vector3 goal;
        float walked, step;

        public bool Walking => game != null && game.Facts.Has(fact);

        public void Bind(GameContext context)
        {
            game = context;
            goal = to;
        }

        void Update()
        {
            if (!Walking) return;
            Vector3 at = transform.localPosition, way = goal - at;
            if (way.sqrMagnitude < 0.0004f) { goal = (goal - to).sqrMagnitude < 0.001f ? from : to; return; }
            Quaternion face = Quaternion.LookRotation(-way);
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, face, 120f * Time.deltaTime);
            if (Quaternion.Angle(transform.localRotation, face) > 5f) return;
            float d = Mathf.Min(speed * Time.deltaTime, way.magnitude);
            transform.localPosition = at + way.normalized * d;
            walked += d;
            float swing = Mathf.Sin(walked / Stride * Mathf.PI) * 24f;
            leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            key.localRotation = Quaternion.Euler(0f, 0f, walked * 400f);
            if (walked - step < Stride) return;
            step = walked;
            Camera ear = Camera.main;
            if (ear && (ear.transform.position - transform.position).sqrMagnitude < Hearing * Hearing) game.Cue("doll.step");
        }
    }
}
