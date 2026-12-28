using System;
using System.Collections.Generic;

namespace EmpireOfIslands.Core
{
    /// <summary>Ships: construction, refits, sailing, docking, discovery, settling and naval combat.</summary>
    public sealed class ShipManager
    {
        public const float GunRange = 11, DockRange = 9; readonly GameState g; readonly BuildingManager build; readonly ResourceManager res;
        public event Action<Vec2, Vec2> Fired; public event Action<Ship> Sunk;
        static readonly string[] Names = { "Heron", "Lady Orla", "Brave Tern", "Morning Tide", "Copper Star", "Wayfarer", "Silver Eel", "Northern Rose", "Patience", "Kestrel", "Old Barnaby", "Saint Ilva", "Quickwater", "Harvest Moon", "Windrose", "Petrel" };
        public ShipManager(GameState s, BuildingManager b, ResourceManager r) { g = s; build = b; res = r; }

        public Ship Spawn(string def, int owner, Vec2 at)
        {
            var d = Database.Ship(def); var s = new Ship { Id = g.NewId(), DefId = def, Def = d, Owner = owner, Pos = at, Hull = d.Hull, Name = Names[g.Range(0, Names.Length)], SlotRes = new Res[d.Slots], SlotAmount = new int[d.Slots], Paint = owner == GameState.Player ? 0 : owner == GameState.Pirate ? 5 : 1 + Math.Max(0, owner) % 4 };
            g.Ships.Add(s); return s;
        }

        /// <summary>A water position beside a harbour, shipyard or battery.</summary>
        public Vec2 Berth(Building b)
        {
            Vec2 c = b.Centre; Vec2 best = c; float bd = 1e9f; for (int z = -9; z <= 9; z++) for (int x = -9; x <= 9; x++) { int px = (int)c.X + x, pz = (int)c.Z + z; bool open = true; for (int q = -1; q <= 1 && open; q++) for (int p = -1; p <= 1; p++) if (!g.World.IsWater(px + p, pz + q) || !World.Inside(px + p, pz + q) || g.World.Occupant[World.Index(px + p, pz + q)] != 0) { open = false; break; } if (!open || !g.World.OpenSea(px, pz)) continue; float d = x * x + z * z; if (d < bd) { bd = d; best = new Vec2(px + 0.5f, pz + 0.5f); } } return best;
        }

        // ---- shipyard
        public string CanBuild(Building yard, ShipDef d)
        { if (yard.BuildShip != "") return "The yard is busy"; if (d.Research != "" && !g.Has(d.Research)) return "Needs research: " + Database.Research.Find(r => r.Id == d.Research).Name; if (!yard.Connected) return "The shipyard needs a road"; return res.CanPay(g.Islands[yard.Island], d.Money, d.Cost) ? null : "Not enough resources"; }
        public bool Order(Building yard, ShipDef d) { if (CanBuild(yard, d) != null) return false; res.Pay(g.Islands[yard.Island], d.Money, d.Cost); yard.BuildShip = d.Id; yard.BuildLeft = d.BuildTime; return true; }

        public const int RefitMoney = 400;
        /// <summary>Permanent upgrades: 0 = sails, 1 = armour, 2 = guns. Three levels each.</summary>
        public string Refit(Ship s, int kind)
        {
            if (!s.Docked || s.DockIsland < 0 || g.Islands[s.DockIsland].Owner != GameState.Player) return "Dock at one of your harbours first"; int lv = kind == 0 ? s.Sails : kind == 1 ? s.Armour : s.GunDeck; if (lv >= 3) return "Already at the highest level";
            var cost = kind == 0 ? Database.Cost(Res.Fabric, 6 * (lv + 1)) : kind == 1 ? Database.Cost(Res.Iron, 5 * (lv + 1)) : Database.Cost(Res.Cannons, 2 * (lv + 1)); int money = RefitMoney * (lv + 1); var isl = g.Islands[s.DockIsland];
            if (!res.CanPay(isl, money, cost)) return "Not enough resources on " + isl.Name; res.Pay(isl, money, cost); if (kind == 0) s.Sails++; else if (kind == 1) { s.Armour++; s.Hull += s.Def.Hull * 0.2f; } else s.GunDeck++; return null;
        }

        // ---- orders
        public void MoveTo(Ship s, Vec2 to) { s.Path = g.World.SeaPath(s.Pos, to); s.Docked = false; s.DockIsland = -1; s.TargetIsland = -1; s.Target = -1; }
        public void DockAt(Ship s, int island) { var h = build.Harbour(island); if (h == null) { var i = g.Islands[island]; MoveTo(s, new Vec2(i.CentreX, i.CentreZ)); return; } var berth = Berth(h); MoveTo(s, berth); if (s.Path.Count == 0 && Vec2.Dist(s.Pos, berth) < DockRange) { s.Docked = true; s.DockIsland = island; s.Wait = 3; } else s.TargetIsland = island; }
        public void Attack(Ship s, Ship t) { s.Docked = false; s.TargetIsland = -1; s.Target = t.Id; s.Path.Clear(); }
        public bool Hostile(int a, int b)
        {
            if (a == b) return false; if (a == GameState.Pirate || b == GameState.Pirate) return a >= 0 && b >= 0; int r = a == GameState.Player ? b : b == GameState.Player ? a : -5; var v = g.Rivals.Find(x => x.Id == r); return v != null && v.War;
        }

        // ---- cargo
        public int LoadCargo(Ship s, Res r, int amount)
        {
            if (!s.Docked || s.DockIsland < 0) return 0; var isl = g.Islands[s.DockIsland]; if (isl.Owner != GameState.Player) return 0; int moved = 0; amount = Math.Min(amount, (int)isl.Stock[(int)r]);
            for (int pass = 0; pass < 2; pass++) for (int k = 0; k < s.SlotAmount.Length && amount > 0; k++) { bool same = s.SlotAmount[k] > 0 && s.SlotRes[k] == r; if (pass == 0 ? !same : s.SlotAmount[k] > 0) continue; int n = Math.Min(amount, s.Def.SlotSize - s.SlotAmount[k]); if (n <= 0) continue; s.SlotRes[k] = r; s.SlotAmount[k] += n; isl.Stock[(int)r] -= n; amount -= n; moved += n; } return moved;
        }
        public int Unload(Ship s, Res r, int amount)
        { if (!s.Docked || s.DockIsland < 0) return 0; var isl = g.Islands[s.DockIsland]; if (isl.Owner != GameState.Player) return 0; int moved = 0; for (int k = 0; k < s.SlotAmount.Length && amount > 0; k++) if (s.SlotAmount[k] > 0 && s.SlotRes[k] == r) { int n = (int)res.Add(isl, r, Math.Min(amount, s.SlotAmount[k])); s.SlotAmount[k] -= n; amount -= n; moved += n; if (n == 0) break; } return moved; }
        public int Cargo(Ship s, Res r) { int n = 0; for (int k = 0; k < s.SlotAmount.Length; k++) if (s.SlotRes[k] == r) n += s.SlotAmount[k]; return n; }
        public int RemoveCargo(Ship s, Res r, int amount) { int moved = 0; for (int k = 0; k < s.SlotAmount.Length && amount > 0; k++) if (s.SlotAmount[k] > 0 && s.SlotRes[k] == r) { int n = Math.Min(amount, s.SlotAmount[k]); s.SlotAmount[k] -= n; amount -= n; moved += n; } return moved; }

        // ---- settling
        public const int SettleTimber = 20, SettleTools = 0;
        public string CanSettle(Ship s, out int island)
        {
            island = -1; float bd = 1e9f; foreach (var i in g.Islands) { float d = Vec2.Dist(s.Pos, new Vec2(i.CentreX, i.CentreZ)) - i.Radius; if (d < bd) { bd = d; island = i.Id; } }
            if (bd > 14) { island = -1; return "Sail closer to an island"; } if (g.Islands[island].Owner >= 0) return g.Islands[island].Name + " is already settled"; if (Cargo(s, Res.Timber) < SettleTimber) return "Load " + SettleTimber + " timber first"; if (g.Money < 1500) return "Founding costs 1500"; return null;
        }
        public Building Settle(Ship s)
        {
            int id; if (CanSettle(s, out id) != null) return null; int rot; var site = BestCoast(id, s.Pos, out rot); if (site.X < 0) { g.Notify("No suitable shore for a harbour here", 1); return null; }
            RemoveCargo(s, Res.Timber, SettleTimber); g.Money -= 1500; g.Islands[id].Owner = GameState.Player; var b = build.Place(Database.ById["harbour"], (int)site.X, (int)site.Z, rot, GameState.Player); g.Islands[id].Stock[(int)Res.Timber] += 10; g.Notify("You founded a settlement on " + g.Islands[id].Name, 0, b.Centre); return b;
        }
        public Vec2 BestCoast(int island, Vec2 near, out int rot)
        {
            var d = Database.ById["harbour"]; var i = g.Islands[island]; Vec2 best = new Vec2(-1, -1); float bd = 1e9f; rot = 0; int r = (int)i.Radius + 6;
            for (int z = i.CentreZ - r; z < i.CentreZ + r; z++) for (int x = i.CentreX - r; x < i.CentreX + r; x++) { if (build.Check(d, x, z, 0, GameState.Player, true) != null || !Seaward(x, z, d)) continue; float k = Vec2.Dist(near, new Vec2(x + 2, z + 2)); if (k < bd) { bd = k; best = new Vec2(x, z); } } return best;
        }

        /// <summary>A harbour is only useful when the open sea is right beside it.</summary>
        bool Seaward(int x, int z, BuildingDef d) { for (int q = -3; q < d.D + 3; q++) for (int p = -3; p < d.W + 3; p++) if (g.World.OpenSea(x + p, z + q)) return true; return false; }

        public void Tick(float dt)
        {
            float wind = g.Weather == Weather.Storm ? 0.7f : 1; if (g.Has("hulls")) wind *= 1.15f;
            foreach (var y in g.Buildings) if (y.BuildShip != "") { y.BuildLeft -= dt * Math.Max(0.15f, g.Islands[y.Island].Labour[(int)y.Def.Labour]); if (y.BuildLeft <= 0) { var s = Spawn(y.BuildShip, y.Owner, Berth(y)); y.BuildShip = ""; if (y.Owner == GameState.Player) g.Notify("The " + s.Name + " has been launched", 0, s.Pos); } }
            for (int k = g.Ships.Count - 1; k >= 0; k--)
            {
                var s = g.Ships[k]; s.Life += dt; s.Reload -= dt; Combat(s, dt); if (s.Path.Count > 0 && s.Hull > 0)
                {
                    float step = s.Speed * (s.Owner == GameState.Player ? wind : wind * 0.9f) * dt; while (step > 0 && s.Path.Count > 0) { float d = Vec2.Dist(s.Pos, s.Path[0]); if (d > 0.01f) s.Heading = Turn(s.Heading, (float)Math.Atan2(s.Path[0].X - s.Pos.X, s.Path[0].Z - s.Pos.Z), dt * 2.4f); if (d <= step) { s.Pos = s.Path[0]; s.Path.RemoveAt(0); step -= d; } else { s.Pos.X += (s.Path[0].X - s.Pos.X) / d * step; s.Pos.Z += (s.Path[0].Z - s.Pos.Z) / d * step; step = 0; } }
                    if (s.Path.Count == 0 && s.TargetIsland >= 0) { s.Docked = true; s.DockIsland = s.TargetIsland; s.TargetIsland = -1; s.Wait = 3; }
                }
                if (s.Docked && s.Hull < s.MaxHull) s.Hull = Math.Min(s.MaxHull, s.Hull + dt * 2.5f); if (g.Weather == Weather.Storm && !s.Docked && s.Path.Count > 0) s.Hull -= dt * 0.35f;
                if (s.Hull <= 0) { g.Ships.RemoveAt(k); if (Sunk != null) Sunk(s); if (s.Owner == GameState.Player) g.Notify("We lost the " + s.Name, 2, s.Pos); else if (!s.Visitor) { g.ShipsSunk++; if (s.Owner == GameState.Pirate) { g.Money += 300; g.Notify("Pirate sunk! Bounty: 300", 0, s.Pos); } } continue; }
                if (s.Owner == GameState.Player) foreach (var i in g.Islands) if (!i.Discovered && Vec2.Dist(s.Pos, new Vec2(i.CentreX, i.CentreZ)) < i.Radius + 22) { i.Discovered = true; g.Notify("Discovered: " + i.Name, 0, new Vec2(i.CentreX, i.CentreZ)); }
            }
            // Coastal batteries.
            foreach (var b in g.Buildings) { if (b.Def.Defence <= 0) continue; b.Reload -= dt; if (b.Reload > 0) continue; var t = Nearest(b.Centre, b.Owner, GunRange + 4); if (t == null) continue; b.Reload = 3; t.Hull -= b.Def.Defence; if (Fired != null) Fired(b.Centre, t.Pos); }
        }

        Ship Nearest(Vec2 at, int owner, float range) { Ship best = null; foreach (var o in g.Ships) { if (o.Visitor || o.Docked && !o.Def.War || !Hostile(owner, o.Owner)) continue; float d = Vec2.Dist(at, o.Pos); if (d < range) { range = d; best = o; } } return best; }

        void Combat(Ship s, float dt)
        {
            if (s.Visitor) return; Ship t = s.Target >= 0 ? g.Ships.Find(x => x.Id == s.Target) : null; if (s.Target >= 0 && t == null) s.Target = -1;
            if (t != null) { float d = Vec2.Dist(s.Pos, t.Pos); if (d > GunRange * 0.75f) { if (s.Path.Count == 0 || s.Wait <= 0) { s.Path = g.World.SeaPath(s.Pos, t.Pos); s.Wait = 1.5f; } } else s.Path.Clear(); } if (s.Wait > 0 && s.RouteId < 0) s.Wait -= dt;
            if (s.Reload > 0) return; if (t == null || Vec2.Dist(s.Pos, t.Pos) > GunRange) t = Nearest(s.Pos, s.Owner, GunRange); if (t == null) return;
            s.Reload = 2.6f; float dmg = s.Guns * (0.7f + 0.6f * g.Random()) * (s.Owner == GameState.Player && g.Has("gunnery") ? 1.25f : 1); t.Hull -= dmg; if (Fired != null) Fired(s.Pos, t.Pos); if (t.Owner == GameState.Player && t.Target < 0 && t.Def.War) t.Target = s.Id;
        }
        static float Turn(float a, float b, float max) { float d = b - a; while (d > Math.PI) d -= (float)(2 * Math.PI); while (d < -Math.PI) d += (float)(2 * Math.PI); return a + Math.Max(-max, Math.Min(max, d)); }
    }
}
