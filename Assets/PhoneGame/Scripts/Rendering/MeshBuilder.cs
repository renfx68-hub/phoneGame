using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PhoneGame
{
    /// <summary>Builds flat-shaded, vertex-coloured low-poly meshes.</summary>
    public class MeshBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> norms = new List<Vector3>();
        readonly List<Color> cols = new List<Color>();
        readonly List<int> tris = new List<int>();

        public int VertexCount => verts.Count;

        /// <summary>Triangle with clockwise winding (Unity front face).</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            n.Normalize();
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            norms.Add(n); norms.Add(n); norms.Add(n);
            cols.Add(col); cols.Add(col); cols.Add(col);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        /// <summary>Triangle whose winding is fixed automatically so it faces 'outward'.</summary>
        public void TriFacing(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Color col)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) Tri(a, c, b, col);
            else Tri(a, b, c, col);
        }

        /// <summary>Quad with corners in cyclic order (either direction).</summary>
        public void QuadFacing(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color col)
        {
            TriFacing(a, b, c, outward, col);
            TriFacing(a, c, d, outward, col);
        }

        public void Box(Vector3 center, Vector3 size, Color col) => Box(center, size, col, Quaternion.identity);

        public void Box(Vector3 center, Vector3 size, Color col, Quaternion rot)
        {
            Vector3 h = size * 0.5f;
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                var local = new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
                p[i] = center + rot * local;
            }
            QuadFacing(p[0], p[2], p[6], p[4], rot * Vector3.left, col);
            QuadFacing(p[1], p[3], p[7], p[5], rot * Vector3.right, col);
            QuadFacing(p[0], p[1], p[5], p[4], rot * Vector3.down, col);
            QuadFacing(p[2], p[3], p[7], p[6], rot * Vector3.up, col);
            QuadFacing(p[0], p[1], p[3], p[2], rot * Vector3.back, col);
            QuadFacing(p[4], p[5], p[7], p[6], rot * Vector3.forward, col);
        }

        /// <summary>Cylinder / cone / frustum standing on 'b'. r1 = 0 gives a cone.</summary>
        public void Cylinder(Vector3 b, float r0, float r1, float height, int seg, Color col, bool capBottom = true, float angleOffset = 0f)
        {
            Vector3 top = b + Vector3.up * height;
            for (int i = 0; i < seg; i++)
            {
                float a0 = angleOffset + i * Mathf.PI * 2f / seg;
                float a1 = angleOffset + (i + 1) * Mathf.PI * 2f / seg;
                var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 p0 = b + d0 * r0, p1 = b + d1 * r0;
                Vector3 outward = d0 + d1;
                if (r1 > 0.0001f)
                {
                    Vector3 q0 = top + d0 * r1, q1 = top + d1 * r1;
                    QuadFacing(p0, p1, q1, q0, outward, col);
                    TriFacing(top, q0, q1, Vector3.up, col);
                }
                else
                {
                    TriFacing(p0, p1, top, outward + Vector3.up * (r0 / Mathf.Max(0.01f, height)), col);
                }
                if (capBottom) TriFacing(b, p0, p1, Vector3.down, col);
            }
        }

        /// <summary>Jittered low-poly ellipsoid.</summary>
        public void Sphere(Vector3 center, Vector3 scale, int latSeg, int lonSeg, Color col, float jitter, System.Random rng, float colorVariation = 0.08f)
        {
            var g = new Vector3[latSeg + 1, lonSeg];
            for (int la = 0; la <= latSeg; la++)
            {
                float theta = Mathf.PI * la / latSeg;
                for (int lo = 0; lo < lonSeg; lo++)
                {
                    float phi = Mathf.PI * 2f * lo / lonSeg;
                    var dir = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                    float j = (la == 0 || la == latSeg || rng == null) ? 1f : 1f + ((float)rng.NextDouble() * 2f - 1f) * jitter;
                    g[la, lo] = center + Vector3.Scale(dir * j, scale);
                }
            }
            for (int la = 0; la < latSeg; la++)
            {
                for (int lo = 0; lo < lonSeg; lo++)
                {
                    int lo1 = (lo + 1) % lonSeg;
                    Vector3 a = g[la, lo], b = g[la, lo1], c = g[la + 1, lo1], d = g[la + 1, lo];
                    Vector3 outward = (a + b + c + d) * 0.25f - center;
                    Color fc = Vary(col, rng, colorVariation);
                    if (la == 0) TriFacing(a, c, d, outward, fc);
                    else if (la == latSeg - 1) TriFacing(a, b, c, outward, fc);
                    else QuadFacing(a, b, c, d, outward, fc);
                }
            }
        }

        public static Color Vary(Color c, System.Random rng, float amount)
        {
            if (rng == null || amount <= 0f) return c;
            float k = 1f + ((float)rng.NextDouble() * 2f - 1f) * amount;
            return new Color(c.r * k, c.g * k, c.b * k, c.a);
        }

        public Mesh ToMesh(string name = "PGMesh")
        {
            var m = new Mesh { name = name };
            if (verts.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetColors(cols);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
