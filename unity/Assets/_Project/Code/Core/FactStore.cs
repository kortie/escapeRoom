using System;
using System.Collections.Generic;

namespace EscapeRoom.Core
{
    /// <summary>게임 진행을 나타내는 "사실"의 집합. 문, 대사, 힌트, 저장이 모두 이것만 참조한다.</summary>
    public sealed class FactStore
    {
        readonly HashSet<string> facts = new HashSet<string>(StringComparer.Ordinal);

        public event Action<string> Added;

        public IEnumerable<string> All => facts;
        public int Count => facts.Count;

        public bool Has(string fact) => facts.Contains(fact);

        public bool HasAll(IReadOnlyList<string> required)
        {
            if (required == null) return true;
            for (int i = 0; i < required.Count; i++)
                if (!facts.Contains(required[i])) return false;
            return true;
        }

        /// <returns>새로 추가되었으면 true. 이미 있으면 알림 없이 false.</returns>
        public bool Set(string fact)
        {
            if (string.IsNullOrWhiteSpace(fact)) throw new ArgumentException("fact가 비어 있습니다.", nameof(fact));
            if (!facts.Add(fact)) return false;
            Added?.Invoke(fact);
            return true;
        }

        /// <summary>저장된 내용으로 교체한다. 과거의 연출이 다시 실행되지 않도록 알리지 않는다.</summary>
        public void Load(IEnumerable<string> saved)
        {
            facts.Clear();
            if (saved == null) return;
            foreach (string f in saved)
                if (!string.IsNullOrWhiteSpace(f)) facts.Add(f);
        }
    }

    /// <summary>사실 이름 규칙. 출시 후에는 바꾸지 않는다.</summary>
    public static class FactId
    {
        public static string ItemOwned(string id) => "item." + id + ".owned";
        public static string ItemUsed(string id) => "item." + id + ".used";
        public static string ClueFound(string id) => "clue." + id + ".found";
        public static string PuzzleSolved(string id) => "puzzle." + id + ".solved";
        public static string EndingSeen(string id) => "ending." + id + ".seen";
        public static string StoryDone(string id) => "story." + id + ".done";
    }
}
