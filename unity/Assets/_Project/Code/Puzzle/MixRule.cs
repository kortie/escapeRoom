using System;
using System.Collections.Generic;
using System.Linq;

namespace EscapeRoom.Puzzle
{
    public enum MixResult { Solved, TooFew, WrongRatio }

    /// <summary>여러 재료를 방울 수대로 섞는 규칙. 그릇에는 정답의 합만큼만 들어간다.</summary>
    public sealed class MixRule
    {
        readonly int[] answer, drops;

        public IReadOnlyList<int> Drops => drops;
        public int Capacity { get; }
        public int Total => drops.Sum();

        public MixRule(IReadOnlyList<int> answer)
        {
            if (answer == null || answer.Count == 0 || answer.Any(d => d <= 0)) throw new ArgumentException("비율이 잘못됐습니다.", nameof(answer));
            this.answer = answer.ToArray();
            drops = new int[answer.Count];
            Capacity = answer.Sum();
        }

        public bool Add(int ingredient)
        {
            if (Total >= Capacity) return false;
            drops[ingredient]++;
            return true;
        }

        public void Clear() => Array.Clear(drops, 0, drops.Length);
        public MixResult Mix() => Total < Capacity ? MixResult.TooFew : drops.SequenceEqual(answer) ? MixResult.Solved : MixResult.WrongRatio;
        public string Capture() => string.Join(",", drops);

        public void Restore(string saved)
        {
            Clear();
            string[] parts = (saved ?? "").Split(',');
            if (parts.Length != drops.Length) return;
            for (int i = 0; i < drops.Length; i++) if (int.TryParse(parts[i], out int d) && d >= 0 && Total + d <= Capacity) drops[i] = d;
        }
    }
}
