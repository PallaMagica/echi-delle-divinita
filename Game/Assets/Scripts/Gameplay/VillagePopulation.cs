using System;
using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>
    /// Tracks housing separately from arrivals so several houses do not spawn
    /// a large workforce at once.
    /// </summary>
    public sealed class VillagePopulation : MonoBehaviour
    {
        public const float ArrivalIntervalSeconds = 60f;
        private float arrivalTimer;
        private float foodTimer;
        [SerializeField, Min(1f)] private float foodConsumptionIntervalSeconds = 60f;
        public float FoodConsumptionIntervalSeconds => foodConsumptionIntervalSeconds;
        private ResourceLedger food;
        public bool Hungry => food != null && food.StoredFood < Current;
        public void SetFoodSupply(ResourceLedger supply) { food = supply; }
        public int Current { get; private set; }
        public int Capacity { get; private set; }
        public int AvailableHousing { get { return Mathf.Max(0, Capacity - Current); } }
        public int UnhousedResidents { get { return Mathf.Max(0, Current - Capacity); } }
        public event Action ResidentArrived;

        public void Initialize(int initialResidents, int initialCapacity)
        {
            Capacity = Mathf.Max(0, initialCapacity);
            // Founders are present before their shelters have been built.
            Current = Mathf.Max(0, initialResidents);
            arrivalTimer = 0f;
            foodTimer = 0f;
        }

        /// <summary>Each small house shelters one resident; only spare beds permit arrivals.</summary>
        public void AddHouse()
        {
            Capacity++;
        }

        /// <summary>Play-mode debug only: adds one resident and a matching temporary bed.</summary>
        public void DebugAddResident()
        {
            Capacity++;
            Current++;
            ResidentArrived?.Invoke();
        }

        private void Update()
        {
            foodTimer += Time.deltaTime;
            if (foodTimer >= foodConsumptionIntervalSeconds)
            {
                foodTimer -= foodConsumptionIntervalSeconds;
                if (food != null) food.ConsumeFood(Mathf.Min(Current, food.StoredFood));
            }
            if (Hungry) { arrivalTimer = 0; return; }
            if (AvailableHousing == 0)
            {
                arrivalTimer = 0f;
                return;
            }
            arrivalTimer += Time.deltaTime;
            if (arrivalTimer < ArrivalIntervalSeconds) return;
            arrivalTimer = 0f;
            Arrive();
        }

        private void Arrive()
        {
            if (AvailableHousing == 0 || Hungry) return;
            Current++;
            ResidentArrived?.Invoke();
        }
    }
}
