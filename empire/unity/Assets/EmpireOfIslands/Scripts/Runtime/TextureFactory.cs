using System;
using System.Threading.Tasks;

namespace EmpireOfIslands
{
    /// <summary>Computes every surface as raw pixels: RGB colour (mid grey = neutral, tinted by the mesh), height, and a leaf atlas with alpha. No image files are needed.</summary>
    public static class TextureFactory
    {
        public const int Size = 1024;
        public sealed class Surface { public byte[] Colour = new byte[Size * Size * 4]; public byte[] Normal = new byte[Size * Size * 4]; }
        struct Px { public float R, G, B, H; public Px(float v, float h) { R = G = B = v; H = h; } public Px Tint(float r, float g, float b) { R *= r; G *= g; B *= b; return this; } }

        static float Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffff) / 16777215f; } }
        static int Mod(int a, int m) { a %= m; return a < 0 ? a + m : a; }
        static float S(float t) { return t * t * (3 - 2 * t); }
        static float Step(float a, float b, float x) { float t = Math.Max(0, Math.Min(1, (x - a) / (b - a))); return S(t); }
        static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        /// <summary>Tileable value noise with n cells per texture.</summary>
        static float Noise(float u, float v, int nu, int nv, int s) { float x = u * nu, y = v * nv; int i = (int)Math.Floor(x), j = (int)Math.Floor(y); float a = S(x - i), b = S(y - j); return Lerp(Lerp(Hash(Mod(i, nu), Mod(j, nv), s), Hash(Mod(i + 1, nu), Mod(j, nv), s), a), Lerp(Hash(Mod(i, nu), Mod(j + 1, nv), s), Hash(Mod(i + 1, nu), Mod(j + 1, nv), s), a), b); }
        static float Fbm(float u, float v, int n, int oct, int s) { float r = 0, a = 0.5f, t = 0; for (int i = 0; i < oct; i++) { r += a * Noise(u, v, n << i, n << i, s + i); t += a; a *= 0.5f; } return r / t; }

        public static Surface Make(Mat m)
        {
            var o = new Surface(); if (m == Mat.Leaves) { Leaves(o); return o; }
            var h = new float[Size * Size]; float bump = m == Mat.Cobble ? 7f : m == Mat.Tiles ? 8f : m == Mat.Stone ? 6f : m == Mat.Brick ? 4.5f : m == Mat.Grass ? 4f : m == Mat.Wood ? 3.5f : m == Mat.Cloth ? 1.2f : m == Mat.Plaster ? 2.2f : 0.8f;
            Parallel.For(0, Size, y => { for (int x = 0; x < Size; x++) { Px p = At(m, (x + 0.5f) / Size, (y + 0.5f) / Size); int i = y * Size + x; h[i] = p.H; o.Colour[i * 4] = B(p.R); o.Colour[i * 4 + 1] = B(p.G); o.Colour[i * 4 + 2] = B(p.B); o.Colour[i * 4 + 3] = 255; } });
            Parallel.For(0, Size, y => { for (int x = 0; x < Size; x++) { int i = y * Size + x; float dx = (h[y * Size + (x + 1) % Size] - h[y * Size + (x + Size - 1) % Size]) * bump, dy = (h[(y + 1) % Size * Size + x] - h[(y + Size - 1) % Size * Size + x]) * bump, l = 1f / (float)Math.Sqrt(dx * dx + dy * dy + 1); o.Normal[i * 4] = B(0.5f - dx * l * 0.5f); o.Normal[i * 4 + 1] = B(0.5f - dy * l * 0.5f); o.Normal[i * 4 + 2] = B(0.5f + l * 0.5f); o.Normal[i * 4 + 3] = 255; } });
            return o;
        }
        static byte B(float v) { return (byte)Math.Max(0, Math.Min(255, v * 255)); }

        static Px At(Mat m, float u, float v)
        {
            float fine = Fbm(u, v, 64, 3, 11), big = Fbm(u, v, 4, 4, 23), wob = (Fbm(u, v, 24, 2, 5) - 0.5f);
            switch (m)
            {
                case Mat.Brick:
                {
                    const int rows = 28, cols = 10; float y = v * rows + wob * 0.12f; int r = (int)Math.Floor(y); float x = u * cols + (Mod(r, 2) == 0 ? 0 : 0.5f) + wob * 0.05f; int c = (int)Math.Floor(x); float fx = x - c, fy = y - r, k = Hash(Mod(c, cols), Mod(r, rows), 1), k2 = Hash(Mod(c, cols), Mod(r, rows), 2);
                    float edge = Math.Min(Math.Min(fx, 1 - fx) * 2.7f, Math.Min(fy, 1 - fy)), body = Step(0.05f, 0.15f, edge + (fine - 0.5f) * 0.1f); var mortar = new Px(0.6f + fine * 0.12f, 0.1f + fine * 0.1f).Tint(0.98f, 1.12f, 1.2f);
                    float tone = 0.36f + k * 0.22f + (fine - 0.5f) * 0.18f; if (k2 > 0.9f) tone *= 0.62f; var b = new Px(tone, 0.55f + k * 0.12f + fine * 0.22f).Tint(1.02f, 0.92f + k2 * 0.16f, 0.88f + k2 * 0.24f); return Dirt(Mix(mortar, b, body), big, 0.24f);
                }
                case Mat.Tiles:
                {
                    const int rows = 18, cols = 14; float y = v * rows; int r = (int)Math.Floor(y); float x = u * cols + (Mod(r, 2) == 0 ? 0 : 0.5f); int c = (int)Math.Floor(x); float fx = x - c, fy = y - r, k = Hash(Mod(c, cols), Mod(r, rows), 3), k2 = Hash(Mod(c, cols), Mod(r, rows), 4); fy += (k - 0.5f) * 0.12f * (fy > 0.05f ? 1 : 0);
                    float gap = Step(0.0f, 0.05f, Math.Min(fx, 1 - fx)), lip = Step(0.0f, 0.13f, fy), tone = 0.34f + k * 0.24f + (fine - 0.5f) * 0.2f; float moss = Step(0.6f, 0.78f, big + (1 - lip) * 0.12f + (fine - 0.5f) * 0.3f);
                    var p = new Px(tone * Lerp(0.35f, 1, gap) * Lerp(0.38f, 1, lip), (1 - fy * 0.75f) * lip * gap * 0.8f + fine * 0.14f).Tint(1, 0.94f + k2 * 0.12f, 0.9f + k2 * 0.18f); return Mix(p, new Px(0.36f + fine * 0.2f, p.H + 0.12f).Tint(0.95f, 1.12f, 0.62f), moss * 0.32f);
                }
                case Mat.Wood:
                {
                    const int cols = 14; float x = u * cols; int c = (int)Math.Floor(x); float fx = x - c, k = Hash(Mod(c, cols), 0, 6); float grain = Noise(u, v + k, cols * 14, 5, 7) * 0.6f + Noise(u, v + k, cols * 34, 14, 8) * 0.4f, gap = Step(0.0f, 0.07f, Math.Min(fx, 1 - fx)); float ends = v + k, ej = Math.Abs(ends - (float)Math.Floor(ends) - 0.5f) * 90; gap *= Step(0, 0.5f, ej);
                    return Dirt(new Px((0.34f + k * 0.18f + (grain - 0.5f) * 0.36f) * Lerp(0.28f, 1, gap), gap * 0.6f + grain * 0.35f).Tint(1, 0.98f, 0.95f + k * 0.1f), big, 0.2f);
                }
                case Mat.Stone:
                {
                    const int rows = 11; float y = v * rows + wob * 0.1f; int r = (int)Math.Floor(y), rr = Mod(r, rows), n = 5 + (int)(Hash(rr, 9, 9) * 3); float x = (u + Hash(rr, 1, 9)) * n; int c = (int)Math.Floor(x); float jit = (Hash(Mod(c, n), rr, 10) - 0.5f) * 0.3f; float fx = x - c, fy = y - r, k = Hash(Mod(c, n), rr, 12), k2 = Hash(Mod(c, n), rr, 13);
                    float edge = Math.Min(Math.Min(fx, 1 - fx) * 2.0f, Math.Min(fy, 1 - fy)), body = Step(0.02f, 0.13f, edge + (fine - 0.5f) * 0.09f); return Dirt(Mix(new Px(0.3f + fine * 0.12f, 0.1f), new Px(0.4f + k * 0.15f + (fine - 0.5f) * 0.2f + jit * 0.05f, 0.55f + k * 0.2f + fine * 0.3f).Tint(1.02f, 0.99f, 0.9f + k2 * 0.16f), body), big, 0.3f);
                }
                case Mat.Cobble:
                {
                    const int n = 22; float x = u * n, y = v * n, d1 = 9, d2 = 9, k = 0; int ci = (int)Math.Floor(x), cj = (int)Math.Floor(y); for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int a = ci + i, b = cj + j; float px = a + 0.5f + (Hash(Mod(a, n), Mod(b, n), 14) - 0.5f) * 0.6f, py = b + 0.5f + (Hash(Mod(a, n), Mod(b, n), 15) - 0.5f) * 0.6f, d = (px - x) * (px - x) + (py - y) * (py - y); if (d < d1) { d2 = d1; d1 = d; k = Hash(Mod(a, n), Mod(b, n), 16); } else if (d < d2) d2 = d; }
                    float e = (float)(Math.Sqrt(d2) - Math.Sqrt(d1)), body = Step(0.03f, 0.24f, e + (fine - 0.5f) * 0.08f); return Dirt(Mix(new Px(0.27f + fine * 0.14f, 0.05f).Tint(1.05f, 0.98f, 0.82f), new Px(0.36f + k * 0.2f + (fine - 0.5f) * 0.16f, 0.3f + 0.5f * Step(0, 0.6f, e) + fine * 0.12f), body), big, 0.3f);
                }
                case Mat.Grass: { float blade = Noise(u, v, 340, 210, 17) * 0.55f + Noise(u, v, 190, 330, 31) * 0.45f, clump = Fbm(u, v, 30, 3, 18), dry = Step(0.5f, 0.75f, big); return new Px(0.2f + blade * 0.3f + clump * 0.2f, blade * 0.45f + clump * 0.8f).Tint(1 + dry * 0.12f, 1 + dry * 0.05f, 1 - dry * 0.06f); }
                case Mat.Plaster: { float stain = Step(0.52f, 0.8f, big), streak = Noise(u, v, 40, 3, 19), crack = Step(0.012f, 0.0f, Math.Abs(Fbm(u, v, 5, 4, 20) - 0.5f)) * Step(0.55f, 0.7f, Fbm(u, v, 3, 2, 21)); return new Px((0.5f + (fine - 0.5f) * 0.09f) * (1 - stain * 0.16f) * (1 - Step(0.6f, 0.95f, streak) * 0.08f) * (1 - crack * 0.4f), 0.5f + fine * 0.3f + big * 0.4f - crack * 0.3f).Tint(1, 1 - stain * 0.03f, 1 - stain * 0.09f); }
                case Mat.Cloth: { float w = (float)(Math.Sin(u * Math.PI * 2 * 130) * Math.Sin(v * Math.PI * 2 * 130)), fold = Noise(u, v, 9, 3, 22); return Dirt(new Px(0.47f + w * 0.035f + (fold - 0.5f) * 0.12f, 0.5f + w * 0.2f + fold * 0.6f), big, 0.14f); }
                case Mat.Metal: return Dirt(new Px(0.46f + (fine - 0.5f) * 0.14f, fine * 0.5f), big, 0.35f);
                default: return new Px(0.48f + (fine - 0.5f) * 0.06f, fine * 0.2f);
            }
        }
        static Px Mix(Px a, Px b, float t) { a.R = Lerp(a.R, b.R, t); a.G = Lerp(a.G, b.G, t); a.B = Lerp(a.B, b.B, t); a.H = Lerp(a.H, b.H, t); return a; }
        static Px Dirt(Px p, float big, float amount) { float d = Step(0.42f, 0.8f, big) * amount; return p.Tint(1 - d * 0.85f, 1 - d * 0.95f, 1 - d * 1.1f); }

        // Atlas: 0 = broad leaves, 1 = grass, 2 = ripe wheat, 3 = cane and reeds (each a quarter, drawn as many small ellipses)
        static void Leaves(Surface o)
        {
            for (int i = 0; i < Size * Size; i++) { o.Normal[i * 4] = o.Normal[i * 4 + 1] = 128; o.Normal[i * 4 + 2] = o.Normal[i * 4 + 3] = 255; o.Colour[i * 4] = o.Colour[i * 4 + 1] = o.Colour[i * 4 + 2] = 100; } var r = new Random(12); Func<float> f = () => (float)r.NextDouble(); int q = Size / 2;
            for (int i = 0; i < 620; i++) { float a = f() * 6.283f, d = (float)Math.Sqrt(f()) * 0.43f; Leaf(o, 0, 0, q * (0.5f + (float)Math.Cos(a) * d), q * (0.5f + (float)Math.Sin(a) * d), f() * 6.283f, 15 + f() * 9, 6.5f + f() * 3, 0.28f + 0.42f * i / 620f + f() * 0.08f); }
            for (int k = 1; k < 4; k++) { int n = k == 1 ? 120 : k == 2 ? 90 : 26; for (int i = 0; i < n; i++) { float x = q * (0.1f + 0.8f * f()), lean = (f() - 0.5f) * (k == 3 ? 0.5f : 0.7f), len = q * (k == 1 ? 0.45f + f() * 0.45f : 0.75f + f() * 0.2f), t = 0.34f + 0.3f * i / n + f() * 0.08f; int steps = (int)(len / 3); for (int s = 0; s < steps; s++) { float z = (float)s / steps; Leaf(o, k % 2 * q, k / 2 * q, x + lean * len * z * z * 0.5f, 3 + z * len, 1.57f - lean * z, 5, (k == 3 ? 3.4f : 2.2f) * (1 - z * 0.75f), t * (0.65f + z * 0.45f)); if (k == 2 && z > 0.72f && s % 2 == 0) Leaf(o, q * 0, q, x + lean * len * z * z * 0.5f + (s % 4 - 1) * 3, 3 + z * len, 1.57f + (s % 4 - 1) * 0.5f, 9, 3.6f, t * 1.35f); } if (k == 3) for (int j = 0; j < 4; j++) { float z = 0.35f + f() * 0.6f, dir = f() > 0.5f ? 1 : -1; for (int s = 0; s < 26; s++) Leaf(o, q, q, x + lean * len * z * z * 0.5f + dir * s * 2.6f, 3 + z * len + s * 1.6f - s * s * 0.11f, dir * (0.5f - s * 0.05f), 5, 4 * (1 - s / 27f), t * 1.1f); } } }
        }
        static void Leaf(Surface o, int ox, int oy, float cx, float cy, float a, float l, float w, float tone)
        {
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a); int q = Size / 2, R = (int)l + 2;
            for (int y = Math.Max(1, (int)cy - R); y < Math.Min(q - 1, cy + R); y++) for (int x = Math.Max(1, (int)cx - R); x < Math.Min(q - 1, cx + R); x++) { float dx = x - cx, dy = y - cy, p = (dx * c + dy * s) / l, t = (-dx * s + dy * c) / w; if (p * p + Math.Abs(t) * (1 + 0.35f * p) > 1) continue; int i = ((y + oy) * Size + x + ox) * 4; float v = tone * (0.86f + 0.2f * t * t + (Math.Abs(t) < 0.12f ? 0.12f : 0)); o.Colour[i] = B(v * 1.02f); o.Colour[i + 1] = B(v); o.Colour[i + 2] = B(v * 0.86f); o.Colour[i + 3] = 255; }
        }
    }
}
