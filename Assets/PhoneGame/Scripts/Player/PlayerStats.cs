using UnityEngine;

namespace PhoneGame
{
    public class PlayerStats : MonoBehaviour
    {
        public static PlayerStats Instance { get; private set; }

        public const float FistDamage = 7f;

        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public float Hp { get; private set; } = 100f;
        public bool IsDead { get; private set; }

        public float MaxHp => 100f + (Level - 1) * 15f;
        public int XpToNext => 50 * Level;

        float lastDamageTime = -100f;

        static Inventory Inv => GameManager.Instance != null ? GameManager.Instance.Inventory : null;

        public float AttackDamage
        {
            get
            {
                var w = Inv?.BestWeapon();
                return (w != null ? w.damage : FistDamage) + (Level - 1) * 2f;
            }
        }

        public float DamageReduction => Inv != null && Inv.Count(ItemId.LeatherArmor) > 0 ? 0.3f : 0f;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Load(int level, int xp, float hp)
        {
            Level = Mathf.Max(1, level);
            Xp = Mathf.Max(0, xp);
            Hp = hp <= 0f ? MaxHp : Mathf.Min(hp, MaxHp);
            IsDead = false;
        }

        public void TakeDamage(float amount)
        {
            if (IsDead) return;
            amount *= 1f - DamageReduction;
            Hp -= amount;
            lastDamageTime = Time.time;
            GameEvents.RaisePlayerHurt();
            if (Hp <= 0f)
            {
                Hp = 0f;
                IsDead = true;
                GameEvents.RaiseToast("你倒下了……");
            }
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            Hp = Mathf.Min(MaxHp, Hp + amount);
        }

        public void AddXp(int amount)
        {
            Xp += amount;
            while (Xp >= XpToNext)
            {
                Xp -= XpToNext;
                Level++;
                Hp = MaxHp;
                GameEvents.RaiseToast($"升级！当前等级 Lv.{Level}");
            }
        }

        public void Respawn()
        {
            IsDead = false;
            Hp = MaxHp;
            var pc = GetComponent<PlayerController>();
            if (pc != null) pc.Teleport(GameManager.SpawnPoint());
        }

        void Update()
        {
            if (IsDead) return;
            if (Time.time - lastDamageTime > 5f && Hp < MaxHp)
            {
                bool inVillage = TerrainSampler.InVillage(transform.position);
                Hp = Mathf.Min(MaxHp, Hp + (inVillage ? 6f : 1.5f) * Time.deltaTime);
            }
        }
    }
}
