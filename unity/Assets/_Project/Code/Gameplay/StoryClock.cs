using System;
using System.Linq;
using EscapeRoom.Core;
using UnityEngine;

namespace EscapeRoom.Gameplay
{
    /// <summary>이야기가 진행될 때마다 정해진 시각으로 가는 벽시계. 실제 시간과는 상관없다.</summary>
    public sealed class StoryClock : MonoBehaviour, IGameBound
    {
        [Serializable]
        public struct Step
        {
            public string fact;
            public int minutes;
        }

        [SerializeField] int startMinutes = 16 * 60;
        [SerializeField] Step[] steps;
        [SerializeField] Transform hourHand, minuteHand;

        GameContext game;
        float shown;

        public int Minutes => steps.Where(s => game.Facts.Has(s.fact)).Select(s => s.minutes).DefaultIfEmpty(startMinutes).Max();

        public void Bind(GameContext context)
        {
            game = context;
            shown = Minutes;
            Pose();
        }

        void Update()
        {
            if (game == null || Mathf.Approximately(shown, Minutes)) return;
            shown = Mathf.MoveTowards(shown, Minutes, 12f * Time.deltaTime);
            Pose();
        }

        void Pose()
        {
            hourHand.localRotation = Quaternion.Euler(0f, 0f, -shown * 0.5f);
            minuteHand.localRotation = Quaternion.Euler(0f, 0f, -shown * 6f);
        }
    }
}
