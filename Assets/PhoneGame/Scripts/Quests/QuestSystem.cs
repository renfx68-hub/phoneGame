using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PhoneGame
{
    public class QuestSystem
    {
        readonly Inventory inv;
        readonly Dictionary<string, QuestState> states = new Dictionary<string, QuestState>();
        readonly Dictionary<string, int> progress = new Dictionary<string, int>();

        public QuestSystem(Inventory inventory)
        {
            inv = inventory;
            GameEvents.EnemyKilled += OnEnemyKilled;
            GameEvents.ItemCrafted += OnItemCrafted;
        }

        public QuestState State(string id) => states.TryGetValue(id, out var s) ? s : QuestState.NotStarted;

        public int Progress(QuestDef q)
        {
            int p = q.type == QuestType.Collect ? inv.Count(q.item) : (progress.TryGetValue(q.id, out int v) ? v : 0);
            return Mathf.Min(p, q.amount);
        }

        public bool IsReady(QuestDef q) => State(q.id) == QuestState.Active && Progress(q) >= q.amount;

        public bool IsAvailable(QuestDef q) =>
            State(q.id) == QuestState.NotStarted && (string.IsNullOrEmpty(q.prereq) || State(q.prereq) == QuestState.Completed);

        QuestDef Find(string npc, Func<QuestDef, bool> pred)
        {
            foreach (var q in QuestDatabase.All)
                if (q.giver == npc && pred(q)) return q;
            return null;
        }

        public QuestDef GetTurnIn(string npc) => Find(npc, IsReady);
        public QuestDef GetAvailable(string npc) => Find(npc, IsAvailable);
        public QuestDef GetActive(string npc) => Find(npc, q => State(q.id) == QuestState.Active);

        /// <summary>0 = nothing, 1 = new quest, 2 = ready to turn in, 3 = in progress.</summary>
        public int MarkerFor(string npc)
        {
            if (GetTurnIn(npc) != null) return 2;
            if (GetAvailable(npc) != null) return 1;
            if (GetActive(npc) != null) return 3;
            return 0;
        }

        public void Accept(QuestDef q)
        {
            if (!IsAvailable(q)) return;
            states[q.id] = QuestState.Active;
            progress[q.id] = 0;
            GameEvents.RaiseToast($"接受任务：{q.title}");
            GameEvents.RaiseQuestsChanged();
        }

        public bool TurnIn(QuestDef q)
        {
            if (!IsReady(q)) return false;
            if (q.type == QuestType.Collect && !inv.Remove(q.item, q.amount)) return false;
            states[q.id] = QuestState.Completed;
            GameEvents.RaiseToast($"任务完成：{q.title}  +{q.rewardXp} 经验");
            foreach (var r in q.rewards) inv.Add(r.item, r.count);
            if (PlayerStats.Instance != null) PlayerStats.Instance.AddXp(q.rewardXp);
            GameEvents.RaiseQuestsChanged();
            return true;
        }

        void OnEnemyKilled(EnemyType t) => Advance(q => q.type == QuestType.Kill && q.enemy == t, 1);
        void OnItemCrafted(ItemId id, int n) => Advance(q => q.type == QuestType.Craft && q.item == id, n);

        void Advance(Func<QuestDef, bool> match, int n)
        {
            bool changed = false;
            foreach (var q in QuestDatabase.All)
            {
                if (State(q.id) != QuestState.Active || !match(q)) continue;
                int before = progress.TryGetValue(q.id, out int v) ? v : 0;
                progress[q.id] = before + n;
                changed = true;
                if (before < q.amount && before + n >= q.amount)
                    GameEvents.RaiseToast($"任务目标达成：{q.title}，回去找{QuestDatabase.GiverName(q.giver)}吧");
            }
            if (changed) GameEvents.RaiseQuestsChanged();
        }

        public string Objective(QuestDef q)
        {
            int p = Progress(q);
            switch (q.type)
            {
                case QuestType.Collect: return $"收集 {ItemDatabase.Name(q.item)} {p}/{q.amount}";
                case QuestType.Kill: return $"击败 {Enemy.DisplayName(q.enemy)} {p}/{q.amount}";
                default: return $"制作 {ItemDatabase.Name(q.item)} {p}/{q.amount}";
            }
        }

        public string RewardText(QuestDef q)
        {
            var sb = new StringBuilder($"{q.rewardXp} 经验");
            foreach (var r in q.rewards) sb.Append($"、{ItemDatabase.Name(r.item)}×{r.count}");
            return sb.ToString();
        }

        public string TrackerText()
        {
            var sb = new StringBuilder();
            int shown = 0;
            foreach (var q in QuestDatabase.All)
            {
                if (State(q.id) != QuestState.Active) continue;
                if (shown++ >= 3) break;
                bool ready = IsReady(q);
                sb.Append("<b>").Append(q.title).Append("</b>");
                if (ready) sb.Append("  <color=#7CFC00>（可提交）</color>");
                sb.Append("\n  ").Append(Objective(q)).Append('\n');
            }
            if (shown == 0)
            {
                bool any = false;
                foreach (var q in QuestDatabase.All) if (IsAvailable(q)) { any = true; break; }
                sb.Append(any ? "<color=#FFD700>村民头顶的黄色标记表示有新任务</color>" : "自由探索这片大陆吧！");
            }
            return sb.ToString().TrimEnd();
        }

        public void Export(SaveData d)
        {
            d.questIds.Clear();
            d.questStates.Clear();
            d.questProgress.Clear();
            foreach (var kv in states)
            {
                d.questIds.Add(kv.Key);
                d.questStates.Add((int)kv.Value);
                d.questProgress.Add(progress.TryGetValue(kv.Key, out int p) ? p : 0);
            }
        }

        public void Import(SaveData d)
        {
            states.Clear();
            progress.Clear();
            int n = Mathf.Min(d.questIds.Count, Mathf.Min(d.questStates.Count, d.questProgress.Count));
            for (int i = 0; i < n; i++)
            {
                states[d.questIds[i]] = (QuestState)d.questStates[i];
                progress[d.questIds[i]] = d.questProgress[i];
            }
        }
    }
}
