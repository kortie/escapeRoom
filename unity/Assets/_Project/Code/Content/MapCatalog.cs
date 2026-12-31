using System;
using System.Collections.Generic;
using UnityEngine;

namespace EscapeRoom.Content
{
    /// <summary>맵 선택 화면에 필요한 것만 담는다. 맵의 소리와 그림을 함께 읽어 들이지 않는다.</summary>
    [Serializable]
    public sealed class MapCard
    {
        public string id;
        public string title;
        [TextArea] public string summary;
        [Range(0, 3)] public int spookiness;
        public string scene;
        public Texture2D picture;
    }

    public sealed class MapCatalog : ScriptableObject
    {
        public List<MapCard> maps = new List<MapCard>();
    }
}
