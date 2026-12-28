using UnityEngine;

namespace PhoneGame
{
    /// <summary>Spawns enemies in a ring around the player based on biome and time of day.</summary>
    public class EnemySpawner : MonoBehaviour
    {
        public int maxDay = 7;
        public int maxNight = 12;
        public float interval = 1.5f;
        public float despawnDistance = 95f;

        float timer = 3f;

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = interval;

            var p = PlayerController.Instance;
            if (p == null) return;
            Vector3 pp = p.transform.position;

            for (int i = Enemy.All.Count - 1; i >= 0; i--)
            {
                var e = Enemy.All[i];
                if ((e.transform.position - pp).sqrMagnitude > despawnDistance * despawnDistance) Destroy(e.gameObject);
            }

            bool night = DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight;
            if (Enemy.All.Count >= (night ? maxNight : maxDay)) return;

            float ang = Random.value * Mathf.PI * 2f;
            float dist = Random.Range(28f, 50f);
            float x = pp.x + Mathf.Cos(ang) * dist, z = pp.z + Mathf.Sin(ang) * dist;
            float h = TerrainSampler.Height(x, z);
            if (h < 1f) return;
            var pos = new Vector3(x, h, z);
            if (TerrainSampler.InVillage(pos, 12f)) return;

            var biome = TerrainSampler.GetBiome(h, TerrainSampler.Moisture(x, z), TerrainSampler.NormalY(x, z));
            float r = Random.value;
            EnemyType type;
            switch (biome)
            {
                case Biome.Mountain:
                case Biome.Snow:
                    type = r < 0.35f ? EnemyType.Golem : (r < 0.6f ? EnemyType.Wolf : EnemyType.Slime);
                    break;
                case Biome.Forest:
                    type = r < (night ? 0.6f : 0.35f) ? EnemyType.Wolf : EnemyType.Slime;
                    break;
                default:
                    type = r < (night ? 0.35f : 0.1f) ? EnemyType.Wolf : EnemyType.Slime;
                    break;
            }

            if (type == EnemyType.Golem)
            {
                int golems = 0;
                foreach (var e in Enemy.All) if (e.Type == EnemyType.Golem) golems++;
                if (golems >= 2) type = EnemyType.Wolf;
            }

            Enemy.Spawn(type, pos, transform);
        }
    }
}
