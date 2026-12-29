using System;
using System.Collections.Generic;
using UnityEngine;
using static Echi.Gameplay.VillageUITheme;

namespace Echi.Gameplay
{
    public sealed partial class CaravanTrade
    {
        private int selectedCity = -1, selectedVisit = -1;
        private readonly int[] amounts = new int[Size];
        private TradeItem selected;
        private bool buying;
        private string units, threshold, rank;

        public void DrawCaravan(ITradePort port)
        {
            GUILayout.Label(Traveller, Title);
            if (!Started) GUILayout.Label("La prima visita inizia quando il mercante apre il banco.", Muted);
            else if (!state.present) GUILayout.Label($"Prossimo arrivo fra {Math.Ceiling(state.time)} s", Body);
            else
            {
                if (selectedVisit != state.visits)
                {
                    selectedVisit = state.visits;
                    Array.Fill(amounts, 1);
                }
                GUILayout.Label($"Partenza fra {Math.Ceiling(state.time)} s", Body);
                for (int i = 0; i < Size; i++)
                    if (state.visitor.sell[i] > 0 || state.visitor.buy[i] > 0)
                        DrawOffer(port, i);
            }
            DrawLog(state.log);
        }

        private void DrawOffer(ITradePort port, int i)
        {
            var cargo = state.visitor;
            var order = new Order { item = (TradeItem)i, import = cargo.sell[i] > 0 };
            int limit = Available(port, cargo, order, state.demand, out int price, out string reason);
            int remaining = order.import ? cargo.stock[i] : state.demand[i];
            string action = order.import ? "Compra" : "Vendi";
            GUILayout.Space(8);
            GUILayout.Label($"{action} · {TradeCatalog.Name(order.item)} · {price / 100d:0.00} dr. l’unità", Body);
            GUILayout.Label($"Offerta residua {remaining} · scorte {port.Count(order.item)} · massimo {limit}", Muted);
            if (limit == 0)
            {
                GUILayout.Label(reason, Muted);
                return;
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("−", QuietButton)) amounts[i] = Math.Max(1, amounts[i] - 1);
            GUILayout.Label(amounts[i].ToString(), Body);
            if (GUILayout.Button("+", QuietButton)) amounts[i] = Math.Min(remaining, amounts[i] + 1);
            if (GUILayout.Button("Max", QuietButton)) amounts[i] = limit;
            GUILayout.EndHorizontal();
            if (amounts[i] > limit)
            {
                GUILayout.Label(reason, Muted);
                return;
            }
            int delta = order.import ? amounts[i] : -amounts[i];
            GUILayout.Label($"Dopo lo scambio · scorte {port.Count(order.item) + delta} · saldo " +
                $"{(port.Balance - (long)delta * price) / 100d:0.00} dr.", Muted);
            if (GUILayout.Button($"{action} {amounts[i]} per {amounts[i] * price / 100d:0.00} dr.", Button))
            {
                if (Trade(order.item, amounts[i], port)) amounts[i] = 1;
                GUIUtility.ExitGUI();
            }
        }

        public void DrawRoute(int id, ITradePort port)
        {
            if ((uint)id > 2 || !port.Known(id)) return;
            var route = Find(id);
            double leg = route?.leg ?? Leg(id, port);
            GUILayout.Label($"Rotta · {port.Name(id)}", Title);
            GUILayout.Label($"Tratta {leg:0} s · arrivi ogni {2 * leg + Visit:0} s", Body);
            GUILayout.Label("Scambi abituali · " + port.Staples(id), Muted);
            if (route == null)
            {
                if (!port.Open) GUILayout.Label("Presidia il banco per aprire la rotta.", Muted);
                else if (GUILayout.Button("Apri rotta", Button) && OpenRoute(id, port)) GUIUtility.ExitGUI();
                return;
            }
            string phase = route.phase switch {
                Phase.Outbound => "Arrivo", Phase.Returning => "Rientro in città",
                Phase.Visiting => "Partenza", _ => "In attesa"
            };
            if (route.phase != Phase.Idle) GUILayout.Label($"{phase} fra {Math.Ceiling(route.time)} s", Body);
            if (route.revoked)
            {
                GUILayout.Label("Mandato revocato. Attendi il rientro del carico.", Muted);
                DrawLog(route.log);
                return;
            }
            if (route.phase == Phase.Visiting && !route.processed && !port.Open)
                GUILayout.Label("Manca il mercante al banco.", Muted);
            if (GUILayout.Button(route.suspended ? "Riprendi mandato" : "Sospendi mandato", QuietButton))
            {
                Suspend(id, !route.suspended, port);
                GUIUtility.ExitGUI();
            }
            if (GUILayout.Button("Revoca e cancella ordini", QuietButton))
            {
                Revoke(id);
                selectedCity = -1;
                GUIUtility.ExitGUI();
            }
            GUILayout.Label("Prima le vendite, poi gli acquisti. Priorità da 9 a 1. Sono ammessi lotti parziali.", Muted);
            if (route.phase == Phase.Visiting && route.processed)
                GUILayout.Label("Visita conclusa. Le modifiche valgono dal prossimo arrivo.", Muted);
            if (selectedCity != id) Select(route, TradeItem.Bread);
            if (route.phase == Phase.Outbound || route.phase == Phase.Visiting && !route.processed)
            {
                GUILayout.Label("Offerte di questo viaggio", Body);
                bool any = false;
                for (int i = 0; i < Size; i++)
                {
                    var item = (TradeItem)i;
                    int price = OfferPrice(id, item, true);
                    bool import = price > 0;
                    if (!import) price = OfferPrice(id, item, false);
                    if (price == 0) continue;
                    any = true;
                    string offer = import ? $"Compra fino a {route.cargo.stock[i]}" : "Vendi";
                    if (GUILayout.Button($"{offer} · {TradeCatalog.Name(item)} · {price / 100m:0.00} dr.", QuietButton))
                    {
                        Select(route, item);
                        buying = import;
                        threshold = price.ToString();
                        GUIUtility.ExitGUI();
                    }
                }
                if (!any) GUILayout.Label("La città non propone scambi in questo viaggio.", Muted);
            }
            GUILayout.Label("Ordini permanenti", Body);
            foreach (var order in route.orders)
            {
                if (GUILayout.Button($"{(order.import ? "Compra" : "Vendi")} {order.quantity} " +
                    TradeCatalog.Name(order.item), QuietButton))
                    Select(route, order.item);
                GUILayout.Label($"{(order.import ? "Massimo" : "Minimo")} {order.price / 100d:0.00} dr. · priorità {order.priority}", Muted);
            }
            DrawEditor(route);
            DrawLog(route.log);
        }

        private void Select(Route route, TradeItem item)
        {
            selectedCity = route.id;
            selected = item;
            var order = route.orders.Find(o => o.item == item);
            int offer = OfferPrice(route.id, item, true);
            buying = order?.import ?? (offer > 0);
            units = (order?.quantity ?? 1).ToString();
            int price = order?.price ?? Math.Max(offer, OfferPrice(route.id, item, false));
            threshold = price > 0 ? price.ToString() : "";
            rank = (order?.priority ?? 5).ToString();
            GUI.FocusControl(null);
        }

        private void DrawEditor(Route route)
        {
            GUILayout.Space(8);
            GUILayout.Label("Ordine per visita", Body);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("‹", QuietButton)) Select(route, (TradeItem)(((int)selected + Size - 1) % Size));
            GUILayout.Label(TradeCatalog.Name(selected), Body);
            if (GUILayout.Button("›", QuietButton)) Select(route, (TradeItem)(((int)selected + 1) % Size));
            GUILayout.EndHorizontal();
            if (GUILayout.Button(buying ? "Acquisto · cambia" : "Vendita · cambia", QuietButton))
            {
                buying = !buying;
                threshold = "";
                GUIUtility.ExitGUI();
            }
            int price = OfferPrice(route.id, selected, buying);
            int available = price == 0 ? 0 : buying ? route.cargo.stock[(int)selected] :
                (int)Math.Min(int.MaxValue, route.cargo.cash / price);
            GUILayout.Label(price > 0 ? $"Carovana · fino a {available} a {price / 100d:0.00} dr." :
                route.phase == Phase.Returning || route.processed || route.phase == Phase.Idle ?
                "Le offerte si aggiornano alla partenza dalla città." : "Nessuna offerta nel carico.", Muted);
            units = Field("Unità massime", units);
            threshold = Field(buying ? "Massimo (cent.)" : "Minimo (cent.)", threshold);
            rank = Field("Priorità (1–9)", rank);
            if (int.TryParse(units, out int count) && count > 0 && int.TryParse(threshold, out int cents) &&
                cents > 0 && int.TryParse(rank, out int priority) && priority >= 1 && priority <= 9)
            {
                if (GUILayout.Button($"Autorizza a {cents / 100d:0.00} dr.", Button))
                {
                    SetOrder(route.id, selected, buying, count, cents, priority);
                    GUIUtility.ExitGUI();
                }
            }
            else GUILayout.Label("Inserisci numeri interi positivi e una priorità da 1 a 9.", Muted);
            if (route.orders.Exists(o => o.item == selected) && GUILayout.Button("Elimina ordine", QuietButton))
            {
                SetOrder(route.id, selected, buying, 0, 0, 0);
                GUIUtility.ExitGUI();
            }
        }

        private static string Field(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, Body);
            string result = GUILayout.TextField(value, 9, GUILayout.Width(90));
            GUILayout.EndHorizontal();
            return result;
        }

        private static void DrawLog(List<string> log)
        {
            if (log.Count == 0) return;
            GUILayout.Label("Registro · scambiate/richieste", Body);
            foreach (string entry in log) GUILayout.Label(entry, Muted);
        }
    }
}
