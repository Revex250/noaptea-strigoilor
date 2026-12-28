using System;

namespace EmpireOfIslands.Core
{
    /// <summary>Weather, natural disasters, fires, epidemics, crime, and booms or slumps.</summary>
    public sealed class EventManager
    {
        readonly GameState g; readonly BuildingManager build; float next = 200; public event Action<Building> Burnt;
        public EventManager(GameState s, BuildingManager b) { g = s; build = b; }

        public void Tick(float dt)
        {
            g.WeatherLeft -= dt; if (g.WeatherLeft <= 0) { float r = g.Random(); g.Weather = r < 0.42f ? Weather.Clear : r < 0.66f ? Weather.Cloudy : r < 0.83f ? Weather.Rain : r < 0.92f ? Weather.Fog : Weather.Storm; g.WeatherLeft = g.Weather == Weather.Storm ? 45 : 70 + g.Random() * 90; if (g.Weather == Weather.Storm) g.Notify("A storm is rising. Ships at sea take damage.", 1); }
            for (int i = g.Events.Count - 1; i >= 0; i--) { var e = g.Events[i]; e.TimeLeft -= dt; if (e.TimeLeft > 0) continue; if (e.Kind == "boom" || e.Kind == "slump") g.Boom = 1; g.Events.RemoveAt(i); } Fires(dt);
            if (!g.Options.Disasters) return; next -= dt; if (next > 0 || g.TotalPop < 120) return; next = (g.Options.Difficulty == 2 ? 110 : 160) + g.Random() * 130; Trigger();
        }

        void Trigger()
        {
            var isl = g.Islands.FindAll(i => i.Owner == GameState.Player && i.TotalPop > 40); if (isl.Count == 0) return; var at = isl[g.Range(0, isl.Count)]; float r = g.Random();
            if (r < 0.34f) { var c = g.Buildings.FindAll(b => b.Island == at.Id && b.Owner == GameState.Player && !b.Is("harbour") && b.Def.Beauty <= 0); if (c.Count > 0) Ignite(c[g.Range(0, c.Count)]); }
            else if (r < 0.50f) Epidemic(at); else if (r < 0.66f) Crime(at);
            else if (r < 0.78f) Begin("drought", "Drought", "Farms produce only half.", 120, at.Id, 1);
            else if (r < 0.90f) { g.Boom = 1.25f; Begin("boom", "Economic boom", "Taxes bring in 25% more.", 150, -1, 0); } else { g.Boom = 0.78f; Begin("slump", "Recession", "Taxes bring in 22% less.", 130, -1, 1); }
        }
        void Begin(string kind, string title, string text, float time, int island, int level) { if (g.Events.Exists(e => e.Kind == kind)) return; g.Events.Add(new GameEvent { Kind = kind, Title = title, Text = text, TimeLeft = time, Island = island }); g.Notify(title + ": " + text, level); }
        public void Ignite(Building b) { if (b.Fire > 0) return; b.Fire = 1; g.Notify("Fire in the " + b.Def.Name.ToLower() + "!", 2, b.Centre); }

        void Epidemic(Island isl)
        { float len = g.Has("medicine") ? 25 : 55; if (g.Has("medicine") && g.Random() < 0.5f) return; int n = 0; foreach (var b in g.Buildings) if (b.Is("residence") && b.Island == isl.Id && g.Random() < 0.4f) { bool cared = (b.Services & (1 << (int)Service.Infirmary)) != 0; b.Sick = cared ? len * 0.25f : len; if (!cared) n++; } if (n > 0) g.Notify("An epidemic spreads on " + isl.Name + ". Hospitals help.", 2, new Vec2(isl.CentreX, isl.CentreZ)); }
        void Crime(Island isl) { int unsafeHomes = 0, homes = 0; foreach (var b in g.Buildings) if (b.Is("residence") && b.Island == isl.Id) { homes++; if ((b.Services & (1 << (int)Service.Constables)) == 0) unsafeHomes++; } if (homes == 0 || unsafeHomes == 0) return; int loss = (int)Math.Min(1500, Math.Max(0, g.Money * 0.06 * unsafeHomes / homes)); if (loss < 20) return; g.Money -= loss; g.Notify("Burglars stole " + loss + " on " + isl.Name + ". A police station would help.", 1); }

        void Fires(float dt)
        {
            for (int k = g.Buildings.Count - 1; k >= 0; k--)
            {
                var b = g.Buildings[k]; if (b.Fire <= 0) continue; bool watch = (b.Services & (1 << (int)Service.FireWatch)) != 0; b.Fire += dt * (watch ? -0.09f * (g.Has("pumps") ? 2 : 1) : g.Weather == Weather.Rain || g.Weather == Weather.Storm ? -0.03f : 0.035f);
                if (b.Fire <= 0) { b.Fire = 0; continue; } if (!watch && b.Fire > 1.5f && g.Random() < dt * 0.02f) { var near = g.Buildings.Find(o => o != b && o.Fire <= 0 && o.Island == b.Island && o.Def.Beauty <= 0 && !o.Is("harbour") && Vec2.Dist(o.Centre, b.Centre) < 5); if (near != null) near.Fire = 0.6f; }
                if (b.Fire > 3) { if (b.Owner == GameState.Player) g.Notify("The " + b.Def.Name.ToLower() + " burnt down", 2, b.Centre); if (Burnt != null) Burnt(b); build.Demolish(b, false); if (k > g.Buildings.Count) k = g.Buildings.Count; }
            }
        }
    }
}
