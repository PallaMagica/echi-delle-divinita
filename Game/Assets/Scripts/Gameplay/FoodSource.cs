using UnityEngine;

namespace Echi.Gameplay
{
    // Owned by the world, including when its chunk is unloaded.
    public sealed class FoodSource
    {
        public Vector3Int Cell { get; }
        public Vector2 Position { get; }
        public int Remaining { get; private set; }
        public int Owner { get; private set; }
        public bool Loaded { get; set; }
        public bool Regrows { get; private set; }
        private readonly int capacity;
        public float RegrowthSeconds { get; }
        private float regrowthTimer;
        internal int Capacity => capacity;
        internal float RegrowthTimer => regrowthTimer;
        internal void Restore(int amount, float timer) { Remaining = amount; regrowthTimer = timer; }
        public const float BerryRegrowthSeconds = 30f;
        public FoodSource(Vector3Int cell, Vector2 position, int stock, bool regrows = false, float regrowthSeconds = BerryRegrowthSeconds)
        { Cell = cell; Position = position; Remaining = capacity = Mathf.Max(0, stock); Regrows = regrows; RegrowthSeconds = Mathf.Max(.1f, regrowthSeconds); }
        // World time advances even while a source's chunk is unloaded.
        public bool AdvanceRegrowth(float seconds)
        {
            if (!Regrows || Remaining >= capacity || seconds <= 0f) return false;
            regrowthTimer += seconds;
            var grown = Mathf.Min(capacity - Remaining, Mathf.FloorToInt(regrowthTimer / RegrowthSeconds));
            if (grown == 0) return false;
            Remaining += grown;
            regrowthTimer = Remaining == capacity ? 0f : regrowthTimer - grown * RegrowthSeconds;
            return true;
        }
        public void ClearPermanently()
        { Regrows = false; Remaining = 0; Owner = 0; Loaded = false; regrowthTimer = 0f; }
        public bool Reserve(int owner)
        {
            if (!Loaded || Remaining <= 0 || Owner != 0 || owner == 0) return false;
            Owner = owner;
            return true;
        }
        public bool Harvest(int owner)
        {
            if (!Loaded || Owner != owner || owner == 0 || Remaining <= 0) return false;
            Remaining--;
            Owner = 0;
            return true;
        }
        public void Release(int owner) { if (Owner == owner) Owner = 0; }
    }
}
