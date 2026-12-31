using UnityEngine;
using B = Echi.Gameplay.VillageBuilding;

namespace Echi.Gameplay
{
    public sealed partial class PrototypeUI
    {
        private readonly VillageGallery.Selection workPage = new();
        private static readonly (string title, string icon)[] WorkTabs =
        {
            ("Villaggio", "stone_house"), ("Alimentazione", "granary"), ("Botteghe", "carpenter"),
            ("Metallurgia", "forge"), ("Commercio", "market"), ("Sanità e igiene", "fountain"),
            ("Esplorazione", "mine_entry"), ("Difesa", "barracks")
        };

        // Delivery roles have no workplace of their own.
        private static readonly B?[][] WorkPlaces =
        {
            null,
            new B?[] { B.Mill, B.Bakery, B.Coop, null, B.Dairy, B.Apiary, B.Sheepfold, B.OliveGrove, B.OilPress, B.Vineyard, B.Winery },
            new B?[] { B.Carpenter, B.Weaver, B.Tailor, B.ClayPit, B.Pottery, B.HerbGarden, B.SoapWorks, B.Perfumer, B.Jeweller, null },
            new B?[] { B.Kiln, B.Foundry, B.Forge },
            new B?[] { B.Market },
            new B?[] { B.Infirmary, B.Apothecary, B.Well, B.Fountain, B.Latrine }
        };

        private static readonly string[] VillageJobs = { "Boscaioli", "Costruttori", "Raccoglitori", "Scalpellini", "Contadini", "Ricercatori" };
        private static readonly string[] JobTasks =
        {
            "Tagliano alberi e portano legno al deposito.", "Costruiscono e migliorano gli edifici.",
            "Raccolgono bacche e funghi.", "Estraggono pietra dalle rocce.",
            "Assegna i contadini dai singoli campi.", "Lavorano nella casa del sapere."
        };

        private bool CollectPebbles => village.Research == null || !village.Research.PrimitiveToolsUnlocked;
        private string JobName(int index) => index == 3 && CollectPebbles ? "Ciottoli" : VillageJobs[index];
        private int JobCount(int index) => index switch
        {
            0 => coordinator.Lumberjacks, 1 => coordinator.Builders, 2 => coordinator.Gatherers,
            3 => coordinator.StoneGatherers, 4 => coordinator.Farmers, _ => coordinator.Researchers
        };

        private void DrawJobs()
        {
            if (workPage.category == 0)
            {
                menu.Grid(VillageJobs.Length, DrawVillageJob);
                int index = workPage.entry;
                int count = JobCount(index);
                string task = index == 3 && CollectPebbles ? "Raccolgono ciottoli per il villaggio." : JobTasks[index];
                if (index == 4)
                {
                    menu.Footer("Contadini", task);
                    menu.Text(count.ToString(), 1090, 818, 290, 48);
                    return;
                }
                var hall = village.Development.ResearchHall;
                if (index == 5 && hall == null)
                {
                    menu.Footer("Ricercatori", "Costruisci la casa del sapere nella seconda era.");
                    return;
                }
                if (index == 5) InspectButton(hall);
                else menu.Text(JobName(index), 65, 816, 231, 43, true, false);
                int delta = AssignmentButtons(count, index != 5 || hall.IsComplete && count < 2,
                    index == 5 && !hall.IsComplete ? "Casa del sapere in costruzione." : task);
                if (delta == 0) return;
                if (index == 5) village.Development.SetResearchWorkers(count + delta);
                else ChangeJob(index, delta);
                GUIUtility.ExitGUI();
            }
            else if (workPage.category == 6)
            {
                if (village.Development.Era < 2 || village.Exploration == null)
                    menu.Text("L’esplorazione si sblocca nella seconda era.", 445, 418, 900, 36);
                else menu.Details(DrawExplorationJobs);
            }
            else if (workPage.category == 7) menu.Details(village.Development.Production.DrawMilitary);
            else DrawSpecialists();
        }

        private void DrawVillageJob(int index, int x, int y)
        {
            menu.Illustration(0, index, x, y);
            menu.Caption(index, x, y, JobName(index), JobCount(index).ToString());
            string hint = index == 3 && !CollectPebbles ? "Pietra" : JobName(index);
            if (tutorial != null && tutorial.RelevantJob == hint)
                menu.Patch(938, 941, 19, 19, x + 24, y + 24);
        }

        private void DrawExplorationJobs()
        {
            village.Exploration.Expedition.Draw();
            village.Exploration.Mining.Draw();
        }

        private void InspectButton(ConstructionSite site)
        {
            if (!menu.Button("Apri edificio", 58, 790, 231)) return;
            CloseOperation();
            village.Development.Inspect(site);
            GUIUtility.ExitGUI();
        }

        private int AssignmentButtons(int count, bool allowed, string detail)
        {
            bool warning = HasMandateWarning;
            menu.Text(detail, 309, warning ? 797 : 819, 545, 29, false, false, null, !warning);
            if (warning) menu.Text("Le modifiche sospendono il mandato.", 309, 843, 545, 25, true, false, VillageUITheme.Warning);
            int free = coordinator.Unassigned;
            menu.Text(free == 1 ? "1 libero" : free + " liberi", 873, 818, 180, 32, true, true, VillageUITheme.Success);
            menu.Text(count.ToString(), 1182, 818, 110, 48);
            if (menu.Button("−", 1106, 790, 66, count > 0)) return -1;
            return menu.Button("+", 1302, 790, 66, allowed && free > 0) ? 1 : 0;
        }

        private Trade JobTrade(B? place) => place.HasValue ? VillageProduction.Job(place.Value) :
            workPage.category == 1 ? Trade.Porter : Trade.CraftPorter;

        private int Assigned(Trade job) => job == Trade.Caretaker ? coordinator.Caretakers : coordinator.Staffed(job) ? 1 : 0;

        private void DrawSpecialistCard(int index, int x, int y)
        {
            var place = WorkPlaces[workPage.category][index];
            var role = JobTrade(place);
            menu.Picture(place ?? B.Granary, x + 153, y + 111, false);
            string label = role == Trade.Caretaker ? VillageProduction.Title(place.Value) :
                role == Trade.CraftPorter ? "Trasportatore" : VillageProduction.Role(role);
            menu.Caption(index, x, y, label, Assigned(role).ToString());
        }

        private int serviceIndex;
        private void DrawSpecialists()
        {
            var places = WorkPlaces[workPage.category];
            menu.Grid(places.Length, DrawSpecialistCard);
            var place = places[workPage.entry];
            var role = JobTrade(place);
            var production = village.Development.Production;
            var site = production.Site(role);
            int count = Assigned(role);
            bool ready = site != null && site.IsComplete;
            string detail = place.HasValue ? VillageProduction.Title(place.Value) : "Trasporta le merci delle botteghe.";
            if (role == Trade.Caretaker)
            {
                int total = 0;
                foreach (var building in coordinator.Constructions)
                    if (building.Kind == place) total++;
                serviceIndex = total == 0 ? 0 : serviceIndex % total;
                int next = 0;
                foreach (var building in coordinator.Constructions)
                    if (building.Kind == place && next++ == serviceIndex) site = building;
                ready = site != null && site.IsComplete;
                detail = "Igiene · addetti condivisi";
                if (total > 1)
                {
                    if (menu.Button($"Edificio {serviceIndex + 1}/{total} ›", 1082, 551, 286))
                        serviceIndex = (serviceIndex + 1) % total;
                    detail = "Igiene condivisa";
                }
            }
            else if (role == Trade.Porter)
            {
                ready = production.Mill?.IsComplete == true || production.Coop?.IsComplete == true;
                detail = ready ? "Trasporta farina, pane e uova." : "Completa un mulino o un pollaio.";
            }
            else if (role == Trade.CraftPorter)
            {
                foreach (var building in coordinator.Constructions)
                    if ((building.Kind >= B.Sheepfold && building.Kind <= B.Jeweller || building.Kind == B.Apothecary) &&
                        building.IsComplete) ready = true;
                if (!ready) detail = "Completa una bottega o l’erboristeria.";
            }
            else if (site != null && site.IsComplete && place >= B.Sheepfold && place <= B.Jeweller)
                detail = village.Economy.Crafts.Status(place.Value);

            if (site != null)
            {
                InspectButton(site);
                if (!site.IsComplete) detail = "Cantiere in corso.";
            }
            else
            {
                menu.Text(VillageProduction.Role(role), 60, 818, 230, 32);
                if (place.HasValue) detail = "Costruisci " + VillageProduction.Title(place.Value).ToLowerInvariant() + ".";
            }
            int delta = AssignmentButtons(count, ready && (count == 0 || role == Trade.Caretaker), detail);
            if (delta == 0) return;
            production.Assign(role, delta > 0);
            GUIUtility.ExitGUI();
        }
    }
}
