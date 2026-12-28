using System.Collections.Generic;
using UnityEngine;

namespace EmpireOfIslands
{
    public enum Mat { Plaster, Brick, Tiles, Wood, Stone, Cobble, Grass, Glass, Plain, Metal, Cloth, Leaves, Count }

    /// <summary>Builds detailed meshes from simple parts. One submesh per material; UVs follow real-world size.</summary>
    public sealed class MeshBuilder
    {
        static readonly float[] Scale = { 0.9f, 1.7f, 1.5f, 1.4f, 1.3f, 1f, 0.7f, 1f, 1f, 1f, 1.6f, 1f };
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(), uv2 = new List<Vector2>(); readonly List<Color> col = new List<Color>();
        readonly List<int>[] tri = new List<int>[(int)Mat.Count]; readonly Stack<Vector4> stack = new Stack<Vector4>(); Vector4 at; public float Limb, Pivot, Cloth = 1; public bool Sideways; /// <summary>Units per map tile: 1 in the game world, 5.5 when a model is built in metres.</summary>
        public float Unit = 1; /// <summary>Above 1 the baked shading uses larger faces: smaller models for phones and browsers.</summary>
        public static float Coarse = 1; public Vector3 UvOrigin;
        public int Count { get { return v.Count; } }
        public MeshBuilder() { for (int i = 0; i < tri.Length; i++) tri[i] = new List<int>(); }

        public static Color Hex(int h) { return new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, 1); }

        /// <summary>Moves the local origin. Angles are in degrees around the vertical axis.</summary>
        public MeshBuilder Push(float x, float y, float z, float yaw = 0) { stack.Push(at); var p = Turn(new Vector3(x, y, z)); at = new Vector4(at.x + p.x, at.y + p.y, at.z + p.z, at.w + yaw); return this; }
        public void Pop() { at = stack.Pop(); }
        Vector3 Turn(Vector3 p) { float a = at.w * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector3(p.x * c + p.z * s, p.y, -p.x * s + p.z * c); }

        void Add(Vector3 p, Vector3 normal, Vector3 flat, Mat m, Color c)
        {
            Vector3 w = Turn(p); v.Add(new Vector3(w.x + at.x, w.y + at.y, w.z + at.z)); n.Add(Turn(normal)); float s = Scale[(int)m] / Unit * (Unit > 1 && m == Mat.Brick ? 1.5f : 1); Vector3 g = p - UvOrigin;
            Vector3 t = Mathf.Abs(flat.y) > 0.93f ? new Vector3(1, 0, 0) : Vector3.Cross(Vector3.up, flat).normalized, b = Mathf.Abs(flat.y) > 0.93f ? new Vector3(0, 0, 1) : Vector3.Cross(flat, t);
            float tu = Vector3.Dot(g, t) * s, tv = Vector3.Dot(g, b) * s; uv.Add(Sideways ? new Vector2(tv, tu) : new Vector2(tu, tv)); uv2.Add(new Vector2(Limb, Pivot)); c.a = Cloth; col.Add(c);
        }

        /// <summary>A triangle whose visible side is the one the normal points to.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Mat m, Color k)
        {
            Vector3 f = Vector3.Cross(b - a, c - a); if (f.sqrMagnitude < 1e-12f) return; f = f.normalized; bool flip = Vector3.Dot(f, na + nb + nc) < 0; if (flip) f = -f; int i = v.Count;
            Add(a, na, f, m, k); Add(b, nb, f, m, k); Add(c, nc, f, m, k); var l = tri[(int)m]; l.Add(i); if (flip) { l.Add(i + 2); l.Add(i + 1); } else { l.Add(i + 1); l.Add(i + 2); }
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Mat m, Color k) { Tri(a, b, c, normal, normal, normal, m, k); Tri(a, c, d, normal, normal, normal, m, k); }

        /// <summary>A square bar between two points.</summary>
        public void Bar(Mat m, int hex, Vector3 a, Vector3 c, float r)
        {
            Vector3 d = (c - a).normalized, u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? new Vector3(1, 0, 0) : Vector3.up).normalized * r, w = Vector3.Cross(d, u); Color k = Hex(hex); Vector3[] o = { u + w, w - u, -u - w, u - w };
            for (int i = 0; i < 4; i++) { Vector3 p = o[i], q = o[(i + 1) % 4]; Quad(a + p, a + q, c + q, c + p, (p + q).normalized, m, k); }
        }

        /// <summary>A box standing on y, optionally tilted (degrees, applied X then Z) around its centre.</summary>
        public void Box(Mat m, int hex, float x, float y, float z, float w, float h, float d, float tiltX = 0, float tiltZ = 0, float yaw = 0)
        {
            Color k = Hex(hex); var q = Quaternion.Euler(tiltX, yaw, tiltZ); var c = new Vector3(x, y + h / 2, z); var p = new Vector3[8];
            for (int i = 0; i < 8; i++) p[i] = c + q * new Vector3((i & 1) == 0 ? -w / 2 : w / 2, (i & 2) == 0 ? -h / 2 : h / 2, (i & 4) == 0 ? -d / 2 : d / 2);
            Quad(p[0], p[1], p[3], p[2], q * new Vector3(0, 0, -1), m, k); Quad(p[4], p[5], p[7], p[6], q * new Vector3(0, 0, 1), m, k); Quad(p[0], p[2], p[6], p[4], q * new Vector3(-1, 0, 0), m, k);
            Quad(p[1], p[3], p[7], p[5], q * new Vector3(1, 0, 0), m, k); Quad(p[2], p[3], p[7], p[6], q * new Vector3(0, 1, 0), m, k); Quad(p[0], p[1], p[5], p[4], q * new Vector3(0, -1, 0), m, k);
        }

        /// <summary>Cylinder, cone or tapered post with smooth sides. squash flattens it along Z; tilt leans it.</summary>
        public void Cyl(Mat m, int hex, float x, float y, float z, float r0, float r1, float h, int seg = 12, float squash = 1, float tiltX = 0, float tiltZ = 0, bool caps = true)
        {
            Color k = Hex(hex); var q = Quaternion.Euler(tiltX, 0, tiltZ); var c = new Vector3(x, y + h / 2, z); float slope = (r0 - r1) / Mathf.Max(h, 0.0001f); Vector3 up = q * Vector3.up;
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2 / seg, b = (i + 1) * Mathf.PI * 2 / seg; Vector3 da = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a) * squash), db = new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b) * squash);
                Vector3 na = q * new Vector3(Mathf.Sin(a), slope, Mathf.Cos(a)).normalized, nb = q * new Vector3(Mathf.Sin(b), slope, Mathf.Cos(b)).normalized; Vector3 lo = new Vector3(0, -h / 2, 0), hi = new Vector3(0, h / 2, 0);
                Vector3 p0 = c + q * (da * r0 + lo), p1 = c + q * (db * r0 + lo), p2 = c + q * (db * r1 + hi), p3 = c + q * (da * r1 + hi);
                Tri(p0, p1, p2, na, nb, nb, m, k); if (r1 > 0.0005f) Tri(p0, p2, p3, na, nb, na, m, k); if (caps && r1 > 0.0005f) Tri(c + q * hi, p3, p2, up, up, up, m, k); if (caps && r0 > 0.0005f) Tri(c + q * lo, p0, p1, -up, -up, -up, m, k);
            }
        }

        /// <summary>Ellipsoid; from/to select a part of it (0 = top, 1 = bottom).</summary>
        public void Ball(Mat m, int hex, float x, float y, float z, float rx, float ry, float rz, int seg = 12, float from = 0, float to = 1)
        {
            Color k = Hex(hex); int rows = Mathf.Max(2, Mathf.CeilToInt(seg * 0.6f * (to - from))); var c = new Vector3(x, y, z);
            for (int j = 0; j < rows; j++) for (int i = 0; i < seg; i++)
            {
                Vector3 a = Dir(i, seg, from + (to - from) * j / rows), b = Dir(i + 1, seg, from + (to - from) * j / rows), d = Dir(i + 1, seg, from + (to - from) * (j + 1) / rows), e = Dir(i, seg, from + (to - from) * (j + 1) / rows);
                Tri(c + Mul(a, rx, ry, rz), c + Mul(b, rx, ry, rz), c + Mul(d, rx, ry, rz), a, b, d, m, k); Tri(c + Mul(a, rx, ry, rz), c + Mul(d, rx, ry, rz), c + Mul(e, rx, ry, rz), a, d, e, m, k);
            }
        }
        static Vector3 Dir(int i, int seg, float t) { float a = i * Mathf.PI * 2 / seg, p = t * Mathf.PI; return new Vector3(Mathf.Sin(p) * Mathf.Sin(a), Mathf.Cos(p), Mathf.Sin(p) * Mathf.Cos(a)); }
        static Vector3 Mul(Vector3 a, float x, float y, float z) { return new Vector3(a.x * x, a.y * y, a.z * z); }

        /// <summary>Pitched roof with eaves. The ridge runs along X; gable walls close both ends.</summary>
        public void Roof(int hex, float x, float y, float z, float w, float d, float h, Mat wall, int wallHex, Mat cover = Mat.Tiles, float eave = 0.1f)
        {
            Color k = Hex(wallHex); foreach (float s in new[] { -1f, 1f }) Tri(new Vector3(x + s * w / 2, y, z - d / 2), new Vector3(x + s * w / 2, y, z + d / 2), new Vector3(x + s * w / 2, y + h, z), new Vector3(s, 0, 0), new Vector3(s, 0, 0), new Vector3(s, 0, 0), wall, k);
            float half = d / 2 + eave, drop = h * eave / (d / 2), len = Mathf.Sqrt(half * half + (h + drop) * (h + drop)), ang = Mathf.Atan2(h + drop, half) * Mathf.Rad2Deg;
            foreach (float s in new[] { -1f, 1f }) { Box(cover, hex, x, y + (h - drop) / 2 - 0.005f, z + s * half / 2, w + eave * 2, 0.06f, len + 0.03f, s * ang, 0); foreach (float e in new[] { -1f, 1f }) Box(Mat.Wood, 0xe9dfca, x + e * (w / 2 + eave), y + (h - drop) / 2 - 0.025f, z + s * half / 2, 0.035f, 0.09f, len + 0.02f, s * ang, 0); }
            Box(cover, hex, x, y + h + 0.01f, z, w + eave * 2, 0.06f, 0.1f);
        }

        /// <summary>Four-sided roof. top is the size of the flat part, 0 gives a pyramid.</summary>
        public void Hip(Mat m, int hex, float x, float y, float z, float w, float d, float h, float topW, float topD)
        {
            Color k = Hex(hex); Vector3[] a = Ring(x, y, z, w, d), b = Ring(x, y + h, z, topW, topD);
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; Vector3 o = (a[i] + a[j]) * 0.5f - new Vector3(x, y, z); o.y = (Mathf.Abs(i % 2 == 0 ? d - topD : w - topW)) * 0.5f * o.magnitude / Mathf.Max(h, 0.01f); o = o.normalized; Tri(a[i], a[j], b[j], o, o, o, m, k); Tri(a[i], b[j], b[i], o, o, o, m, k); }
            if (topW > 0.01f && topD > 0.01f) Quad(b[0], b[1], b[2], b[3], Vector3.up, m, k);
        }
        static Vector3[] Ring(float x, float y, float z, float w, float d) { return new[] { new Vector3(x - w / 2, y, z - d / 2), new Vector3(x + w / 2, y, z - d / 2), new Vector3(x + w / 2, y, z + d / 2), new Vector3(x - w / 2, y, z + d / 2) }; }

        /// <summary>A textured card from the leaf atlas (0 leaves, 1 grass, 2 wheat, 3 cane). Lit as if part of a round crown.</summary>
        public void Card(int atlas, int hex, Vector3 c, Vector3 right, Vector3 up, Vector3 normal, float shade)
        {
            Color k = Hex(hex); k.r *= shade; k.g *= shade; k.b *= shade; float u0 = atlas % 2 * 0.5f + 0.004f, v0 = atlas / 2 * 0.5f + 0.004f, e = 0.492f; Vector3[] p = { c - right - up, c + right - up, c + right + up, c - right + up }; Vector2[] t = { new Vector2(u0, v0), new Vector2(u0 + e, v0), new Vector2(u0 + e, v0 + e), new Vector2(u0, v0 + e) };
            int i = v.Count; var l = tri[(int)Mat.Leaves]; foreach (int j in new[] { 0, 1, 2, 0, 2, 3 }) { Vector3 w = Turn(p[j]); v.Add(new Vector3(w.x + at.x, w.y + at.y, w.z + at.z)); n.Add(Turn(normal)); uv.Add(t[j]); uv2.Add(new Vector2(0, 0)); k.a = Cloth; col.Add(k); l.Add(i++); }
        }

        // ------------------------------------------------------------------ baked weathering and contact shadows
        /// <summary>Splits large faces, then darkens creases, eaves and ground contacts and adds dirt, so models sit in the light naturally.</summary>
        public MeshBuilder Weather(float cell = 0.05f, float maxEdge = 0.34f)
        {
            maxEdge *= Coarse;
            for (int m = 0; m < tri.Length; m++) if (m != (int)Mat.Leaves && m != (int)Mat.Glass) { var old = tri[m]; var next = new List<int>(old.Count * 2); for (int i = 0; i < old.Count; i += 3) Split(old[i], old[i + 1], old[i + 2], maxEdge * maxEdge, next); tri[m] = next; }
            Vector3 lo = new Vector3(99, 99, 99), hi = new Vector3(-99, -99, -99); for (int i = 0; i < v.Count; i++) { lo = new Vector3(Mathf.Min(lo.x, v[i].x), Mathf.Min(lo.y, v[i].y), Mathf.Min(lo.z, v[i].z)); hi = new Vector3(Mathf.Max(hi.x, v[i].x), Mathf.Max(hi.y, v[i].y), Mathf.Max(hi.z, v[i].z)); }
            lo.y = Mathf.Max(lo.y, -0.3f * Unit); int nx = (int)((hi.x - lo.x) / cell) + 2, ny = (int)((hi.y - lo.y) / cell) + 2, nz = (int)((hi.z - lo.z) / cell) + 2; var solid = new bool[nx * ny * nz];
            for (int m = 0; m < tri.Length; m++) if (m != (int)Mat.Leaves) for (int i = 0; i < tri[m].Count; i += 3) { Vector3 a = v[tri[m][i]], b = v[tri[m][i + 1]] - a, c = v[tri[m][i + 2]] - a; int s = 1 + (int)(Mathf.Sqrt(Mathf.Max(b.sqrMagnitude, c.sqrMagnitude)) / (cell * 0.6f)); for (int p = 0; p <= s; p++) for (int q = 0; q <= s - p; q++) { Vector3 w = a + b * ((float)p / s) + c * ((float)q / s) - lo; int X = (int)(w.x / cell), Y = (int)(w.y / cell), Z = (int)(w.z / cell); if (w.y >= 0 && X < nx && Y < ny && Z < nz) solid[(Y * nz + Z) * nx + X] = true; } }
            var dirs = new Vector3[40]; for (int i = 0; i < 40; i++) { float y = 1 - (i + 0.5f) / 20f, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996f; dirs[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            var done = new bool[v.Count]; for (int m = 0; m < tri.Length; m++) if (m != (int)Mat.Leaves) foreach (int i in tri[m])
            {
                if (done[i]) continue; done[i] = true; Vector3 o = v[i] + n[i] * (cell * 1.9f) - lo; float open = 0, total = 0;
                for (int d = 0; d < 40; d++) { float w = Vector3.Dot(dirs[d], n[i]); if (w <= 0.05f) continue; total += w; float free = 1; for (int s = 1; s <= 16; s++) { Vector3 q = o + dirs[d] * (s * cell * 1.15f); int X = (int)(q.x / cell), Y = (int)(q.y / cell), Z = (int)(q.z / cell); if (q.x < 0 || q.y < 0 || q.z < 0 || X >= nx || Y >= ny || Z >= nz) break; if (solid[(Y * nz + Z) * nx + X]) { free = (s - 1) / 16f; break; } } open += w * free; }
                float ao = 0.3f + 0.7f * Mathf.Pow(open / Mathf.Max(total, 0.01f), 0.85f); Color k = col[i]; float a0 = k.a; if (m != (int)Mat.Grass && m != (int)Mat.Cobble) { float low = Mathf.Max(0, 1 - Mathf.Abs(v[i].y / Unit - 0.05f) / 0.45f) * (Mathf.Abs(n[i].y) < 0.5f ? 0.26f : 0); k.r *= 1 - low * 0.85f; k.g *= 1 - low * 0.9f; k.b *= 1 - low * 1.1f; }
                k.r *= ao; k.g *= ao; k.b *= Mathf.Pow(ao, 0.94f); k.a = a0; col[i] = k;
            }
            return this;
        }
        void Split(int a, int b, int c, float max, List<int> o)
        {
            float ab = (v[a] - v[b]).sqrMagnitude, bc = (v[b] - v[c]).sqrMagnitude, ca = (v[c] - v[a]).sqrMagnitude; if (Mathf.Max(ab, Mathf.Max(bc, ca)) <= max) { o.Add(a); o.Add(b); o.Add(c); return; }
            if (ab >= bc && ab >= ca) { int m = Mid(a, b); Split(a, m, c, max, o); Split(m, b, c, max, o); } else if (bc >= ca) { int m = Mid(b, c); Split(a, b, m, max, o); Split(a, m, c, max, o); } else { int m = Mid(c, a); Split(a, b, m, max, o); Split(m, b, c, max, o); }
        }
        int Mid(int a, int b) { v.Add((v[a] + v[b]) * 0.5f); n.Add((n[a] + n[b]).normalized); uv.Add(new Vector2((uv[a].x + uv[b].x) * 0.5f, (uv[a].y + uv[b].y) * 0.5f)); uv2.Add(uv2[a]); col.Add(col[a]); return v.Count - 1; }

        public Mesh ToMesh(string name, out Mat[] used)
        {
            var mesh = new Mesh { name = name, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetUVs(1, uv2);
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear; if (linear) for (int i = 0; i < col.Count; i++) { float a = col[i].a; Color c = col[i].linear; c.a = a; col[i] = c; } mesh.SetColors(col);
            var u = new List<Mat>(); for (int i = 0; i < tri.Length; i++) if (tri[i].Count > 0) u.Add((Mat)i); mesh.subMeshCount = u.Count; for (int i = 0; i < u.Count; i++) mesh.SetTriangles(tri[(int)u[i]], i); mesh.RecalculateTangents(); mesh.RecalculateBounds(); used = u.ToArray(); return mesh;
        }
    }
}
