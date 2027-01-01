using UnityEngine;
using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

namespace Echi.Gameplay
{
    public sealed partial class PrototypeBootstrap : MonoBehaviour
    {
        public const int InitialResidents = 3;
        private static readonly Color GroundColor = Hex("63905A");
        private static readonly Color Green = Hex("3C654C");
        private static readonly Color Wood = Hex("704B39");
        private static readonly Color Clay = Hex("D38358");
        private static readonly Color Gold = Hex("F2C65D");
        private static Sprite square;
        private static readonly Vector2[] ForestOffsets =
        {
            new Vector2(-4.45f, 2.55f), new Vector2(-3.55f, 2.85f), new Vector2(-2.65f, 2.45f),
            new Vector2(-4.8f, 1.55f), new Vector2(-3.85f, 1.75f), new Vector2(-2.9f, 1.45f),
            new Vector2(-4.55f, -1.45f), new Vector2(-3.6f, -1.95f), new Vector2(-2.65f, -1.5f),
            new Vector2(-4.85f, -2.55f), new Vector2(-3.75f, -2.85f), new Vector2(-2.75f, -2.45f)
        };
        private PrototypeUI ui;
        private ResourceLedger ledger;
        public VillageHealth Health { get; private set; }
        public VillageHygiene Hygiene { get; private set; }
        public VillageDispensary Dispensary { get; private set; }
        public VillageCommerce Commerce { get; private set; }
        public VillageEconomy Economy { get; private set; }
        public VillageTrade TradeOffer { get; } = new VillageTrade();
        private VillagePopulation population;
        private VillageJobCoordinator coordinator;
        private Storage storage;
        private WorkerController[] workers;
        private ConstructionSite construction;
        private readonly List<ConstructionSite> houses = new List<ConstructionSite>();
        internal InfiniteBiomeWorld Terrain => biomeWorld;
        internal bool FreeDistrictCell(Vector3Int cell) =>
            !reservedPathCells.Contains(cell) && !reservedHouseCells.Contains(cell);
        internal bool ReserveDiscovery(Vector3Int cell) =>
            !reservedPathCells.Contains(cell) && reservedHouseCells.Add(cell);

        private readonly HashSet<Vector3Int> reservedHouseCells = new HashSet<Vector3Int>();
        private readonly HashSet<Vector3Int> reservedPathCells = new HashSet<Vector3Int>();
        private Vector2 villageCenter;
        private bool preserveExistingTerrain;
        private InfiniteBiomeWorld biomeWorld;
        [SerializeField] private Sprite campfireSprite;
        [SerializeField] private Sprite houseSprite;
        private Sprite stoneHouseSprite;
        private Sprite researchHallSprite;
        private Sprite granarySprite;
        [SerializeField] private TileBase pathTile;
        [Header("Primitive tools research (prototype balance)")]
        [SerializeField, Min(1)] private int primitiveToolsWoodRequired = 8;
        [SerializeField, Min(1)] private int primitiveToolsPebblesRequired = 6;
        [Header("Masonry research (prototype balance)")]
        [SerializeField, Min(1)] private int masonryExtractedStoneRequired = 12;
        public VillageResearch Research { get; private set; }
        private Tilemap villagePathMap;
        private SpriteRenderer campfirePreview;
        private bool villageStarted;
        private VillageTutorial tutorial;
        public BalanceRecorder Reports { get; private set; }
        public VillageDevelopment Development { get; private set; }
        public VillageExploration Exploration { get; private set; }
        [SerializeField] private VillageDevelopment.Settings developmentSettings = new VillageDevelopment.Settings();
        public IReadOnlyList<ConstructionSite> Houses => houses;
        public Skirmish Battle { get; private set; }
        public VillageLife Life { get; private set; }
        public IReadOnlyList<WorkerController> Residents => workers;
        private float nextHousingDecision;
        public string HousingStatus { get; private set; } = "In attesa del villaggio";
        private bool canPlaceCampfire;
        private Vector3 campfireLocation;

        private static Color Hex(string value) { Color c; ColorUtility.TryParseHtmlString("#" + value, out c); return c; }

        private void Awake()
        {
            if (Camera.main == null)
            {
                var cameraObject = new GameObject("Gameplay Camera");
                cameraObject.tag = "MainCamera";
                var camera = cameraObject.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 6f;
                camera.transform.position = new Vector3(0, 0, -10);
                camera.backgroundColor = Hex("A08A72");
            }
            biomeWorld = FindFirstObjectByType<InfiniteBiomeWorld>();
            if (biomeWorld != null)
            {
                biomeWorld.ChooseSeed();
                tutorial = gameObject.AddComponent<VillageTutorial>();
                tutorial.Initialize(this);
                biomeWorld.ConfigureVillageStart(primitiveToolsPebblesRequired);
                Exploration = gameObject.AddComponent<VillageExploration>();
                Exploration.Initialize(this, biomeWorld);
            }
            villageCenter = Camera.main == null ? Vector2.zero : Camera.main.transform.position;
            if (biomeWorld != null && VillageSave.Pending != null)
            {
                villageCenter = VillageSave.Pending.center;
                Camera.main.transform.position = new Vector3(villageCenter.x, villageCenter.y, Camera.main.transform.position.z);
            }
            else if (biomeWorld != null && biomeWorld.TryFindVillageStart(villageCenter, out var startingClearing))
            {
                villageCenter = startingClearing;
                var cameraPosition = Camera.main.transform.position;
                Camera.main.transform.position = new Vector3(villageCenter.x, villageCenter.y, cameraPosition.z);
            }
            preserveExistingTerrain = biomeWorld != null;
            square = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
            if (houseSprite == null) houseSprite = UnityEngine.Resources.Load<Sprite>("Buildings/wood_straw_house");
            stoneHouseSprite = UnityEngine.Resources.Load<Sprite>("Buildings/stone_house_early");
            researchHallSprite = UnityEngine.Resources.Load<Sprite>("Buildings/research_hall_early");
            granarySprite = UnityEngine.Resources.Load<Sprite>("Buildings/granary");
            Reports = gameObject.AddComponent<BalanceRecorder>();
            Reports.Initialize(this, biomeWorld, tutorial);
            gameObject.AddComponent<DebugToolsUI>().Initialize(this, biomeWorld);
            if (biomeWorld != null)
            {
                if (biomeWorld.SupportsVillageSave) gameObject.AddComponent<VillageSave>().Initialize(this);

                var preview = new GameObject("Campfire Placement Preview");
                campfirePreview = preview.AddComponent<SpriteRenderer>();
                campfirePreview.sprite = campfireSprite;
                campfirePreview.sortingOrder = 40;
                campfirePreview.enabled = false;
                return;
            }
            StartVillage(villageCenter);
        }

        private void StartVillage(Vector2 center, int initialCount = InitialResidents)
        {
            villageCenter = center;
            villageStarted = true;
            if (biomeWorld != null)
                reservedPathCells.UnionWith(AutomaticVillageLayout.GetCampfireRing(
                    biomeWorld.GroundTilemap.WorldToCell(villageCenter)));
            if (!preserveExistingTerrain)
            {
                Make("Terrain", villageCenter, new Vector2(18, 11), GroundColor, -5);
                Make("Clearing", At(new Vector2(-.2f, -.1f)), new Vector2(12, 7), Hex("A7B96A"), -4);
            }

            ledger = gameObject.AddComponent<ResourceLedger>();
            Research = gameObject.AddComponent<VillageResearch>();
            Research.Initialize(ledger, primitiveToolsWoodRequired, primitiveToolsPebblesRequired,
                masonryExtractedStoneRequired);
            if (biomeWorld != null) biomeWorld.SetResearch(Research);
            population = gameObject.AddComponent<VillagePopulation>();
            population.Initialize(initialCount, 0);
            population.SetFoodSupply(ledger);
            population.ResidentArrived += OnResidentArrived;
            var storageObject = new GameObject("Storage");
            storageObject.transform.position = At(new Vector2(3.1f, -1.6f));
            var storageRenderer = storageObject.AddComponent<SpriteRenderer>();
            storageRenderer.sortingOrder = 30;
            storage = storageObject.AddComponent<Storage>();
            storage.Initialize(ledger);

            // The biome world owns its trees and their chunk lifetime. The isolated
            // prototype scene keeps its small stand of trees as a fallback.
            var trees = biomeWorld == null ? CreateForest() : System.Array.Empty<TreeResource>();

            coordinator = gameObject.AddComponent<VillageJobCoordinator>();
            coordinator.Initialize(trees, storage, null);
            if (biomeWorld != null)
            {
                biomeWorld.TreeSpawned += OnWorldTreeSpawned;
                biomeWorld.TreeRemoved += OnWorldTreeRemoved;
                foreach (var tree in biomeWorld.HarvestableTrees) coordinator.RegisterTree(tree);
            }

            Economy = new VillageEconomy(this);
            Commerce = new VillageCommerce(this, biomeWorld == null ? 0 : biomeWorld.Seed);
            Battle = new Skirmish(this);
            coordinator.Forts = Forts = new Fortifications(this);
            Life = new VillageLife(this, biomeWorld == null ? 0 : biomeWorld.Seed);
            Health = new VillageHealth(this);
            Hygiene = new VillageHygiene(this);
            Dispensary = new VillageDispensary(this);
            workers = new WorkerController[initialCount];
            for (var i = 0; i < workers.Length; i++) workers[i] = CreateVillager(i);

            ui = gameObject.AddComponent<PrototypeUI>();
            ui.Initialize(workers, ledger, null, trees, coordinator);
            ui.SetPopulation(population);
            ui.SetVillage(this);
            Reports.OnFounded();
            Development = gameObject.AddComponent<VillageDevelopment>();
            Development.Initialize(this, biomeWorld, developmentSettings);
            villagePathMap = FindVillagePathMap();
            if (villagePathMap != null)
                coordinator.Roads = new VillageRoads(villagePathMap, villageCenter, Development);
            gameObject.AddComponent<VillageSteward>().Initialize(this, coordinator);
            gameObject.AddComponent<VillageMessenger>().Initialize(this);
            gameObject.AddComponent<VillagePetitions>().Initialize(this);
            gameObject.AddComponent<VillageCelebrations>().Initialize(this);
        }

        internal BattlePositions Front { get; } = new();
#if ECHI_BENCHMARK
        internal double CombatMilliseconds { get; private set; }
#endif
        private void LateUpdate()
        {
            if (Time.timeScale == 0 || Time.deltaTime <= 0) return;
#if ECHI_BENCHMARK
            long combatStart = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            Forts?.Animate(Time.deltaTime);
            Battle?.Advance(Time.deltaTime);
            // Resolve blows after all workers have moved. Drop stale entries on the first peaceful frame.
            Front.Refresh(Commerce != null && (Commerce.Raid != null || Commerce.SiegeActive) ? Jobs.Companies : null);
            Commerce?.Raid?.Advance(Time.deltaTime);
            Commerce?.AdvanceSieges(Time.deltaTime);
            if (villageStarted) Jobs.AdvanceCompanies(this);
#if ECHI_BENCHMARK
            CombatMilliseconds = (System.Diagnostics.Stopwatch.GetTimestamp() - combatStart) *
                1000d / System.Diagnostics.Stopwatch.Frequency;
#endif
        }

        private void Update()
        {
            if (villageStarted)
            {
                Life.Advance(Time.deltaTime);
                if (Development.Era >= 2) Commerce.DisplayDistricts(Camera.main);
                if (Time.timeScale > 0f && Time.time >= nextHousingDecision)
                {
                    nextHousingDecision = Time.time + 1f;
                    UpdateHousingPlan();
                }
                return;
            }
            if (campfirePreview == null || Camera.main == null || Mouse.current == null) return;
            var cameraController = Camera.main.GetComponent<WorldCameraController>();
            if (cameraController != null && cameraController.IsMapView)
            {
                campfirePreview.enabled = false;
                return;
            }
            var screen = Mouse.current.position.ReadValue();
            var world = Camera.main.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -Camera.main.transform.position.z));
            var guiPoint = new Vector2(screen.x, Screen.height - screen.y);
            bool visible = Exploration != null && Exploration.CanFound(world) &&
                !Exploration.ArrivalHint.Contains(guiPoint) && !tutorial.BlocksWorldInput(guiPoint);
            canPlaceCampfire = visible && biomeWorld.TryGetCampfireLocation(world, out campfireLocation) &&
                Exploration.CanFound(campfireLocation);
            campfirePreview.enabled = visible && campfireSprite != null && screen.y < Screen.height - 92f;
            campfirePreview.transform.position = canPlaceCampfire ? campfireLocation : world;
            campfirePreview.color = canPlaceCampfire
                ? new Color(.55f, 1f, .55f, .72f) : new Color(1f, .35f, .35f, .62f);
        }

        private void OnGUI()
        {
            if (villageStarted || biomeWorld == null) return;
            if (tutorial == null || !tutorial.IsGuidanceVisible)
                GUI.Box(new Rect(12f, 12f, Mathf.Min(620f, Screen.width - 24f), 75f),
                    Exploration.Arrived ? "Scegli il punto del falò vicino ai coloni. Clicca quando il falò è verde." :
                        "Scegli una zona sulla carta e conferma l'arrivo dei coloni.");
            if (GetComponent<VillageSave>() is VillageSave saves && saves.BlocksPlacement(Event.current.mousePosition)) return;

            var click = Event.current;
            if (Camera.main != null && Camera.main.GetComponent<WorldCameraController>() is WorldCameraController cameraController &&
                cameraController.IsMapView) return;
            if (Exploration.ArrivalHint.Contains(click.mousePosition) ||
                (tutorial != null && tutorial.BlocksWorldInput(click.mousePosition)) ||
                new Rect(12f, Screen.height - 38f, 105f, 28f).Contains(click.mousePosition) ||
                (GetComponent<DebugToolsUI>() is DebugToolsUI tools && tools.IsOpen)) return;
            if (click.type != EventType.MouseDown || click.button != 0 || click.mousePosition.y <= 92f ||
                campfireSprite == null || Camera.main == null) return;
            var screenPoint = new Vector3(click.mousePosition.x, Screen.height - click.mousePosition.y,
                -Camera.main.transform.position.z);
            if (!TryFoundVillage(Camera.main.ScreenToWorldPoint(screenPoint))) return;
            click.Use();
        }

        public bool TryFoundVillage(Vector2 position)
        {
            if (villageStarted || biomeWorld == null || campfireSprite == null ||
                Exploration == null || !Exploration.CanFound(position) ||
                !biomeWorld.TryGetCampfireLocation(position, out var location) ||
                !Exploration.CanFound(location) ||
                !biomeWorld.PrepareVillageStart(location)) return false;
            FoundAt(location);
            VillageReactions.Nearby(this, VillageCenter, Gesture.Cheer, InitialResidents, 3f);
            return true;
        }

        private void FoundAt(Vector3 location, int initialCount = InitialResidents, Vector2Int[] explored = null)
        {
            Exploration.Found(location, explored);
            var fire = new GameObject("Falo iniziale");
            fire.transform.position = location;
            var renderer = fire.AddComponent<SpriteRenderer>();
            renderer.sprite = campfireSprite;
            renderer.sortingOrder = 30;
            Campfire = renderer;
            fire.AddComponent<CampfireVisual>().Initialize(campfireSprite);
            if (campfirePreview != null) Destroy(campfirePreview.gameObject);
            campfirePreview = null;
            StartVillage(location, initialCount);
        }

        internal VillageSnapshot CaptureVillage()
        {
            var data = new VillageSnapshot
            {
                center = villageCenter, seed = biomeWorld.Seed, terrainVersion = biomeWorld.TerrainVersion,
                elapsedDaysSeconds = Life.Elapsed,
                explored = Exploration.Capture(),
                roads = coordinator.Roads?.Capture(),
                familyProgress = Life.FamilyProgress,
                deaths = Life.Deaths, memorial = Life.Memorial.ToArray(),
                forts = Forts.Capture(),
                residents = workers.Select(w => w.Capture()).ToArray(),
                sites = coordinator.Constructions.Select(s => s.Capture(biomeWorld.GroundTilemap)).ToArray(),
                lumberjacks = coordinator.Lumberjacks, builders = coordinator.Builders,
                gatherers = coordinator.Gatherers, miners = coordinator.StoneGatherers,
                farmers = coordinator.Farmers, researchers = coordinator.Researchers,
                autoPause = GetComponent<VillageMessenger>().AutoPauseUrgent,
                mandate = new VillageSnapshot.Steward()
            };
            ledger.Capture(data);
            Economy.Capture(data);
            if (Development.Era >= 3)
            {
                data.health = Health.ExportJson();
                data.hygiene = Hygiene.ExportJson();
                data.dispensary = Dispensary.ExportJson();
            }
            TradeOffer.Capture(data);
            Exploration.Expedition.Capture(data);
            population.Capture(data);
            Research.Capture(data);
            tutorial.Capture(data);
            Development.Capture(data);
            Commerce.Capture(data);
            GetComponent<VillageSteward>().Capture(data.mandate);
            GetComponent<VillagePetitions>().Capture(data);
            biomeWorld.CaptureResources(data);
            return data;
        }

        internal void RestoreVillage(VillageSnapshot data)
        {
            FoundAt(data.center, data.residents.Length, data.explored);
            ledger.Restore(data);
            TradeOffer.Restore(data);
            population.Restore(data);
            Research.Restore(data);
            tutorial.Restore(data);
            villagePathMap = FindVillagePathMap();
            var trees = biomeWorld.HarvestableTrees.ToDictionary(t => biomeWorld.GroundTilemap.WorldToCell(t.transform.position));
            foreach (var s in data.sites)
            {
                var plan = new AutomaticVillageLayout.Plan
                {
                    HouseWorldPosition = s.position, VisualOffset = s.offset,
                    FootprintCells = s.footprint, PathCells = s.road, DecorationCells = s.decorations,
                    TreeObstacles = s.obstacles.Where(trees.ContainsKey).Select(c => trees[c]).ToArray()
                };
                var site = CreateSite(s.kind, s.position, plan);
                site.Restore(s);
                Development.RegisterBuilding(site, s.upgrading);
            }
            Development.Restore(data);
            Forts.Restore(data.forts);
            coordinator.Roads?.Restore(data.roads);
            GetComponent<VillagePetitions>().Restore(data);
            for (var i = 0; i < workers.Length; i++) workers[i].Restore(data.residents[i]);
            Life.Restore(data, workers);
            coordinator.RestoreWorkforce(workers.Where(w => !w.Routine.IsChild && !w.Routine.Retired).OrderBy(w => w.Routine.WorkOrder));
            coordinator.TrySetAssignments(data.lumberjacks, data.builders, data.gatherers, data.miners, data.farmers, data.researchers);
            Exploration.Expedition.Restore(data);
            Commerce.Restore(data);
            Exploration.Mining.Restore();
            Development.Production.RestoreStaff();
            Economy.Restore(data);
            if (!Health.TryRestore(data.health) || !Hygiene.TryRestore(data.hygiene) || !Dispensary.TryRestore(data.dispensary))
                throw new System.IO.InvalidDataException();
            foreach (var group in coordinator.Companies) group.MeasureDeployment(this);
            coordinator.UpdateFieldDemand(this);
            // Paused loads need the roster, workshop deliveries and medical supplies before painting residents.
            foreach (var worker in workers) worker.GetComponent<VillagerVisual>()?.RefreshAppearance();
            GetComponent<VillageCelebrations>().ResetProgress();
            GetComponent<VillageSteward>().Restore(data.mandate);
            var messenger = GetComponent<VillageMessenger>();
            messenger.AutoPauseUrgent = data.autoPause;
            if (data.fromBackup)
                messenger.Report("Copia di riserva ripristinata",
                    "Il salvataggio principale era illeggibile. Controlla i progressi prima di salvare.", villageCenter, false);
            nextHousingDecision = Time.time + 1f;
            Camera.main.GetComponent<WorldCameraController>()?.FocusVillage(villageCenter);
            Time.timeScale = 0f;
        }

        private void UpdateHousingPlan()
        {
            if (population == null || coordinator == null || ledger == null) return;
            // Finish one house at a time, first sheltering the founders, then
            // providing a spare bed for the next arrival.
            foreach (var active in coordinator.Constructions)
                if (active != null && !active.IsComplete) { HousingStatus = "Cantiere in corso"; return; }
            if (Development != null && Development.WantsUpgradeFirst && Development.TryBeginUpgrade()) return;
            if (ActiveHouseCount > 0 || population.AvailableHousing > 0)
            {
                HousingStatus = ActiveHouseCount > 0 ?
                    (population.UnhousedResidents > 0 ? "Riparo in costruzione: abitanti senza casa " + population.UnhousedResidents :
                        "Casa in preparazione o costruzione") :
                    "Posti disponibili: " + population.AvailableHousing;
                return;
            }
            if (coordinator.Builders == 0)
            {
                HousingStatus = "Serve un costruttore";
                return;
            }
            var committed = 0;
            foreach (var house in houses)
                if (house != null && !house.IsComplete && house.State == ConstructionState.NotStarted)
                    committed += ConstructionSite.WoodCost;
            var missing = ConstructionSite.WoodCost - (ledger.StoredWood - committed);
            if (missing > 0)
            {
                HousingStatus = "Casa necessaria: mancano " + missing + " legni";
                return;
            }
            if (TryStartHouseConstruction())
                HousingStatus = "Casa in preparazione o costruzione";
            else
            {
                HousingStatus = "Casa necessaria: nessun lotto collegabile al falò";
                // A blocked layout is expensive to search and will not change every frame.
                nextHousingDecision = Time.time + 8f;
            }
        }

        public int HouseCount { get { return houses.Count; } }
        public int CompletedHouseCount
        {
            get
            {
                var count = 0;
                foreach (var house in houses) if (house != null && house.HasBaseHouse) count++;
                return count;
            }
        }
        public bool HousingLotBlocked { get; private set; }
        public int ActiveHouseCount { get { return HouseCount - CompletedHouseCount; } }
        public bool CanOrderHouse
        {
            get
            {
                if (!villageStarted || ledger == null || coordinator == null || coordinator.Builders < 1)
                    return false;
                var committed = 0;
                foreach (var house in houses)
                    if (house != null && !house.IsComplete && house.State == ConstructionState.NotStarted)
                        committed += ConstructionSite.WoodCost;
                return ledger.StoredWood - committed >= ConstructionSite.WoodCost;
            }
        }

        /// <summary>Orders another automatically placed house and reserves its footprint.</summary>
        public bool TryStartHouseConstruction()
        {
            if (!CanOrderHouse) return false;
            var started = TryStartBuilding(VillageBuilding.House, out _);
            HousingLotBlocked = !started;
            return started;
        }
        public bool TryStartBuilding(VillageBuilding kind, out ConstructionSite created,
            Vector3? district = null, Vector3? expected = null)
        {
            created = null;
            if (!CanOrderHouse || !PlanBuilding(kind, district, out var plan, out var housePosition)) return false;
            if (expected.HasValue && expected.Value != housePosition) return false;
            created = CreateSite(kind, housePosition, plan);
            return true;
        }

        private VillagePlanning PlanningFor(VillageBuilding kind)
        {
            if (Development == null || Development.Era < 2) return null;
            var planning = new VillagePlanning(kind);
            foreach (var site in coordinator.Constructions)
            {
                var lot = biomeWorld.GroundTilemap.WorldToCell(site.transform.position);
                var roads = site.Plan?.PathCells;
                planning.AddSite(site.Kind, lot, roads != null && roads.Count > 0 ? roads[0] : lot + Vector3Int.down);
            }
            foreach (var field in Development.Fields)
                if (!field.Removed) planning.AddField(field.Footprint);
            return planning;
        }

        internal bool PlanBuilding(VillageBuilding kind, Vector3? district, out AutomaticVillageLayout.Plan plan,
            out Vector3 housePosition)
        {
            plan = null;
            housePosition = default;
            if (biomeWorld != null)
            {
                villagePathMap = FindVillagePathMap();
                if (villagePathMap == null || pathTile == null ||
                    !AutomaticVillageLayout.TryPlanHouse(villageCenter, storage.transform.position, biomeWorld,
                        biomeWorld.GroundTilemap, biomeWorld.DecorationTilemap, villagePathMap,
                        biomeWorld.HarvestableTrees, reservedHouseCells, reservedPathCells, out plan,
                        southEntranceOnly: kind == VillageBuilding.ResearchHall, residential: kind == VillageBuilding.House,
                        district: district, planning: PlanningFor(kind))) return false;
                housePosition = plan.HouseWorldPosition;
            }
            else if (!TryFindFallbackHousePosition(out housePosition)) return false;
            return true;
        }

        internal Vector3 Entrance(AutomaticVillageLayout.Plan plan, Vector3 center) =>
            plan?.PathCells?.Count > 0 ? biomeWorld.GroundTilemap.GetCellCenterWorld(plan.PathCells[0]) : center + Vector3.down;

        private ConstructionSite CreateSite(VillageBuilding kind, Vector3 housePosition, AutomaticVillageLayout.Plan plan)
        {
            var siteObject = new GameObject(kind == VillageBuilding.House ? "House Construction Site " + (houses.Count + 1) :
                VillageProduction.Title(kind));
            siteObject.transform.position = housePosition;
            var siteVisual = CreateBuildingVisual(siteObject);
            siteVisual.sprite = square;
            siteVisual.color = Clay;
            siteVisual.sortingOrder = 30;
            siteVisual.enabled = plan == null;
            siteObject.transform.localScale = Vector3.one;
            var site = siteObject.AddComponent<ConstructionSite>();
            if (kind == VillageBuilding.House)
            {
                var offset = plan != null ? plan.VisualOffset :
                    AutomaticVillageLayout.GetHouseVisualOffset(Vector3Int.FloorToInt(housePosition), 0);
                site.Initialize(ledger, siteVisual, population, houseSprite, offset, stoneHouseSprite);
            }
            else
            {
                site.Initialize(ledger, siteVisual, population);
                var art = kind == VillageBuilding.ResearchHall ? researchHallSprite :
                    kind == VillageBuilding.Granary ? granarySprite :
                    UnityEngine.Resources.Load<Sprite>("Buildings/" + kind.ToString().ToLowerInvariant());
                site.ConfigureBuilding(kind, 6, 4, art);
            }
            if (plan != null)
            {
                biomeWorld.PreventFoodRegrowth(plan.FootprintCells);
                biomeWorld.PreventFoodRegrowth(plan.PathCells);
                foreach (var cell in plan.FootprintCells) reservedHouseCells.Add(cell);
                foreach (var cell in plan.PathCells) reservedPathCells.Add(cell);
                site.Prepared += () => OnHousePrepared(plan, siteVisual);
                site.ConfigurePreparation(plan.TreeObstacles, plan.DecorationCells,
                    biomeWorld.DecorationTilemap, cell => { biomeWorld.TryClearDecoration(cell); });
                if (site.IsPrepared) OnHousePrepared(plan, siteVisual);
            }
            if (kind == VillageBuilding.House)
            {
                site.Completed += OnHouseCompleted;
                houses.Add(site);
            }
            site.Plan = plan;
            Reports.TrackSite(site, site.GetInstanceID());
            construction = site;
            coordinator.RegisterConstruction(site);
            if (ui != null) ui.SetConstructionSite(site);
            return site;
        }

        public bool TryReserveField(Vector2 position, out Vector2 center, int width = 3, int height = 0)
        {
            return TryReserveField(position, out center, out _, width, height);
        }

        public bool TryReserveField(Vector2 position, out Vector2 center, out List<Vector3Int> footprint, int width = 3, int height = 0)
        {
            if (!TryGetFieldFootprint(position, out center, out footprint, width, height)) return false;
            biomeWorld.ReserveFarmland(footprint);
            return true;
        }

        internal bool TryGetFieldFootprint(Vector2 position, out Vector2 center, out List<Vector3Int> footprint, int width, int height)
        {
            center = position;
            footprint = null;
            if (height == 0) height = width;
            if (biomeWorld == null || !villageStarted || width < 1 || height < 1 || width > 15 || height > 15 || width * height > 15) return false;
            var cell = biomeWorld.GroundTilemap.WorldToCell(position);
            var cells = new List<Vector3Int>();
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var next = cell + new Vector3Int(x, y, 0);
                if (!Exploration.Known(next) || !biomeWorld.GroundTilemap.HasTile(next) || !biomeWorld.IsVillageTerrainCell(next) ||
                    reservedHouseCells.Contains(next) || reservedPathCells.Contains(next) || biomeWorld.IsFarmlandCell(next) ||
                    biomeWorld.DecorationTilemap.HasTile(next)) return false;
                cells.Add(next);
            }
            var route = new List<Vector3Int>();
            var origin = biomeWorld.GroundTilemap.WorldToCell(coordinator.SharedStorage.transform.position);
            var target = cell + new Vector3Int(width / 2, height / 2, 0);
            if (!WorkerMovement.TryFindPath(origin, target, next => biomeWorld.IsWalkableCell(next) &&
                !reservedHouseCells.Contains(next) && !biomeWorld.DecorationTilemap.HasTile(next), route)) return false;
            footprint = cells;
            center = biomeWorld.GroundTilemap.GetCellCenterWorld(cell) + new Vector3((width - 1) * .5f, (height - 1) * .5f, 0);
            return true;
        }

        private bool TryFindFallbackHousePosition(out Vector3 position)
        {
            // The isolated prototype has no Tilemap. Fill its clear eastern
            // side in rows while keeping the fixed depot and forest free.
            for (var row = 0; row < 3; row++)
            for (var column = 0; column < 3; column++)
            {
                position = At(new Vector2(4f + column * 2f, .5f + row * 2f));
                var occupied = false;
                foreach (var house in houses)
                    if (house != null &&
                        Vector2.Distance(house.transform.position, position) < 2f)
                        occupied = true;
                if (!occupied) return true;
            }
            position = Vector3.zero;
            return false;
        }

        internal (int lots, int roads, int fields) MarketLayout =>
            (reservedHouseCells.Count, coordinator.Roads?.Count ?? 0, Development.Fields.Count);

        internal void PlanVisitors(CaravanVisuals visuals, Vector3 market, int visitors)
        {
            var ground = biomeWorld.GroundTilemap;
            var origin = ground.WorldToCell(market);
            var trees = new HashSet<Vector3Int>();
            foreach (var tree in biomeWorld.HarvestableTrees)
                if (tree != null) trees.Add(ground.WorldToCell(tree.transform.position));

            CaravanVisuals.Ground Terrain(int x, int y)
            {
                var cell = origin + new Vector3Int(x, y, 0);
                var center = (Vector2)ground.GetCellCenterWorld(cell);
                if (reservedHouseCells.Contains(cell) || center == villageCenter ||
                    Vector2.Distance(center, storage.transform.position) < 1.5f || trees.Contains(cell) ||
                    biomeWorld.IsFarmlandCell(cell) || biomeWorld.DecorationTilemap.HasTile(cell) ||
                    !biomeWorld.IsWalkableCell(cell)) return CaravanVisuals.Ground.Blocked;
                return villagePathMap.HasTile(cell) ? CaravanVisuals.Ground.Road : CaravanVisuals.Ground.Open;
            }

            const int radius = CaravanVisuals.Radius;
            var cells = new CaravanVisuals.Ground[2 * radius + 1, 2 * radius + 1];
            for (int x = -radius; x <= radius; x++)
            for (int y = -radius; y <= radius; y++)
                cells[x + radius, y + radius] = Terrain(x, y);
            visuals.Plan(cells, visitors);
        }

        private Tilemap FindVillagePathMap()
        {
            var ground = biomeWorld == null ? null : biomeWorld.GroundTilemap;
            if (ground == null || ground.transform.parent == null) return null;
            foreach (var map in ground.transform.parent.GetComponentsInChildren<Tilemap>(true))
                if (map.name == "Path") return map;
            return null;
        }

        private void OnHousePrepared(AutomaticVillageLayout.Plan plan, SpriteRenderer visual)
        {
            coordinator.Roads?.Lay(plan.PathCells);
            if (visual != null) visual.enabled = true;
        }

        private void OnHouseCompleted()
        {
            // Housing raises capacity; migrants arrive at the population's pace.
            population.AddHouse();
            if (CompletedHouseCount == 1)
            {
                var home = houses.Find(h => h != null && h.HasBaseHouse);
                VillageReactions.Nearby(this, home.transform.position, Gesture.Approve, 2, 4f);
            }
            Life.AssignHomes(workers);
            Life.SettleFamilies();
        }

        private void OnResidentArrived()
        {
            var arrival = AddResident(true);
            VillageReactions.Nearby(this, arrival.transform.position, Gesture.Welcome, 2, 4f, arrival);
        }

        internal void LoseResident(WorkerController resident)
        {
            population.RecordDeath();
            workers = workers.Where(w => w != resident).ToArray();
            ui.SetWorkers(workers);
            resident.gameObject.SetActive(false);
            Destroy(resident.gameObject);
            Life.AssignHomes(workers);
            Life.SettleFamilies();
        }

        internal WorkerController AddNewborn()
        {
            population.RecordBirth();
            return AddResident(false);
        }

        private WorkerController AddResident(bool adult)
        {
            var previousCount = workers.Length;
            System.Array.Resize(ref workers, previousCount + 1);
            var resident = workers[previousCount] = CreateVillager(previousCount, adult);
            if (ui != null) ui.SetWorkers(workers);
            Life.AssignHomes(workers);
            return resident;
        }

        private WorkerController CreateVillager(int index, bool adult = true)
        {
            var angle = index * (Mathf.PI * 2f / 7f);
            var start = At(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .65f + new Vector2(0, -1.6f));
            // Houses can now sit close to the fire. New arrivals must not spawn inside them.
            if (biomeWorld != null && reservedHouseCells.Contains(biomeWorld.GroundTilemap.WorldToCell(start)))
                start = villageCenter;
            var villagerObject = new GameObject("Abitante " + (index + 1));
            villagerObject.transform.position = start;
            var renderer = villagerObject.AddComponent<SpriteRenderer>();
            renderer.sprite = square;
            renderer.color = Gold;
            renderer.sortingOrder = 35;
            villagerObject.transform.localScale = Vector3.one * .8f;
            villagerObject.AddComponent<VillagerVisual>().Initialize(index);
            var worker = villagerObject.AddComponent<WorkerController>();
            worker.Initialize(coordinator, storage, construction);
            worker.Routine = new ResidentRoutine(Life, index + Life.Deaths, worker);
            if (adult) coordinator.RegisterWorker(worker);
            return worker;
        }

        public VillageJobCoordinator Jobs => coordinator;
        public ResourceLedger Resources { get { return ledger; } }
        public VillagePopulation Population { get { return population; } }
        public ConstructionSite HouseConstruction { get { return construction; } }
        public bool VillageStarted => villageStarted;
        public Vector2 VillageCenter => villageCenter;
        internal SpriteRenderer Campfire { get; private set; }

        public bool DebugStartVillage(Vector2 position)
        {
            if (villageStarted || biomeWorld == null || campfireSprite == null ||
                !biomeWorld.IsWalkableCell(biomeWorld.GroundTilemap.WorldToCell(position))) return false;
            var cell = biomeWorld.GroundTilemap.WorldToCell(position);
            var location = biomeWorld.GroundTilemap.GetCellCenterWorld(cell);
            if (campfirePreview != null) Destroy(campfirePreview.gameObject);
            campfirePreview = null;
            var fire = new GameObject("Fal? iniziale - debug");
            fire.transform.position = location;
            var renderer = fire.AddComponent<SpriteRenderer>();
            renderer.sprite = campfireSprite;
            renderer.sortingOrder = 30;
            Campfire = renderer;
            fire.AddComponent<CampfireVisual>().Initialize(campfireSprite);
            Reports.MarkDebug("foundation");
            Exploration.Found(location, null);
            StartVillage(location);
            return true;
        }

        public bool DebugSpawnResident(Vector2 position)
        {
            if (!villageStarted || population == null || workers == null ||
                (biomeWorld != null && !biomeWorld.IsWalkableCell(biomeWorld.GroundTilemap.WorldToCell(position))))
                return false;
            Reports.MarkDebug("resident");
            population.DebugAddResident();
            workers[workers.Length - 1].transform.position = position;
            return true;
        }

        public bool DebugPlaceHouseSite(Vector2 position)
        {
            if (!villageStarted || ledger == null || coordinator == null) return false;
            if (biomeWorld != null)
                position = biomeWorld.GroundTilemap.GetCellCenterWorld(biomeWorld.GroundTilemap.WorldToCell(position));
            if (Vector2.Distance(position, villageCenter) < 2f ||
                (storage != null && Vector2.Distance(position, storage.transform.position) < 2f)) return false;
            if (biomeWorld == null)
                foreach (var house in houses)
                    if (house != null && Mathf.Abs(position.x - house.transform.position.x) < 2f &&
                        Mathf.Abs(position.y - house.transform.position.y) < 2f) return false;
            if (biomeWorld != null)
            {
                var cell = biomeWorld.GroundTilemap.WorldToCell(position);
                if (!biomeWorld.IsVillageTerrainCell(cell) ||
                    biomeWorld.DecorationTilemap.HasTile(cell) ||
                    !AutomaticVillageLayout.HasHouseSpacing(cell, reservedHouseCells, biomeWorld) ||
                    reservedHouseCells.Contains(cell) || reservedPathCells.Contains(cell) || biomeWorld.IsFarmlandCell(cell)) return false;
                foreach (var tree in biomeWorld.HarvestableTrees)
                    if (tree != null && biomeWorld.GroundTilemap.WorldToCell(tree.transform.position) == cell)
                        return false;
                reservedHouseCells.Add(cell);
                position = biomeWorld.GroundTilemap.GetCellCenterWorld(cell);
            }
            Reports.MarkDebug("house");
            var root = new GameObject("Debug House Site " + (houses.Count + 1));
            root.transform.position = position;
            var visual = CreateBuildingVisual(root);
            visual.sprite = square;
            visual.color = Clay;
            visual.sortingOrder = 30;
            root.transform.localScale = Vector3.one;
            var site = root.AddComponent<ConstructionSite>();
            site.Initialize(ledger, visual, population, houseSprite, AutomaticVillageLayout.GetHouseVisualOffset(
                biomeWorld != null ? biomeWorld.GroundTilemap.WorldToCell(position) : Vector3Int.FloorToInt(position),
                biomeWorld != null ? biomeWorld.Seed : 0), stoneHouseSprite);
            site.Completed += OnHouseCompleted;
            houses.Add(site);
            Reports.TrackSite(site, site.GetInstanceID());
            construction = site;
            coordinator.RegisterConstruction(site);
            if (ui != null) ui.SetConstructionSite(site);
            return true;
        }

        private static SpriteRenderer CreateBuildingVisual(GameObject root)
        {
            var child = new GameObject("Building Visual");
            child.transform.SetParent(root.transform, false);
            return child.AddComponent<SpriteRenderer>();
        }

        private void OnWorldTreeSpawned(TreeResource tree)
        {
            if (coordinator != null) coordinator.RegisterTree(tree);
        }

        private void OnWorldTreeRemoved(TreeResource tree)
        {
            if (coordinator != null) coordinator.UnregisterTree(tree);
        }

        private Vector2 At(Vector2 localOffset)
        {
            return villageCenter + localOffset;
        }

        private TreeResource[] CreateForest()
        {
            var trees = new TreeResource[ForestOffsets.Length];
            for (var i = 0; i < ForestOffsets.Length; i++)
            {
                // The uneven layout makes two resource groves with natural clearings for the village.
                trees[i] = CreateTree("Albero " + (i + 1), At(ForestOffsets[i]));
            }
            return trees;
        }

        private TreeResource CreateTree(string title, Vector2 position)
        {
            var root = new GameObject(title); root.transform.position = position;
            var trunk = Make(title + " - Tronco", position + new Vector2(0, -.2f), new Vector2(.25f, .7f), Wood, 30);
            var canopy = Make(title + " - Chioma", position + new Vector2(0, .35f), new Vector2(1.15f, 1.05f), Green, 31);
            trunk.transform.SetParent(root.transform, true);
            canopy.transform.SetParent(root.transform, true);
            var resource = root.AddComponent<TreeResource>(); resource.Initialize(4);
            return resource;
        }

        private GameObject Make(string title, Vector2 position, Vector2 size, Color color, int order)
        {
            var go = new GameObject(title); go.transform.position = position; go.transform.localScale = new Vector3(size.x, size.y, 1);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = square; sr.color = color; sr.sortingOrder = order; return go;
        }
        private void OnDestroy()
        {
            if (population != null) population.ResidentArrived -= OnResidentArrived;
            if (biomeWorld != null)
            {
                biomeWorld.TreeSpawned -= OnWorldTreeSpawned;
                biomeWorld.TreeRemoved -= OnWorldTreeRemoved;
            }
            coordinator?.Roads?.Dispose();
            if (square != null) Destroy(square);
        }
    }
}

