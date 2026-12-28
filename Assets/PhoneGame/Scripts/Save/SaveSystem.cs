using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PhoneGame
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int seed;
        public float px, py, pz;
        public float hp;
        public int level = 1, xp;
        public float totalDays;
        public List<string> invIds = new List<string>();
        public List<int> invCounts = new List<int>();
        public List<string> questIds = new List<string>();
        public List<int> questStates = new List<int>();
        public List<int> questProgress = new List<int>();
        public List<string> harvestedIds = new List<string>();
        public List<float> harvestedDays = new List<float>();
    }

    public static class SaveSystem
    {
        public static string FilePath => Path.Combine(Application.persistentDataPath, "phonegame_save.json");

        public static bool HasSave => File.Exists(FilePath);

        public static void Write(SaveData data)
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
                Debug.LogWarning("[PhoneGame] Save failed: " + e.Message);
            }
        }

        public static bool TryLoad(out SaveData data)
        {
            data = null;
            try
            {
                if (!File.Exists(FilePath)) return false;
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                return data != null && data.seed != 0;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PhoneGame] Load failed: " + e.Message);
                data = null;
                return false;
            }
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PhoneGame] Delete save failed: " + e.Message);
            }
        }
    }
}
