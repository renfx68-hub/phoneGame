using System.Collections.Generic;
using UnityEngine;

namespace PhoneGame
{
    /// <summary>Streams terrain chunks around the player to create an endless world.</summary>
    public class WorldStreamer : MonoBehaviour
    {
        public static WorldStreamer Instance { get; private set; }
        public const int ChunkSize = 32;
        public const int Resolution = 16;

        public int viewRadius = 4;
        public int chunksPerFrame = 2;

        readonly Dictionary<Vector2Int, GameObject> chunks = new Dictionary<Vector2Int, GameObject>();
        readonly List<Vector2Int> toRemove = new List<Vector2Int>();
        Transform player;
        Transform water;

        void Awake()
        {
            Instance = this;
            var w = new GameObject("Water");
            w.transform.SetParent(transform, false);
            w.AddComponent<MeshFilter>().sharedMesh = MeshFactory.WaterPlane();
            w.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Water;
            water = w.transform;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Init(Transform p) => player = p;

        public static Vector2Int ChunkOf(Vector3 pos) =>
            new Vector2Int(Mathf.FloorToInt(pos.x / ChunkSize), Mathf.FloorToInt(pos.z / ChunkSize));

        /// <summary>Synchronously builds chunks around a point (used before spawning the player).</summary>
        public void GenerateAround(Vector3 pos, int radius)
        {
            var c = ChunkOf(pos);
            for (int dx = -radius; dx <= radius; dx++)
                for (int dz = -radius; dz <= radius; dz++)
                    Ensure(c + new Vector2Int(dx, dz));
        }

        void Ensure(Vector2Int c)
        {
            if (chunks.ContainsKey(c)) return;
            chunks[c] = ChunkBuilder.Build(c, transform);
        }

        void Update()
        {
            if (player == null) return;
            Vector3 pp = player.position;
            water.position = new Vector3(Mathf.Round(pp.x / 8f) * 8f, TerrainSampler.WaterLevel, Mathf.Round(pp.z / 8f) * 8f);

            var c = ChunkOf(pp);
            toRemove.Clear();
            foreach (var kv in chunks)
            {
                int d = Mathf.Max(Mathf.Abs(kv.Key.x - c.x), Mathf.Abs(kv.Key.y - c.y));
                if (d > viewRadius + 1) toRemove.Add(kv.Key);
            }
            foreach (var k in toRemove)
            {
                Destroy(chunks[k]);
                chunks.Remove(k);
            }

            int budget = chunksPerFrame;
            for (int r = 0; r <= viewRadius && budget > 0; r++)
            {
                for (int dx = -r; dx <= r && budget > 0; dx++)
                {
                    for (int dz = -r; dz <= r && budget > 0; dz++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != r) continue;
                        var k = new Vector2Int(c.x + dx, c.y + dz);
                        if (chunks.ContainsKey(k)) continue;
                        Ensure(k);
                        budget--;
                    }
                }
            }
        }
    }

    /// <summary>Owns the generated mesh of a chunk so it is released on unload.</summary>
    public class ChunkData : MonoBehaviour
    {
        public Mesh mesh;
        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }

    public static class ChunkBuilder
    {
        public static GameObject Build(Vector2Int c, Transform parent)
        {
            int S = WorldStreamer.ChunkSize, R = WorldStreamer.Resolution;
            var go = new GameObject($"Chunk {c.x},{c.y}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(c.x * S, 0f, c.y * S);

            int n = R + 1;
            float step = (float)S / R;
            var hts = new float[n, n];
            var moist = new float[n, n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    float wx = c.x * S + i * step, wz = c.y * S + j * step;
                    hts[i, j] = TerrainSampler.Height(wx, wz);
                    moist[i, j] = TerrainSampler.Moisture(wx, wz);
                }

            var mb = new MeshBuilder();
            for (int i = 0; i < R; i++)
            {
                for (int j = 0; j < R; j++)
                {
                    var p00 = new Vector3(i * step, hts[i, j], j * step);
                    var p10 = new Vector3((i + 1) * step, hts[i + 1, j], j * step);
                    var p01 = new Vector3(i * step, hts[i, j + 1], (j + 1) * step);
                    var p11 = new Vector3((i + 1) * step, hts[i + 1, j + 1], (j + 1) * step);
                    float m = (moist[i, j] + moist[i + 1, j + 1]) * 0.5f;
                    int gx = c.x * R + i, gz = c.y * R + j;
                    if (((gx + gz) & 1) == 0)
                    {
                        AddTri(mb, p00, p01, p11, m, c, S, gx, gz, 0);
                        AddTri(mb, p00, p11, p10, m, c, S, gx, gz, 1);
                    }
                    else
                    {
                        AddTri(mb, p00, p01, p10, m, c, S, gx, gz, 0);
                        AddTri(mb, p01, p11, p10, m, c, S, gx, gz, 1);
                    }
                }
            }

            var mesh = mb.ToMesh($"Terrain {c.x},{c.y}");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Opaque;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.AddComponent<ChunkData>().mesh = mesh;

            Decorate(go.transform, c);
            return go;
        }

        static void AddTri(MeshBuilder mb, Vector3 a, Vector3 b, Vector3 cc, float moist, Vector2Int chunk, int S, int gx, int gz, int k)
        {
            Vector3 n = Vector3.Cross(b - a, cc - a).normalized;
            Vector3 centroid = (a + b + cc) / 3f;
            float wx = chunk.x * S + centroid.x, wz = chunk.y * S + centroid.z;
            float rand = TerrainSampler.Hash01(gx, gz, TerrainSampler.Seed + k * 7919);
            Color col = TerrainSampler.TerrainColor(centroid.y, moist, n.y, rand, wx, wz);
            mb.Tri(a, b, cc, col);
        }

        static void Decorate(Transform parent, Vector2Int c)
        {
            int S = WorldStreamer.ChunkSize;
            var world = GameManager.Instance != null ? GameManager.Instance.World : null;
            var rng = new System.Random(TerrainSampler.Hash(TerrainSampler.Seed, c.x, c.y));
            const int attempts = 16;
            float vr = TerrainSampler.VillageRadius + 4f;
            for (int i = 0; i < attempts; i++)
            {
                // Always consume the same amount of randomness so ids stay deterministic.
                float lx = (float)rng.NextDouble() * S, lz = (float)rng.NextDouble() * S;
                double roll = rng.NextDouble();
                float rot = (float)rng.NextDouble() * 360f;
                float scale = 0.8f + (float)rng.NextDouble() * 0.45f;
                int variant = rng.Next(3);

                float wx = c.x * S + lx, wz = c.y * S + lz;
                if (wx * wx + wz * wz < vr * vr) continue;
                float h = TerrainSampler.Height(wx, wz);
                if (h < 1.4f) continue;
                float ny = TerrainSampler.NormalY(wx, wz);
                if (ny < 0.7f) continue;

                var biome = TerrainSampler.GetBiome(h, TerrainSampler.Moisture(wx, wz), ny);
                NodeType? type = Choose(biome, h, roll);
                if (type == null) continue;

                string id = $"{c.x}_{c.y}_{i}";
                if (world != null && world.IsHarvested(id)) continue;
                ResourceNode.Spawn(type.Value, new Vector3(wx, h - 0.05f, wz), rot, scale, variant, id, parent);
            }
        }

        static NodeType? Choose(Biome b, float h, double r)
        {
            switch (b)
            {
                case Biome.Grassland:
                    if (r < 0.22) return NodeType.OakTree;
                    if (r < 0.40) return NodeType.BerryBush;
                    if (r < 0.52) return NodeType.Rock;
                    if (r < 0.55) return NodeType.IronOre;
                    return null;
                case Biome.Forest:
                    if (r < 0.45) return h > 12f ? NodeType.PineTree : NodeType.OakTree;
                    if (r < 0.60) return NodeType.PineTree;
                    if (r < 0.70) return NodeType.BerryBush;
                    if (r < 0.80) return NodeType.Rock;
                    return null;
                case Biome.Mountain:
                    if (r < 0.30) return NodeType.Rock;
                    if (r < 0.55) return NodeType.IronOre;
                    if (r < 0.63) return h > 22f ? NodeType.Crystal : NodeType.IronOre;
                    if (r < 0.73) return NodeType.PineTree;
                    return null;
                case Biome.Snow:
                    if (r < 0.30) return NodeType.Crystal;
                    if (r < 0.50) return NodeType.Rock;
                    if (r < 0.60) return NodeType.PineTree;
                    return null;
                default:
                    return r < 0.08 ? NodeType.Rock : (NodeType?)null;
            }
        }
    }
}
