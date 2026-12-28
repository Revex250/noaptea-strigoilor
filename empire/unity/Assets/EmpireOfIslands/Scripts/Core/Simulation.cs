using System;

namespace EmpireOfIslands.Core
{
    /// <summary>Owns the state and all managers, and advances the game in fixed steps.</summary>
    public sealed class Simulation
    {
        public const float Step = 0.1f; public readonly GameState State;
        public readonly ResourceManager Resources; public readonly BuildingManager Buildings; public readonly ProductionManager Production; public readonly PopulationManager Population; public readonly EconomyManager Economy;
        public readonly ShipManager Ships; public readonly TradeManager Trade; public readonly AIManager AI; public readonly ResearchManager Research; public readonly EventManager Events; public readonly MissionManager Missions; float rest;

        Simulation(GameState s)
        {
            State = s; Resources = new ResourceManager(s); Buildings = new BuildingManager(s, Resources); Production = new ProductionManager(s, Resources, Buildings); Population = new PopulationManager(s, Resources); Economy = new EconomyManager(s);
            Ships = new ShipManager(s, Buildings, Resources); Trade = new TradeManager(s, Resources, Economy, Ships, Buildings); AI = new AIManager(s, Buildings, Ships); Research = new ResearchManager(s, Resources); Events = new EventManager(s, Buildings); Missions = new MissionManager(s);
        }

        public static Simulation New(GameOptions o)
        {
            var s = new GameState { Options = o, Seed = o.Seed, Rng = (uint)(o.Seed * 7919 + 17) | 1, Money = o.Difficulty == 0 ? 16000 : o.Difficulty == 2 ? 8500 : 12000 }; World.Generate(s); var sim = new Simulation(s); var home = s.Islands[0]; home.Owner = GameState.Player; home.Discovered = true;
            int rot; var at = sim.Ships.BestCoast(0, new Vec2(home.CentreX, home.CentreZ + 60), out rot); var h = sim.Buildings.Place(Database.ById["harbour"], (int)at.X, (int)at.Z, rot, GameState.Player); home.Stock[(int)Res.Timber] = 40; home.Stock[(int)Res.Fish] = 20; home.Stock[(int)Res.Clothes] = 6;
            var ship = sim.Ships.Spawn("sloop", GameState.Player, sim.Ships.Berth(h)); ship.Docked = true; ship.DockIsland = 0; sim.AI.Setup(); return sim;
        }
        public static Simulation Load(GameState s) { var sim = new Simulation(s); sim.Resources.RefreshCapacity(); sim.Buildings.Connect(); return sim; }

        public void Advance(float dt) { rest += Math.Min(dt, 2f); while (rest >= Step) { rest -= Step; Tick(Step); } }
        void Tick(float dt)
        {
            State.Time += dt; State.TimeOfDay = (State.TimeOfDay + dt / 600f) % 1f; for (int i = 0; i < State.Notices.Count; i++) State.Notices[i].Age += dt;
            Production.Tick(dt); Population.Tick(dt); Economy.Tick(dt); Ships.Tick(dt); Trade.Tick(dt); AI.Tick(dt); Research.Tick(dt); Events.Tick(dt); Resources.Tick(dt); Missions.Tick();
        }
    }
}
