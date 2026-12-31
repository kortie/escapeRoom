using System;

namespace EscapeRoom.Puzzle
{
    /// <summary>0부터 range-1까지 순환하는 값을 목표에 맞추는 규칙. 시계는 range=720분.</summary>
    public sealed class DialRule
    {
        readonly int range, target, tolerance;

        public int Value { get; private set; }

        public DialRule(int range, int target, int tolerance, int start)
        {
            if (range <= 0) throw new ArgumentOutOfRangeException(nameof(range));
            if (target < 0 || target >= range) throw new ArgumentOutOfRangeException(nameof(target));
            if (tolerance < 0 || tolerance * 2 >= range) throw new ArgumentOutOfRangeException(nameof(tolerance));
            this.range = range;
            this.target = target;
            this.tolerance = tolerance;
            Value = Wrap(start);
        }

        public bool IsSolved
        {
            get
            {
                int d = Math.Abs(Value - target);
                return Math.Min(d, range - d) <= tolerance;
            }
        }

        public void Turn(int delta) => Value = Wrap(Value + delta);

        public void Set(int value) => Value = Wrap(value);

        /// <summary>step 단위 눈금으로 한 칸 이동한다. 눈금 사이에 있으면 가장 가까운 다음 눈금으로 간다.</summary>
        public void Step(int step)
        {
            if (step == 0) return;
            int size = Math.Abs(step);
            int rem = Value % size;
            if (rem == 0) Turn(step);
            else Turn(step > 0 ? size - rem : -rem);
        }

        int Wrap(int v) => ((v % range) + range) % range;
    }
}
