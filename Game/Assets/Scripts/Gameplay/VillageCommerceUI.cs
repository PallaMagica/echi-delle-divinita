using UnityEngine;
using static Echi.Gameplay.VillageUITheme;

namespace Echi.Gameplay
{
    public sealed partial class PrototypeUI
    {
        private enum MarketTab { Local, Caravan, Routes }
        private MarketTab marketTab;
        private int selectedCity = -1;
        private Vector2 cityScroll;
        private bool Visiting => village?.Commerce != null && village.Commerce.Visiting >= 0;

        internal void ShowContact(int id)
        {
            if (Visiting) return;
            selectedCity = id;
            marketTab = MarketTab.Routes;
            village.Development.ClearSelection();
            OpenSection(VillageSection.Market);
        }

        private void DrawMarket()
        {
            var port = village.Commerce;
            if (village.Development.Era >= 3)
            {
                GUILayout.BeginHorizontal();
                Tab("Locale", MarketTab.Local);
                Tab("Carovane", MarketTab.Caravan);
                Tab("Rotte", MarketTab.Routes);
                GUILayout.EndHorizontal();
                if (marketTab == MarketTab.Local) { DrawLocalMarket(); return; }
                if (village.Development.Production.Market?.IsComplete == true)
                    village.Development.Production.DrawAssignment(Trade.Merchant);
                GUILayout.Label(port.Open ? "Banco presidiato" : "Serve un mercato con il mercante al banco.", Body);
                GUILayout.Label($"Saldo {port.Balance / 100m:0.00} · disponibili {port.FreeCash / 100m:0.00} dracme", Muted);
                if (marketTab == MarketTab.Caravan)
                {
                    if (ledger.NextExpirySeconds < int.MaxValue)
                        GUILayout.Label($"Prossima scadenza alimentare · {ledger.NextExpirySeconds} s", Muted);
                    port.Caravans.DrawCaravan(port);
                    return;
                }
            }
            DrawContacts();
        }

        private void Tab(string label, MarketTab tab)
        {
            if (!GUILayout.Button(label, marketTab == tab ? Button : QuietButton)) return;
            marketTab = tab;
            governmentPage.scroll = Vector2.zero;
            GUIUtility.ExitGUI();
        }

        private void DrawContacts()
        {
            var port = village.Commerce;
            GUILayout.Label("Città sulla carta", Title);
            bool any = false;
            for (int id = 0; id < 3; id++)
            {
                if (!port.Sighted(id)) continue;
                any = true;
                string status = !port.Known(id) ? " · attende rapporto" :
                    port.Caravans.HasRoute(id) ? " · rotta" : $" · {port.Distance(id)} passi";
                if (GUILayout.Button(port.Name(id) + status, selectedCity == id ? Button : QuietButton))
                {
                    selectedCity = id;
                    GUIUtility.ExitGUI();
                }
            }
            if (!any) GUILayout.Label("Assegna un esploratore in Lavori per scoprire città via terra.", Muted);
            if (selectedCity < 0 || !port.Sighted(selectedCity)) return;
            if (!port.Known(selectedCity))
            {
                GUILayout.Label("L’esploratore registrerà il contatto al rientro al deposito.", Muted);
                return;
            }
            DrawDiplomacy(port, selectedCity);
            port.City(selectedCity).DrawSummary();
            if (GUILayout.Button("Mostra sulla mappa", Button))
            {
                Camera.main.GetComponent<WorldCameraController>()?.FocusVillage(port.CityCenter(selectedCity));
                CloseOperation();
                GUIUtility.ExitGUI();
            }
            if (GUILayout.Button("Visita città", Button) && port.Visit(selectedCity))
            {
                village.Development.ClearSelection();
                cityScroll = Vector2.zero;
                GUIUtility.ExitGUI();
            }
            if (village.Development.Era >= 3) port.Caravans.DrawRoute(selectedCity, port);
            else GUILayout.Label("Le rotte si aprono nella terza era con il mercato presidiato.", Muted);
        }

        private bool diplomacyOpen;

        private void DrawDiplomacy(VillageCommerce port, int id)
        {
            var city = port.City(id);
            city.DrawPeople();
            if (GUILayout.Button($"Diplomazia · {city.Standing} ({city.Relations:+0;-0;0})",
                diplomacyOpen ? Button : QuietButton))
            {
                diplomacyOpen = !diplomacyOpen;
                GUIUtility.ExitGUI();
            }
            if (!diplomacyOpen) return;

            GUILayout.Label($"Prezzi di acquisto dalla prossima partenza: {city.Markup:+0;-0;0}%. " +
                $"Il primo scambio del giorno vale +{city.TradeGain} nei rapporti.", Body);
            GUILayout.Label(city.LastDecision + " · " + city.LastTrade, Muted);
            GUILayout.Label($"Legname · tuo deposito {port.Count(TradeItem.Wood)} · {city.Name} {city.Timber}", Body);
            if (city.Acted)
            {
                GUILayout.Label("Nuova decisione alla prossima alba.", Muted);
                return;
            }

            GUILayout.Label("Una decisione al giorno per città", Muted);
            Choice(DiplomaticAction.Gift, $"Dona {VillageCommerce.GiftWood} legni");
            Choice(DiplomaticAction.Tribute, $"Esigi {VillageCommerce.TributeWood} legni");
            if (city.Relations < 0) Choice(DiplomaticAction.Talks, "Avvia colloqui di pace");

            void Choice(DiplomaticAction action, string label)
            {
                string reason = port.DiplomaticBlock(id, action);
                if (reason != null)
                {
                    GUILayout.Label(label + " · " + reason, Muted);
                    return;
                }
                int delta = city.Change(action);
                if (GUILayout.Button($"{label} · rapporti {delta:+0;-0;0}", QuietButton) &&
                    port.Negotiate(id, action)) GUIUtility.ExitGUI();
            }
        }

        private void EndVisit()
        {
            village.Commerce.Leave();
            Camera.main?.GetComponent<WorldCameraController>()?.FocusVillage(village.VillageCenter);
            CloseOperation();
        }

        private void DrawVisit()
        {
            var port = village.Commerce;
            int id = port.Visiting;
            Ensure();
            GUI.depth = -100;
            Fill(new Rect(0, 0, Screen.width, Screen.height), Plum);
            float width = Mathf.Min(Screen.width - 16, Px(960));
            float x = (Screen.width - width) / 2;
            if (GUI.Button(new Rect(x, 10, Px(235), Px(42)), "Torna al villaggio", ScreenButton))
            { EndVisit(); GUIUtility.ExitGUI(); }
            DrawSimulationSpeed(new Rect(x + width - Px(196), 10, Px(196), Px(42)));
            GUILayout.BeginArea(new Rect(x, Px(60), width, Screen.height - Px(68)), Panel);
            cityScroll = GUILayout.BeginScrollView(cityScroll);
            GUILayout.Label($"{port.Name(id)} · giorno {village.Life.Forecast.Day} · ore {(int)village.Life.Hour:00}", Title);
            GUILayout.Label("Il consiglio locale decide lavori e investimenti. Il villaggio continua a vivere durante la visita.", Muted);
            port.City(id).DrawVisit();
            if (village.Development.Era >= 3)
            {
                GUILayout.Label("Accordi del sovrano", Title);
                port.Caravans.DrawRoute(id, port);
            }
            village.GetComponent<VillageSave>().DrawPanel();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }

    public sealed partial class VillageCommerce
    {
        public bool Sighted(int id) => (uint)id < contacts.Length && contacts[id]?.city != null;
        internal ForeignCity City(int id) => contacts[id].city;
    }
}
