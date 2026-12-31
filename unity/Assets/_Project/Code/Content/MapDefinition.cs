using System;
using System.Collections.Generic;
using EscapeRoom.Core;
using UnityEngine;

namespace EscapeRoom.Content
{
    [Serializable]
    public sealed class ItemEntry
    {
        public string id;
        public string title;
        [TextArea] public string description;
    }

    [Serializable]
    public sealed class ClueEntry
    {
        public string id;
        public string title;
        [TextArea] public string text;
    }

    [Serializable]
    public sealed class PuzzleEntry
    {
        public string id;
        public string title;
        [Tooltip("이 사실들이 모두 있어야 힌트 대상이 된다.")] public string[] requires = Array.Empty<string>();
        [Tooltip("시선 유도 → 방향 → 정답 순서로 3개.")] [TextArea] public string[] hints = Array.Empty<string>();
    }

    [Serializable]
    public sealed class StoryEntry
    {
        public string id;
        public string[] requires = Array.Empty<string>();
        [TextArea] public string[] lines = Array.Empty<string>();
    }

    /// <summary>효과음. id로 부르거나 fact가 생길 때 난다.</summary>
    [Serializable]
    public sealed class SoundEntry
    {
        public string id;
        public string fact;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
        [Min(0f)] public float delay;
        [Tooltip("순한 모드에서 곱하는 크기.")] [Range(0f, 1f)] public float gentle = 1f;
    }

    /// <summary>맵을 이루는 공간. 클리어한 뒤에는 골라서 다시 갈 수 있다.</summary>
    [Serializable]
    public sealed class ZoneEntry
    {
        public string id;
        public string title;
        public Vector3 entry;
        public float yaw;
        [Tooltip("이 사실이 있어야 갈 수 있다. 비우면 처음부터 열려 있다.")] public string requires;
    }

    /// <summary>결말. 목록에서 조건이 맞는 첫 번째를 쓴다. 마지막은 조건 없이 둔다.</summary>
    [Serializable]
    public sealed class EndingEntry
    {
        public string id;
        public string title;
        public string[] requires = Array.Empty<string>();
        [TextArea] public string[] lines = Array.Empty<string>();
        [TextArea] public string text;
    }

    /// <summary>맵 하나의 글과 진행 데이터. 물체 배치는 씬이 맡는다.</summary>
    [CreateAssetMenu(menuName = "Escape Room/Map Definition")]
    public sealed class MapDefinition : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea] public string summary;
        [Range(0, 3)] public int spookiness;
        [Tooltip("출구를 나서면 생기는 사실.")] public string endFact;
        [Tooltip("이 사실이 생기면 음악에 주제 선율이 들어온다.")] public string themeFact;
        public AudioClip musicBed;
        public AudioClip musicTheme;
        public AudioClip ambience;
        [Tooltip("이 사실이 생기면 주변 소리가 두 번째 것으로 바뀐다.")] public string calmFact;
        public AudioClip calmAmbience;
        [Tooltip("이 사실이 생기면 반복되는 소리(시계 초침 등)가 더해진다.")] public string pulseFact;
        public AudioClip pulse;
        public List<SoundEntry> sounds = new List<SoundEntry>();
        public VoiceBank voices;
        public List<ItemEntry> items = new List<ItemEntry>();
        public List<ClueEntry> clues = new List<ClueEntry>();
        public List<PuzzleEntry> puzzles = new List<PuzzleEntry>();
        public List<StoryEntry> stories = new List<StoryEntry>();
        [Tooltip("가방에 넣지 않고 모으는 것. 모두 모으면 결말이 달라진다.")] public List<ItemEntry> collectibles = new List<ItemEntry>();
        public string collectibleTitle;
        public List<ZoneEntry> zones = new List<ZoneEntry>();
        public List<EndingEntry> endings = new List<EndingEntry>();

        public ItemEntry FindItem(string itemId) => items.Find(i => i.id == itemId) ?? collectibles.Find(i => i.id == itemId);
        public EndingEntry PickEnding(FactStore facts) => endings.Find(e => facts.HasAll(e.requires));
        public ClueEntry FindClue(string clueId) => clues.Find(c => c.id == clueId);
    }
}
