using System;

namespace Echi.Gameplay
{
    public enum DiplomaticAction { None, Gift, Tribute, Talks }

    public sealed partial class ForeignCity
    {
        private readonly struct People
        {
            public readonly string name, species, culture, character;
            public readonly int initial, gift, tribute, trade;

            public People(string name, string species, string culture, string character,
                int initial, int gift, int tribute, int trade)
            {
                this.name = name;
                this.species = species;
                this.culture = culture;
                this.character = character;
                this.initial = initial;
                this.gift = gift;
                this.tribute = tribute;
                this.trade = trade;
            }
        }

        private static readonly People[] Nations =
        {
            new("Talassiani", "Umani", "Gilde del porto", "Mercantili", 0, 10, -25, 5),
            new("Petrei", "Ciclopi", "Clan delle cave", "Territoriali", -15, 8, -30, 2),
            new("Eleati", "Centauri", "Custodi degli ulivi", "Ospitali", 5, 15, -20, 3)
        };

        private People Nation => Nations[Id];
        public string PeopleName => Nation.name;
        public string Species => Nation.species;
        public string Culture => Nation.culture;
        public string Character => Nation.character;
        public int Relations => s.lastActionDay == 0 && s.lastTradeDay == 0 ? Nation.initial : s.relations;
        public string Standing => Relations switch
        {
            <= -40 => "Ostilità", <= -10 => "Diffidenza", < 20 => "Neutralità",
            < 60 => "Amicizia", _ => "Fratellanza"
        };
        public int Markup => Relations switch
        {
            <= -40 => 25, <= -10 => 10, < 20 => 0, < 60 => -10, _ => -20
        };

        private long Today => (long)s.time / Day + 1;
        internal bool Acted => s.lastActionDay == Today;
        internal int TradeGain => Nation.trade;
        internal int Timber { get { Flush(); return Count(TradeItem.Wood); } }
        internal int Change(DiplomaticAction action)
        {
            int amount = action switch
            {
                DiplomaticAction.Gift => Nation.gift,
                DiplomaticAction.Tribute => Nation.tribute,
                DiplomaticAction.Talks => Math.Min(5, Math.Max(0, -Relations)),
                _ => 0
            };
            return Math.Clamp(Relations + amount, -100, 100) - Relations;
        }

        internal void Record(DiplomaticAction action, int timber)
        {
            Flush();
            s.stock[(int)TradeItem.Wood] += timber;
            s.relations = Relations + Change(action);
            s.lastActionDay = Today;
            s.lastAction = action;
        }

        internal void RecordTrade()
        {
            if (s.lastTradeDay == Today) return;
            s.relations = Math.Min(100, Relations + TradeGain);
            s.lastTradeDay = Today;
        }

        internal static string ActionName(DiplomaticAction action) => action switch
        {
            DiplomaticAction.Gift => "Dono di legname",
            DiplomaticAction.Tribute => "Tributo imposto",
            DiplomaticAction.Talks => "Colloqui di pace",
            _ => "Primo contatto"
        };

        internal string LastDecision => s.lastActionDay == 0 ? "Nessuna decisione" :
            $"Giorno {s.lastActionDay} · {ActionName(s.lastAction)}";
        internal string LastTrade => s.lastTradeDay == 0 ? "Nessuno scambio" : $"Ultimo scambio al giorno {s.lastTradeDay}";

        private static bool ValidRelations(State state)
        {
            long day = state.tick / Day + 1;
            return state.relations is >= -100 and <= 100 &&
                state.lastActionDay >= 0 && state.lastActionDay <= day &&
                state.lastTradeDay >= 0 && state.lastTradeDay <= day &&
                Enum.IsDefined(typeof(DiplomaticAction), state.lastAction) &&
                (state.lastActionDay == 0) == (state.lastAction == DiplomaticAction.None);
        }
    }

    public sealed partial class VillageCommerce
    {
        internal const int GiftWood = 2, TributeWood = 3;

        public int? Relations(int id) => Known(id) ? City(id).Relations : null;

        public string DiplomaticBlock(int id, DiplomaticAction action)
        {
            if (!Known(id)) return "Attendi il rapporto dell’esploratore.";
            var city = City(id);
            if (city.Acted) return "Nuova decisione alla prossima alba.";
            return action switch
            {
                DiplomaticAction.Gift when city.Relations == 100 => "Rapporti già al massimo.",
                DiplomaticAction.Gift when Available(TradeItem.Wood) < GiftWood => "Legname libero insufficiente.",
                DiplomaticAction.Tribute when city.Relations <= -40 => "Un popolo ostile rifiuta il tributo.",
                DiplomaticAction.Tribute when city.Timber < TributeWood => "Legname insufficiente in città.",
                DiplomaticAction.Tribute when Stock.FreeWoodSpace < TributeWood => "Manca spazio al deposito.",
                DiplomaticAction.Talks when city.Relations >= 0 => "Non ci sono tensioni.",
                DiplomaticAction.Gift or DiplomaticAction.Tribute or DiplomaticAction.Talks => null,
                _ => "Decisione sconosciuta."
            };
        }

        public bool Negotiate(int id, DiplomaticAction action)
        {
            if (DiplomaticBlock(id, action) != null) return false;
            var city = City(id);
            int change = city.Change(action);
            int timber = action == DiplomaticAction.Gift ? GiftWood :
                action == DiplomaticAction.Tribute ? -TributeWood : 0;
            if (timber > 0 && !Stock.TryConsume(timber, "diplomacy") ||
                timber < 0 && !Stock.TryDeposit(-timber, "diplomacy")) return false;
            city.Record(action, timber);
            village.GetComponent<VillageMessenger>()?.Report("Diplomazia",
                $"{city.Name} · {ForeignCity.ActionName(action)} · {change:+0;-0;0} · {city.Standing}",
                village.VillageCenter, false, VillageMessenger.Kind.Commerce);
            return true;
        }
    }
}
