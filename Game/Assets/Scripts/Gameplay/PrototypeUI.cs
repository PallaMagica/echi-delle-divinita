using UnityEngine;

namespace Echi.Gameplay
{
    public sealed class PrototypeUI : MonoBehaviour
    {
        private static readonly Color OverlayTint = new Color(.08f, .11f, .13f, .92f);
        private static readonly Color PanelTint = new Color(.16f, .22f, .19f, .98f);
        private static readonly Color AccentTint = new Color(.78f, .61f, .33f, 1f);

        private WorkerController[] workers;
        private ResourceLedger ledger;
        private ConstructionSite construction;
        private TreeResource[] trees;
        private VillageJobCoordinator coordinator;
        private VillagePopulation population;
        private PrototypeBootstrap village;
        private bool constructionMenuOpen;
        private bool introductionDismissed;
        private string constructionFeedback = string.Empty;

        public void Initialize(WorkerController[] villagers, ResourceLedger resources, ConstructionSite site,
            TreeResource[] sources, VillageJobCoordinator jobCoordinator)
        {
            workers = villagers;
            ledger = resources;
            construction = site;
            trees = sources;
            coordinator = jobCoordinator;
        }

        public void SetConstructionSite(ConstructionSite site)
        {
            construction = site;
        }

        public void SetPopulation(VillagePopulation villagePopulation)
        {
            population = villagePopulation;
        }

        public void SetVillage(PrototypeBootstrap owner) { village = owner; }

        public void SetWorkers(WorkerController[] villagers)
        {
            workers = villagers;
        }

        private void OnGUI()
        {
            if (workers == null || ledger == null) return;
            DrawHud();
            DrawWorkAssignments();
            DrawIntroduction();
            DrawConstructionMenu();
        }

        private void DrawIntroduction()
        {
            if (introductionDismissed || (village != null && village.CompletedHouseCount > 0)) return;
            var width = Mathf.Min(430f, Screen.width - 24f);
            GUILayout.BeginArea(new Rect(12f, 80f, width, 112f), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("IL PRIMO VILLAGGIO");
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("X", GUILayout.Width(25f))) introductionDismissed = true;
            GUILayout.EndHorizontal();
            GUILayout.Label("Assegna raccoglitori per funghi e bacche, boscaioli per il legno.");
            GUILayout.Label("Ordina le case con 4 legni ciascuna e assegna un costruttore.");
            GUILayout.Label("Muovi la camera con WASD o le frecce; zoom con la rotella.");
            GUILayout.EndArea();
        }

        private void DrawHud()
        {
            const float barHeight = 58f;
            const float sideMargin = 12f;
            var bar = new Rect(sideMargin, sideMargin, Screen.width - sideMargin * 2f, barHeight);
            var previousColor = GUI.color;
            GUI.color = PanelTint;
            GUI.Box(bar, GUIContent.none);
            GUI.color = previousColor;

            GUILayout.BeginArea(new Rect(bar.x + 14f, bar.y + 9f, bar.width - 28f, bar.height - 18f));
            GUILayout.BeginHorizontal();
            var compact = Screen.width < 900;
            GUILayout.Label(compact ? "ECHI" : "ECHI DELLE DIVINITA", GUILayout.Width(compact ? 65 : 165));
            GUILayout.Space(compact ? 4 : 12);

            var residents = population == null ? "?" : population.Current.ToString();
            var beds = population == null ? "?" : population.Capacity.ToString();
            GUILayout.Label("ABITANTI  " + residents + "  POSTI  " + beds, GUILayout.Width(compact ? 145 : 190));
            GUILayout.Label("LEGNO  " + ledger.StoredWood + "/" + ledger.WoodCapacity, GUILayout.Width(compact ? 90 : 115));
            GUILayout.Label("PIETRA  " + ledger.StoredStone + "/" + ResourceLedger.StoneCapacity, GUILayout.Width(compact ? 90 : 115));
            GUILayout.Label("LIBERI  " + (coordinator == null ? 0 : coordinator.Unassigned), GUILayout.Width(compact ? 65 : 100));
            GUILayout.Label("CASE  " + GetHudConstructionStatus(), GUILayout.ExpandWidth(true));

            var oldColor = GUI.backgroundColor;
            GUI.backgroundColor = AccentTint;
            if (GUILayout.Button("COSTRUZIONI", GUILayout.Width(compact ? 115 : 130), GUILayout.Height(32)))
            {
                constructionMenuOpen = !constructionMenuOpen;
                constructionFeedback = string.Empty;
            }
            GUI.backgroundColor = oldColor;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawWorkAssignments()
        {
            if (coordinator == null) return;
            var x = Mathf.Max(12f, Screen.width - 292f);
            GUILayout.BeginArea(new Rect(x, 80f, 280f, 205f), GUI.skin.box);
            GUILayout.Label("ASSEGNA LAVORI");
            DrawAssignmentRow("Boscaioli", coordinator.Lumberjacks, true);
            DrawAssignmentRow("Costruttori", coordinator.Builders, false);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Raccoglitori", GUILayout.Width(125f));
            if (GUILayout.Button("-", GUILayout.Width(30f))) coordinator.TrySetAssignments(coordinator.Lumberjacks, coordinator.Builders, coordinator.Gatherers - 1);
            GUILayout.Label(coordinator.Gatherers.ToString(), GUILayout.Width(25f));
            if (GUILayout.Button("+", GUILayout.Width(30f))) coordinator.TrySetAssignments(coordinator.Lumberjacks, coordinator.Builders, coordinator.Gatherers + 1);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Pietra", GUILayout.Width(125f));
            if (GUILayout.Button("-", GUILayout.Width(30f))) coordinator.TrySetAssignments(coordinator.Lumberjacks, coordinator.Builders, coordinator.Gatherers, coordinator.StoneGatherers - 1);
            GUILayout.Label(coordinator.StoneGatherers.ToString(), GUILayout.Width(25f));
            if (GUILayout.Button("+", GUILayout.Width(30f))) coordinator.TrySetAssignments(coordinator.Lumberjacks, coordinator.Builders, coordinator.Gatherers, coordinator.StoneGatherers + 1);
            GUILayout.EndHorizontal();
            GUILayout.Label("Non assegnati: " + coordinator.Unassigned);
            GUILayout.Label("Cibo: " + ledger.StoredFood + "/" + ResourceLedger.FoodCapacity +
                (population != null && population.Hungry ? " - fame: crescita sospesa" : ""));
            GUILayout.EndArea();
        }

        private void DrawAssignmentRow(string title, int count, bool lumberjacks)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(title, GUILayout.Width(125f));
            if (GUILayout.Button("-", GUILayout.Width(30f)))
                coordinator.TrySetAssignments(coordinator.Lumberjacks - (lumberjacks ? 1 : 0),
                    coordinator.Builders - (lumberjacks ? 0 : 1));
            GUILayout.Label(count.ToString(), GUILayout.Width(25f));
            if (GUILayout.Button("+", GUILayout.Width(30f)))
                coordinator.TrySetAssignments(coordinator.Lumberjacks + (lumberjacks ? 1 : 0),
                    coordinator.Builders + (lumberjacks ? 0 : 1));
            GUILayout.EndHorizontal();
        }

        private string GetHudConstructionStatus()
        {
            if (village == null || village.HouseCount == 0) return "0";
            return village.CompletedHouseCount + "/" + village.HouseCount +
                (village.ActiveHouseCount > 0 ? " (" + village.ActiveHouseCount + " in corso)" : "");
        }

        private void DrawConstructionMenu()
        {
            if (!constructionMenuOpen) return;

            var previousColor = GUI.color;
            GUI.color = OverlayTint;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previousColor;

            const float width = 440f;
            const float height = 320f;
            var window = new Rect((Screen.width - width) * .5f, (Screen.height - height) * .5f, width, height);
            GUI.color = PanelTint;
            GUI.Box(window, GUIContent.none);
            GUI.color = previousColor;

            GUILayout.BeginArea(new Rect(window.x + 22, window.y + 18, width - 44, height - 36));
            GUILayout.BeginHorizontal();
            GUILayout.Label("MENU COSTRUZIONI", GUILayout.Height(28));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("CHIUDI", GUILayout.Width(80), GUILayout.Height(28))) constructionMenuOpen = false;
            GUILayout.EndHorizontal();

            GUILayout.Space(12);
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("CASA DEI COLONI");
            GUILayout.Label("Una casa semplice per accogliere la comunità.");
            GUILayout.Label("Costo: " + ConstructionSite.WoodCost + " legno");
            GUILayout.Label("Ogni casa: +1 posto. Nuovi abitanti ogni 60 secondi se c'e spazio.");
            GUILayout.Label("Stato: " + GetConstructionStatus());

            GUI.enabled = village != null && village.CanOrderHouse;
            var oldColor = GUI.backgroundColor;
            GUI.backgroundColor = AccentTint;
            if (GUILayout.Button("COSTRUISCI CASA", GUILayout.Height(38))) RequestHouseConstruction();
            GUI.backgroundColor = oldColor;
            GUI.enabled = true;
            GUILayout.EndVertical();

            if (!string.IsNullOrEmpty(constructionFeedback))
            {
                GUILayout.Space(10);
                GUILayout.Label(constructionFeedback, GUI.skin.box);
            }
            GUILayout.EndArea();
        }

        private string GetConstructionStatus()
        {
            if (village == null) return "Villaggio non disponibile";
            var summary = village.CompletedHouseCount + " completate, " + village.ActiveHouseCount + " in corso. ";
            if (coordinator == null || coordinator.Builders == 0) return summary + "Assegna un costruttore";
            if (village.CanOrderHouse) return summary + "Puoi ordinare un'altra casa";
            return summary + "Attendi altro legno nel deposito";
        }

        private void RequestHouseConstruction()
        {
            var bootstrap = FindFirstObjectByType<PrototypeBootstrap>();
            if (bootstrap == null || !bootstrap.TryStartHouseConstruction())
            {
                constructionFeedback = "Casa non ordinata: controlla risorse, costruttori e spazio libero collegabile al falò.";
                return;
            }

            construction = bootstrap.HouseConstruction;
            constructionFeedback = "Casa " + bootstrap.HouseCount + " ordinata: gli abitanti prepareranno il cantiere.";
        }
    }
}
