using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    // One economic day runs from 06:00 to 06:00, independently of the midnight season change.
    public sealed class VillageEconomy
    {
        private readonly PrototypeBootstrap village;
        private VillageTreasury Treasury => village.TradeOffer.Treasury;
        public VillageHouseholds Families { get; } = new VillageHouseholds();
        public VillageCrafts Crafts { get; } = new VillageCrafts();
        public CityShopping Shopping { get; } = new CityShopping();
        public VillageMarket Market { get; } = new VillageMarket();
        public VillagePayroll Payroll { get; } = new VillagePayroll();
        public bool WagesActive { get; private set; }
        public const int DailyExportLimit = 50;
        public int ExportedBread { get; private set; }
        public int BreadReserve { get; private set; }
        public int ReserveSeconds { get; private set; } = 30;
        private bool openedToday;
        private float serviceSeconds;
        private double lastServiceTime = -1;
        private readonly Dictionary<int, long> earmarked = new Dictionary<int, long>();
        private IReadOnlyList<WorkerController> knownResidents;
        private int knownAdults, knownRetirees;
        private bool FoodSafe => !village.Population.Hungry && village.Population.RecoverySecondsRemaining <= 0;
        public bool Open => village.Jobs.Staffed(Trade.Merchant) && Time.timeAsDouble - lastServiceTime <= Time.deltaTime + .00001;
        public int AvailableBread => !FoodSafe ? 0 : Math.Max(0, Math.Min(village.Resources.Bread - BreadReserve,
            village.Resources.StoredFood - Mathf.CeilToInt(village.Population.RequiredFoodPerMinute * (ReserveSeconds / 60f))));

        internal VillageEconomy(PrototypeBootstrap owner) => village = owner;

        public bool Activate()
        {
            if (WagesActive || village.Development.Era < 3 || village.Development.Production.Market?.IsComplete != true)
                return false;
            WagesActive = true;
            Sync();
            return true;
        }

        // Residents is replaced on every arrival, birth and death. Age transitions change workforce counts.
        private void Sync()
        {
            var people = village.Residents;
            int adults = village.Jobs.WorkforceCount;
            if (knownResidents == people && knownAdults == adults && knownRetirees == village.Life.Retirees) return;
            knownResidents = people;
            knownAdults = adults;
            knownRetirees = village.Life.Retirees;
            Families.Sync(people, Treasury);
            Shopping.Sync(people, Families);
        }

        internal void Advance(double elapsed, double seconds)
        {
            if (WagesActive) Sync();
            while (seconds > 0)
            {
                double remaining = VillageLife.DaySeconds - elapsed % VillageLife.DaySeconds;
                double step = Math.Min(remaining, seconds);
                if (WagesActive) village.Jobs.AccrueWages(Payroll, step);
                Crafts.Advance(step, village.Life.Climate.At(elapsed).Season, village.Resources.GranaryActive);
                Shopping.Advance(step);
                elapsed += step;
                seconds -= step;
                if (step < remaining) break;
                Market.CloseDay(openedToday && FoodSafe, AvailableBread);
                Shopping.CloseDay(openedToday, Crafts);
                ExportedBread = 0;
                openedToday = false;
                Payroll.CloseDay();
                Settle();
            }
        }

        internal void Settle()
        {
            if (!WagesActive) return;
            Sync();
            Payroll.Settle(Treasury, Pay);
        }

        private void Pay(int id, long amount) => Families.Pay(id, amount, Treasury);

        public void SetReserveSeconds(int seconds) => ReserveSeconds = Mathf.Clamp(seconds, 30, 300);

        public void SetBreadReserve(int count) =>
            BreadReserve = Mathf.Clamp(count, 0, village.Resources.CurrentFoodCapacity);

        // Interim external buyer until caravans arrive. Never consume a reserved ration.
        public int ExportLimit => Open ? Math.Min(AvailableBread, DailyExportLimit - ExportedBread) : 0;

        public bool Export(int count)
        {
            if (count < 1 || count > ExportLimit || !Treasury.TryCredit(200L * count, $"Esportazione · {count} pane"))
                return false;
            ExportedBread += count;
            village.Resources.SellBread(count);
            Settle();
            return true;
        }

        internal void Serve(float seconds)
        {
            if (seconds <= 0) return;
            lastServiceTime = Time.timeAsDouble;
            if (!WagesActive) return;
            openedToday = true;
            serviceSeconds += seconds;
            if (serviceSeconds < 3) return;
            serviceSeconds %= 3;
            Sync();
            Shopping.Serve(this, Treasury, village.Life.Forecast.Season,
                village.Development.Production.Site(Trade.Tailor)?.IsComplete == true, FoodSafe);
            earmarked.Clear();
            for (int group = 0; group < 3; group++)
            {
                var people = village.Residents;
                for (int i = 0; i < people.Count; i++)
                {
                    var person = people[i].Routine;
                    if ((person.IsChild ? 0 : person.Retired ? 1 : 2) != group) continue;
                    int id = person.EconomyId;
                    if (!FoodSafe || Market.AlreadyBought(id) || Shopping.HadExtra(id)) continue;
                    int bread = AvailableBread;
                    long funds = bread > 0 ? Families.Available(id) : Families.QuoteDemand(id, Market.PriceCents, earmarked);
                    if (Market.TryBuy(id, Shopping.Spendable(id, funds), bread, price => Purchase(id, price)))
                        Shopping.RecordBread(id);
                }
            }
            Shopping.EndService(Families);
            Settle();
        }

        private bool Purchase(int id, long price)
        {
            if (AvailableBread == 0 || price > long.MaxValue - Treasury.BalanceCents || !Families.TrySpend(id, price))
                return false;
            Treasury.TryCredit(price, "Mercato · pane extra");
            village.Resources.SellBread(1);
            return true;
        }

        internal void Capture(VillageSnapshot data)
        {
            if (village.Development.Era < 3) return;
            if (WagesActive) Sync();
            village.Health.Reconcile();
            data.wagesActive = WagesActive;
            data.households = Families.ExportJson();
            data.payroll = Payroll.ExportJson();
            data.market = Market.ExportJson();
            data.crafts = Crafts.ExportJson();
            data.shopping = Shopping.ExportJson();
            data.marketOpenedToday = openedToday;
            data.exportedBread = ExportedBread;
            data.breadReserve = BreadReserve;
            data.marketReserveSeconds = ReserveSeconds;
            data.serviceSeconds = serviceSeconds;
        }

        internal static bool Valid(VillageSnapshot data)
        {
            if ((uint)data.exportedBread > DailyExportLimit || data.breadReserve < 0 ||
                data.breadReserve > data.foodCapacity || (uint)data.marketReserveSeconds > 300 ||
                 !(data.serviceSeconds >= 0 && data.serviceSeconds < 3) ||
                !VillageCrafts.IsValid(data.crafts) || !new CityShopping().TryRestore(data.shopping) ||
                !VillageMarket.IsValid(data.market)) return false;
            if (data.wagesActive && (data.era < 3 || string.IsNullOrEmpty(data.households) ||
                string.IsNullOrEmpty(data.payroll) || string.IsNullOrEmpty(data.market) ||
                string.IsNullOrEmpty(data.treasury))) return false;
            var families = new VillageHouseholds();
            var payroll = new VillagePayroll();
            var health = new VillageHealth(null);
            return families.TryRestore(data.households) && health.TryRestore(data.health) && health.Matches(families) &&
                payroll.TryRestore(data.payroll) &&
                (!data.wagesActive || families.Matches(data.residents)) && payroll.AllClaimsKnown(families);
        }

        internal void Restore(VillageSnapshot data)
        {
            if (!Crafts.TryRestore(data.crafts) || !Shopping.TryRestore(data.shopping) ||
                !Families.TryRestore(data.households) || !Payroll.TryRestore(data.payroll) || !Market.TryRestore(data.market))
                throw new System.IO.InvalidDataException();
            WagesActive = data.wagesActive;
            openedToday = data.marketOpenedToday;
            ExportedBread = data.exportedBread;
            BreadReserve = data.breadReserve;
            SetReserveSeconds(data.marketReserveSeconds);
            serviceSeconds = data.serviceSeconds;
            if (WagesActive) Sync();
        }
    }
}
