using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echi.Gameplay
{
    public sealed class VillageDevelopment : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Settings
        {
            [Min(4)] public int eraPopulation = 10;
            [Range(1, 25)] public int upgradeStoneCost = 6;
            [Min(1)] public float agricultureWorkSeconds = 30;
            [Min(1)] public int granaryCapacity = 120;
            [Min(1)] public int fieldYield = 18;
            [Min(1)] public float fieldGrowthSeconds = 70;
        }
        public int UpgradeCost => upgradeStoneCost;
        public int GranaryBonus => granaryCapacity;
        public float ResearchWorkRequired => agricultureWorkSeconds;
        private bool hasSickles;
        public string FieldDescription => "Resa circa " + (fieldYield / 9f).ToString("0.#") + " cibi per tile, crescita " + fieldGrowthSeconds + " s" +
            (hasSickles ? ". Falci: +1 cibo ogni 3 celle o frazione." : "");
        internal void EquipSickles()
        {
            hasSickles = true;
            foreach (var field in fields) field.HasSickles = true;
        }
        [SerializeField, Min(4)] private int eraPopulation = 10;
        [SerializeField, Min(1)] private int upgradeStoneCost = 6;
        [SerializeField, Min(1)] private float agricultureWorkSeconds = 30;
        [SerializeField, Min(1)] private int granaryCapacity = 120;
        [SerializeField, Min(1)] private int fieldYield = 18;
        [SerializeField, Min(1)] private float fieldGrowthSeconds = 70;
        public int StoneReserve { get; set; } = 4;
        public bool WantsUpgradeFirst { get; set; } = true;
        public bool CampaignPaused { get; private set; }
        public bool CampaignActive => authorized.Count > 0;
        public int CampaignRemaining => authorized.Count;
        public int Era { get; private set; } = 1;
        public int EraPopulation => eraPopulation;
        public bool UpgradeInProgress => upgrading != null && !upgrading.IsStone;
        public bool AgricultureUnlocked { get; private set; }
        public bool ResearchPaid { get; private set; }
        public bool ResearchPaused { get; private set; }
        public float ResearchProgress => researchWork / agricultureWorkSeconds;
        public ConstructionSite ResearchHall { get; private set; }
        public ConstructionSite Granary { get; private set; }
        public bool PlacingField { get; private set; }
        public int FieldWidth { get; private set; } = 3;
        public int FieldHeight { get; private set; } = 3;
        public const int MaximumFieldTiles = 15;
        private bool draggingField;
        private Vector3Int dragStart, dragEnd;
        public string Message { get; private set; } = "";
        public string CampaignStatus { get; private set; } = "Nessuna campagna";
        public IReadOnlyList<FieldPlot> Fields => fields;
        public int StoneHouseCount
        {
            get { var n = 0; foreach (var h in village.Houses) if (h != null && h.IsStone) n++; return n; }
        }
        public string EraRequirements => "Utensili " + (village.Research.PrimitiveToolsUnlocked ? "si" : "no") +
            " | Muratura " + (village.Research.StoneHousesUnlocked ? "si" : "no") +
            " | Case di pietra " + StoneHouseCount + "/1 | Abitanti " + village.Population.Current + "/" + eraPopulation;
        private PrototypeBootstrap village;
        private InfiniteBiomeWorld world;
        private readonly Queue<ConstructionSite> authorized = new Queue<ConstructionSite>();
        private readonly List<FieldPlot> fields = new List<FieldPlot>();
        private int nextFieldNumber = 1;
        private ConstructionSite upgrading;
        private float researchWork;
        private Component selectedBuilding;
        private bool confirmFieldRemoval;
        private Rect buildingWindow;
        public bool BlocksWorldInput(Vector2 point) => selectedBuilding != null && buildingWindow.Contains(point);
        internal bool CoversGuide(Rect guide) => PlacingField || (selectedBuilding != null && buildingWindow.Overlaps(guide));
        public FieldPlot AssignedField(WorkerController worker)
        {
            var j = village.Jobs;
            var index = j.Workers.IndexOf(worker) - j.Lumberjacks - j.Builders - j.Gatherers - j.StoneGatherers;
            if (index < 0 || index >= j.Farmers) return null;
            foreach (var field in fields)
            {
                if (index < field.WorkersAssigned) return field;
                index -= field.WorkersAssigned;
            }
            return null;
        }
        public bool SetFieldWorkers(FieldPlot field, int count)
        {
            if (!fields.Contains(field) || count < 0 || count > field.WorkerLimit) return false;
            var j = village.Jobs;
            var delta = count - field.WorkersAssigned;
            if (!j.TrySetAssignments(j.Lumberjacks, j.Builders, j.Gatherers, j.StoneGatherers, j.Farmers + delta, j.Researchers)) return false;
            field.WorkersAssigned = count;
            Log("player_decision", field.name, "workers_" + count);
            return true;
        }
        public bool SetResearchWorkers(int count)
        {
            if (ResearchHall == null || !ResearchHall.IsComplete || count < 0 || count > 2) return false;
            var j = village.Jobs;
            if (!j.TrySetAssignments(j.Lumberjacks, j.Builders, j.Gatherers, j.StoneGatherers, j.Farmers, count)) return false;
            Log("player_decision", "research_hall", "workers_" + count);
            return true;
        }
        private void SelectBuilding(Vector2 position)
        {
            confirmFieldRemoval = false;
            foreach (var field in fields)
                if (Mathf.Abs(field.transform.position.x - position.x) <= field.Width * .5f && Mathf.Abs(field.transform.position.y - position.y) <= field.Height * .5f)
                { selectedBuilding = field; return; }
            if (ResearchHall != null && Vector2.Distance(position, ResearchHall.transform.position) <= 1.1f) selectedBuilding = ResearchHall;
            else if (Granary != null && Vector2.Distance(position, Granary.transform.position) <= 1.1f) selectedBuilding = Granary;
            else selectedBuilding = null;
        }
        private void OnGUI()
        {
            var previousDepth = GUI.depth;
            GUI.depth = -10;
            try
            {
                if (Camera.main == null || village.GetComponent<DebugToolsUI>().IsOpen) return;
                if (PlacingField && draggingField)
                {
                    var a = Camera.main.WorldToScreenPoint(world.GroundTilemap.GetCellCenterWorld(Vector3Int.Min(dragStart, dragEnd)) - Vector3.one * .5f);
                    var b = Camera.main.WorldToScreenPoint(world.GroundTilemap.GetCellCenterWorld(Vector3Int.Max(dragStart, dragEnd)) + Vector3.one * .5f);
                    var rect = Rect.MinMaxRect(Mathf.Min(a.x,b.x), Screen.height - Mathf.Max(a.y,b.y), Mathf.Max(a.x,b.x), Screen.height - Mathf.Min(a.y,b.y));
                    var area = FieldWidth * FieldHeight;
                    var previous = GUI.color;
                    GUI.color = area <= MaximumFieldTiles ? new Color(.6f,1f,.6f) : new Color(1f,.5f,.5f);
                    GUI.Box(rect, FieldWidth + " x " + FieldHeight + " = " + area + "/15 tile");
                    GUI.Label(new Rect(rect.x, Mathf.Max(5,rect.y-25), 350,25), "Costo " + Mathf.CeilToInt(2*area/9f) + " legni | Posti " + Mathf.CeilToInt(area/6f));
                    GUI.color = previous;
                }
                if (selectedBuilding == null || village.GetComponent<PrototypeUI>().IsResearchOpen) return;
                var point = Camera.main.WorldToScreenPoint(selectedBuilding.transform.position);
                VillageUITheme.Ensure();
                var height = confirmFieldRemoval ? 380 : 310;
                if (selectedBuilding is FieldPlot && FieldsDelegated) height += 40;
                buildingWindow = new Rect(Mathf.Clamp(point.x - 140, 5, Mathf.Max(5, Screen.width - 285)),
                    Mathf.Clamp(Screen.height - point.y - height - 5, 5, Mathf.Max(5, Screen.height - height - 5)), 280, height);
                buildingWindow = GUI.Window(GetInstanceID(), buildingWindow, DrawBuildingWindow, GUIContent.none, VillageUITheme.Panel);
            }
            finally { GUI.depth = previousDepth; }
        }
        private bool FieldsDelegated => village.GetComponent<VillageSteward>() is VillageSteward steward && steward.ManagesFields;

        private void DrawBuildingWindow(int id)
        {
            GUI.Label(new Rect(12, 8, 226, 24), selectedBuilding.name, VillageUITheme.Title);
            if (GUI.Button(new Rect(244, 8, 25, 24), "X", VillageUITheme.QuietButton)) { selectedBuilding = null; confirmFieldRemoval = false; GUIUtility.ExitGUI(); }
            GUILayout.Space(26);
            var field = selectedBuilding as FieldPlot;
            if (field != null)
            {
                GUILayout.Label("Contadini " + field.WorkersAssigned + "/" + field.WorkerLimit, VillageUITheme.Body);
                if (FieldsDelegated)
                    GUILayout.Label("Gestione delegata. Modificare gli incarichi sospende il mandato.", VillageUITheme.Muted);
                GUILayout.BeginHorizontal();
                GUI.enabled = field.WorkersAssigned > 0;
                if (GUILayout.Button("-", VillageUITheme.Button)) { SetFieldWorkers(field, field.WorkersAssigned - 1); GUIUtility.ExitGUI(); }
                GUI.enabled = field.WorkersAssigned < field.WorkerLimit && village.Jobs.Unassigned > 0;
                if (GUILayout.Button("+", VillageUITheme.Button)) { SetFieldWorkers(field, field.WorkersAssigned + 1); GUIUtility.ExitGUI(); }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                GUILayout.Label(field.Description, VillageUITheme.Body);
                GUILayout.Label("Fase: " + field.Status + (field.Stage == CropStage.Growing ? " - " + field.RemainingGrowth.ToString("0") + " s" : ""), VillageUITheme.Body);
                GUILayout.Label("Raccolto in attesa: " + field.Stock, VillageUITheme.Body);
                if (field.Stage == CropStage.Growing)
                    GUILayout.Label("Il grano cresce anche senza contadini.", VillageUITheme.Muted);
                else if (field.WorkersAssigned == 0)
                    GUILayout.Label(FieldsDelegated ? "In attesa dell’amministratore" : "Assegna almeno un contadino", VillageUITheme.Body);
                if (village.Resources.FreeFoodSpace == 0) GUILayout.Label("Deposito pieno: il raccolto resta qui", VillageUITheme.Body);
                if (!confirmFieldRemoval)
                {
                    if (GUILayout.Button("Rimuovi campo", VillageUITheme.Button)) { confirmFieldRemoval = true; GUIUtility.ExitGUI(); }
                }
                else
                {
                    GUILayout.Label("Il raccolto nel campo andrà perso. Nessun rimborso del legno.", VillageUITheme.Body);
                    if (GUILayout.Button("Conferma rimozione", VillageUITheme.Button)) { RemoveField(field); GUIUtility.ExitGUI(); }
                    if (GUILayout.Button("Annulla rimozione", VillageUITheme.Button)) { confirmFieldRemoval = false; GUIUtility.ExitGUI(); }
                }
            }
            else if (selectedBuilding == ResearchHall)
            {
                GUILayout.Label(ResearchHall.IsComplete ? "Ricercatori " + village.Jobs.Researchers + "/2" : "Costruzione in corso", VillageUITheme.Body);
                GUILayout.BeginHorizontal();
                GUI.enabled = village.Jobs.Researchers > 0;
                if (GUILayout.Button("-", VillageUITheme.Button)) { SetResearchWorkers(village.Jobs.Researchers - 1); GUIUtility.ExitGUI(); }
                GUI.enabled = ResearchHall.IsComplete && village.Jobs.Researchers < 2 && village.Jobs.Unassigned > 0;
                if (GUILayout.Button("+", VillageUITheme.Button)) { SetResearchWorkers(village.Jobs.Researchers + 1); GUIUtility.ExitGUI(); }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                GUILayout.Label("Agricoltura " + Mathf.Min(100, ResearchProgress * 100).ToString("0") + "%", VillageUITheme.Body);
                if (!AgricultureUnlocked && GUILayout.Button(ResearchPaid ? "Riprendi ricerca" : "Avvia ricerca (4 legni, 2 pietre)", VillageUITheme.Button)) { StartAgriculture(); GUIUtility.ExitGUI(); }
                if (ResearchPaid && !AgricultureUnlocked && GUILayout.Button("Sospendi ricerca", VillageUITheme.Button)) { PauseResearch(); GUIUtility.ExitGUI(); }
                if (village.Jobs.Researchers == 0) GUILayout.Label("La ricerca attende ricercatori", VillageUITheme.Body);
            }
            else GUILayout.Label(Granary.IsComplete ? "Capienza alimentare totale: " + village.Resources.CurrentFoodCapacity : "Granaio in costruzione", VillageUITheme.Body);
            GUILayout.Label("Abitanti disponibili: " + village.Jobs.Unassigned, VillageUITheme.Body);
        }

        public void Initialize(PrototypeBootstrap owner, InfiniteBiomeWorld map, Settings settings = null)
        {
            village = owner; world = map;
            if (settings == null) return;
            eraPopulation = Mathf.Max(4, settings.eraPopulation);
            upgradeStoneCost = Mathf.Clamp(settings.upgradeStoneCost, 1, 25);
            agricultureWorkSeconds = Mathf.Max(1, settings.agricultureWorkSeconds);
            granaryCapacity = Mathf.Max(1, settings.granaryCapacity);
            fieldYield = Mathf.Max(1, settings.fieldYield);
            fieldGrowthSeconds = Mathf.Max(1, settings.fieldGrowthSeconds);
        }
        private void Log(string name, string subject, string state) => village.Reports.Record(name, subject, state);
        internal void Capture(VillageSnapshot data)
        {
            data.era = Era;
            data.reserve = StoneReserve;
            data.upgradeFirst = WantsUpgradeFirst;
            data.campaignPaused = CampaignPaused;
            var houses = new List<ConstructionSite>(village.Houses);
            data.campaign = System.Array.ConvertAll(authorized.ToArray(), site => houses.IndexOf(site));
            data.agriculture = AgricultureUnlocked;
            data.paid = ResearchPaid;
            data.researchPaused = ResearchPaused;
            data.researchWork = researchWork;
            data.nextField = nextFieldNumber;
            data.fields = fields.ConvertAll(field => field.Capture()).ToArray();
        }

        internal void RegisterBuilding(ConstructionSite site, bool isUpgrade)
        {
            if (isUpgrade) upgrading = site;
            if (site.Kind == VillageBuilding.ResearchHall) ResearchHall = site;
            if (site.Kind != VillageBuilding.Granary) return;
            Granary = site;
            site.Completed += () => village.Resources.AddFoodCapacity(granaryCapacity);
        }

        internal void Restore(VillageSnapshot data)
        {
            Era = data.era;
            StoneReserve = data.reserve;
            WantsUpgradeFirst = data.upgradeFirst;
            CampaignPaused = data.campaignPaused;
            foreach (var index in data.campaign) authorized.Enqueue(village.Houses[index]);
            if (CampaignActive) CampaignStatus = upgrading != null ? "Miglioramento in corso" : "In attesa";
            AgricultureUnlocked = data.agriculture;
            ResearchPaid = data.paid;
            ResearchPaused = data.researchPaused;
            researchWork = data.researchWork;
            nextFieldNumber = data.nextField;
            foreach (var saved in data.fields)
            {
                world.ReserveFarmland(saved.cells);
                var field = CreateField(saved.name, saved.position, saved.width, saved.height);
                field.Restore(saved);
            }
        }

        public bool StartCampaign()
        {
            if (CampaignActive || upgrading != null || !village.Research.StoneHousesUnlocked) return false;
            foreach (var h in village.Houses)
                if (h != null && h.IsComplete && !h.IsStone) authorized.Enqueue(h);
            CampaignPaused = false;
            if (CampaignActive) Log("player_decision", "house_campaign", "authorized");
            return CampaignActive;
        }
        public void ToggleCampaign()
        {
            CampaignPaused = !CampaignPaused;
            Log("player_decision", "house_campaign", CampaignPaused ? "paused" : "resumed");
        }
        public bool TryBeginUpgrade()
        {
            if (upgrading != null || CampaignPaused || !CampaignActive) return false;
            foreach (var site in village.Jobs.Constructions)
                if (site != null && !site.IsComplete) return false;
            if (!WantsUpgradeFirst && village.Population.AvailableHousing == 0 && village.CanOrderHouse && !village.HousingLotBlocked) return false;
            if (village.Jobs.Builders == 0) { CampaignStatus = "Attende costruttori"; return false; }
            var next = authorized.Peek();
            if (next == null || next.IsStone) { authorized.Dequeue(); return false; }
            StoneReserve = Mathf.Clamp(StoneReserve, 0, ResourceLedger.StoneCapacity - upgradeStoneCost);
            if (!next.StartUpgrade(upgradeStoneCost, StoneReserve)) { CampaignStatus = "Attende pietra e riserva"; return false; }
            upgrading = next;
            CampaignStatus = "Miglioramento in corso";
            Log("construction_changed", next.GetInstanceID().ToString(), "upgrade_started");
            return true;
        }
        private void Update()
        {
            if (village == null) return;
            if (upgrading != null && upgrading.IsStone)
            {
                authorized.Dequeue();
                upgrading = null;
                CampaignStatus = CampaignActive ? "In attesa" : "Campagna completata";
            }
            if (CampaignPaused && upgrading == null) CampaignStatus = "Campagna sospesa";
            if (Time.timeScale > 0f) TryBeginUpgrade();
            if (Era == 1 && village.Research.PrimitiveToolsUnlocked && village.Research.StoneHousesUnlocked &&
                StoneHouseCount > 0 && village.Population.Current >= eraPopulation)
            {
                Era = 2;
                village.Population.Morale.Activate();
                Message = "Seconda era: Era del villaggio";
                Log("progression_changed", "era_2", "completed");
            }
            if (Mouse.current == null || Camera.main == null) return;
            var cameraController = Camera.main.GetComponent<WorldCameraController>();
            if (cameraController != null && cameraController.IsMapView)
            {
                draggingField = false;
                return;
            }
            if (PlacingField && ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                Mouse.current.rightButton.wasPressedThisFrame))
            { CancelFieldPlacement(); return; }
            var screen = Mouse.current.position.ReadValue();
            var point = new Vector2(screen.x, Screen.height - screen.y);
            var worldPosition = Camera.main.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -Camera.main.transform.position.z));
            var overUi = village.GetComponent<PrototypeUI>().BlocksWorldInput(point) || village.GetComponent<DebugToolsUI>().BlocksWorldInput(point);
            if (PlacingField)
            {
                if (world == null) return;
                if (Mouse.current.leftButton.wasPressedThisFrame && !overUi)
                { dragStart = world.GroundTilemap.WorldToCell(worldPosition); draggingField = true; }
                if (!draggingField) return;
                dragEnd = world.GroundTilemap.WorldToCell(worldPosition);
                FieldWidth = Mathf.Abs(dragEnd.x - dragStart.x) + 1;
                FieldHeight = Mathf.Abs(dragEnd.y - dragStart.y) + 1;
                if (Mouse.current.leftButton.wasReleasedThisFrame)
                {
                    draggingField = false;
                    if (overUi || FieldWidth > 15 || FieldHeight > 15 || FieldWidth * FieldHeight > MaximumFieldTiles)
                    { Message = "Il campo puo occupare al massimo 15 tile"; return; }
                    TryPlaceField(world.GroundTilemap.GetCellCenterWorld(Vector3Int.Min(dragStart, dragEnd)));
                }
                return;
            }
            if (Mouse.current.leftButton.wasPressedThisFrame && !overUi) SelectBuilding(worldPosition);
        }

        public bool Build(VillageBuilding kind)
        {
            if (Era < 2 || kind == VillageBuilding.House ||
                (kind == VillageBuilding.ResearchHall ? ResearchHall != null : Granary != null)) return false;
            if (!village.TryStartBuilding(kind, out var site)) { Message = "Servono costruttori, 4 legni per pianificare e un lotto libero"; return false; }
            RegisterBuilding(site, false);
            Log("player_decision", kind.ToString(), "authorized");
            return true;
        }
        public bool StartAgriculture()
        {
            if (Era < 2 || ResearchHall == null || !ResearchHall.IsComplete || AgricultureUnlocked) return false;
            if (!ResearchPaid)
            {
                if (village.Resources.StoredWood < 4 || village.Resources.StoredStone < 2) { Message = "Ricerca: servono 4 legni e 2 pietre"; return false; }
                village.Resources.TryConsume(4, "agriculture_research");
                village.Resources.TryConsumeStone(2, "agriculture_research");
                ResearchPaid = true;
                Log("progression_changed", "agriculture", "started");
            }
            ResearchPaused = false;
            return true;
        }
        public void PauseResearch() { ResearchPaused = true; Log("progression_changed", "agriculture", "paused"); }
        public void WorkResearch(float seconds)
        {
            if (!ResearchPaid || ResearchPaused || AgricultureUnlocked) return;
            researchWork += Mathf.Max(0, seconds);
            if (researchWork < agricultureWorkSeconds) return;
            AgricultureUnlocked = true;
            Log("progression_changed", "agriculture", "completed");
        }
        public void ToggleArrivals()
        {
            if (Era < 2) return;
            village.Population.SetArrivalsAllowed(!village.Population.ArrivalsAllowed);
            Log("player_decision", "arrivals", village.Population.ArrivalsAllowed ? "allowed" : "suspended");
        }
        public void BeginFieldPlacement()
        {
            if (!AgricultureUnlocked) return;
            PlacingField = true; draggingField = false; selectedBuilding = null;
            Message = "Trascina un rettangolo di terreno libero, massimo 15 tile. Tasto destro o Esc per annullare.";
        }
        public void CancelFieldPlacement()
        {
            PlacingField = false;
            draggingField = false;
            Message = "Piazzamento del campo annullato";
        }
        public bool RemoveField(FieldPlot field)
        {
            if (field == null || !fields.Contains(field)) return false;
            if (!SetFieldWorkers(field, 0)) return false;
            var remainingCrop = field.Stock;
            field.MarkRemoved();
            fields.Remove(field);
            if (world != null) world.ReleaseFarmland(field.Footprint);
            if (selectedBuilding == field) selectedBuilding = null;
            confirmFieldRemoval = false;
            village.Reports.Record("field_removed", field.name, "discarded_crop", remainingCrop, field.CellCount);
            Destroy(field.gameObject);
            Message = "Campo rimosso; contadini disponibili";
            return true;
        }
        public bool TryPlaceField(Vector2 position)
        {
            if (FieldWidth < 1 || FieldHeight < 1 || FieldWidth > 15 || FieldHeight > 15 || FieldWidth * FieldHeight > MaximumFieldTiles) return false;
            var cost = Mathf.CeilToInt(2 * FieldWidth * FieldHeight / 9f);
            if (!AgricultureUnlocked || village.Resources.StoredWood < cost) { Message = "Il campo richiede agricoltura e " + cost + " legni"; return false; }
            if (!village.TryReserveField(position, out var center, out var footprint, FieldWidth, FieldHeight)) { Message = "Serve terreno verde libero e raggiungibile per tutta l'area"; return false; }
            village.Resources.TryConsume(cost, "field_preparation");
            var plot = CreateField("Campo di grano " + nextFieldNumber++, center, FieldWidth, FieldHeight);
            plot.SetFootprint(footprint);
            PlacingField = false;
            selectedBuilding = plot;
            Message = "Clicca il campo per assegnare i contadini";
            village.Reports.Record("field_authorized", plot.name, FieldWidth + "x" + FieldHeight, plot.CellCount, plot.WorkerLimit);
            return true;
        }

        private FieldPlot CreateField(string title, Vector2 center, int width, int height)
        {
            var obj = new GameObject(title);
            obj.transform.SetParent(transform);
            obj.transform.position = center;
            var plot = obj.AddComponent<FieldPlot>();
            plot.Initialize(fieldYield, fieldGrowthSeconds, village.Reports, width, height);
            plot.HasSickles = hasSickles;
            fields.Add(plot);
            return plot;
        }

    }
}
