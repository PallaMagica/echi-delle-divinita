using System;
using System.Collections.Generic;

namespace Echi.Gameplay
{
    public sealed partial class CaravanTrade
    {
        internal const int Visit = 60;
        private const string Traveller = "Carovana itinerante";
        private const int Size = TradeCatalog.Count;

        [Serializable]
        private sealed class Order
        {
            public TradeItem item;
            public bool import;
            public int quantity, price, priority;
        }

        private enum Phase { Idle, Outbound, Visiting, Returning }

        [Serializable]
        private sealed class Route
        {
            public int id;
            public Phase phase;
            public double time, leg;
            public bool suspended, revoked, processed;
            public TradeCargo cargo = new TradeCargo();
            public List<Order> orders = new List<Order>();
            public List<string> log = new List<string>();
        }

        [Serializable]
        private sealed class State
        {
            public int version, visits;
            public bool present;
            public double time;
            public TradeCargo visitor = new TradeCargo();
            // The itinerant buyer has a per-item quota in addition to its purse.
            public int[] demand = new int[Size];
            public List<string> log = new List<string>();
            public List<Route> routes = new List<Route>();
        }

        private readonly int seed;
        private State state;
        internal double VisitorRemaining => state.present ? state.time : 0;
        public bool Started => state != null && state.visits > 0;

        public CaravanTrade(int seed)
        {
            this.seed = seed;
            Legacy(0, 0);
        }

        public void Legacy(int woodSold, int stoneBought)
        {
            if (Started) return;
            state = new State { version = 1 };
            Offer(TradeItem.Bread, false, 200, 25);
            Offer(TradeItem.Wood, false, 100, 6 - Math.Clamp(woodSold, 0, 6));
            Offer(TradeItem.Stone, true, 300, 2 - Math.Clamp(stoneBought, 0, 2));
        }

        private void Offer(TradeItem item, bool import, int price, int quantity)
        {
            int i = (int)item;
            var cargo = state.visitor;
            if (import)
            {
                cargo.sell[i] = price;
                cargo.stock[i] = quantity;
            }
            else
            {
                cargo.buy[i] = price;
                state.demand[i] = quantity;
                cargo.cash += price * quantity;
            }
        }

        // Base prices in TradeItem order. Rotate the catalogue to cover every good
        // in four visits regardless of seed or previous transactions.
        private static readonly int[] Prices = new int[Size] {
            200, 100, 300, 400, 150, 300, 450, 200, 250, 300, 800,
            950, 100, 250, 300, 200, 500, 300, 450, 500, 650, 100
        };

        private void Arrive(ITradePort port)
        {
            if (Started)
            {
                state.visitor = new TradeCargo();
                Array.Clear(state.demand, 0, Size);
                var random = new System.Random(unchecked(seed + state.visits * 7919));
                for (int i = 0; i < Size; i++)
                {
                    var item = (TradeItem)i;
                    int slot = (i + state.visits) % 4;
                    if (item != TradeItem.Bread && slot > 1) continue;
                    bool import = item == TradeItem.Stone || item == TradeItem.Copper ||
                        item == TradeItem.Clay || item == TradeItem.Wool || item == TradeItem.Olives ||
                        (slot == 1 && (item == TradeItem.Cloth || item == TradeItem.Oil));
                    Offer(item, import, Prices[i] * random.Next(8, 13) / 10,
                        item == TradeItem.Bread ? random.Next(20, 36) : random.Next(3, 11));
                }
            }
            state.visits++;
            state.time = Visit;
            state.present = true;
            port.Report("Carovana itinerante al mercato per 60 secondi.");
        }

        public void Advance(double seconds, ITradePort port)
        {
            if (!(seconds > 0) || double.IsInfinity(seconds)) return;
            if (!Started && port.Open) Arrive(port);
            if (Started)
            {
                double remaining = seconds;
                while (remaining >= state.time)
                {
                    remaining -= state.time;
                    if (state.present)
                    {
                        state.present = false;
                        state.time = new System.Random(unchecked(seed + state.visits * 3571)).Next(90, 181);
                    }
                    else Arrive(port);
                }
                state.time -= remaining;
            }
            foreach (var route in state.routes) AdvanceRoute(route, seconds, port);
            state.routes.RemoveAll(r => r.revoked && r.phase == Phase.Idle);
        }

        private Route Find(int id) => state.routes.Find(r => r.id == id);
        // Seconds relative to arrival at our market. No separate animation state in saves.
        internal double? MarketTime(int id)
        {
            foreach (var route in state.routes)
            {
                if (route.id != id) continue;
                return route.phase switch
                {
                    Phase.Outbound => -route.time,
                    Phase.Visiting => Visit - route.time,
                    Phase.Returning => Visit + (route.leg - route.time),
                    _ => null
                };
            }
            return null;
        }

        // A city’s usual specialisation is not a commitment for this journey.
        public int OfferPrice(int id, TradeItem item, bool import)
        {
            var route = Find(id);
            if ((uint)item >= Size || route == null || route.revoked || route.processed ||
                route.phase != Phase.Outbound && route.phase != Phase.Visiting) return 0;
            int i = (int)item;
            if (import) return route.cargo.stock[i] > 0 ? route.cargo.sell[i] : 0;
            return route.cargo.buy[i];
        }

        public bool HasJourney(int id) => Find(id) != null;
        public bool HasRoute(int id) => Find(id)?.revoked == false;
        private static double Leg(int id, ITradePort port) => Math.Max(1, port.Distance(id)) * 2d;

        public bool OpenRoute(int id, ITradePort port)
        {
            if ((uint)id > 2 || !port.Open || !port.Known(id) || Find(id) != null) return false;
            var route = new Route { id = id, leg = Leg(id, port) };
            state.routes.Add(route);
            Depart(route, port);
            return true;
        }

        private static void Depart(Route route, ITradePort port)
        {
            if (route.suspended || route.revoked) return;
            route.cargo = port.Dispatch(route.id);
            route.phase = Phase.Outbound;
            route.time = route.leg;
            route.processed = false;
        }

        public void Suspend(int id, bool suspended, ITradePort port)
        {
            var route = Find(id);
            if (route == null || route.revoked) return;
            route.suspended = suspended;
            if (route.phase == Phase.Idle) Depart(route, port);
        }

        public void Revoke(int id)
        {
            var route = Find(id);
            if (route == null) return;
            route.revoked = true;
            route.orders.Clear();
            if (route.phase == Phase.Idle) state.routes.Remove(route);
        }

        public bool SetOrder(int id, TradeItem item, bool import, int quantity, int price, int priority)
        {
            var route = Find(id);
            if (route == null || route.revoked || (uint)item >= Size || quantity < 0 ||
                (quantity > 0 && (price < 1 || priority < 1 || priority > 9))) return false;
            route.orders.RemoveAll(o => o.item == item);
            if (quantity == 0) return true;
            route.orders.Add(new Order { item = item, import = import, price = price,
                quantity = quantity, priority = priority });
            route.orders.Sort(CompareOrders);
            return true;
        }

        private static int CompareOrders(Order a, Order b)
        {
            if (a.import != b.import) return a.import.CompareTo(b.import);
            if (a.priority != b.priority) return b.priority.CompareTo(a.priority);
            return a.item.CompareTo(b.item);
        }

        private static void AdvanceRoute(Route route, double seconds, ITradePort port)
        {
            while (route.phase != Phase.Idle)
            {
                if (route.phase == Phase.Visiting && !route.processed && !route.revoked &&
                    !route.suspended && port.Open)
                {
                    route.processed = true;
                    Execute(route, port, null);
                }
                if (seconds < route.time)
                {
                    route.time -= seconds;
                    break;
                }
                seconds -= route.time;
                switch (route.phase)
                {
                    case Phase.Outbound:
                        route.phase = Phase.Visiting;
                        route.time = Visit;
                        break;
                    case Phase.Visiting:
                        if (!route.processed && !route.revoked)
                            Execute(route, port, route.suspended ? "mandato sospeso" : "banco senza addetto");
                        route.phase = Phase.Returning;
                        route.time = route.leg;
                        break;
                    case Phase.Returning:
                        port.Return(route.id, route.cargo);
                        route.cargo = new TradeCargo();
                        route.phase = Phase.Idle;
                        route.time = 0;
                        Depart(route, port);
                        break;
                }
            }
        }

        private static void Execute(Route route, ITradePort port, string skipped)
        {
            string partner = port.Name(route.id);
            bool traded = false;
            foreach (var order in route.orders)
                traded |= Exchange(port, partner, route.cargo, order, null, route.log, skipped);
            if (traded) port.RecordTrade(route.id);
            port.Report(partner + " · " + (skipped ?? (route.orders.Count == 0 ?
                "nessun ordine" : "registro del mandato aggiornato")));
        }

        public bool Trade(TradeItem item, int quantity, ITradePort port)
        {
            if (!state.present || quantity < 1 || (uint)item >= Size) return false;
            var order = new Order { item = item, quantity = quantity, import = state.visitor.sell[(int)item] > 0 };
            return Exchange(port, Traveller, state.visitor, order, state.demand, state.log, null);
        }

        private static int Available(ITradePort port, TradeCargo cargo, Order order, int[] demand,
            out int price, out string reason)
        {
            int i = (int)order.item;
            price = order.import ? cargo.sell[i] : cargo.buy[i];
            reason = "banco senza addetto";
            if (!port.Open) return 0;
            reason = "offerta assente";
            if (price <= 0) return 0;
            reason = order.import ? "oltre il prezzo massimo" : "sotto il prezzo minimo";
            if (demand == null && (order.import ? price > order.price : price < order.price)) return 0;

            int limit = port.Limit(order.item, order.import, price, out reason);
            if (string.IsNullOrEmpty(reason)) reason = "limite del villaggio";
            void Restrict(long maximum, string cause, ref string detail)
            {
                if (maximum >= limit) return;
                limit = (int)Math.Max(0, maximum);
                detail = cause;
            }
            if (order.import)
            {
                Restrict(cargo.stock[i], "scorte della carovana", ref reason);
                Restrict(port.FreeCash / price, "dracme libere insufficienti", ref reason);
                Restrict((long.MaxValue - cargo.cash) / price, "cassa piena", ref reason);
            }
            else
            {
                if (demand != null) Restrict(demand[i], "richiesta esaurita", ref reason);
                Restrict(cargo.cash / price, "fondi della carovana", ref reason);
                Restrict(int.MaxValue - cargo.stock[i], "carico pieno", ref reason);
            }
            return Math.Max(0, limit);
        }

        private static bool Exchange(ITradePort port, string partner, TradeCargo cargo, Order order,
            int[] demand, List<string> log, string reason)
        {
            int quantity = 0, price = 0;
            if (reason == null)
            {
                int limit = Available(port, cargo, order, demand, out price, out reason);
                quantity = demand != null && limit < order.quantity ? 0 : Math.Min(order.quantity, limit);
                if (quantity > 0 && !port.Exchange(order.item, order.import, price, quantity, partner))
                {
                    quantity = 0;
                    reason = "disponibilità cambiata";
                }
            }
            int i = (int)order.item;
            int delta = order.import ? quantity : -quantity;
            cargo.stock[i] -= delta;
            cargo.cash += (long)delta * price;
            if (!order.import && demand != null) demand[i] -= quantity;
            string detail = quantity == order.quantity ? "" : " · " + reason;
            log.Insert(0, $"{(order.import ? "Acquisto" : "Vendita")} {TradeCatalog.Name(order.item)} " +
                $"{quantity}/{order.quantity} · {-(long)delta * price / 100d:+0.00;-0.00;0} dr. · saldo {port.Balance / 100d:0.00}{detail}");
            if (log.Count > 32) log.RemoveAt(32);
            return quantity > 0;
        }
    }
}
