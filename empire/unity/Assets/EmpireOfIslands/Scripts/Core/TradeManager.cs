using System;
using System.Collections.Generic;

namespace EmpireOfIslands.Core
{
    /// <summary>Harbour buy/sell policies, visiting merchants, automatic trade routes and delivery contracts.</summary>
    public sealed class TradeManager
    {
        readonly GameState g; readonly ResourceManager res; readonly EconomyManager eco; readonly ShipManager ships; readonly BuildingManager build; float merchant = 25, offers = 60;
        public TradeManager(GameState s, ResourceManager r, EconomyManager e, ShipManager sh, BuildingManager b) { g = s; res = r; eco = e; ships = sh; build = b; }

        public TradeRoute NewRoute() { var r = new TradeRoute { Id = g.NewId(), Name = "Route " + (g.Routes.Count + 1) }; g.Routes.Add(r); return r; }
        public void DeleteRoute(TradeRoute r) { g.Routes.Remove(r); foreach (var s in g.Ships) if (s.RouteId == r.Id) s.RouteId = -1; }
        public void Assign(Ship s, TradeRoute r) { s.RouteId = r == null ? -1 : r.Id; s.Stop = 0; s.Wait = 0; s.Docked = false; s.DockIsland = -1; s.TargetIsland = -1; s.Path.Clear(); }

        public void Tick(float dt)
        {
            merchant -= dt; if (merchant <= 0) { merchant = 40; SendMerchants(); }
            offers -= dt; if (offers <= 0) { offers = 100; Offer(); }
            for (int i = g.Contracts.Count - 1; i >= 0; i--) { var c = g.Contracts[i]; c.TimeLeft -= dt; if (c.TimeLeft > 0) continue; if (c.Accepted) { g.Notify("A contract with " + g.Islands[c.Island].Name + " has expired", 1); var rv = g.Rivals.Find(r => r.Id == g.Islands[c.Island].Owner); if (rv != null) rv.Relation -= 6; } g.Contracts.RemoveAt(i); }
            foreach (var s in g.Ships.ToArray()) { if (s.Visitor) Visitor(s); else if (s.Owner == GameState.Player) { if (s.RouteId >= 0) Follow(s, dt); if (s.Docked) Deliver(s); } }
        }

        void SendMerchants()
        {
            foreach (var isl in g.Islands)
            {
                if (isl.Owner != GameState.Player || build.Harbour(isl.Id) == null) continue; bool work = false; for (int r = 0; r < isl.Policy.Length; r++) if (isl.Policy[r] == TradePolicy.Sell && isl.Stock[r] > isl.Limit[r] || isl.Policy[r] == TradePolicy.Buy && isl.Stock[r] < isl.Limit[r]) work = true; if (!work) continue;
                bool west = isl.CentreX < World.Size / 2; var at = new Vec2(west ? 3 : World.Size - 4, Math.Max(4, Math.Min(World.Size - 5, isl.CentreZ + g.Range(-40, 40)))); var s = ships.Spawn("barque", GameState.Neutral, at); s.Visitor = true; s.Name = "Free trader " + s.Name; ships.DockAt(s, isl.Id);
            }
        }

        void Visitor(Ship s)
        {
            if (s.Docked && s.Wait > 0) { s.Wait -= 0.05f; if (s.Wait > 0) return; var isl = g.Islands[s.DockIsland]; int room = 40; for (int r = 0; r < isl.Policy.Length; r++) {
                    if (isl.Policy[r] == TradePolicy.Sell && isl.Stock[r] > isl.Limit[r]) { float n = Math.Min(room, (float)Math.Floor(isl.Stock[r] - isl.Limit[r])); if (n <= 0) continue; float p = eco.SellPrice((Res)r) * n; res.Take(isl, (Res)r, n, false); eco.Earn(p); eco.Traded((Res)r, n, true); }
                    else if (isl.Policy[r] == TradePolicy.Buy && isl.Stock[r] < isl.Limit[r]) { float price = eco.BuyPrice((Res)r), n = Math.Min(room, Math.Min(isl.Limit[r], isl.Capacity) - isl.Stock[r]); n = (float)Math.Floor(Math.Min(n, Math.Max(0, g.Money) / price)); if (n <= 0) continue; res.Add(isl, (Res)r, n); eco.Earn(-price * n); eco.Traded((Res)r, n, false); } }
                ships.MoveTo(s, new Vec2(s.Pos.X < World.Size / 2 ? 3 : World.Size - 4, s.Pos.Z)); return; }
            if (!s.Docked && s.Path.Count == 0 && s.TargetIsland < 0 || s.Life > 400) g.Ships.Remove(s);
        }

        void Follow(Ship s, float dt)
        {
            var r = g.Routes.Find(x => x.Id == s.RouteId); if (r == null || r.Stops.Count == 0) { if (r == null) s.RouteId = -1; return; } s.Stop %= r.Stops.Count; var stop = r.Stops[s.Stop];
            if (s.Docked && s.DockIsland == stop.Island) { s.Wait -= dt; if (s.Wait > 0) return; foreach (var o in stop.Orders) if (o.Unload) Execute(s, stop, o, r); foreach (var o in stop.Orders) if (!o.Unload) Execute(s, stop, o, r); s.Stop = (s.Stop + 1) % r.Stops.Count; s.Docked = false; s.DockIsland = -1; if (r.Stops.Count == 1) { s.Docked = true; s.DockIsland = stop.Island; s.Wait = 5; } return; }
            if (s.Path.Count == 0 && s.TargetIsland < 0) { if (build.Harbour(stop.Island) == null) { s.Stop++; return; } ships.DockAt(s, stop.Island); if (s.Path.Count == 0) { s.Docked = true; s.DockIsland = stop.Island; s.TargetIsland = -1; s.Wait = 3; } }
        }

        void Execute(Ship s, RouteStop stop, RouteOrder o, TradeRoute r)
        {
            var isl = g.Islands[stop.Island]; if (isl.Owner == GameState.Player) { if (o.Unload) ships.Unload(s, o.Good, o.Amount); else ships.LoadCargo(s, o.Good, Math.Max(0, o.Amount - ships.Cargo(s, o.Good))); return; }
            // Foreign harbour: a trade treaty is required, then cargo is sold or bought at market price.
            var rv = g.Rivals.Find(x => x.Id == isl.Owner); if (rv == null || !rv.Trade || rv.War) return;
            if (o.Unload) { int n = ships.RemoveCargo(s, o.Good, o.Amount); if (n == 0) return; float p = eco.SellPrice(o.Good) * 1.15f * n; eco.Earn(p); r.Profit += p; eco.Traded(o.Good, n, true); rv.Relation = Math.Min(100, rv.Relation + n * 0.03f); rv.Wealth -= p * 0.3f; }
            else { float price = eco.BuyPrice(o.Good) * 0.95f; int n = (int)Math.Min(o.Amount, Math.Max(0, g.Money) / price); int left = n; for (int k = 0; k < s.SlotAmount.Length && left > 0; k++) { if (s.SlotAmount[k] > 0 && s.SlotRes[k] != o.Good) continue; int m = Math.Min(left, s.Def.SlotSize - s.SlotAmount[k]); s.SlotRes[k] = o.Good; s.SlotAmount[k] += m; left -= m; } n -= left; if (n <= 0) return; eco.Earn(-price * n); r.Profit -= price * n; eco.Traded(o.Good, n, false); rv.Wealth += price * n * 0.3f; }
        }

        void Offer()
        {
            if (g.Contracts.Count >= 4 || g.TotalPop < 40) return; var where = g.Islands.FindAll(i => i.Owner > 0 && i.Discovered && !g.Rivals.Exists(r => r.Id == i.Owner && r.War)); if (where.Count == 0) return;
            var goods = new List<Res>(); for (int r = 0; r < (int)Res.Count; r++) { float s = 0; foreach (var i in g.Islands) if (i.Owner == GameState.Player) s += i.Stock[r]; if (s > 4) goods.Add((Res)r); } if (goods.Count == 0) return;
            var good = goods[g.Range(0, goods.Count)]; int n = 10 + 5 * g.Range(0, 5); var isl = where[g.Range(0, where.Count)]; g.Contracts.Add(new Contract { Id = g.NewId(), Good = good, Amount = n, Island = isl.Id, TimeLeft = 540, Reward = (int)(g.Price[(int)good] * n * (1.7f + g.Random() * 0.7f)) + 150 }); g.Notify(isl.Name + " offers a delivery contract");
        }

        void Deliver(Ship s)
        {
            for (int i = g.Contracts.Count - 1; i >= 0; i--) { var c = g.Contracts[i]; if (!c.Accepted || c.Island != s.DockIsland) continue; c.Delivered += ships.RemoveCargo(s, c.Good, c.Amount - c.Delivered); if (c.Delivered < c.Amount) continue; eco.Earn(c.Reward); g.Notify("Contract fulfilled: +" + c.Reward, 0, s.Pos); var rv = g.Rivals.Find(r => r.Id == g.Islands[c.Island].Owner); if (rv != null) rv.Relation = Math.Min(100, rv.Relation + 10); g.Contracts.RemoveAt(i); }
        }
    }
}
