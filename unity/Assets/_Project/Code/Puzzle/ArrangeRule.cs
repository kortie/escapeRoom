using System;
using System.Collections.Generic;
using System.Linq;

namespace EscapeRoom.Puzzle
{
    /// <summary>한 줄로 놓인 것들을 두 개씩 바꿔 정답 순서로 만든다.</summary>
    public sealed class ArrangeRule
    {
        readonly string[] answer, order;

        public IReadOnlyList<string> Order => order;
        public bool IsSolved => order.SequenceEqual(answer);

        public ArrangeRule(IReadOnlyList<string> answer, IReadOnlyList<string> start)
        {
            if (answer == null || start == null || answer.Distinct().Count() != answer.Count || !answer.OrderBy(a => a, StringComparer.Ordinal).SequenceEqual(start.OrderBy(a => a, StringComparer.Ordinal)))
                throw new ArgumentException("정답과 처음 순서의 이름이 서로 다릅니다.");
            this.answer = answer.ToArray();
            order = start.ToArray();
        }

        public void Swap(string a, string b)
        {
            int i = Array.IndexOf(order, a), k = Array.IndexOf(order, b);
            if (i >= 0 && k >= 0) (order[i], order[k]) = (order[k], order[i]);
        }

        /// <summary>한 자리를 정답으로 만든다.</summary>
        public void Fix(int place) => Swap(order[place], answer[place]);
        public void FixAll() => Array.Copy(answer, order, answer.Length);

        public string Capture() => string.Join(",", order);

        public void Restore(string saved)
        {
            string[] parts = (saved ?? "").Split(',');
            if (parts.Length == order.Length && parts.Distinct().Count() == parts.Length && parts.All(answer.Contains)) Array.Copy(parts, order, order.Length);
        }
    }
}
