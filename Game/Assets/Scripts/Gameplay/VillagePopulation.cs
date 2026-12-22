using System;
using UnityEngine;

namespace Echi.Gameplay
{
    public enum FoodSupplyState { Regular, LowStocks, Shortage }

    /// <summary>Housing, distributed food demand and arrivals, all measured in simulation time.</summary>
    public sealed class VillagePopulation : MonoBehaviour
    {
        public const float ArrivalIntervalSeconds = 60f;
        public const float FoodStatisticsWindowSeconds = 120f;
        [SerializeField, Min(1f)] private float foodConsumptionIntervalSeconds = 60f;
        [SerializeField, Min(0f)] private float foodRecoverySeconds = 15f;
        [SerializeField, Min(0f)] private float lowStockAutonomySeconds = 30f;
        private ResourceLedger food;
        private double foodProgress;
        private double arrivalTimer;
        private double recoveryRemaining;
        private int lastFoodDelivered;
        private readonly FoodHistory history = new FoodHistory();
        public VillageMorale Morale { get; private set; }

        public float FoodConsumptionIntervalSeconds => foodConsumptionIntervalSeconds;
        public float FoodRecoverySeconds => foodRecoverySeconds;
        public int Current { get; private set; }
        public int Capacity { get; private set; }
        public int PendingRations { get; private set; }
        public bool ArrivalsAllowed { get; private set; } = true;
        public bool RequireArrivalReserve { get; internal set; }
        public int ArrivalReserve => food == null ? 1 :
            Mathf.Clamp(Mathf.CeilToInt(RequiredFoodPerMinute * .5f), 1, food.CurrentFoodCapacity);
        private int RequiredForArrival => RequireArrivalReserve ? ArrivalReserve : 1;
        public void SetArrivalsAllowed(bool allowed) { ArrivalsAllowed = allowed; }
        public bool Hungry => PendingRations > 0;
        public int AvailableHousing => Mathf.Max(0, Capacity - Current);
        public int UnhousedResidents => Mathf.Max(0, Current - Capacity);
        public float ArrivalProgressSeconds => (float)arrivalTimer;
        public float RecoverySecondsRemaining => (float)recoveryRemaining;
        public float RequiredFoodPerMinute => Current * 60f / Mathf.Max(1f, foodConsumptionIntervalSeconds);
        public float DeliveredFoodPerMinute => history.DeliveredPerMinute;
        public float ConsumedFoodPerMinute => history.ConsumedPerMinute;
        public long MissedRationsRecently => history.Missed;
        public float StatisticsDurationSeconds => (float)Math.Min(history.Elapsed, FoodStatisticsWindowSeconds);
        public float FoodAutonomySeconds => Current <= 0 ? 0f :
            (food == null ? 0f : Mathf.Max(0, food.StoredFood - PendingRations)) * foodConsumptionIntervalSeconds / Current;
        public FoodSupplyState FoodState => Hungry ? FoodSupplyState.Shortage :
            Current > 0 && FoodAutonomySeconds < lowStockAutonomySeconds ? FoodSupplyState.LowStocks : FoodSupplyState.Regular;
        public bool CanWelcomeResident => ArrivalsAllowed && AvailableHousing > 0 && food != null && food.StoredFood >= RequiredForArrival &&
            !Hungry && recoveryRemaining <= .000001;
        public string FoodStatus => FoodState == FoodSupplyState.Shortage ? "Carenza alimentare" :
            FoodState == FoodSupplyState.LowStocks ? "Scorte basse" : "Regolare";
        public string ArrivalStatus
        {
            get
            {
                if (!ArrivalsAllowed) return "Arrivi sospesi dal sovrano";
                if (AvailableHousing == 0) return "Arrivi: nessun posto libero";
                if (Hungry) return "Arrivi sospesi: razioni in attesa";
                if (recoveryRemaining > .000001)
                    return "Ripresa alimentare: " + Mathf.CeilToInt((float)recoveryRemaining) + " s di gioco";
                if (food == null) return "Arrivi sospesi: deposito non disponibile";
                if (RequireArrivalReserve && food.StoredFood < ArrivalReserve && arrivalTimer + .000001 >= ArrivalIntervalSeconds)
                    return "Arrivo in attesa di scorte · " + food.StoredFood + "/" + ArrivalReserve + " razioni";
                if (food.StoredFood == 0 && arrivalTimer + .000001 >= ArrivalIntervalSeconds)
                    return "Arrivo in attesa di una razione disponibile";
                return "Prossimo arrivo fra " + Mathf.CeilToInt(Mathf.Max(0f,
                    ArrivalIntervalSeconds - (float)arrivalTimer) / (float)Morale.ArrivalRate) + " s di gioco";
            }
        }
        public event Action ResidentArrived;

        internal void Capture(VillageSnapshot data)
        {
            data.capacity = Capacity;
            data.pending = PendingRations;
            data.foodProgress = foodProgress;
            data.arrivals = arrivalTimer;
            data.recovery = recoveryRemaining;
            data.allowArrivals = ArrivalsAllowed;
            data.requireArrivalReserve = RequireArrivalReserve;
            Morale.Capture(data);
        }

        internal void Restore(VillageSnapshot data)
        {
            Initialize(data.residents.Length, data.capacity);
            PendingRations = data.pending;
            foodProgress = data.foodProgress;
            arrivalTimer = data.arrivals;
            recoveryRemaining = data.recovery;
            ArrivalsAllowed = data.allowArrivals;
            RequireArrivalReserve = data.requireArrivalReserve;
            Morale.Restore(data);
        }

        public void SetFoodSupply(ResourceLedger supply)
        {
            food = supply;
            lastFoodDelivered = food == null ? 0 : food.TotalFoodDeposited;
        }

        public void Initialize(int initialResidents, int initialCapacity)
        {
            Morale = new VillageMorale(this);
            ArrivalsAllowed = true;
            RequireArrivalReserve = false;
            Capacity = Mathf.Max(0, initialCapacity);
            Current = Mathf.Max(0, initialResidents);
            foodProgress = 0;
            arrivalTimer = 0;
            recoveryRemaining = 0;
            PendingRations = 0;
            lastFoodDelivered = food == null ? 0 : food.TotalFoodDeposited;
            history.Reset();
        }

        /// <summary>Each small house shelters one resident; only spare beds permit arrivals.</summary>
        public void AddHouse() { Capacity++; }

        internal void RecordDeath()
        {
            Current--;
            PendingRations = Math.Min(PendingRations, Current);
            if (Current == 0) foodProgress = 0;
        }

        internal void RecordBirth()
        {
            if (AvailableHousing <= 0) throw new InvalidOperationException("No bed for newborn");
            Current++;
            if (AvailableHousing == 0) arrivalTimer = 0;
        }

        /// <summary>Play-mode debug only: adds a resident and matching temporary bed.</summary>
        public void DebugAddResident()
        {
            Capacity++;
            Current++;
            ResidentArrived?.Invoke();
        }

        private void Update() { AdvanceSimulation(Time.deltaTime); }

        /// <summary>Advances the shared scheduler; no per-resident timer or frame allocation is needed.</summary>
        public void AdvanceSimulation(float simulationSeconds)
        {
            if (simulationSeconds <= 0f || float.IsNaN(simulationSeconds) || float.IsInfinity(simulationSeconds)) return;
            // Normal Unity frames take one step. Larger advances retain recovery and statistics timing.
            var remaining = (double)simulationSeconds;
            while (remaining > .000000001)
            {
                var step = Math.Min(1d, remaining);
                AdvanceStep(step);
                remaining -= step;
            }
        }

        private void AdvanceStep(double seconds)
        {
            history.Advance(seconds);
            var delivered = food == null ? 0 : Math.Max(0, food.TotalFoodDeposited - lastFoodDelivered);
            lastFoodDelivered = food == null ? 0 : food.TotalFoodDeposited;
            var consumed = PayRations(PendingRations);
            PendingRations -= consumed;

            foodProgress += Current * seconds / Math.Max(1d, foodConsumptionIntervalSeconds);
            var due = (int)Math.Floor(foodProgress + .00000001);
            foodProgress = Math.Max(0d, foodProgress - due);
            var paid = PayRations(due);
            consumed += paid;
            var missing = due - paid;
            // At most one outstanding ration per resident. Older missed meals remain only in statistics.
            PendingRations = (int)Math.Min(Current, (long)PendingRations + missing);
            history.Record(delivered, consumed, missing);

            var eligibleSeconds = seconds;
            if (Hungry)
            {
                recoveryRemaining = foodRecoverySeconds;
                eligibleSeconds = 0;
            }
            else if (recoveryRemaining > 0)
            {
                eligibleSeconds = Math.Max(0d, seconds - recoveryRemaining);
                recoveryRemaining = Math.Max(0d, recoveryRemaining - seconds);
            }

            Morale.Advance(seconds);
            if (!ArrivalsAllowed) return;
            if (AvailableHousing == 0) { arrivalTimer = 0; return; }
            // A shortage pauses the interval rather than discarding progress already earned.
            if (food == null || Hungry || recoveryRemaining > .000001) return;
            arrivalTimer = Math.Min(ArrivalIntervalSeconds, arrivalTimer + eligibleSeconds * Morale.ArrivalRate);
            if (arrivalTimer + .000001 < ArrivalIntervalSeconds) return;
            if (food.StoredFood < RequiredForArrival) return;
            arrivalTimer = 0;
            Current++;
            ResidentArrived?.Invoke();
        }

        private int PayRations(int requested)
        {
            if (food == null || requested <= 0) return 0;
            var paid = Math.Min(requested, food.StoredFood);
            return paid > 0 && food.ConsumeFood(paid) ? paid : 0;
        }

        /// <summary>Fixed one-second buckets: bounded memory and constant work on ordinary frames.</summary>
        private sealed class FoodHistory
        {
            private struct Bucket { public long Delivered, Consumed, Missed; }
            private readonly Bucket[] buckets = new Bucket[(int)FoodStatisticsWindowSeconds];
            private long currentSecond;
            private long delivered;
            private long consumed;
            public long Missed { get; private set; }
            public double Elapsed { get; private set; }
            private double Duration => Math.Max(1d, Math.Min(FoodStatisticsWindowSeconds, Elapsed));
            public float DeliveredPerMinute => (float)(delivered * 60d / Duration);
            public float ConsumedPerMinute => (float)(consumed * 60d / Duration);

            public void Reset()
            {
                Array.Clear(buckets, 0, buckets.Length);
                currentSecond = delivered = consumed = Missed = 0;
                Elapsed = 0;
            }
            public void Advance(double seconds)
            {
                Elapsed += seconds;
                var second = (long)Math.Floor(Elapsed);
                while (currentSecond < second)
                {
                    currentSecond++;
                    var index = (int)(currentSecond % buckets.Length);
                    delivered -= buckets[index].Delivered;
                    consumed -= buckets[index].Consumed;
                    Missed -= buckets[index].Missed;
                    buckets[index] = default;
                }
            }
            public void Record(int received, int used, int missing)
            {
                var index = (int)(currentSecond % buckets.Length);
                buckets[index].Delivered += received;
                buckets[index].Consumed += used;
                buckets[index].Missed += missing;
                delivered += received;
                consumed += used;
                Missed += missing;
            }
        }
    }
}
