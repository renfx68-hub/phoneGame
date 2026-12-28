using System.Collections;
using UnityEngine;

namespace PhoneGame
{
    public enum NodeType { OakTree, PineTree, Rock, BerryBush, IronOre, Crystal }

    /// <summary>Harvestable world object (trees, rocks, ores, bushes, crystals).</summary>
    public class ResourceNode : MonoBehaviour, IHittable
    {
        struct Def
        {
            public float hits; public int tier; public ItemId item; public int min, max;
            public ItemId bonus; public float bonusChance; public int xp;
        }

        static Def GetDef(NodeType t)
        {
            switch (t)
            {
                case NodeType.OakTree: return new Def { hits = 3, tier = 0, item = ItemId.Wood, min = 3, max = 5, xp = 2 };
                case NodeType.PineTree: return new Def { hits = 3, tier = 0, item = ItemId.Wood, min = 4, max = 6, xp = 2 };
                case NodeType.Rock: return new Def { hits = 3, tier = 0, item = ItemId.Stone, min = 2, max = 4, xp = 2 };
                case NodeType.BerryBush: return new Def { hits = 1, tier = 0, item = ItemId.Berry, min = 2, max = 4, xp = 1 };
                case NodeType.IronOre: return new Def { hits = 4, tier = 1, item = ItemId.IronOre, min = 1, max = 3, bonus = ItemId.Stone, bonusChance = 0.6f, xp = 5 };
                default: return new Def { hits = 5, tier = 2, item = ItemId.Crystal, min = 1, max = 2, xp = 10 };
            }
        }

        public NodeType Type { get; private set; }
        public string Id { get; private set; }
        public bool IsAlive => hp > 0f;

        float hp;
        float shakeT;
        Quaternion baseRot;
        Transform visual;

        public static ResourceNode Spawn(NodeType type, Vector3 pos, float rotY, float scale, int variant, string id, Transform parent)
        {
            var go = new GameObject(type.ToString());
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = Vector3.one * scale;

            var vis = new GameObject("Mesh");
            vis.transform.SetParent(go.transform, false);
            vis.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Node(type, variant);
            vis.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Opaque;

            switch (type)
            {
                case NodeType.OakTree:
                case NodeType.PineTree:
                    var cap = go.AddComponent<CapsuleCollider>();
                    cap.center = new Vector3(0, 1.5f, 0); cap.height = 3f; cap.radius = 0.45f;
                    break;
                case NodeType.BerryBush:
                    var sph = go.AddComponent<SphereCollider>();
                    sph.center = new Vector3(0, 0.5f, 0); sph.radius = 0.75f; sph.isTrigger = true;
                    break;
                default:
                    var box = go.AddComponent<BoxCollider>();
                    box.center = new Vector3(0, 0.5f, 0); box.size = new Vector3(1.7f, 1.1f, 1.6f);
                    break;
            }

            var node = go.AddComponent<ResourceNode>();
            node.Type = type;
            node.Id = id;
            node.hp = GetDef(type).hits;
            node.visual = vis.transform;
            node.baseRot = vis.transform.localRotation;
            return node;
        }

        public void OnHit(float damage, Vector3 sourcePos)
        {
            if (!IsAlive || GameManager.Instance == null) return;
            var inv = GameManager.Instance.Inventory;
            var def = GetDef(Type);
            if (inv.ToolTier < def.tier)
            {
                GameEvents.RaiseToast(def.tier == 1 ? "需要「石镐」才能开采铁矿" : "需要「铁镐」才能开采水晶");
                shakeT = 0.12f;
                return;
            }
            hp -= 1f + Mathf.Max(0, inv.ToolTier - def.tier) * 0.5f;
            shakeT = 0.25f;
            if (hp <= 0f) Harvest(def, inv);
        }

        void Harvest(Def def, Inventory inv)
        {
            inv.Add(def.item, Random.Range(def.min, def.max + 1));
            if (def.bonus != ItemId.None && Random.value < def.bonusChance) inv.Add(def.bonus, 1);
            if (PlayerStats.Instance != null) PlayerStats.Instance.AddXp(def.xp);
            GameManager.Instance.World.MarkHarvested(Id);
            foreach (var col in GetComponents<Collider>()) col.enabled = false;
            StartCoroutine(ShrinkAndDie());
        }

        IEnumerator ShrinkAndDie()
        {
            Vector3 start = transform.localScale;
            float t = 0f;
            while (t < 0.3f)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.Lerp(start, Vector3.zero, t / 0.3f);
                yield return null;
            }
            Destroy(gameObject);
        }

        void Update()
        {
            if (shakeT <= 0f) return;
            shakeT -= Time.deltaTime;
            float k = Mathf.Max(0f, shakeT) * 30f;
            visual.localRotation = shakeT > 0f
                ? baseRot * Quaternion.Euler(Mathf.Sin(Time.time * 60f) * k, 0f, Mathf.Cos(Time.time * 55f) * k)
                : baseRot;
        }
    }
}
