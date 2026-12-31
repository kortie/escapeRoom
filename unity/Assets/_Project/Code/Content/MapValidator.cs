using System.Collections.Generic;
using EscapeRoom.Core;

namespace EscapeRoom.Content
{
    /// <summary>맵 데이터의 실수를 찾는다. 테스트와 빌드 전에 실행한다.</summary>
    public static class MapValidator
    {
        public static List<string> Validate(MapDefinition map)
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(map.id)) errors.Add("맵 ID가 없습니다.");
            var ids = new HashSet<string>();
            void Id(string kind, string id)
            {
                if (string.IsNullOrWhiteSpace(id)) errors.Add(kind + " ID가 비어 있습니다.");
                else if (!ids.Add(kind + ":" + id)) errors.Add(kind + " ID 중복: " + id);
            }

            var possible = new HashSet<string>();
            foreach (ItemEntry i in map.items)
            {
                Id("item", i.id);
                possible.Add(FactId.ItemOwned(i.id));
                possible.Add(FactId.ItemUsed(i.id));
            }
            foreach (ClueEntry c in map.clues)
            {
                Id("clue", c.id);
                possible.Add(FactId.ClueFound(c.id));
                if (string.IsNullOrWhiteSpace(c.text)) errors.Add("단서 내용 없음: " + c.id);
            }
            foreach (PuzzleEntry p in map.puzzles)
            {
                Id("puzzle", p.id);
                possible.Add(FactId.PuzzleSolved(p.id));
                if (p.hints.Length != 3) errors.Add("힌트는 3개여야 합니다: " + p.id);
            }
            foreach (StoryEntry s in map.stories)
            {
                Id("story", s.id);
                possible.Add(FactId.StoryDone(s.id));
                if (s.lines.Length == 0) errors.Add("대사 없음: " + s.id);
            }

            foreach (PuzzleEntry p in map.puzzles)
                foreach (string f in p.requires)
                    if (!possible.Contains(f)) errors.Add($"퍼즐 {p.id}의 조건을 만들 수 없습니다: {f}");
            foreach (StoryEntry s in map.stories)
                foreach (string f in s.requires)
                    if (!possible.Contains(f)) errors.Add($"이야기 {s.id}의 조건을 만들 수 없습니다: {f}");
            if (string.IsNullOrEmpty(map.endFact) || !possible.Contains(map.endFact))
                errors.Add("끝나는 조건을 만들 수 없습니다: " + map.endFact);
            return errors;
        }
    }
}
