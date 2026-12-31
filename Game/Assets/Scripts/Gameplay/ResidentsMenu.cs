using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public sealed partial class PrototypeUI
    {
        private enum ResidentTab { Register, Families, Housing, Community, Health, Hygiene }
        // Tile order in Export-ResidentCards.py, repeated for each set of village clothes.
        private enum ResidentPose
        {
            Idle, Farmer, Wood, Food, Stone, Builder, Research, Toddler, Child, Teen, Elder, Specialist, Register, House
        }

        private static readonly (string title, string icon)[] ResidentTabs =
        {
            ("Registro", null), ("Famiglie", "wood_straw_house"), ("Alloggi", "stone_house"),
            ("Comunità", "campfire_idle_1"), ("Salute", "infirmary"), ("Igiene", "fountain")
        };

        private readonly VillageGallery.Selection residentPage = new();
        private readonly List<WorkerController> roster = new();
        private readonly List<ConstructionSite> homes = new();
        private Texture2D residentArt;
        private WorkerController selectedResident;
        private ConstructionSite selectedHome;

        private void ResetResidentSelection()
        {
            selectedResident = null;
            selectedHome = null;
        }

        private void ResidentTile(ResidentPose pose, int x, int y, bool icon = false)
        {
            int tile = (int)pose;
            int row = tile / 7 + (village.Development.Era >= 2 ? 2 : 0);
            menu.Tile(residentArt, tile % 7, row, 7, 4, x, y, icon ? 70 : 224, icon ? 50 : 160);
        }

        private void DrawResidents()
        {
            if (village?.Life == null) return;
            if (residentArt == null) residentArt = Resources.Load<Texture2D>("VillageUI/resident_cards");
            ResidentTile(ResidentPose.Register, 55, 192, true);
            var tab = (ResidentTab)residentPage.category;
            switch (tab)
            {
                case ResidentTab.Register:
                case ResidentTab.Families:
                    DrawRoster(tab == ResidentTab.Families);
                    return;
                case ResidentTab.Housing:
                    DrawHousingRegister();
                    return;
                case ResidentTab.Community:
                    menu.Details(DrawCommunity);
                    menu.Footer("Comunità", $"In età lavorativa {coordinator.Workers.Count} · Minori {village.Life.Children} · In pensione {village.Life.Retirees}");
                    return;
            }
            if (village.Development.Era < 3)
            {
                menu.Text("Raggiungi la terza era.", 445, 418, 900, 36);
                return;
            }
            menu.Details(DrawResidentServices);
            menu.Footer(ResidentTabs[residentPage.category].title, $"Abitanti · {population.Current}");
        }

        private void DrawRoster(bool families)
        {
            roster.Clear();
            foreach (var person in workers)
                if (person != null && person.Routine != null && (!families || person.Routine.HasFamily))
                    roster.Add(person);
            if (roster.Count == 0)
            {
                menu.Text(families ? "Nessuna famiglia formata finora." : "Nessun abitante.", 439, 405, 930, 36);
                if (families) menu.Footer("Famiglie", village.Life.FamilyStatus);
                return;
            }

            // Births and deaths can change the list while this window is open.
            if (selectedResident != null)
            {
                int index = roster.IndexOf(selectedResident);
                if (index >= 0) residentPage.entry = index;
            }
            menu.Grid(roster.Count, DrawResidentCard);
            selectedResident = roster[residentPage.entry];
            var routine = selectedResident.Routine;
            string home = routine.HouseNumber > 0 ? $"Casa {routine.HouseNumber}" : "Senza alloggio";
            string detail = families ? routine.BornHere ? "Genitori · " + routine.Parents : "Figlio · " + routine.ChildName
                : routine.Activity(false);
            menu.Text(routine.Name, 63, 818, 310, 38, true, false);
            menu.Text(routine.AgeLabel + "  ·  " + home, 397, 820, 285, 30, false, false);
            menu.Text(detail, 706, 819, 355, 28, false, false, VillageUITheme.Success, true);
            if (!menu.Action("Mostra")) return;
            CloseOperation();
            village.Development.Inspect(selectedResident);
            routine.Focus();
            GUIUtility.ExitGUI();
        }

        private void DrawResidentCard(int index, int x, int y)
        {
            if (Event.current.type != EventType.Repaint) return;
            var person = roster[index];
            var routine = person.Routine;
            int space = routine.Name.IndexOf(' ');
            string name = space > 0 ? routine.Name.Substring(0, space) : routine.Name;
            string role = coordinator.TradeOf(person) switch
            {
                Trade.CraftPorter => "Trasporti botteghe",
                Trade.Caretaker => "Igiene",
                _ => routine.Role
            };
            string activity = routine.Activity(true);
            string caption = role + " · " + activity;
            if (caption.Length > 26) caption = activity.Length <= 24 ? activity : role;
            menu.TwoLineCaption(x, y, residentPage.entry == index, name, caption);
            var pose = PoseFor(person);
            int row = pose == ResidentPose.Specialist ? CityCharacters.Row(person.VisualTrade) : -1;
            if (row >= 0)
                menu.Tile(CityCharacters.Sheet, 0, row, CityCharacters.Columns, CityCharacters.Rows, x + 27, y + 3, 160, 160);
            else ResidentTile(pose, x + 41, y + 8);
            if (pose == ResidentPose.Specialist)
                menu.Workplace(WorkplaceSprite(coordinator.TradeOf(person)), x + 201, y + 98);
        }

        private ResidentPose PoseFor(WorkerController person)
        {
            var routine = person.Routine;
            if (routine.Retired) return ResidentPose.Elder;
            if (routine.IsChild) return routine.Age < 5 ? ResidentPose.Toddler :
                routine.Age < 12 ? ResidentPose.Child : ResidentPose.Teen;
            if (coordinator.IsFarmer(person)) return ResidentPose.Farmer;
            if (coordinator.IsLumberjack(person)) return ResidentPose.Wood;
            if (coordinator.IsGatherer(person)) return ResidentPose.Food;
            if (coordinator.IsStoneGatherer(person)) return ResidentPose.Stone;
            if (coordinator.IsBuilder(person)) return ResidentPose.Builder;
            if (coordinator.IsResearcher(person)) return ResidentPose.Research;
            return coordinator.TradeOf(person) == Trade.None ? ResidentPose.Idle : ResidentPose.Specialist;
        }

        private static string WorkplaceSprite(Trade trade) => trade switch
        {
            Trade.Miller => "mill", Trade.Baker => "bakery", Trade.Breeder => "coop",
            Trade.Merchant => "market", Trade.Doctor => "infirmary", Trade.Apothecary => "apothecary",
            Trade.Smith => "forge", Trade.Smelter => "foundry", Trade.CharcoalBurner => "kiln",
            Trade.Militia => "campfire_idle_1", Trade.Guard => "barracks",
            Trade.Caretaker => "fountain", Trade.Miner => "mine_entry", Trade.Explorer => "campfire_idle_1",
            Trade.Porter or Trade.CraftPorter => "storage_cart_3",
            _ => CityGoods.Building(trade).ToString().ToLowerInvariant()
        };

        private void DrawHousingRegister()
        {
            homes.Clear();
            foreach (var site in village.Houses)
                if (site != null && site.HasBaseHouse) homes.Add(site);
            if (homes.Count == 0)
            {
                menu.Text("Nessuna casa abitabile.", 445, 418, 900, 36);
                menu.Footer("Alloggi", $"Senza alloggio · {population.UnhousedResidents}");
                return;
            }
            if (selectedHome != null) residentPage.entry = homes.IndexOf(selectedHome);
            menu.Grid(homes.Count, DrawHomeCard);
            selectedHome = homes[residentPage.entry];
            int number = village.Life.HouseNumber(selectedHome);
            string names = "";
            foreach (var worker in workers)
                if (worker != null && worker.Routine?.HouseNumber == number)
                    names += (names.Length > 0 ? " · " : "") + worker.Routine.Name;
            menu.Footer($"Casa {number}", names.Length > 0 ? names : "Nessun occupante");
            if (!menu.Action("Mostra")) return;
            CloseOperation();
            village.Development.Inspect(selectedHome);
            if (Camera.main != null && Camera.main.TryGetComponent<WorldCameraController>(out var camera))
                camera.FocusVillage(selectedHome.transform.position);
            GUIUtility.ExitGUI();
        }

        private void DrawHomeCard(int index, int x, int y)
        {
            if (Event.current.type != EventType.Repaint) return;
            var house = homes[index];
            int number = village.Life.HouseNumber(house);
            int occupied = 0;
            foreach (var worker in workers)
                if (worker != null && worker.Routine?.HouseNumber == number) occupied++;
            menu.TwoLineCaption(x, y, residentPage.entry == index, $"Casa {number}",
                (house.IsStone ? "Pietra" : "Legno") + $" · {occupied}/{house.Beds} posti");
            if (house.IsStone) menu.Workplace("stone_house", x + 153, y + 90);
            else ResidentTile(ResidentPose.House, x + 41, y + 8);
        }

        private void DrawCommunity()
        {
            population.Morale.DrawPanel();
            GUILayout.Label(village.Life.FamilyStatus, VillageUITheme.Body);
            GUILayout.Label("A 65 anni si lascia il lavoro. Un adulto libero subentra se disponibile.", VillageUITheme.Muted);
            if (village.Life.Deaths == 0) return;
            GUILayout.Label("In memoria · " + village.Life.Deaths, VillageUITheme.Title);
            foreach (var entry in village.Life.Memorial) GUILayout.Label(entry, VillageUITheme.Muted);
        }

        private void DrawResidentServices()
        {
            if (residentPage.category == (int)ResidentTab.Health)
            {
                if (village.Development.Production.Infirmary?.IsComplete == true)
                    village.Development.Production.DrawAssignment(Trade.Doctor);
                village.Health.DrawHealth();
            }
            else
            {
                village.Development.Production.DrawAssignment(Trade.Caretaker);
                village.Hygiene.DrawPanel();
            }
        }
    }
}
