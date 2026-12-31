using System;
using System.Collections.Generic;
using System.Linq;

namespace EscapeRoom.Puzzle
{
    public enum RobotCard { Forward = 'F', Left = 'L', Right = 'R' }

    /// <summary>로봇의 자리와 방향. 방향은 0이 북쪽(Y가 커지는 쪽)이고 시계 방향으로 는다.</summary>
    public readonly struct RobotPose
    {
        public readonly int X, Y, Heading;
        public RobotPose(int x, int y, int heading) { X = x; Y = y; Heading = heading; }
    }

    /// <summary>명령 카드를 늘어놓아 로봇을 도착 칸까지 보내는 규칙. 도착하기만 하면 어떤 길이든 정답이다.</summary>
    public sealed class RobotRule
    {
        static readonly int[] StepX = { 0, 1, 0, -1 }, StepY = { 1, 0, -1, 0 };

        readonly int width, height, goalX, goalY;
        readonly HashSet<(int, int)> blocked;
        readonly List<RobotCard> cards = new List<RobotCard>();

        public RobotPose Start { get; }
        public int Max { get; }
        public IReadOnlyList<RobotCard> Cards => cards;

        public RobotRule(int width, int height, RobotPose start, (int x, int y) goal, IEnumerable<(int x, int y)> blocked, int max)
        {
            this.width = width;
            this.height = height;
            goalX = goal.x;
            goalY = goal.y;
            this.blocked = new HashSet<(int, int)>(blocked);
            if (this.blocked.Contains(goal) || this.blocked.Contains((start.X, start.Y))) throw new ArgumentException("출발이나 도착 칸이 막혀 있습니다.");
            Start = start;
            Max = max;
        }

        public bool Add(RobotCard card)
        {
            if (cards.Count >= Max) return false;
            cards.Add(card);
            return true;
        }

        public bool RemoveLast()
        {
            if (cards.Count == 0) return false;
            cards.RemoveAt(cards.Count - 1);
            return true;
        }

        public bool IsOpen(int x, int y) => x >= 0 && y >= 0 && x < width && y < height && !blocked.Contains((x, y));

        /// <summary>카드대로 움직인 자취. 부딪히면 그 자리에서 끝난다. 도착 칸에 닿으면 남은 카드는 쓰지 않는다.</summary>
        public List<RobotPose> Run(out bool arrived, out bool bumped)
        {
            var path = new List<RobotPose> { Start };
            RobotPose p = Start;
            arrived = bumped = false;
            foreach (RobotCard card in cards)
            {
                if (card == RobotCard.Forward)
                {
                    int x = p.X + StepX[p.Heading], y = p.Y + StepY[p.Heading];
                    if (!IsOpen(x, y)) { bumped = true; return path; }
                    p = new RobotPose(x, y, p.Heading);
                }
                else p = new RobotPose(p.X, p.Y, (p.Heading + (card == RobotCard.Right ? 1 : 3)) % 4);
                path.Add(p);
                if (p.X == goalX && p.Y == goalY) { arrived = true; return path; }
            }
            return path;
        }

        public string Capture() => new string(cards.Select(c => (char)c).ToArray());

        public void Restore(string saved)
        {
            cards.Clear();
            foreach (char c in saved ?? "")
                if (cards.Count < Max && (c == 'F' || c == 'L' || c == 'R')) cards.Add((RobotCard)c);
        }
    }
}
