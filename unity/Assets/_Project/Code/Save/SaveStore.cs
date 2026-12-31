using System;
using System.Collections.Generic;
using System.IO;
using EscapeRoom.Core;
using UnityEngine;

namespace EscapeRoom.Save
{
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        [Serializable]
        public struct PuzzleState { public string id, state; }

        public int version = CurrentVersion;
        public string mapId;
        public List<string> facts = new List<string>();
        public List<PuzzleState> puzzles = new List<PuzzleState>();
        public Vector3 position;
        public float yaw;
        public int difficulty;
        public bool gentle;

        public static SaveData Capture(string mapId, GameContext game, Vector3 position, float yaw)
        {
            var data = new SaveData { mapId = mapId, position = position, yaw = yaw, difficulty = (int)game.Difficulty, gentle = game.Gentle };
            data.facts.AddRange(game.Facts.All);
            data.facts.Sort(StringComparer.Ordinal);
            foreach (var p in game.PuzzleStates) data.puzzles.Add(new PuzzleState { id = p.Key, state = p.Value });
            return data;
        }

        public void Apply(GameContext game)
        {
            game.Difficulty = Enum.IsDefined(typeof(Difficulty), difficulty) ? (Difficulty)difficulty : Difficulty.Normal;
            game.Gentle = gentle;
            game.Facts.Load(facts);
            game.PuzzleStates.Clear();
            foreach (PuzzleState p in puzzles)
                if (!string.IsNullOrEmpty(p.id)) game.PuzzleStates[p.id] = p.state;
        }
    }

    /// <summary>임시 파일에 쓴 뒤 교체하고, 직전 저장을 백업으로 남긴다.</summary>
    public sealed class SaveStore
    {
        readonly string path;
        string Temp => path + ".tmp";
        string Backup => path + ".bak";

        public SaveStore(string directory, string mapId)
        {
            Directory.CreateDirectory(directory);
            path = Path.Combine(directory, mapId + ".save.json");
        }

        public bool Exists => TryLoad(out _);

        public void Save(SaveData data)
        {
            File.WriteAllText(Temp, JsonUtility.ToJson(data));
            if (File.Exists(path)) File.Replace(Temp, path, Backup);
            else File.Move(Temp, path);
        }

        public bool TryLoad(out SaveData data) => TryRead(path, out data) || TryRead(Backup, out data);

        public void Delete()
        {
            File.Delete(path);
            File.Delete(Backup);
            File.Delete(Temp);
        }

        static bool TryRead(string file, out SaveData data)
        {
            data = null;
            if (!File.Exists(file)) return false;
            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(file));
            }
            catch (Exception e) when (e is ArgumentException || e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"저장 파일을 읽지 못했습니다: {Path.GetFileName(file)} ({e.Message})");
            }
            // 더 새로운 앱이 만든 저장은 잘못 해석하지 않도록 읽지 않는다.
            if (data == null || data.version < 1 || data.version > SaveData.CurrentVersion || string.IsNullOrEmpty(data.mapId))
            {
                data = null;
                return false;
            }
            return true;
        }
    }
}
