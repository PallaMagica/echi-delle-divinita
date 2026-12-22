using UnityEngine;
using UnityEngine.InputSystem;

namespace Echi.Gameplay
{
    /// <summary>Play-mode controls for building reproducible gameplay situations.</summary>
    public sealed class DebugToolsUI : MonoBehaviour
    {
        private enum Placement { None, Tree, Mushrooms, Berries, Pebbles, Rock, Resident, House, Village }
        private static readonly string[] Labels =
        { "Nessuno", "Albero", "Funghi", "Bacche", "Ciottoli", "Roccia", "Abitante", "Casa", "Villaggio" };
        private PrototypeBootstrap village;
        private InfiniteBiomeWorld world;
        private Placement selected;
        private bool open;
        public bool IsOpen => open;
        private string feedback = "Scegli un oggetto, poi clicca su una cella libera.";
        private Rect panel;
        private Vector2 scrollPosition;
        private Rect ToggleRect => new Rect(12f, Screen.height - 42f, 105f, 30f);
        private Rect PanelRect => new Rect(12f, Screen.width < 760 ? 126f : 106f,
            Mathf.Min(345f, Screen.width - 24f),
            Mathf.Max(1f, Mathf.Min(420f, Screen.height - (Screen.width < 760 ? 126f : 106f) - 60f)));
        public bool BlocksWorldInput(Vector2 point) => open && (ToggleRect.Contains(point) || PanelRect.Contains(point));

        public void Initialize(PrototypeBootstrap owner, InfiniteBiomeWorld biomeWorld)
        { village = owner; world = biomeWorld; }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
            {
                open = !open;
                if (!open) selected = Placement.None;
            }
            if (!open || selected == Placement.None || village == null ||
                (!village.VillageStarted && selected != Placement.Village) ||
                Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame || Camera.main == null)
                return;
            var cameraController = Camera.main.GetComponent<WorldCameraController>();
            if (cameraController != null && cameraController.IsMapView) return;
            var screen = Mouse.current.position.ReadValue();
            var guiPoint = new Vector2(screen.x, Screen.height - screen.y);
            var gameplayUi = village.GetComponent<PrototypeUI>();
            if (gameplayUi != null && gameplayUi.BlocksWorldInput(guiPoint)) return;
            if (BlocksWorldInput(guiPoint) || (!village.VillageStarted && guiPoint.y <= 92f)) return;
            var position = (Vector2)Camera.main.ScreenToWorldPoint(
                new Vector3(screen.x, screen.y, -Camera.main.transform.position.z));
            if (selected == Placement.Village)
                feedback = village.DebugStartVillage(position) ? "Villaggio di prova avviato." :
                    "Scegli una cella di terra percorribile.";
            else if (selected == Placement.Resident)
                feedback = village.DebugSpawnResident(position) ? "Abitante aggiunto." :
                    "Scegli una cella di terra percorribile.";
            else if (selected == Placement.House)
                feedback = village.DebugPlaceHouseSite(position) ? "Cantiere piazzato; assegna un costruttore." :
                    "Serve un lotto libero, distante da falÃ² e deposito.";
            else if (world == null)
                feedback = "Il posizionamento delle risorse richiede la mappa dei biomi.";
            else
                if (world.TryPlaceDebugResource(position,
                    (InfiniteBiomeWorld.DebugResourceKind)((int)selected - 1), out feedback)) village.Reports.MarkDebug(selected.ToString());
        }

        private void OnGUI()
        {
            if (village == null) return;
            var gameplayUi = village.GetComponent<PrototypeUI>();
            if (gameplayUi != null && gameplayUi.IsResearchOpen) return;
            if (!open) return;
            var toggle = ToggleRect;
            if (GUI.Button(toggle, open ? "F3  Chiudi" : "F3  Debug"))
            {
                open = !open;
                if (!open) selected = Placement.None;
            }
            if (!open) return;
            panel = PanelRect;
            GUILayout.BeginArea(panel, GUI.skin.box);
            scrollPosition = GUILayout.BeginScrollView(scrollPosition);
            GUILayout.Label("DEBUG - PROVA MECCANICHE");
            var reports = village.Reports;
            GUILayout.Label(reports.Status);
            if (world != null) GUILayout.Label("Seed della partita: " + world.Seed);
            if (GUILayout.Button("Apri archivio")) reports.OpenArchive();
            if (GUILayout.Button("Salva ora")) reports.SaveNow();
            if (!village.VillageStarted)
            {
                GUILayout.Label("Scegli Villaggio e clicca su una cella di terra per avviare una prova.");
                DrawTool(Placement.Village);
                GUILayout.Label(feedback, GUI.skin.box);
                GUILayout.EndScrollView();
                GUILayout.EndArea();
                return;
            }
            GUILayout.Label("Piazza risorse e abitanti con un clic sulla mappa.");
            GUILayout.BeginHorizontal();
            for (var i = 0; i < 4; i++) DrawTool((Placement)i);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            for (var i = 4; i < (int)Placement.Village; i++) DrawTool((Placement)i);
            GUILayout.EndHorizontal();
            GUILayout.Label(feedback, GUI.skin.box);
            GUILayout.Space(5);
            GUILayout.Label("TEMPO");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Pausa")) Time.timeScale = 0f;
            if (GUILayout.Button("0.25x")) Time.timeScale = .25f;
            if (GUILayout.Button("1x")) Time.timeScale = 1f;
            if (GUILayout.Button("2x")) Time.timeScale = 2f;
            if (GUILayout.Button("3x")) Time.timeScale = 3f;
            if (GUILayout.Button("15x")) Time.timeScale = 15f;
            GUILayout.EndHorizontal();
            GUILayout.Space(5);
            GUILayout.Label("RIFORNISCI DEPOSITO");
            var ledger = village.Resources;
            if (ledger != null)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("+4 legno"))
                    ledger.TryDeposit(Mathf.Min(4, ledger.FreeWoodSpace), "debug");
                if (GUILayout.Button("+5 cibo")) ledger.DepositFood(5, "debug");
                if (GUILayout.Button("+5 pietra")) { if (ledger.DepositStone(5) > 0) reports.MarkDebug("stone_supply"); }
                GUILayout.EndHorizontal();
                GUILayout.Label($"Scorte: legno {ledger.StoredWood}/{ledger.WoodCapacity} | " +
                    $"razioni {ledger.StoredFood} | deposito {ledger.FoodUnits}/{ledger.CurrentFoodCapacity} | " +
                    $"pietra {ledger.StoredStone}/{ResourceLedger.StoneCapacity}");
                var research = village.Research;
                if (research != null)
                {
                    GUILayout.Space(5);
                    GUILayout.Label("UTENSILI PRIMITIVI: " +
                        (research.PrimitiveToolsUnlocked ? "scoperti" : "in corso"));
                    GUILayout.Label($"Consegne: legno {ledger.TotalDeposited}/{research.RequiredWood} | " +
                        $"ciottoli {ledger.TotalPebblesDeposited}/{research.RequiredPebbles}");
                    GUILayout.Label("LAVORAZIONE DELLA PIETRA: " +
                        (research.StoneHousesUnlocked ? "scoperta" : "in corso"));
                    GUILayout.Label($"Pietra estratta: {research.MasonryStoneProgress}/{research.RequiredExtractedStone}");
                }
            }
            var population = village.Population;
            if (population != null)
            {
                GUILayout.Label($"Abitanti {population.Current} | letti {population.Capacity} | " +
                    $"case {village.CompletedHouseCount}/{village.HouseCount}");
                GUILayout.Label("Alimentazione: " + population.FoodStatus + " | razioni in attesa " + population.PendingRations);
                GUILayout.Label($"Cibo/min di gioco: richiesto {population.RequiredFoodPerMinute:0.#} | " +
                    $"netto {population.DeliveredFoodPerMinute:0.#} | consumato {population.ConsumedFoodPerMinute:0.#}");
                GUILayout.Label($"Autonomia senza consegne {population.FoodAutonomySeconds:0} s | " +
                    $"razioni mancate negli ultimi 120 s: {population.MissedRationsRecently}");
                GUILayout.Label(population.ArrivalStatus);
            }
            GUILayout.Label("Case: " + village.HousingStatus);
            if (village.Jobs != null)
            {
                GUILayout.Space(6);
                GUILayout.Label("LAVORATORI");
                foreach (var worker in village.Jobs.Workers)
                    if (worker != null)
                    {
                        var walker = worker.GetComponent<WorkerMovement>();
                        GUILayout.Label(worker.name + ": " + worker.DebugStatus +
                            (walker == null ? "" : " | percorsi " + walker.RoutesPlanned));
                    }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawTool(Placement tool)
        {
            var previous = GUI.backgroundColor;
            if (selected == tool) GUI.backgroundColor = new Color(.75f, .9f, .55f);
            if (GUILayout.Button(Labels[(int)tool], GUILayout.Height(30f))) selected = tool;
            GUI.backgroundColor = previous;
        }

        private void OnDisable() { Time.timeScale = 1f; }
    }
}
