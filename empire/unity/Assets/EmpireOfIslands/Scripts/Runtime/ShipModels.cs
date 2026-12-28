using EmpireOfIslands.Core;
using UnityEngine;

namespace EmpireOfIslands
{
    /// <summary>Original sailing ships. The bow faces +Z and the waterline is at y = 0. Size, masts and guns follow the ship definition.</summary>
    public static class ShipModels
    {
        const int Planks = 0x7a5034, Dark = 0x33261d, Deck = 0xc09a68, Canvas = 0xd8cfba, Spar = 0x6b4a30, Rope = 0x4a4036;
        static MeshBuilder b; static float L, B, H;

        /// <param name="length">Hull length in tiles.</param>
        /// <param name="stripe">Colour of the painted band.</param>
        /// <param name="sail">Colour of the sails.</param>
        public static MeshBuilder Build(float length, int masts, int guns, int stripe, int sail = Canvas)
        {
            b = new MeshBuilder(); L = length; B = length * 0.135f; H = length * 0.13f; b.Sideways = true; Hull(stripe); b.Sideways = false; Fittings(guns, stripe);
            for (int i = 0; i < masts; i++)
            {
                float z = masts == 1 ? L * 0.08f : Mathf.Abs(i) * -L * 0.29f + L * (masts == 2 ? 0.2f : 0.27f), h = L * (masts == 1 ? 0.82f : i == 1 || masts == 2 && i == 0 ? 0.8f : i == 0 ? 0.72f : 0.6f); Mast(z, h, masts > 1, sail);
            }
            // bowsprit with two jibs, and a gaff sail at the stern
            float d0 = Sheer(0.45f); b.Cyl(Mat.Wood, Spar, 0, d0 - L * 0.04f, L * 0.58f, L * 0.011f, L * 0.006f, L * 0.3f, 8, 1, 68); float fore = masts == 1 ? L * 0.08f : masts == 2 ? L * 0.2f : L * 0.27f;
            Triangle(new Vector3(0, d0 + L * 0.13f, L * 0.7f), new Vector3(0, H + L * 0.52f, fore + L * 0.03f), new Vector3(0, H + L * 0.1f, fore + L * 0.09f), sail); if (masts > 1) Triangle(new Vector3(0, d0 + L * 0.08f, L * 0.6f), new Vector3(0, H + L * 0.4f, fore + L * 0.03f), new Vector3(0, H + L * 0.08f, fore + L * 0.05f), sail);
            float aft = masts == 1 ? L * 0.08f : fore - (masts - 1) * L * 0.29f; Gaff(aft - L * 0.02f, sail);
            return b.Weather(0.06f, 0.5f);
        }

        // t runs from -0.5 (stern) to 0.5 (bow)
        static float Beam(float t) { return t > 0.12f ? B * Mathf.Sqrt(Mathf.Max(0.0004f, 1 - Mathf.Pow((t - 0.12f) / 0.385f, 2.3f))) : B * (1 - 0.3f * Mathf.Pow((0.12f - t) / 0.62f, 2)); }
        static float Sheer(float t) { return H * (0.92f + (t > 0 ? 1.5f * t * t : 3.0f * t * t)); }
        static Vector3 Section(float t, float u, float s) // u: 0 keel .. 1 rail
        {
            float w = Beam(t) * (u < 0.55f ? Mathf.Pow(u / 0.55f, 0.42f) : 1 - 0.12f * Mathf.Pow((u - 0.55f) / 0.45f, 2)), keel = -H * 0.75f * (t > 0.3f ? 1 - Mathf.Pow((t - 0.3f) / 0.22f, 2) * 0.8f : 1);
            return new Vector3(s * w, keel + (Sheer(t) - keel) * u, t * L + (t > 0.2f ? (t - 0.2f) * u * L * 0.16f : 0));
        }
        static void Hull(int stripe)
        {
            const int N = 22; float[] us = { 0, 0.2f, 0.42f, 0.62f, 0.7f, 0.82f, 0.88f, 1 }; int[] cols = { 0x5c6b5a, 0x5c6b5a, Planks, Dark, stripe, Dark, Planks };
            foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < N; i++) for (int j = 0; j < us.Length - 1; j++)
            {
                float a = -0.5f + (float)i / N, c = -0.5f + (float)(i + 1) / N; Vector3 p = Section(a, us[j], s), q = Section(c, us[j], s), r = Section(c, us[j + 1], s), v = Section(a, us[j + 1], s); Color k = MeshBuilder.Hex(cols[j]);
                Vector3 np = Side(a, us[j], s), nq = Side(c, us[j], s), nr = Side(c, us[j + 1], s), nv = Side(a, us[j + 1], s); b.Tri(p, q, r, np, nq, nr, Mat.Wood, k); b.Tri(p, r, v, np, nr, nv, Mat.Wood, k);
                if (j == us.Length - 2) { Vector3 inward = new Vector3(-s, 0, 0); b.Quad(p + inward * 0.02f, q + inward * 0.02f, r + inward * 0.02f, v + inward * 0.02f, inward, Mat.Wood, MeshBuilder.Hex(0x9a7048)); }
            }
            for (int i = 0; i < N; i++) { float a = -0.5f + (float)i / N, c = -0.5f + (float)(i + 1) / N; b.Quad(Section(a, 0.86f, -1), Section(a, 0.86f, 1), Section(c, 0.86f, 1), Section(c, 0.86f, -1), Vector3.up, Mat.Wood, MeshBuilder.Hex(Deck)); foreach (float s in new[] { -1f, 1f }) { Vector3 e = Section(a, 1, s), f = Section(c, 1, s); Bar(e, f, L * 0.007f, Mat.Wood, Dark); } }
            for (int j = 0; j < us.Length - 1; j++) b.Quad(Section(-0.5f, us[j], -1), Section(-0.5f, us[j], 1), Section(-0.5f, us[j + 1], 1), Section(-0.5f, us[j + 1], -1), new Vector3(0, 0, -1), Mat.Wood, MeshBuilder.Hex(cols[j]));
        }
        static Vector3 Side(float t, float u, float s) { float e = 0.01f; Vector3 a = Section(t + e, u, s) - Section(t - e, u, s), c = Section(t, Mathf.Min(1, u + e), s) - Section(t, Mathf.Max(0.001f, u - e), s), n = Vector3.Cross(a, c).normalized; return n.x * s < 0 ? -n : n; }

        /// <summary>A thin square bar between two points.</summary>
        static void Bar(Vector3 a, Vector3 c, float r, Mat m, int hex)
        {
            Vector3 d = (c - a).normalized, u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? new Vector3(1, 0, 0) : Vector3.up).normalized * r, v = Vector3.Cross(d, u); Color k = MeshBuilder.Hex(hex); Vector3[] o = { u + v, v - u, -u - v, u - v };
            for (int i = 0; i < 4; i++) { Vector3 p = o[i], q = o[(i + 1) % 4]; b.Quad(a + p, a + q, c + q, c + p, (p + q).normalized, m, k); }
        }
        static void Fittings(int guns, int stripe)
        {
            float stern = Section(-0.42f, 0.86f, 1).y, bw = Beam(-0.42f); b.Box(Mat.Wood, Planks, 0, stern - H * 0.05f, -L * 0.41f, bw * 1.75f, H * 0.42f, L * 0.16f); b.Box(Mat.Wood, Deck, 0, stern + H * 0.36f, -L * 0.41f, bw * 1.85f, H * 0.06f, L * 0.175f);
            for (int i = 0; i < 4; i++) b.Box(Mat.Glass, 0xe8c37a, (i - 1.5f) * Beam(-0.5f) * 0.44f, Sheer(-0.5f) * 0.62f, -L * 0.502f, B * 0.2f, H * 0.26f, L * 0.006f); b.Box(Mat.Metal, 0xc9a24a, 0, Sheer(-0.5f) * 0.95f, -L * 0.502f, Beam(-0.5f) * 1.8f, H * 0.05f, L * 0.008f);
            b.Cyl(Mat.Metal, 0x26282a, 0, stern + H * 0.4f, -L * 0.485f, B * 0.025f, B * 0.025f, H * 0.3f, 6); b.Cyl(Mat.Glass, 0xffe6a8, 0, stern + H * 0.68f, -L * 0.485f, B * 0.07f, B * 0.09f, H * 0.2f, 6); float mid = Section(0, 0.86f, 1).y; b.Box(Mat.Wood, Spar, 0, mid, -L * 0.03f, B * 0.8f, H * 0.12f, L * 0.09f); b.Box(Mat.Wood, 0x8a5a36, 0, mid + H * 0.12f, -L * 0.03f, B * 0.5f, H * 0.12f, L * 0.13f); b.Cyl(Mat.Wood, Spar, 0, stern + H * 0.42f, -L * 0.36f, B * 0.2f, B * 0.2f, B * 0.05f, 14, 1, 90);
            int side = guns / 2; for (int i = 0; i < side; i++) { float t = side == 1 ? 0 : -0.3f + 0.56f * i / (side - 1); foreach (float s in new[] { -1f, 1f }) { Vector3 p = Section(t, 0.76f, s); b.Box(Mat.Plain, 0x18120e, p.x - s * 0.002f, p.y - H * 0.08f, p.z, B * 0.07f, H * 0.16f, L * 0.024f); b.Cyl(Mat.Metal, 0x24272a, p.x + s * B * 0.08f, p.y - B * 0.11f, p.z, L * 0.006f, L * 0.005f, B * 0.22f, 8, 1, 0, -90 * s); b.Box(Mat.Wood, stripe, p.x + s * B * 0.02f, p.y + H * 0.1f, p.z, B * 0.03f, H * 0.12f, L * 0.03f, 0, s * 30); } }
        }
        static void Mast(float z, float h, bool square, int sail)
        {
            float y = H * 0.6f; b.Cyl(Mat.Wood, Spar, 0, y, z, L * 0.013f, L * 0.006f, h, 9); b.Cyl(Mat.Wood, Spar, 0, y + h * 0.52f, z, L * 0.026f, L * 0.032f, L * 0.012f, 10); b.Box(Mat.Cloth, 0xb5342a, 0, y + h * 0.965f, z - L * 0.055f, L * 0.004f, L * 0.028f, L * 0.1f);
            if (square) { Square(z, y + h * 0.17f, y + h * 0.48f, B * 1.9f, B * 1.75f, sail); Square(z, y + h * 0.5f, y + h * 0.74f, B * 1.7f, B * 1.3f, sail); Square(z, y + h * 0.76f, y + h * 0.92f, B * 1.25f, B * 0.9f, sail); }
            foreach (float s in new[] { -1f, 1f }) { float t = z / L; for (int i = 0; i < 4; i++) { Vector3 p = Section(t - 0.015f - i * 0.022f, 1, s); Bar(p, new Vector3(s * L * 0.02f, y + h * 0.52f, z - L * 0.004f), L * 0.0012f, Mat.Cloth, Rope); } for (int k = 1; k < 7; k++) { float f = k / 7.5f; Vector3 a = Section(t - 0.015f, 1, s), c = Section(t - 0.081f, 1, s), top = new Vector3(s * L * 0.02f, y + h * 0.52f, z - L * 0.004f); Bar(a + (top - a) * f, c + (top - c) * f, L * 0.0008f, Mat.Cloth, Rope); } }
            Bar(new Vector3(0, y + h * 0.95f, z), new Vector3(0, Sheer(0.5f), L * 0.54f), L * 0.001f, Mat.Cloth, Rope);
        }
        /// <summary>A square sail, bellied towards the bow, hanging from a yard.</summary>
        static void Square(float z, float y0, float y1, float w0, float w1, int hex)
        {
            const int N = 8, M = 5; b.Cyl(Mat.Wood, Spar, 0, y1 - w1 * 1.08f, z + L * 0.018f, L * 0.006f, L * 0.006f, w1 * 2.16f, 7, 1, 0, 90);
            for (int i = 0; i < N; i++) for (int j = 0; j < M; j++) { Vector3 p = Cloth(z, y0, y1, w0, w1, (float)i / N, (float)j / M), q = Cloth(z, y0, y1, w0, w1, (i + 1f) / N, (float)j / M), r = Cloth(z, y0, y1, w0, w1, (i + 1f) / N, (j + 1f) / M), v = Cloth(z, y0, y1, w0, w1, (float)i / N, (j + 1f) / M); Sheet(p, q, r, v, hex); }
        }
        static Vector3 Cloth(float z, float y0, float y1, float w0, float w1, float u, float v) { float w = w0 + (w1 - w0) * v, arch = (1 - v) * Mathf.Sin(u * Mathf.PI) * (y1 - y0) * 0.1f; return new Vector3((u - 0.5f) * 2 * w, y0 + (y1 - y0) * v + arch, z + L * 0.022f + Mathf.Sin(u * Mathf.PI) * Mathf.Sin((0.12f + 0.88f * (1 - v)) * Mathf.PI * 0.72f) * L * 0.05f); }
        static void Sheet(Vector3 p, Vector3 q, Vector3 r, Vector3 v, int hex)
        {
            Vector3 n = Vector3.Cross(q - p, v - p).normalized; if (n.sqrMagnitude < 0.5f) return; Vector3 o = n * (L * 0.0015f); Color k = MeshBuilder.Hex(hex); b.Quad(p + o, q + o, r + o, v + o, n, Mat.Cloth, k); b.Quad(p - o, q - o, r - o, v - o, -n, Mat.Cloth, k);
        }
        static void Triangle(Vector3 a, Vector3 c, Vector3 d, int hex)
        {
            const int N = 6; Bar(a, c, L * 0.001f, Mat.Cloth, Rope);
            for (int i = 0; i < N; i++) { float s = (float)i / N, t = (i + 1f) / N; Vector3 p = a + (c - a) * s, q = d + (c - d) * s, r = d + (c - d) * t, v = a + (c - a) * t; Sheet(p, Belly(p, q, s), Belly(v, r, t), v, hex); Sheet(Belly(p, q, s), q, r, Belly(v, r, t), hex); }
        }
        static Vector3 Belly(Vector3 a, Vector3 c, float t) { return (a + c) * 0.5f + new Vector3((1 - t) * L * 0.022f, 0, 0); }
        static void Gaff(float z, int hex)
        {
            float y0 = H * 1.75f, y1 = H + L * 0.32f; Vector3 a = new Vector3(0, y0, z), c = new Vector3(0, y0 + L * 0.015f, z - L * 0.28f), d = new Vector3(0, y1 + L * 0.1f, z - L * 0.2f), e = new Vector3(0, y1, z); Bar(a, c + (c - a) * 0.06f, L * 0.005f, Mat.Wood, Spar); Bar(e, d + (d - e) * 0.08f, L * 0.004f, Mat.Wood, Spar); const int N = 6;
            for (int i = 0; i < N; i++) { float s = (float)i / N, t = (i + 1f) / N, bs = Mathf.Sin(s * Mathf.PI) * L * 0.02f, bt = Mathf.Sin(t * Mathf.PI) * L * 0.02f; Vector3 xs = new Vector3(bs, 0, 0), xt = new Vector3(bt, 0, 0); Vector3 p = a + (c - a) * s + xs, q = a + (c - a) * t + xt, r = e + (d - e) * t + xt, v = e + (d - e) * s + xs; Sheet(p, q, r, v, hex); }
        }
    }
}
