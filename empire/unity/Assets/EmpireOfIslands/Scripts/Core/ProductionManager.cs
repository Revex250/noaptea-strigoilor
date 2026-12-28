using System;

namespace EmpireOfIslands.Core
{
    /// <summary>Runs production chains. Goods really travel: each workplace owns a cart that drives the road network.</summary>
    public sealed class ProductionManager
    {
        const int Buffer = 6; readonly GameState g; readonly ResourceManager res; readonly BuildingManager build;
        public ProductionManager(GameState s, ResourceManager r, BuildingManager b) { g = s; res = r; build = b; }

        public void Tick(float dt)
        {
            float cartSpeed = 3.2f * (g.Has("roads") ? 1.4f : 1); bool drought = g.Events.Exists(e => e.Kind == "drought");
            foreach (var b in g.Buildings)
            {
                b.Age += dt; if (b.Owner != GameState.Player || !b.Def.Produces) continue; var isl = g.Islands[b.Island]; b.Status = ""; b.Efficiency = 0;
                MoveCart(b, isl, dt * cartSpeed);
                if (b.Paused) { b.Status = "Paused"; continue; } if (b.Fire > 0) { b.Status = "On fire!"; continue; } if (!b.Connected) { b.Status = "No road to a warehouse"; continue; }
                float e = isl.Labour[(int)b.Def.Labour] * (b.Def.Site == Site.Forest ? b.ForestShare : 1);
                if (b.Def.Category == Category.Farms && !b.Is("fishery")) { if (g.Has("rotation")) e *= 1.2f; if (drought) e *= 0.5f; } else if (g.Has("steam")) e *= 1.2f;
                if (e < 0.02f) { b.Status = "No " + Database.Class(b.Def.Labour).Plural.ToLower() + " to work here"; continue; }
                if (!b.Working)
                {
                    if (b.OutStock >= Buffer) { b.Status = isl.Stock[(int)b.Def.Out] >= isl.Capacity ? "Storage is full" : "Waiting for the cart"; continue; }
                    bool ok = true; for (int k = 0; k < b.Def.In.Length; k++) if (b.InStock[k] < 1) { ok = false; b.Status = "Waiting for " + Database.ResNames[(int)b.Def.In[k]].ToLower(); break; }
                    if (!ok) continue; for (int k = 0; k < b.InStock.Length; k++) b.InStock[k]--; b.Working = true; b.Progress = 0;
                }
                b.Efficiency = e; b.Progress += dt * e / b.Def.Cycle; if (isl.Labour[(int)b.Def.Labour] < 0.7f) b.Status = "Short of " + Database.Class(b.Def.Labour).Plural.ToLower();
                if (b.Progress >= 1) { b.Working = false; b.OutStock++; }
            }
        }

        void MoveCart(Building b, Island isl, float step)
        {
            var c = b.Cart; int store;
            if (!c.Active)
            {
                var path = build.StoragePath(b, out store); if (path == null) return;
                bool deliver = b.OutStock >= 2 && isl.Stock[(int)b.Def.Out] < isl.Capacity, fetch = false;
                for (int k = 0; k < b.InStock.Length; k++) if (b.InStock[k] < 3 && isl.Stock[(int)b.Def.In[k]] >= 1) fetch = true;
                if (!deliver && !fetch) return; c.Active = true; c.Returning = false; c.Path = path; c.Store = store; c.T = 0; c.Cargo = Res.Count; c.Amount = 0;
                if (b.OutStock > 0) { c.Cargo = b.Def.Out; c.Amount = b.OutStock; b.OutStock = 0; }
                return;
            }
            c.T += step; if (c.T < c.Path.Count) return; c.T = 0;
            if (!c.Returning)
            {
                if (c.Amount > 0) { float put = res.Add(isl, c.Cargo, c.Amount, true); b.OutStock += (int)(c.Amount - put); } c.Cargo = Res.Count; c.Amount = 0; c.Returning = true;
                for (int k = 0; k < b.InStock.Length; k++) { int want = Buffer - b.InStock[k]; int got = (int)Math.Min(want, Math.Floor(isl.Stock[(int)b.Def.In[k]])); if (got <= 0) continue; res.Take(isl, b.Def.In[k], got); b.InStock[k] += got; c.Cargo = b.Def.In[k]; c.Amount = got; }
            }
            else { c.Active = false; c.Amount = 0; c.Cargo = Res.Count; }
        }
    }
}
