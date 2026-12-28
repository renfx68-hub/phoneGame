using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PhoneGame
{
    public class Inventory
    {
        readonly Dictionary<ItemId, int> counts = new Dictionary<ItemId, int>();

        public int Count(ItemId id) => counts.TryGetValue(id, out int c) ? c : 0;

        public IEnumerable<KeyValuePair<ItemId, int>> Items => counts.OrderBy(k => (int)k.Key);

        public bool IsEmpty => counts.Count == 0;

        public void Add(ItemId id, int n, bool toast = true)
        {
            if (n <= 0 || id == ItemId.None) return;
            counts[id] = Count(id) + n;
            if (toast) GameEvents.RaiseToast($"+{n} {ItemDatabase.Name(id)}");
            GameEvents.RaiseInventoryChanged();
        }

        public bool Remove(ItemId id, int n)
        {
            int c = Count(id);
            if (c < n) return false;
            c -= n;
            if (c == 0) counts.Remove(id); else counts[id] = c;
            GameEvents.RaiseInventoryChanged();
            return true;
        }

        public ItemDef BestWeapon()
        {
            ItemDef best = null;
            foreach (var kv in counts)
            {
                var d = ItemDatabase.Get(kv.Key);
                if (d.kind == ItemKind.Weapon && (best == null || d.damage > best.damage)) best = d;
            }
            return best;
        }

        public ItemDef BestTool()
        {
            ItemDef best = null;
            foreach (var kv in counts)
            {
                var d = ItemDatabase.Get(kv.Key);
                if (d.kind == ItemKind.Tool && (best == null || d.toolTier > best.toolTier)) best = d;
            }
            return best;
        }

        public int ToolTier => BestTool()?.toolTier ?? 0;

        public bool Use(ItemId id)
        {
            var d = ItemDatabase.Get(id);
            var stats = PlayerStats.Instance;
            if (d.kind != ItemKind.Consumable || stats == null || stats.IsDead) return false;
            if (stats.Hp >= stats.MaxHp - 0.01f)
            {
                GameEvents.RaiseToast("生命值已满");
                return false;
            }
            if (!Remove(id, 1)) return false;
            stats.Heal(d.heal);
            GameEvents.RaiseToast($"使用了 {d.name}，恢复 {d.heal:0} 生命");
            return true;
        }

        public void Export(SaveData d)
        {
            d.invIds.Clear();
            d.invCounts.Clear();
            foreach (var kv in counts)
            {
                d.invIds.Add(kv.Key.ToString());
                d.invCounts.Add(kv.Value);
            }
        }

        public void Import(SaveData d)
        {
            counts.Clear();
            int n = Mathf.Min(d.invIds.Count, d.invCounts.Count);
            for (int i = 0; i < n; i++)
                if (Enum.TryParse(d.invIds[i], out ItemId id) && d.invCounts[i] > 0) counts[id] = d.invCounts[i];
        }
    }
}
