using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class VillageMarket
    {
        private readonly int BasePrice;

        public VillageMarket(int basePrice = 100)
        {
            if (basePrice < 2 || basePrice > 1000000) throw new ArgumentOutOfRangeException(nameof(basePrice));
            BasePrice = state.market = basePrice;
        }

        [Serializable]
        private struct Prices
        {
            // Zero means no constraint in the save. Public inputs use null instead.
            public long minimum, maximum, fixedPrice;

            public bool Valid => minimum >= 0 && maximum >= 0 && fixedPrice >= 0 &&
                (maximum == 0 || minimum <= maximum) &&
                (fixedPrice == 0 || (minimum == 0 && maximum == 0));

            public long Apply(long market)
            {
                if (fixedPrice > 0) return fixedPrice;
                if (maximum > 0 && market > maximum) return maximum;
                return Math.Max(minimum, market);
            }
        }

        [Serializable]
        private sealed class State
        {
            public int market;
            public Prices current, next;
            public List<int> buyers = new List<int>();
            public List<int> tooExpensive = new List<int>();
            public List<int> soldOut = new List<int>();
        }

        private State state = new State();
        private bool purchasing;

        public long PriceCents => state.current.Apply(state.market);
        public long MarketPriceCents => state.market;
        internal bool AlreadyBought(int id) => state.buyers.Contains(id);
        public int Sales => state.buyers.Count;
        public int BlockedByPrice => state.tooExpensive.Count;
        public int BlockedByStock => state.soldOut.Count;

        public bool TrySchedulePrices(long? minimum, long? maximum, long? fixedPrice)
        {
            if (minimum <= 0 || maximum <= 0 || fixedPrice <= 0) return false;
            var prices = new Prices
            {
                minimum = minimum ?? 0,
                maximum = maximum ?? 0,
                fixedPrice = fixedPrice ?? 0
            };
            if (!prices.Valid) return false;
            state.next = prices;
            ResetDraft();
            return true;
        }

        // The caller supplies spendable funds in household priority order and stock net of reserves.
        public bool TryBuy(int id, long availableCents, int availableBread, Func<long, bool> purchase)
        {
            if (purchasing || id <= 0 || purchase == null || state.buyers.Contains(id)) return false;
            long price = PriceCents;
            bool affordable = availableCents >= price;
            bool canBuy = affordable && availableBread > 0;
            if (canBuy)
            {
                purchasing = true;
                try
                {
                    if (!purchase(price)) return false;
                }
                finally
                {
                    purchasing = false;
                }
            }

            state.tooExpensive.Remove(id);
            state.soldOut.Remove(id);
            if (!affordable) state.tooExpensive.Add(id);
            else if (!canBuy) state.soldOut.Add(id);
            else state.buyers.Add(id);
            return canBuy;
        }

        public void CloseDay(bool salesAllowed, int availableBread)
        {
            if (salesAllowed)
            {
                // Round the new price to the nearest cent, including half cents on decreases.
                if (availableBread <= 0 && BlockedByStock > 0)
                    state.market = Math.Min(BasePrice * 2, (state.market * 11 + 5) / 10);
                else if (availableBread > Sales)
                    state.market = Math.Max(BasePrice / 2, (state.market * 9 + 5) / 10);
            }
            state.current = state.next;
            state.buyers.Clear();
            state.tooExpensive.Clear();
            state.soldOut.Clear();
        }

        public string ExportJson() => JsonUtility.ToJson(state);

        public static bool IsValid(string json) => new VillageMarket().TryRead(json, out _);

        public bool TryRestore(string json)
        {
            if (!TryRead(json, out var saved)) return false;
            state = saved;
            ResetDraft();
            return true;
        }

        private bool TryRead(string json, out State saved)
        {
            saved = new State { market = BasePrice };
            if (string.IsNullOrEmpty(json)) return true;
            try
            {
                saved = JsonUtility.FromJson<State>(json);
            }
            catch (ArgumentException)
            {
                return false;
            }

            if (saved == null || saved.market < BasePrice / 2 || saved.market > BasePrice * 2 ||
                !saved.current.Valid || !saved.next.Valid) return false;

            var seen = new HashSet<int>();
            foreach (var group in new[] { saved.buyers, saved.tooExpensive, saved.soldOut })
            {
                if (group == null) return false;
                foreach (int id in group)
                    if (id <= 0 || !seen.Add(id)) return false;
            }
            // Reject missing fields and numeric coercions, as in the treasury ledger.
            return JsonUtility.ToJson(saved) == json;
        }
    }
}
