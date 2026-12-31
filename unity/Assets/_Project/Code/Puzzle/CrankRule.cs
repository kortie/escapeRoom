using System;

namespace EscapeRoom.Puzzle
{
    /// <summary>손잡이를 한쪽으로 돌려 채우는 조작. 거꾸로 돌리면 걸쇠에 걸려 되돌아가지 않는다.</summary>
    public sealed class CrankRule
    {
        readonly float total;
        float turned;

        public CrankRule(float totalDegrees)
        {
            if (!(totalDegrees > 0f)) throw new ArgumentOutOfRangeException(nameof(totalDegrees));
            total = totalDegrees;
        }

        public float Turned => turned;
        public float Progress => turned / total;
        public bool IsSolved => turned >= total;

        /// <returns>돌아간 각도. 거꾸로거나 다 돌았으면 0.</returns>
        public float Turn(float degrees)
        {
            if (!(degrees > 0f) || IsSolved) return 0f;
            float before = turned;
            turned = Math.Min(total, turned + degrees);
            return turned - before;
        }

        public void SetProgress(float value) => turned = total * Math.Max(0f, Math.Min(1f, value));
    }
}
