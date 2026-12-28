using System;
using System.Collections.Generic;
using System.IO;

namespace EmpireOfIslands.Core
{
    public sealed class SaveInfo { public string File, Name; public DateTime When; public float Time, Population; public double Money; public bool Auto, Campaign; }

    /// <summary>Versioned binary saves: manual slots, autosave and full world state.</summary>
    public sealed class SaveManager
    {
        const int Magic = 0x45494F53, Version = 1; public readonly string Folder;
        public SaveManager(string folder) { Folder = folder; Directory.CreateDirectory(folder); }
        public string PathOf(string slot) { return Path.Combine(Folder, slot + ".eoi"); }
        public bool Exists(string slot) { return File.Exists(PathOf(slot)); }
        public void Delete(string slot) { if (Exists(slot)) File.Delete(PathOf(slot)); }

        public List<SaveInfo> List()
        {
            var l = new List<SaveInfo>(); foreach (var f in Directory.GetFiles(Folder, "*.eoi")) try { using (var r = new BinaryReader(File.OpenRead(f))) { if (r.ReadInt32() != Magic || r.ReadInt32() != Version) continue; l.Add(new SaveInfo { File = Path.GetFileNameWithoutExtension(f), Name = r.ReadString(), Time = r.ReadSingle(), Population = r.ReadSingle(), Money = r.ReadDouble(), Campaign = r.ReadBoolean(), When = File.GetLastWriteTime(f), Auto = Path.GetFileName(f).StartsWith("auto") }); } } catch (IOException) { }
            l.Sort((a, b) => b.When.CompareTo(a.When)); return l;
        }

        /// <summary>Writes to a temporary file first, so a crash never destroys an old save.</summary>
        public void Save(string slot, GameState g) { string p = PathOf(slot), t = p + ".tmp"; using (var w = new BinaryWriter(File.Create(t))) Write(w, g); if (File.Exists(p)) File.Delete(p); File.Move(t, p); }
        public GameState Load(string slot) { using (var r = new BinaryReader(File.OpenRead(PathOf(slot)))) return Read(r); }

        static void Floats(BinaryWriter w, float[] a) { foreach (var v in a) w.Write(v); }
        static void Floats(BinaryReader r, float[] a) { for (int i = 0; i < a.Length; i++) a[i] = r.ReadSingle(); }

        public static void Write(BinaryWriter w, GameState g)
        {
            w.Write(Magic); w.Write(Version); w.Write(g.Options.EmpireName); w.Write(g.Time); w.Write(g.TotalPop); w.Write(g.Money); w.Write(g.Options.Mode == GameMode.Campaign);
            w.Write(g.Options.Difficulty); w.Write(g.Options.Rivals); w.Write(g.Options.Pirates); w.Write(g.Options.Disasters); w.Write(g.Seed); w.Write(g.TimeOfDay); w.Write(g.NextId); w.Write(g.Rng);
            w.Write(g.ResearchId); w.Write(g.ResearchLeft); w.Write(g.Researched.Count); foreach (var s in g.Researched) w.Write(s); Floats(w, g.Price); foreach (int p in g.PeakPop) w.Write(p);
            w.Write(g.TaxLevel); w.Write(g.Mission); w.Write(g.Won); w.Write(g.Lost); w.Write((byte)g.Weather); w.Write(g.WeatherLeft); w.Write(g.Boom); w.Write(g.ShipsSunk); w.Write(g.TradeTotal);
            // The map is regenerated from the seed; only roads and felled trees are stored.
            var W = g.World; for (int i = 0; i < W.Tiles.Length; i += 4) { byte b = 0; for (int k = 0; k < 4; k++) { if (W.Road[i + k]) b |= (byte)(1 << k); if (W.Tree[i + k]) b |= (byte)(16 << k); } w.Write(b); }
            foreach (var i in g.Islands) { w.Write(i.Owner); w.Write(i.Discovered); Floats(w, i.Stock); foreach (var p in i.Policy) w.Write((byte)p); foreach (int l in i.Limit) w.Write(l); Floats(w, i.Supply); Floats(w, i.MadeRate); Floats(w, i.UsedRate); }
            w.Write(g.Buildings.Count); foreach (var b in g.Buildings) { w.Write(b.Id); w.Write(b.DefId); w.Write(b.X); w.Write(b.Z); w.Write(b.Rot); w.Write(b.Owner); w.Write(b.Island); w.Write(b.Progress); w.Write(b.Residents); w.Write(b.Happiness); w.Write(b.Working); w.Write(b.Paused); foreach (int s in b.InStock) w.Write(s); w.Write(b.OutStock + (b.Cart.Active && !b.Cart.Returning ? b.Cart.Amount : 0)); w.Write((byte)b.Class); w.Write(b.Fire); w.Write(b.Sick); w.Write(b.ForestShare); w.Write(b.BuildShip); w.Write(b.BuildLeft); }
            w.Write(g.Ships.Count); foreach (var s in g.Ships) { w.Write(s.Id); w.Write(s.DefId); w.Write(s.Name); w.Write(s.Owner); w.Write(s.Pos.X); w.Write(s.Pos.Z); w.Write(s.Heading); w.Write(s.Hull); for (int k = 0; k < s.SlotRes.Length; k++) { w.Write((byte)s.SlotRes[k]); w.Write(s.SlotAmount[k]); } w.Write(s.RouteId); w.Write(s.Stop); w.Write(s.Wait); w.Write(s.Target); w.Write(s.TargetIsland); w.Write(s.Sails); w.Write(s.Armour); w.Write(s.GunDeck); w.Write(s.Paint); w.Write(s.Docked); w.Write(s.DockIsland); w.Write(s.Life); w.Write(s.Visitor); w.Write(s.Path.Count); foreach (var p in s.Path) { w.Write(p.X); w.Write(p.Z); } }
            w.Write(g.Routes.Count); foreach (var r in g.Routes) { w.Write(r.Id); w.Write(r.Name); w.Write(r.Profit); w.Write(r.Stops.Count); foreach (var s in r.Stops) { w.Write(s.Island); w.Write(s.Orders.Count); foreach (var o in s.Orders) { w.Write((byte)o.Good); w.Write(o.Amount); w.Write(o.Unload); } } }
            w.Write(g.Rivals.Count); foreach (var r in g.Rivals) { w.Write(r.Id); w.Write(r.Name); w.Write(r.Motto); w.Write(r.Wealth); w.Write(r.Population); w.Write(r.Relation); w.Write(r.Greed); w.Write(r.Timer); w.Write(r.Trade); w.Write(r.Alliance); w.Write(r.War); w.Write(r.Home); }
            w.Write(g.Contracts.Count); foreach (var c in g.Contracts) { w.Write(c.Id); w.Write(c.Island); w.Write(c.Amount); w.Write(c.Delivered); w.Write(c.Reward); w.Write((byte)c.Good); w.Write(c.TimeLeft); w.Write(c.Accepted); }
            w.Write(g.Events.Count); foreach (var e in g.Events) { w.Write(e.Kind); w.Write(e.Title); w.Write(e.Text); w.Write(e.TimeLeft); w.Write(e.Island); }
        }

        public static GameState Read(BinaryReader r)
        {
            if (r.ReadInt32() != Magic || r.ReadInt32() != Version) throw new InvalidDataException("This is not a compatible save file."); var g = new GameState(); g.Options.EmpireName = r.ReadString(); g.Time = r.ReadSingle(); r.ReadSingle(); g.Money = r.ReadDouble(); g.Options.Mode = r.ReadBoolean() ? GameMode.Campaign : GameMode.Sandbox;
            g.Options.Difficulty = r.ReadInt32(); g.Options.Rivals = r.ReadInt32(); g.Options.Pirates = r.ReadBoolean(); g.Options.Disasters = r.ReadBoolean(); g.Seed = g.Options.Seed = r.ReadInt32(); World.Generate(g); g.TimeOfDay = r.ReadSingle(); g.NextId = r.ReadInt32(); g.Rng = r.ReadUInt32();
            g.ResearchId = r.ReadString(); g.ResearchLeft = r.ReadSingle(); for (int n = r.ReadInt32(); n > 0; n--) g.Researched.Add(r.ReadString()); Floats(r, g.Price); for (int i = 0; i < g.PeakPop.Length; i++) g.PeakPop[i] = r.ReadInt32();
            g.TaxLevel = r.ReadInt32(); g.Mission = r.ReadInt32(); g.Won = r.ReadBoolean(); g.Lost = r.ReadBoolean(); g.Weather = (Weather)r.ReadByte(); g.WeatherLeft = r.ReadSingle(); g.Boom = r.ReadSingle(); g.ShipsSunk = r.ReadSingle(); g.TradeTotal = r.ReadDouble();
            var W = g.World; for (int i = 0; i < W.Tiles.Length; i += 4) { byte b = r.ReadByte(); for (int k = 0; k < 4; k++) { W.Road[i + k] = (b & (1 << k)) != 0; W.Tree[i + k] = (b & (16 << k)) != 0; } }
            foreach (var i in g.Islands) { i.Owner = r.ReadInt32(); i.Discovered = r.ReadBoolean(); Floats(r, i.Stock); for (int k = 0; k < i.Policy.Length; k++) i.Policy[k] = (TradePolicy)r.ReadByte(); for (int k = 0; k < i.Limit.Length; k++) i.Limit[k] = r.ReadInt32(); Floats(r, i.Supply); Floats(r, i.MadeRate); Floats(r, i.UsedRate); }
            for (int n = r.ReadInt32(); n > 0; n--) { var b = new Building { Id = r.ReadInt32(), DefId = r.ReadString() }; b.Def = Database.ById[b.DefId]; b.X = r.ReadInt32(); b.Z = r.ReadInt32(); b.Rot = r.ReadInt32(); b.Owner = r.ReadInt32(); b.Island = r.ReadInt32(); b.Progress = r.ReadSingle(); b.Residents = r.ReadSingle(); b.Happiness = r.ReadSingle(); b.Working = r.ReadBoolean(); b.Paused = r.ReadBoolean(); b.InStock = new int[b.Def.In.Length]; for (int k = 0; k < b.InStock.Length; k++) b.InStock[k] = r.ReadInt32(); b.OutStock = r.ReadInt32(); b.Class = (SocialClass)r.ReadByte(); b.Fire = r.ReadSingle(); b.Sick = r.ReadSingle(); b.ForestShare = r.ReadSingle(); b.BuildShip = r.ReadString(); b.BuildLeft = r.ReadSingle(); b.Age = 99; g.Buildings.Add(b); g.BuildingIndex[b.Id] = b; for (int q = 0; q < b.D; q++) for (int p = 0; p < b.W; p++) W.Occupant[World.Index(b.X + p, b.Z + q)] = b.Id; if (b.Owner == GameState.Player && b.Is("residence")) g.Islands[b.Island].Pop[(int)b.Class] += b.Residents; }
            for (int n = r.ReadInt32(); n > 0; n--) { var s = new Ship { Id = r.ReadInt32(), DefId = r.ReadString(), Name = r.ReadString(), Owner = r.ReadInt32() }; s.Def = Database.Ship(s.DefId); s.Pos = new Vec2(r.ReadSingle(), r.ReadSingle()); s.Heading = r.ReadSingle(); s.Hull = r.ReadSingle(); s.SlotRes = new Res[s.Def.Slots]; s.SlotAmount = new int[s.Def.Slots]; for (int k = 0; k < s.Def.Slots; k++) { s.SlotRes[k] = (Res)r.ReadByte(); s.SlotAmount[k] = r.ReadInt32(); } s.RouteId = r.ReadInt32(); s.Stop = r.ReadInt32(); s.Wait = r.ReadSingle(); s.Target = r.ReadInt32(); s.TargetIsland = r.ReadInt32(); s.Sails = r.ReadInt32(); s.Armour = r.ReadInt32(); s.GunDeck = r.ReadInt32(); s.Paint = r.ReadInt32(); s.Docked = r.ReadBoolean(); s.DockIsland = r.ReadInt32(); s.Life = r.ReadSingle(); s.Visitor = r.ReadBoolean(); for (int k = r.ReadInt32(); k > 0; k--) s.Path.Add(new Vec2(r.ReadSingle(), r.ReadSingle())); g.Ships.Add(s); }
            for (int n = r.ReadInt32(); n > 0; n--) { var t = new TradeRoute { Id = r.ReadInt32(), Name = r.ReadString(), Profit = r.ReadSingle() }; for (int k = r.ReadInt32(); k > 0; k--) { var s = new RouteStop { Island = r.ReadInt32() }; for (int o = r.ReadInt32(); o > 0; o--) s.Orders.Add(new RouteOrder { Good = (Res)r.ReadByte(), Amount = r.ReadInt32(), Unload = r.ReadBoolean() }); t.Stops.Add(s); } g.Routes.Add(t); }
            for (int n = r.ReadInt32(); n > 0; n--) g.Rivals.Add(new Rival { Id = r.ReadInt32(), Name = r.ReadString(), Motto = r.ReadString(), Wealth = r.ReadSingle(), Population = r.ReadSingle(), Relation = r.ReadSingle(), Greed = r.ReadSingle(), Timer = r.ReadSingle(), Trade = r.ReadBoolean(), Alliance = r.ReadBoolean(), War = r.ReadBoolean(), Home = r.ReadInt32() });
            for (int n = r.ReadInt32(); n > 0; n--) g.Contracts.Add(new Contract { Id = r.ReadInt32(), Island = r.ReadInt32(), Amount = r.ReadInt32(), Delivered = r.ReadInt32(), Reward = r.ReadInt32(), Good = (Res)r.ReadByte(), TimeLeft = r.ReadSingle(), Accepted = r.ReadBoolean() });
            for (int n = r.ReadInt32(); n > 0; n--) g.Events.Add(new GameEvent { Kind = r.ReadString(), Title = r.ReadString(), Text = r.ReadString(), TimeLeft = r.ReadSingle(), Island = r.ReadInt32() }); return g;
        }
    }
}
