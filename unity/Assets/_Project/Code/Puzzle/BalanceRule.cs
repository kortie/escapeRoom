using System;
using System.Collections.Generic;
using System.Linq;

namespace EscapeRoom.Puzzle
{
    /// <summary>양팔저울. 정해진 칸을 모두 채우면서 반대쪽 무게와 같아야 풀린다.</summary>
    public sealed class BalanceRule
    {
        readonly int[] weights;
        readonly int slots, target;
        readonly List<int> placed = new List<int>();

        public IReadOnlyList<int> Placed => placed;
        public int Slots => slots;
        public int Difference => placed.Sum(i => weights[i]) - target;
        public bool IsFull => placed.Count == slots;
        public bool IsSolved => IsFull && Difference == 0;

        public BalanceRule(IReadOnlyList<int> weights, int slots, int target)
        {
            if (weights == null || weights.Count < slots || weights.Any(w => w <= 0)) throw new ArgumentException("무게가 잘못됐습니다.", nameof(weights));
            this.weights = weights.ToArray();
            this.slots = slots;
            this.target = target;
        }

        /// <summary>올라간 것은 내리고, 아닌 것은 빈칸에 올린다. 칸이 없으면 false.</summary>
        public bool Toggle(int piece)
        {
            if (IsSolved) return false;
            if (placed.Remove(piece)) return true;
            if (IsFull || piece < 0 || piece >= weights.Length) return false;
            placed.Add(piece);
            return true;
        }

        public string Capture() => string.Join(",", placed);

        public void Restore(string saved)
        {
            placed.Clear();
            foreach (string part in (saved ?? "").Split(','))
                if (int.TryParse(part, out int i) && i >= 0 && i < weights.Length && !placed.Contains(i) && placed.Count < slots) placed.Add(i);
        }
    }
}
