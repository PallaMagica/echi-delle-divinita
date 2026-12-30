using System;
using System.Collections.Generic;
using UnityEngine;
using B = Echi.Gameplay.VillageBuilding;
using G = Echi.Gameplay.Good;

namespace Echi.Gameplay
{
    public sealed partial class VillageCrafts
    {
        private const int Day = VillageLife.DaySeconds, Capacity = 60;
        private const int Sites = (int)B.Jeweller - (int)B.Sheepfold + 1;
        private const int Goods = (int)G.Robe + 1;

        private sealed class Recipe
        {
            public readonly B site;
            public readonly G product;
            public readonly int amount, seconds;
            public int recovery, wood;
            public bool copper, ingot;
            public readonly G[] inputs;
            public int Id => (int)product + 1;

            public Recipe(B kind, G output, int units, int duration, params G[] ingredients)
            {
                site = kind;
                product = output;
                amount = units;
                seconds = duration;
                inputs = ingredients;
            }
        }

        // Adjacent repeated inputs indicate quantities. Table order breaks priority ties.
        private static readonly Recipe[] Recipes =
        {
            new(B.Sheepfold, G.Wool, 2, 8) { recovery = 24 },
            new(B.Sheepfold, G.Milk, 2, 6) { recovery = 32 },
            new(B.Weaver, G.Cloth, 1, 10, G.Wool, G.Wool),
            new(B.Weaver, G.Rug, 1, 20, G.Cloth, G.Cloth),
            new(B.Tailor, G.Tunic, 1, 12, G.Cloth),
            new(B.Tailor, G.Robe, 1, 24, G.Cloth, G.Cloth, G.Ornament),
            new(B.Dairy, G.Cheese, 2, 12, G.Milk, G.Milk),
            new(B.OliveGrove, G.Olives, 4, 12) { recovery = 16 },
            new(B.OilPress, G.Oil, 2, 12, G.Olives, G.Olives, G.Olives, G.Olives),
            new(B.Vineyard, G.Grapes, 4, 12) { recovery = 16 },
            new(B.Winery, G.Wine, 2, 16, G.Grapes, G.Grapes, G.Grapes, G.Grapes),
            new(B.Apiary, G.Honey, 2, 12) { recovery = 30 },
            new(B.ClayPit, G.Clay, 2, 12),
            new(B.HerbGarden, G.Herbs, 2, 12),
            new(B.Carpenter, G.Table, 1, 16) { wood = 2 },
            new(B.Pottery, G.Vase, 1, 16, G.Clay, G.Clay) { wood = 1 },
            new(B.Pottery, G.FineVase, 1, 24, G.Vase) { wood = 1, copper = true },
            new(B.SoapWorks, G.Soap, 2, 12, G.Oil, G.Ash),
            new(B.Perfumer, G.Perfume, 1, 16, G.Oil, G.Herbs, G.Herbs),
            new(B.Perfumer, G.Balm, 1, 16, G.Oil, G.Wax, G.Herbs),
            new(B.Jeweller, G.Bracelet, 1, 20) { ingot = true },
            new(B.Jeweller, G.Ornament, 2, 16) { ingot = true }
        };

        [Serializable]
        private sealed class Item
        {
            public int count, lost, limit = 12, priority = 1;
            public double recovery, labor;
            public List<double> life = new();
        }

        [Serializable]
        private sealed class Site
        {
            public int active, output;
            public double progress, life, growth;
            public bool planted;
        }

        [Serializable]
        private sealed class State
        {
            public int version;
            public Item[] items;
            public Site[] sites;
            public int cargo, next, wood, cloth, oil, copper, ingots;
            public double cargoLife, fermentation;
            public bool vat, granary;
            public Season season;

            public State() { }

            public State(int format)
            {
                version = format;
                items = new Item[Goods];
                sites = new Site[Sites];
                for (int i = 0; i < Goods; i++) items[i] = new Item();
                for (int i = 0; i < Sites; i++) sites[i] = new Site();
            }
        }

        private State data = new(1);
        private static int Index(B kind) => (int)kind - (int)B.Sheepfold;
        private Item Stock(G good) => data.items[(int)good];
        private Site Workshop(B kind) => data.sites[Index(kind)];
        private static Recipe Find(int id)
        {
            foreach (var r in Recipes) if (r.Id == id) return r;
            return null;
        }

        private static int Lifetime(G good) => good switch
        {
            G.Milk => 120, G.Cheese => 480, G.Olives or G.Grapes => Day, _ => 0
        };

        internal bool Started(G good) => Stock(good).labor > 0 || Count(good) > 0;
        public int Count(G good) => Stock(good).count;
        public double OldestCheeseSeconds => Count(G.Cheese) == 0 ? 0 : Stock(G.Cheese).life[0];
        public bool HasCargo => data.cargo != 0;
        // Recipe.Id stores the product index plus one, even across a save/load.
        internal G? CargoProduct => HasCargo ? (G)(data.cargo - 1) : null;

        public void AddAsh()
        {
            if (Count(G.Ash) < Stock(G.Ash).limit) Stock(G.Ash).count++;
        }

        public bool Take(G good)
        {
            var item = Stock(good);
            if (item.count == 0) return false;
            item.count--;
            if (item.life.Count > 0) item.life.RemoveAt(0);
            return true;
        }

        private static bool Crop(B kind) => kind == B.OliveGrove || kind == B.Vineyard;
        private bool InSeason(B kind) => kind switch
        {
            B.OliveGrove => data.season == Season.Autumn,
            B.Vineyard => data.season == Season.Summer,
            B.Apiary => data.season == Season.Spring || data.season == Season.Summer,
            _ => true
        };

        private int Committed(Recipe r)
        {
            var site = Workshop(r.site);
            return (data.cargo == r.Id ? 1 : 0) + (site.output == r.Id ? 1 : 0)
                + (site.active == r.Id ? 1 : 0) + (r.product == G.Wine && data.vat ? 1 : 0);
        }

        private bool Full(Recipe r)
        {
            int lots = Committed(r) + 1;
            return Count(r.product) + lots * r.amount > Stock(r.product).limit ||
                (r.product == G.Honey && Count(G.Wax) + lots > Stock(G.Wax).limit);
        }

        internal int HerbReserve { get; set; }
        private bool Materials(Recipe r, ResourceLedger stock)
        {
            if ((r.wood > 0 || r.copper || r.ingot) && stock == null) return false;
            if (r.wood > 0 && stock.StoredWood < data.wood + r.wood ||
                r.copper && stock.Copper <= data.copper ||
                r.ingot && stock.CopperIngots <= data.ingots) return false;
            int units = 0;
            for (int i = 0; i < r.inputs.Length; i++)
            {
                G good = r.inputs[i];
                units = i > 0 && r.inputs[i - 1] == good ? units + 1 : 1;
                int reserve = good == G.Herbs ? HerbReserve : good == G.Oil ? data.oil :
                    good == G.Cloth && r.product != G.Tunic ? data.cloth : 0;
                if (Count(good) < units + reserve) return false;
            }
            return true;
        }

        public void SetPriority(G good, int priority) => Stock(good).priority = Math.Clamp(priority, 0, 3);
        public void SetLimit(G good, int limit) => Stock(good).limit = Math.Clamp(limit, 0, Capacity);

        private Recipe Start(B kind, ResourceLedger stock)
        {
            for (int priority = 3; priority > 0; priority--)
            foreach (var r in Recipes)
            {
                if (r.site != kind || Stock(r.product).priority != priority ||
                    Stock(r.product).recovery > 0 || Full(r) || !Materials(r, stock)) continue;
                // The forge can veto a copper withdrawal. Check it before spending wood.
                if ((r.copper || r.ingot) && !stock.TryConsumeCopper(1, r.ingot)) continue;
                if (r.wood > 0) stock.TryConsume(r.wood, "craft");
                foreach (var good in r.inputs) Take(good);
                return r;
            }
            return null;
        }

        internal double LastWork { get; private set; }

        public void Work(B kind, float seconds, ResourceLedger stock)
        {
            LastWork = 0;
            if ((uint)Index(kind) >= Sites || !(seconds > 0) || float.IsInfinity(seconds)) return;
            var site = Workshop(kind);
            if (Crop(kind) && site.growth < Day)
            {
                site.planted = true;
                return;
            }
            if (!InSeason(kind) || site.output != 0 && kind != B.Winery) return;
            var r = site.active == 0 ? Start(kind, stock) : Find(site.active);
            if (r == null) return;
            site.active = r.Id;
            double work = Math.Min(seconds, r.seconds - site.progress);
            LastWork = work;
            site.progress += work;
            Stock(r.product).labor += work;
            if (site.progress < r.seconds) return;
            if (kind == B.Winery)
            {
                StartFermentation(site);
                return;
            }
            site.output = r.Id;
            site.life = Lifetime(r.product);
            Stock(r.product).recovery = r.recovery;
            site.active = 0;
            site.progress = 0;
        }

        private void StartFermentation(Site site)
        {
            if (data.vat || site.active == 0 || site.progress < Find(site.active).seconds) return;
            data.vat = true;
            data.fermentation = Day;
            site.active = 0;
            site.progress = 0;
        }

        private void Ferment(double seconds)
        {
            var site = Workshop(B.Winery);
            while (data.vat)
            {
                double elapsed = Math.Min(data.fermentation, seconds);
                data.fermentation -= elapsed;
                seconds -= elapsed;
                if (data.fermentation > 0 || site.output != 0) return;
                site.output = (int)G.Wine + 1;
                data.vat = false;
                StartFermentation(site);
            }
        }

        private bool Expired(int id, ref double life, double seconds)
        {
            if (life == 0 || (life -= seconds) > 0) return false;
            var r = Find(id);
            Stock(r.product).lost += r.amount;
            life = 0;
            return true;
        }

        public void Advance(double seconds, Season season, bool granary)
        {
            data.season = season;
            data.granary = granary;
            if (!(seconds > 0) || double.IsInfinity(seconds)) return;
            if (Expired(data.cargo, ref data.cargoLife, seconds)) data.cargo = 0;
            foreach (var site in data.sites)
            {
                if (site.planted) site.growth = Math.Min(Day, site.growth + seconds);
                if (Expired(site.output, ref site.life, seconds)) site.output = 0;
            }
            for (int i = 0; i < Goods; i++)
            {
                var item = data.items[i];
                item.recovery = Math.Max(0, item.recovery - seconds);
                double elapsed = granary && i == (int)G.Cheese ? seconds * .5 : seconds;
                for (int j = item.life.Count - 1; j >= 0; j--)
                {
                    if ((item.life[j] -= elapsed) > 0) continue;
                    item.life.RemoveAt(j);
                    item.count--;
                    item.lost++;
                }
            }
            Ferment(seconds);
        }

        public B? NextPickup()
        {
            if (HasCargo) return null;
            B? choice = null;
            double shortest = double.PositiveInfinity;
            for (int offset = 0; offset < Sites; offset++)
            {
                int i = (data.next + offset) % Sites;
                var site = data.sites[i];
                if (site.output == 0) continue;
                if (choice.HasValue && (site.life == 0 || site.life >= shortest)) continue;
                choice = B.Sheepfold + i;
                if (site.life > 0) shortest = site.life;
            }
            return choice;
        }

        public bool PickUp(B kind)
        {
            if (HasCargo || (uint)Index(kind) >= Sites) return false;
            var site = Workshop(kind);
            if (site.output == 0) return false;
            data.next = (Index(kind) + 1) % Sites;
            data.cargo = site.output;
            data.cargoLife = site.life;
            site.output = 0;
            site.life = 0;
            if (kind == B.Winery) Ferment(0);
            return true;
        }

        public event Action<G, int> Delivered;

        public void Deliver()
        {
            if (!HasCargo) return;
            var r = Find(data.cargo);
            var item = Stock(r.product);
            item.count += r.amount;
            Delivered?.Invoke(r.product, r.amount);
            if (r.product == G.Honey) Stock(G.Wax).count++;
            if (data.cargoLife > 0)
            {
                for (int i = 0; i < r.amount; i++) item.life.Add(data.cargoLife);
                item.life.Sort();
            }
            data.cargo = 0;
            data.cargoLife = 0;
        }
    }
}
