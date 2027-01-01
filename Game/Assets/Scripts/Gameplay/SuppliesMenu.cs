using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class PrototypeUI
    {
        private readonly VillageGallery.Selection suppliesPage = new(1);
        private static readonly (string title, string icon)[] SupplyTabs =
        {
            ("Materiali", "storage_cart_3"), ("Alimenti", "granary"), ("Metalli", "foundry"),
            ("Utensili", "forge"), ("Botteghe", "pottery"), ("Rimedi", "apothecary"), ("Consumi", "market")
        };
        private static readonly string[] Foods = { "Pane", "Uova", "Grano", "Bacche", "Funghi", "Provviste" };
        private static readonly string[] Materials = { "Legno", "Pietra", "Carbone" };
        private static readonly string[] Metals = { "Rame", "Ferro", "Lingotti di rame", "Lingotti di ferro" };
        private static readonly string[] ToolNames = { "Asce", "Picconi", "Falci" };
        private bool supplyDetails;

        private void ResetSupplyDetails()
        {
            supplyDetails = false;
            confirmStoneDiscard = false;
            suppliesPage.scroll = Vector2.zero;
        }

        private void SelectSupply(int category, int index)
        {
            suppliesPage.category = category;
            suppliesPage.entry = index;
            ResetSupplyDetails();
        }

        private void DrawSupplies()
        {
            var dev = village.Development;
            int tab = suppliesPage.category;
            if ((tab == 4 || tab == 5) && dev.Era < 3 || tab == 2 && dev.Era < 2)
            {
                menu.Text(tab == 2 ? "Raggiungi la seconda era." : "Raggiungi la terza era.", 445, 418, 900, 36);
                return;
            }
            switch (tab)
            {
                case 0: DrawMaterials(); break;
                case 1: DrawPantry(); break;
                case 2:
                    menu.Grid(Metals.Length, DrawMetal);
                    menu.Footer(Metals[suppliesPage.entry], suppliesPage.entry < 2 ? "Minerale grezzo" : "Lingotti per la lavorazione");
                    break;
                case 3:
                    menu.Grid(ToolNames.Length, DrawTool);
                    menu.Footer(ToolNames[suppliesPage.entry], dev.Production.Smithy.Unlocked ?
                        dev.Production.Smithy.Inventory : "Produci il primo lingotto per forgiare utensili metallici.");
                    break;
                case 4:
                    if (supplyDetails) menu.Details(village.Economy.Crafts.DrawStock);
                    else
                    {
                        menu.Grid((int)Good.Robe + 1, DrawGood);
                        var good = (Good)suppliesPage.entry;
                        menu.Footer(CityGoods.Name(good), $"In deposito · {village.Economy.Crafts.Count(good)}");
                    }
                    ToggleSupplyDetails("Gestisci");
                    break;
                case 5:
                    menu.Details(village.Dispensary.Draw);
                    menu.Footer("Rimedi", $"Dosi disponibili · {village.Health.Doses} / 12");
                    break;
                case 6:
                    menu.Details(DrawConsumption);
                    menu.Footer("Consumi", $"Razioni intere · {ledger.StoredFood}");
                    break;
            }
        }

        private void ToggleSupplyDetails(string label)
        {
            if (!menu.Action(supplyDetails ? "Indietro" : label)) return;
            supplyDetails = !supplyDetails;
            suppliesPage.scroll = Vector2.zero;
            GUIUtility.ExitGUI();
        }

        private int FoodQuantity(int index) => index switch
        {
            0 => ledger.Bread, 1 => ledger.Eggs, 2 => ledger.GrainStock,
            3 => ledger.Berries, 4 => ledger.Mushrooms, _ => ledger.Supplies
        };

        // Count stored units, including generic provisions. A ration may consume two units of grain.
        private float FoodShare(int index) => ledger.FoodUnits == 0 ? 0f : (float)FoodQuantity(index) / ledger.FoodUnits;

        private void DrawFoodCard(int index, int x, int y)
        {
            menu.Illustration(1, index, x, y);
            menu.Share(index, x, y, FoodShare(index));
            menu.Caption(index, x, y, Foods[index], FoodQuantity(index).ToString());
        }

        private void DrawPantry()
        {
            if (supplyDetails) menu.Details(DrawFoodLimits);
            else menu.Grid(Foods.Length, DrawFoodCard);
            int index = suppliesPage.entry;
            menu.Text(Foods[index], 65, 818, 200, 43, true, false);
            menu.Text($"{FoodQuantity(index)} unità in deposito", 287, 820, 438, 31, false, false);
            menu.Text($"Deposito   {ledger.FoodUnits} / {ledger.CurrentFoodCapacity}", 752, 819, 298, 32);
            if (village.Development.Production.Unlocked) ToggleSupplyDetails("Limiti");
        }

        private void DrawMaterials()
        {
            menu.Grid(Materials.Length, DrawMaterial);
            int index = suppliesPage.entry;
            string detail = index switch
            {
                0 => $"Legno in deposito · {ledger.StoredWood} / {ledger.WoodCapacity}",
                1 => $"Pietra in deposito · {ledger.StoredStone} / {ResourceLedger.StoneCapacity}",
                _ => $"Carbone in deposito · {ledger.Charcoal} / {ResourceLedger.CharcoalLimit}"
            };
            bool discard = index == 1 && ledger.FreeStoneSpace == 0 && village.Research != null && !village.Research.StoneHousesUnlocked;
            if (!discard) confirmStoneDiscard = false;
            menu.Footer(Materials[index], confirmStoneDiscard ? "Scartare 5 pietre?" : detail);
            if (!discard) return;
            if (confirmStoneDiscard && menu.Button("Annulla", 853, 791, 200))
            {
                confirmStoneDiscard = false;
                GUIUtility.ExitGUI();
            }
            if (!menu.Action(confirmStoneDiscard ? "Conferma" : "Scarta 5 pietre")) return;
            if (confirmStoneDiscard) ledger.TryConsumeStone(5);
            confirmStoneDiscard = !confirmStoneDiscard;
            GUIUtility.ExitGUI();
        }

        private void DrawMaterial(int index, int x, int y)
        {
            int amount = index == 0 ? ledger.StoredWood : index == 1 ? ledger.StoredStone : ledger.Charcoal;
            menu.Illustration(2, index == 2 ? 4 : index, x, y);
            menu.Caption(index, x, y, Materials[index], amount.ToString());
        }

        private void DrawMetal(int index, int x, int y)
        {
            int amount = index switch { 0 => ledger.Copper, 1 => ledger.Iron, 2 => ledger.CopperIngots, _ => ledger.IronIngots };
            int tile = index < 2 ? index + 2 : index + 3;
            menu.Illustration(2 + tile / 6, tile % 6, x, y);
            menu.Caption(index, x, y, Metals[index], amount.ToString());
        }

        private void DrawTool(int index, int x, int y)
        {
            menu.Illustration(3, index + 1, x, y);
            string material = ledger.Tools.Equipped((ForgedTool)(index + 1)) switch
            {
                ToolMetal.Iron => "ferro", ToolMetal.Copper => "rame", _ => "base"
            };
            menu.Caption(index, x, y, ToolNames[index] + " · " + material);
        }

        private void DrawGood(int index, int x, int y)
        {
            var good = (Good)index;
            menu.Picture(VillageCrafts.Producer(good), x + 153, y + 111, false);
            menu.Caption(index, x, y, CityGoods.Name(good), village.Economy.Crafts.Count(good).ToString());
        }

        private void DrawFoodPolicy(FoodPolicy policy, string label)
        {
            var selected = population.Policy == policy;
            if (GUILayout.Button(label, selected ? VillageUITheme.Button : VillageUITheme.QuietButton) && !selected)
            {
                population.SetFoodPolicy(policy);
                GUIUtility.ExitGUI();
            }
        }

        private void DrawFoodLimits()
        {
            GUILayout.Space(8f);
            GUILayout.Label("Limiti del deposito", VillageUITheme.Title);
            GUILayout.Label("Unità presenti / limite. A zero le consegne si fermano. Le scorte già depositate restano disponibili.", VillageUITheme.Muted);
            var button = new GUIStyle(VillageUITheme.QuietButton)
            {
                fontSize = VillageUITheme.Px(18), padding = new RectOffset(2, 2, 0, 0)
            };
            for (int kind = VillagePopulation.FoodKinds - 1; kind >= 0; kind--)
            {
                string source = ResourceLedger.FoodSources[kind];
                int limit = ledger.FoodLimit(source);
                int current = ledger.FoodCount(kind);
                int value = limit < 0 ? ledger.CurrentFoodCapacity : limit;
                float scale = VillageUILayout.Scale;
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{FoodPantry.Names[kind]}  {current} / {(limit < 0 ? "libero" : limit.ToString())}", VillageUITheme.Body);
                GUILayout.FlexibleSpace();
                int next = limit;
                if (GUILayout.Button("−5", button, GUILayout.Width(40 * scale))) next = Mathf.Max(0, value - 5);
                if (GUILayout.Button("+5", button, GUILayout.Width(40 * scale)) && limit >= 0)
                    next = Mathf.Min(ledger.CurrentFoodCapacity, value + 5);
                if (GUILayout.Button("Libero", button, GUILayout.Width(64 * scale))) next = -1;
                GUILayout.EndHorizontal();
                if (next == limit) continue;
                ledger.SetFoodLimit(source, next);
                village.Reports.Record("player_decision", source, "food_limit", next, current);
                GUIUtility.ExitGUI();
            }
        }

        private void DrawHarvestReserve()
        {
            float next = float.PositiveInfinity;
            foreach (var field in village.Development.Fields)
            {
                if (field.Stage == CropStage.Ready || field.Stage == CropStage.Harvesting) return;
                if (field.Stage == CropStage.Growing) next = Mathf.Min(next, field.RemainingGrowth);
            }
            if (float.IsInfinity(next) || next <= population.FoodAutonomySeconds) return;
            GUILayout.Label($"Il primo campo matura fra {Mathf.CeilToInt(next)} s, oltre l’autonomia delle scorte. Assegna raccoglitori per integrare le scorte.", VillageUITheme.Body);
        }

        private void DrawConsumption()
        {
            GUILayout.Label($"Razioni intere {ledger.StoredFood}   ·   Deposito {ledger.FoodUnits} / {ledger.CurrentFoodCapacity}", VillageUITheme.Body);
            GUILayout.Label(ledger.ExpiryStatus, ExpiringSoon ? VillageUITheme.Body : VillageUITheme.Muted);
            GUILayout.Label((ledger.GranaryActive ? "Granaio · durata doppia" : "Deposito ordinario") +
                $"   ·   Unità deteriorate {ledger.Spoiled}", VillageUITheme.Muted);
            if (village.Development.Production.Unlocked)
            {
                GUILayout.Label("Due grani valgono una razione. Si usano per ultimi.", VillageUITheme.Muted);
                GUILayout.Label(village.Development.Production.Inventory, VillageUITheme.Muted);
                GUILayout.Label("Il trasportatore porta la farina al forno e consegna pane e uova al deposito.", VillageUITheme.Muted);
            }
            if (population != null)
            {
                GUILayout.Space(6f);
                GUILayout.Label("Alimentazione: " + population.FoodStatus, VillageUITheme.Body);
                GUILayout.Label("Fabbisogno " + population.RequiredFoodPerMinute.ToString("0.#") +
                    " /min di gioco", VillageUITheme.Muted);
                if (population.FieldFoodPerMinute > 0)
                    GUILayout.Label($"Di cui razioni da campo · {population.FieldFoodPerMinute:0.#} /min", VillageUITheme.Muted);
                GUILayout.Label("Produzione netta " + population.DeliveredFoodPerMinute.ToString("0.#") +
                    " /min  ·  Consumo " + population.ConsumedFoodPerMinute.ToString("0.#") + " /min", VillageUITheme.Muted);
                if (population.StatisticsDurationSeconds >= 30)
                {
                    GUILayout.Label($"Saldo sul fabbisogno attuale · {population.FoodBalancePerMinute:+0.#;-0.#;0} razioni/min", VillageUITheme.Body);
                    GUILayout.Label($"Perdite per deterioramento · {population.SpoiledFoodPerMinute:0.#} razioni/min", VillageUITheme.Muted);
                }
                GUILayout.Label("Media su " + population.StatisticsDurationSeconds.ToString("0") + " s di gioco (max 120)",
                    VillageUITheme.Muted);
                GUILayout.Label("Autonomia: " + population.FoodAutonomySeconds.ToString("0") +
                    " s senza consegne o perdite", VillageUITheme.Muted);
                if (village.Development.AgricultureUnlocked)
                    DrawHarvestReserve();
                if (population.PendingRations > 0 || population.MissedRationsRecently > 0)
                    GUILayout.Label("Razioni in attesa: " + population.PendingRations + "  ·  Mancate: " +
                        population.MissedRationsRecently, VillageUITheme.Muted);
                if (ledger.FreeFoodSpace == 0)
                    GUILayout.Label("Deposito pieno: le consegne non indicano la capacità massima di raccolta.", VillageUITheme.Muted);
                GUILayout.Label(population.ArrivalStatus, VillageUITheme.Muted);
                if (population.Alert == MilitaryAlert.Siege)
                    GUILayout.Label("Assedio · Razionamento obbligatorio (−25% consumo). Modifica l’allerta in Difesa.", VillageUITheme.Muted);
                else if (population.Morale.Active)
                {
                    GUILayout.Space(8f);
                    GUILayout.Label("Politiche alimentari", VillageUITheme.Title);
                    DrawFoodPolicy(FoodPolicy.Rationing, "Razionamento   ·   −25% consumo   ·   −10 fiducia");
                    DrawFoodPolicy(FoodPolicy.Ordinary, "Ordinaria   ·   consumo e fiducia invariati");
                    DrawFoodPolicy(FoodPolicy.Feast, "Abbondanza   ·   +25% consumo   ·   +5 fiducia");
                    GUILayout.Label($"Alimenti consumati in 120 s  {population.Variety}   ·   Fiducia a tavola {population.FoodTrust:+0;-0;0}", VillageUITheme.Body);
                    GUILayout.Label("Ultimi pasti · " + population.RecentMenu, VillageUITheme.Muted);
                    GUILayout.Label(population.Hungry ? "Carenza in corso. La penalità di 20 punti sostituisce gli altri effetti della tavola." :
                        "Dal secondo alimento diverso, ogni tipo aggiunge 5 punti fino a 15. Le provviste generiche sono escluse.", VillageUITheme.Muted);
                }
            }
        }
    }
}
