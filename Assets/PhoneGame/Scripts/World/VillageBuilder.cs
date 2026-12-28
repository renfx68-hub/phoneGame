using UnityEngine;

namespace PhoneGame
{
    /// <summary>Builds the safe starting village at the world origin: houses, campfire, lamps and NPCs.</summary>
    public static class VillageBuilder
    {
        public static void Build(Transform parent)
        {
            var root = new GameObject("Village").transform;
            root.SetParent(parent, false);

            Vector3[] housePos =
            {
                new Vector3(-15f, 0, -10f), new Vector3(15f, 0, -10f), new Vector3(-17f, 0, 10f),
                new Vector3(17f, 0, 11f), new Vector3(0f, 0, -19f)
            };
            for (int i = 0; i < housePos.Length; i++)
            {
                Vector3 p = housePos[i];
                p.y = TerrainSampler.Height(p.x, p.z) - 0.1f;
                var go = new GameObject("House " + i);
                go.transform.SetParent(root, false);
                go.transform.position = p;
                Vector3 toCenter = -new Vector3(p.x, 0, p.z);
                go.transform.rotation = Quaternion.LookRotation(toCenter.normalized);
                go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.House(i);
                go.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Opaque;
                var box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0, 1.5f, 0);
                box.size = new Vector3(5f, 3f, 4f);
            }

            // Campfire
            float h0 = TerrainSampler.Height(0, 0);
            var fire = new GameObject("Campfire");
            fire.transform.SetParent(root, false);
            fire.transform.position = new Vector3(0, h0, 0);
            fire.AddComponent<MeshFilter>().sharedMesh = MeshFactory.CampfireLogs();
            fire.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Opaque;
            var fc = fire.AddComponent<CapsuleCollider>();
            fc.center = new Vector3(0, 0.5f, 0); fc.radius = 0.9f; fc.height = 1f;
            var flame = new GameObject("Flame");
            flame.transform.SetParent(fire.transform, false);
            flame.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Flame();
            flame.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Emissive;
            flame.AddComponent<Flicker>();

            // Lamp posts around the plaza
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f + 0.3f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 25f, 0, Mathf.Sin(a) * 25f);
                p.y = TerrainSampler.Height(p.x, p.z);
                var post = new GameObject("Lamp " + i);
                post.transform.SetParent(root, false);
                post.transform.position = p;
                post.AddComponent<MeshFilter>().sharedMesh = MeshFactory.LampPost();
                post.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Opaque;
                var lamp = new GameObject("Light");
                lamp.transform.SetParent(post.transform, false);
                lamp.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Lamp();
                lamp.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Emissive;
                var col = post.AddComponent<BoxCollider>();
                col.center = new Vector3(0, 1.3f, 0); col.size = new Vector3(0.3f, 2.6f, 0.3f);
            }

            // NPCs
            NPC.Create(root, "elder", "村长 · 老林", new Vector3(-4f, 0, -4f),
                new Color(0.55f, 0.3f, 0.25f), new Color(0.3f, 0.25f, 0.2f), new Color(0.95f, 0.8f, 0.65f), new Color(0.85f, 0.85f, 0.85f),
                new[] { "这片大陆广阔无边，往任何方向走都会有新发现。", "夜晚的怪物更凶猛，记得早点回村子休息。", "村子里是安全的，怪物不敢靠近篝火。" });
            NPC.Create(root, "smith", "铁匠 · 阿铁", new Vector3(10f, 0, -6f),
                new Color(0.35f, 0.35f, 0.4f), new Color(0.25f, 0.2f, 0.18f), new Color(0.85f, 0.65f, 0.5f), new Color(0.15f, 0.1f, 0.08f),
                new[] { "好铁出好剑！山里的铁矿是好东西。", "打不过就跑，没什么丢人的。", "水晶剑……那可是传说中的武器。" });
            NPC.Create(root, "herbalist", "草药师 · 小禾", new Vector3(-9f, 0, 6f),
                new Color(0.35f, 0.65f, 0.4f), new Color(0.4f, 0.3f, 0.2f), new Color(0.98f, 0.85f, 0.72f), new Color(0.45f, 0.25f, 0.12f),
                new[] { "浆果能补充体力，生命药水效果更好哦。", "史莱姆凝胶是制作药水的关键材料！", "受伤了就在村子里歇一会儿吧。" });

            // A few guaranteed resources just outside the village so the first quests are easy.
            var world = GameManager.Instance != null ? GameManager.Instance.World : null;
            var res = new GameObject("StarterResources").transform;
            res.SetParent(root, false);
            (NodeType type, float angle, float dist)[] starters =
            {
                (NodeType.OakTree, 0.2f, 42f), (NodeType.OakTree, 0.5f, 46f), (NodeType.OakTree, 0.9f, 41f),
                (NodeType.PineTree, 1.4f, 44f), (NodeType.OakTree, 2.0f, 43f), (NodeType.BerryBush, 2.4f, 40f),
                (NodeType.BerryBush, 2.8f, 45f), (NodeType.Rock, 3.3f, 41f), (NodeType.Rock, 3.7f, 44f),
                (NodeType.Rock, 4.2f, 42f), (NodeType.IronOre, 4.7f, 47f), (NodeType.IronOre, 5.1f, 45f),
                (NodeType.BerryBush, 5.6f, 41f), (NodeType.OakTree, 6.0f, 44f)
            };
            for (int i = 0; i < starters.Length; i++)
            {
                string id = "v_" + i;
                if (world != null && world.IsHarvested(id)) continue;
                var s = starters[i];
                Vector3 p = new Vector3(Mathf.Cos(s.angle) * s.dist, 0, Mathf.Sin(s.angle) * s.dist);
                p.y = TerrainSampler.Height(p.x, p.z) - 0.05f;
                if (p.y < 1f) continue;
                ResourceNode.Spawn(s.type, p, i * 47f, 1f, i, id, res);
            }
        }
    }

    public class Flicker : MonoBehaviour
    {
        Vector3 baseScale;
        void Awake() => baseScale = transform.localScale;
        void Update()
        {
            float t = Time.time;
            float s = 1f + Mathf.Sin(t * 13f) * 0.08f + Mathf.Sin(t * 7.3f) * 0.06f;
            transform.localScale = new Vector3(baseScale.x * (2f - s), baseScale.y * s, baseScale.z * (2f - s));
            transform.localRotation = Quaternion.Euler(0, t * 40f, 0);
        }
    }
}
