using System;
using System.Collections.Generic;
using System.Linq;

namespace EscapeRoom.Puzzle
{
    /// <summary>숫자 여러 자리를 맞추고 확인하는 자물쇠. 확인하기 전에는 맞고 틀림을 알려주지 않는다.</summary>
    public sealed class CodeRule
    {
        readonly int[] answer, value;
        readonly int max;

        public IReadOnlyList<int> Value => value;
        public int Length => answer.Length;
        public bool IsSolved => value.SequenceEqual(answer);

        public CodeRule(IReadOnlyList<int> answer, int max = 9)
        {
            if (answer == null || answer.Count == 0 || answer.Any(d => d < 0 || d > max)) throw new ArgumentException("번호가 잘못됐습니다.", nameof(answer));
            this.answer = answer.ToArray();
            this.max = max;
            value = new int[answer.Count];
        }

        public void Turn(int digit, int step) => value[digit] = ((value[digit] + step) % (max + 1) + max + 1) % (max + 1);
        public void Reveal(int digit) => value[digit] = answer[digit];
        public void RevealAll() => Array.Copy(answer, value, answer.Length);

        public string Capture() => string.Join(",", value);

        public void Restore(string saved)
        {
            string[] parts = (saved ?? "").Split(',');
            for (int i = 0; i < value.Length; i++)
                value[i] = i < parts.Length && int.TryParse(parts[i], out int d) && d >= 0 && d <= max ? d : 0;
        }
    }
}
