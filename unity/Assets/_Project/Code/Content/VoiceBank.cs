using System;
using System.Collections.Generic;
using UnityEngine;

namespace EscapeRoom.Content
{
    /// <summary>자막 글과 미리 만든 음성을 짝짓는다. 글이 바뀌면 음성도 다시 만들어야 한다.</summary>
    public sealed class VoiceBank : ScriptableObject
    {
        [Serializable]
        public struct Line
        {
            [TextArea] public string text;
            public AudioClip clip;
        }

        public List<Line> lines = new List<Line>();
        Dictionary<string, AudioClip> index;

        public AudioClip Find(string text)
        {
            if (index == null)
            {
                index = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
                foreach (Line l in lines) index[l.text] = l.clip;
            }
            return text != null && index.TryGetValue(text, out AudioClip clip) ? clip : null;
        }

        void OnEnable() => index = null;
    }
}
