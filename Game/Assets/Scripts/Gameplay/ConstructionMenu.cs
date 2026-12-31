using UnityEngine;
using B = Echi.Gameplay.VillageBuilding;

namespace Echi.Gameplay
{
    public sealed partial class PrototypeUI
    {
        // A field uses terrain placement, so it has no VillageBuilding value.
        private static readonly (string title, B icon, B?[] entries)[] ConstructionCategories =
        {
            ("Abitazioni", B.House, new B?[] { B.House }),
            ("Alimentazione", B.Granary, new B?[] { B.Granary, B.Mill, B.Bakery, B.Coop, B.Dairy, B.Apiary,
                null, B.Sheepfold, B.OliveGrove, B.OilPress, B.Vineyard, B.Winery }),
            ("Botteghe", B.Carpenter, new B?[] { B.Carpenter, B.Weaver, B.Tailor, B.ClayPit, B.Pottery, B.HerbGarden,
                B.SoapWorks, B.Perfumer, B.Jeweller }),
            ("Metallurgia", B.Forge, new B?[] { B.Kiln, B.Foundry, B.Forge }),
            ("Commercio", B.Market, new B?[] { B.Market }),
            ("Sanità e igiene", B.Fountain, new B?[] { B.Infirmary, B.Apothecary, B.Well, B.Fountain, B.Latrine }),
            ("Sapere", B.ResearchHall, new B?[] { B.ResearchHall }),
            ("Difesa", B.Barracks, new B?[] { B.Barracks, B.Armory, B.TrainingGround, null, null, null, B.Stable })
        };

        private static readonly (string title, string icon)[] ConstructionTabs = System.Array.ConvertAll(
            ConstructionCategories, tab => (tab.title, tab.icon == B.House ? "stone_house" :
                tab.icon == B.ResearchHall ? "research_hall" : tab.icon.ToString().ToLowerInvariant()));
        private readonly VillageGallery.Selection constructionPage = new(1, 1);
        private int district, fieldIndex;
        private string buildError;
        private bool hasProposal;
        private Vector3 proposedCenter, proposedDoor;

        private void ResetConstructionSelection()
        {
            buildError = null;
            hasProposal = false;
        }

        private void DrawConstructionCard(int index, int x, int y)
        {
            var kind = ConstructionCategories[constructionPage.category].entries[index];
            if (!kind.HasValue && ConstructionCategories[constructionPage.category].icon == B.Barracks)
            {
                int pixel = index == 5 ? 5 : 7;
                menu.Workplace(Fortifications.Art[index - 3], x + 153, y + 111, pixel);
                menu.Caption(index, x, y, Fortifications.Names[index - 3]);
                return;
            }
            menu.Picture(kind, x + 153, y + 111, false);
            menu.Caption(index, x, y, EntryName(kind));
        }

        private void DrawConstruction()
        {
            var dev = village.Development;
            var entries = ConstructionCategories[constructionPage.category].entries;
            menu.Grid(entries.Length, DrawConstructionCard);
            var selectedKind = entries[constructionPage.entry];
            if (selectedKind == B.House) DrawHousing(dev);
            else if (!selectedKind.HasValue && ConstructionCategories[constructionPage.category].icon == B.Barracks)
                DrawFortCard((FortKind)(constructionPage.entry - 3));
            else if (!selectedKind.HasValue) DrawFields(dev);
            else DrawBuildingOrder(dev, selectedKind.Value);
        }

        private static string EntryName(B? kind) => !kind.HasValue ? "Campo di grano" :
            kind == B.House ? "Casa di pietra" : VillageProduction.Title(kind.Value);

        private void DrawHousing(VillageDevelopment dev)
        {
            menu.Text("Abitazioni", 760, 175, 600, 42);
            menu.Text(village.HousingStatus, 760, 246, 600, 32, false);
            menu.Text("I costruttori preparano le nuove case in autonomia.", 65, 820, 1310, 34, false);
            if (village.Research == null || !village.Research.StoneHousesUnlocked)
            {
                menu.Text("Scopri la muratura per migliorare le case.", 760, 328, 600, 30);
                return;
            }
            menu.Text($"+1 posto per casa · {dev.UpgradeCost} pietre", 760, 320, 600, 31);
            if (menu.Action("−", 760, 381, 80)) dev.StoneReserve = Mathf.Max(0, dev.StoneReserve - 1);
            menu.Text("Riserva di pietra · " + dev.StoneReserve, 845, 422, 430, 32);
            if (menu.Action("+", 1280, 381, 80)) dev.StoneReserve = Mathf.Min(ResourceLedger.StoneCapacity - dev.UpgradeCost, dev.StoneReserve + 1);
            if (menu.Action(dev.WantsUpgradeFirst ? "Priorità ai miglioramenti" : "Priorità alle nuove case", 760, 486, 600))
                dev.WantsUpgradeFirst = !dev.WantsUpgradeFirst;
            if (menu.Action(!dev.CampaignActive ? "Avvia miglioramenti" : dev.CampaignPaused ? "Riprendi campagna" : "Sospendi campagna", 760, 591, 600))
            {
                if (dev.CampaignActive) dev.ToggleCampaign();
                else dev.StartCampaign();
            }
            menu.Text(dev.CampaignStatus + " · Restano " + dev.CampaignRemaining, 760, 710, 600, 29, false);
        }

        private void DrawFields(VillageDevelopment dev)
        {
            if (!dev.AgricultureUnlocked)
            {
                menu.Footer("Campo di grano", dev.Era < 2 ? "Raggiungi la seconda era." : "Scopri l’agricoltura nella casa del sapere.");
                return;
            }
            int count = dev.Fields.Count;
            if (count > 0)
            {
                fieldIndex %= count;
                if (menu.Arrow(49, 818, false)) fieldIndex = (fieldIndex + count - 1) % count;
                if (menu.Arrow(983, 818, true)) fieldIndex = (fieldIndex + 1) % count;
                var field = dev.Fields[fieldIndex];
                string time = field.Stage == CropStage.Growing ? $" · {field.RemainingGrowth:0} s" : "";
                menu.Text($"{field.name} · {field.Status}{time} · Raccolto {field.Stock}", 110, 798, 850, 30);
            }
            menu.Text(dev.FieldDescription, 95, count > 0 ? 845 : 820, 890, 28, false);
            if (menu.Action("Traccia campo"))
            {
                dev.BeginFieldPlacement();
                CloseOperation();
                GUIUtility.ExitGUI();
            }
        }

        private void DrawBuildingOrder(VillageDevelopment dev, B kind)
        {
            string name = EntryName(kind);
            var job = VillageProduction.Job(kind);
            var site = kind == B.Granary ? dev.Granary : kind == B.ResearchHall ? dev.ResearchHall : dev.Production.Building(kind);
            if (site != null)
            {
                menu.Footer(name, site.IsComplete ? Purpose(kind, dev) : "In costruzione");
                if (menu.Action("Apri")) { CloseOperation(); dev.Inspect(site); GUIUtility.ExitGUI(); }
                return;
            }
            if (dev.Era < 2 || job != Trade.None && !dev.Production.Available(job))
            {
                string requirement = dev.Era < 2 ? "Raggiungi la seconda era." :
                    kind == B.Forge ? "Produci il primo lingotto." :
                    kind == B.Kiln || kind == B.Foundry ? "Consegna rame o ferro al deposito." :
                    kind == B.Mill || kind == B.Bakery || kind == B.Coop ? "Consegna il primo grano al deposito." :
                    "Raggiungi la terza era.";
                menu.Footer(name, requirement);
                return;
            }
            menu.Cost();
            if (job == Trade.Caretaker) { DrawDistrictOrder(dev, kind); return; }
            menu.Footer(name, buildError ?? Purpose(kind, dev), true);
            if (menu.Action("Costruisci"))
            {
                buildError = dev.Build(kind) ? null : dev.Message;
                GUIUtility.ExitGUI();
            }
        }

        private void DrawDistrictOrder(VillageDevelopment dev, B kind)
        {
            int zones = village.Houses.Count + 1;
            int step = menu.Arrow(54, 815, false) ? -1 : menu.Arrow(395, 815, true) ? 1 : 0;
            if (step != 0 || district >= zones)
            {
                district = (district + step + zones) % zones;
                ResetConstructionSelection();
            }
            Vector3 center = district == 0 ? (Vector3)village.VillageCenter : village.Houses[district - 1].transform.position;
            menu.Text(district == 0 ? "Vicino al falò" : $"Zona casa {district}", 103, 815, 286, 31);
            menu.Text(buildError ?? (hasProposal ? village.Hygiene.Preview(kind, proposedDoor) : "Scegli una zona e valuta il lotto."), 450, 817, 335, 24, false, true, null, true);
            if (!menu.Action(hasProposal ? "Autorizza" : "Valuta")) return;
            if (hasProposal)
            {
                if (!dev.BuildNear(kind, center, proposedCenter)) buildError = "Controlla lotto, materiali e costruttori.";
                else buildError = null;
                hasProposal = false;
            }
            else if (village.PlanBuilding(kind, center, out var plan, out proposedCenter))
            {
                proposedDoor = village.Entrance(plan, proposedCenter);
                hasProposal = true;
                buildError = null;
            }
            else buildError = "Nessun lotto disponibile.";
            GUIUtility.ExitGUI();
        }

        private static string Purpose(B kind, VillageDevelopment dev) => kind switch
        {
            B.Armory => "Distribuisce armi, frecce e corazze.",
            B.Stable => "Prepara i cavalli per milizia e guardie.",
            B.TrainingGround => "Addestra milizia e guardie.",
            B.Barracks => "Accoglie le guardie. Costa 6 legni e 4 pietre.",
            B.Granary => $"+{dev.GranaryBonus} posti. Il grano dura il doppio.",
            B.Mill => "Macina il grano per ottenere farina.",
            B.Bakery => "Cuoci il pane con la farina.",
            B.Coop => "Alleva galline per le uova.",
            B.Dairy => "Trasforma il latte in formaggio.",
            B.Apiary => "Raccoglie miele e cera.",
            B.Sheepfold => "Fornisce lana e latte.",
            B.OliveGrove => "Produce olive.",
            B.OilPress => "Spreme le olive per ricavare olio.",
            B.Vineyard => "Produce uva.",
            B.Winery => "Trasforma l’uva in vino.",
            B.Carpenter => "Lavora il legno per creare tavoli.",
            B.Weaver => "Trasforma la lana in tessuto.",
            B.Tailor => "Confeziona abiti per gli abitanti.",
            B.ClayPit => "Estrae argilla.",
            B.Pottery => "Modella vasi di argilla.",
            B.HerbGarden => "Coltiva erbe aromatiche.",
            B.SoapWorks => "Produce sapone.",
            B.Perfumer => "Prepara profumi e unguenti.",
            B.Jeweller => "Crea bracciali e ornamenti.",
            B.Kiln => "Trasforma il legno in carbone.",
            B.Foundry => "Fonde rame e ferro in lingotti.",
            B.Forge => "Produce utensili metallici.",
            B.Market => "Permette di commerciare con le carovane.",
            B.Infirmary => "Accoglie e cura i malati.",
            B.Apothecary => "Prepara rimedi per i malati.",
            B.ResearchHall => "Ospita i ricercatori del villaggio.",
            _ => ""
        };
    }
}
