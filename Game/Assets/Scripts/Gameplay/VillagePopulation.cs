using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>
    /// Tracks residents separately from workers. A completed house increases both the
    /// village capacity and the number of residents that answer the settlement's call.
    /// </summary>
    public sealed class VillagePopulation : MonoBehaviour
    {
        public int Current { get; private set; }
        public int Capacity { get; private set; }
        public int AvailableHousing { get { return Mathf.Max(0, Capacity - Current); } }

        public void Initialize(int initialResidents, int initialCapacity)
        {
            Capacity = Mathf.Max(0, initialCapacity);
            Current = Mathf.Clamp(initialResidents, 0, Capacity);
        }

        public void AddHousingAndResidents(int capacityIncrease, int arrivingResidents)
        {
            Capacity += Mathf.Max(0, capacityIncrease);
            Current = Mathf.Min(Capacity, Current + Mathf.Max(0, arrivingResidents));
        }
    }
}
