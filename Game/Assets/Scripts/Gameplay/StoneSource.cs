using UnityEngine;

namespace Echi.Gameplay
{
    // Owned by the world, including when its chunk is unloaded.
    public sealed class StoneSource
    {
        public Vector3Int Cell { get; }
        public Vector2 Position { get; }
        public int Remaining { get; private set; }
        public int Owner { get; private set; }
        public bool Loaded { get; set; }
        public StoneSource(Vector3Int cell, Vector2 position, int stock)
        { Cell = cell; Position = position; Remaining = stock; }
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
