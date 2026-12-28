using UnityEngine;

namespace PhoneGame
{
    public enum Biome { Beach, Grassland, Forest, Mountain, Snow }

    /// <summary>Deterministic, seed-based height / biome functions for the infinite world.</summary>
    public static class TerrainSampler
    {
        public const float WaterLevel = 0f;
        public const float VillageRadius = 34f;
        public const float VillageHeight = 4f;

        public static int Seed { get; private set; }
        static Vector2 o1, o2, o3, o4;

        static readonly Color Underwater = new Color(0.55f, 0.55f, 0.4f);
        static readonly Color Sand = new Color(0.88f, 0.82f, 0.58f);
        static readonly Color GrassDry = new Color(0.64f, 0.74f, 0.32f);
        static readonly Color GrassLush = new Color(0.36f, 0.64f, 0.26f);
        static readonly Color ForestCol = new Color(0.24f, 0.5f, 0.22f);
        static readonly Color RockCol = new Color(0.52f, 0.5f, 0.48f);
        static readonly Color DirtCol = new Color(0.56f, 0.46f, 0.36f);
        static readonly Color SnowCol = new Color(0.95f, 0.96f, 0.98f);
        static readonly Color PlazaCol = new Color(0.66f, 0.58f, 0.42f);

        public static void Init(int seed)
        {
            Seed = seed;
            var r = new System.Random(seed);
            o1 = new Vector2(r.Next(1000, 9000) + (float)r.NextDouble(), r.Next(1000, 9000) + (float)r.NextDouble());
            o2 = new Vector2(r.Next(1000, 9000) + (float)r.NextDouble(), r.Next(1000, 9000) + (float)r.NextDouble());
            o3 = new Vector2(r.Next(1000, 9000) + (float)r.NextDouble(), r.Next(1000, 9000) + (float)r.NextDouble());
            o4 = new Vector2(r.Next(1000, 9000) + (float)r.NextDouble(), r.Next(1000, 9000) + (float)r.NextDouble());
        }

        static float Fbm(float x, float z, int octaves, Vector2 off)
        {
            float sum = 0f, amp = 1f, freq = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Mathf.PerlinNoise(x * freq + off.x, z * freq + off.y) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2f;
            }
            return sum / norm;
        }

        public static float Height(float x, float z)
        {
            float cont = Fbm(x * 0.0022f, z * 0.0022f, 4, o1);
            float h = (cont - 0.44f) * 90f;

            float m = Fbm(x * 0.006f, z * 0.006f, 3, o2);
            float mount = Mathf.Max(0f, m - 0.52f) / 0.48f;
            h += mount * mount * 75f * Mathf.Clamp01((cont - 0.4f) * 6f);

            h += (Fbm(x * 0.03f, z * 0.03f, 2, o3) - 0.5f) * 4f;

            // Guarantee land around the spawn village and flatten the village itself.
            float d = Mathf.Sqrt(x * x + z * z);
            float island = Mathf.Clamp01(1f - (d - VillageRadius) / 110f);
            h = Mathf.Max(h, Mathf.Lerp(-10f, VillageHeight + 1.5f, island));
            float flat = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((VillageRadius * 1.5f - d) / (VillageRadius * 0.8f)));
            h = Mathf.Lerp(h, VillageHeight, flat);
            return h;
        }

        public static float Moisture(float x, float z) => Fbm(x * 0.004f, z * 0.004f, 3, o4);

        public static float NormalY(float x, float z)
        {
            float hx = Height(x + 1f, z) - Height(x - 1f, z);
            float hz = Height(x, z + 1f) - Height(x, z - 1f);
            return new Vector3(-hx, 2f, -hz).normalized.y;
        }

        public static Biome GetBiome(float h, float moist, float normalY)
        {
            if (h < 1.6f) return Biome.Beach;
            if (h > 34f && normalY > 0.6f) return Biome.Snow;
            if (h > 18f || normalY < 0.72f) return Biome.Mountain;
            return moist > 0.55f ? Biome.Forest : Biome.Grassland;
        }

        public static Color TerrainColor(float h, float moist, float normalY, float rand, float wx, float wz)
        {
            Color c;
            if (h < 0.3f) c = Color.Lerp(Underwater, Sand, Mathf.InverseLerp(-6f, 0.3f, h));
            else if (h < 1.6f) c = Sand;
            else if (h > 34f + rand * 4f && normalY > 0.6f) c = SnowCol;
            else if (normalY < 0.72f || h > 18f + rand * 3f) c = normalY < 0.6f ? RockCol : Color.Lerp(RockCol, DirtCol, 0.35f);
            else if (moist > 0.55f) c = ForestCol;
            else c = Color.Lerp(GrassDry, GrassLush, Mathf.InverseLerp(0.3f, 0.55f, moist));

            float d = Mathf.Sqrt(wx * wx + wz * wz);
            if (d < 11f) c = Color.Lerp(PlazaCol, c, Mathf.Clamp01((d - 7f) / 4f));

            float k = 0.93f + rand * 0.12f;
            return new Color(c.r * k, c.g * k, c.b * k, 1f);
        }

        public static bool InVillage(Vector3 p, float margin = 0f) => p.x * p.x + p.z * p.z < (VillageRadius + margin) * (VillageRadius + margin);

        public static int Hash(int a, int b, int c)
        {
            unchecked
            {
                int h = a * 73856093 ^ b * 19349663 ^ c * 83492791;
                h ^= h >> 13;
                h *= 0x5bd1e995;
                h ^= h >> 15;
                return h;
            }
        }

        public static float Hash01(int a, int b, int c) => (Hash(a, b, c) & 0xffff) / 65535f;
    }
}
