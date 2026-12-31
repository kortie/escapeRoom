using System;
using System.Collections.Generic;
using System.Linq;

namespace EscapeRoom.Puzzle
{
    /// <summary>같은 음이 여러 번 나올 수 있는 가락. 자유롭게 울려 보다가 마지막 몇 음이 정답과 같아지면 풀린다.</summary>
    public sealed class MelodyRule
    {
        readonly string[] answer;
        readonly List<string> recent = new List<string>();

        public bool IsSolved { get; private set; }
        public int Length => answer.Length;

        public MelodyRule(IReadOnlyList<string> answer)
        {
            if (answer == null || answer.Count == 0) throw new ArgumentException("가락이 비어 있습니다.", nameof(answer));
            this.answer = answer.ToArray();
        }

        /// <summary>지금까지 맞게 이어 온 음의 수. 쉬움에서 다음 음을 보여줄 때 쓴다.</summary>
        public int Matched
        {
            get
            {
                for (int n = Math.Min(recent.Count, answer.Length); n > 0; n--)
                    if (recent.Skip(recent.Count - n).SequenceEqual(answer.Take(n))) return n;
                return 0;
            }
        }

        public string Next => IsSolved ? null : answer[Matched];

        public bool Play(string note)
        {
            if (IsSolved || Array.IndexOf(answer, note) < 0) return false;
            recent.Add(note);
            if (recent.Count > answer.Length) recent.RemoveAt(0);
            return IsSolved = Matched == answer.Length;
        }

        public void SetSolved() => IsSolved = true;
    }
}
