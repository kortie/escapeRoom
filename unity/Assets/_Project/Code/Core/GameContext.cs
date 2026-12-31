using System;
using System.Collections.Generic;

namespace EscapeRoom.Core
{
    /// <summary>저장 파일에 숫자로 남으므로 값을 바꾸지 않는다.</summary>
    public enum Difficulty { Normal = 0, Easy = 1, Hard = 2 }

    /// <summary>한 판의 상태와 모듈 사이의 알림. 모듈끼리 직접 참조하지 않고 이것을 통한다.</summary>
    public sealed class GameContext
    {
        public FactStore Facts { get; } = new FactStore();

        /// <summary>퍼즐별 중간 상태. 해석은 각 퍼즐이 한다.</summary>
        public Dictionary<string, string> PuzzleStates { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        public Difficulty Difficulty { get; set; }

        /// <summary>순한 모드. 밝고 조용하며 안내 친구가 함께한다. 플레이 중에도 바꿀 수 있다.</summary>
        public bool Gentle
        {
            get => gentle;
            set { if (gentle == value) return; gentle = value; GentleChanged?.Invoke(value); }
        }
        bool gentle;

        public event Action<bool> GentleChanged;
        public event Action<string> Cued;
        public event Action Finished;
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

        /// <summary>짧은 효과음을 낸다. 어떤 소리인지는 맵 데이터가 정한다.</summary>
        public void Cue(string sound) => Cued?.Invoke(sound);

        /// <summary>출구를 나섰다. 어떤 결말인지는 맵 데이터가 정한다.</summary>
        public void Finish() => Finished?.Invoke();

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
