using System;

namespace EmpireOfIslands.Core
{
    /// <summary>Money: taxes, upkeep, and market prices that follow supply and demand.</summary>
    public sealed class EconomyManager
    {
        readonly GameState g; float priceTimer; double broke; public static readonly float[] TaxFactor = { 0.75f, 1f, 1.35f };
        public EconomyManager(GameState s) { g = s; if (g.Price[0] <= 0) for (int r = 0; r < g.Price.Length; r++) g.Price[r] = Database.BasePrice[r]; }

        public float BuyPrice(Res r) { return g.Price[(int)r] * (g.Has("charters") ? 1.2f : 1.35f); }
        public float SellPrice(Res r) { return g.Price[(int)r] * (g.Has("charters") ? 0.95f : 0.8f); }
        /// <summary>Every sale pushes the price down, every purchase pushes it up.</summary>
        public void Traded(Res r, float amount, bool sold) { int i = (int)r; g.Price[i] *= 1 + (sold ? -1 : 1) * Math.Min(0.25f, amount * 0.0025f); g.Price[i] = Math.Max(Database.BasePrice[i] * 0.35f, Math.Min(Database.BasePrice[i] * 2.6f, g.Price[i])); }

        public void Tick(float dt)
        {
            float tax = 0, up = 0; float f = TaxFactor[g.TaxLevel] * g.Boom;
            foreach (var b in g.Buildings) { if (b.Owner != GameState.Player) continue; if (b.Is("residence")) tax += b.Residents * Database.Class(b.Class).Tax * (0.35f + 0.65f * b.Happiness) * f; else up += b.Def.Upkeep * (b.Paused ? 0.4f : 1); }
            if (g.Has("bookkeeping")) up *= 0.85f; foreach (var s in g.Ships) if (s.Owner == GameState.Player) up += s.Def.Upkeep; up *= g.Options.Difficulty == 0 ? 0.65f : g.Options.Difficulty == 2 ? 1f : 0.82f;
            g.Money += (tax - up) * dt / 60; g.TaxRate += (tax - g.TaxRate) * Math.Min(1, dt); g.UpkeepRate += (up - g.UpkeepRate) * Math.Min(1, dt); g.TradeRate *= (float)Math.Pow(0.985, dt); g.IncomeRate = g.TaxRate - g.UpkeepRate;
            priceTimer += dt; if (priceTimer > 5) { priceTimer = 0; for (int r = 0; r < g.Price.Length; r++) { float t = Database.BasePrice[r] * (0.85f + 0.3f * World.Noise(g.Time * 0.004f, r * 7.3f, g.Seed)); g.Price[r] += (t - g.Price[r]) * 0.03f; } }
            if (g.Money < -2500) { broke += dt; if (broke > 180 && !g.Lost) { g.Lost = true; g.Notify("The empire is bankrupt", 2); } } else broke = 0;
        }
        public void Earn(double amount) { g.Money += amount; g.TradeRate += (float)amount * 0.9f; if (amount > 0) g.TradeTotal += amount; }
    }
}
