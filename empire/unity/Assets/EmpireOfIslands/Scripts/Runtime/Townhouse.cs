using System.Collections.Generic;
using UnityEngine;

namespace EmpireOfIslands
{
    public enum HousePart { Foundation, Walls, Stonework, Cornices, Windows, Shutters, Doors, Balconies, Roof, Dormers, Chimneys, Drainage, Lanterns, Count }
    public enum RoofKind { Gable, Hip, Mansard }
    public enum HoodKind { Flat, Pediment, Arch }

    /// <summary>One design in the townhouse family. Change any value to get another house from the same modules.</summary>
    public sealed class HouseStyle
    {
        public string Name = "Townhouse"; public int Bays = 3, Floors = 3; public float Bay = 2.75f, Depth = 9.5f;
        public Mat Wall = Mat.Brick; public int WallColour = 0x8a5646, Stone = 0xc4baa6, Ground = 0xb5aa95, Tiles = 0x84493a, Joinery = 0xd9d2c2, Shutter = 0x3c5247, Door = 0x5b3423;
        public bool StoneGround = true, Quoins = true, Shutters = true, BayWindow, Shop; public RoofKind Roof = RoofKind.Gable; public HoodKind Hood = HoodKind.Pediment; public int Balcony = 1; // 0 none, 1 centre, 2 one per bay, 3 full width
        public int Seed = 1;
        public float Width { get { return Bays * Bay + 0.9f; } }
    }

    /// <summary>Builds complete 19th-century town residences in metres, from separate modules. The front faces +Z and the ground is y = 0.</summary>
    public static class Townhouse
    {
        const int Iron = 0x1f2122, Lead = 0x6c7276, Brass = 0xb08a44, Glass = 0x1d262c;
        static MeshBuilder b; static HouseStyle s; static int lod; static float W, D, wallTop; static System.Random rnd;
        static readonly float[] FloorH = { 3.7f, 3.5f, 3.1f, 2.9f }; const float Base = 0.85f;
        static void Part(HousePart p) { b.Limb = (int)p; }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static float FloorY(int f) { float y = Base; for (int i = 0; i < f; i++) y += FloorH[i]; return y; }

        /// <summary>Six different designs that belong on the same street.</summary>
        public static HouseStyle[] Styles()
        {
            return new[]
            {
                new HouseStyle { Name = "Corner Lane House", Seed = 3 },
                new HouseStyle { Name = "Notary House", Wall = Mat.Plaster, WallColour = 0xc9ad7c, Shutter = 0x4f6157, Roof = RoofKind.Mansard, Hood = HoodKind.Arch, Balcony = 2, Ground = 0xd0c0a0, Tiles = 0x6b3d33, Door = 0x2f4238, Seed = 8 },
                new HouseStyle { Name = "Draper's House", Bays = 2, Shop = true, WallColour = 0x96685a, Shutters = false, Hood = HoodKind.Flat, Balcony = 0, Roof = RoofKind.Gable, Ground = 0xc8a78c, Door = 0x2b3a4a, Seed = 13 },
                new HouseStyle { Name = "Consul House", Bays = 4, Bay = 2.6f, Wall = Mat.Plaster, WallColour = 0xd2cbbd, Shutters = false, Balcony = 3, StoneGround = false, Tiles = 0x5b6167, Roof = RoofKind.Hip, Hood = HoodKind.Pediment, Door = 0x27323c, Seed = 21 },
                new HouseStyle { Name = "Captain's House", Wall = Mat.Plaster, WallColour = 0x9aa79c, Shutter = 0x7b4a3a, BayWindow = true, Balcony = 0, Hood = HoodKind.Flat, StoneGround = false, Door = 0x6b2f28, Seed = 34 },
                new HouseStyle { Name = "Printer's House", Bays = 3, Floors = 4, Bay = 2.5f, WallColour = 0x7d4f42, Ground = 0x8f8880, Tiles = 0x633a31, Shutter = 0x2f3d45, Roof = RoofKind.Mansard, Hood = HoodKind.Flat, Balcony = 1, Seed = 55 },
            };
        }

        /// <param name="level">0 = full detail, 1 = medium, 2 = far silhouette.</param>
        public static MeshBuilder Build(HouseStyle style, int level)
        {
            s = style; lod = level; b = new MeshBuilder { Unit = 5.5f }; rnd = new System.Random(s.Seed); W = s.Width; D = s.Depth; wallTop = FloorY(s.Floors);
            Plinth(); Side(0, 0, D / 2, W, true); Side(180, 0, D / 2, W, false); Side(90, W / 2, 0, D, false); Side(-90, W / 2, 0, D, false); Entrance(); Bands(); if (s.Quoins && lod < 2) Quoins(); if (s.BayWindow) Oriel(); Roof(); Chimneys(); if (lod < 2) Drains(); if (lod == 0) RearPorch();
            b.Limb = 0; return b.Weather(lod == 0 ? 0.1f : 0.16f, lod == 0 ? 1.15f : lod == 1 ? 1.9f : 3.2f);
        }

        // ------------------------------------------------------------------ walls with real openings
        struct Hole { public float X, Y, W, H; }
        static float BayX(int i) { return (i - (s.Bays - 1) / 2f) * s.Bay; }
        static int DoorBay { get { return s.Bays % 2 == 1 ? s.Bays / 2 : s.Bays - 1; } }

        static void Side(float yaw, float off, float dist, float width, bool front)
        {
            b.Push(0, 0, 0, yaw); b.Push(0, 0, yaw == 90 || yaw == -90 ? off : dist); bool side = yaw == 90 || yaw == -90;
            for (int f = 0; f < s.Floors; f++)
            {
                var holes = new List<Hole>(); float y = FloorY(f), h = FloorH[f], winH = f == 0 ? 2.05f : f == 1 ? 2.15f : f == 2 ? 1.75f : 1.45f;
                if (side) { if (f > 0) foreach (float x in new[] { -D * 0.24f, D * 0.24f }) holes.Add(new Hole { X = x, Y = y + 0.85f, W = 0.9f, H = winH * 0.88f }); }
                else for (int i = 0; i < s.Bays; i++)
                {
                    float x = BayX(i); if (front && f == 0 && i == DoorBay) { holes.Add(new Hole { X = x, Y = y - 0.35f, W = 1.35f, H = 3.25f }); continue; } if (!front && f == 0 && i == DoorBay) { holes.Add(new Hole { X = x, Y = y - 0.05f, W = 1.0f, H = 2.35f }); continue; }
                    if (front && s.Shop && f == 0) { holes.Add(new Hole { X = x, Y = y + 0.15f, W = 2.05f, H = 2.45f }); continue; } if (front && s.BayWindow && i == OrielBay && f > 0 && f < 3) continue; bool french = front && f == 1 && HasBalcony(i); holes.Add(new Hole { X = x, Y = y + (french ? 0.12f : 0.8f), W = 1.05f, H = french ? 2.75f : winH });
                }
                Mat m = f == 0 && s.StoneGround && front ? Mat.Stone : front ? s.Wall : s.Wall == Mat.Brick ? Mat.Brick : side ? Mat.Brick : s.Wall; int col = m == Mat.Stone ? s.Ground : m == s.Wall ? s.WallColour : 0x8d6353; Part(HousePart.Walls); Pierce(width, y, h, holes, m, col);
                foreach (var o in holes)
                {
                    bool door = o.H > 3.2f || !front && !side && f == 0 && Mathf.Abs(o.X - BayX(DoorBay)) < 0.01f; if (door && front) continue; if (door) { BackDoor(o); continue; } if (o.W > 2) { ShopWindow(o); continue; }
                    Window(o, front ? f == 0 && s.StoneGround ? 1 : 2 : 0); if (s.Shutters && !(front && f == 0 && s.StoneGround) && !side) Shutters(o);
                }
            }
            b.Pop(); b.Pop();
        }

        static void Pierce(float width, float y, float h, List<Hole> holes, Mat m, int col)
        {
            var k = MeshBuilder.Hex(col); Vector3 n = V(0, 0, 1); if (lod == 2) { b.Quad(V(-width / 2, y, 0), V(width / 2, y, 0), V(width / 2, y + h, 0), V(-width / 2, y + h, 0), n, m, k); return; }
            float x = -width / 2; holes.Sort((p, q) => p.X.CompareTo(q.X));
            foreach (var o in holes)
            {
                float l = o.X - o.W / 2, r = o.X + o.W / 2, t = o.Y + o.H, d = -0.24f, low = Mathf.Max(y, o.Y); b.Quad(V(x, y, 0), V(l, y, 0), V(l, y + h, 0), V(x, y + h, 0), n, m, k); if (low > y) b.Quad(V(l, y, 0), V(r, y, 0), V(r, low, 0), V(l, low, 0), n, m, k); b.Quad(V(l, t, 0), V(r, t, 0), V(r, y + h, 0), V(l, y + h, 0), n, m, k);
                b.Quad(V(l, low, 0), V(l, low, d), V(l, t, d), V(l, t, 0), V(1, 0, 0), m, k); b.Quad(V(r, low, 0), V(r, low, d), V(r, t, d), V(r, t, 0), V(-1, 0, 0), m, k); b.Quad(V(l, t, 0), V(r, t, 0), V(r, t, d), V(l, t, d), V(0, -1, 0), m, k); b.Quad(V(l, low, 0), V(r, low, 0), V(r, low, d), V(l, low, d), V(0, 1, 0), m, k); x = r;
            }
            b.Quad(V(x, y, 0), V(width / 2, y, 0), V(width / 2, y + h, 0), V(x, y + h, 0), n, m, k);
        }

        // ------------------------------------------------------------------ windows
        static void Sash(float x, float y, float w, float h, float z, bool transom)
        {
            Part(HousePart.Windows); int c = s.Joinery; Curtain(x, y, w, h, z); b.Box(Mat.Glass, Glass, x, y, z - 0.03f, w, h, 0.02f); const float F = 0.075f; b.Box(Mat.Plain, c, x - w / 2 + F / 2, y, z + 0.02f, F, h, 0.09f); b.Box(Mat.Plain, c, x + w / 2 - F / 2, y, z + 0.02f, F, h, 0.09f); b.Box(Mat.Plain, c, x, y + h - F, z + 0.02f, w, F, 0.09f); b.Box(Mat.Plain, c, x, y, z + 0.02f, w, F * 1.4f, 0.1f); b.Box(Mat.Plain, c, x, y, z + 0.03f, 0.085f, h, 0.09f); if (lod > 0) return;
            float t = transom ? y + h * 0.73f : y + h; if (transom) b.Box(Mat.Plain, c, x, t - 0.045f, z + 0.035f, w, 0.09f, 0.1f); int rows = Mathf.Max(2, (int)Mathf.Round((t - y) / 0.52f)); for (int i = 1; i < rows; i++) b.Box(Mat.Plain, c, x, y + (t - y) * i / rows - 0.012f, z + 0.01f, w - 0.1f, 0.026f, 0.04f); b.Box(Mat.Metal, Brass, x + 0.02f, y + h * 0.36f, z + 0.09f, 0.025f, 0.12f, 0.03f);
        }
        static void Curtain(float x, float y, float w, float h, float z)
        {
            if (lod > 1) return; int[] cs = { 0x8f897c, 0x857a66, 0x6d5750, 0x7f8580 }; int c = cs[rnd.Next(4)]; double r = rnd.NextDouble(); float e = z - 0.018f; if (r < 0.2) return; var k = MeshBuilder.Hex(c); Vector3 n = V(0, 0, 1);
            if (r > 0.88) { b.Quad(V(x - w / 2, y + h * 0.45f, e), V(x + w / 2, y + h * 0.45f, e), V(x + w / 2, y + h, e), V(x - w / 2, y + h, e), n, Mat.Glass, k); return; }
            float open = 0.12f + 0.2f * (float)rnd.NextDouble(); foreach (float q in new[] { -1f, 1f }) { float o = x + q * w / 2, i1 = x + q * w * open * 0.35f, i2 = x + q * w * (0.5f - open * 0.45f); b.Quad(V(o, y + h, e), V(i1, y + h, e), V(i2, y + h * 0.36f, e), V(o, y + h * 0.36f, e), n, Mat.Glass, k); b.Quad(V(o, y + h * 0.36f, e), V(i2, y + h * 0.36f, e), V(x + q * w * 0.27f, y, e), V(o, y, e), n, Mat.Glass, k); }
        }
        /// <param name="trim">0 plain brick arch, 1 keystone only, 2 full architrave and hood.</param>
        static void Window(Hole o, int trim)
        {
            if (lod == 2) { Part(HousePart.Windows); b.Box(Mat.Glass, Glass, o.X, o.Y, 0.01f, o.W, o.H, 0.04f); return; }
            Sash(o.X, o.Y, o.W, o.H, -0.17f, o.H > 1.8f); Part(HousePart.Stonework); int c = s.Stone; b.Box(Mat.Plaster, c, o.X, o.Y - 0.11f, 0.03f, o.W + 0.42f, 0.11f, 0.26f); b.Box(Mat.Plaster, c, o.X, o.Y - 0.16f, 0.02f, o.W + 0.34f, 0.05f, 0.18f); float t = o.Y + o.H;
            if (trim == 0) { b.Box(Mat.Stone, c, o.X, t, 0.01f, o.W + 0.4f, 0.24f, 0.06f); return; } if (trim == 1) { Voussoirs(o.X, t, o.W); return; }
            foreach (float q in new[] { -1f, 1f }) { b.Box(Mat.Plaster, c, o.X + q * (o.W / 2 + 0.09f), o.Y, 0.03f, 0.18f, o.H, 0.08f); if (lod == 0) b.Box(Mat.Plaster, c, o.X + q * (o.W / 2 + 0.145f), o.Y, 0.05f, 0.05f, o.H, 0.09f); } b.Box(Mat.Plaster, c, o.X, t, 0.03f, o.W + 0.36f, 0.2f, 0.09f); if (lod == 0) b.Box(Mat.Plaster, c, o.X, t + 0.14f, 0.05f, o.W + 0.4f, 0.05f, 0.1f);
            if (o.Y > FloorY(2)) { Keystone(o.X, t, 0.2f); return; } Hood(o.X, t + 0.2f, o.W + 0.62f);
        }
        static void Keystone(float x, float y, float h) { b.Box(Mat.Plaster, s.Stone, x, y - 0.05f, 0.07f, 0.2f, h + 0.08f, 0.14f); b.Box(Mat.Plaster, s.Stone, x, y + h * 0.4f, 0.085f, 0.24f, h * 0.68f, 0.15f); }
        static void Voussoirs(float x, float y, float w) { int n = lod == 0 ? 7 : 1; for (int i = 0; i < n; i++) { float a = i - (n - 1) / 2f; b.Box(Mat.Plaster, s.Stone, x + a * (w + 0.3f) / n, y - 0.01f, a == 0 ? 0.05f : 0.03f, (w + 0.3f) / n - 0.025f, a == 0 ? 0.46f : 0.36f, 0.09f, 0, -a * 5f); } }
        static void Hood(float x, float y, float w)
        {
            int c = s.Stone; if (lod == 0) foreach (float q in new[] { -1f, 1f }) Console(x + q * (w / 2 - 0.14f), y - 0.06f, 0.15f, 0.36f, 0.2f); b.Box(Mat.Plaster, c, x, y + 0.02f, 0.03f, w - 0.1f, 0.18f, 0.1f); b.Box(Mat.Plaster, c, x, y + 0.2f, 0.12f, w, 0.07f, 0.28f); b.Box(Mat.Plaster, c, x, y + 0.27f, 0.15f, w + 0.1f, 0.05f, 0.34f); float t = y + 0.32f;
            if (s.Hood == HoodKind.Pediment)
            {
                float h = w * 0.2f; var k = MeshBuilder.Hex(c); b.Tri(V(x - w / 2, t, 0.1f), V(x + w / 2, t, 0.1f), V(x, t + h, 0.1f), V(0, 0, 1), V(0, 0, 1), V(0, 0, 1), Mat.Plaster, k); foreach (float q in new[] { -1f, 1f }) { float a = Mathf.Atan2(h, w / 2) * Mathf.Rad2Deg, l = Mathf.Sqrt(h * h + w * w / 4) + 0.08f; b.Box(Mat.Plaster, c, x + q * w / 4, t + h / 2 - 0.02f, 0.15f, l, 0.09f, 0.34f, 0, -q * a); } if (lod == 0) b.Ball(Mat.Plaster, c, x, t + h * 0.4f, 0.1f, 0.1f, 0.08f, 0.05f, 10);
            }
            else if (s.Hood == HoodKind.Arch)
            {
                int n = lod == 0 ? 10 : 5; float r = w * 0.66f, half = Mathf.Atan2(w / 2, r * 0.78f), cy = t - Mathf.Cos(half) * r; Vector3 z = V(0, 0, 1); var k = MeshBuilder.Hex(c); for (int i = 0; i < n; i++) { float a = -half + 2 * half * i / n, e = -half + 2 * half * (i + 1) / n, m = (a + e) / 2; b.Box(Mat.Plaster, c, x + Mathf.Sin(m) * r, cy + Mathf.Cos(m) * r - 0.045f, 0.15f, 2 * r * Mathf.Sin((e - a) / 2) + 0.03f, 0.09f, 0.34f, 0, -m * Mathf.Rad2Deg); b.Tri(V(x, t, 0.1f), V(x + Mathf.Sin(a) * r, cy + Mathf.Cos(a) * r, 0.1f), V(x + Mathf.Sin(e) * r, cy + Mathf.Cos(e) * r, 0.1f), z, z, z, Mat.Plaster, k); } if (lod == 0) { b.Ball(Mat.Plaster, c, x, t + 0.09f, 0.1f, 0.13f, 0.1f, 0.07f, 10); foreach (float q in new[] { -1f, 1f }) b.Ball(Mat.Plaster, c, x + q * 0.24f, t + 0.06f, 0.1f, 0.13f, 0.045f, 0.04f, 8); }
            }
        }
        /// <summary>An S-shaped stone bracket.</summary>
        static void Console(float x, float y, float w, float h, float d) { int c = s.Stone; b.Box(Mat.Plaster, c, x, y + h * 0.62f, d * 0.5f, w, h * 0.38f, d); b.Box(Mat.Plaster, c, x, y + h * 0.3f, d * 0.36f, w * 0.92f, h * 0.36f, d * 0.72f); b.Box(Mat.Plaster, c, x, y, d * 0.22f, w * 0.84f, h * 0.34f, d * 0.44f); b.Cyl(Mat.Plaster, c, x, y + h * 0.78f - w * 0.55f, d * 0.98f, h * 0.15f, h * 0.15f, w * 1.1f, 8, 1, 0, 90); }

        static void Shutters(Hole o)
        {
            Part(HousePart.Shutters); if (lod == 2) return; float w = 0.5f, frame = 0.06f; int c = s.Shutter;
            foreach (float q in new[] { -1f, 1f })
            {
                float open = lod == 0 ? 4 + (float)rnd.NextDouble() * 10 : 5; b.Push(o.X + q * (o.W / 2 + 0.2f), o.Y, 0.09f, -q * open); float x = q * w / 2; b.Box(Mat.Wood, c, x - w / 2 + frame / 2, 0, 0, frame, o.H, 0.05f); b.Box(Mat.Wood, c, x + w / 2 - frame / 2, 0, 0, frame, o.H, 0.05f); foreach (float y in new[] { 0, o.H * 0.42f, o.H - 0.08f }) b.Box(Mat.Wood, c, x, y, 0, w, 0.08f, 0.05f);
                if (lod == 0) { int n = (int)(o.H / 0.095f); for (int i = 1; i < n; i++) b.Box(Mat.Plain, c, x, i * o.H / n, 0, w - frame * 2, 0.075f, 0.012f, -38); foreach (float y in new[] { 0.2f, o.H - 0.3f }) b.Box(Mat.Metal, Iron, x, y, 0.03f, w * 0.9f, 0.035f, 0.012f); } else b.Box(Mat.Wood, c, x, 0, 0, w - 0.02f, o.H, 0.02f); b.Pop();
            }
        }

        // ------------------------------------------------------------------ balconies
        static bool HasBalcony(int bay) { return s.Balcony == 2 || s.Balcony == 3 || s.Balcony == 1 && bay == s.Bays / 2; }
        static void Balcony(float x, float y, float w, float depth)
        {
            Part(HousePart.Balconies); int c = s.Stone; b.Box(Mat.Stone, c, x, y - 0.16f, depth / 2, w, 0.1f, depth); b.Box(Mat.Plaster, c, x, y - 0.06f, depth / 2 + 0.03f, w + 0.12f, 0.06f, depth + 0.06f); if (lod == 2) { return; } b.Box(Mat.Plaster, c, x, y - 0.22f, depth / 2 - 0.05f, w - 0.12f, 0.06f, depth - 0.1f);
            int n = Mathf.Max(2, (int)Mathf.Round(w / 1.35f) + 1); for (int i = 0; i < n; i++) { float k = x - w / 2 + 0.2f + (w - 0.4f) * i / (n - 1); Console(k, y - 0.72f, 0.18f, 0.52f, depth * 0.78f); }
            Railing(V(x - w / 2, y, depth), V(x + w / 2, y, depth)); Railing(V(x - w / 2, y, 0), V(x - w / 2, y, depth)); Railing(V(x + w / 2, y, 0), V(x + w / 2, y, depth));
        }
        /// <summary>Wrought iron: rails, twisted balusters, and rings with scrolls between them.</summary>
        static void Railing(Vector3 a, Vector3 c)
        {
            const float H = 0.98f; Vector3 up = V(0, 1, 0), d = c - a; float len = d.magnitude; d = d.normalized; b.Bar(Mat.Metal, Iron, a + up * H, c + up * H, 0.028f); b.Bar(Mat.Metal, Iron, a + up * 0.08f, c + up * 0.08f, 0.015f); if (lod > 0) { b.Bar(Mat.Metal, Iron, a + up * 0.5f, c + up * 0.5f, 0.02f); for (int i = 0; i <= 4; i++) b.Bar(Mat.Metal, Iron, a + d * (len * i / 4), a + d * (len * i / 4) + up * H, 0.02f); return; }
            b.Bar(Mat.Metal, Iron, a + up * 0.78f, c + up * 0.78f, 0.013f); int n = Mathf.Max(2, (int)Mathf.Round(len / 0.21f)); float g = len / n; foreach (var p in new[] { a, c }) { b.Bar(Mat.Metal, Iron, p, p + up * (H + 0.06f), 0.026f); b.Ball(Mat.Metal, Brass, p.x, p.y + H + 0.1f, p.z, 0.045f, 0.045f, 0.045f, 8); }
            for (int i = 0; i < n; i++) { Vector3 m = a + d * (g * (i + 0.5f)), e = a + d * (g * i); if (i > 0) b.Bar(Mat.Metal, Iron, e + up * 0.08f, e + up * H, 0.0105f); Ring(m + up * 0.88f, d, g * 0.42f, 10); Scroll(m + up * 0.43f, d, g * 0.4f, 0.32f); }
        }
        static void Ring(Vector3 c, Vector3 d, float r, int n) { for (int i = 0; i < n; i++) { float p = i * Mathf.PI * 2 / n, q = (i + 1) * Mathf.PI * 2 / n; b.Bar(Mat.Metal, Iron, c + d * (Mathf.Cos(p) * r) + V(0, Mathf.Sin(p) * r, 0), c + d * (Mathf.Cos(q) * r) + V(0, Mathf.Sin(q) * r, 0), 0.007f); } }
        static void Scroll(Vector3 c, Vector3 d, float w, float h) { Vector3 last = c; for (int i = 0; i <= 14; i++) { float t = -1 + i / 7f, x = Mathf.Sin(t * Mathf.PI) * w; var p = c + d * x + V(0, t * h, 0); if (i > 0) b.Bar(Mat.Metal, Iron, last, p, 0.0075f); last = p; } }

        // ------------------------------------------------------------------ ground level
        static void Plinth()
        {
            Part(HousePart.Foundation); b.Box(Mat.Stone, 0x938a7b, 0, -0.6f, 0, W + 0.16f, Base + 0.46f, D + 0.16f); b.Box(Mat.Plaster, 0xa79d8b, 0, Base - 0.14f, 0, W + 0.26f, 0.07f, D + 0.26f); b.Box(Mat.Plaster, 0xa79d8b, 0, Base - 0.07f, 0, W + 0.18f, 0.07f, D + 0.18f); if (lod > 0) return;
            for (int i = 0; i < s.Bays; i++) if (i != DoorBay) { float x = BayX(i), z = D / 2 + 0.08f; b.Box(Mat.Plain, 0x0c0d0e, x, 0.22f, z, 0.72f, 0.34f, 0.02f); b.Box(Mat.Plaster, s.Stone, x, 0.56f, z + 0.01f, 0.95f, 0.1f, 0.06f); foreach (float q in new[] { -0.42f, 0.42f }) b.Box(Mat.Plaster, s.Stone, x + q, 0.2f, z + 0.01f, 0.1f, 0.36f, 0.06f); for (int k = 0; k < 6; k++) b.Bar(Mat.Metal, Iron, V(x - 0.3f + k * 0.12f, 0.22f, z + 0.035f), V(x - 0.3f + k * 0.12f, 0.56f, z + 0.035f), 0.011f); }
        }
        static void Entrance()
        {
            float x = BayX(DoorBay), z = D / 2, y = Base - 0.35f; b.Push(x, 0, z); Part(HousePart.Foundation); for (int i = 0; i < 3; i++) b.Box(Mat.Stone, 0xb0a691, 0, -0.1f, 0.62f - i * 0.17f + 0.09f, 2.0f, 0.27f + i * 0.165f, 0.38f + 0.01f * i); b.Box(Mat.Stone, 0xb0a691, 0, -0.1f, 0.12f, 2.0f, 0.6f, 0.44f);
            Part(HousePart.Doors); if (lod == 2) { b.Box(Mat.Wood, s.Door, 0, y, 0.02f, 1.35f, 2.5f, 0.05f); b.Pop(); return; } float d = -0.2f; b.Box(Mat.Wood, s.Door, 0, y, d, 1.35f, 2.42f, 0.05f);
            foreach (float q in new[] { -1f, 1f }) { float c = q * 0.335f; b.Box(Mat.Wood, s.Door, c - 0.27f, y, d + 0.035f, 0.1f, 2.42f, 0.05f); b.Box(Mat.Wood, s.Door, c + 0.27f, y, d + 0.035f, 0.1f, 2.42f, 0.05f); foreach (float r in new[] { 0, 0.78f, 1.02f, 2.3f }) b.Box(Mat.Wood, s.Door, c, y + r, d + 0.035f, 0.6f, 0.12f, 0.05f); if (lod == 0) { b.Box(Mat.Wood, s.Door, c, y + 0.2f, d + 0.03f, 0.3f, 0.5f, 0.05f); b.Box(Mat.Wood, s.Door, c, y + 1.24f, d + 0.03f, 0.3f, 0.96f, 0.05f); b.Box(Mat.Metal, Brass, c, y + 0.03f, d + 0.065f, 0.5f, 0.1f, 0.01f); } }
            if (lod == 0) { b.Box(Mat.Wood, s.Door, 0, y, d + 0.07f, 0.07f, 2.42f, 0.04f); b.Ball(Mat.Metal, Brass, 0.1f, y + 1.0f, d + 0.12f, 0.045f, 0.045f, 0.045f, 10); b.Cyl(Mat.Metal, Brass, 0.335f, y + 1.62f, d + 0.06f, 0.05f, 0.05f, 0.03f, 10, 1, 90); Ring(V(0.335f, y + 1.57f, d + 0.1f), V(1, 0, 0), 0.055f, 10); b.Box(Mat.Metal, Brass, -0.335f, y + 1.06f, d + 0.065f, 0.24f, 0.05f, 0.015f); }
            Part(HousePart.Windows); b.Box(Mat.Plain, s.Joinery, 0, y + 2.42f, d + 0.05f, 1.35f, 0.1f, 0.1f); b.Box(Mat.Glass, 0x5a4d35, 0, y + 2.52f, d, 1.35f, 0.73f, 0.03f); if (lod == 0) { for (int i = 0; i < 7; i++) { float a = (i + 0.5f) * Mathf.PI / 7; b.Bar(Mat.Plain, s.Joinery, V(Mathf.Cos(a) * 0.14f, y + 2.52f + Mathf.Sin(a) * 0.14f, d + 0.04f), V(Mathf.Cos(a) * 0.62f, y + 2.52f + Mathf.Sin(a) * 0.62f, d + 0.04f), 0.013f); } for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 12, e = (i + 1) * Mathf.PI / 12; foreach (float r in new[] { 0.14f, 0.62f }) b.Bar(Mat.Plain, s.Joinery, V(Mathf.Cos(a) * r, y + 2.52f + Mathf.Sin(a) * r, d + 0.04f), V(Mathf.Cos(e) * r, y + 2.52f + Mathf.Sin(e) * r, d + 0.04f), 0.016f); } }
            // pilasters and entablature
            Part(HousePart.Stonework); foreach (float q in new[] { -1f, 1f }) { float c = q * 0.92f; b.Box(Mat.Plaster, s.Stone, c, y, 0.1f, 0.42f, 0.36f, 0.24f); b.Box(Mat.Plaster, s.Stone, c, y + 0.36f, 0.08f, 0.32f, 2.6f, 0.18f); if (lod == 0) for (int i = -1; i < 2; i++) b.Box(Mat.Plaster, s.Stone, c + i * 0.09f, y + 0.46f, 0.17f, 0.045f, 2.4f, 0.03f); b.Box(Mat.Plaster, s.Stone, c, y + 2.96f, 0.1f, 0.4f, 0.1f, 0.24f); b.Box(Mat.Plaster, s.Stone, c, y + 3.06f, 0.12f, 0.46f, 0.1f, 0.28f); }
            if (s.Balcony == 1 && s.Bays % 2 == 1 || s.Balcony == 3) { b.Box(Mat.Plaster, s.Stone, 0, y + 3.16f, 0.1f, 2.3f, 0.26f, 0.24f); } else { b.Box(Mat.Plaster, s.Stone, 0, y + 3.16f, 0.1f, 2.3f, 0.24f, 0.24f); b.Box(Mat.Plaster, s.Stone, 0, y + 3.4f, 0.18f, 2.5f, 0.09f, 0.42f); }
            if (lod == 0) { Part(HousePart.Lanterns); foreach (float q in new[] { -1f, 1f }) Lantern(q * 1.36f, y + 2.15f); Part(HousePart.Foundation); foreach (float q in new[] { -1f, 1f }) { float h = q * 0.95f; b.Bar(Mat.Metal, Iron, V(h, 0, 0.82f), V(h, 0.95f, 0.82f), 0.018f); b.Bar(Mat.Metal, Iron, V(h, 0.95f, 0.82f), V(h, 1.42f, 0.2f), 0.02f); b.Bar(Mat.Metal, Iron, V(h, 0.5f, 0.2f), V(h, 1.42f, 0.2f), 0.018f); b.Ball(Mat.Metal, Brass, h, 1.0f, 0.82f, 0.05f, 0.05f, 0.05f, 8); } }
            b.Pop(); b.Push(0, 0, z); if (s.Balcony == 1) Balcony(BayX(s.Bays / 2), FloorY(1) + 0.12f, 2.3f, 0.95f); if (s.Balcony == 2) for (int i = 0; i < s.Bays; i++) Balcony(BayX(i), FloorY(1) + 0.12f, 1.75f, 0.7f); if (s.Balcony == 3) Balcony(0, FloorY(1) + 0.12f, s.Bays * s.Bay - 0.3f, 0.95f); b.Pop();
        }
        static void Lantern(float x, float y) { b.Bar(Mat.Metal, Iron, V(x, y + 0.5f, 0), V(x, y + 0.56f, 0.3f), 0.014f); b.Cyl(Mat.Metal, Iron, x, y - 0.03f, 0.3f, 0.06f, 0.08f, 0.05f, 6); b.Cyl(Mat.Glass, 0xe0bd78, x, y + 0.02f, 0.3f, 0.07f, 0.12f, 0.28f, 6); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; b.Bar(Mat.Metal, Iron, V(x + Mathf.Sin(a) * 0.075f, y + 0.02f, 0.3f + Mathf.Cos(a) * 0.075f), V(x + Mathf.Sin(a) * 0.125f, y + 0.3f, 0.3f + Mathf.Cos(a) * 0.125f), 0.007f); } b.Cyl(Mat.Metal, Iron, x, y + 0.3f, 0.3f, 0.16f, 0.03f, 0.13f, 6); b.Ball(Mat.Metal, Iron, x, y + 0.46f, 0.3f, 0.03f, 0.04f, 0.03f, 6); }
        static void ShopWindow(Hole o)
        {
            if (lod == 2) { Window(o, 0); return; } Part(HousePart.Windows); b.Box(Mat.Glass, 0x3a3226, o.X, o.Y, -0.14f, o.W, o.H, 0.03f); int c = s.Door; b.Box(Mat.Wood, c, o.X, o.Y - 0.75f, 0.03f, o.W + 0.3f, 0.75f, 0.1f); foreach (float q in new[] { -1f, 0, 1f }) b.Box(Mat.Wood, c, o.X + q * (o.W / 2 - 0.04f), o.Y, -0.08f, 0.09f, o.H, 0.12f); b.Box(Mat.Wood, c, o.X, o.Y + o.H * 0.74f, -0.08f, o.W, 0.08f, 0.12f); foreach (float q in new[] { -0.65f, 0, 0.65f }) b.Box(Mat.Wood, c, o.X + q, o.Y - 0.62f, 0.07f, 0.55f, 0.48f, 0.05f);
            Part(HousePart.Stonework); b.Box(Mat.Wood, c, o.X, o.Y + o.H, 0.08f, o.W + 0.4f, 0.5f, 0.14f); b.Box(Mat.Wood, 0xb79a5a, o.X, o.Y + o.H + 0.14f, 0.13f, o.W * 0.7f, 0.18f, 0.06f); b.Box(Mat.Wood, c, o.X, o.Y + o.H + 0.5f, 0.17f, o.W + 0.55f, 0.08f, 0.34f); if (lod > 0) return;
            Part(HousePart.Shutters); for (int i = 0; i < 12; i++) b.Box(Mat.Cloth, i % 2 == 0 ? 0x8a3f38 : 0xcfc5b0, o.X - 1.1f + i * 0.2f, o.Y + o.H - 0.16f, 0.62f, 0.2f, 0.02f, 1.05f, 24); for (int i = 0; i < 9; i++) { int[] g = { 0x6d3f45, 0x8d8068, 0x3f5560, 0x7f6a3c }; b.Box(Mat.Cloth, g[rnd.Next(4)], o.X - 0.8f + i * 0.2f, o.Y + 0.03f, -0.1f, 0.15f, 0.2f + 0.25f * (float)rnd.NextDouble(), 0.05f); }
        }
        static void BackDoor(Hole o) { Part(HousePart.Doors); b.Box(Mat.Wood, 0x4b4034, o.X, o.Y, lod == 2 ? 0.01f : -0.18f, o.W, o.H, 0.06f); if (lod == 2) return; b.Box(Mat.Glass, Glass, o.X, o.Y + 1.3f, -0.14f, 0.6f, 0.7f, 0.03f); b.Box(Mat.Wood, 0x4b4034, o.X, o.Y + 1.3f, -0.12f, 0.05f, 0.7f, 0.03f); b.Ball(Mat.Metal, Brass, o.X + 0.38f, o.Y + 1.02f, -0.11f, 0.04f, 0.04f, 0.04f, 8); Part(HousePart.Stonework); b.Box(Mat.Stone, s.Stone, o.X, o.Y + o.H, 0.01f, o.W + 0.4f, 0.24f, 0.06f); Part(HousePart.Foundation); b.Box(Mat.Stone, 0xa1978a, o.X, -0.1f, 0.4f, 1.5f, Base + 0.03f, 0.8f); b.Box(Mat.Stone, 0xa1978a, o.X, -0.1f, 0.95f, 1.5f, 0.62f, 0.34f); b.Box(Mat.Stone, 0xa1978a, o.X, -0.1f, 1.26f, 1.5f, 0.34f, 0.34f); }
        static void RearPorch()
        {
            // timber canopy over the back door, a water butt and stacked firewood
            b.Push(0, 0, 0, 180); b.Push(BayX(DoorBay), 0, D / 2); Part(HousePart.Doors); foreach (float q in new[] { -1f, 1f }) { b.Bar(Mat.Wood, 0x5a4636, V(q * 0.85f, 3.35f, 0.02f), V(q * 0.85f, 3.35f, 1.15f), 0.05f); b.Bar(Mat.Wood, 0x5a4636, V(q * 0.85f, 2.65f, 0.02f), V(q * 0.85f, 3.32f, 0.95f), 0.045f); } Slope(V(-1.1f, 3.36f, 1.35f), V(1.1f, 3.36f, 1.35f), V(1.1f, 3.86f, 0.02f), V(-1.1f, 3.86f, 0.02f), HousePart.Doors); b.Pop(); b.Pop();
            Part(HousePart.Drainage); float x = -W / 2 + 0.55f, z = -D / 2 - 0.5f; b.Cyl(Mat.Wood, 0x6d523c, x, 0, z, 0.34f, 0.4f, 0.55f, 14); b.Cyl(Mat.Wood, 0x6d523c, x, 0.55f, z, 0.4f, 0.34f, 0.55f, 14); foreach (float y in new[] { 0.15f, 0.52f, 0.9f }) b.Cyl(Mat.Metal, 0x3b3936, x, y, z, 0.405f, 0.405f, 0.05f, 14); b.Cyl(Mat.Glass, Glass, x, 1.0f, z, 0.32f, 0.32f, 0.03f, 14);
            for (int j = 0; j < 5; j++) for (int i = 0; i < 9 - j % 2; i++) b.Cyl(Mat.Wood, i % 3 == 0 ? 0x8a6a4b : 0x755841, W / 2 - 2.1f + i * 0.2f + j % 2 * 0.1f, 0.1f + j * 0.175f - 0.3f, -D / 2 - 0.42f, 0.098f, 0.098f, 0.6f, 7, 1, 90);
        }

        // ------------------------------------------------------------------ cornices, quoins, oriel
        static void Belt(float y, float h, float o, Mat m, int c) { b.Box(m, c, 0, y, 0, W + o * 2, h, D + o * 2); }
        static void Bands()
        {
            Part(HousePart.Cornices); for (int f = 1; f < s.Floors; f++) { float y = FloorY(f) - 0.16f; Belt(y, 0.13f, 0.05f, Mat.Plaster, s.Stone); if (lod < 2) Belt(y + 0.13f, 0.06f, 0.1f, Mat.Plaster, s.Stone); }
            Belt(wallTop - 0.42f, 0.1f, 0.06f, Mat.Plaster, s.Stone); Belt(wallTop - 0.02f, 0.14f, 0.3f, Mat.Plaster, s.Stone); Belt(wallTop + 0.12f, 0.09f, 0.42f, Mat.Plaster, s.Stone); Belt(wallTop + 0.21f, 0.06f, 0.48f, Mat.Plaster, s.Stone); if (lod == 2) return; Belt(wallTop - 0.1f, 0.08f, 0.14f, Mat.Plaster, s.Stone);
            for (int k = 0; k < 4; k++) { float len = k % 2 == 0 ? W : D, dist = k % 2 == 0 ? D / 2 : W / 2; b.Push(0, 0, 0, k * 90); b.Push(0, 0, dist); int n = (int)(len / 0.62f); if (lod == 0 || k == 0) for (int i = 0; i <= n; i++) { float x = -len / 2 + len * i / n; b.Box(Mat.Plaster, s.Stone, x, wallTop - 0.14f, 0.19f, 0.15f, 0.13f, 0.38f); if (lod == 0) b.Box(Mat.Plaster, s.Stone, x, wallTop - 0.24f, 0.1f, 0.13f, 0.1f, 0.2f); } if (lod == 0 && k == 0) for (int i = 0; i < n * 3; i++) b.Box(Mat.Plaster, s.Stone, -len / 2 + len * (i + 0.5f) / (n * 3), wallTop - 0.5f, 0.05f, 0.11f, 0.08f, 0.1f); b.Pop(); b.Pop(); }
        }
        static void Quoins()
        {
            Part(HousePart.Stonework); for (int f = s.StoneGround ? 1 : 0; f < s.Floors; f++) { float y = FloorY(f) + 0.05f, h = FloorH[f] - 0.25f - (f == s.Floors - 1 ? 0.3f : 0); int n = (int)(h / 0.36f); if (lod > 0) n = Mathf.Max(3, n / 2); for (int i = 0; i < n; i++) foreach (float q in new[] { -1f, 1f }) { bool wide = i % 2 == 0; float a = wide ? 0.62f : 0.4f, d = wide ? 0.4f : 0.62f; b.Box(Mat.Plaster, s.Stone, q * (W / 2 - a / 2 + 0.05f), y + h * i / n, D / 2 - d / 2 + 0.05f, a, h / n - 0.03f, d); } }
        }
        static int OrielBay { get { return 0; } }
        static void Oriel()
        {
            float x = BayX(OrielBay), y0 = FloorY(1) - 0.1f, y1 = FloorY(System.Math.Min(3, s.Floors)) - 0.5f; b.Push(x, 0, D / 2); Vector3[] p = { V(-1.2f, 0, 0), V(-0.72f, 0, 0.85f), V(0.72f, 0, 0.85f), V(1.2f, 0, 0) }; Vector3 up = V(0, 1, 0);
            for (int i = 0; i < 3; i++)
            {
                Vector3 a = p[i], c = p[i + 1], d = (c - a), m = (a + c) * 0.5f; float len = d.magnitude, yaw = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg; b.Push(m.x, 0, m.z, yaw); Part(HousePart.Walls); b.Box(Mat.Wood, s.Joinery, 0, y0, -0.06f, len, y1 - y0, 0.12f); for (int f = 1; f < System.Math.Min(3, s.Floors); f++) { float wy = FloorY(f) + 0.8f, wh = f == 1 ? 2.0f : 1.7f; Sash(0, wy, len - 0.3f, wh, 0.05f, true); Part(HousePart.Stonework); b.Box(Mat.Wood, s.Joinery, 0, wy - 0.1f, 0.06f, len + 0.06f, 0.1f, 0.16f); if (lod == 0) b.Box(Mat.Wood, s.Joinery, 0, wy - 0.62f, 0.02f, len - 0.36f, 0.42f, 0.05f); b.Box(Mat.Wood, s.Joinery, 0, wy + wh, 0.06f, len + 0.08f, 0.12f, 0.14f); } Part(HousePart.Cornices); b.Box(Mat.Plaster, s.Stone, 0, y1 - 0.02f, 0.08f, len + 0.2f, 0.14f, 0.3f); b.Box(Mat.Plaster, s.Stone, 0, y0 - 0.02f, 0.05f, len + 0.1f, 0.14f, 0.22f); b.Pop();
                Part(HousePart.Roof); var n = V((a + c).x, 1.3f, (a + c).z + 0.2f).normalized; var k = MeshBuilder.Hex(Lead); Vector3 ea = V(a.x * 1.1f, y1 + 0.12f, a.z * 1.14f), ec = V(c.x * 1.1f, y1 + 0.12f, c.z * 1.14f), top = V(0, y1 + 0.75f, 0); b.Tri(ea, ec, top, n, n, n, Mat.Metal, k); Part(HousePart.Stonework); var u = V((a + c).x, -1.6f, (a + c).z).normalized; b.Tri(V(a.x, y0, a.z), V(c.x, y0, c.z), V(0, y0 - 0.95f, 0), u, u, u, Mat.Plaster, MeshBuilder.Hex(s.Stone));
            }
            b.Pop();
        }

        // ------------------------------------------------------------------ roof
        const float Course = 0.4075f; // two rows of the tile texture
        /// <summary>A tiled slope with overlapping courses. a and c are the eaves, d and e the top edge.</summary>
        static void Slope(Vector3 a, Vector3 c, Vector3 d, Vector3 e, HousePart part = HousePart.Roof)
        {
            Part(part); Vector3 up = (e + d) * 0.5f - (a + c) * 0.5f, n = Vector3.Cross(c - a, up).normalized; if (n.y < 0) n = -n; float len = up.magnitude; int rows = lod == 0 ? Mathf.Max(1, (int)Mathf.Round(len / Course)) : 1; var k = MeshBuilder.Hex(s.Tiles); b.UvOrigin = a;
            for (int i = 0; i < rows; i++) { float t = (float)i / rows, q = (i + 1f) / rows; Vector3 lift = n * (lod == 0 ? 0.05f : 0.02f), l0 = a + (e - a) * t, r0 = c + (d - c) * t, l1 = a + (e - a) * q, r1 = c + (d - c) * q; b.Quad(l0 + lift, r0 + lift, r1 + n * 0.012f, l1 + n * 0.012f, n, Mat.Tiles, k); if (lod == 0) b.Quad(l0 - n * 0.02f, r0 - n * 0.02f, r0 + lift, l0 + lift, -up.normalized, Mat.Tiles, k); } b.UvOrigin = V(0, 0, 0);
        }
        static void Ridge(Vector3 a, Vector3 c) { Part(HousePart.Roof); if (lod > 0) { b.Bar(Mat.Tiles, s.Tiles, a, c, 0.1f); return; } Vector3 d = c - a; int n = Mathf.Max(1, (int)Mathf.Round(d.magnitude / 0.42f)); for (int i = 0; i < n; i++) { Vector3 p = a + d * ((float)i / n), q = a + d * ((i + 1.12f) / n); b.Bar(Mat.Tiles, i % 2 == 0 ? s.Tiles : s.Tiles + 0x060302, p, q, 0.085f + 0.012f * (i % 2)); } }

        static void Roof()
        {
            float y = wallTop + 0.27f, x = W / 2 + 0.4f, z = D / 2 + 0.42f; Mat gm = s.Wall == Mat.Brick ? Mat.Brick : Mat.Brick; int gc = s.Wall == Mat.Brick ? s.WallColour : 0x8d6353;
            if (s.Roof == RoofKind.Gable)
            {
                float h = 3.6f; Slope(V(-W / 2, y, z), V(W / 2, y, z), V(W / 2, y + h, 0), V(-W / 2, y + h, 0)); Slope(V(-W / 2, y, -z), V(W / 2, y, -z), V(W / 2, y + h, 0), V(-W / 2, y + h, 0)); Ridge(V(-W / 2, y + h + 0.02f, 0), V(W / 2, y + h + 0.02f, 0));
                foreach (float q in new[] { -1f, 1f }) { Part(HousePart.Walls); float gx = q * (W / 2 + 0.02f); Vector3 n = V(q, 0, 0); b.Tri(V(gx, y - 0.02f, -D / 2 - 0.1f), V(gx, y - 0.02f, D / 2 + 0.1f), V(gx, y + h, 0), n, n, n, gm, MeshBuilder.Hex(gc)); Part(HousePart.Stonework); foreach (float t in new[] { -1f, 1f }) { float l = Mathf.Sqrt(h * h + z * z) + 0.25f, a = Mathf.Atan2(h, z) * Mathf.Rad2Deg; b.Box(Mat.Plaster, s.Stone, q * (W / 2 + 0.02f), y + h / 2 + 0.04f, t * z / 2, 0.36f, 0.16f, l, t * a); b.Box(Mat.Plaster, s.Stone, q * (W / 2 + 0.02f), y - 0.05f, t * (z - 0.12f), 0.42f, 0.42f, 0.45f); } b.Box(Mat.Plaster, s.Stone, q * (W / 2 + 0.02f), y + h, 0, 0.42f, 0.3f, 0.5f); if (lod == 0) { b.Ball(Mat.Plaster, s.Stone, q * (W / 2 + 0.02f), y + h + 0.46f, 0, 0.18f, 0.2f, 0.18f, 12); b.Cyl(Mat.Glass, Glass, q * (W / 2 + 0.03f), y + h * 0.42f, 0, 0.3f, 0.3f, 0.04f, 16, 1, 0, 90); b.Push(q * (W / 2 + 0.05f), y + h * 0.42f + 0.02f, 0, 90); Part(HousePart.Windows); Ring2(0.33f, 0.05f); b.Pop(); } }
                Dormers(y, h, z, 0.34f);
            }
            else if (s.Roof == RoofKind.Hip) { float h = 2.7f, r = W / 2 - 3.6f; Slope(V(-x, y, z), V(x, y, z), V(r, y + h, 0), V(-r, y + h, 0)); Slope(V(-x, y, -z), V(x, y, -z), V(r, y + h, 0), V(-r, y + h, 0)); foreach (float q in new[] { -1f, 1f }) { Slope(V(q * x, y, -z), V(q * x, y, z), V(q * r, y + h, 0), V(q * r, y + h, 0)); foreach (float t in new[] { -1f, 1f }) Ridge(V(q * x, y + 0.05f, t * z), V(q * r, y + h + 0.03f, 0)); } Ridge(V(-r, y + h + 0.03f, 0), V(r, y + h + 0.03f, 0)); Dormers(y, h, z, 0.3f); }
            else
            {
                float h = 2.7f, k = 0.95f, h2 = 1.0f, r = W / 2 - 2.6f; Vector3[] lo = { V(-x, y, z), V(x, y, z), V(x, y, -z), V(-x, y, -z) }, hi = { V(-x + k, y + h, z - k), V(x - k, y + h, z - k), V(x - k, y + h, -z + k), V(-x + k, y + h, -z + k) }, tp = { V(-r, y + h + h2, 0), V(r, y + h + h2, 0), V(r, y + h + h2, 0), V(-r, y + h + h2, 0) };
                for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; Slope(lo[i], lo[j], hi[j], hi[i]); Slope(hi[i], hi[j], tp[j], tp[i]); Ridge(lo[i] + V(0, 0.05f, 0), hi[i] + V(0, 0.03f, 0)); Ridge(hi[i] + V(0, 0.03f, 0), tp[i] + V(0, 0.03f, 0)); Part(HousePart.Cornices); b.Bar(Mat.Metal, Lead, hi[i], hi[j], 0.09f); } Ridge(tp[0], tp[1]);
                if (lod == 0) { Part(HousePart.Balconies); Vector3 u = V(0, 0.75f, 0); Vector3 a = V(-r, y + h + h2 + 0.05f, 0), c = V(r, y + h + h2 + 0.05f, 0); b.Bar(Mat.Metal, Iron, a + u * 0.6f, c + u * 0.6f, 0.012f); int n = (int)(2 * r / 0.24f); for (int i = 0; i <= n; i++) { Vector3 p = a + (c - a) * ((float)i / n); b.Bar(Mat.Metal, Iron, p, p + u * (i % 2 == 0 ? 0.95f : 0.7f), 0.01f); if (i < n) Ring(p + (c - a) * (0.5f / n) + u * 0.3f, V(1, 0, 0), 0.09f, 8); } }
                Dormers(y, h, z, 0.62f);
            }
        }
        static void Ring2(float r, float t) { int n = 18; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, c = (i + 1) * Mathf.PI * 2 / n; b.Bar(Mat.Plaster, s.Stone, V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0), V(Mathf.Cos(c) * r, Mathf.Sin(c) * r, 0), t); } b.Bar(Mat.Plain, s.Joinery, V(-r, 0, 0), V(r, 0, 0), 0.02f); b.Bar(Mat.Plain, s.Joinery, V(0, -r, 0), V(0, r, 0), 0.02f); }

        static void Dormers(float y, float h, float z, float steep)
        {
            bool mansard = s.Roof == RoofKind.Mansard; int n = mansard ? s.Bays : s.Bays - 1; for (int side = 0; side < 2; side++) for (int i = 0; i < n; i++)
            {
                if (side == 1 && (lod > 0 || i % 2 == 1)) continue; float x = (i - (n - 1) / 2f) * s.Bay * (mansard ? 1 : 1.15f); b.Push(0, 0, 0, side * 180); float fy = y + (mansard ? 0.35f : 0.62f), fz = mansard ? z - 0.28f : z - (fy - y) / h * z, w = 1.35f, wh = 1.45f, back = mansard ? 1.1f : (wh + 0.75f) / h * z; b.Push(x, fy, fz); Part(HousePart.Dormers); int c = s.Stone;
                if (lod == 2) { b.Box(Mat.Plaster, c, 0, 0, -back / 2, w, wh, back); b.Pop(); b.Pop(); continue; }
                b.Box(Mat.Metal, Lead, 0, -0.05f, -back / 2 - 0.03f, w - 0.05f, wh + 0.05f, back); foreach (float q in new[] { -1f, 1f }) { b.Box(Mat.Plaster, c, q * (w / 2 - 0.1f), 0, 0.03f, 0.2f, wh, 0.14f); if (lod == 0) b.Box(Mat.Plaster, c, q * (w / 2 + 0.06f), 0, 0.02f, 0.14f, 0.42f, 0.1f); } b.Box(Mat.Plaster, c, 0, -0.1f, 0.05f, w + 0.16f, 0.12f, 0.22f); b.Box(Mat.Plaster, c, 0, wh, 0.05f, w + 0.18f, 0.16f, 0.24f); b.Box(Mat.Plaster, c, 0, wh + 0.16f, 0.07f, w + 0.32f, 0.06f, 0.32f); Sash(0, 0.04f, w - 0.4f, wh - 0.05f, 0, false);
                Part(HousePart.Dormers); float t = wh + 0.22f, ph = 0.5f, e = w / 2 + 0.16f; var k = MeshBuilder.Hex(c); b.Tri(V(-e, t, 0.1f), V(e, t, 0.1f), V(0, t + ph, 0.1f), V(0, 0, 1), V(0, 0, 1), V(0, 0, 1), Mat.Plaster, k); foreach (float q in new[] { -1f, 1f }) { Slope(V(q * (e + 0.05f), t, 0.24f), V(q * (e + 0.05f), t, -back), V(0, t + ph + 0.03f, -back), V(0, t + ph + 0.03f, 0.24f), HousePart.Dormers); b.Box(Mat.Plaster, c, q * e / 2, t + ph / 2 - 0.04f, 0.2f, Mathf.Sqrt(e * e + ph * ph) + 0.04f, 0.08f, 0.12f, 0, -q * Mathf.Atan2(ph, e) * Mathf.Rad2Deg); } Ridge(V(0, t + ph + 0.05f, 0.26f), V(0, t + ph + 0.05f, -back)); b.Pop(); b.Pop();
            }
        }
        static void Chimneys()
        {
            float top = wallTop + 0.27f + (s.Roof == RoofKind.Gable ? 3.6f : s.Roof == RoofKind.Hip ? 2.7f : 3.7f); foreach (float q in new[] { -1f, 1f })
            {
                float x = q * (W / 2 - (s.Roof == RoofKind.Gable ? 0.62f : 1.7f)), z = q * 0.9f - 0.4f, y = wallTop + (s.Roof == RoofKind.Hip ? 0.8f : 1.2f), h = top + 1.25f - y; Part(HousePart.Chimneys); int c = 0x86574a; b.Box(Mat.Brick, c, x, y, z, 0.85f, h, 1.5f); if (lod == 2) continue; b.Box(Mat.Brick, c, x, y + h - 0.42f, z, 0.95f, 0.1f, 1.6f); b.Box(Mat.Brick, c, x, y + h - 0.32f, z, 1.05f, 0.12f, 1.7f); b.Box(Mat.Plaster, s.Stone, x, y + h - 0.2f, z, 1.18f, 0.12f, 1.84f); b.Box(Mat.Plaster, 0x8b8579, x, y + h - 0.08f, z, 0.9f, 0.1f, 1.5f);
                for (int i = 0; i < 4; i++) { float pz = z - 0.54f + i * 0.36f, ph = 0.5f + 0.14f * (float)rnd.NextDouble(); b.Cyl(Mat.Plain, i == 2 ? 0xa08a6c : 0x9a5a43, x, y + h, pz, 0.135f, 0.105f, ph, lod == 0 ? 10 : 6); if (lod == 0) { b.Cyl(Mat.Plain, i == 2 ? 0xa08a6c : 0x9a5a43, x, y + h + ph - 0.09f, pz, 0.14f, 0.14f, 0.07f, 10); b.Cyl(Mat.Plain, 0x111111, x, y + h + ph - 0.03f, pz, 0.085f, 0.085f, 0.035f, 10); } }
            }
        }
        static void Drains()
        {
            Part(HousePart.Drainage); float z = D / 2 + 0.47f, y = wallTop + 0.24f, e = s.Roof == RoofKind.Gable ? W / 2 - 0.2f : W / 2 + 0.44f; foreach (float q in new[] { -1f, 1f }) { b.Bar(Mat.Metal, 0x4d5150, V(-e, y, q * z), V(e, y, q * z), 0.065f); if (lod > 0) continue; float f = D / 2, px = q * (W / 2 - 0.2f); b.Cyl(Mat.Metal, 0x4d5150, px, 0.1f, q * (f + 0.17f), 0.05f, 0.05f, wallTop - 0.75f, 8); b.Bar(Mat.Metal, 0x4d5150, V(px, wallTop - 0.66f, q * (f + 0.17f)), V(px, wallTop + 0.2f, q * (f + 0.5f)), 0.045f); b.Box(Mat.Metal, 0x4d5150, px, wallTop - 0.75f, q * (f + 0.17f), 0.2f, 0.2f, 0.18f); for (int i = 0; i < 4; i++) b.Cyl(Mat.Metal, 0x3f4342, px, 0.6f + i * 2.7f, q * (f + 0.17f), 0.065f, 0.065f, 0.07f, 8); }
        }

        /// <summary>Simple convex-friendly shell for physics and navigation: plinth, body, steps and roof.</summary>
        public static MeshBuilder Collider(HouseStyle style)
        {
            s = style; b = new MeshBuilder(); W = s.Width; D = s.Depth; wallTop = FloorY(s.Floors); b.Box(Mat.Plain, 0xffffff, 0, 0, 0, W + 0.2f, wallTop + 0.27f, D + 0.2f); b.Hip(Mat.Plain, 0xffffff, 0, wallTop + 0.27f, 0, W + 0.8f, D + 0.8f, s.Roof == RoofKind.Hip ? 2.7f : 3.6f, s.Roof == RoofKind.Gable ? W : W - 5, 0.2f); b.Box(Mat.Plain, 0xffffff, BayX(DoorBay), 0, D / 2 + 0.45f, 2, 0.5f, 0.9f); return b;
        }
    }
}
