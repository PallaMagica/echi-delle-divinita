using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class CaravanTrade
    {
        public string ExportJson() => JsonUtility.ToJson(state);

        public bool TryRestore(string json)
        {
            State saved;
            if (string.IsNullOrEmpty(json)) saved = new CaravanTrade(seed).state;
            else
            {
                try { saved = JsonUtility.FromJson<State>(json); }
                catch (ArgumentException) { return false; }
                if (!Valid(saved)) return false;
            }
            state = saved;
            selectedCity = -1;
            selectedVisit = -1;
            return true;
        }

        private static bool Valid(State saved)
        {
            if (saved == null || saved.version != 1 || saved.visits < 0 ||
                saved.visits == int.MaxValue || !ValidCargo(saved.visitor) ||
                saved.demand?.Length != Size || saved.routes == null || saved.routes.Count > 3 ||
                saved.log == null || saved.log.Count > 32) return false;
            if (saved.visits == 0)
            {
                if (saved.present || saved.time != 0) return false;
            }
            else if (!(saved.time > 0 && saved.time <= (saved.present ? Visit : 180))) return false;
            for (int i = 0; i < Size; i++)
                if (saved.demand[i] < 0 || (saved.demand[i] > 0 && saved.visitor.buy[i] == 0)) return false;

            var ids = new HashSet<int>();
            foreach (var route in saved.routes)
            {
                if (route == null || (uint)route.id > 2 || !ids.Add(route.id) ||
                    !(route.leg >= 2 && route.leg <= 112 && route.leg % 2 == 0) ||
                    (uint)route.phase > (uint)Phase.Returning || !ValidCargo(route.cargo) ||
                    route.orders == null || route.orders.Count > Size || route.log == null ||
                    route.log.Count > 32 || (route.revoked && route.orders.Count != 0)) return false;
                if (route.phase == Phase.Idle)
                {
                    if (route.time != 0 || !route.suspended || route.revoked) return false;
                }
                else if (!(route.time > 0 && route.time <= (route.phase == Phase.Visiting ? Visit : route.leg)))
                    return false;
                if (route.phase == Phase.Outbound && route.processed) return false;
                var items = new HashSet<TradeItem>();
                foreach (var order in route.orders)
                    if (order == null || (uint)order.item >= Size || !items.Add(order.item) ||
                        order.quantity < 1 || order.price < 1 || order.priority < 1 || order.priority > 9)
                        return false;
                route.orders.Sort(CompareOrders);
            }
            return true;
        }

        private static bool ValidCargo(TradeCargo cargo)
        {
            if (cargo == null || cargo.cash < 0 || cargo.buy?.Length != Size ||
                cargo.sell?.Length != Size || cargo.stock?.Length != Size) return false;
            for (int i = 0; i < Size; i++)
                if (cargo.stock[i] < 0 || cargo.buy[i] < 0 || cargo.sell[i] < 0 ||
                    (cargo.buy[i] > 0 && cargo.sell[i] > 0)) return false;
            return true;
        }
    }
}
