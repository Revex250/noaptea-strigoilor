using System;
using System.Collections.Generic;

namespace EmpireOfIslands.Core
{
    [Serializable] public struct Vec2
    {
        public float X, Z;
        public Vec2(float x, float z) { X = x; Z = z; }
        public static float Dist(Vec2 a, Vec2 b) { float x = a.X - b.X, z = a.Z - b.Z; return (float)Math.Sqrt(x * x + z * z); }
    }

    public enum GameMode { Sandbox, Campaign }
    public enum TradePolicy : byte { Keep, Sell, Buy }

    public sealed class GameOptions
    {
        public string EmpireName = "New Haven"; public GameMode Mode = GameMode.Sandbox;
        public int Seed = 1, Difficulty = 1, Rivals = 2; public bool Pirates = true, Disasters = true;
    }

    public sealed class Cart
    {
        public List<int> Path; public float T; public bool Active, Returning; public Res Cargo = Res.Count; public int Amount, Store = -1;
    }

    public sealed class Building
    {
        public int Id, X, Z, Rot, Island, Owner; public string DefId; public BuildingDef Def;
        public float Progress, Efficiency, Residents, Happiness = 0.6f, Age; public bool Working, Paused, Connected;
        public int[] InStock; public int OutStock; public SocialClass Class; public float Fire, Sick; public string Status = "";
        public int Services; public float Beauty; public float ForestShare = 1;
        public string BuildShip = ""; public float BuildLeft; public Cart Cart = new Cart(); public int PathVersion = -1; public List<int> CachedPath; public int CachedStore = -1;
        public float Reload;
        public bool Is(string id) { return DefId == id; }
        public int W { get { return (Rot & 1) == 0 ? Def.W : Def.D; } }
        public int D { get { return (Rot & 1) == 0 ? Def.D : Def.W; } }
        public Vec2 Centre { get { return new Vec2(X + W * 0.5f, Z + D * 0.5f); } }
    }

    public sealed class Island
    {
        public int Id, CentreX, CentreZ; public float Radius; public string Name; public Fertility Fertility;
        public int Owner = -1; public bool Discovered;
        public float[] Stock = new float[(int)Res.Count]; public int Capacity = 0;
        public TradePolicy[] Policy = new TradePolicy[(int)Res.Count]; public int[] Limit = new int[(int)Res.Count];
        // Values below are recalculated by the managers.
        public float[] Pop = new float[(int)SocialClass.Count], Jobs = new float[(int)SocialClass.Count], Labour = new float[(int)SocialClass.Count];
        public float[] ClassHappiness = new float[(int)SocialClass.Count];
        public float[] Made = new float[(int)Res.Count], Used = new float[(int)Res.Count], MadeRate = new float[(int)Res.Count], UsedRate = new float[(int)Res.Count];
        public float[] Supply = new float[(int)Res.Count];
        public float Happiness = 0.6f;
        public float TotalPop { get { float s = 0; foreach (var p in Pop) s += p; return s; } }
    }

    public sealed class Ship
    {
        public int Id, Owner; public string DefId, Name; public ShipDef Def; public Vec2 Pos; public float Heading, Hull; public List<Vec2> Path = new List<Vec2>();
        public Res[] SlotRes; public int[] SlotAmount; public int RouteId = -1, Stop; public float Wait, Reload; public int Target = -1, TargetIsland = -1;
        public int Sails, Armour, GunDeck, Paint; public bool Docked; public int DockIsland = -1; public float Life; public bool Visitor;
        public float Speed { get { return Def.Speed * (1 + 0.1f * Sails) * (1 - 0.04f * Armour); } }
        public float MaxHull { get { return Def.Hull * (1 + 0.2f * Armour); } }
        public float Guns { get { return Def.Guns * (1 + 0.2f * GunDeck); } }
        public int Load { get { int s = 0; foreach (var a in SlotAmount) s += a; return s; } }
    }

    public sealed class RouteOrder { public Res Good; public int Amount; public bool Unload; }
    public sealed class RouteStop { public int Island; public List<RouteOrder> Orders = new List<RouteOrder>(); }
    public sealed class TradeRoute { public int Id; public string Name; public List<RouteStop> Stops = new List<RouteStop>(); public float Profit; }

    public sealed class Contract { public int Id, Island, Amount, Delivered, Reward; public Res Good; public float TimeLeft; public bool Accepted; }

    public sealed class Rival
    {
        public int Id; public string Name, Motto; public float Wealth = 5000, Population = 60, Relation = 0, Greed = 1, Anger = 0, Timer; public bool Trade, Alliance, War, Defeated; public int Home;
    }

    public sealed class GameEvent { public string Kind, Title, Text; public float TimeLeft; public int Island = -1; }
    public sealed class Notice { public string Text; public int Level; public float Age; public Vec2 At; public bool HasPlace; }

    /// <summary>The complete, persistent state of one game.</summary>
    public sealed class GameState
    {
        public const int Player = 0, Neutral = -1, Pirate = 99;
        public GameOptions Options = new GameOptions();
        public int Seed; public float Time, TimeOfDay = 0.35f; public double Money = 12000; public int NextId = 1; public uint Rng = 1;
        public World World; public List<Island> Islands = new List<Island>(); public List<Building> Buildings = new List<Building>();
        public List<Ship> Ships = new List<Ship>(); public List<TradeRoute> Routes = new List<TradeRoute>(); public List<Rival> Rivals = new List<Rival>();
        public List<Contract> Contracts = new List<Contract>(); public List<GameEvent> Events = new List<GameEvent>();
        public HashSet<string> Researched = new HashSet<string>(); public string ResearchId = ""; public float ResearchLeft;
        public float[] Price = new float[(int)Res.Count]; public int[] PeakPop = new int[(int)SocialClass.Count];
        public int TaxLevel = 1; public int Mission; public int MissionLoop; public bool Won, Lost; public Weather Weather; public float WeatherLeft = 60, Boom = 1;
        public float IncomeRate, TaxRate, UpkeepRate, TradeRate; public float ShipsSunk; public double TradeTotal;
        // Not saved: rebuilt after loading.
        public Dictionary<int, Building> BuildingIndex = new Dictionary<int, Building>(); public List<Notice> Notices = new List<Notice>(); public int RoadVersion = 1;

        public int NewId() { return NextId++; }
        public float Random() { Rng ^= Rng << 13; Rng ^= Rng >> 17; Rng ^= Rng << 5; return (Rng & 0xFFFFFF) / 16777216f; }
        public int Range(int a, int b) { return a + (int)(Random() * (b - a)); }
        public bool Has(string research) { return Researched.Contains(research); }
        public Building Get(int id) { Building b; return BuildingIndex.TryGetValue(id, out b) ? b : null; }
        public float Pop(SocialClass c) { float s = 0; foreach (var i in Islands) if (i.Owner == Player) s += i.Pop[(int)c]; return s; }
        public float TotalPop { get { float s = 0; foreach (var i in Islands) if (i.Owner == Player) s += i.TotalPop; return s; } }
        public void Notify(string text, int level = 0) { AddNotice(new Notice { Text = text, Level = level }); }
        public void Notify(string text, int level, Vec2 at) { AddNotice(new Notice { Text = text, Level = level, At = at, HasPlace = true }); }
        void AddNotice(Notice n) { Notices.Insert(0, n); if (Notices.Count > 40) Notices.RemoveAt(40); }
    }
}
