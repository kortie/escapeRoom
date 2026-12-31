using System;
using System.Collections.Generic;

namespace EscapeRoom.Puzzle
{
    public enum SequenceResult { Added, Removed, Wrong, Solved, Ignored }

    /// <summary>
    /// 정해진 순서로 모두 고르는 규칙. 다 고르기 전에는 맞고 틀림을 알려주지 않아
    /// 하나씩 찍어 맞히는 풀이를 막는다. 고른 것을 다시 고르면 취소된다.
    /// </summary>
    public sealed class SequenceRule
    {
        readonly string[] answer;
        readonly List<string> chosen = new List<string>();

        public IReadOnlyList<string> Chosen => chosen;
        public bool IsSolved { get; private set; }

        public SequenceRule(IReadOnlyList<string> answer)
        {
            if (answer == null || answer.Count == 0) throw new ArgumentException("정답 순서가 비어 있습니다.", nameof(answer));
            this.answer = new string[answer.Count];
            var seen = new HashSet<string>();
            for (int i = 0; i < answer.Count; i++)
            {
                if (!seen.Add(answer[i])) throw new ArgumentException("정답에 중복이 있습니다: " + answer[i], nameof(answer));
                this.answer[i] = answer[i];
            }
        }

        public SequenceResult Choose(string id)
        {
            if (IsSolved || Array.IndexOf(answer, id) < 0) return SequenceResult.Ignored;
            if (chosen.Remove(id)) return SequenceResult.Removed;
            chosen.Add(id);
            if (chosen.Count < answer.Length) return SequenceResult.Added;

            for (int i = 0; i < answer.Length; i++)
                if (chosen[i] != answer[i])
                {
                    chosen.Clear();
                    return SequenceResult.Wrong;
                }
            IsSolved = true;
            return SequenceResult.Solved;
        }

        public string Capture() => string.Join(",", chosen);

        public void Restore(string saved, bool solved)
        {
            chosen.Clear();
            IsSolved = solved;
            if (solved) { chosen.AddRange(answer); return; }
            if (string.IsNullOrEmpty(saved)) return;
            foreach (string id in saved.Split(','))
                if (Array.IndexOf(answer, id) >= 0 && !chosen.Contains(id) && chosen.Count < answer.Length - 1)
                    chosen.Add(id);
        }
    }
}
