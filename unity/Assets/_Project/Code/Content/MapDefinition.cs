using System;
using System.Collections.Generic;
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

    /// <summary>맵 하나의 글과 진행 데이터. 물체 배치는 씬이 맡는다.</summary>
    [CreateAssetMenu(menuName = "Escape Room/Map Definition")]
    public sealed class MapDefinition : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea] public string summary;
        [Range(0, 3)] public int spookiness;
        [Tooltip("이 사실이 생기면 맵이 끝난다.")] public string endFact;
        [Tooltip("이 사실이 생기면 음악에 주제 선율이 들어온다.")] public string themeFact;
        public AudioClip musicBed;
        public AudioClip musicTheme;
        public AudioClip ambience;
        public VoiceBank voices;
        public string endTitle;
        [TextArea] public string endText;
        public List<ItemEntry> items = new List<ItemEntry>();
        public List<ClueEntry> clues = new List<ClueEntry>();
        public List<PuzzleEntry> puzzles = new List<PuzzleEntry>();
        public List<StoryEntry> stories = new List<StoryEntry>();

        public ItemEntry FindItem(string itemId) => items.Find(i => i.id == itemId);
        public ClueEntry FindClue(string clueId) => clues.Find(c => c.id == clueId);
    }
}
