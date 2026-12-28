using System;

namespace PhoneGame
{
    /// <summary>Global game events. Cleared whenever a new GameManager boots.</summary>
    public static class GameEvents
    {
        public static event Action<EnemyType> EnemyKilled;
        public static event Action<ItemId, int> ItemCrafted;
        public static event Action InventoryChanged;
        public static event Action QuestsChanged;
        public static event Action<string> Toast;
        public static event Action PlayerHurt;

        public static void RaiseEnemyKilled(EnemyType t) => EnemyKilled?.Invoke(t);
        public static void RaiseItemCrafted(ItemId id, int n) => ItemCrafted?.Invoke(id, n);
        public static void RaiseInventoryChanged() => InventoryChanged?.Invoke();
        public static void RaiseQuestsChanged() => QuestsChanged?.Invoke();
        public static void RaiseToast(string msg) => Toast?.Invoke(msg);
        public static void RaisePlayerHurt() => PlayerHurt?.Invoke();

        public static void ClearAll()
        {
            EnemyKilled = null;
            ItemCrafted = null;
            InventoryChanged = null;
            QuestsChanged = null;
            Toast = null;
            PlayerHurt = null;
        }
    }

    public interface IHittable
    {
        bool IsAlive { get; }
        void OnHit(float damage, UnityEngine.Vector3 sourcePos);
    }
}
