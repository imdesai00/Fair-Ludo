using System;
using System.IO;

namespace Ludo.Logic.Data
{
    /// <summary>
    /// Crash-safe local storage for one text file. The app's whole "database" is a single JSON document, so what matters
    /// is that a power cut or kill mid-write can never destroy the player's data:
    ///   write path.tmp  ->  keep the previous good file as path.bak  ->  swap the new one in.
    /// Reading falls back to path.bak when the main file is missing or fails validation.
    /// </summary>
    public static class AtomicFile
    {
        public static string BackupPath(string path) => path + ".bak";
        public static string TempPath(string path) => path + ".tmp";

        public static void Write(string path, string text)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("path required", nameof(path));
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            string tmp = TempPath(path);
            File.WriteAllText(tmp, text);

            if (File.Exists(path))
            {
                File.Copy(path, BackupPath(path), true);   // the previous version survives whatever happens next
                File.Delete(path);
            }
            File.Move(tmp, path);
        }

        /// <summary>
        /// Returns the first of (main file, backup) that exists AND passes <paramref name="isValid"/>, or null.
        /// A stray .tmp from an interrupted write is never read.
        /// </summary>
        public static string Read(string path, Func<string, bool> isValid)
        {
            foreach (string candidate in new[] { path, BackupPath(path) })
            {
                try
                {
                    if (!File.Exists(candidate)) continue;
                    string text = File.ReadAllText(candidate);
                    if (isValid == null || isValid(text)) return text;
                }
                catch (IOException) { /* unreadable: try the next candidate */ }
                catch (UnauthorizedAccessException) { }
            }
            return null;
        }
    }
}
