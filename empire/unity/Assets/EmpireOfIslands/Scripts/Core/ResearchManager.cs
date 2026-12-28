namespace EmpireOfIslands.Core
{
    /// <summary>One project at a time. Every connected academy speeds it up.</summary>
    public sealed class ResearchManager
    {
        readonly GameState g; readonly ResourceManager res; public ResearchManager(GameState s, ResourceManager r) { g = s; res = r; }
        public int Academies { get { int n = 0; foreach (var b in g.Buildings) if (b.Is("academy") && b.Owner == GameState.Player && b.Connected && !b.Paused) n++; return n; } }
        public string CanStart(ResearchDef d)
        { if (g.Has(d.Id)) return "Completed"; if (g.ResearchId != "") return "Another project is running"; if (d.Requires != "" && !g.Has(d.Requires)) return "Requires " + Database.Research.Find(r => r.Id == d.Requires).Name; if (Academies == 0) return "Build an academy first"; return g.Money < d.Money ? "Not enough money" : null; }
        public bool Start(ResearchDef d) { if (CanStart(d) != null) return false; g.Money -= d.Money; g.ResearchId = d.Id; g.ResearchLeft = d.Seconds; return true; }
        public void Tick(float dt)
        {
            if (g.ResearchId == "") return; int n = Academies; if (n == 0) return; g.ResearchLeft -= dt * (1 + (n - 1) * 0.5f); if (g.ResearchLeft > 0) return; g.Researched.Add(g.ResearchId); g.Notify("Research completed: " + Database.Research.Find(r => r.Id == g.ResearchId).Name); g.ResearchId = ""; res.RefreshCapacity();
        }
    }
}
