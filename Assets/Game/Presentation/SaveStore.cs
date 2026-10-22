using System;
using System.IO;
using Ludo.Logic;
using UnityEngine;

namespace Ludo.Presentation
{
    [Serializable]
    public sealed class SaveData
    {
        public int Version = 1;
        public DiceStatsData Lifetime = new DiceStatsData();
        public int Theme;
        public float MusicVolume = 0.6f;
        public float SfxVolume = 0.9f;
        public bool Haptics = true;
        public bool ReduceMotion;
        public bool HasMatch;
        public GameSnapshot Match;
        /// <summary>0 = human, 1 = bot (per seat).</summary>
        public int[] SeatKinds = new int[Board.SeatCount];
        /// <summary>BotDifficulty per seat.</summary>
        public int[] BotLevels = new int[Board.SeatCount];
    }

    public static class SaveStore
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, "ludo_save.json");

        public static SaveData Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return new SaveData();
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                if (data == null || data.Version != 1) return new SaveData();
                if (data.Lifetime == null) data.Lifetime = new DiceStatsData();
                data.Lifetime.Normalize();
                if (data.SeatKinds == null || data.SeatKinds.Length != Board.SeatCount) data.SeatKinds = new int[Board.SeatCount];
                if (data.BotLevels == null || data.BotLevels.Length != Board.SeatCount) data.BotLevels = new int[Board.SeatCount];
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Save unreadable, starting fresh: " + e.Message);
                return new SaveData();
            }
        }

        /// <summary>Write-then-swap so killing the app mid-write cannot leave a half-written save.</summary>
        public static void Save(SaveData data)
        {
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Save failed: " + e.Message);
            }
        }
    }
}
