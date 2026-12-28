using System;
using System.Collections.Generic;

namespace EmpireOfIslands.Core
{
    /// <summary>Tracks every good on every island: storage, limits and per-minute statistics.</summary>
    public sealed class ResourceManager
    {
        readonly GameState g; float window;
        public ResourceManager(GameState state) { g = state; }

        public bool CanPay(Island isl, int money, Dictionary<Res, int> cost)
        {
            if (g.Money < money) return false;
            foreach (var c in cost) if (isl.Stock[(int)c.Key] < c.Value) return false;
            return true;
        }
        public void Pay(Island isl, int money, Dictionary<Res, int> cost)
        { g.Money -= money; foreach (var c in cost) isl.Stock[(int)c.Key] -= c.Value; }

        public float Add(Island isl, Res r, float amount, bool made = false)
        {
            float room = Math.Max(0, isl.Capacity - isl.Stock[(int)r]), put = Math.Min(room, amount); isl.Stock[(int)r] += put; if (made) isl.Made[(int)r] += put; return put;
        }
        public float Take(Island isl, Res r, float amount, bool used = true)
        { float t = Math.Min(isl.Stock[(int)r], amount); isl.Stock[(int)r] -= t; if (used) isl.Used[(int)r] += t; return t; }

        public void RefreshCapacity()
        {
            foreach (var i in g.Islands) i.Capacity = 0;
            foreach (var b in g.Buildings) if (b.Def.Storage > 0 && b.Owner >= 0) g.Islands[b.Island].Capacity += b.Def.Storage;
            if (g.Has("storage")) foreach (var i in g.Islands) i.Capacity = i.Capacity * 3 / 2;
        }

        public void Tick(float dt)
        {
            window += dt; if (window < 20) return; float k = 60f / window; window = 0;
            foreach (var i in g.Islands) for (int r = 0; r < (int)Res.Count; r++)
            {
                i.MadeRate[r] = i.MadeRate[r] * 0.5f + i.Made[r] * k * 0.5f; i.UsedRate[r] = i.UsedRate[r] * 0.5f + i.Used[r] * k * 0.5f; i.Made[r] = i.Used[r] = 0;
            }
        }
    }
}
