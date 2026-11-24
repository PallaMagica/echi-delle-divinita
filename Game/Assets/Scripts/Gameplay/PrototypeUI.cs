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
            if (introductionDismissed || (construction != null && construction.IsComplete)) return;
            var width = Mathf.Min(430f, Screen.width - 24f);
            GUILayout.BeginArea(new Rect(12f, 80f, width, 112f), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("IL PRIMO VILLAGGIO");
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("X", GUILayout.Width(25f))) introductionDismissed = true;
            GUILayout.EndHorizontal();
            GUILayout.Label("Assegna almeno un boscaiolo con + per raccogliere legno.");
            GUILayout.Label(construction == null
                ? "Poi ordina la casa con 4 legni e assegna un costruttore."
                : "Casa ordinata: servono 4 legni e un costruttore.");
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
            GUILayout.Label("ECHI DELLE DIVINITA", GUILayout.Width(165));
            GUILayout.Space(12);

            var residents = population == null ? "?/?" : population.Current + "/" + population.Capacity;
            GUILayout.Label("PERSONE  " + residents, GUILayout.Width(130));
            GUILayout.Label("LEGNO  " + ledger.StoredWood + "/" + ledger.WoodCapacity, GUILayout.Width(115));
            GUILayout.Label("LIBERI  " + (coordinator == null ? 0 : coordinator.Unassigned), GUILayout.Width(100));
            GUILayout.Label("CASA  " + GetHudConstructionStatus(), GUILayout.ExpandWidth(true));

            var oldColor = GUI.backgroundColor;
            GUI.backgroundColor = AccentTint;
            if (GUILayout.Button("COSTRUZIONI", GUILayout.Width(130), GUILayout.Height(32)))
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
            GUILayout.BeginArea(new Rect(x, 80f, 280f, 145f), GUI.skin.box);
            GUILayout.Label("ASSEGNA LAVORI");
            DrawAssignmentRow("Boscaioli", coordinator.Lumberjacks, true);
            DrawAssignmentRow("Costruttori", coordinator.Builders, false);
            GUILayout.Label("Non assegnati: " + coordinator.Unassigned);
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
            if (construction == null) return "non ordinata";
            if (construction.IsComplete) return "completata";
            if (construction.State == ConstructionState.Building)
                return Mathf.RoundToInt(construction.Progress * 100) + "%";
            return "in attesa";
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
            GUILayout.Label("Stato: " + GetConstructionStatus());

            GUI.enabled = construction == null && ledger.StoredWood >= ConstructionSite.WoodCost &&
                coordinator != null && coordinator.Builders > 0;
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
            if (construction == null)
            {
                if (ledger.StoredWood < ConstructionSite.WoodCost) return "Servono 4 legni nel deposito";
                if (coordinator == null || coordinator.Builders == 0) return "Assegna almeno un costruttore";
                return "Pronta: puoi ordinare la costruzione";
            }
            if (construction.IsComplete) return "Completata";
            if (construction.State == ConstructionState.Building)
                return "In costruzione (" + Mathf.RoundToInt(construction.Progress * 100) + "%)";
            return "In attesa delle risorse e dei costruttori";
        }

        private void RequestHouseConstruction()
        {
            var bootstrap = FindFirstObjectByType<PrototypeBootstrap>();
            if (bootstrap == null || !bootstrap.TryStartHouseConstruction())
            {
                constructionFeedback = "Non puoi ancora costruire: soddisfa prima i requisiti della casa.";
                return;
            }

            construction = bootstrap.HouseConstruction;
            constructionFeedback = "Ordine inviato: gli abitanti prepareranno il cantiere.";
        }
    }
}
