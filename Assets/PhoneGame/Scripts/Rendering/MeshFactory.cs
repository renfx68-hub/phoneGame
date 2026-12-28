using System.Collections.Generic;
using UnityEngine;

namespace PhoneGame
{
    /// <summary>Procedurally generated low-poly models. All meshes are cached and shared.</summary>
    public static class MeshFactory
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        public static readonly Color Bark = new Color(0.45f, 0.3f, 0.18f);
        public static readonly Color Leaf = new Color(0.32f, 0.62f, 0.25f);
        public static readonly Color PineLeaf = new Color(0.16f, 0.42f, 0.24f);
        public static readonly Color RockGray = new Color(0.55f, 0.55f, 0.57f);

        static Mesh Cached(string key, System.Func<Mesh> build)
        {
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = build();
            m.name = key;
            cache[key] = m;
            return m;
        }

        // ---------------- Resource nodes ----------------
        public static Mesh Node(NodeType type, int variant)
        {
            variant = Mathf.Abs(variant) % 3;
            switch (type)
            {
                case NodeType.OakTree: return Cached("oak" + variant, () => BuildOak(variant));
                case NodeType.PineTree: return Cached("pine" + variant, () => BuildPine(variant));
                case NodeType.Rock: return Cached("rock" + variant, () => BuildRock(variant, false));
                case NodeType.IronOre: return Cached("iron" + variant, () => BuildRock(variant, true));
                case NodeType.BerryBush: return Cached("bush" + variant, () => BuildBush(variant));
                case NodeType.Crystal: return Cached("crystal" + variant, () => BuildCrystal(variant));
            }
            return null;
        }

        static Mesh BuildOak(int v)
        {
            var rng = new System.Random(100 + v);
            var mb = new MeshBuilder();
            mb.Cylinder(Vector3.zero, 0.28f, 0.2f, 2.2f, 6, Bark);
            Color leaf = v == 2 ? new Color(0.5f, 0.66f, 0.22f) : Leaf;
            mb.Sphere(new Vector3(0, 3.1f, 0), new Vector3(1.6f, 1.3f, 1.6f), 3, 6, leaf, 0.18f, rng);
            mb.Sphere(new Vector3(0.75f, 2.7f, 0.3f), new Vector3(1.0f, 0.9f, 1.0f), 3, 6, leaf, 0.15f, rng);
            mb.Sphere(new Vector3(-0.6f, 2.8f, -0.45f), new Vector3(1.05f, 0.9f, 1.05f), 3, 6, leaf, 0.15f, rng);
            return mb.ToMesh();
        }

        static Mesh BuildPine(int v)
        {
            var mb = new MeshBuilder();
            float s = 1f + v * 0.12f;
            mb.Cylinder(Vector3.zero, 0.25f, 0.2f, 1.4f, 6, Bark);
            mb.Cylinder(new Vector3(0, 1.0f, 0), 1.6f * s, 0f, 2.2f * s, 7, PineLeaf);
            mb.Cylinder(new Vector3(0, 2.2f * s, 0), 1.25f * s, 0f, 2.0f * s, 7, PineLeaf * 1.08f, true, 0.4f);
            mb.Cylinder(new Vector3(0, 3.3f * s, 0), 0.9f * s, 0f, 1.8f * s, 7, PineLeaf * 1.15f, true, 0.8f);
            return mb.ToMesh();
        }

        static Mesh BuildRock(int v, bool ore)
        {
            var rng = new System.Random(200 + v + (ore ? 50 : 0));
            var mb = new MeshBuilder();
            Color baseCol = ore ? new Color(0.42f, 0.4f, 0.4f) : RockGray;
            mb.Sphere(new Vector3(0, 0.45f, 0), new Vector3(1.1f, 0.8f, 1.0f), 3, 6, baseCol, 0.25f, rng, 0.1f);
            if (ore)
            {
                Color oreCol = new Color(0.85f, 0.5f, 0.25f);
                for (int i = 0; i < 7; i++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    float y = 0.3f + (float)rng.NextDouble() * 0.7f;
                    var pos = new Vector3(Mathf.Cos(a) * 0.85f, y, Mathf.Sin(a) * 0.75f);
                    mb.Box(pos, Vector3.one * 0.22f, oreCol, Quaternion.Euler(rng.Next(360), rng.Next(360), 0));
                }
            }
            return mb.ToMesh();
        }

        static Mesh BuildBush(int v)
        {
            var rng = new System.Random(300 + v);
            var mb = new MeshBuilder();
            var scale = new Vector3(0.9f, 0.65f, 0.9f);
            var c = new Vector3(0, 0.55f, 0);
            mb.Sphere(c, scale, 3, 6, new Color(0.25f, 0.55f, 0.22f), 0.15f, rng);
            Color berry = new Color(0.9f, 0.15f, 0.25f);
            for (int i = 0; i < 9; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float t = 0.2f + (float)rng.NextDouble() * 0.9f;
                var dir = new Vector3(Mathf.Cos(a) * Mathf.Sin(t + 0.4f), Mathf.Cos(t + 0.4f), Mathf.Sin(a) * Mathf.Sin(t + 0.4f));
                mb.Box(c + Vector3.Scale(dir, scale), Vector3.one * 0.16f, berry);
            }
            return mb.ToMesh();
        }

        static Mesh BuildCrystal(int v)
        {
            var rng = new System.Random(400 + v);
            var mb = new MeshBuilder();
            mb.Sphere(new Vector3(0, 0.2f, 0), new Vector3(0.9f, 0.4f, 0.9f), 2, 6, new Color(0.45f, 0.45f, 0.5f), 0.2f, rng);
            Color cc = new Color(0.45f, 0.9f, 1f);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.3f + (float)rng.NextDouble();
                float d = i == 0 ? 0f : 0.45f;
                var p = new Vector3(Mathf.Cos(a) * d, 0.2f, Mathf.Sin(a) * d);
                float r = i == 0 ? 0.22f : 0.14f;
                float h = i == 0 ? 1.5f : 0.7f + (float)rng.NextDouble() * 0.5f;
                Color c = MeshBuilder.Vary(cc, rng, 0.1f);
                mb.Cylinder(p, r, r * 0.9f, h, 5, c, false);
                mb.Cylinder(p + Vector3.up * h, r * 0.9f, 0f, r * 1.8f, 5, c * 1.1f, false);
            }
            return mb.ToMesh();
        }

        // ---------------- Enemies ----------------
        public static Mesh Enemy(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.Slime: return Cached("slime", BuildSlime);
                case EnemyType.Wolf: return Cached("wolf", BuildWolf);
                default: return Cached("golem", BuildGolem);
            }
        }

        static Mesh BuildSlime()
        {
            var mb = new MeshBuilder();
            mb.Sphere(new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.45f, 0.6f), 3, 8, new Color(0.35f, 0.85f, 0.4f), 0.04f, new System.Random(1), 0.05f);
            Color eye = new Color(0.08f, 0.08f, 0.1f);
            mb.Box(new Vector3(0.17f, 0.55f, 0.55f), new Vector3(0.1f, 0.15f, 0.06f), eye);
            mb.Box(new Vector3(-0.17f, 0.55f, 0.55f), new Vector3(0.1f, 0.15f, 0.06f), eye);
            return mb.ToMesh();
        }

        static Mesh BuildWolf()
        {
            var mb = new MeshBuilder();
            Color fur = new Color(0.45f, 0.45f, 0.5f), dark = new Color(0.3f, 0.3f, 0.34f);
            mb.Box(new Vector3(0, 0.78f, 0), new Vector3(0.5f, 0.5f, 1.1f), fur);
            mb.Box(new Vector3(0, 1.02f, 0.7f), new Vector3(0.42f, 0.4f, 0.45f), fur);
            mb.Box(new Vector3(0, 0.93f, 1.02f), new Vector3(0.22f, 0.2f, 0.25f), dark);
            mb.Box(new Vector3(0.12f, 1.28f, 0.62f), new Vector3(0.1f, 0.16f, 0.08f), dark);
            mb.Box(new Vector3(-0.12f, 1.28f, 0.62f), new Vector3(0.1f, 0.16f, 0.08f), dark);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    mb.Box(new Vector3(0.17f * sx, 0.27f, 0.38f * sz), new Vector3(0.14f, 0.55f, 0.14f), dark);
            mb.Box(new Vector3(0, 0.95f, -0.7f), new Vector3(0.12f, 0.12f, 0.45f), fur, Quaternion.Euler(-25, 0, 0));
            Color eye = new Color(1f, 0.25f, 0.15f);
            mb.Box(new Vector3(0.11f, 1.08f, 0.93f), new Vector3(0.07f, 0.06f, 0.02f), eye);
            mb.Box(new Vector3(-0.11f, 1.08f, 0.93f), new Vector3(0.07f, 0.06f, 0.02f), eye);
            return mb.ToMesh();
        }

        static Mesh BuildGolem()
        {
            var mb = new MeshBuilder();
            Color stone = new Color(0.5f, 0.48f, 0.45f), dark = new Color(0.38f, 0.36f, 0.34f), moss = new Color(0.3f, 0.5f, 0.25f);
            mb.Box(new Vector3(0.32f, 0.45f, 0), new Vector3(0.4f, 0.9f, 0.45f), dark);
            mb.Box(new Vector3(-0.32f, 0.45f, 0), new Vector3(0.4f, 0.9f, 0.45f), dark);
            mb.Box(new Vector3(0, 1.45f, 0), new Vector3(1.25f, 1.1f, 0.8f), stone);
            mb.Box(new Vector3(0, 2.25f, 0.05f), new Vector3(0.55f, 0.5f, 0.5f), stone);
            mb.Box(new Vector3(0.82f, 1.3f, 0), new Vector3(0.4f, 1.25f, 0.45f), dark);
            mb.Box(new Vector3(-0.82f, 1.3f, 0), new Vector3(0.4f, 1.25f, 0.45f), dark);
            mb.Box(new Vector3(0.6f, 2.05f, 0), new Vector3(0.45f, 0.15f, 0.6f), moss);
            mb.Box(new Vector3(-0.5f, 2.05f, 0.1f), new Vector3(0.35f, 0.12f, 0.5f), moss);
            Color eye = new Color(1f, 0.85f, 0.2f);
            mb.Box(new Vector3(0.12f, 2.3f, 0.31f), new Vector3(0.1f, 0.08f, 0.02f), eye);
            mb.Box(new Vector3(-0.12f, 2.3f, 0.31f), new Vector3(0.1f, 0.08f, 0.02f), eye);
            return mb.ToMesh();
        }

        // ---------------- Characters ----------------
        public static Mesh Torso(string key, Color shirt, Color belt) => Cached("torso_" + key, () =>
        {
            var mb = new MeshBuilder();
            mb.Box(Vector3.zero, new Vector3(0.52f, 0.66f, 0.3f), shirt);
            mb.Box(new Vector3(0, -0.28f, 0), new Vector3(0.54f, 0.1f, 0.32f), belt);
            return mb.ToMesh();
        });

        public static Mesh Head(string key, Color skin, Color hair) => Cached("head_" + key, () =>
        {
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0, 0.19f, 0), Vector3.one * 0.38f, skin);
            mb.Box(new Vector3(0, 0.39f, 0), new Vector3(0.41f, 0.1f, 0.41f), hair);
            mb.Box(new Vector3(0, 0.25f, -0.17f), new Vector3(0.41f, 0.28f, 0.08f), hair);
            Color eye = new Color(0.1f, 0.1f, 0.12f);
            mb.Box(new Vector3(0.08f, 0.21f, 0.19f), new Vector3(0.06f, 0.07f, 0.02f), eye);
            mb.Box(new Vector3(-0.08f, 0.21f, 0.19f), new Vector3(0.06f, 0.07f, 0.02f), eye);
            return mb.ToMesh();
        });

        public static Mesh Arm(string key, Color sleeve, Color skin) => Cached("arm_" + key, () =>
        {
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0, -0.15f, 0), new Vector3(0.16f, 0.3f, 0.16f), sleeve);
            mb.Box(new Vector3(0, -0.44f, 0), new Vector3(0.14f, 0.28f, 0.14f), skin);
            return mb.ToMesh();
        });

        public static Mesh Leg(string key, Color pants, Color shoe) => Cached("leg_" + key, () =>
        {
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0, -0.38f, 0), new Vector3(0.2f, 0.76f, 0.22f), pants);
            mb.Box(new Vector3(0, -0.75f, 0.04f), new Vector3(0.22f, 0.1f, 0.3f), shoe);
            return mb.ToMesh();
        });

        public static Mesh Sword(ItemId id) => Cached("sword_" + id, () =>
        {
            var mb = new MeshBuilder();
            Color blade;
            switch (id)
            {
                case ItemId.WoodenSword: blade = new Color(0.7f, 0.5f, 0.3f); break;
                case ItemId.IronSword: blade = new Color(0.82f, 0.84f, 0.88f); break;
                case ItemId.CrystalSword: blade = new Color(0.45f, 0.92f, 1f); break;
                default: blade = Color.gray; break;
            }
            mb.Box(new Vector3(0, 0, 0), new Vector3(0.07f, 0.07f, 0.25f), new Color(0.35f, 0.22f, 0.12f));
            mb.Box(new Vector3(0, 0, 0.15f), new Vector3(0.3f, 0.06f, 0.06f), new Color(0.6f, 0.5f, 0.2f));
            mb.Box(new Vector3(0, 0, 0.6f), new Vector3(0.05f, 0.12f, 0.85f), blade);
            return mb.ToMesh();
        });

        // ---------------- Village ----------------
        public static Mesh House(int variant) => Cached("house" + (variant % 3), () =>
        {
            var mb = new MeshBuilder();
            Color[] walls = { new Color(0.92f, 0.85f, 0.7f), new Color(0.8f, 0.62f, 0.45f), new Color(0.85f, 0.85f, 0.82f) };
            Color[] roofs = { new Color(0.75f, 0.3f, 0.22f), new Color(0.3f, 0.4f, 0.6f), new Color(0.4f, 0.55f, 0.3f) };
            Color wall = walls[variant % 3], roof = roofs[variant % 3];
            mb.Box(new Vector3(0, 1.5f, 0), new Vector3(5f, 3f, 4f), wall);
            mb.Box(new Vector3(0, 0.15f, 0), new Vector3(5.3f, 0.3f, 4.3f), new Color(0.45f, 0.42f, 0.4f));
            Vector3 a = new Vector3(-2.8f, 3f, 2.4f), b = new Vector3(2.8f, 3f, 2.4f), c = new Vector3(2.8f, 4.7f, 0), d = new Vector3(-2.8f, 4.7f, 0);
            Vector3 e = new Vector3(-2.8f, 3f, -2.4f), f = new Vector3(2.8f, 3f, -2.4f);
            mb.QuadFacing(a, b, c, d, new Vector3(0, 1, 1), roof);
            mb.QuadFacing(e, f, c, d, new Vector3(0, 1, -1), roof * 0.9f);
            mb.QuadFacing(a, b, f, e, Vector3.down, roof * 0.6f);
            mb.TriFacing(new Vector3(-2.5f, 3f, 2f), new Vector3(-2.5f, 3f, -2f), new Vector3(-2.5f, 4.6f, 0), Vector3.left, wall * 0.95f);
            mb.TriFacing(new Vector3(2.5f, 3f, 2f), new Vector3(2.5f, 3f, -2f), new Vector3(2.5f, 4.6f, 0), Vector3.right, wall * 0.95f);
            mb.Box(new Vector3(0, 1.05f, 2.02f), new Vector3(1f, 2.1f, 0.08f), new Color(0.4f, 0.25f, 0.15f));
            Color win = new Color(1f, 0.9f, 0.55f);
            mb.Box(new Vector3(1.6f, 1.8f, 2.02f), new Vector3(0.75f, 0.75f, 0.06f), win);
            mb.Box(new Vector3(-1.6f, 1.8f, 2.02f), new Vector3(0.75f, 0.75f, 0.06f), win);
            mb.Box(new Vector3(1.4f, 4.6f, -0.8f), new Vector3(0.5f, 1.2f, 0.5f), new Color(0.5f, 0.45f, 0.42f));
            return mb.ToMesh();
        });

        public static Mesh CampfireLogs() => Cached("campfire", () =>
        {
            var mb = new MeshBuilder();
            for (int i = 0; i < 3; i++)
                mb.Box(new Vector3(0, 0.15f, 0), new Vector3(1.3f, 0.2f, 0.2f), Bark, Quaternion.Euler(0, i * 60f, 12f));
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI * 2f / 9f;
                mb.Box(new Vector3(Mathf.Cos(a) * 0.95f, 0.12f, Mathf.Sin(a) * 0.95f), new Vector3(0.3f, 0.24f, 0.3f), RockGray, Quaternion.Euler(0, i * 40f, 0));
            }
            return mb.ToMesh();
        });

        public static Mesh Flame() => Cached("flame", () =>
        {
            var mb = new MeshBuilder();
            mb.Cylinder(new Vector3(0, 0.2f, 0), 0.4f, 0f, 0.9f, 5, new Color(1f, 0.45f, 0.1f), false);
            mb.Cylinder(new Vector3(0, 0.2f, 0), 0.22f, 0f, 1.25f, 5, new Color(1f, 0.85f, 0.3f), false, 0.6f);
            return mb.ToMesh();
        });

        public static Mesh LampPost() => Cached("lamppost", () =>
        {
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0, 1.2f, 0), new Vector3(0.15f, 2.4f, 0.15f), new Color(0.3f, 0.22f, 0.15f));
            return mb.ToMesh();
        });

        public static Mesh Lamp() => Cached("lamp", () =>
        {
            var mb = new MeshBuilder();
            mb.Box(new Vector3(0, 2.55f, 0), new Vector3(0.35f, 0.35f, 0.35f), new Color(1f, 0.85f, 0.45f));
            return mb.ToMesh();
        });

        public static Mesh Marker() => Cached("marker", () =>
        {
            var mb = new MeshBuilder();
            Vector3 top = new Vector3(0, 0.35f, 0), bot = new Vector3(0, -0.35f, 0);
            for (int i = 0; i < 4; i++)
            {
                float a0 = i * Mathf.PI * 0.5f, a1 = (i + 1) * Mathf.PI * 0.5f;
                var p0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 0.22f;
                var p1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 0.22f;
                mb.TriFacing(top, p0, p1, (top + p0 + p1) / 3f, Color.white);
                mb.TriFacing(bot, p0, p1, (bot + p0 + p1) / 3f, Color.white);
            }
            return mb.ToMesh();
        });

        public static Mesh Quad(float w, float h, Color col, bool leftPivot) => Cached($"quad_{w}_{h}_{col}_{leftPivot}", () =>
        {
            var mb = new MeshBuilder();
            float x0 = leftPivot ? 0f : -w * 0.5f, x1 = x0 + w;
            mb.QuadFacing(new Vector3(x0, -h * 0.5f, 0), new Vector3(x1, -h * 0.5f, 0), new Vector3(x1, h * 0.5f, 0), new Vector3(x0, h * 0.5f, 0), Vector3.back, col);
            return mb.ToMesh();
        });

        public static Mesh WaterPlane() => Cached("water", () =>
        {
            var mb = new MeshBuilder();
            float s = 420f;
            Color c = new Color(0.2f, 0.5f, 0.75f, 0.72f);
            mb.QuadFacing(new Vector3(-s, 0, -s), new Vector3(s, 0, -s), new Vector3(s, 0, s), new Vector3(-s, 0, s), Vector3.up, c);
            return mb.ToMesh();
        });
    }
}
