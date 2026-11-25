using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class TreeResource : MonoBehaviour
        {
            private int remaining;
            private readonly Dictionary<int, int> reservations = new Dictionary<int, int>();
            private int totalHarvested;
            public event Action<TreeResource> Depleted;
            public int Remaining { get { return remaining; } }
            public int ReservedWood { get { var total = 0; foreach (var amount in reservations.Values) total += amount; return total; } }
            public int AvailableWood { get { return Mathf.Max(0, remaining - ReservedWood); } }
            public int TotalHarvested { get { return totalHarvested; } }
            public void Initialize(int stock)
            {
                remaining = Mathf.Max(0, stock);
                reservations.Clear();
                totalHarvested = 0;
            }
            public bool TryReserveOne(int ownerId)
            {
                if (ownerId == 0 || reservations.ContainsKey(ownerId) || AvailableWood <= 0) return false;
                reservations.Add(ownerId, 1);
                return true;
            }

            public bool IsReservedBy(int ownerId) { return reservations.ContainsKey(ownerId); }

            public bool TryHarvestReserved(int ownerId)
            {
                int reserved;
                if (!reservations.TryGetValue(ownerId, out reserved) || reserved <= 0 || remaining <= 0) return false;
                reservations.Remove(ownerId);
                remaining--;
                totalHarvested++;
                if (remaining == 0)
                {
                    Depleted?.Invoke(this);
                    // Destroy is deferred until end of frame; hide the tree now
                    // so a prepared site never appears over its last sprite.
                    gameObject.SetActive(false);
                    Destroy(gameObject);
                }
                return true;
            }

            public void ReleaseReservation(int ownerId) { reservations.Remove(ownerId); }
        }
}
