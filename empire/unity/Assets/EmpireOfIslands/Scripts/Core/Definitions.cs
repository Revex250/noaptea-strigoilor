using System;
using System.Collections.Generic;

namespace EmpireOfIslands.Core
{
    /// <summary>Every good that can be stored, traded or consumed.</summary>
    public enum Res
    {
        Wood, Timber, Fish, Wool, Fabric, Clothes, Wheat, Flour, Bread, Clay, Bricks, IronOre, Coal,
        Iron, Tools, Grapes, Wine, SugarCane, Sugar, Furniture, Cannons, Count
    }

    public enum SocialClass { Smallholder, Labourer, Craftsfolk, Scholar, Magnate, Count }
    public enum Category { Homes, Farms, Industry, Public, Harbour, Ornaments }
    public enum Service { None, Market, Chapel, School, Tavern, Infirmary, Theatre, Exchange, FireWatch, Constables, Academy }
    public enum Site { Land, Coast, Mountain, Forest }
    public enum Terrain : byte { Water, Beach, Grass, Mountain, River }
    public enum Weather { Clear, Cloudy, Rain, Storm, Fog }

    [Flags] public enum Fertility { None = 0, Wheat = 1, Grapes = 2, Sugar = 4, Clay = 8, Iron = 16, Coal = 32 }

    public sealed class Need
    {
        public Res Good; public float PerMinute;
        public Need(Res good, float perMinute) { Good = good; PerMinute = perMinute; }
    }

    public sealed class ClassDef
    {
        public string Name, Plural; public int PerHouse; public float Tax;
        public Need[] Goods; public Service[] Services;
        public int UpgradeMoney; public Dictionary<Res, int> UpgradeCost;
    }

    /// <summary>Static, data-driven description of a building.</summary>
    public sealed class BuildingDef
    {
        public string Id, Name, Text;
        public Category Category;
        public int W = 2, D = 2, Money;
        public Dictionary<Res, int> Cost = new Dictionary<Res, int>();
        public float Upkeep;
        public SocialClass Labour; public int Workers;
        public Res[] In = new Res[0]; public Res Out = Res.Count; public float Cycle;
        public Service Service; public float Radius;
        public Site Site = Site.Land; public Fertility Needs;
        public SocialClass UnlockClass; public int UnlockCount;
        public string Research = "";
        public int Storage; public float Beauty; public int Defence;
        public bool NeedsRoad = true;
        public bool Produces { get { return Out != Res.Count; } }
    }

    public sealed class ShipDef
    {
        public string Id, Name, Text; public int Money; public Dictionary<Res, int> Cost;
        public float Speed, BuildTime, Upkeep; public int Slots, SlotSize, Hull, Guns; public string Research = "";
        public bool War { get { return Guns >= 8; } }
    }

    public sealed class ResearchDef
    {
        public string Id, Name, Text, Requires; public int Money; public float Seconds;
        public ResearchDef(string id, string name, string text, int money, float seconds, string requires = "")
        { Id = id; Name = name; Text = text; Money = money; Seconds = seconds; Requires = requires; }
    }

    /// <summary>All balancing data lives here, so designers can tune the game in one file.</summary>
    public static class Database
    {
        public static readonly string[] ResNames =
        {
            "Wood", "Timber", "Fish", "Wool", "Fabric", "Clothes", "Wheat", "Flour", "Bread", "Clay", "Bricks",
            "Iron ore", "Coal", "Iron", "Tools", "Grapes", "Wine", "Sugar cane", "Sugar", "Furniture", "Cannons"
        };

        public static readonly float[] BasePrice =
        { 6, 14, 9, 10, 22, 40, 9, 17, 28, 7, 18, 14, 13, 38, 62, 13, 46, 14, 42, 88, 150 };

        public static readonly ClassDef[] Classes =
        {
            new ClassDef { Name = "Smallholder", Plural = "Smallholders", PerHouse = 10, Tax = 0.95f,
                Goods = new[] { new Need(Res.Fish, 0.020f), new Need(Res.Clothes, 0.008f) },
                Services = new[] { Service.Market }, UpgradeMoney = 80, UpgradeCost = Cost(Res.Timber, 2, Res.Bricks, 3) },
            new ClassDef { Name = "Labourer", Plural = "Labourers", PerHouse = 20, Tax = 1.35f,
                Goods = new[] { new Need(Res.Fish, 0.016f), new Need(Res.Clothes, 0.009f), new Need(Res.Bread, 0.018f) },
                Services = new[] { Service.Market, Service.Chapel, Service.Tavern }, UpgradeMoney = 220, UpgradeCost = Cost(Res.Bricks, 6, Res.Tools, 1) },
            new ClassDef { Name = "Craftsperson", Plural = "Craftsfolk", PerHouse = 30, Tax = 1.90f,
                Goods = new[] { new Need(Res.Bread, 0.019f), new Need(Res.Clothes, 0.010f), new Need(Res.Tools, 0.005f), new Need(Res.Wine, 0.007f) },
                Services = new[] { Service.Market, Service.Chapel, Service.School }, UpgradeMoney = 500, UpgradeCost = Cost(Res.Bricks, 8, Res.Iron, 4) },
            new ClassDef { Name = "Scholar", Plural = "Scholars", PerHouse = 40, Tax = 2.70f,
                Goods = new[] { new Need(Res.Bread, 0.019f), new Need(Res.Tools, 0.006f), new Need(Res.Sugar, 0.010f), new Need(Res.Furniture, 0.004f) },
                Services = new[] { Service.School, Service.Infirmary, Service.Theatre }, UpgradeMoney = 1200, UpgradeCost = Cost(Res.Bricks, 10, Res.Iron, 6, Res.Furniture, 4) },
            new ClassDef { Name = "Magnate", Plural = "Magnates", PerHouse = 50, Tax = 4.00f,
                Goods = new[] { new Need(Res.Bread, 0.018f), new Need(Res.Wine, 0.011f), new Need(Res.Sugar, 0.011f), new Need(Res.Furniture, 0.006f) },
                Services = new[] { Service.Infirmary, Service.Theatre, Service.Exchange } }
        };

        public static readonly List<BuildingDef> Buildings = new List<BuildingDef>();
        public static readonly Dictionary<string, BuildingDef> ById = new Dictionary<string, BuildingDef>();
        public static readonly List<ShipDef> Ships = new List<ShipDef>();
        public static readonly List<ResearchDef> Research = new List<ResearchDef>();

        public static Dictionary<Res, int> Cost(params object[] p)
        {
            var d = new Dictionary<Res, int>();
            for (int i = 0; i + 1 < p.Length; i += 2) d[(Res)p[i]] = (int)p[i + 1];
            return d;
        }

        static BuildingDef Add(BuildingDef b) { Buildings.Add(b); ById[b.Id] = b; return b; }

        static void Make(string id, string name, Category cat, int size, int money, Dictionary<Res, int> cost, float upkeep,
            SocialClass labour, int workers, Res[] input, Res output, float cycle, SocialClass uc, int un, string text,
            Site site = Site.Land, Fertility fert = Fertility.None)
        {
            Add(new BuildingDef { Id = id, Name = name, Category = cat, W = size, D = size, Money = money, Cost = cost, Upkeep = upkeep,
                Labour = labour, Workers = workers, In = input, Out = output, Cycle = cycle, UnlockClass = uc, UnlockCount = un, Text = text, Site = site, Needs = fert });
        }

        static void Public(string id, string name, int size, int money, Dictionary<Res, int> cost, float upkeep, Service s, float radius, SocialClass uc, int un, string text)
        {
            Add(new BuildingDef { Id = id, Name = name, Category = Category.Public, W = size, D = size, Money = money, Cost = cost, Upkeep = upkeep,
                Service = s, Radius = radius, UnlockClass = uc, UnlockCount = un, Text = text });
        }

        static void Ornament(string id, string name, int size, int money, float beauty, string text)
        { Add(new BuildingDef { Id = id, Name = name, Category = Category.Ornaments, W = size, D = size, Money = money, Beauty = beauty, NeedsRoad = false, Text = text }); }

        static Database()
        {
            const SocialClass S = SocialClass.Smallholder, L = SocialClass.Labourer, C = SocialClass.Craftsfolk, E = SocialClass.Scholar;
            Res[] none = new Res[0];
            Add(new BuildingDef { Id = "residence", Name = "Residence", Category = Category.Homes, Money = 40, Cost = Cost(Res.Timber, 2),
                Text = "Home for smallholders. Upgrade it when every need is met." });

            Make("fishery", "Fishing wharf", Category.Farms, 3, 150, Cost(Res.Timber, 4), 14, S, 12, none, Res.Fish, 13, S, 0, "Lands fresh fish. Must stand on the shore.", Site.Coast);
            Make("sheepfarm", "Sheep pasture", Category.Farms, 4, 180, Cost(Res.Timber, 4), 10, S, 10, none, Res.Wool, 18, S, 40, "Raises sheep for wool.");
            Make("wheatfarm", "Wheat farm", Category.Farms, 4, 260, Cost(Res.Timber, 6), 14, S, 15, none, Res.Wheat, 14, L, 1, "Grows wheat for flour.", Site.Land, Fertility.Wheat);
            Make("vineyard", "Vineyard", Category.Farms, 4, 700, Cost(Res.Timber, 8, Res.Bricks, 6), 24, L, 20, none, Res.Grapes, 20, C, 1, "Grows grapes for wine.", Site.Land, Fertility.Grapes);
            Make("canefield", "Cane field", Category.Farms, 4, 800, Cost(Res.Timber, 10, Res.Bricks, 6), 24, L, 20, none, Res.SugarCane, 16, C, 90, "Grows sugar cane on warm islands.", Site.Land, Fertility.Sugar);

            Make("lumberjack", "Woodcutter", Category.Industry, 2, 90, Cost(), 5, S, 5, none, Res.Wood, 9, S, 0, "Fells trees. Works best deep in a forest.", Site.Forest);
            Make("sawmill", "Sawmill", Category.Industry, 3, 140, Cost(), 8, S, 10, new[] { Res.Wood }, Res.Timber, 9, S, 0, "Cuts wood into building timber.");
            Make("weaver", "Weaving shed", Category.Industry, 2, 260, Cost(Res.Timber, 6), 12, S, 12, new[] { Res.Wool }, Res.Fabric, 18, S, 40, "Weaves wool into fabric.");
            Make("tailor", "Tailor", Category.Industry, 2, 320, Cost(Res.Timber, 6), 14, S, 12, new[] { Res.Fabric }, Res.Clothes, 18, S, 40, "Sews clothes from fabric.");
            Make("claypit", "Clay pit", Category.Industry, 3, 220, Cost(Res.Timber, 6), 9, S, 12, none, Res.Clay, 11, S, 80, "Digs clay for bricks.", Site.Land, Fertility.Clay);
            Make("brickworks", "Brickworks", Category.Industry, 3, 340, Cost(Res.Timber, 8), 13, S, 15, new[] { Res.Clay }, Res.Bricks, 11, S, 80, "Fires clay into bricks.");
            Make("windmill", "Windmill", Category.Industry, 2, 420, Cost(Res.Timber, 8, Res.Bricks, 4), 16, L, 10, new[] { Res.Wheat }, Res.Flour, 14, L, 1, "Grinds wheat into flour.");
            Make("bakery", "Bakery", Category.Industry, 2, 480, Cost(Res.Timber, 6, Res.Bricks, 6), 18, L, 12, new[] { Res.Flour }, Res.Bread, 14, L, 1, "Bakes the daily bread.");
            Make("ironmine", "Iron mine", Category.Industry, 3, 900, Cost(Res.Timber, 12, Res.Bricks, 8), 26, L, 25, none, Res.IronOre, 14, L, 120, "Digs iron ore. Build next to a mountain.", Site.Mountain, Fertility.Iron);
            Make("coalmine", "Coal mine", Category.Industry, 3, 900, Cost(Res.Timber, 12, Res.Bricks, 8), 26, L, 25, none, Res.Coal, 14, L, 120, "Digs coal. Build next to a mountain.", Site.Mountain, Fertility.Coal);
            Make("foundry", "Iron foundry", Category.Industry, 4, 1400, Cost(Res.Timber, 14, Res.Bricks, 18), 42, L, 35, new[] { Res.IronOre, Res.Coal }, Res.Iron, 14, L, 120, "Smelts ore with coal into iron.");
            Make("toolworks", "Tool works", Category.Industry, 3, 1300, Cost(Res.Timber, 10, Res.Bricks, 14), 34, L, 25, new[] { Res.Iron }, Res.Tools, 18, L, 140, "Forges tools for craftsfolk and builders.");
            Make("winery", "Winery", Category.Industry, 3, 1100, Cost(Res.Timber, 12, Res.Bricks, 10), 28, C, 15, new[] { Res.Grapes }, Res.Wine, 20, C, 1, "Presses and ages wine.");
            Make("sugarmill", "Sugar mill", Category.Industry, 3, 1500, Cost(Res.Timber, 10, Res.Bricks, 14, Res.Iron, 4), 32, C, 20, new[] { Res.SugarCane }, Res.Sugar, 16, C, 90, "Refines cane into sugar.");
            Make("furniture", "Cabinet maker", Category.Industry, 3, 1700, Cost(Res.Bricks, 14, Res.Iron, 6), 36, C, 25, new[] { Res.Timber, Res.Tools }, Res.Furniture, 26, C, 120, "Fine furniture from timber and tools.");
            Make("gunfoundry", "Gun foundry", Category.Industry, 4, 2200, Cost(Res.Bricks, 20, Res.Iron, 10), 48, C, 30, new[] { Res.Iron, Res.Coal }, Res.Cannons, 30, C, 60, "Casts cannons for warships and batteries.");

            Public("market", "Market square", 4, 300, Cost(Res.Timber, 8), 14, Service.Market, 16, S, 0, "Every simple household needs one nearby.");
            Public("tavern", "Tavern", 2, 380, Cost(Res.Timber, 8, Res.Bricks, 4), 16, Service.Tavern, 15, L, 1, "Entertainment for labourers.");
            Public("chapel", "Church", 4, 900, Cost(Res.Timber, 10, Res.Bricks, 16), 22, Service.Chapel, 19, L, 40, "Spiritual heart of the quarter.");
            Public("school", "School", 3, 1100, Cost(Res.Timber, 10, Res.Bricks, 18), 30, Service.School, 18, L, 150, "Educates craftsfolk and scholars.");
            Public("firehouse", "Fire station", 3, 450, Cost(Res.Timber, 8, Res.Bricks, 6), 20, Service.FireWatch, 18, S, 100, "Puts out fires in its district.");
            Public("constables", "Police station", 3, 600, Cost(Res.Timber, 6, Res.Bricks, 10), 24, Service.Constables, 19, L, 80, "Keeps crime and riots in check.");
            Public("infirmary", "Hospital", 4, 1600, Cost(Res.Bricks, 24, Res.Tools, 4), 44, Service.Infirmary, 21, C, 60, "Heals epidemics and pleases scholars.");
            Public("theatre", "Theatre", 4, 2600, Cost(Res.Bricks, 30, Res.Iron, 8), 56, Service.Theatre, 22, C, 240, "Grand entertainment.");
            Public("exchange", "Stock exchange", 4, 4500, Cost(Res.Bricks, 36, Res.Iron, 16, Res.Furniture, 8), 80, Service.Exchange, 24, E, 240, "Where magnates make their deals.");
            Public("academy", "Academy", 4, 1800, Cost(Res.Bricks, 22, Res.Tools, 4), 48, Service.Academy, 0, C, 30, "Needed for research. More academies work faster.");

            Add(new BuildingDef { Id = "harbour", Name = "Harbour", Category = Category.Harbour, W = 4, D = 4, Money = 1500, Cost = Cost(Res.Timber, 20), Upkeep = 10, Site = Site.Coast, Storage = 60, Text = "Stores goods and welcomes ships. One per island." });
            Add(new BuildingDef { Id = "warehouse", Name = "Warehouse", Category = Category.Harbour, W = 3, D = 3, Money = 300, Cost = Cost(Res.Timber, 10), Upkeep = 8, Storage = 40, Text = "Adds 40 storage and shortens cart trips." });
            Add(new BuildingDef { Id = "shipyard", Name = "Shipyard", Category = Category.Harbour, W = 4, D = 4, Money = 1200, Cost = Cost(Res.Timber, 24, Res.Bricks, 6), Upkeep = 30, Labour = L, Workers = 20, Site = Site.Coast, UnlockClass = L, UnlockCount = 30, Text = "Builds and refits ships." });
            Add(new BuildingDef { Id = "battery", Name = "Coastal battery", Category = Category.Harbour, W = 3, D = 3, Money = 900, Cost = Cost(Res.Bricks, 16, Res.Cannons, 4), Upkeep = 26, Site = Site.Coast, Defence = 14, UnlockClass = C, UnlockCount = 60, Text = "Fires on hostile ships in range." });

            Ornament("tree", "Plane tree", 1, 10, 1, "A shady tree."); Ornament("flowers", "Flower bed", 1, 15, 1.5f, "Tulips and roses.");
            Ornament("lamp", "Street lamp", 1, 20, 1, "Lights the evening."); Ornament("statue", "Statue", 2, 260, 6, "The founder, in bronze.");
            Ornament("fountain", "Fountain", 2, 320, 7, "Playful water."); Ornament("park", "Park", 4, 500, 14, "Lawns, benches and a pavilion.");

            Ships.Add(new ShipDef { Id = "sloop", Name = "Trading sloop", Money = 700, Cost = Cost(Res.Timber, 16), Speed = 3.6f, BuildTime = 30, Upkeep = 8, Slots = 2, SlotSize = 20, Hull = 60, Guns = 2, Text = "Fast little trader." });
            Ships.Add(new ShipDef { Id = "barque", Name = "Cargo barque", Money = 1800, Cost = Cost(Res.Timber, 30, Res.Fabric, 8), Speed = 2.7f, BuildTime = 55, Upkeep = 18, Slots = 4, SlotSize = 30, Hull = 120, Guns = 4, Text = "Slow, but carries a whole village." });
            Ships.Add(new ShipDef { Id = "clipper", Name = "Clipper", Money = 3400, Cost = Cost(Res.Timber, 36, Res.Fabric, 16, Res.Iron, 4), Speed = 5.0f, BuildTime = 70, Upkeep = 26, Slots = 3, SlotSize = 30, Hull = 110, Guns = 4, Research = "hulls", Text = "The fastest sails on the ocean." });
            Ships.Add(new ShipDef { Id = "gunboat", Name = "Gun brig", Money = 2400, Cost = Cost(Res.Timber, 26, Res.Fabric, 8, Res.Cannons, 4), Speed = 3.4f, BuildTime = 60, Upkeep = 28, Slots = 1, SlotSize = 20, Hull = 180, Guns = 10, Text = "A nimble escort." });
            Ships.Add(new ShipDef { Id = "frigate", Name = "Frigate", Money = 5200, Cost = Cost(Res.Timber, 44, Res.Fabric, 14, Res.Cannons, 10), Speed = 3.2f, BuildTime = 100, Upkeep = 55, Slots = 1, SlotSize = 20, Hull = 380, Guns = 24, Research = "gunnery", Text = "Rules the waves." });

            Research.Add(new ResearchDef("rotation", "Crop rotation", "Farms produce 20% more.", 900, 90));
            Research.Add(new ResearchDef("steam", "Steam engines", "Industry produces 20% more.", 2600, 150, "rotation"));
            Research.Add(new ResearchDef("roads", "Paved roads", "Carts travel 40% faster.", 700, 70));
            Research.Add(new ResearchDef("storage", "Cranes", "Every storage building holds 50% more.", 1200, 90, "roads"));
            Research.Add(new ResearchDef("medicine", "Public hygiene", "Epidemics are rarer and shorter.", 1500, 110));
            Research.Add(new ResearchDef("pumps", "Fire pumps", "Fires are put out twice as fast.", 1100, 90));
            Research.Add(new ResearchDef("hulls", "Streamlined hulls", "Ships sail 15% faster. Unlocks the clipper.", 1800, 120));
            Research.Add(new ResearchDef("gunnery", "Naval gunnery", "Guns do 25% more damage. Unlocks the frigate.", 2400, 140, "hulls"));
            Research.Add(new ResearchDef("bookkeeping", "Double-entry books", "Building upkeep falls by 15%.", 2200, 130));
            Research.Add(new ResearchDef("charters", "Trade charters", "Better prices when buying and selling.", 2000, 120, "bookkeeping"));
        }

        public static ShipDef Ship(string id) { return Ships.Find(s => s.Id == id); }
        public static ClassDef Class(SocialClass c) { return Classes[(int)c]; }
        public static string ServiceName(Service s)
        {
            var b = Buildings.Find(x => x.Service == s && s != Service.None);
            return b == null ? "" : b.Name;
        }
    }
}
