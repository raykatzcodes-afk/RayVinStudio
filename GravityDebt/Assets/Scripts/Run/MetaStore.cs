using System;
using System.IO;
using UnityEngine;

namespace GravityDebt.Run
{
    /// <summary>Keeps MetaProgress in one file, with the previous save beside it as a backup.</summary>
    public sealed class MetaStore
    {
        readonly string path;
        string TempPath => path + ".tmp";
        string BackupPath => path + ".bak";

        public MetaStore(string path) { this.path = path; }

        /// <summary>The player's save. Automated batch-mode runs get a file of their own, so they never touch it.</summary>
        public static MetaStore Default() => new MetaStore(Path.Combine(Application.persistentDataPath,
            Application.isBatchMode ? "progress-automated.json" : "progress.json"));

        /// <summary>Never throws: falls back to the backup, then to fresh progress.</summary>
        public MetaProgress Load()
        {
            if (TryLoad(path, out var progress) || TryLoad(BackupPath, out progress)) return progress;
            return new MetaProgress();
        }

        /// <summary>Writes a temporary file, then swaps it in, so a crash cannot leave half a save.</summary>
        public bool Save(MetaProgress progress)
        {
            try
            {
                string folder = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                File.WriteAllText(TempPath, progress.ToJson());
                if (File.Exists(path)) File.Replace(TempPath, path, BackupPath);
                else File.Move(TempPath, path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Could not save progress: " + e.Message);
                return false;
            }
        }

        static bool TryLoad(string file, out MetaProgress progress)
        {
            progress = null;
            try
            {
                if (!File.Exists(file)) return false;
                if (MetaProgress.TryFromJson(File.ReadAllText(file), out progress)) return true;
                Debug.LogWarning("Ignoring an unreadable save file: " + file);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Could not read progress: " + e.Message);
            }
            return false;
        }
    }
}
