using UnityEngine;

namespace EmpireOfIslands
{
    /// <summary>Trees, bushes, crops and grass made from leaf cards around real trunks and branches.</summary>
    public static class Foliage
    {
        static float R(System.Random r, float a, float b) { return a + (b - a) * (float)r.NextDouble(); }
        static readonly int[] Greens = { 0x5c6e38, 0x66783d, 0x526536, 0x6f7c40 };

        /// <summary>Leaves over an ellipsoid; the inside and underside are darker, so crowns read as volume.</summary>
        public static void Clump(MeshBuilder b, Vector3 c, float r, float ry, int count, float card, int hex, int seed)
        {
            var g = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                float y = 1 - 1.75f * (i + 0.5f) / count, a = i * 2.39996f + R(g, -0.4f, 0.4f), q = Mathf.Sqrt(Mathf.Max(0, 1 - y * y)), d = R(g, 0.5f, 0.92f); var n = new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q); var p = c + new Vector3(n.x * r * d, n.y * ry * d, n.z * r * d); float s = r * card * R(g, 0.75f, 1.15f);
                var t = Vector3.Cross(n + new Vector3(R(g, -0.7f, 0.7f), R(g, -0.4f, 0.4f), R(g, -0.7f, 0.7f)), Vector3.up).normalized; if (t.sqrMagnitude < 0.5f) t = new Vector3(1, 0, 0); var u = Vector3.Cross(n + new Vector3(0, R(g, -0.3f, 0.5f), 0), t).normalized; b.Card(0, hex, p, t * s, u * s, (n + new Vector3(0, 0.35f, 0)).normalized, (0.42f + 0.38f * d + 0.26f * y) * R(g, 0.88f, 1.12f));
            }
        }
        public static void Tuft(MeshBuilder b, int atlas, int hex, float x, float y, float z, float w, float h, int seed) { var g = new System.Random(seed); float a = R(g, -0.9f, 0.9f), l = R(g, -0.04f, 0.04f); b.Card(atlas, hex, new Vector3(x, y + h / 2, z), new Vector3(Mathf.Cos(a) * w, 0, Mathf.Sin(a) * w), new Vector3(l, h / 2, l), new Vector3(0, 1, 0), R(g, 0.8f, 1.15f)); }

        static void Limb(MeshBuilder b, Vector3 a, Vector3 c, float r0, float r1, int hex)
        {
            Vector3 d = (c - a).normalized, u = Vector3.Cross(d, new Vector3(0.3f, 0.1f, 1)).normalized, w = Vector3.Cross(d, u); Color k = MeshBuilder.Hex(hex); const int N = 7;
            for (int i = 0; i < N; i++) { float p = i * Mathf.PI * 2 / N, q = (i + 1) * Mathf.PI * 2 / N; Vector3 m = u * Mathf.Cos(p) + w * Mathf.Sin(p), n = u * Mathf.Cos(q) + w * Mathf.Sin(q); b.Tri(a + m * r0, a + n * r0, c + n * r1, m, n, n, Mat.Wood, k); b.Tri(a + m * r0, c + n * r1, c + m * r1, m, n, m, Mat.Wood, k); }
        }
        public static void Broadleaf(MeshBuilder b, float s, int seed, int cards = 28, float size = 0.62f)
        {
            var g = new System.Random(seed); int leaf = Greens[g.Next(4)], bark = 0x6a5f50; Vector3 top = new Vector3(R(g, -0.05f, 0.05f), 0.5f, R(g, -0.05f, 0.05f)) * s; Limb(b, new Vector3(0, -0.05f, 0), new Vector3(0, 0.08f, 0) * s, 0.085f * s, 0.055f * s, bark); Limb(b, new Vector3(0, 0.07f, 0) * s, top, 0.056f * s, 0.042f * s, bark);
            Limb(b, top, new Vector3(0.02f, 1.1f, 0.02f) * s, 0.04f * s, 0.012f * s, bark); Clump(b, new Vector3(0, 1.16f, 0) * s, 0.27f * s, 0.25f * s, cards + cards / 5, size, leaf, g.Next(9999)); int n = 6;
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n + R(g, -0.4f, 0.4f), r = R(g, 0.22f, 0.36f), y = R(g, 0.7f, 1.0f); var p = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r) * s; Limb(b, top + new Vector3(0, R(g, -0.08f, 0.1f), 0) * s, p, 0.026f * s, 0.008f * s, bark); Clump(b, p, R(g, 0.2f, 0.28f) * s, R(g, 0.17f, 0.22f) * s, cards, size, leaf, g.Next(9999)); }
        }
        public static void Conifer(MeshBuilder b, float s, int seed, int rings = 12, int blades = 9)
        {
            var g = new System.Random(seed); Limb(b, new Vector3(0, -0.05f, 0), new Vector3(0, 1.7f, 0) * s, 0.055f * s, 0.008f * s, 0x5f4c3c); int leaf = g.Next(2) == 0 ? 0x3f5136 : 0x475a3a;
            for (int j = 0; j < rings; j++) { float i = j * 12f / rings, y = 0.3f + i * 0.125f, r = (1.85f - y) * 0.29f; for (int k = 0; k < blades; k++) { float a = k * Mathf.PI * 2 / blades + i * 0.7f + R(g, -0.15f, 0.15f); var d = new Vector3(Mathf.Cos(a), -0.42f, Mathf.Sin(a)).normalized; var t = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)); b.Card(0, leaf, new Vector3(0, y, 0) * s + d * (r * 0.62f * s), t * (r * 3.8f / blades * s), d * (r * 0.62f * s), new Vector3(d.x, 0.75f, d.z).normalized, R(g, 0.6f, 1.0f) * (0.75f + i * 0.03f)); } }
        }
    }
}
