using System;
using System.Collections.Generic;

namespace EmpireOfIslands.Core
{
    /// <summary>Rival companies and pirates: growth, diplomacy, trade and war.</summary>
    public sealed class AIManager
    {
        readonly GameState g; readonly BuildingManager build; readonly ShipManager ships; float pirate = 260;
        static readonly string[] Leaders = { "Contessa Bellmonte", "Admiral Hask", "Magister Quill" }, Mottos = { "Gold first, manners second.", "The sea belongs to the bold.", "Patience builds cathedrals." }; static readonly float[] Greed = { 1.25f, 1.1f, 0.9f }, Temper = { 0.7f, 1.6f, 0.5f };
        static readonly string[] Plan = { "residence", "residence", "fishery", "residence", "market", "sheepfarm", "residence", "tailor", "residence", "sawmill", "residence", "residence", "wheatfarm", "bakery", "residence", "tavern", "residence", "chapel", "residence", "brickworks", "residence", "school", "residence", "winery", "residence", "statue" };
        public AIManager(GameState s, BuildingManager b, ShipManager sh) { g = s; build = b; ships = sh; }
        public static float TemperOf(Rival r) { return Temper[(r.Id - 1) % 3]; }

        public void Setup()
        {
            for (int k = 0; k < Math.Min(3, g.Options.Rivals); k++)
            {
                var isl = g.Islands[k + 1]; int rot; var at = ships.BestCoast(isl.Id, new Vec2(128, 128), out rot); if (at.X < 0) continue; var r = new Rival { Id = k + 1, Name = Leaders[k], Motto = Mottos[k], Greed = Greed[k], Home = isl.Id, Relation = 5, Timer = 6 + k * 3 }; g.Rivals.Add(r); isl.Owner = r.Id; build.Place(Database.ById["harbour"], (int)at.X, (int)at.Z, rot, r.Id); for (int i = 0; i < 5; i++) Expand(r);
            }
        }

        public void Tick(float dt)
        {
            foreach (var r in g.Rivals)
            {
                if (r.Defeated) continue; float m = dt / 60, scale = g.Options.Difficulty == 0 ? 0.75f : g.Options.Difficulty == 2 ? 1.35f : 1; r.Wealth += (18 + r.Population * 0.42f) * r.Greed * scale * m; r.Relation += (r.Alliance ? 1.2f : r.Trade ? 0.6f : -0.15f * TemperOf(r)) * m; r.Relation = Math.Max(-100, Math.Min(100, r.Relation));
                r.Timer -= dt; if (r.Timer > 0) continue; r.Timer = 26 / scale + g.Random() * 12; if (r.Wealth > 500) { if (Expand(r)) { r.Wealth -= 320; r.Population += 9; } }
                int fleet = 0; foreach (var s in g.Ships) if (s.Owner == r.Id) fleet++; if (fleet < (r.War ? 4 : 2) && r.Wealth > 1500) { var h = build.Harbour(r.Home); if (h != null) { ships.Spawn(r.War || fleet == 1 ? "gunboat" : "sloop", r.Id, ships.Berth(h)); r.Wealth -= 1200; } }
                foreach (var s in g.Ships) if (s.Owner == r.Id && s.Path.Count == 0 && s.Target < 0) Send(r, s);
                if (!r.War && r.Relation < -55 && g.TotalPop > 300 && g.Random() < 0.12f * TemperOf(r)) { DeclareWar(r, false); }
                if (r.War && r.Relation > -20 && g.Random() < 0.25f) { r.War = false; g.Notify(r.Name + " offers peace. The guns fall silent."); }
            }
            if (g.Options.Pirates) { pirate -= dt; if (pirate <= 0) { pirate = 300 + g.Random() * 240; if (g.TotalPop > 450 && g.Ships.FindAll(s => s.Owner == GameState.Pirate).Count < 2) { ships.Spawn(g.Time > 3000 && g.Random() < 0.35f ? "frigate" : "gunboat", GameState.Pirate, new Vec2(g.Random() < 0.5f ? 4 : 251, 10 + g.Random() * 235)); g.Notify("Black sails have been sighted!", 1); } } g.Ships.RemoveAll(s => s.Owner == GameState.Pirate && s.Life > 330 && !g.Ships.Exists(o => o.Owner == GameState.Player && Vec2.Dist(o.Pos, s.Pos) < 25)); foreach (var s in g.Ships) if (s.Owner == GameState.Pirate && s.Path.Count == 0 && s.Target < 0) Hunt(s); }
        }

        void Send(Rival r, Ship s)
        {
            s.Docked = false; if (r.War) { var prey = Pick(GameState.Player); if (prey != null && s.Def.War) { ships.Attack(s, prey); return; } Raid(s, r.Name); return; } var to = g.Islands[g.Range(0, g.Islands.Count)]; ships.MoveTo(s, new Vec2(to.CentreX + to.Radius + 6, to.CentreZ + g.Range(-10, 10)));
        }
        void Hunt(Ship s) { var prey = Pick(GameState.Player); if (prey != null && g.Random() < 0.6f) { ships.Attack(s, prey); return; } if (g.Random() < 0.4f) { Raid(s, "Pirates"); return; } ships.MoveTo(s, new Vec2(10 + g.Random() * 235, 10 + g.Random() * 235)); }
        Ship Pick(int owner) { var l = g.Ships.FindAll(x => x.Owner == owner && !x.Docked); return l.Count == 0 ? null : l[g.Range(0, l.Count)]; }

        /// <summary>A hostile ship at an undefended harbour plunders the treasury.</summary>
        void Raid(Ship s, string who)
        {
            var mine = g.Buildings.FindAll(b => b.Is("harbour") && b.Owner == GameState.Player); if (mine.Count == 0) return; var h = mine[g.Range(0, mine.Count)]; if (Vec2.Dist(s.Pos, h.Centre) < 14) { if (s.Life < s.Wait) return; int loot = (int)Math.Min(900, Math.Max(0, g.Money * 0.05)); g.Money -= loot; s.Wait = s.Life + 60; if (loot > 0) g.Notify(who + " plundered " + loot + " from " + g.Islands[h.Island].Name, 2, h.Centre); ships.MoveTo(s, new Vec2(10 + g.Random() * 235, 10)); } else ships.MoveTo(s, ships.Berth(h));
        }

        bool Expand(Rival r)
        {
            int n = 0; foreach (var b in g.Buildings) if (b.Owner == r.Id) n++; if (n > 70) return false; var h = build.Harbour(r.Home); if (h == null) return false; var d = Database.ById[Plan[(n - 1) % Plan.Length]]; var c = g.Islands[r.Home]; Vec2 best = new Vec2(-1, -1); float bd = 1e9f; int R = (int)c.Radius + 4;
            for (int z = c.CentreZ - R; z < c.CentreZ + R; z++) for (int x = c.CentreX - R; x < c.CentreX + R; x++) { if (!World.Inside(x, z) || (d.Site != Site.Coast && ((x + z * 3) % 5 == 0))) continue; float k = Vec2.Dist(new Vec2(x, z), h.Centre); if (k >= bd || build.Check(d, x, z, 0, r.Id) != null) continue; bd = k; best = new Vec2(x, z); }
            if (best.X < 0) return false; var b2 = build.Place(d, (int)best.X, (int)best.Z, 0, r.Id); if (d.Id == "residence") { b2.Class = (SocialClass)Math.Min(2, n / 18); b2.Residents = Database.Class(b2.Class).PerHouse; } if (d.NeedsRoad && !b2.Connected) build.AutoRoad(b2); return true;
        }

        // ---- diplomacy, called from the interface. Each returns a line spoken by the rival.
        public string Gift(Rival r, int money) { if (g.Money < money) return "You cannot afford that."; g.Money -= money; r.Wealth += money; float gain = money / 60f / r.Greed; r.Relation = Math.Min(100, r.Relation + gain); return "How generous. (+" + (int)gain + ")"; }
        public string ProposeTrade(Rival r) { if (r.War) return "Trade? While our cannons are still warm?"; if (r.Trade) return "We already trade."; if (r.Relation < 10) return "Earn our respect first."; r.Trade = true; r.Relation += 5; return "Agreed. Our harbour is open to your ships."; }
        public string ProposeAlliance(Rival r) { if (r.Alliance) return "We are already allies."; if (!r.Trade || r.Relation < 60) return "We are not that close yet."; r.Alliance = true; r.Relation += 10; return "Side by side, then."; }
        public string ProposePeace(Rival r) { if (!r.War) return "We are not at war."; int price = (int)(600 + r.Wealth * 0.1f); if (g.Money < price) return "Peace costs " + price + "."; g.Money -= price; r.War = false; r.Relation = -10; return "For " + price + ", we shall forget."; }
        public string DeclareWar(Rival r, bool byPlayer = true) { if (r.War) return "We are already at war!"; r.War = true; r.Trade = r.Alliance = false; r.Relation = Math.Min(r.Relation, -60); g.Notify(byPlayer ? "You declared war on " + r.Name : r.Name + " declares war on you!", 2); return "So be it."; }
    }
}
