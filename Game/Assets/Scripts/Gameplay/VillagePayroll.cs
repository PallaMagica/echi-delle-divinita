using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class VillagePayroll
    {
        public enum Tax { None, Flat, Progressive }

        // Base jobs followed by Trade in enum order, including the merchant.
        private static readonly int[] Defaults = InitialRates();
        private const int PreviousJobs = 17;

        private static int[] InitialRates()
        {
            int[] rates = { 0, 200, 300, 200, 200, 200, 400, 300, 300, 300, 200, 400, 400, 300, 400, 400, 300 };
            Array.Resize(ref rates, 7 + (int)Trade.Guard);
            for (int i = PreviousJobs; i < rates.Length; i++) rates[i] = 300;
            rates[6 + (int)Trade.Doctor] = 400;
            return rates;
        }

        private static void Upgrade(Policy policy)
        {
            if (policy?.rates?.Length != PreviousJobs && policy?.rates?.Length != 7 + (int)Trade.CraftPorter &&
                policy?.rates?.Length != 7 + (int)Trade.Caretaker) return;
            var rates = (int[])Defaults.Clone();
            policy.rates.CopyTo(rates, 0);
            policy.rates = rates;
        }
        private const int MaxRate = 9900;

        [Serializable]
        private sealed class Policy
        {
            public int[] rates = (int[])Defaults.Clone();
            public Tax tax;

            public Policy Copy() => new Policy { rates = (int[])rates.Clone(), tax = tax };

            public bool Valid => rates != null && rates.Length == Defaults.Length && rates[0] == 0 &&
                Array.TrueForAll(rates, rate => rate >= 0 && rate <= MaxRate) && Enum.IsDefined(typeof(Tax), tax);
        }

        [Serializable]
        private sealed class Accrual
        {
            public int id;
            public double weightedSeconds;
            // Keep fractional cents across frames and job changes.
            public int Gross => (int)Math.Floor(weightedSeconds / VillageLife.DaySeconds + .5 + 1e-9);
        }

        [Serializable]
        private sealed class Claim
        {
            public int id, gross, paid, withheld;
            [NonSerialized] public int target;

            public int Cost(int cumulative, Tax tax) =>
                cumulative - paid - (Withholding(cumulative, tax) - withheld);
        }

        [Serializable]
        private sealed class Day
        {
            public Tax tax;
            public List<Claim> claims = new List<Claim>();
        }

        [Serializable]
        private sealed class State
        {
            public Policy current = new Policy(), next = new Policy();
            public List<Accrual> today = new List<Accrual>();
            public List<Day> days = new List<Day>();
        }

        private State state = new State();
        private readonly Dictionary<int, Accrual> workers = new Dictionary<int, Accrual>();
        private VillageTreasury lastTreasury;
        private long accrued, overdue;
        public long ArrearsCents => overdue;

        public long MilitaryPay(int militia, int guards, bool net)
        {
            long Rate(Trade role)
            {
                int gross = state.current.rates[6 + (int)role];
                return net ? gross - Withholding(gross, state.current.tax) : gross;
            }
            return militia * Rate(Trade.Militia) + guards * Rate(Trade.Guard);
        }

        public long DailyNetCents(int[] counts)
        {
            if (counts == null) return 0;
            long cost = 0;
            for (int i = 1; i < Math.Min(counts.Length, state.current.rates.Length); i++)
            {
                int rate = state.current.rates[i];
                cost += (long)Math.Max(0, counts[i]) * (rate - Withholding(rate, state.current.tax));
            }
            return cost;
        }

        public long ReservedCents => accrued + overdue;

        public bool TryScheduleRate(int job, int cents)
        {
            if (job <= 0 || job >= Defaults.Length || cents < 0 || cents > MaxRate) return false;
            state.next.rates[job] = cents;
            draft = null;
            return true;
        }

        public bool TryScheduleTax(Tax tax)
        {
            if (!Enum.IsDefined(typeof(Tax), tax)) return false;
            state.next.tax = tax;
            draft = null;
            return true;
        }

        private static int Withholding(int gross, Tax tax)
        {
            if (tax == Tax.None) return 0;
            int tenths = tax == Tax.Flat ? gross :
                2 * Math.Max(0, Math.Min(300, gross) - 200) + 3 * Math.Max(0, gross - 300);
            return (tenths + 5) / 10;
        }

        public void Accrue(int id, int job, double seconds)
        {
            if (id <= 0 || job <= 0 || job >= Defaults.Length || !(seconds > 0) || double.IsInfinity(seconds)) return;
            int rate = state.current.rates[job];
            if (rate == 0) return;
            if (!workers.TryGetValue(id, out var entry))
            {
                entry = new Accrual { id = id };
                workers.Add(id, entry);
                state.today.Add(entry);
            }
            int previous = entry.Gross;
            entry.weightedSeconds = Math.Min(MaxRate * VillageLife.DaySeconds, entry.weightedSeconds + rate * seconds);
            accrued += entry.Gross - previous;
        }

        public void CloseDay()
        {
            var day = new Day { tax = state.current.tax };
            foreach (var entry in state.today)
                if (entry.Gross > 0) day.claims.Add(new Claim { id = entry.id, gross = entry.Gross });
            if (day.claims.Count > 0)
            {
                day.claims.Sort((a, b) => a.id.CompareTo(b.id));
                state.days.Add(day);
            }
            overdue += accrued;
            accrued = 0;
            workers.Clear();
            state.today.Clear();
            state.current = state.next.Copy();
        }

        // Find the largest common fraction of the original gross affordable after tax.
        // Using cumulative targets keeps tiny successive payments proportional.
        private const long Scale = 1000000000;
        private static int Target(Claim claim, long fraction) =>
            Math.Max(claim.paid, (int)((claim.gross * fraction + Scale / 2) / Scale));

        private static long Cost(Day day, long fraction)
        {
            long cost = 0;
            foreach (var claim in day.claims) cost += claim.Cost(Target(claim, fraction), day.tax);
            return cost;
        }

        private static long Allocate(Day day, long balance)
        {
            long low = 0, high = Scale;
            if (Cost(day, high) <= balance) low = high;
            while (low < high)
            {
                long mid = (low + high + 1) / 2;
                if (Cost(day, mid) <= balance) low = mid;
                else high = mid - 1;
            }

            long net = Cost(day, low);
            foreach (var claim in day.claims)
            {
                claim.target = Target(claim, low);
                // Split a tie at the next cent by stable citizen ID.
                if (low < Scale && Target(claim, low + 1) > claim.target)
                {
                    int extra = claim.Cost(claim.target + 1, day.tax) - claim.Cost(claim.target, day.tax);
                    if (net + extra <= balance)
                    {
                        claim.target++;
                        net += extra;
                    }
                }
                // A last cent may be entirely withheld after the tie-break.
                if (claim.target == claim.gross - 1 &&
                    claim.Cost(claim.gross, day.tax) == claim.Cost(claim.target, day.tax))
                    claim.target++;
            }
            return net;
        }

        public void Settle(VillageTreasury treasury, Action<int, long> payNet)
        {
            if (treasury == null || payNet == null) return;
            lastTreasury = treasury;
            while (state.days.Count > 0 && treasury.BalanceCents > 0)
            {
                Day day = state.days[0];
                long net = Allocate(day, treasury.BalanceCents);
                long gross = 0;
                foreach (var claim in day.claims) gross += claim.target - claim.paid;
                if (!treasury.TryDebit(net, $"Paghe · lordo {Money(gross)} · imposte {Money(gross - net)}")) return;
                overdue -= gross;
                foreach (var claim in day.claims)
                {
                    int amount = claim.Cost(claim.target, day.tax);
                    claim.paid = claim.target;
                    claim.withheld = Withholding(claim.paid, day.tax);
                    if (amount > 0) payNet(claim.id, amount);
                }
                day.claims.RemoveAll(claim => claim.paid == claim.gross);
                // An estate without heirs may immediately return this payment to the treasury.
                if (day.claims.Count == 0) state.days.RemoveAt(0);
            }
        }

        internal bool AllClaimsKnown(VillageHouseholds families)
        {
            foreach (var entry in state.today)
                if (!families.Contains(entry.id)) return false;
            foreach (var day in state.days)
                foreach (var claim in day.claims)
                    if (!families.Contains(claim.id)) return false;
            return true;
        }

        internal bool HasArrears(int id)
        {
            if (overdue == 0) return false;
            // CloseDay and save validation guarantee ascending resident IDs.
            foreach (var day in state.days)
            {
                int lo = 0, hi = day.claims.Count - 1;
                while (lo <= hi)
                {
                    int mid = lo + (hi - lo) / 2;
                    var claim = day.claims[mid];
                    if (claim.id == id) return true;
                    if (claim.id < id) lo = mid + 1;
                    else hi = mid - 1;
                }
            }
            return false;
        }

        public string Describe(int id)
        {
            int gross = workers.TryGetValue(id, out var entry) ? entry.Gross : 0;
            int tax = Withholding(gross, state.current.tax);
            long debt = 0, net = 0;
            foreach (var day in state.days)
                foreach (var claim in day.claims)
                    if (claim.id == id)
                    {
                        debt += claim.gross - claim.paid;
                        net += claim.Cost(claim.gross, day.tax);
                    }
            return $"Oggi · lordo {Money(gross)} · trattenuta {Money(tax)} · netto {Money(gross - tax)}" +
                (debt == 0 ? "" : $"\nArretrati · lordo {Money(debt)} · netto {Money(net)}");
        }

        public string ExportJson() => JsonUtility.ToJson(state);

        public static bool IsValid(string json) => TryRead(json, out _);

        public bool TryRestore(string json)
        {
            if (!TryRead(json, out var saved)) return false;
            state = saved;
            draft = null;
            lastTreasury = null;
            workers.Clear();
            accrued = overdue = 0;
            foreach (var entry in state.today)
            {
                workers.Add(entry.id, entry);
                accrued += entry.Gross;
            }
            foreach (var day in state.days)
                foreach (var claim in day.claims) overdue += claim.gross - claim.paid;
            return true;
        }

        private static bool TryRead(string json, out State saved)
        {
            saved = new State();
            if (string.IsNullOrEmpty(json)) return true;
            try { saved = JsonUtility.FromJson<State>(json); }
            catch (ArgumentException) { return false; }
            if (saved == null || saved.today == null || saved.days == null || !SnapshotTimes.Match(json, JsonUtility.ToJson(saved))) return false;
            Upgrade(saved.current);
            Upgrade(saved.next);
            if (saved.current?.Valid != true || saved.next?.Valid != true) return false;

            var ids = new HashSet<int>();
            foreach (var entry in saved.today)
                if (entry == null || entry.id <= 0 || !ids.Add(entry.id) || !(entry.weightedSeconds > 0) ||
                    entry.weightedSeconds > MaxRate * VillageLife.DaySeconds) return false;
            foreach (var day in saved.days)
            {
                if (day?.claims == null || day.claims.Count == 0 || !Enum.IsDefined(typeof(Tax), day.tax)) return false;
                int previous = 0;
                foreach (var claim in day.claims)
                {
                    if (claim == null || claim.id <= previous || claim.gross > MaxRate ||
                        claim.paid < 0 || claim.paid >= claim.gross ||
                        claim.withheld != Withholding(claim.paid, day.tax)) return false;
                    previous = claim.id;
                }
            }
            return true;
        }
    }
}
