using System.Collections.Generic;
using UnityEngine;

namespace PhoneGame
{
    /// <summary>Villager with a quest marker. Wanders around its home spot and faces the player when near.</summary>
    public class NPC : MonoBehaviour
    {
        public static readonly List<NPC> All = new List<NPC>();

        public string NpcId { get; private set; }
        public string DisplayName { get; private set; }
        public string[] IdleLines { get; private set; }

        CharacterVisual visual;
        Transform marker;
        Renderer markerRend;
        MaterialPropertyBlock mpb;
        Vector3 home, target;
        float wanderTimer;

        static readonly int ColorId = Shader.PropertyToID("_Color");

        public static NPC Create(Transform parent, string id, string name, Vector3 pos, Color shirt, Color pants, Color skin, Color hair, string[] lines)
        {
            pos.y = TerrainSampler.Height(pos.x, pos.z);
            var go = new GameObject("NPC " + id);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var npc = go.AddComponent<NPC>();
            npc.NpcId = id;
            npc.DisplayName = name;
            npc.IdleLines = lines;
            npc.home = pos;
            npc.target = pos;
            npc.visual = CharacterVisual.Build(go.transform, id, shirt, pants, skin, hair);

            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.9f, 0); col.height = 1.8f; col.radius = 0.35f;

            var m = new GameObject("Marker");
            m.transform.SetParent(go.transform, false);
            m.transform.localPosition = new Vector3(0, 2.4f, 0);
            m.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Marker();
            npc.markerRend = m.AddComponent<MeshRenderer>();
            npc.markerRend.sharedMaterial = MaterialLibrary.Emissive;
            npc.marker = m.transform;
            npc.mpb = new MaterialPropertyBlock();
            return npc;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public string RandomLine() => IdleLines != null && IdleLines.Length > 0 ? IdleLines[Random.Range(0, IdleLines.Length)] : "……";

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var player = PlayerController.Instance;
            Vector3 pos = transform.position;
            float speed = 0f;

            if (player != null && Vector3.Distance(player.transform.position, pos) < 5f)
            {
                Vector3 to = player.transform.position - pos; to.y = 0;
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), dt * 6f);
            }
            else
            {
                wanderTimer -= dt;
                if (wanderTimer <= 0f)
                {
                    wanderTimer = Random.Range(3f, 8f);
                    target = home + new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f));
                }
                Vector3 to = target - pos; to.y = 0;
                if (to.magnitude > 0.3f)
                {
                    speed = 1.2f;
                    Vector3 dir = to.normalized;
                    pos += dir * speed * dt;
                    pos.y = TerrainSampler.Height(pos.x, pos.z);
                    transform.position = pos;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), dt * 6f);
                }
            }
            visual.Animate(speed, dt);
            UpdateMarker();
        }

        void UpdateMarker()
        {
            var gm = GameManager.Instance;
            int state = gm != null ? gm.Quests.MarkerFor(NpcId) : 0;
            bool show = state != 0;
            if (marker.gameObject.activeSelf != show) marker.gameObject.SetActive(show);
            if (!show) return;
            Color c = state == 2 ? new Color(0.3f, 1f, 0.3f) : state == 1 ? new Color(1f, 0.85f, 0.1f) : new Color(0.6f, 0.6f, 0.6f);
            mpb.SetColor(ColorId, c);
            markerRend.SetPropertyBlock(mpb);
            marker.localPosition = new Vector3(0, 2.4f + Mathf.Sin(Time.time * 3f) * 0.1f, 0);
            marker.localRotation = Quaternion.Euler(0, Time.time * 90f, 0);
        }
    }
}
