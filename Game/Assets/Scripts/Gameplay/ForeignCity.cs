using System;
using UnityEngine;
using static Echi.Gameplay.TradeItem;

namespace Echi.Gameplay
{
    public sealed partial class ForeignCity
    {
        private const int Period = VillageClimate.PeriodSeconds;
        private const int Day = VillageLife.DaySeconds;
        private const int Trip = 6;
        private const int BuildTime = 120;
        private const int House = 7;
        private const int Lines = 7;

        [Serializable]
        private sealed class State
        {
            public int version, seed, id, population, beds, lastDawn, shortage;
            public int project, construction;
            public int relations;
            public long lastActionDay, lastTradeDay;
            public DiplomaticAction lastAction;
            public long ultimatumDay;
            public double nextRaid;
            public bool besieged;
            public int siegeDamage;
            public float volley;
            public double time;
            public long cash, tick;
            public int[] stock, progress;
            public bool[] built, staffed;
            public string decision;
        }

        private readonly State s;
        private readonly struct Recipe
        {
            public readonly string name, sprite;
            public readonly TradeItem output, input;
            public readonly int quantity, duration, cost;

            public Recipe(string name, string sprite, TradeItem output, int quantity, int duration,
                TradeItem input = Bread, int cost = 0)
            {
                this.name = name;
                this.sprite = sprite;
                this.output = output;
                this.quantity = quantity;
                this.duration = duration;
                this.input = input;
                this.cost = cost;
            }
        }

        private static readonly Recipe Bakery = new Recipe("Forno", "bakery", Bread, 8, 54);
        private static readonly Recipe Fold = new Recipe("Ovile", "sheepfold", Wool, 4, 60);
        private static readonly Recipe[] Primary =
        {
            new Recipe("Tessitoria", "weaver", TradeItem.Cloth, 1, 38, Wool, 2),
            new Recipe("Cava", "mine_entry", Stone, 3, 54),
            new Recipe("Oliveto", "olivegrove", Olives, 4, 60)
        };
        private static readonly Recipe[] Secondary =
        {
            new Recipe("Sartoria", "tailor", Tunic, 1, 48, TradeItem.Cloth, 1),
            new Recipe("Miniera", "mine_entry", Copper, 2, 66),
            new Recipe("Frantoio", "oilpress", Oil, 2, 48, Olives, 2)
        };

        private Recipe Line(int i) => i switch
        {
            0 or 4 => Bakery, 1 or 5 => Primary[Id], 2 or 6 => Secondary[Id], _ => Fold
        };
        public int Id => s.id;
        public int Seed => s.seed;
        public double TimeSeconds => s.time;
        public string Name => Id == 0 ? "Thalassia" : Id == 1 ? "Petrea" : "Elaia";
        public string Staples => Id switch
        {
            0 => "Tessitura · vende tessuti e tuniche, cerca lana e olio",
            1 => "Cave e miniere · vende pietra e rame, cerca pane e formaggio",
            _ => "Olivicoltura · vende olive e olio, cerca vasi"
        };

        private int Count(TradeItem item) => s.stock[(int)item];
        private int Food => Count(Bread) + Count(Cheese);
        private int Reserve => 2 * s.population;
        private static int Target(TradeItem item) => item == Bread ? 48 : 24;

        private ForeignCity(State state) => s = state;

        public ForeignCity(int seed, int id, double elapsed)
        {
            if ((uint)id > 2) throw new ArgumentOutOfRangeException(nameof(id));
            s = new State
            {
                version = 1, seed = seed, id = id, time = elapsed, tick = (long)elapsed,
                lastDawn = (int)(elapsed / Day), population = 8, beds = 10, cash = 12000,
                stock = new int[TradeCatalog.Count], progress = new int[Lines],
                built = new bool[Lines], staffed = new bool[Lines], project = -1,
                decision = "Il consiglio conserva le riserve locali e offre le eccedenze."
            };
            for (int i = 0; i < 3; i++) s.built[i] = s.staffed[i] = true;
            s.built[4] = true;
            s.stock[(int)Bread] = 28;
            s.stock[(int)Wood] = 24;
            s.stock[(int)Stone] = 16;
            s.stock[(int)Primary[id].output] = id == 0 ? 4 : 16;
            s.stock[(int)Secondary[id].output] = 10;
            if (id == 0) s.stock[(int)Wool] = 4;
        }

        // Distant towns batch the same whole-second steps. The fractional second
        // belongs to the world clock, including across mode changes and saves.
        public void Advance(double elapsed, double seconds, bool visiting)
        {
            s.time = Math.Max(s.time, elapsed + seconds);
            if (visiting || (long)s.time / Period > s.tick / Period) Flush();
        }

        private void Flush()
        {
            while (s.tick < (long)s.time)
            {
                s.tick++;
                for (int i = 0; i < Lines; i++)
                {
                    if (!s.staffed[i]) continue;
                    Recipe r = Line(i);
                    if (s.progress[i] == 0)
                    {
                        if (Count(r.input) < r.cost || Count(r.output) >= Target(r.output))
                            continue;
                        s.stock[(int)r.input] -= r.cost;
                    }
                    s.progress[i]++;
                }
                // Deposits become available to every workshop on the following tick.
                for (int i = 0; i < Lines; i++)
                {
                    Recipe r = Line(i);
                    if (s.progress[i] < r.duration) continue;
                    s.stock[(int)r.output] += r.quantity;
                    s.progress[i] = 0;
                }
                if (s.project >= 0 && ++s.construction == BuildTime)
                {
                    if (s.project == House) s.beds += 2;
                    else s.built[s.project] = s.staffed[s.project] = true;
                    s.project = -1;
                    s.construction = 0;
                }
                if (s.tick % Period == 0) Consume();
                if (s.tick / Day > s.lastDawn) Dawn();
            }
        }

        private int Use(TradeItem item, int quantity)
        {
            int amount = Math.Min(Count(item), quantity);
            s.stock[(int)item] -= amount;
            return quantity - amount;
        }

        private void Consume()
        {
            int meals = (3 * s.population + (int)(s.tick / Period % 2)) / 2;
            Use(Bread, Use(Cheese, meals));
            Use(Secondary[Id].output, 1);
            if (Id == 0) Use(Oil, 1);
            if (Id == 2) Use(Vase, 1);
        }

        private string ProjectName(int index) => index == House ? "Casa" : Line(index).name;

        private void Build(int index, string reason)
        {
            if (Count(Wood) < 6 || Count(Stone) < 4)
            {
                s.decision = reason + " Mancano materiali per il cantiere, le scorte restano in città.";
                return;
            }
            Use(Wood, 6);
            Use(Stone, 4);
            s.project = index;
            s.decision = reason + " Cantiere aperto · " + ProjectName(index) + ". Le offerte cambieranno dopo le consegne.";
        }

        private void Dawn()
        {
            s.lastDawn = (int)(s.tick / Day);
            bool low = Count(Secondary[Id].output) < 10 || Count(Primary[Id].output) < 4;
            s.shortage = low ? Math.Min(30, s.shortage + 1) : 0;
            if (Food < Reserve)
            {
                s.staffed[4] = true;
                s.staffed[2] = false;
                s.decision = "Cibo sotto riserva. Un addetto passa al secondo forno, esportazioni alimentari sospese.";
                return;
            }

            s.staffed[2] = true;
            if (Food > Reserve * 2) s.staffed[4] = false;
            if (s.project >= 0) return;
            bool arrival = s.population < s.beds && Food >= Reserve + 2;
            if (arrival) s.population++;
            else if (s.population == s.beds && s.beds < 14 && Food >= Reserve + 4)
            {
                Build(House, "Letti esauriti.");
                return;
            }
            if (s.shortage >= 2)
            {
                if (Id == 0 && Count(Wool) < 2 && !s.built[3])
                {
                    Build(3, "Lana insufficiente per i telai.");
                    return;
                }
                int extra = Count(Primary[Id].output) < 4 ? 5 : 6;
                Recipe r = Line(extra);
                if (Count(r.input) < r.cost)
                {
                    s.decision = "In attesa di " + TradeCatalog.Name(r.input) + ". Offerte ridotte fino al rifornimento.";
                    return;
                }
                if (!s.built[extra])
                {
                    Build(extra, "La produzione non copre la domanda.");
                    return;
                }
            }
            s.decision = arrival ? "Un nuovo abitante trova casa. Aumenta la riserva per i pasti."
                : "Scorte sotto controllo. Le eccedenze sono disponibili per la prossima partenza.";
        }

        private int Available(TradeItem item)
        {
            if (Food < Reserve && (item == Olives || item == Oil)) return 0;
            return Math.Min(6, Math.Max(0, Count(item) - 4));
        }

        public TradeCargo Dispatch()
        {
            Flush();
            var cargo = new TradeCargo { cash = Math.Min(3000, Math.Max(0, s.cash - 1000)) };
            s.cash -= cargo.cash;
            void Load(TradeItem item, int price)
            {
                int units = Available(item);
                if (units == 0) return;
                cargo.stock[(int)item] = units;
                cargo.sell[(int)item] = price * (100 + Markup) / 100;
                Use(item, units);
            }
            Load(Primary[Id].output, Id == 2 ? 100 : 200);
            Load(Secondary[Id].output, Id == 1 ? 400 : 300);
            if (Id == 0)
            {
                if (Count(Wool) < 16) cargo.buy[(int)Wool] = 100;
                if (Count(Oil) < 12) cargo.buy[(int)Oil] = 200;
            }
            else if (Id == 1)
            {
                if (Count(Bread) < 48) cargo.buy[(int)Bread] = 200;
                if (Count(Cheese) < 12) cargo.buy[(int)Cheese] = 300;
            }
            else if (Count(Vase) < 12) cargo.buy[(int)Vase] = 300;
            return cargo;
        }

        public void Return(TradeCargo cargo)
        {
            Flush();
            s.cash += cargo.cash;
            for (int i = 0; i < s.stock.Length; i++) s.stock[i] += cargo.stock[i];
        }

        public string ExportJson()
        {
            Flush();
            return JsonUtility.ToJson(s);
        }

        public static ForeignCity Restore(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            State state;
            try { state = JsonUtility.FromJson<State>(json); }
            catch (ArgumentException) { return null; }
            if (state == null || state.version != 1 || (uint)state.id > 2 ||
                !(state.time >= 0 && state.time <= (double)int.MaxValue * Day) ||
                !ValidRelations(state) || state.tick != (long)state.time || state.lastDawn != state.tick / Day ||
                state.population < 8 || state.population > state.beds || state.beds < 10 || state.beds > 14 ||
                state.beds % 2 != 0 || state.cash < 0 || state.shortage < 0 || state.shortage > 30 ||
                state.stock?.Length != TradeCatalog.Count || Array.Exists(state.stock, n => n < 0) ||
                state.progress?.Length != Lines || state.built?.Length != Lines || state.staffed?.Length != Lines ||
                state.project < -1 || state.project > House || state.construction < 0 || state.construction >= BuildTime ||
                state.project == -1 && state.construction != 0 || state.project == House && state.beds >= 14 ||
                string.IsNullOrEmpty(state.decision)) return null;
            var city = new ForeignCity(state);
            for (int i = 0; i < Lines; i++)
            {
                if (state.progress[i] < 0 || state.progress[i] >= city.Line(i).duration ||
                    !state.built[i] && (state.staffed[i] || state.progress[i] != 0 || i < 3 || i == 4) ||
                    state.built[i] && state.project == i ||
                    state.built[i] && i != 2 && i != 4 && !state.staffed[i] ||
                    !state.staffed[2] && !state.staffed[4] ||
                    i == 3 && state.id != 0 && (state.built[i] || state.project == i)) return null;
            }
            return city;
        }
    }
}
