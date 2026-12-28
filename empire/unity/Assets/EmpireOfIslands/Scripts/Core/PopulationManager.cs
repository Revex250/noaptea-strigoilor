using System;
using System.Collections.Generic;

namespace EmpireOfIslands.Core
{
    /// <summary>Residents: needs, happiness, growth, migration, work and unemployment.</summary>
    public sealed class PopulationManager
    {
        readonly GameState g; readonly ResourceManager res; float serviceTimer;
        public PopulationManager(GameState s, ResourceManager r) { g = s; res = r; }

        public float Unemployed(Island i) { float s = 0; for (int c = 0; c < i.Pop.Length; c++) s += Math.Max(0, i.Pop[c] - i.Jobs[c]); return s; }

        public void Tick(float dt)
        {
            serviceTimer -= dt; if (serviceTimer <= 0) { serviceTimer = 2; Services(); } float m = dt / 60f; float taxMood = g.TaxLevel == 0 ? 0.08f : g.TaxLevel == 2 ? -0.14f : 0;
            foreach (var i in g.Islands) { Array.Clear(i.Pop, 0, i.Pop.Length); Array.Clear(i.Jobs, 0, i.Jobs.Length); Array.Clear(i.ClassHappiness, 0, i.ClassHappiness.Length); }
            var demand = new Dictionary<int, float[]>();
            foreach (var b in g.Buildings)
            {
                if (b.Owner != GameState.Player) continue; var isl = g.Islands[b.Island];
                if (b.Def.Workers > 0 && b.Connected && !b.Paused) isl.Jobs[(int)b.Def.Labour] += b.Def.Workers;
                if (!b.Is("residence")) continue; isl.Pop[(int)b.Class] += b.Residents; float[] d; if (!demand.TryGetValue(isl.Id, out d)) demand[isl.Id] = d = new float[(int)Res.Count];
                foreach (var n in Database.Class(b.Class).Goods) d[(int)n.Good] += n.PerMinute * b.Residents * m;
            }
            foreach (var d in demand) { var isl = g.Islands[d.Key]; for (int r = 0; r < d.Value.Length; r++) { if (d.Value[r] <= 0) { isl.Supply[r] = isl.Stock[r] > 0 ? 1 : 0; continue; } float got = res.Take(isl, (Res)r, d.Value[r]) / d.Value[r]; isl.Supply[r] += (got - isl.Supply[r]) * Math.Min(1, dt * 0.25f); } }
            foreach (var isl in g.Islands) for (int c = 0; c < isl.Pop.Length; c++) isl.Labour[c] = isl.Jobs[c] <= 0 ? 1 : Math.Min(1, isl.Pop[c] / isl.Jobs[c]);

            foreach (var b in g.Buildings)
            {
                if (!b.Is("residence") || b.Owner != GameState.Player) continue; var isl = g.Islands[b.Island]; var cls = Database.Class(b.Class);
                float have = 0, total = 0; foreach (var n in cls.Goods) { have += isl.Supply[(int)n.Good]; total++; } foreach (var s in cls.Services) { if ((b.Services & (1 << (int)s)) != 0) have++; total++; }
                float jobless = isl.TotalPop > 60 ? Math.Min(0.15f, Unemployed(isl) / isl.TotalPop * 0.25f) : 0;
                float mood = 0.25f + 0.75f * have / total + Math.Min(0.12f, b.Beauty * 0.012f) + taxMood - jobless; if (!b.Connected) mood -= 0.4f; if (b.Sick > 0) mood -= 0.3f; if (b.Fire > 0) mood -= 0.5f;
                b.Happiness += (Clamp(mood) - b.Happiness) * Math.Min(1, dt * 0.12f);
                float target = b.Connected ? cls.PerHouse * Clamp((b.Happiness - 0.05f) / 0.75f) : 0, rate = cls.PerHouse * (target > b.Residents ? 0.035f : 0.02f) * dt; if (b.Sick > 0) { b.Sick -= dt; target *= 0.5f; }
                b.Residents += Math.Max(-rate, Math.Min(rate, target - b.Residents)); isl.ClassHappiness[(int)b.Class] += b.Happiness * b.Residents;
            }
            foreach (var isl in g.Islands) { float h = 0, p = 0; for (int c = 0; c < isl.Pop.Length; c++) { h += isl.ClassHappiness[c]; p += isl.Pop[c]; isl.ClassHappiness[c] = isl.Pop[c] > 0 ? isl.ClassHappiness[c] / isl.Pop[c] : 0; } isl.Happiness = p > 0 ? Clamp(h / p) : 0.6f; }
            for (int c = 0; c < g.PeakPop.Length; c++) g.PeakPop[c] = Math.Max(g.PeakPop[c], (int)Math.Round(g.Pop((SocialClass)c)));
        }

        void Services()
        {
            var sv = g.Buildings.FindAll(b => b.Def.Service != Service.None && b.Connected && b.Fire <= 0 && !b.Paused); var orn = g.Buildings.FindAll(b => b.Def.Beauty > 0);
            foreach (var h in g.Buildings)
            {
                h.Services = 0; foreach (var s in sv) if (s.Island == h.Island && Vec2.Dist(s.Centre, h.Centre) <= s.Def.Radius) h.Services |= 1 << (int)s.Def.Service;
                if (!h.Is("residence")) continue; h.Beauty = 0; foreach (var o in orn) if (o.Island == h.Island && Vec2.Dist(o.Centre, h.Centre) < 8) h.Beauty += o.Def.Beauty;
            }
        }
        static float Clamp(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    }
}
