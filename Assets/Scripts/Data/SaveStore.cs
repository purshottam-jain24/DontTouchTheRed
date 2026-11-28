using System;
using System.IO;
using UnityEngine;

namespace DTTR.Data
{
    /// <summary>
    /// Loads and saves <see cref="SaveData"/> as JSON in the app's private storage.
    /// Writes are atomic (temp file, then swap) and the previous file is kept as a backup,
    /// so a crash or power loss mid-save can never wipe the player's progress.
    /// </summary>
    public sealed class SaveStore
    {
        readonly string _path;
        readonly string _tmp;
        readonly string _backup;

        public SaveData Data { get; private set; }

        public SaveStore(string directory = null)
        {
            directory ??= Application.persistentDataPath;
            _path = Path.Combine(directory, "save.json");
            _tmp = _path + ".tmp";
            _backup = _path + ".bak";
        }

        public SaveData Load()
        {
            Data = TryRead(_path) ?? TryRead(_backup) ?? new SaveData();
            Data.daily ??= new DTTR.Game.DailyRecord(); // saves from before Phase 3
            Data.version = SaveData.CurrentVersion;
            return Data;
        }

        public void Save()
        {
            if (Data == null) return;
            try
            {
                File.WriteAllText(_tmp, JsonUtility.ToJson(Data));
                if (File.Exists(_path))
                {
                    if (File.Exists(_backup)) File.Delete(_backup);
                    File.Move(_path, _backup);
                }
                File.Move(_tmp, _path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Save failed: " + e.Message);
            }
        }

        static SaveData TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not read " + Path.GetFileName(path) + ": " + e.Message);
                return null;
            }
        }
    }
}
