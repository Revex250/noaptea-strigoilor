using System;
using System.Collections.Generic;

namespace EmpireOfIslands.Core
{
    public sealed class Mission { public string Title, Text; public Func<GameState, float> Progress; public float Goal; public int Reward; }

    /// <summary>Guided objectives. The campaign tells a story in chapters; the sandbox uses shorter goals, then endless ones.</summary>
    public sealed class MissionManager
    {
        readonly GameState g; public readonly List<Mission> List = new List<Mission>();
        static int Count(GameState g, string id) { int n = 0; foreach (var b in g.Buildings) if (b.Owner == GameState.Player && b.DefId == id) n++; return n; }
        static int Homes(GameState g, SocialClass c) { int n = 0; foreach (var b in g.Buildings) if (b.Owner == GameState.Player && b.Is("residence") && b.Class >= c) n++; return n; }
        static int Colonies(GameState g) { int n = 0; foreach (var i in g.Islands) if (i.Owner == GameState.Player) n++; return n; }
        static int All(GameState g, params string[] ids) { int n = 0; foreach (var i in ids) if (Count(g, i) > 0) n++; return n; }
        void Add(string title, string text, float goal, int reward, Func<GameState, float> f) { List.Add(new Mission { Title = title, Text = text, Goal = goal, Reward = reward, Progress = f }); }

        public MissionManager(GameState s)
        {
            g = s; bool story = g.Options.Mode == GameMode.Campaign;
            Add("First timber", (story ? "Your aunt's old charter names you governor of a forgotten island. Start with a roof over your head. " : "") + "Build a woodcutter near trees and a sawmill.", 2, 400, x => All(x, "lumberjack", "sawmill"));
            Add("A place to live", "Build 6 residences next to a road.", 6, 400, x => Count(x, "residence"));
            Add("Bread of the sea", "Build a fishing wharf on the shore and a market square.", 2, 500, x => All(x, "fishery", "market"));
            Add("Warm clothes", "Reach 50 residents, then build a sheep pasture, a weaving shed and a tailor.", 3, 700, x => All(x, "sheepfarm", "weaver", "tailor"));
            Add("Red bricks", (story ? "Merchants laugh at our wooden huts. Let us answer in brick. " : "") + "Build a clay pit and a brickworks.", 2, 800, x => All(x, "claypit", "brickworks"));
            Add("Labourers", "Upgrade 4 residences once they are full and content.", 4, 1000, x => Homes(x, SocialClass.Labourer));
            Add("Daily bread", "Build a wheat farm, a windmill and a bakery.", 3, 1000, x => All(x, "wheatfarm", "windmill", "bakery"));
            Add("Setting sail", (story ? "On the horizon, smoke rises from other shores. " : "") + "Build a shipyard and own 2 ships.", 2, 1500, x => x.Ships.FindAll(q => q.Owner == GameState.Player).Count);
            Add("Beyond the horizon", "Discover 4 islands with your ships.", 4, 1200, x => x.Islands.FindAll(i => i.Discovered).Count);
            Add("A second home", "Load 20 timber on a ship, sail to a free island and found a settlement.", 2, 2500, x => Colonies(x));
            Add("Iron and fire", "Build an iron mine, a coal mine and a foundry. Coal may be on another island.", 3, 3000, x => All(x, "ironmine", "coalmine", "foundry"));
            Add("Lines on the map", "Run a trade route between your islands with a ship assigned.", 1, 2000, x => x.Ships.FindAll(q => q.Owner == GameState.Player && q.RouteId >= 0).Count);
            Add("Craftsfolk", "House 6 families of craftsfolk.", 6, 3500, x => Homes(x, SocialClass.Craftsfolk));
            Add("Bright minds", "Build an academy and finish one research project.", 1, 3000, x => x.Researched.Count);
            Add("Safe waters", (story ? "The black sails have grown bold. End this. " : "") + "Sink 2 hostile ships.", 2, 4000, x => x.ShipsSunk);
            Add("Scholars", "House 5 families of scholars.", 5, 5000, x => Homes(x, SocialClass.Scholar));
            Add("An empire of islands", (story ? "The charter is fulfilled. One last triumph remains. " : "") + "Reach 2000 residents and house a magnate.", 2000, 20000, x => Homes(x, SocialClass.Magnate) > 0 ? x.TotalPop : Math.Min(1999, x.TotalPop));
        }
        public Mission Current { get { return g.Mission < List.Count ? List[g.Mission] : null; } }
        public void Tick() { var m = Current; if (m == null || m.Progress(g) < m.Goal) return; g.Money += m.Reward; g.Mission++; g.Notify("Objective complete: " + m.Title + " (+" + m.Reward + ")"); if (g.Mission >= List.Count) g.Won = true; }
    }
}
