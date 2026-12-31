using System;
using System.Collections.Generic;
using EscapeRoom.Core;

namespace EscapeRoom.Content
{
    /// <summary>지금 풀 수 있는 첫 퍼즐의 힌트를 부를 때마다 한 단계씩 보여준다.</summary>
    public sealed class HintSelector
    {
        readonly MapDefinition map;
        readonly FactStore facts;
        readonly Dictionary<string, int> shown = new Dictionary<string, int>();

        public HintSelector(MapDefinition map, FactStore facts)
        {
            this.map = map ? map : throw new ArgumentNullException(nameof(map));
            this.facts = facts ?? throw new ArgumentNullException(nameof(facts));
        }

        public PuzzleEntry Current
        {
            get
            {
                foreach (PuzzleEntry p in map.puzzles)
                    if (!facts.Has(FactId.PuzzleSolved(p.id)) && facts.HasAll(p.requires)) return p;
                return null;
            }
        }

        public string Next(out int level, out int count)
        {
            level = count = 0;
            PuzzleEntry p = Current;
            if (p == null || p.hints.Length == 0) return null;
            shown.TryGetValue(p.id, out int used);
            int index = Math.Min(used, p.hints.Length - 1);
            shown[p.id] = used + 1;
            level = index + 1;
            count = p.hints.Length;
            return p.hints[index];
        }
    }
}
