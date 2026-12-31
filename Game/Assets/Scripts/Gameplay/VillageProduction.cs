using UnityEngine;

namespace Echi.Gameplay
{
    public enum Trade { None, Miller, Baker, Breeder, Porter, Explorer, Miner, CharcoalBurner, Smelter, Smith, Merchant,
        Shepherd, Weaver, Tailor, Cheesemaker, OliveGrower, Presser, VineGrower, Winemaker, Beekeeper,
        ClayDigger, Herbalist, Carpenter, Potter, SoapMaker, Perfumer, Jeweller, CraftPorter, Doctor, Apothecary, Caretaker, Militia, Guard }
    public enum Freight { None, Flour, Bread, Eggs }

    [System.Serializable]
    internal sealed class ProductionState
    {
        public Trade[] staff;
        public MilitaryCompany.Record[] companies;
        public int horses, horseOrders;
        public float horseWork;
        public int flour, ovenFlour, bread, eggs, nextPickup;
        public float milling, baking, feeding, burning, smelting;
        public bool preferIron, drillMilitia, drillGuards;
    }

    public sealed partial class VillageProduction
    {
        private readonly PrototypeBootstrap village;
        private ProductionState state = new ProductionState();
        public ConstructionSite Mill { get; private set; }
        public ConstructionSite Bakery { get; private set; }
        public ConstructionSite Coop { get; private set; }
        private ResourceLedger Stock => village.Resources;
        private VillageJobCoordinator Jobs => village.Jobs;
        public bool BreadProduced { get; private set; }
        public bool Unlocked => village.Development.Era >= 2 && Stock.TotalGrainDeposited > 0;
        public ConstructionSite Kiln { get; private set; }
        public VillageForge Smithy { get; }
        private readonly ConstructionSite[] shops = new ConstructionSite[Trade.CraftPorter - Trade.Shepherd];
        public ConstructionSite Infirmary { get; private set; }
        public ConstructionSite Apothecary { get; private set; }
        public ConstructionSite Market { get; private set; }
        public ConstructionSite Forge { get; private set; }
        public ConstructionSite Foundry { get; private set; }
        public bool MetallurgyUnlocked => village.Development.Era >= 2 &&
            (Stock.Copper > 0 || Stock.Iron > 0 || Smithy.Unlocked);
        internal static bool IsMetal(Trade job) => job == Trade.CharcoalBurner || job == Trade.Smelter || job == Trade.Smith;
        internal bool Available(Trade job) => job == Trade.Militia || (job == Trade.Guard ? village.Development.Era >= 2 :
            job >= Trade.Merchant ? village.Development.Era >= 3 :
            job == Trade.Smith ? Smithy.Unlocked : IsMetal(job) ? MetallurgyUnlocked : Unlocked);
        internal string MetalInventory => $"Carbone {Stock.Charcoal}/{ResourceLedger.CharcoalLimit} · Lingotti di rame {Stock.CopperIngots} · di ferro {Stock.IronIngots}";
        // Alternate when both ores are available. Only this workshop can withdraw ore.
        private bool UseIron => Stock.Iron >= 2 && (Stock.Copper < 2 || state.preferIron);
        internal const float BurnSeconds = 12, SmeltSeconds = 18;
        public float SmeltingProgress => state.smelting / SmeltSeconds;
        public string Inventory => $"Farina al mulino {state.flour} · Al forno {state.ovenFlour}\nPane {state.bread} · Uova {state.eggs} da ritirare";
        public VillageProduction(PrototypeBootstrap owner)
        {
            village = owner;
            Smithy = new VillageForge(owner);
        }

        public static string Role(Trade trade) => trade >= Trade.Shepherd ? CityGoods.Role(trade) : trade switch
        {
            Trade.Merchant => "Mercante",
            Trade.Smith => "Fabbro", Trade.CharcoalBurner => "Carbonaio", Trade.Smelter => "Fonditore",
            Trade.Miller => "Mugnaio", Trade.Baker => "Fornaio", Trade.Breeder => "Allevatore",
            Trade.Porter => "Trasportatore", Trade.Miner => "Minatore", Trade.Explorer => "Esploratore", _ => "Nessun incarico"
        };
        public static string Title(VillageBuilding kind) => kind >= VillageBuilding.Sheepfold ? CityGoods.Title(kind) : kind switch
        {
            VillageBuilding.Market => "Mercato",
            VillageBuilding.Forge => "Fucina", VillageBuilding.Kiln => "Carbonaia", VillageBuilding.Foundry => "Fonderia",
            VillageBuilding.Mill => "Mulino", VillageBuilding.Bakery => "Forno",
            VillageBuilding.Coop => "Pollaio", VillageBuilding.ResearchHall => "Casa del sapere",
            VillageBuilding.Granary => "Granaio", _ => "Abitazione"
        };
        internal static Trade Job(VillageBuilding kind) => SupportBuilding(kind) ? Trade.None :
            kind == VillageBuilding.Barracks ? Trade.Guard :
            kind >= VillageBuilding.Well ? Trade.Caretaker :
            kind == VillageBuilding.Infirmary ? Trade.Doctor : kind == VillageBuilding.Apothecary ? Trade.Apothecary :
            kind >= VillageBuilding.Sheepfold ? CityGoods.Job(kind) : kind switch
        {
            VillageBuilding.Market => Trade.Merchant,
            VillageBuilding.Forge => Trade.Smith, VillageBuilding.Kiln => Trade.CharcoalBurner, VillageBuilding.Foundry => Trade.Smelter,
            VillageBuilding.Mill => Trade.Miller, VillageBuilding.Bakery => Trade.Baker,
            VillageBuilding.Coop => Trade.Breeder, _ => Trade.None
        };
        public ConstructionSite Site(Trade job) => job >= Trade.Shepherd && job < Trade.CraftPorter ? shops[job - Trade.Shepherd] : job switch
        {
            Trade.Guard => Barracks, Trade.Doctor => Infirmary, Trade.Apothecary => Apothecary, Trade.Merchant => Market,
            Trade.Smith => Forge, Trade.CharcoalBurner => Kiln, Trade.Smelter => Foundry,
            Trade.Miller => Mill, Trade.Baker => Bakery, Trade.Breeder => Coop, _ => null
        };
        internal void Register(ConstructionSite site)
        {
            if (site.Kind == VillageBuilding.Stable) Stable = site;
            if (site.Kind == VillageBuilding.Armory) Armory = site;
            if (site.Kind == VillageBuilding.TrainingGround) TrainingGround = site;
            if (site.Kind == VillageBuilding.Barracks) Barracks = site;
            if (site.Kind == VillageBuilding.Infirmary) Infirmary = site;
            if (site.Kind == VillageBuilding.Apothecary) Apothecary = site;
            if (site.Kind >= VillageBuilding.Sheepfold && site.Kind <= VillageBuilding.Jeweller) shops[site.Kind - VillageBuilding.Sheepfold] = site;
            if (site.Kind == VillageBuilding.Market) Market = site;
            if (site.Kind == VillageBuilding.Forge) Forge = site;
            if (site.Kind == VillageBuilding.Kiln) Kiln = site;
            if (site.Kind == VillageBuilding.Foundry) Foundry = site;
            if (site.Kind == VillageBuilding.Mill) Mill = site;
            if (site.Kind == VillageBuilding.Bakery) Bakery = site;
            if (site.Kind == VillageBuilding.Coop) Coop = site;
        }
        internal void Capture(VillageSnapshot data)
        {
            state.staff = Jobs.CaptureTrades();
            state.companies = Jobs.CaptureCompanies();
            data.production = state;
            data.tracksBreadProduction = true;
            data.breadProduced = BreadProduced;
        }
        internal void Restore(VillageSnapshot data)
        {
            state = data.production ?? new ProductionState();
            // Older villages only retain evidence of baking while bread is present or recently eaten.
            BreadProduced = data.tracksBreadProduction ? data.breadProduced :
                state.bread > 0 || data.bread > 0 || data.recentMeals?.Length > 3 && data.recentMeals[3] > 0 ||
                data.residents != null && System.Array.Exists(data.residents,
                    r => r != null && r.freight == Freight.Bread && r.parcels > 0);
        }
        internal void RestoreStaff()
        {
            if (state.staff != null)
                foreach (var job in state.staff)
                    if (Military(job)) Jobs.SetTrade(job, true);
                    else Assign(job, true);
            Jobs.RestoreCompanies(state.companies);
        }

        private bool Ready(Trade job) => Site(job) != null && Site(job).IsComplete;
        public bool Assign(Trade job, bool enable)
        {
            if (Military(job))
                return enable ? (job == Trade.Militia || Ready(Trade.Guard)) && Jobs.Recruit(job) : Jobs.SetTrade(job, false);
            if (job == Trade.Caretaker) return (!enable || Available(job)) && Jobs.SetTrade(job, enable);
            if (job == Trade.CraftPorter)
                return (!enable || Available(job) && (Ready(Trade.Apothecary) || System.Array.Exists(shops, site => site != null && site.IsComplete))) &&
                    Jobs.SetTrade(job, enable);
            if (job == Trade.Miner) return village.Exploration.Mining.SetStaff(enable);
            if (job == Trade.Explorer)
                return village.Exploration != null && village.Exploration.Expedition.Assign(enable);
            if (enable && (!Available(job) || !(job == Trade.Porter ?
                Ready(Trade.Miller) || Ready(Trade.Breeder) : Ready(job)))) return false;
            return Jobs.SetTrade(job, enable);
        }

        internal string Blocked(Trade job)
        {
            if (job >= Trade.Merchant) return null;
            if (job == Trade.Smith) return Smithy.Blocked;
            if (job == Trade.CharcoalBurner)
                return Stock.CanBurnWood ? null : Stock.Charcoal > ResourceLedger.CharcoalLimit - 2 ?
                    "Scorta di carbone sufficiente" : "Servono 6 legni per conservarne 4";
            if (job == Trade.Smelter)
                return Stock.Charcoal == 0 ? "Attende carbone" : Stock.Copper < 2 && Stock.Iron < 2 ?
                    "Servono 2 minerali dello stesso tipo" : null;
            if (job == Trade.Baker)
            {
                if (state.bread > 0) return Stock.FreeFoodSpace > 0 && DeliverySpace(Freight.Bread) == 0
                    ? "Limite del pane raggiunto in Scorte" : "Pane in attesa di ritiro";
                if (state.ovenFlour < 2) return "Attende farina dal mulino";
                return Stock.StoredWood < 1 ? "Serve 1 legno" : null;
            }
            if (job == Trade.Miller && !Ready(Trade.Baker)) return "Completa il forno";
            if (job == Trade.Miller && state.flour > 0) return "Farina in attesa di ritiro";
            if (job == Trade.Breeder && state.eggs > 0) return Stock.FreeFoodSpace > 0 && DeliverySpace(Freight.Eggs) == 0
                ? "Limite delle uova raggiunto in Scorte" : "Uova in attesa di ritiro";
            int cost = job == Trade.Miller ? 2 : 1;
            if (Stock.GrainStock < cost) return "Attende grano";
            var pop = village.Population;
            return pop.Hungry || pop.RecoverySecondsRemaining > 0 ||
                Stock.MealsAfterProcessing(cost) < Mathf.CeilToInt(pop.RequiredFoodPerMinute * .5f)
                ? "Scorte protette per i pasti" : null;
        }

        // Inputs are checked and paid at completion. Interrupted work stays at the building.
        internal void Work(Trade job, float seconds)
        {
            if (!Ready(job) || !Jobs.Staffed(job) || Blocked(job) != null) return;
            if (Military(job)) return;
            if (job == Trade.Apothecary) { village.Dispensary.Work(seconds); return; }
            if (job == Trade.Doctor) { village.Health.DoctorWork(seconds); return; }
            if (job >= Trade.Shepherd)
            {
                village.Economy.Crafts.HerbReserve = village.Dispensary.Reserve;
                village.Economy.Crafts.Work(CityGoods.Building(job), seconds, Stock);
                float worked = (float)village.Economy.Crafts.LastWork;
                if (worked > 0) Site(job).Workshop?.MarkWorking();
                village.Hygiene.Activity(Site(job).Kind, worked);
                return;
            }
            if (village.Development.Era >= 3) village.Hygiene.Activity(Site(job).Kind, seconds);
            if (seconds > 0) Site(job).Workshop?.MarkWorking();
            switch (job)
            {
                case Trade.Merchant:
                    village.Economy.Serve(seconds);
                    break;
                case Trade.Smith:
                    Smithy.Work(seconds);
                    break;
                case Trade.CharcoalBurner:
                    state.burning += seconds;
                    if (state.burning >= BurnSeconds && Stock.BurnWood())
                    {
                        state.burning = 0;
                        if (village.Development.Era >= 3) village.Economy.Crafts.AddAsh();
                    }
                    break;
                case Trade.Smelter:
                    if (state.smelting == 0) state.preferIron = UseIron;
                    state.smelting += seconds;
                    if (state.smelting >= SmeltSeconds && Stock.Smelt(state.preferIron))
                    {
                        state.smelting = 0;
                        state.preferIron = !state.preferIron;
                    }
                    break;
                case Trade.Miller:
                    state.milling += seconds;
                    if (state.milling < 12 || !Stock.ProcessGrain(2, "mill")) return;
                    state.milling = 0;
                    state.flour = 2;
                    break;
                case Trade.Baker:
                    state.baking += seconds;
                    if (state.baking < 16 || !Stock.TryConsume(1, "bakery")) return;
                    state.baking = 0;
                    state.ovenFlour -= 2;
                    state.bread = 5;
                    BreadProduced = true;
                    break;
                case Trade.Breeder:
                    state.feeding += seconds;
                    if (state.feeding < 30 || !Stock.ProcessGrain(1, "coop")) return;
                    state.feeding = 0;
                    state.eggs = 2;
                    break;
            }
        }

        internal Freight NextPickup()
        {
            for (var i = 0; i < 3; i++)
            {
                var type = (Freight)(1 + (state.nextPickup + i) % 3);
                if (type == Freight.Flour && state.flour > 0 && state.ovenFlour == 0 && Ready(Trade.Baker)) return type;
                if (type == Freight.Flour || DeliverySpace(type) == 0) continue;
                if (type == Freight.Bread && state.bread > 0 || type == Freight.Eggs && state.eggs > 0) return type;
            }
            return Freight.None;
        }
        internal ConstructionSite Source(Freight type) => type == Freight.Flour ? Mill : type == Freight.Bread ? Bakery : Coop;
        internal int DeliverySpace(Freight type) => Stock.FoodSpaceFor(type == Freight.Bread ? "bread" : "eggs");
        internal void ReturnGoods(Freight type, int amount)
        {
            if (type == Freight.Bread) state.bread += amount;
            else if (type == Freight.Eggs) state.eggs += amount;
        }
        internal int Collect(Freight type)
        {
            state.nextPickup = (int)type % 3;
            int count;
            if (type == Freight.Flour) { count = state.flour; state.flour = 0; }
            else if (type == Freight.Bread) { count = Mathf.Min(state.bread, Mathf.Min(5, DeliverySpace(type))); state.bread -= count; }
            else { count = Mathf.Min(state.eggs, Mathf.Min(2, DeliverySpace(type))); state.eggs -= count; }
            return count;
        }
        internal int Deliver(Freight type, int amount)
        {
            if (type != Freight.Flour) return Stock.DepositFood(amount, type == Freight.Bread ? "bread" : "eggs");
            state.ovenFlour += amount;
            return amount;
        }

        internal void DrawAssignment(Trade job)
        {
            if (job == Trade.Caretaker)
            {
                bool enabled = GUI.enabled;
                GUILayout.BeginHorizontal();
                GUI.enabled = enabled && Jobs.Caretakers > 0;
                if (GUILayout.Button("−", VillageUITheme.QuietButton)) { Assign(job, false); GUIUtility.ExitGUI(); }
                GUI.enabled = enabled;
                GUILayout.Label($"Igiene · {Jobs.Caretakers} addetti", VillageUITheme.Body);
                GUI.enabled = enabled && Jobs.Unassigned > 0;
                if (GUILayout.Button("+", VillageUITheme.QuietButton)) { Assign(job, true); GUIUtility.ExitGUI(); }
                GUI.enabled = enabled;
                GUILayout.EndHorizontal();
                return;
            }
            bool assigned = Jobs.Staffed(job);
            var previous = GUI.enabled;
            GUI.enabled = previous && (assigned || Jobs.Unassigned > 0);
            if (GUILayout.Button((assigned ? "Libera · " : "Assegna · ") + Role(job),
                assigned ? VillageUITheme.QuietButton : VillageUITheme.Button))
            {
                Assign(job, !assigned);
                GUIUtility.ExitGUI();
            }
            GUI.enabled = previous;
        }

        internal string Activity(WorkerController worker)
        {
            if (worker.Cargo == Freight.Flour) return "Porta farina al forno";
            if (worker.Cargo == Freight.Bread) return "Consegna pane";
            if (worker.Cargo == Freight.Eggs) return "Consegna uova";
            var role = Jobs.TradeOf(worker);
            if (worker.Deployed) return worker.Company.Status;
            if (Military(role)) return worker.Drilling ? "Addestramento" : worker.ActiveTrade == role ? "Di guardia" : "Verso il presidio";
            if (role == Trade.Doctor) return village.Health.Destination.HasValue ? "Visita domiciliare" : "Infermeria";
            if (role == Trade.Caretaker) return "Igiene e manutenzione";
            if (role == Trade.Apothecary) return village.Dispensary.Status;
            if (role == Trade.CraftPorter && village.Dispensary.Carrying) return "Consegna rimedio";
            if (role == Trade.CraftPorter) return village.Economy.Crafts.HasCargo ? "Consegna al deposito" : "Ritiro dalle botteghe";
            if (role >= Trade.Shepherd) return village.Economy.Crafts.Status(CityGoods.Building(role));
            if (role == Trade.Merchant) return "Servizio al mercato";
            if (role == Trade.Miner) return village.Exploration.Mining.Status;
            if (role == Trade.Explorer) return village.Exploration.Expedition.Status;
            if (role == Trade.None) return null;
            if (role == Trade.Porter) return NextPickup() == Freight.None ? "Attende un carico" : "Va al ritiro";
            if (IsMetal(role)) return Blocked(role) ?? MetalActivity(role);
            return Blocked(role) ?? (role == Trade.Miller ? "Macina il grano" :
                role == Trade.Baker ? "Cuoce il pane" : "Accudisce le galline");
        }

        private string MetalActivity(Trade job) => job == Trade.Smith ? Smithy.Activity :
            job == Trade.CharcoalBurner ? "Produce carbone" :
            UseIron ? "Fonde ferro" : "Fonde rame";

        internal void DrawSite(ConstructionSite site)
        {
            var job = Job(site.Kind);
            if (job == Trade.Guard || SupportBuilding(site.Kind))
            {
                if (site.IsComplete && site.Kind == VillageBuilding.Stable) DrawStable();
                else if (site.IsComplete) DrawMilitary();
                else GUILayout.Label(Title(site.Kind) + " · 6 legni e 4 pietre", VillageUITheme.Muted);
                return;
            }
            if (job >= Trade.Doctor)
            {
                if (!site.IsComplete) { GUILayout.Label("Cantiere · 6 legni e 4 pietre", VillageUITheme.Muted); return; }
                DrawAssignment(job);
                if (job == Trade.Caretaker) village.Hygiene.DrawSite(site);
                else
                {
                    if (job == Trade.Apothecary) DrawAssignment(Trade.CraftPorter);
                    village.Dispensary.Draw();
                    if (job == Trade.Doctor) village.Health.DrawHealth();
                }
                return;
            }
            if (job >= Trade.Shepherd)
            {
                if (!site.IsComplete) GUILayout.Label("Cantiere · 6 legni e 4 pietre", VillageUITheme.Muted);
                else
                {
                    DrawAssignment(job);
                    DrawAssignment(Trade.CraftPorter);
                    village.Economy.Crafts.DrawSite(site.Kind);
                }
                return;
            }
            GUILayout.Label(job == Trade.Merchant ? "Un extra alimentare a persona al giorno" :
                job == Trade.Smith ? $"Metallo o legno · {VillageForge.Seconds} s" :
                job == Trade.CharcoalBurner ? $"2 legni → 2 carboni · {BurnSeconds} s" :
                job == Trade.Smelter ? $"2 minerali e 1 carbone → 1 lingotto · {SmeltSeconds} s" :
                job == Trade.Miller ? "2 grani → 2 farine · 12 s" :
                job == Trade.Baker ? "2 farine e 1 legno → 5 pani · 16 s" : "1 grano → 2 uova · 30 s", VillageUITheme.Body);
            if (!site.IsComplete)
            {
                GUILayout.Label("Cantiere · 6 legni e 4 pietre", VillageUITheme.Muted);
                VillageUITheme.Meter(GUILayoutUtility.GetRect(1, 16 * VillageUILayout.Scale), site.Progress);
                return;
            }
            if (job == Trade.Merchant)
            {
                DrawAssignment(job);
                GUILayout.Label("Governo → Mercato per il pane e le riserve. Vestiario e botteghe per gli altri beni. Attiva le paghe in Stipendi.", VillageUITheme.Muted);
                return;
            }
            if (IsMetal(job))
            {
                GUILayout.Label(MetalInventory, VillageUITheme.Muted);
                if (job == Trade.Smith)
                {
                    DrawAssignment(job);
                    Smithy.Draw();
                    return;
                }
                GUILayout.Label(job == Trade.CharcoalBurner ? $"Legno {Stock.StoredWood} · Riserva 4" :
                    $"Rame {Stock.Copper} · Ferro {Stock.Iron} · Alterna i metalli disponibili", VillageUITheme.Muted);
                GUILayout.Label(Blocked(job) ?? (Jobs.Staffed(job) ? MetalActivity(job) : "Serve personale"), VillageUITheme.Body);
                VillageUITheme.Meter(GUILayoutUtility.GetRect(1, 16 * VillageUILayout.Scale),
                    job == Trade.CharcoalBurner ? state.burning / BurnSeconds : SmeltingProgress);
                DrawAssignment(job);
                return;
            }
            GUILayout.Label(Inventory, VillageUITheme.Muted);
            GUILayout.Label(Blocked(job) ?? (Jobs.Staffed(job) ? "Turno assegnato" : "Serve personale"), VillageUITheme.Body);
            VillageUITheme.Meter(GUILayoutUtility.GetRect(1, 16 * VillageUILayout.Scale),
                job == Trade.Miller ? state.milling / 12 : job == Trade.Baker ? state.baking / 16 : state.feeding / 30);
            DrawAssignment(job);
            if (Ready(Trade.Miller) || Ready(Trade.Breeder)) DrawAssignment(Trade.Porter);
        }
    }
}
