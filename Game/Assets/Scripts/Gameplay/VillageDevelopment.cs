using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echi.Gameplay
{
    public sealed class VillageDevelopment : MonoBehaviour
    {
        internal const int StandardHarvest = 36;

        [System.Serializable]
        public sealed class Settings
        {
            [Min(4)] public int eraPopulation = 10;
            [Range(1, 25)] public int upgradeStoneCost = 6;
            [Min(1)] public float agricultureWorkSeconds = 30;
            [Min(1)] public int granaryCapacity = 120;
            [Min(1)] public int fieldYield = StandardHarvest;
            [Min(1)] public float fieldGrowthSeconds = 90;
        }
        public int UpgradeCost => upgradeStoneCost;
        public int GranaryBonus => granaryCapacity;
        public float ResearchWorkRequired => agricultureWorkSeconds;
        private bool hasSickles;
        public string FieldDescription => "Resa circa " + (fieldYield / 9f).ToString("0.#") + " grani per tile, crescita base " + fieldGrowthSeconds + " s" +
            (hasSickles ? ". Falci: +1 grano ogni 3 celle o frazione." : "");
        internal void EquipSickles()
        {
            hasSickles = true;
            foreach (var field in fields) field.HasSickles = true;
        }
        [SerializeField, Min(4)] private int eraPopulation = 10;
        [SerializeField, Min(1)] private int upgradeStoneCost = 6;
        [SerializeField, Min(1)] private float agricultureWorkSeconds = 30;
        [SerializeField, Min(1)] private int granaryCapacity = 120;
        [SerializeField, Min(1)] private int fieldYield = StandardHarvest;
        [SerializeField, Min(1)] private float fieldGrowthSeconds = 90;
        public int StoneReserve { get; set; } = 4;
        public bool WantsUpgradeFirst { get; set; } = true;
        public bool CampaignPaused { get; private set; }
        public bool CampaignActive => authorized.Count > 0;
        public int CampaignRemaining => authorized.Count;
        public int Era { get; private set; } = 1;
        public int EraPopulation => eraPopulation;
        public const int CityPopulation = 40;
        public const int CityStoneHouses = 10;
        public bool StewardNominated => village.GetComponent<VillageSteward>() is VillageSteward steward && steward.IsNominated;
        private bool CityReady => village.Population.Current >= CityPopulation && Production.BreadProduced &&
            Production.Smithy.HasMetalTools && StewardNominated && StoneHouseCount >= CityStoneHouses;
        public bool UpgradeInProgress => upgrading != null && !upgrading.IsStone;
        public bool AgricultureUnlocked { get; private set; }
        public bool ResearchPaid { get; private set; }
        public bool ResearchPaused { get; private set; }
        public float ResearchProgress => researchWork / agricultureWorkSeconds;
        public ConstructionSite ResearchHall { get; private set; }
        public ConstructionSite Granary { get; private set; }
        public VillageProduction Production { get; private set; }
        public bool PlacingField { get; private set; }
        public int FieldWidth { get; private set; } = 3;
        public int FieldHeight { get; private set; } = 3;
        public const int MaximumFieldTiles = 15;
        private bool draggingField, showFieldPreview, terrainValid;
        private float refreshTerrainAt;
        private int FieldArea => FieldWidth * FieldHeight;
        private int FieldCost => Mathf.CeilToInt(2 * FieldArea / 9f);
        private Rect FieldPanel
        {
            get
            {
                var s = VillageUILayout.Scale;
                var width = Mathf.Min(448 * s, Screen.width - 20 * s);
                return new Rect(Screen.width - width - 10 * s, VillageUILayout.Top + 10 * s, width, 134 * s);
            }
        }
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
        private bool inspectorDetails;
        private Vector2 inspectorScroll;
        public bool HasSelection => selectedBuilding != null;
        private PrototypeUI UI => village == null ? null : village.GetComponent<PrototypeUI>();
        private float InspectorHeight => selectedBuilding is FieldPlot ?
            249 + (FieldsDelegated ? 58 : 0) + (inspectorDetails || confirmFieldRemoval ? 265 : 0) :
            selectedBuilding is WorkerController ? 380 : selectedBuilding == ResearchHall ||
            selectedBuilding is ConstructionSite tradeSite && VillageProduction.Inspectable(tradeSite.Kind) ? 400 : 280;
        private Rect InspectorRect => VillageUILayout.Inspector(InspectorHeight);
        public bool BlocksWorldInput(Vector2 point) => (PlacingField && FieldPanel.Contains(point)) ||
            selectedBuilding != null && UI != null && UI.ShowInspector && InspectorRect.Contains(point);
        public void ClearSelection() { selectedBuilding = null; confirmFieldRemoval = false; inspectorDetails = false; }
        public void Inspect(Component target)
        {
            selectedBuilding = target;
            confirmFieldRemoval = false;
            inspectorDetails = false;
            inspectorScroll = Vector2.zero;
            UI?.InspectSelection();
        }
        internal bool CoversGuide(Rect guide) => PlacingField || (selectedBuilding != null && UI != null && UI.ShowInspector && InspectorRect.Overlaps(guide));
        public FieldPlot AssignedField(WorkerController worker)
        {
            var j = village.Jobs;
            var index = j.SlotOf(worker) - j.Lumberjacks - j.Builders - j.Gatherers - j.StoneGatherers;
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
            foreach (var resident in village.Residents)
                if (resident != null && Vector2.Distance(position, resident.transform.position) <= .4f)
                { Inspect(resident); return; }
            foreach (var field in fields)
                if (Mathf.Abs(field.transform.position.x - position.x) <= field.Width * .5f && Mathf.Abs(field.transform.position.y - position.y) <= field.Height * .5f)
                { Inspect(field); return; }
            foreach (var site in village.Jobs.Constructions)
                if (VillageProduction.Inspectable(site.Kind) && Vector2.Distance(position, site.transform.position) <= 1.1f)
                { Inspect(site); return; }
            if (ResearchHall != null && Vector2.Distance(position, ResearchHall.transform.position) <= 1.1f) Inspect(ResearchHall);
            else if (Granary != null && Vector2.Distance(position, Granary.transform.position) <= 1.1f) Inspect(Granary);
            else
            {
                foreach (var house in village.Houses)
                    if (house != null && Vector2.Distance(position, house.transform.position + (Vector3)house.VisualOffset) <= 1.1f)
                    { Inspect(house); return; }
                ClearSelection();
            }
        }
        private Vector3 UpdateFieldPreview(Vector3Int start, Vector3Int cell)
        {
            var changed = start != dragStart || cell != dragEnd;
            dragStart = start;
            dragEnd = cell;
            FieldWidth = Mathf.Abs(dragEnd.x - dragStart.x) + 1;
            FieldHeight = Mathf.Abs(dragEnd.y - dragStart.y) + 1;
            var position = world.GroundTilemap.GetCellCenterWorld(Vector3Int.Min(dragStart, dragEnd));
            if (showFieldPreview && (changed || Time.unscaledTime >= refreshTerrainAt))
            {
                refreshTerrainAt = Time.unscaledTime + .25f;
                terrainValid = FieldArea <= MaximumFieldTiles &&
                    village.TryGetFieldFootprint(position, out _, out _, FieldWidth, FieldHeight);
            }
            return position;
        }

        private void DrawFieldPlacement()
        {
            var s = VillageUILayout.Scale;
            var panel = FieldPanel;
            var fits = FieldArea <= MaximumFieldTiles;
            var valid = fits && terrainValid && village.Resources.StoredWood >= FieldCost;
            var accent = valid ? VillageUITheme.Success : VillageUITheme.Warning;
            if (showFieldPreview && Event.current.type == EventType.Repaint)
            {
                var map = world.GroundTilemap;
                var camera = Camera.main;
                var a = camera.WorldToScreenPoint(map.CellToWorld(Vector3Int.Min(dragStart, dragEnd)));
                var b = camera.WorldToScreenPoint(map.CellToWorld(Vector3Int.Max(dragStart, dragEnd) + new Vector3Int(1, 1, 0)));
                var rect = Rect.MinMaxRect(a.x, Screen.height - b.y, b.x, Screen.height - a.y);
                var tint = accent;
                tint.a = .32f;
                VillageUITheme.Fill(rect, tint);
                var edge = VillageUITheme.Px(3);
                VillageUITheme.Fill(new Rect(rect.x, rect.y, rect.width, edge), accent);
                VillageUITheme.Fill(new Rect(rect.x, rect.yMax - edge, rect.width, edge), accent);
                VillageUITheme.Fill(new Rect(rect.x, rect.y, edge, rect.height), accent);
                VillageUITheme.Fill(new Rect(rect.xMax - edge, rect.y, edge, rect.height), accent);
                if (fits)
                {
                    for (int x = 1; x < FieldWidth; x++)
                        VillageUITheme.Fill(new Rect(rect.x + rect.width * x / FieldWidth, rect.y, 1, rect.height), VillageUITheme.Plum);
                    for (int y = 1; y < FieldHeight; y++)
                        VillageUITheme.Fill(new Rect(rect.x, rect.y + rect.height * y / FieldHeight, rect.width, 1), VillageUITheme.Plum);
                }
            }

            VillageUITheme.DrawPanel(panel);
            var left = panel.x + 16 * s;
            var width = panel.width - 32 * s;
            Rect Row(float y, float height) => new Rect(left, panel.y + y * s, width, height * s);
            VillageUITheme.Icon(new Rect(left, panel.y + 16 * s, 32 * s, 20 * s), 2);
            GUI.Label(new Rect(left + 40 * s, panel.y + 10 * s, width - 144 * s, 30 * s), "Campo di grano", VillageUITheme.Inline);
            if (GUI.Button(new Rect(panel.xMax - 114 * s, panel.y + 7 * s, 100 * s, 38 * s), "Annulla", VillageUITheme.ScreenQuietButton))
            { CancelFieldPlacement(); GUIUtility.ExitGUI(); }
            VillageUITheme.Rule(Row(48, 1));
            if (!showFieldPreview)
            {
                GUI.Label(Row(56, 30), "Trascina sul terreno libero · Max 15 tile", VillageUITheme.Body);
                GUI.Label(Row(93, 26), "Esc o tasto destro per annullare", VillageUITheme.Muted);
                return;
            }
            var dimensions = $"{FieldWidth} × {FieldHeight}   ·   {FieldArea}/{MaximumFieldTiles} tile";
            GUI.Label(Row(53, 26), fits ? $"{dimensions}   ·   Legno {FieldCost}" : dimensions, VillageUITheme.Body);
            var harvest = FieldPlot.BaseYield(FieldArea, fieldYield) + FieldPlot.SickleBonus(FieldArea, hasSickles);
            GUI.Label(Row(80, 22), fits ? $"Posti contadini {FieldPlot.WorkerSlots(FieldArea)}   ·   Resa {harvest} grani" :
                "Riduci il rettangolo per continuare", VillageUITheme.Muted);
            var hint = !fits ? "Massimo 15 tile" : !terrainValid ? "Terreno occupato o non raggiungibile" :
                !valid ? "Legno insufficiente" : draggingField ? "Rilascia per creare il campo" : "Trascina per scegliere le dimensioni";
            VillageUITheme.Fill(new Rect(left, panel.y + 108 * s, 9 * s, 9 * s), accent);
            GUI.Label(new Rect(left + 16 * s, panel.y + 101 * s, width - 16 * s, 26 * s), hint, VillageUITheme.Body);
        }

        private void OnGUI()
        {
            var previousDepth = GUI.depth;
            GUI.depth = -10;
            try
            {
                if (Camera.main == null || village.GetComponent<DebugToolsUI>().IsOpen) return;
                if (PlacingField)
                {
                    if (Camera.main.GetComponent<WorldCameraController>()?.IsMapView != true) DrawFieldPlacement();
                    return;
                }
                if (selectedBuilding == null || UI == null || !UI.ShowInspector) return;
                VillageUITheme.Ensure();
                var panel = InspectorRect;
                var s = VillageUILayout.Scale;
                VillageUITheme.DrawPanel(panel);
                var title = selectedBuilding is FieldPlot ? "Campo di grano" : selectedBuilding is WorkerController resident ?
                    resident.Routine.Name : selectedBuilding == ResearchHall ? "Casa del sapere" :
                    selectedBuilding is ConstructionSite building ? VillageProduction.Title(building.Kind) : "Abitazione";
                GUI.Label(new Rect(panel.x + 24 * s, panel.y + 12 * s, panel.width - 54 * s, 33 * s), title,
                    new GUIStyle(VillageUITheme.Title) { fontSize = VillageUITheme.Px(25) });
                if (GUI.Button(new Rect(panel.xMax - 30 * s, panel.y + 10 * s, 22 * s, 28 * s), "×", VillageUITheme.Inline))
                { ClearSelection(); GUIUtility.ExitGUI(); }
                VillageUITheme.Rule(new Rect(panel.x + 24 * s, panel.y + 51 * s, panel.width - 48 * s, s));
                GUILayout.BeginArea(new Rect(panel.x + 24 * s, panel.y + 61 * s, panel.width - 48 * s, panel.height - 74 * s));
                inspectorScroll = GUILayout.BeginScrollView(inspectorScroll);
                DrawInspector();
                GUILayout.EndScrollView();
                GUILayout.EndArea();
            }
            finally { GUI.depth = previousDepth; }
        }
        private bool FieldsDelegated => village.GetComponent<VillageSteward>() is VillageSteward steward && steward.ManagesFields;

        private void DrawInspector()
        {
            var s = VillageUILayout.Scale;
            if (selectedBuilding is WorkerController resident)
            {
                resident.Routine.Draw();
                return;
            }
            var field = selectedBuilding as FieldPlot;
            if (field != null)
            {
                GUILayout.Label(field.Stage == CropStage.Growing ? $"Crescita · {Mathf.CeilToInt(field.RemainingGrowth)} s" : field.Status, VillageUITheme.Body);
                var meter = GUILayoutUtility.GetRect(1, 21 * s, GUILayout.ExpandWidth(true));
                VillageUITheme.Meter(meter, field.Stage == CropStage.Growing ? field.GrowthProgress : field.Stage == CropStage.Preparation ? 0 : 1);
                GUILayout.Space(15 * s);
                GUILayout.BeginHorizontal();
                GUILayout.Label("Contadini", VillageUITheme.Body, GUILayout.ExpandWidth(true));
                GUI.enabled = field.WorkersAssigned > 0;
                if (GUILayout.Button("−", VillageUITheme.Button, GUILayout.Width(34 * s))) { SetFieldWorkers(field, field.WorkersAssigned - 1); GUIUtility.ExitGUI(); }
                GUI.enabled = true;
                GUILayout.Label(field.WorkersAssigned.ToString(), VillageUITheme.Number, GUILayout.Width(24 * s));
                GUI.enabled = field.WorkersAssigned < field.WorkerLimit && village.Jobs.Unassigned > 0;
                if (GUILayout.Button("+", VillageUITheme.Button, GUILayout.Width(34 * s))) { SetFieldWorkers(field, field.WorkersAssigned + 1); GUIUtility.ExitGUI(); }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                if (FieldsDelegated) GUILayout.Label("Modificare gli incarichi sospende il mandato.", VillageUITheme.Muted);
                GUILayout.Space(10 * s);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Mostra", VillageUITheme.Button)) FocusSelection();
                if (GUILayout.Button(new GUIContent("⋯", "Dettagli del campo e rimozione"), VillageUITheme.QuietButton, GUILayout.Width(30 * s)))
                { inspectorDetails = !inspectorDetails; GUIUtility.ExitGUI(); }
                GUILayout.EndHorizontal();
                if (!inspectorDetails && !confirmFieldRemoval) return;
                GUILayout.Label(field.name + " · " + field.Description, VillageUITheme.Muted);
                GUILayout.Label("Raccolto in attesa: " + field.Stock, VillageUITheme.Body);
                if (field.Stage == CropStage.Growing)
                    GUILayout.Label($"Velocità di crescita · {(village.Life.SeasonalGrowth ? village.Life.Forecast.GrowthPercent : 100)}%. Il grano cresce anche senza contadini.", VillageUITheme.Muted);
                else if (field.WorkersAssigned == 0)
                    GUILayout.Label(FieldsDelegated ? "In attesa dell'amministratore" : "Assegna almeno un contadino", VillageUITheme.Body);
                if (village.Resources.FreeFoodSpace == 0) GUILayout.Label("Deposito pieno: il raccolto resta qui", VillageUITheme.Body);
                else if (village.Resources.FoodSpaceFor("agriculture") == 0)
                    GUILayout.Label("Limite del grano raggiunto. Puoi modificarlo in Scorte.", VillageUITheme.Body);
                if (!confirmFieldRemoval)
                {
                    if (GUILayout.Button("Rimuovi campo", VillageUITheme.QuietButton)) { confirmFieldRemoval = true; GUIUtility.ExitGUI(); }
                }
                else
                {
                    GUILayout.Label("Il raccolto nel campo andrà perso. Nessun rimborso del legno.", VillageUITheme.Body);
                    if (GUILayout.Button("Conferma rimozione", VillageUITheme.Button)) { RemoveField(field); GUIUtility.ExitGUI(); }
                    if (GUILayout.Button("Annulla rimozione", VillageUITheme.QuietButton)) { confirmFieldRemoval = false; GUIUtility.ExitGUI(); }
                }
            }
            else if (selectedBuilding == ResearchHall)
            {
                GUILayout.Label(ResearchHall.IsComplete ? "Ricercatori " + village.Jobs.Researchers + "/2" : "Costruzione in corso", VillageUITheme.Body);
                GUILayout.BeginHorizontal();
                GUI.enabled = village.Jobs.Researchers > 0;
                if (GUILayout.Button("−", VillageUITheme.Button)) { SetResearchWorkers(village.Jobs.Researchers - 1); GUIUtility.ExitGUI(); }
                GUI.enabled = ResearchHall.IsComplete && village.Jobs.Researchers < 2 && village.Jobs.Unassigned > 0;
                if (GUILayout.Button("+", VillageUITheme.Button)) { SetResearchWorkers(village.Jobs.Researchers + 1); GUIUtility.ExitGUI(); }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                GUILayout.Label("Agricoltura " + Mathf.Min(100, ResearchProgress * 100).ToString("0") + "%", VillageUITheme.Body);
                if (!AgricultureUnlocked && GUILayout.Button(ResearchPaid ? "Riprendi ricerca" : "Avvia ricerca", VillageUITheme.Button)) { StartAgriculture(); GUIUtility.ExitGUI(); }
                if (!ResearchPaid) GUILayout.Label("Costo: 4 legni e 2 pietre", VillageUITheme.Muted);
                if (ResearchPaid && !AgricultureUnlocked && GUILayout.Button("Sospendi ricerca", VillageUITheme.QuietButton)) { PauseResearch(); GUIUtility.ExitGUI(); }
                if (village.Jobs.Researchers == 0) GUILayout.Label("La ricerca attende ricercatori", VillageUITheme.Muted);
                if (GUILayout.Button("Mostra", VillageUITheme.Button)) FocusSelection();
            }
            else if (selectedBuilding is ConstructionSite site)
            {
                if (VillageProduction.Inspectable(site.Kind))
                {
                    Production.DrawSite(site);
                    if (GUILayout.Button("Mostra", VillageUITheme.QuietButton)) FocusSelection();
                    return;
                }
                if (site.HasBaseHouse)
                {
                    var number = village.Life.HouseNumber(site);
                    GUILayout.Label($"Casa {number} · " + (site.IsStone ? "Pietra · 2 posti" : "Legno · 1 posto"), VillageUITheme.Body);
                    var free = site.Beds;
                    foreach (var inhabitant in village.Residents)
                        if (inhabitant.Routine.HouseNumber == number)
                        {
                            GUILayout.Label(inhabitant.Routine.Name, VillageUITheme.Muted);
                            if (Era >= 3) GUILayout.Label(village.Hygiene.Describe(inhabitant.Routine.EconomyId), VillageUITheme.Muted);
                            if (village.Economy.WagesActive)
                                GUILayout.Label(village.Economy.Shopping.Comfort(inhabitant.Routine.EconomyId), VillageUITheme.Muted);
                            free--;
                        }
                    if (free > 0) GUILayout.Label("Posti liberi · " + free, VillageUITheme.Muted);
                }
                else GUILayout.Label(site.IsComplete ? "Posti totali " + village.Resources.CurrentFoodCapacity + " · Durata delle scorte raddoppiata" :
                    "Costruzione in corso", VillageUITheme.Body);
                if (!site.IsComplete) VillageUITheme.Meter(GUILayoutUtility.GetRect(1, 16 * s), site.Progress);
                if (GUILayout.Button("Mostra", VillageUITheme.Button)) FocusSelection();
            }
        }

        private void FocusSelection()
        {
            if (selectedBuilding != null && Camera.main != null && Camera.main.TryGetComponent<WorldCameraController>(out var camera))
                camera.FocusVillage(selectedBuilding.transform.position);
        }

        public void Initialize(PrototypeBootstrap owner, InfiniteBiomeWorld map, Settings settings = null)
        {
            village = owner; world = map;
            Production = new VillageProduction(owner);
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
            Production.Capture(data);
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
            Production.Register(site);
            if (isUpgrade) upgrading = site;
            if (site.Kind == VillageBuilding.ResearchHall) ResearchHall = site;
            if (site.Kind != VillageBuilding.Granary) return;
            Granary = site;
            site.Completed += () =>
            {
                village.Resources.AddFoodCapacity(granaryCapacity);
                village.Resources.GranaryActive = true;
            };
        }

        internal void Restore(VillageSnapshot data)
        {
            Era = data.era;
            Production.Restore(data);
            village.Resources.GranaryActive = Granary != null && Granary.IsComplete;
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
        private void AdvanceEra()
        {
            if (Era == 1 && village.Research.PrimitiveToolsUnlocked && village.Research.StoneHousesUnlocked &&
                StoneHouseCount > 0 && village.Population.Current >= eraPopulation)
            {
                Era = 2;
                village.Population.Morale.Activate();
                Message = "Seconda era: Era del villaggio";
                Log("progression_changed", "era_2", "completed");
            }
            else if (Era == 2 && CityReady)
            {
                Era = 3;
                Message = "Terza era · Era della città";
                Log("progression_changed", "era_3", "completed");
                village.GetComponent<VillageMessenger>().Report(Message,
                    "Il villaggio è diventato una città. I costruttori liberi possono lastricare le strade.",
                    village.VillageCenter, false);
            }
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
            AdvanceEra();
            if (Mouse.current == null || Camera.main == null) return;
            var cameraController = Camera.main.GetComponent<WorldCameraController>();
            if (cameraController != null && cameraController.IsMapView)
            {
                draggingField = false;
                return;
            }
            if (PlacingField && Mouse.current.rightButton.wasPressedThisFrame)
            { CancelFieldPlacement(); return; }
            var screen = Mouse.current.position.ReadValue();
            var point = new Vector2(screen.x, Screen.height - screen.y);
            var worldPosition = Camera.main.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -Camera.main.transform.position.z));
            var overUi = UI.BlocksWorldInput(point) || village.GetComponent<DebugToolsUI>().BlocksWorldInput(point);
            if (UI.HandleCompanyInput(point, worldPosition, overUi)) return;
            if (world != null && !village.Exploration.Known(world.GroundTilemap.WorldToCell(worldPosition)))
            {
                draggingField = showFieldPreview = false;
                return;
            }
            if (PlacingField)
            {
                showFieldPreview = world != null && !overUi;
                if (!showFieldPreview) refreshTerrainAt = 0;
                if (world == null) return;
                var mouse = Mouse.current.leftButton;
                if (!mouse.isPressed && !mouse.wasReleasedThisFrame) draggingField = false;
                if (mouse.wasPressedThisFrame && !overUi) draggingField = true;
                var cell = world.GroundTilemap.WorldToCell(worldPosition);
                var start = draggingField && !mouse.wasPressedThisFrame ? dragStart : cell;
                var position = UpdateFieldPreview(start, cell);
                if (draggingField && mouse.wasReleasedThisFrame)
                {
                    draggingField = false;
                    if (!overUi && FieldArea <= MaximumFieldTiles) TryPlaceField(position);
                }
                return;
            }
            if (Mouse.current.leftButton.wasPressedThisFrame && !overUi) SelectBuilding(worldPosition);
        }

        public bool Build(VillageBuilding kind) => BuildNear(kind, null, null);

        internal bool BuildNear(VillageBuilding kind, Vector3? district, Vector3? expected)
        {
            if (Era < 2 || kind == VillageBuilding.House) return false;
            var job = VillageProduction.Job(kind);
            if (VillageProduction.SupportBuilding(kind))
            {
                if (Production.Building(kind) != null) return false;
            }
            else if (job != Trade.None)
            {
                if (!Production.Available(job) || Production.Site(job) != null) return false;
            }
            else if (kind == VillageBuilding.ResearchHall ? ResearchHall != null : Granary != null) return false;
            if (!village.TryStartBuilding(kind, out var site, district, expected)) { Message = "Servono costruttori, 4 legni per pianificare e un lotto libero"; return false; }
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
            PlacingField = true; draggingField = showFieldPreview = false; selectedBuilding = null;
            refreshTerrainAt = 0;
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
            var cost = FieldCost;
            if (!AgricultureUnlocked || village.Resources.StoredWood < cost) { Message = "Il campo richiede agricoltura e " + cost + " legni"; return false; }
            if (!village.TryReserveField(position, out var center, out var footprint, FieldWidth, FieldHeight)) { Message = "Serve terreno verde libero e raggiungibile per tutta l'area"; return false; }
            village.Resources.TryConsume(cost, "field_preparation");
            var plot = CreateField("Campo di grano " + nextFieldNumber++, center, FieldWidth, FieldHeight);
            plot.SetFootprint(footprint);
            PlacingField = false;
            Inspect(plot);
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
            plot.Calendar = village.Life;
            plot.HasSickles = hasSickles;
            fields.Add(plot);
            return plot;
        }

    }
}
