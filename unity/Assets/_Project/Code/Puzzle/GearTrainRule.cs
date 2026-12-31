using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace EscapeRoom.Puzzle
{
    public enum GearFit { Meshes, TooBig, TooSmall, NoRoom }

    /// <summary>
    /// 한 줄로 놓인 축에 톱니바퀴를 끼우는 규칙. 이웃한 두 바퀴의 톱니 수 합이 축 간격과 같아야 맞물리고,
    /// 구동축에서 끝까지의 회전비가 맞아야 풀린다.
    /// </summary>
    public sealed class GearTrainRule
    {
        readonly int driver, ratio;
        readonly int[] spacing;
        readonly List<int> placed = new List<int>();

        public IReadOnlyList<int> Placed => placed;
        public int Slots => spacing.Length;

        /// <param name="driver">구동축의 톱니 수</param>
        /// <param name="spacing">이웃한 축 사이에 들어갈 두 바퀴의 톱니 수 합</param>
        /// <param name="ratio">구동축이 몇 번 돌 때 끝이 한 번 도는가</param>
        public GearTrainRule(int driver, IReadOnlyList<int> spacing, int ratio)
        {
            if (driver <= 0 || ratio <= 0 || spacing == null || spacing.Count == 0) throw new ArgumentException("톱니 설정이 잘못됐습니다.");
            this.driver = driver;
            this.spacing = spacing.ToArray();
            this.ratio = ratio;
        }

        public bool IsSolved => placed.Count == spacing.Length && placed.Select((_, i) => i).All(Meshes) && placed[placed.Count - 1] == driver * ratio;

        bool Meshes(int slot) => Before(slot) + placed[slot] == spacing[slot];
        int Before(int slot) => slot == 0 ? driver : placed[slot - 1];

        /// <summary>첫 빈 축에 끼운다. 너무 크면 들어가지 않고, 작으면 끼워지지만 헛돈다.</summary>
        public GearFit Place(int teeth)
        {
            if (placed.Count >= spacing.Length || placed.Contains(teeth)) return GearFit.NoRoom;
            int sum = Before(placed.Count) + teeth;
            if (sum > spacing[placed.Count]) return GearFit.TooBig;
            placed.Add(teeth);
            return sum == spacing[placed.Count - 1] ? GearFit.Meshes : GearFit.TooSmall;
        }

        /// <summary>뺀 바퀴보다 바깥쪽에 있는 것도 함께 뺀다.</summary>
        public bool Remove(int teeth)
        {
            int i = placed.IndexOf(teeth);
            if (i < 0) return false;
            placed.RemoveRange(i, placed.Count - i);
            return true;
        }

        public string Capture() => string.Join(",", placed);

        public void Restore(string saved)
        {
            placed.Clear();
            if (string.IsNullOrEmpty(saved)) return;
            foreach (string s in saved.Split(','))
                if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int teeth)) Place(teeth);
        }
    }
}
