using System.Collections.Generic;
using UnityEngine;

namespace PhoneGame
{
    public enum EnemyType { Slime, Wolf, Golem }

    public class Enemy : MonoBehaviour, IHittable
    {
        public static readonly List<Enemy> All = new List<Enemy>();

        public static string DisplayName(EnemyType t) =>
            t == EnemyType.Slime ? "史莱姆" : t == EnemyType.Wolf ? "野狼" : "石巨像";

        public EnemyType Type { get; private set; }
        public bool IsAlive => hp > 0f;

        float maxHp, hp, damage, speed, aggroRange, attackRange, attackCooldown, knockScale, height;
        int xp;
        Transform visual, hpRoot, hpFill;
        Renderer rend;
        MaterialPropertyBlock mpb;
        float flashT, atkTimer, aggroTimer, wanderTimer, animPhase, lungeT;
        Vector3 wanderTarget, knock;
        bool hasWander;
        Camera cam;

        static readonly int ColorId = Shader.PropertyToID("_Color");

        public static Enemy Spawn(EnemyType type, Vector3 pos, Transform parent)
        {
            var go = new GameObject(type.ToString());
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            var e = go.AddComponent<Enemy>();
            e.Setup(type);
            return e;
        }

        void Setup(EnemyType t)
        {
            Type = t;
            float radius;
            switch (t)
            {
                case EnemyType.Slime:
                    maxHp = 25; damage = 5; speed = 2.6f; aggroRange = 9; attackRange = 1.5f; attackCooldown = 1.2f; xp = 10;
                    knockScale = 6f; height = 0.9f; radius = 0.6f; break;
                case EnemyType.Wolf:
                    maxHp = 45; damage = 9; speed = 5.2f; aggroRange = 14; attackRange = 1.9f; attackCooldown = 1.0f; xp = 25;
                    knockScale = 5f; height = 1.3f; radius = 0.5f; break;
                default:
                    maxHp = 160; damage = 20; speed = 2.2f; aggroRange = 12; attackRange = 2.6f; attackCooldown = 1.8f; xp = 90;
                    knockScale = 1.5f; height = 2.5f; radius = 0.9f; break;
            }
            hp = maxHp;

            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            visual.gameObject.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Enemy(t);
            rend = visual.gameObject.AddComponent<MeshRenderer>();
            rend.sharedMaterial = MaterialLibrary.Opaque;

            var col = gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, height * 0.5f, 0);
            col.height = height;
            col.radius = radius;
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            mpb = new MaterialPropertyBlock();
            BuildHpBar();
        }

        void BuildHpBar()
        {
            hpRoot = new GameObject("HpBar").transform;
            hpRoot.SetParent(transform, false);
            hpRoot.localPosition = new Vector3(0, height + 0.45f, 0);
            var bg = new GameObject("Bg");
            bg.transform.SetParent(hpRoot, false);
            bg.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Quad(1.2f, 0.16f, new Color(0.05f, 0.05f, 0.05f), false);
            bg.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Emissive;
            var fill = new GameObject("Fill");
            fill.transform.SetParent(hpRoot, false);
            fill.transform.localPosition = new Vector3(-0.57f, 0, -0.01f);
            fill.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Quad(1.14f, 0.1f, new Color(0.9f, 0.15f, 0.15f), true);
            fill.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Emissive;
            hpFill = fill.transform;
            hpRoot.gameObject.SetActive(false);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !IsAlive) return;

            var player = PlayerController.Instance;
            var stats = PlayerStats.Instance;
            Vector3 pos = transform.position;
            Vector3 moveDir = Vector3.zero, faceDir = Vector3.zero;
            float moveSpeed = 0f;
            bool chasing = false;
            bool night = DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight;

            atkTimer -= dt;
            aggroTimer -= dt;

            if (player != null && stats != null && !stats.IsDead && !TerrainSampler.InVillage(player.transform.position))
            {
                Vector3 to = player.transform.position - pos;
                to.y = 0;
                float dist = to.magnitude;
                float aggro = aggroRange * (night ? 1.4f : 1f);
                if (dist < aggro || aggroTimer > 0f)
                {
                    chasing = true;
                    if (dist > 0.01f) faceDir = to / dist;
                    if (dist > attackRange * 0.85f)
                    {
                        moveDir = faceDir;
                        moveSpeed = speed * (night ? 1.15f : 1f);
                    }
                    else if (atkTimer <= 0f)
                    {
                        atkTimer = attackCooldown;
                        lungeT = 0.25f;
                        stats.TakeDamage(damage * (night ? 1.2f : 1f));
                    }
                }
            }

            if (!chasing)
            {
                wanderTimer -= dt;
                if (wanderTimer <= 0f)
                {
                    wanderTimer = Random.Range(3f, 7f);
                    hasWander = Random.value < 0.6f;
                    wanderTarget = pos + new Vector3(Random.Range(-8f, 8f), 0, Random.Range(-8f, 8f));
                }
                if (hasWander)
                {
                    Vector3 to = wanderTarget - pos;
                    to.y = 0;
                    if (to.magnitude > 0.5f) { moveDir = to.normalized; faceDir = moveDir; moveSpeed = speed * 0.35f; }
                    else hasWander = false;
                }
            }

            Vector3 next = pos + moveDir * moveSpeed * dt + knock * dt;
            knock = Vector3.MoveTowards(knock, Vector3.zero, dt * 25f);
            float h = TerrainSampler.Height(next.x, next.z);
            bool blocked = h < TerrainSampler.WaterLevel + 0.2f || TerrainSampler.InVillage(next, 2f);
            if (!blocked) pos = new Vector3(next.x, h, next.z);
            else { hasWander = false; pos.y = TerrainSampler.Height(pos.x, pos.z); }
            transform.position = pos;

            if (faceDir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(faceDir), dt * 8f);

            Animate(dt, moveSpeed);
            UpdateFlash(dt);
        }

        void Animate(float dt, float moveSpeed)
        {
            bool moving = moveSpeed > 0.05f;
            lungeT = Mathf.Max(0f, lungeT - dt);
            Vector3 lunge = Vector3.forward * (lungeT / 0.25f) * 0.6f;
            if (Type == EnemyType.Slime)
            {
                animPhase += dt * (moving ? 9f : 3f);
                float hop = Mathf.Abs(Mathf.Sin(animPhase));
                visual.localPosition = Vector3.up * hop * (moving ? 0.5f : 0.06f) + lunge;
                float sq = (1f - hop) * 0.18f;
                visual.localScale = new Vector3(1f + sq, 1f - sq, 1f + sq);
            }
            else
            {
                animPhase += dt * (moving ? moveSpeed * 2.5f : 2f);
                visual.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(animPhase)) * (moving ? 0.08f : 0.015f) + lunge;
            }
        }

        void UpdateFlash(float dt)
        {
            if (flashT <= 0f) return;
            flashT -= dt;
            Color c = flashT > 0f ? Color.Lerp(Color.white, new Color(1f, 0.25f, 0.25f), flashT / 0.15f) : Color.white;
            mpb.SetColor(ColorId, c);
            rend.SetPropertyBlock(mpb);
        }

        void LateUpdate()
        {
            if (hpRoot == null || !hpRoot.gameObject.activeSelf) return;
            if (cam == null) cam = Camera.main;
            if (cam != null) hpRoot.rotation = cam.transform.rotation;
        }

        public void OnHit(float dmg, Vector3 sourcePos)
        {
            if (!IsAlive) return;
            hp -= dmg;
            flashT = 0.15f;
            aggroTimer = 8f;
            Vector3 away = transform.position - sourcePos;
            away.y = 0;
            if (away.sqrMagnitude > 0.001f) knock = away.normalized * knockScale;
            hpRoot.gameObject.SetActive(true);
            hpFill.localScale = new Vector3(Mathf.Clamp01(hp / maxHp), 1f, 1f);
            if (hp <= 0f) Die();
        }

        void Die()
        {
            var inv = GameManager.Instance != null ? GameManager.Instance.Inventory : null;
            if (inv != null)
            {
                switch (Type)
                {
                    case EnemyType.Slime: inv.Add(ItemId.Gel, Random.Range(1, 3)); break;
                    case EnemyType.Wolf: inv.Add(ItemId.Pelt, 1); break;
                    case EnemyType.Golem:
                        inv.Add(ItemId.IronOre, Random.Range(2, 5));
                        if (Random.value < 0.6f) inv.Add(ItemId.Crystal, 1);
                        break;
                }
            }
            GameEvents.RaiseToast($"击败了 {DisplayName(Type)}  +{xp} 经验");
            if (PlayerStats.Instance != null) PlayerStats.Instance.AddXp(xp);
            GameEvents.RaiseEnemyKilled(Type);
            Destroy(gameObject);
        }
    }
}
