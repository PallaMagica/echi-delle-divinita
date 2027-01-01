using System;

namespace Echi.Gameplay
{
    public enum DiplomaticAction { None, Gift, Tribute, Talks, War, Peace }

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
        internal string SpecialistName => Id == 0 ? "Portascudi" : Id == 1 ? "Demolitori" : "Centauri arcieri";
        internal string Doctrine => Id switch
        {
            0 => "Gli scudi proteggono i compagni vicini. Intercetta la colonna prima che si ricompatti.",
            1 => "I martelli infliggono danni doppi alle fortificazioni. Presidia le porte con gli arcieri.",
            _ => "I centauri arcieri hanno quattro frecce. Usa le mura come riparo e prepara le lance per la carica."
        };
        public string Species => Nation.species;
        public string Culture => Nation.culture;
        public string Character => Nation.character;
        public int Relations => s.lastActionDay == 0 && s.lastTradeDay == 0 ? Nation.initial : s.relations;
        public bool AtWar => s.lastAction == DiplomaticAction.War;
        internal long Ultimatum => s.ultimatumDay;
        private static int WarThreshold(int id) => id == 1 ? -40 : id == 0 ? -50 : -55;
        internal int Threshold => WarThreshold(Id);
        internal bool DeclaresWar => Ultimatum > 0 && Today >= Ultimatum;
        // Send troops during the day so that defenders can take their posts.
        internal int Mobilization
        {
            get
            {
                int preparation = Id == 1 ? 30 : Id == 0 ? 45 : 60;
                double departure = (s.time + preparation) % Day;
                return departure <= Day / 2 ? preparation : preparation + (int)Math.Ceiling(Day - departure);
            }
        }
        internal bool CanDepart => AtWar && !Besieged && s.nextRaid <= s.time && s.time % Day <= Day / 2;
        // Two standing defenders. Only half the town and half the unreserved
        // treasury can be committed to any one expedition. Money is in cents.
        private const int ReserveCash = 2000, ReinforcementCost = 1000;
        public int LevyLimit => s.population / 2;
        public int Strength => 2 + (int)Math.Min(LevyLimit - 2,
            Math.Max(0, s.cash - ReserveCash) / (2 * ReinforcementCost));
        public int ExpeditionCost => (Strength - 2) * ReinforcementCost / 100;
        internal double Departure => s.nextRaid;
        internal ForeignRaid.Column Mobilize(UnityEngine.Vector2 start)
        {
            Flush();
            var column = ForeignRaid.Muster(this, start);
            s.cash -= (column.troops.Length - 2) * ReinforcementCost;
            s.nextRaid = s.time + Day;
            return column;
        }
        internal void ReceiveLoot(int wood)
        {
            Flush();
            s.stock[(int)TradeItem.Wood] += wood;
        }

        public string Standing => AtWar ? "Guerra" : Relations switch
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
                DiplomaticAction.War => Math.Min(-60, Relations) - Relations,
                DiplomaticAction.Peace => -25 - Relations,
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
            SetSiege(false);
            s.nextRaid = AtWar ? s.time + Mobilization : 0;
            if (AtWar || Relations > Threshold) s.ultimatumDay = 0;
            else if (action == DiplomaticAction.Tribute) s.ultimatumDay = Today + 2;
        }

        internal void RecordTrade()
        {
            if (s.lastTradeDay == Today) return;
            s.relations = Math.Min(100, Relations + TradeGain);
            s.lastTradeDay = Today;
            if (Relations > Threshold) s.ultimatumDay = 0;
        }

        internal static string ActionName(DiplomaticAction action) => action switch
        {
            DiplomaticAction.War => "Dichiarazione di guerra",
            DiplomaticAction.Peace => "Pace conclusa",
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
            bool war = state.lastAction == DiplomaticAction.War;
            if (state.siegeDamage < 0 || state.siegeDamage >= StrengthOfGate(state.id) ||
                !(state.volley >= 0 && state.volley <= 2) ||
                !war && (state.besieged || state.siegeDamage != 0 || state.volley != 0)) return false;
            return state.relations is >= -100 and <= 100 &&
                (war ? state.relations <= -60 && state.nextRaid > 0 && state.nextRaid <= state.time + Day + .00001 :
                    state.nextRaid == 0) &&
                (state.ultimatumDay == 0 || !war && state.relations <= WarThreshold(state.id) &&
                    state.ultimatumDay > day && state.ultimatumDay <= day + 2) &&
                state.lastActionDay >= 0 && state.lastActionDay <= day &&
                state.lastTradeDay >= 0 && state.lastTradeDay <= day &&
                Enum.IsDefined(typeof(DiplomaticAction), state.lastAction) &&
                (state.lastActionDay == 0) == (state.lastAction == DiplomaticAction.None);
        }
    }

    public sealed partial class VillageCommerce
    {
        internal const int GiftWood = 2, TributeWood = 3;

        public bool AtWar(int id) => Known(id) && City(id).AtWar;
        public int? Relations(int id) => Known(id) ? City(id).Relations : null;

        public string DiplomaticBlock(int id, DiplomaticAction action)
        {
            if (!Known(id)) return "Attendi il rapporto dell’esploratore.";
            var city = City(id);
            if (city.Acted) return "Nuova decisione alla prossima alba.";
            if (city.AtWar) return action == DiplomaticAction.Peace ? null : "In guerra puoi solo concludere la pace.";
            return action switch
            {
                DiplomaticAction.War => null,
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

        private void Declare(ForeignCity city, bool foreign)
        {
            city.Record(DiplomaticAction.War, 0);
            city.DisplayGate(contacts[city.Id].site.marker);
            Caravans.Revoke(city.Id);
            if (visiting == city.Id) Leave();
            village.GetComponent<VillageMessenger>()?.Report(foreign ? city.Name + " dichiara guerra" : "Guerra con " + city.Name,
                $"Rotta revocata. Schiera i soldati vicino al deposito. Mobilitazione in {city.Mobilization} s.",
                village.Jobs.SharedStorage.transform.position, true);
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
            if (action == DiplomaticAction.War) { Declare(city, false); return true; }
            city.Record(action, timber);
            city.DisplayGate(contacts[id].site.marker);
            if (action == DiplomaticAction.Peace && Raid?.City == city) FinishRaid("Pace conclusa");
            if (city.Ultimatum > 0)
                village.GetComponent<VillageMessenger>()?.Report("Ultimatum di " + city.Name,
                    $"Porta i rapporti sopra {city.Threshold} prima del giorno {city.Ultimatum} per evitare la guerra.",
                    CityCenter(id), true);
            village.GetComponent<VillageMessenger>()?.Report("Diplomazia",
                $"{city.Name} · {ForeignCity.ActionName(action)} · {change:+0;-0;0} · {city.Standing}",
                village.VillageCenter, false, VillageMessenger.Kind.Commerce);
            return true;
        }
    }
}
