using System;
using System.IO;
using Ludo.Logic.Data;
using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>
    /// The app's whole database: ONE JSON document in the app's private storage (Application.persistentDataPath).
    /// No server, no account, no network permission. Writes are crash-safe and the previous version is kept as a .bak
    /// that is used automatically if the main file is ever unreadable (see AtomicFile). Data is cleared by
    /// Android Settings > Apps > this app > Storage > Clear data, or by uninstalling.
    /// </summary>
    public static class SaveStore
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, "ludo_save.json");

        static bool Parses(string text)
        {
            try { return JsonUtility.FromJson<SaveData>(text) != null; }
            catch (Exception) { return false; }
        }

        public static SaveData Load(int themeCount)
        {
            SaveData data = null;
            try
            {
                string text = AtomicFile.Read(FilePath, Parses);
                if (text != null) data = JsonUtility.FromJson<SaveData>(text);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Save unreadable, starting fresh: " + e.Message);
            }
            if (data == null) data = new SaveData();
            data.Normalize(themeCount);
            return data;
        }

        public static void Save(SaveData data)
        {
            try { AtomicFile.Write(FilePath, JsonUtility.ToJson(data)); }
            catch (Exception e) { Debug.LogWarning("Save failed: " + e.Message); }
        }
    }
}
