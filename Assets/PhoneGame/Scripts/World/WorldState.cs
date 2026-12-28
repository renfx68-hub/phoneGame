using System.Collections.Generic;
using UnityEngine;

namespace PhoneGame
{
    /// <summary>Remembers harvested resource nodes so they stay gone until they respawn.</summary>
    public class WorldState
    {
        public const float RespawnDays = 2f;
        readonly Dictionary<string, float> harvested = new Dictionary<string, float>();

        static float Now => DayNightCycle.Instance != null ? DayNightCycle.Instance.TotalDays : 0f;

        public bool IsHarvested(string id)
        {
            if (!harvested.TryGetValue(id, out float day)) return false;
            if (Now - day >= RespawnDays)
            {
                harvested.Remove(id);
                return false;
            }
            return true;
        }

        public void MarkHarvested(string id) => harvested[id] = Now;

        public void Export(SaveData d)
        {
            d.harvestedIds.Clear();
            d.harvestedDays.Clear();
            foreach (var kv in harvested)
            {
                d.harvestedIds.Add(kv.Key);
                d.harvestedDays.Add(kv.Value);
            }
        }

        public void Import(SaveData d)
        {
            harvested.Clear();
            int n = Mathf.Min(d.harvestedIds.Count, d.harvestedDays.Count);
            for (int i = 0; i < n; i++) harvested[d.harvestedIds[i]] = d.harvestedDays[i];
        }
    }
}
