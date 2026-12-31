using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using EscapeRoom.Content;
using EscapeRoom.Gameplay;
using UnityEditor;
using UnityEngine;

namespace EscapeRoom.Editor
{
    /// <summary>자막으로 나올 수 있는 모든 글을 모아 음성과 짝짓는다. 음성은 tools/audio/make_voice.py가 만든다.</summary>
    public static class VoiceTools
    {
        const string ListFolder = "../tools/audio/lines";

        [Serializable] sealed class LineList { public List<LineFile> lines = new List<LineFile>(); }
        [Serializable] sealed class LineFile { public string file; public string text; }

        /// <summary>글이 바뀌면 파일 이름도 바뀌어 옛 음성이 새 글에 붙지 않는다.</summary>
        public static string FileName(string text)
        {
            using SHA1 sha = SHA1.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text)), 0, 6).Replace("-", "").ToLowerInvariant();
        }

        /// <summary>열려 있는 씬과 맵 데이터에서 말할 수 있는 글을 모두 찾는다.</summary>
        public static List<string> Collect(MapDefinition map)
        {
            var found = new List<string>(CommonLines.All);
            found.AddRange(map.stories.SelectMany(s => s.lines));
            found.AddRange(map.puzzles.SelectMany(p => p.hints));
            found.AddRange(map.items.Select(i => i.description));
            found.AddRange(map.endings.SelectMany(e => e.lines));
            foreach (Interactable target in UnityEngine.Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include))
            {
                SerializedProperty p = new SerializedObject(target).GetIterator();
                while (p.NextVisible(true))
                    if (p.propertyType == SerializedPropertyType.String && (p.name == "text" || p.name.EndsWith("Text") || p.propertyPath.Contains("Texts.Array"))) found.Add(p.stringValue);
            }
            return found.Where(t => !string.IsNullOrEmpty(t)).Distinct().OrderBy(t => t, StringComparer.Ordinal).ToList();
        }

        public static VoiceBank Bind(MapDefinition map, string folder, string prefix)
        {
            string bankPath = $"{folder}/{prefix}_Voices.asset", listPath = $"{ListFolder}/{prefix}.json";
            var bank = AssetDatabase.LoadAssetAtPath<VoiceBank>(bankPath);
            if (!bank)
            {
                bank = ScriptableObject.CreateInstance<VoiceBank>();
                AssetDatabase.CreateAsset(bank, bankPath);
            }
            List<string> texts = Collect(map);
            bank.lines = texts.Select(t => new VoiceBank.Line { text = t, clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{folder}/Audio/Voice/{FileName(t)}.ogg") }).ToList();
            EditorUtility.SetDirty(bank);
            var list = new LineList { lines = texts.Select(t => new LineFile { file = FileName(t), text = t }).ToList() };
            if (Directory.Exists(ListFolder)) File.WriteAllText(listPath, JsonUtility.ToJson(list, true) + "\n");
            int missing = bank.lines.Count(l => !l.clip);
            if (missing > 0) Debug.LogWarning($"음성이 없는 글 {missing}/{texts.Count}개. tools/audio/make_voice.py를 실행한 뒤 다시 만드세요.");
            return bank;
        }
    }
}
