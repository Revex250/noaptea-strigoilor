using System;
using System.Collections.Generic;

namespace EmpireOfIslands.Core
{
    /// <summary>Placement rules, construction, demolition, roads, bridges and road connections.</summary>
    public sealed class BuildingManager
    {
        public const int RoadCost = 4, BridgeCost = 40, MoveCost = 60;
        readonly GameState g; readonly ResourceManager res; World W { get { return g.World; } }
        public event Action<Building> Built, Removed; public event Action RoadsChanged;
        public BuildingManager(GameState s, ResourceManager r) { g = s; res = r; }

        public bool Unlocked(BuildingDef d) { return g.PeakPop[(int)d.UnlockClass] >= d.UnlockCount && (d.Research == "" || g.Has(d.Research)); }
        public bool HasHarbour(int island) { return Harbour(island) != null; }
        public Building Harbour(int island) { foreach (var b in g.Buildings) if (b.Island == island && b.Is("harbour")) return b; return null; }

        static IEnumerable<int> Footprint(BuildingDef d, int x, int z, int rot)
        { int w = (rot & 1) == 0 ? d.W : d.D, h = (rot & 1) == 0 ? d.D : d.W; for (int q = 0; q < h; q++) for (int p = 0; p < w; p++) yield return World.Inside(x + p, z + q) ? World.Index(x + p, z + q) : -1; }

        /// <summary>Returns null when the site is valid, otherwise a message for the player.</summary>
        public string Check(BuildingDef d, int x, int z, int rot, int owner, bool settle = false)
        {
            int water = 0, land = 0, island = -1; bool mountain = false;
            foreach (int i in Footprint(d, x, z, rot))
            {
                if (i < 0) return "Outside the map"; if (W.Occupant[i] != 0) return "Something already stands here"; if (W.Road[i]) return "There is a road here";
                var t = W.Tiles[i];
                if (t == Terrain.Mountain) return "Too steep"; if (t == Terrain.River) return "The river is in the way";
                if (t == Terrain.Water) water++; else { land++; if (island >= 0 && W.IslandOf[i] != island) return "Two islands"; island = W.IslandOf[i]; if (t == Terrain.Beach && d.Site != Site.Coast) return "The beach is too soft"; }
            }
            if (d.Site == Site.Coast) { if (water < Math.Max(2, d.W * d.D / 4) || land < d.W) return "Must stand on the shore, partly in the water"; }
            else if (water > 0) return "Cannot build on water";
            if (island < 0) return "Needs land"; var isl = g.Islands[island];
            if (d.Is("harbour")) { if (HasHarbour(island)) return "This island already has a harbour"; if (!settle && isl.Owner != owner) return "Send a ship to found a settlement"; }
            else if (isl.Owner != owner) return isl.Owner < 0 ? "Found a settlement here first" : "This island belongs to someone else";
            if ((isl.Fertility & d.Needs) != d.Needs) return isl.Name + " has no " + d.Needs.ToString().ToLower();
            if (d.Site == Site.Mountain) { for (int q = -2; q < d.D + 2 && !mountain; q++) for (int p = -2; p < d.W + 2; p++) if (W.At(x + p, z + q) == Terrain.Mountain) { mountain = true; break; } if (!mountain) return "Must be next to a mountain"; }
            return null;
        }

        public string CheckAll(BuildingDef d, int x, int z, int rot)
        {
            if (!Unlocked(d)) return "Not unlocked yet"; string e = Check(d, x, z, rot, GameState.Player); if (e != null) return e;
            return res.CanPay(IslandAt(d, x, z, rot), d.Money, d.Cost) ? null : "Not enough resources on this island";
        }

        public Island IslandAt(BuildingDef d, int x, int z, int rot) { foreach (int i in Footprint(d, x, z, rot)) if (i >= 0 && W.IslandOf[i] >= 0) return g.Islands[W.IslandOf[i]]; return g.Islands[0]; }

        public Building Build(BuildingDef d, int x, int z, int rot, out string error, bool autoRoad = true)
        {
            error = CheckAll(d, x, z, rot); if (error != null) return null; res.Pay(IslandAt(d, x, z, rot), d.Money, d.Cost);
            var b = Place(d, x, z, rot, GameState.Player); if (autoRoad && d.NeedsRoad && !b.Connected) AutoRoad(b); return b;
        }

        public Building Place(BuildingDef d, int x, int z, int rot, int owner)
        {
            var b = new Building { Id = g.NewId(), DefId = d.Id, Def = d, X = x, Z = z, Rot = rot, Owner = owner, Island = IslandAt(d, x, z, rot).Id, InStock = new int[d.In.Length], Residents = d.Id == "residence" ? 2 : 0 };
            Register(b); if (d.Id == "harbour") g.Islands[b.Island].Owner = owner;
            if (d.Site == Site.Forest) b.ForestShare = Forest(x, z, d); res.RefreshCapacity(); Connect(); if (Built != null) Built(b); return b;
        }

        public void Register(Building b)
        {
            g.Buildings.Add(b); g.BuildingIndex[b.Id] = b; foreach (int i in Footprint(b.Def, b.X, b.Z, b.Rot)) { W.Occupant[i] = b.Id; W.Tree[i] = false; }
        }

        float Forest(int x, int z, BuildingDef d) { int n = 0; for (int q = -5; q < d.D + 5; q++) for (int p = -5; p < d.W + 5; p++) if (World.Inside(x + p, z + q) && W.Tree[World.Index(x + p, z + q)]) n++; return Math.Max(0.1f, Math.Min(1, n / 14f)); }

        public bool Demolish(Building b, bool refund = true)
        {
            if (b.Is("harbour") && b.Owner == GameState.Player) { g.Notify("The harbour cannot be demolished", 1); return false; }
            foreach (int i in Footprint(b.Def, b.X, b.Z, b.Rot)) W.Occupant[i] = 0; g.Buildings.Remove(b); g.BuildingIndex.Remove(b.Id);
            if (refund) { g.Money += b.Def.Money / 2; foreach (var c in b.Def.Cost) res.Add(g.Islands[b.Island], c.Key, c.Value / 2); }
            res.RefreshCapacity(); Connect(); if (Removed != null) Removed(b); return true;
        }

        public string Move(Building b, int x, int z, int rot)
        {
            foreach (int i in Footprint(b.Def, b.X, b.Z, b.Rot)) W.Occupant[i] = 0;
            string e = b.Is("harbour") ? "The harbour cannot be moved" : g.Money < MoveCost ? "Moving costs " + MoveCost : Check(b.Def, x, z, rot, b.Owner);
            if (e == null && IslandAt(b.Def, x, z, rot).Id != b.Island) e = "Stay on the same island";
            if (e == null) { b.X = x; b.Z = z; b.Rot = rot; g.Money -= MoveCost; if (b.Def.Site == Site.Forest) b.ForestShare = Forest(x, z, b.Def); b.Cart = new Cart(); }
            foreach (int i in Footprint(b.Def, b.X, b.Z, b.Rot)) { W.Occupant[i] = b.Id; W.Tree[i] = false; }
            if (e == null) { Connect(); if (!b.Connected && b.Def.NeedsRoad) AutoRoad(b); if (Removed != null) Removed(b); if (Built != null) Built(b); } return e;
        }

        // ------------------------------------------------------------------ roads
        public bool CanRoad(int x, int z, int owner = GameState.Player)
        { if (!World.Inside(x, z)) return false; int i = World.Index(x, z); var t = W.Tiles[i]; if (t == Terrain.Water || t == Terrain.Mountain || W.Occupant[i] != 0 || W.Road[i]) return false; return W.IslandOf[i] >= 0 && g.Islands[W.IslandOf[i]].Owner == owner; }

        public int CostOf(int x, int z) { return W.At(x, z) == Terrain.River ? BridgeCost : RoadCost; }

        public int BuildRoad(IList<int> tiles)
        {
            int n = 0; foreach (int i in tiles) { int x = i % World.Size, z = i / World.Size; if (!CanRoad(x, z) || g.Money < CostOf(x, z)) continue; g.Money -= CostOf(x, z); W.Road[i] = true; W.Tree[i] = false; n++; }
            if (n > 0) { Connect(); if (RoadsChanged != null) RoadsChanged(); } return n;
        }
        public void PlaceRoadFree(int i) { W.Road[i] = true; W.Tree[i] = false; }
        public void RoadsDirty() { Connect(); if (RoadsChanged != null) RoadsChanged(); }
        public bool RemoveRoad(int x, int z)
        { if (!World.Inside(x, z)) return false; int i = World.Index(x, z); if (!W.Road[i] || g.Islands[W.IslandOf[i]].Owner != GameState.Player) return false; W.Road[i] = false; Connect(); if (RoadsChanged != null) RoadsChanged(); return true; }

        public IEnumerable<int> Rim(Building b)
        {
            for (int p = 0; p < b.W; p++) { if (World.Inside(b.X + p, b.Z - 1)) yield return World.Index(b.X + p, b.Z - 1); if (World.Inside(b.X + p, b.Z + b.D)) yield return World.Index(b.X + p, b.Z + b.D); }
            for (int q = 0; q < b.D; q++) { if (World.Inside(b.X - 1, b.Z + q)) yield return World.Index(b.X - 1, b.Z + q); if (World.Inside(b.X + b.W, b.Z + q)) yield return World.Index(b.X + b.W, b.Z + q); }
        }
        static readonly int[] Step = { 1, -1, World.Size, -World.Size };

        /// <summary>Flood-fills the road network from every storage building.</summary>
        public void Connect()
        {
            g.RoadVersion++; var seen = new HashSet<int>(); var q = new Queue<int>();
            foreach (var b in g.Buildings) if (b.Def.Storage > 0) foreach (int i in Rim(b)) if (W.Road[i] && seen.Add(i)) q.Enqueue(i);
            while (q.Count > 0) { int i = q.Dequeue(); foreach (int s in Step) { int j = i + s; if (j >= 0 && j < W.Road.Length && W.Road[j] && seen.Add(j)) q.Enqueue(j); } }
            foreach (var b in g.Buildings) { b.Connected = !b.Def.NeedsRoad || b.Def.Storage > 0; if (!b.Connected) foreach (int i in Rim(b)) if (seen.Contains(i)) { b.Connected = true; break; } }
        }

        /// <summary>Shortest path over buildable ground to the existing network; builds and pays for the missing road.</summary>
        public int AutoRoad(Building b)
        {
            foreach (bool bridge in new[] { false, true })
            {
                var prev = new Dictionary<int, int>(); var q = new Queue<int>(); var goal = new HashSet<int>(); var net = Network();
                foreach (var s in g.Buildings) if (s != b && s.Def.Storage > 0 && s.Island == b.Island) foreach (int i in Rim(s)) goal.Add(i);
                foreach (int i in Rim(b)) if (Walkable(i, bridge, b.Owner) && !prev.ContainsKey(i)) { prev[i] = -1; q.Enqueue(i); }
                while (q.Count > 0)
                {
                    int i = q.Dequeue();
                    if (net.Contains(i) || goal.Contains(i)) { var path = new List<int>(); for (int c = i; c >= 0; c = prev[c]) if (!W.Road[c]) path.Add(c); if (b.Owner == GameState.Player) { BuildRoad(path); if (path.Count == 0) Connect(); } else { foreach (int c in path) PlaceRoadFree(c); RoadsDirty(); } return path.Count; }
                    foreach (int s in Step) { int j = i + s; if (j < 0 || j >= W.Road.Length || prev.ContainsKey(j) || !Walkable(j, bridge, b.Owner)) continue; prev[j] = i; q.Enqueue(j); }
                }
            }
            if (b.Owner == GameState.Player) g.Notify("No room for a road to " + b.Def.Name, 1, b.Centre); return -1;
        }
        bool Walkable(int i, bool bridge, int owner) { if (W.Road[i]) return true; int x = i % World.Size, z = i / World.Size; return CanRoad(x, z, owner) && (bridge || W.Tiles[i] != Terrain.River); }
        HashSet<int> Network() { var seen = new HashSet<int>(); var q = new Queue<int>(); foreach (var b in g.Buildings) if (b.Def.Storage > 0) foreach (int i in Rim(b)) if (W.Road[i] && seen.Add(i)) q.Enqueue(i); while (q.Count > 0) { int i = q.Dequeue(); foreach (int s in Step) { int j = i + s; if (j >= 0 && j < W.Road.Length && W.Road[j] && seen.Add(j)) q.Enqueue(j); } } return seen; }

        /// <summary>Road path from a workplace to its nearest storage building. Cached until the roads change.</summary>
        public List<int> StoragePath(Building b, out int store)
        {
            if (b.PathVersion == g.RoadVersion) { store = b.CachedStore; return b.CachedPath; }
            b.PathVersion = g.RoadVersion; b.CachedPath = null; b.CachedStore = -1; var goal = new Dictionary<int, int>();
            foreach (var s in g.Buildings) if (s.Def.Storage > 0 && s.Island == b.Island) foreach (int i in Rim(s)) goal[i] = s.Id;
            var prev = new Dictionary<int, int>(); var q = new Queue<int>(); foreach (int i in Rim(b)) if (W.Road[i] && !prev.ContainsKey(i)) { prev[i] = -1; q.Enqueue(i); }
            while (q.Count > 0)
            {
                int i = q.Dequeue(), id; if (goal.TryGetValue(i, out id)) { var p = new List<int>(); for (int c = i; c >= 0; c = prev[c]) p.Add(c); p.Reverse(); b.CachedPath = p; b.CachedStore = id; break; }
                foreach (int s in Step) { int j = i + s; if (j >= 0 && j < W.Road.Length && W.Road[j] && !prev.ContainsKey(j)) { prev[j] = i; q.Enqueue(j); } }
            }
            store = b.CachedStore; return b.CachedPath;
        }

        public bool UpgradeHouse(Building b, out string error)
        {
            error = null; var c = Database.Class(b.Class);
            if (!b.Is("residence") || b.Class == SocialClass.Magnate) error = "Nothing to upgrade";
            else if (b.Residents < c.PerHouse * 0.95f || b.Happiness < 0.8f) error = "The house must be full and content";
            else if (!res.CanPay(g.Islands[b.Island], c.UpgradeMoney, c.UpgradeCost)) error = "Not enough resources";
            if (error != null) return false; res.Pay(g.Islands[b.Island], c.UpgradeMoney, c.UpgradeCost); b.Residents = c.PerHouse * 0.8f; b.Class++; b.Age = 0; b.Happiness = 0.6f; if (Built != null) Built(b); return true;
        }
    }

    public static class DefExtensions { public static bool Is(this BuildingDef d, string id) { return d.Id == id; } }
}
