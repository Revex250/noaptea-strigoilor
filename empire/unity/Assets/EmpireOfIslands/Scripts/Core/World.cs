using System;
using System.Collections.Generic;

namespace EmpireOfIslands.Core
{
    /// <summary>Tile map of the archipelago, plus the procedural generator.</summary>
    public sealed class World
    {
        public const int Size = 256;
        public readonly Terrain[] Tiles = new Terrain[Size * Size];
        public readonly float[] Height = new float[Size * Size];
        public readonly sbyte[] IslandOf = new sbyte[Size * Size];
        public readonly bool[] Tree = new bool[Size * Size], Road = new bool[Size * Size];
        public readonly int[] Occupant = new int[Size * Size];

        static readonly string[] Names = { "Marrow Bay", "Saltmere", "Calder Reach", "Isle of Finches", "Thornwick", "Amber Shoals", "Port Lanthe", "Greyhollow", "Oriel Sands", "Cinder Head", "Wren's Rest", "Low Tamsin" };

        public static int Index(int x, int z) { return z * Size + x; }
        public static bool Inside(int x, int z) { return x >= 0 && z >= 0 && x < Size && z < Size; }
        public Terrain At(int x, int z) { return Inside(x, z) ? Tiles[z * Size + x] : Terrain.Water; }
        public bool IsWater(int x, int z) { return At(x, z) == Terrain.Water; }

        static float Hash(int x, int z, int s) { unchecked { int h = x * 374761393 + z * 668265263 + s * 144269; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216f; } }
        public static float Noise(float x, float z, int s)
        {
            int a = (int)Math.Floor(x), b = (int)Math.Floor(z); float f = x - a, g = z - b, u = f * f * (3 - 2 * f), v = g * g * (3 - 2 * g);
            return (Hash(a, b, s) * (1 - u) + Hash(a + 1, b, s) * u) * (1 - v) + (Hash(a, b + 1, s) * (1 - u) + Hash(a + 1, b + 1, s) * u) * v;
        }
        static float Fractal(float x, float z, int s) { return Noise(x, z, s) * 0.55f + Noise(x * 2.1f, z * 2.1f, s + 7) * 0.3f + Noise(x * 4.3f, z * 4.3f, s + 13) * 0.15f; }

        public static void Generate(GameState g)
        {
            var w = new World(); g.World = w; g.Islands.Clear(); int s = g.Seed;
            for (int i = 0; i < w.IslandOf.Length; i++) w.IslandOf[i] = -1;
            var rnd = new Random(s); int[] order = { 4, 0, 2, 6, 8, 1, 3, 5, 7 }; int step = 80, first = 48; var names = new List<string>(Names);
            for (int n = 0; n < 9; n++)
            {
                int cell = order[n]; float r = n == 0 ? 33 : n < 5 ? 25 + rnd.Next(4) : 19 + rnd.Next(7);
                int k = rnd.Next(names.Count); string name = names[k]; names.RemoveAt(k);
                g.Islands.Add(new Island { Id = n, CentreX = first + (cell % 3) * step + rnd.Next(-6, 7), CentreZ = first + (cell / 3) * step + rnd.Next(-6, 7), Radius = r, Name = name });
            }
            // Goods are spread so that no single island can make everything.
            g.Islands[0].Fertility = Fertility.Wheat | Fertility.Clay | Fertility.Iron;
            Fertility[] spread = { Fertility.Coal | Fertility.Grapes | Fertility.Clay, Fertility.Sugar | Fertility.Wheat, Fertility.Grapes | Fertility.Iron | Fertility.Wheat, Fertility.Coal | Fertility.Clay | Fertility.Wheat,
                                   Fertility.Coal | Fertility.Grapes, Fertility.Sugar | Fertility.Clay, Fertility.Coal | Fertility.Iron, Fertility.Sugar | Fertility.Grapes };
            for (int n = 1; n < 9; n++) g.Islands[n].Fertility = spread[n - 1];
            foreach (var isl in g.Islands) w.Raise(isl, s + isl.Id * 31, rnd);
            for (int z = 0; z < Size; z++) for (int x = 0; x < Size; x++) if (w.IslandOf[Index(x, z)] < 0) w.Height[Index(x, z)] = -2.2f + Noise(x * 0.06f, z * 0.06f, s) * 0.8f;
        }

        void Raise(Island isl, int s, Random rnd)
        {
            int r = (int)isl.Radius + 6; var land = new List<int>();
            for (int z = isl.CentreZ - r; z <= isl.CentreZ + r; z++) for (int x = isl.CentreX - r; x <= isl.CentreX + r; x++)
            {
                if (x < 3 || z < 3 || x >= Size - 3 || z >= Size - 3) continue;
                float d = (float)Math.Sqrt(Sq(x - isl.CentreX) + Sq(z - isl.CentreZ)) / isl.Radius, v = 1 - d + (Fractal(x * 0.075f, z * 0.075f, s) - 0.5f) * 1.05f;
                if (v > 0.12f) { Tiles[Index(x, z)] = Terrain.Grass; IslandOf[Index(x, z)] = (sbyte)isl.Id; land.Add(Index(x, z)); }
            }
            // One or two mountain massifs, always away from the centre.
            int hills = isl.Radius > 24 ? 2 : 1; double angle = rnd.NextDouble() * 6.28;
            var peaks = new List<Vec2>();
            for (int h = 0; h < hills; h++)
            {
                double a = angle + h * (2.2 + rnd.NextDouble()); float dist = isl.Radius * 0.52f, size = isl.Radius * (0.2f + (float)rnd.NextDouble() * 0.05f);
                var p = new Vec2(isl.CentreX + (float)Math.Cos(a) * dist, isl.CentreZ + (float)Math.Sin(a) * dist); peaks.Add(p);
                foreach (int i in land)
                {
                    float x = i % Size, z = i / Size, d = Vec2.Dist(new Vec2(x, z), p) + (Noise(x * 0.4f, z * 0.4f, s) - 0.5f) * 3.4f;
                    if (d < size) { Tiles[i] = Terrain.Mountain; Height[i] = 0.7f + (size - d) * 1.05f * (0.7f + 0.6f * Noise(x * 0.55f, z * 0.55f, s + 3)); }
                }
            }
            if (isl.Radius > 23) River(isl, peaks[0], s);
            foreach (int i in land)
            {
                int x = i % Size, z = i / Size; if (Tiles[i] == Terrain.Mountain) continue;
                if (Tiles[i] == Terrain.River) { Height[i] = -0.35f; continue; }
                bool shore = false; for (int q = -1; q <= 1; q++) for (int p = -1; p <= 1; p++) if (At(x + p, z + q) == Terrain.Water) shore = true;
                if (shore) { Tiles[i] = Terrain.Beach; Height[i] = 0.22f; }
                else
                {
                    Height[i] = 0.5f; float n = Fractal(x * 0.13f + 40, z * 0.13f, s + 5), c = Vec2.Dist(new Vec2(x, z), new Vec2(isl.CentreX, isl.CentreZ));
                    if (Hash(x, z, s + 9) < (n > 0.55f ? 0.62f : n > 0.45f ? 0.16f : 0.03f) * (c < 7 ? 0.2f : 1)) Tree[i] = true;
                }
            }
        }

        void River(Island isl, Vec2 from, int s)
        {
            double a = Math.Atan2(from.Z - isl.CentreZ, from.X - isl.CentreX) + 1.15; float x = from.X, z = from.Z; var bed = new List<int>();
            for (int i = 0; i < 160; i++)
            {
                a += (Noise(i * 0.12f, 3, s + 21) - 0.5f) * 0.36; x += (float)Math.Cos(a) * 0.6f; z += (float)Math.Sin(a) * 0.6f; int px = (int)x, pz = (int)z;
                if (At(px, pz) == Terrain.Water) { foreach (int b in bed) if (Tiles[b] == Terrain.Grass) Tiles[b] = Terrain.River; return; }
                for (int q = 0; q < 2; q++) for (int p = 0; p < 2; p++) if (At(px + p, pz + q) == Terrain.Grass) bed.Add(Index(px + p, pz + q));
            }
        }

        static float Sq(float v) { return v * v; }

        /// <summary>A coarse A* over open water, used by every ship.</summary>
        public List<Vec2> SeaPath(Vec2 from, Vec2 to)
        {
            const int cell = 2, n = Size / cell; if (sea == null) BuildSea();
            int s = SeaCell(from), e = SeaCell(to); var result = new List<Vec2>(); if (s < 0 || e < 0) return result;
            var cost = new float[n * n]; var prev = new int[n * n]; for (int i = 0; i < cost.Length; i++) { cost[i] = float.MaxValue; prev[i] = -1; }
            var heap = new Heap(); cost[s] = 0; heap.Push(s, 0); int ex = e % n, ez = e / n;
            while (heap.Count > 0)
            {
                int c = heap.Pop(); if (c == e) break; int cx = c % n, cz = c / n;
                for (int q = -1; q <= 1; q++) for (int p = -1; p <= 1; p++)
                {
                    if (p == 0 && q == 0) continue; int x = cx + p, z = cz + q; if (x < 0 || z < 0 || x >= n || z >= n) continue; int i = z * n + x; if (!sea[i]) continue;
                    if (p != 0 && q != 0 && (!sea[cz * n + x] || !sea[z * n + cx])) continue;
                    float k = cost[c] + (p != 0 && q != 0 ? 1.414f : 1f) + near[i]; if (k >= cost[i]) continue; cost[i] = k; prev[i] = c;
                    heap.Push(i, k + (float)Math.Sqrt(Sq(x - ex) + Sq(z - ez)));
                }
            }
            if (prev[e] < 0 && e != s) return result;
            for (int c = e; c >= 0 && c != s; c = prev[c]) result.Add(new Vec2((c % n) * cell + 1, (c / n) * cell + 1));
            result.Reverse(); if (result.Count > 0 && IsWater((int)to.X, (int)to.Z)) result[result.Count - 1] = to;
            // Pull the string: skip waypoints that can be reached in a straight line.
            var smooth = new List<Vec2>(); Vec2 at = from; int k0 = 0;
            while (k0 < result.Count) { int best = k0; for (int j = Math.Min(result.Count - 1, k0 + 24); j > k0; j--) if (Clear(at, result[j])) { best = j; break; } smooth.Add(result[best]); at = result[best]; k0 = best + 1; }
            return smooth;
        }

        bool Clear(Vec2 a, Vec2 b)
        {
            float d = Vec2.Dist(a, b); int steps = (int)(d / 0.8f) + 1;
            for (int i = 1; i <= steps; i++) { float t = i / (float)steps, x = a.X + (b.X - a.X) * t, z = a.Z + (b.Z - a.Z) * t; int c = ((int)z / 2) * (Size / 2) + (int)x / 2; if (c < 0 || c >= sea.Length || !sea[c]) return false; }
            return true;
        }

        bool[] sea; float[] near;
        void BuildSea()
        {
            const int n = Size / 2; var open = new bool[n * n]; near = new float[n * n];
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) open[z * n + x] = IsWater(x * 2, z * 2) && IsWater(x * 2 + 1, z * 2) && IsWater(x * 2, z * 2 + 1) && IsWater(x * 2 + 1, z * 2 + 1);
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) for (int q = -2; q <= 2; q++) for (int p = -2; p <= 2; p++)
            { int a = x + p, b = z + q; if (a >= 0 && b >= 0 && a < n && b < n && !open[b * n + a]) near[z * n + x] = Math.Max(near[z * n + x], Math.Max(Math.Abs(p), Math.Abs(q)) == 1 ? 2.2f : 0.7f); }
            // Only water connected to the open ocean counts, so ships never aim for a lagoon.
            var ocean = new bool[n * n]; var q2 = new Queue<int>(); q2.Enqueue(0); ocean[0] = true;
            while (q2.Count > 0) { int c = q2.Dequeue(), x = c % n, z = c / n; for (int k = 0; k < 4; k++) { int a = x + (k == 0 ? 1 : k == 1 ? -1 : 0), b = z + (k == 2 ? 1 : k == 3 ? -1 : 0); if (a < 0 || b < 0 || a >= n || b >= n || !open[b * n + a] || ocean[b * n + a]) continue; ocean[b * n + a] = true; q2.Enqueue(b * n + a); } }
            sea = ocean;
        }

        /// <summary>True when a ship can float here and reach the open ocean.</summary>
        public bool OpenSea(int x, int z) { if (sea == null) BuildSea(); return Inside(x, z) && sea[z / 2 * (Size / 2) + x / 2]; }

        int SeaCell(Vec2 p)
        {
            const int n = Size / 2; int cx = (int)p.X / 2, cz = (int)p.Z / 2, best = -1; float bd = 1e9f;
            for (int r = 0; r < 40 && best < 0; r++) for (int z = cz - r; z <= cz + r; z++) for (int x = cx - r; x <= cx + r; x++)
            { if (x < 0 || z < 0 || x >= n || z >= n || !sea[z * n + x]) continue; float d = Sq(x - cx) + Sq(z - cz); if (d < bd) { bd = d; best = z * n + x; } }
            return best;
        }

        sealed class Heap
        {
            readonly List<int> id = new List<int>(); readonly List<float> key = new List<float>(); public int Count { get { return id.Count; } }
            public void Push(int i, float k) { id.Add(i); key.Add(k); int c = id.Count - 1; while (c > 0) { int p = (c - 1) / 2; if (key[p] <= key[c]) break; Swap(p, c); c = p; } }
            public int Pop()
            {
                int r = id[0], l = id.Count - 1; id[0] = id[l]; key[0] = key[l]; id.RemoveAt(l); key.RemoveAt(l); int c = 0;
                while (true) { int a = c * 2 + 1, b = a + 1, m = c; if (a < id.Count && key[a] < key[m]) m = a; if (b < id.Count && key[b] < key[m]) m = b; if (m == c) break; Swap(m, c); c = m; }
                return r;
            }
            void Swap(int a, int b) { int i = id[a]; id[a] = id[b]; id[b] = i; float k = key[a]; key[a] = key[b]; key[b] = k; }
        }
    }
}
