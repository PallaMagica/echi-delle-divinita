using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class TreeResource : MonoBehaviour
        {
            private int remaining;
            private int capacity;
            private float regrowSeconds;
            private float regrowTimer;
            private SpriteRenderer visual;
            private readonly Dictionary<int, int> reservations = new Dictionary<int, int>();
            private int totalHarvested;
            private int totalRegenerated;
            public int Remaining { get { return remaining; } }
            public int ReservedWood { get { var total = 0; foreach (var amount in reservations.Values) total += amount; return total; } }
            public int AvailableWood { get { return Mathf.Max(0, remaining - ReservedWood); } }
            public int TotalHarvested { get { return totalHarvested; } }
            public int TotalRegenerated { get { return totalRegenerated; } }
            public void Initialize(int stock, float regrow)
            {
                capacity = Mathf.Max(0, stock);
                remaining = capacity;
                regrowSeconds = Mathf.Max(.1f, regrow);
                reservations.Clear();
                totalHarvested = 0;
                totalRegenerated = 0;
            }
            public void SetVisual(SpriteRenderer renderer) { visual = renderer; }
            private void Update()
            {
                if (remaining >= capacity) return;
                regrowTimer += Time.deltaTime;
                if (regrowTimer >= regrowSeconds)
                {
                    totalRegenerated += capacity - remaining;
                    remaining = capacity;
                    regrowTimer = 0;
                    if (visual != null) visual.enabled = true;
                }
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
                regrowTimer = 0;
                if (remaining == 0 && visual != null) visual.enabled = false;
                return true;
            }

            public void ReleaseReservation(int ownerId) { reservations.Remove(ownerId); }
        }
}
