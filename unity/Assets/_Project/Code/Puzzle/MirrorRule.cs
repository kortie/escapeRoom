using System;
using System.Collections.Generic;
using System.Linq;

namespace EscapeRoom.Puzzle
{
    /// <summary>격자 위의 거울을 45도씩 돌려 빛을 목표까지 보내는 규칙. 거울은 앞면만 빛을 되비춘다.
    /// 방향은 0이 +Y이고 시계 방향으로 45도씩 는다.</summary>
    public sealed class MirrorRule
    {
        static readonly int[] Dx = { 0, 1, 1, 1, 0, -1, -1, -1 }, Dy = { 1, 1, 0, -1, -1, -1, 0, 1 };

        readonly (int x, int y)[] mirrors;
        readonly (int x, int y) source, goal;
        readonly int heading, reach;
        readonly int[] turn;

        public IReadOnlyList<int> Turn => turn;

        public MirrorRule(IReadOnlyList<(int x, int y)> mirrors, (int x, int y) source, int heading, (int x, int y) goal, IReadOnlyList<int> start, int reach = 6)
        {
            if (mirrors.Count != start.Count) throw new ArgumentException("거울 수와 처음 방향 수가 다릅니다.");
            this.mirrors = mirrors.ToArray();
            this.source = source;
            this.heading = heading;
            this.goal = goal;
            this.reach = reach;
            turn = start.Select(t => ((t % 8) + 8) % 8).ToArray();
        }

        public void Rotate(int mirror) => turn[mirror] = (turn[mirror] + 1) % 8;
        public void Set(int mirror, int value) => turn[mirror] = value;

        /// <summary>빛이 지나는 점들. 마지막 점은 목표, 거울 뒷면, 또는 빛이 닿는 끝이다.</summary>
        public List<(int x, int y)> Trace(out bool hit)
        {
            var path = new List<(int, int)> { source };
            (int x, int y) at = source;
            int way = heading;
            hit = false;
            for (int bounce = 0; bounce <= mirrors.Length; bounce++)
            {
                int found = -1;
                (int x, int y) p = at;
                for (int step = 0; step < reach && found < 0; step++)
                {
                    p = (p.x + Dx[way], p.y + Dy[way]);
                    if (p == goal) { path.Add(p); hit = true; return path; }
                    found = Array.IndexOf(mirrors, p);
                }
                path.Add(p);
                if (found < 0) return path;
                int back = (way + 4) % 8, off = ((turn[found] - back) % 8 + 8) % 8; // 들어온 쪽과 거울 앞면의 차이
                if (off != 0 && off != 1 && off != 7) return path; // 옆이나 뒤에 맞은 빛은 사라진다.
                way = (back + 2 * off) % 8;
                at = p;
                if (off == 0) return path; // 온 길로 되돌아간다.
            }
            return path;
        }

        public bool IsSolved { get { Trace(out bool hit); return hit; } }
        public string Capture() => string.Join(",", turn);

        public void Restore(string saved)
        {
            string[] parts = (saved ?? "").Split(',');
            if (parts.Length != turn.Length) return;
            for (int i = 0; i < turn.Length; i++) if (int.TryParse(parts[i], out int t) && t >= 0 && t < 8) turn[i] = t;
        }
    }
}
