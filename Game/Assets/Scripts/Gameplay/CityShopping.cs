using System;
using System.Collections.Generic;
using UnityEngine;
using G = Echi.Gameplay.Good;

namespace Echi.Gameplay
{
    public sealed partial class CityShopping
    {
        public enum Policy { Market, Subsidy, Public }
        private const int Day = VillageLife.DaySeconds;
        private static readonly G[] Furniture = { G.Table, G.Rug, G.Vase, G.FineVase };
        private static readonly G[] Extras = { G.Cheese, G.Oil, G.Honey, G.Wine };
        private static readonly G[] Products = Array.FindAll((G[])Enum.GetValues(typeof(G)), g => CityGoods.Price(g) > 0);

        [Serializable]
        private sealed class Person
        {
            public int id;
            public double wear, soap, scent, waiting;
            public bool robe, balm, bracelet, shortOfFunds;
            public int[] last = new int[5]; // Bread followed by Extras.
            public long saving, previous;
            [NonSerialized] public int group, home;
            [NonSerialized] public long reserve;
        }

        [Serializable]
        private sealed class Home
        {
            public int key, items, goal;
            public long saving, previous;
        }

        [Serializable]
        private sealed class State
        {
            public Policy policy;
            public int day = 1;
            public long receipts, discounts;
            public List<Person> people = new List<Person>();
            public List<Home> homes = new List<Home>();
            public string[] markets;
        }

        private State state = new State();
        private readonly Dictionary<int, Person> people = new Dictionary<int, Person>();
        private readonly Dictionary<int, Home> homes = new Dictionary<int, Home>();
        private readonly Dictionary<G, VillageMarket> markets = new Dictionary<G, VillageMarket>();
        public Policy Clothing { get => state.policy; set => state.policy = value; }
        public long Discounts => state.discounts;
        public long Receipts => state.receipts;

        public CityShopping()
        {
            foreach (var g in Products) markets.Add(g, new VillageMarket(CityGoods.Price(g)));
        }

        internal void Sync(IReadOnlyList<WorkerController> residents, VillageHouseholds families)
        {
            var living = new HashSet<int>();
            foreach (var worker in residents)
            {
                var r = worker.Routine;
                int id = r.EconomyId;
                living.Add(id);
                if (!people.TryGetValue(id, out var p))
                {
                    people.Add(id, p = new Person { id = id });
                    state.people.Add(p);
                }
                p.group = r.IsChild ? 0 : r.Retired ? 1 : 2;
                p.home = families.Home(id);
                if (!homes.ContainsKey(p.home))
                {
                    var h = new Home { key = p.home };
                    homes.Add(h.key, h);
                    state.homes.Add(h);
                }
            }
            state.people.RemoveAll(p => !living.Contains(p.id) && people.Remove(p.id));
        }

        internal void Advance(double seconds)
        {
            foreach (var p in state.people)
            {
                p.waiting += Math.Max(0, seconds - p.wear);
                p.wear = Math.Max(0, p.wear - seconds);
                p.soap = Math.Max(0, p.soap - seconds);
                p.scent = Math.Max(0, p.scent - seconds);
            }
        }

        internal void CloseDay(bool open, VillageCrafts stock)
        {
            state.day++;
            foreach (var g in Products) markets[g].CloseDay(open, stock.Count(g));
        }

        public double WearRemaining(int id) => people.TryGetValue(id, out var p) ? p.wear : 0;
        internal bool HadExtra(int id) => Array.IndexOf(people[id].last, state.day) >= 0;
        internal void RecordBread(int id) => people[id].last[0] = state.day;
        internal long Spendable(int id, long funds) => Math.Max(0, funds - people[id].reserve);

        private static long Due(Policy policy, Season season, long price, long funds)
        {
            if (season < Season.Autumn || policy == Policy.Market) return price;
            if (policy == Policy.Public) return 0;
            return Math.Min(price, Math.Max(funds, price - price / 2));
        }

        private static int Compare(Person a, Person b)
        {
            int order = a.group.CompareTo(b.group);
            if (order == 0) order = b.waiting.CompareTo(a.waiting);
            return order != 0 ? order : a.id.CompareTo(b.id);
        }

        private bool Buy(VillageEconomy e, VillageTreasury treasury, Person p, G g, long funds,
            bool household = false, long? reduced = null)
        {
            var market = markets[g];
            long due = reduced ?? market.PriceCents;
            return market.TryBuy(p.id, funds >= due ? market.PriceCents : 0, e.Crafts.Count(g), price =>
            {
                if (due > long.MaxValue - treasury.BalanceCents) return false;
                if (due > 0)
                {
                    if (!(household ? e.Families.Furnish(p.home, due) : e.Families.TrySpend(p.id, due))) return false;
                    treasury.TryCredit(due, "Mercato · " + CityGoods.Name(g));
                }
                e.Crafts.Take(g);
                if (g == G.Tunic)
                {
                    state.receipts += due;
                    state.discounts += price - due;
                }
                return true;
            });
        }

        // Only earmark new income. Repeated visits to the stall must not grow the savings.
        private static void SaveFor(long funds, ref long saving, long previous)
        {
            long increase = Math.Max(0, funds - previous);
            saving = Math.Min(saving, funds);
            saving += Math.Min(funds - saving, increase / 2);
        }

        internal void Serve(VillageEconomy e, VillageTreasury treasury, Season season, bool tailoring, bool foodSafe)
        {
            state.people.Sort(Compare);
            long price = markets[G.Tunic].PriceCents;
            bool clothing = tailoring || e.Crafts.Count(G.Tunic) > 0;
            var protectedHomes = new HashSet<int>();
            foreach (var p in state.people)
            {
                p.reserve = 0;
                if (p.wear > 0 || !clothing && e.Crafts.Count(G.Robe) == 0) continue;
                long funds = e.Families.Available(p.id);
                long due = Due(Clothing, season, price, funds);
                bool robe = p.group == 2 && e.Crafts.Count(G.Robe) > 0 && funds >= markets[G.Robe].PriceCents;
                if (robe ? Buy(e, treasury, p, G.Robe, funds) : Buy(e, treasury, p, G.Tunic, funds, false, due))
                {
                    p.shortOfFunds = false;
                    p.wear = Day * 8;
                    p.waiting = 0;
                    p.robe = robe;
                }
                else
                {
                    p.shortOfFunds = funds < due;
                    p.reserve = Math.Min(funds, due);
                    if (p.group != 2 && due > 0) protectedHomes.Add(p.home);
                }
            }

            // Shared purchases follow clothing and precede individual discretionary spending.
            var visited = new HashSet<int>();
            foreach (var p in state.people)
            {
                if (!visited.Add(p.home) || protectedHomes.Contains(p.home)) continue;
                var home = homes[p.home];
                long budget = p.home > 0 ? e.Families.HomeBalance(p.home) : Spendable(p.id, e.Families.Available(p.id));
                for (int i = 0; i < Furniture.Length; i++)
                {
                    var g = Furniture[i];
                    if ((home.items & (1 << i)) != 0 || !e.Crafts.Started(g)) continue;
                    if (home.goal != 0 && home.goal != i + 1) continue;
                    if (e.Crafts.Count(g) == 0 && home.goal == 0)
                    {
                        Buy(e, treasury, p, g, budget, true);
                        continue;
                    }
                    if (Buy(e, treasury, p, g, budget, true))
                    {
                        home.items |= 1 << i;
                        home.goal = 0;
                        home.saving = 0;
                    }
                    else
                    {
                        home.goal = i + 1;
                        SaveFor(budget, ref home.saving, home.previous);
                    }
                    break;
                }
            }

            foreach (var p in state.people)
            {
                var home = homes[p.home];
                if (protectedHomes.Contains(p.home) && p.group != 2)
                {
                    p.reserve = e.Families.Available(p.id);
                    continue;
                }
                if (p.home < 0 || p.group != 2) p.reserve += Math.Min(home.saving, e.Families.Available(p.id) - p.reserve);
                long Funds() => Spendable(p.id, e.Families.Available(p.id));
                if (!p.bracelet && p.group == 2 && (p.home > 0 || home.goal == 0) && e.Crafts.Started(G.Bracelet))
                {
                    if (Buy(e, treasury, p, G.Bracelet, Funds())) { p.bracelet = true; p.saving = 0; }
                    else
                    {
                        SaveFor(Funds(), ref p.saving, p.previous);
                        p.reserve += p.saving;
                    }
                }
                else p.saving = 0;
                if (p.soap <= 0 && e.Crafts.Started(G.Soap) && Buy(e, treasury, p, G.Soap, Funds())) p.soap = Day * 2;
                if (p.scent <= 0)
                {
                    foreach (var g in Scents)
                        if (e.Crafts.Started(g) && Buy(e, treasury, p, g, Funds()))
                        {
                            p.scent = Day;
                            p.balm = g == G.Balm;
                            break;
                        }
                }
                if (!foodSafe || HadExtra(p.id) || e.Market.AlreadyBought(p.id)) continue;
                long funds = Funds();
                int best = e.AvailableBread > 0 && e.Market.PriceCents <= funds ? 0 : -1;
                long cheapest = e.Market.PriceCents;
                for (int i = 1; i <= Extras.Length; i++)
                {
                    var g = Extras[i - 1];
                    if (g == G.Wine && p.group == 0 || !e.Crafts.Started(g)) continue;
                    long cost = markets[g].PriceCents;
                    if (cost > funds || e.Crafts.Count(g) == 0)
                    {
                        if (best < 0) Buy(e, treasury, p, g, funds);
                        continue;
                    }
                    if (best >= 0 && (p.last[i] > p.last[best] ||
                        p.last[i] == p.last[best] && cost >= cheapest)) continue;
                    best = i;
                    cheapest = cost;
                }
                if (best > 0 && Buy(e, treasury, p, Extras[best - 1], funds)) p.last[best] = state.day;
            }
        }

        internal void EndService(VillageHouseholds families)
        {
            foreach (var p in state.people)
            {
                p.previous = families.Available(p.id);
                homes[p.home].previous = families.HomeBalance(p.home);
            }
        }

        private static readonly G[] Scents = { G.Balm, G.Perfume };

        public string ExportJson()
        {
            state.markets = Array.ConvertAll(Products, g => markets[g].ExportJson());
            return JsonUtility.ToJson(state);
        }

        public bool TryRestore(string json)
        {
            State saved;
            try { saved = string.IsNullOrEmpty(json) ? new State { markets = new string[Products.Length] } :
                JsonUtility.FromJson<State>(json); }
            catch (ArgumentException) { return false; }
            if (saved == null || !string.IsNullOrEmpty(json) && !SnapshotTimes.Match(json, JsonUtility.ToJson(saved)) ||
                saved.markets?.Length != Products.Length || saved.people == null || saved.homes == null ||
                (uint)saved.policy > 2 || saved.day <= 0 || saved.receipts < 0 || saved.discounts < 0) return false;
            var ids = new HashSet<int>();
            foreach (var p in saved.people)
                if (p == null || p.id <= 0 || !ids.Add(p.id) || !(p.wear >= 0 && p.wear <= Day * 8) ||
                    !(p.soap >= 0 && p.soap <= Day * 2) || !(p.scent >= 0 && p.scent <= Day) ||
                    !(p.waiting >= 0 && p.waiting < double.MaxValue) || p.saving < 0 || p.previous < 0 ||
                    p.last?.Length != 5 || Array.Exists(p.last, n => n < 0 || n > saved.day)) return false;
            ids.Clear();
            foreach (var h in saved.homes)
                if (h == null || h.key == 0 || !ids.Add(h.key) || h.saving < 0 || h.previous < 0 || (uint)h.goal > Furniture.Length || (uint)h.items >= 16) return false;
            var restored = Array.ConvertAll(Products, g => new VillageMarket(CityGoods.Price(g)));
            for (int i = 0; i < Products.Length; i++)
                if (!restored[i].TryRestore(saved.markets[i])) return false;
            for (int i = 0; i < Products.Length; i++) markets[Products[i]] = restored[i];
            state = saved;
            people.Clear();
            homes.Clear();
            foreach (var p in saved.people) people.Add(p.id, p);
            foreach (var h in saved.homes) homes.Add(h.key, h);
            draft = Clothing;
            return true;
        }
    }
}
