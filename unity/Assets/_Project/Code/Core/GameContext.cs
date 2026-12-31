using System;
using System.Collections.Generic;

namespace EscapeRoom.Core
{
    /// <summary>한 판의 상태와 모듈 사이의 알림. 모듈끼리 직접 참조하지 않고 이것을 통한다.</summary>
    public sealed class GameContext
    {
        public FactStore Facts { get; } = new FactStore();

        /// <summary>퍼즐별 중간 상태. 해석은 각 퍼즐이 한다.</summary>
        public Dictionary<string, string> PuzzleStates { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        public event Action<string> Said;
        public event Action<string> Narrated;
        public event Action<string> ClueFound;
        public event Action<string> ItemGained;
        public event Action SaveRequested;

        /// <summary>조작에 대한 반응. 바로 보여준다.</summary>
        public void Say(string text)
        {
            if (!string.IsNullOrEmpty(text)) Said?.Invoke(text);
        }

        /// <summary>이야기 대사. 앞선 말이 끝난 뒤 차례로 보여준다.</summary>
        public void Narrate(string text)
        {
            if (!string.IsNullOrEmpty(text)) Narrated?.Invoke(text);
        }

        public bool Owns(string item) => Facts.Has(FactId.ItemOwned(item)) && !Facts.Has(FactId.ItemUsed(item));

        public void GiveItem(string item)
        {
            if (!Facts.Set(FactId.ItemOwned(item))) return;
            ItemGained?.Invoke(item);
            RequestSave();
        }

        public bool UseItem(string item)
        {
            if (!Owns(item)) return false;
            Facts.Set(FactId.ItemUsed(item));
            RequestSave();
            return true;
        }

        public void FindClue(string clue)
        {
            if (!Facts.Set(FactId.ClueFound(clue))) return;
            ClueFound?.Invoke(clue);
            RequestSave();
        }

        public void RequestSave() => SaveRequested?.Invoke();
    }
}
