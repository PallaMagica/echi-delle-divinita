using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class PrototypeUI
    {
        private static readonly (string title, string icon)[] KnowledgeTabs =
        {
            ("Ricerche", "research_hall"), ("Ricercatori", null), ("Ere", null)
        };
        private static readonly string[] Topics = { "Agricoltura", "Utensili primitivi", "Muratura" };
        private readonly VillageGallery.Selection knowledgePage = new();
        private Texture2D knowledgeArt, cityArt;

        private void DrawKnowledge()
        {
            if (village?.Research == null || village.Development == null)
            {
                menu.Text("Ricerche non disponibili.", 425, 425, 962, 36);
                return;
            }
            if (knowledgeArt == null) knowledgeArt = Resources.Load<Texture2D>("VillageUI/knowledge");
            if (cityArt == null) cityArt = Resources.Load<Texture2D>("Discoveries/City");
            if (residentArt == null) residentArt = Resources.Load<Texture2D>("VillageUI/resident_cards");
            ResidentTile(ResidentPose.Register, 55, 270, true);
            menu.Tile(cityArt, 0, 0, 1, 1, 62, 345, 56, 56);
            switch (knowledgePage.category)
            {
                case 0:
                    menu.Grid(Topics.Length, DrawTopic);
                    menu.Panel(425, 447, 962, 276);
                    int topic = knowledgePage.entry;
                    menu.Text(Topics[topic], 737, 505, 590, 45, true, false);
                    if (topic == 0) DrawAgriculture();
                    else DrawDiscovery(topic);
                    break;
                case 1: DrawResearchers(); break;
                case 2: DrawEras(); break;
            }
        }

        private string HallRequirement()
        {
            var dev = village.Development;
            if (dev.Era < 2) return "Raggiungi l’Era del villaggio.";
            if (dev.ResearchHall == null) return "Costruisci la casa del sapere.";
            return dev.ResearchHall.IsComplete ? null : "Casa del sapere in costruzione.";
        }

        private void DrawTopic(int index, int x, int y)
        {
            if (Event.current.type != EventType.Repaint) return;
            var dev = village.Development;
            var research = village.Research;
            bool complete = index == 0 ? dev.AgricultureUnlocked :
                index == 1 ? research.PrimitiveToolsUnlocked : research.StoneHousesUnlocked;
            bool locked = index == 0 ? HallRequirement() != null : index == 2 && !research.PrimitiveToolsUnlocked;
            string state;
            if (complete) state = "Completata";
            else if (locked) state = "Bloccata";
            else if (index != 0) state = "In corso";
            else if (!dev.ResearchPaid) state = "Disponibile";
            else if (dev.ResearchPaused) state = "Sospesa";
            else state = coordinator.Researchers == 0 ? "In attesa" : "In corso";
            menu.TwoLineCaption(x, y, knowledgePage.entry == index, Topics[index], state,
                complete ? VillageUITheme.Success : locked ? VillageUITheme.MutedText : VillageUITheme.Gold);
            menu.Tile(knowledgeArt, index, 0, 4, 1, x + 25, y, 256, 176);
        }

        private void DrawAgriculture()
        {
            var dev = village.Development;
            menu.Tile(knowledgeArt, 3, 0, 4, 1, 454, 500, 256, 176);
            menu.Text("Sblocca i campi di grano e i contadini.", 737, 559, 605, 32, false, false);
            float progress = Mathf.Clamp01(dev.ResearchProgress);
            menu.Text("Avanzamento", 737, 621, 405, 29, true, false);
            menu.Text($"{Mathf.FloorToInt(progress * 100)}%", 1250, 621, 96, 32, true, true, VillageUITheme.Gold);
            menu.Meter(738, 656, 602, progress);

            menu.Workplace("research_hall", 103, 817, 3);
            menu.Text("Casa del sapere", 163, 817, 270, 37, true, false);
            menu.Text("◆", 435, 822, 30, 20, true, true, VillageUITheme.Gold);
            string requirement = HallRequirement();
            bool affordable = ledger.StoredWood >= 4 && ledger.StoredStone >= 2;
            string detail;
            if (dev.AgricultureUnlocked) detail = "Ricerca completata";
            else if (requirement != null) detail = requirement;
            else if (!dev.ResearchPaid)
                detail = $"{(affordable ? "Costo" : "Servono")} 4 legni e 2 pietre · {dev.ResearchWorkRequired:0} s di lavoro";
            else if (dev.ResearchPaused) detail = "Ricerca sospesa";
            else if (coordinator.Researchers == 0) detail = "Assegna almeno un ricercatore.";
            else
            {
                int working = 0;
                foreach (var worker in coordinator.Workers)
                    if (worker.UnderRoof && coordinator.IsResearcher(worker)) working++;
                detail = working == 2 ? "2 ricercatori al lavoro" : working == 1 ?
                    "1 ricercatore al lavoro" : "In attesa dei ricercatori";
            }
            menu.Text(detail, 488, 819, 570, 32, false, false);
            if (dev.AgricultureUnlocked || requirement != null || !dev.ResearchPaid && !affordable) return;
            bool running = dev.ResearchPaid && !dev.ResearchPaused;
            if (!menu.Action(running ? "Sospendi" : dev.ResearchPaid ? "Riprendi" : "Avvia")) return;
            if (running) dev.PauseResearch();
            else dev.StartAgriculture();
            GUIUtility.ExitGUI();
        }

        private void DrawDiscovery(int topic)
        {
            var research = village.Research;
            if (topic == 1)
            {
                menu.Tile(knowledgeArt, 1, 0, 4, 1, 454, 490, 256, 176);
                menu.Text("Permette di estrarre pietra dalle rocce.", 737, 559, 605, 32, false, false);
                Delivery("Legno", ledger.TotalDeposited, research.RequiredWood, 610);
                Delivery("Ciottoli", ledger.TotalPebblesDeposited, research.RequiredPebbles, 662);
                menu.Footer("Utensili", research.PrimitiveToolsUnlocked ? "Ora puoi estrarre la pietra." :
                    "Assegna boscaioli e raccoglitori di ciottoli.");
            }
            else
            {
                menu.Tile(knowledgeArt, 2, 0, 4, 1, 454, 490, 256, 176);
                menu.Text("Sblocca le case di pietra.", 737, 559, 605, 32, false, false);
                Delivery("Pietra estratta", research.MasonryStoneProgress, research.RequiredExtractedStone, 633);
                menu.Footer("Muratura", research.StoneHousesUnlocked ? "Puoi migliorare le case di legno." :
                    !research.PrimitiveToolsUnlocked ? "Richiede gli utensili primitivi." :
                    ledger.FreeStoneSpace == 0 ? "Deposito pieno. Libera spazio nelle Scorte." : "Consegna pietra estratta dalle rocce. I ciottoli non contano.");
            }
        }

        private void Delivery(string name, int count, int required, int y)
        {
            menu.Text($"{name}  {Mathf.Min(count, required)}/{required}", 737, y, 280, 30, true, false);
            menu.Meter(1030, y - 9, 310, (float)count / required);
        }

        private void DrawResearchers()
        {
            var dev = village.Development;
            int count = coordinator.Researchers;
            menu.Panel(425, 128, 962, 290);
            menu.Illustration(0, 5, 433, 158);
            menu.Text("Casa del sapere", 742, 206, 570, 45, true, false);
            menu.Text(HallRequirement() ?? $"Ricercatori assegnati  {count}/2", 742, 274, 570, 34, false, false);
            menu.Text("I ricercatori lavorano dentro l’edificio.", 742, 335, 580, 30, false, false);
            if (dev.ResearchHall == null) return;
            int y = 452;
            foreach (var person in coordinator.Workers)
            {
                if (!coordinator.IsResearcher(person)) continue;
                menu.Panel(425, y, 962, 116);
                ResidentTile(ResidentPose.Research, 448, y + 32, true);
                menu.Text(person.Routine.Name, 544, y + 56, 390, 35, true, false);
                menu.Text(person.Routine.Activity(false), 960, y + 56, 386, 30, false);
                y += 137;
            }
            InspectButton(dev.ResearchHall);
            int delta = AssignmentButtons(count, dev.ResearchHall.IsComplete && count < 2,
                dev.ResearchHall.IsComplete ? "Assegna fino a due ricercatori." : "Attendi la fine dei lavori.");
            if (delta == 0) return;
            dev.SetResearchWorkers(count + delta);
            GUIUtility.ExitGUI();
        }

        private void DrawEras()
        {
            var dev = village.Development;
            bool city = dev.Era >= 2;
            menu.Panel(425, 128, 962, 600);
            if (city) menu.Tile(cityArt, 0, 0, 1, 1, 470, 160, 116, 116);
            else menu.Workplace("stone_house", 528, 218);
            menu.Text(city ? "Era della città" : "Era del villaggio", 622, 215, 690, 47, true, false);
            if (dev.Era >= 3)
            {
                menu.Text("Hai raggiunto la terza era.", 480, 441, 850, 37, true, true, VillageUITheme.Success);
                return;
            }
            int people = city ? VillageDevelopment.CityPopulation : dev.EraPopulation;
            int houses = city ? VillageDevelopment.CityStoneHouses : 1;
            int built = dev.StoneHouseCount;
            EraGoal(0, "Abitanti", population.Current >= people, $"{population.Current}/{people}");
            EraGoal(1, "Case di pietra", built >= houses, $"{built}/{houses}");
            if (city)
            {
                EraGoal(2, "Pane prodotto", dev.Production.BreadProduced);
                EraGoal(3, "Utensile metallico forgiato", dev.Production.Smithy.HasMetalTools);
                EraGoal(4, "Amministratore nominato", dev.StewardNominated);
            }
            else
            {
                EraGoal(2, "Utensili primitivi", village.Research.PrimitiveToolsUnlocked);
                EraGoal(3, "Muratura", village.Research.StoneHousesUnlocked);
                menu.Text("Sblocca la casa del sapere, l’agricoltura, il granaio e l’accoglienza.", 470, 655, 870, 29, false);
            }
            menu.Text("Il passaggio avviene automaticamente quando soddisfi tutti i requisiti.", 65, 818, 1300, 32, false);
        }

        private void EraGoal(int row, string goal, bool met, string value = null)
        {
            int y = 333 + row * 80;
            menu.Text(goal, 490, y, 560, 34, true, false);
            menu.Text(value ?? (met ? "Sì" : "No"), 1090, y, 230, 34, true, true,
                met ? VillageUITheme.Success : VillageUITheme.Gold);
        }
    }
}
