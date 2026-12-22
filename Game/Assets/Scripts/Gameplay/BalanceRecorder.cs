using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>Local session telemetry. Created by the normal prototype entry point before founding.</summary>
    public sealed class BalanceRecorder : MonoBehaviour
    {
        [Serializable] private sealed class Entry
        {
            public int schema_version = 1;
            public string session_id, event_name, subject, outcome;
            public long sequence;
            public double simulation_seconds, real_seconds;
            public int amount, balance;
        }
        [Serializable] private sealed class Manifest
        {
            public int schema_version = 1;
            public string session_id, version, scene, started_utc, saved_utc, status;
            public int seed;
            public float village_x, village_y;
            public bool debug_assisted;
            public double simulation_seconds, real_seconds;
            public string configuration;
            public string world_configuration;
            public int initial_food = 15, wood_capacity = 8, food_capacity = 40, stone_capacity = 30;
        }
        private PrototypeBootstrap village;
        private InfiniteBiomeWorld world;
        private InfiniteBiomeWorld.FoodAvailability foodAvailability;
        private long harvested, regrown, searchAttempts, searchMisses;
        private double foodTravelDistance;
        private int foodUnreachableTrips;
        private VillageTutorial tutorial;
        private Manifest manifest;
        private StreamWriter events, series;
        private double startReal, startSim, nextSave, nextSample;
        private long sequence;
        private bool closed;
        private float lastSpeed;
        private int lastPopulation;
        private int lastHouses;
        private string lastStocks = "N/D";
        private string snapshot;
        private double elapsedReal, elapsedSim;
        private FoodSupplyState lastFoodState;
        private double demand, shortageSeconds;
        private readonly Dictionary<string, long> flows = new Dictionary<string, long>();
        private readonly Dictionary<string, double> workerSeconds = new Dictionary<string, double>();
        public string DirectoryPath { get; private set; }
        public string ArchivePath { get; private set; }
        public string Error { get; private set; }
        public string Status => Error != null ? "Rapporti: " + Error : "Rapporti salvati automaticamente";
        private double RealSeconds => elapsedReal = Math.Max(elapsedReal, Time.realtimeSinceStartupAsDouble - startReal);
        private double SimulationSeconds => elapsedSim = Math.Max(elapsedSim, Time.timeAsDouble - startSim);

        public void Initialize(PrototypeBootstrap owner, InfiniteBiomeWorld world, VillageTutorial guide)
        {
            village = owner;
            this.world = world;
            tutorial = guide;
            startReal = Time.realtimeSinceStartupAsDouble;
            startSim = Time.timeAsDouble;
            lastSpeed = Time.timeScale;
            manifest = new Manifest {
                session_id = Guid.NewGuid().ToString("N"), version = Application.version,
                scene = gameObject.scene.name, started_utc = DateTime.UtcNow.ToString("o"),
                seed = world == null ? 0 : world.ChooseSeed(), status = "recording",
                world_configuration = world == null ? "" : JsonUtility.ToJson(world),
                configuration = JsonUtility.ToJson(owner)
            };
            ArchivePath = Application.isEditor
                ? Path.GetFullPath(Path.Combine(Application.dataPath, "../../BalanceReports"))
                : Path.Combine(Application.persistentDataPath, "BalanceReports");
            try { StartFiles(); }
            catch (Exception first) when (first is IOException || first is UnauthorizedAccessException)
            {
                CloseStreams();
                ArchivePath = Path.Combine(Application.persistentDataPath, "BalanceReports");
                Protect(StartFiles);
            }
            if (tutorial != null) tutorial.StepChanged += TutorialChanged;
            Record("session_started", manifest.scene, "started");
            if (tutorial != null) TutorialChanged(tutorial.Stage, "started");
            SaveNow();
        }

        private void StartFiles()
        {
            DirectoryPath = Path.Combine(ArchivePath,
                DateTime.UtcNow.ToString("yyyy-MM-ddTHHmmssZ") + "_" + manifest.session_id);
            Directory.CreateDirectory(DirectoryPath);
            events = new StreamWriter(Path.Combine(DirectoryPath, "events.jsonl"), false, new UTF8Encoding(false));
            series = new StreamWriter(Path.Combine(DirectoryPath, "timeseries.csv"), false, new UTF8Encoding(false));
            series.WriteLine("simulation_seconds,real_seconds,population,beds,wood,stone,food,lumberjacks,builders,gatherers,stone_workers,unassigned,food_demand_per_minute,pending_rations,houses,known_food_sources,loaded_food_stock,free_loaded_sources,food_stock_within_32_units,harvested,regrown,search_attempts,search_misses,food_travel_distance,food_unreachable_trips,loaded_food_sources,known_regrowing_bushes,nearby_food_sources,food_observation_radius,farmers,researchers,era,food_capacity,crop_in_fields,cultivated_cells,field_worker_slots,food_units,berries,mushrooms,grain,bread,eggs,supplies,spoiled_units");
            WriteAtomic("metric_dictionary.json", "{\"schema_version\":1,\"time_unit\":\"seconds\",\"worker_time_unit\":\"worker_seconds\",\"flows\":\"signed accepted stock changes by resource and cause\",\"unavailable\":[\"option_exposure\",\"travel_distance_other_jobs\"]}");
        }

        public void OnFounded()
        {
            village.Resources.Flow += ResourceFlow;
            village.Jobs.AssignmentsChanged += AssignmentsChanged;
            village.Research.PrimitiveToolsCompleted += ToolsCompleted;
            village.Research.StoneHousesCompleted += MasonryCompleted;
            lastPopulation = village.Population.Current;
            lastFoodState = village.Population.FoodState;
            manifest.configuration += "\n" + JsonUtility.ToJson(village.Population);
            manifest.initial_food = village.Resources.StoredFood;
            manifest.village_x = village.VillageCenter.x;
            manifest.village_y = village.VillageCenter.y;
            Record("village_founded", "village", "completed", lastPopulation);
            AssignmentsChanged();
            CaptureSnapshot();
            Sample();
            nextSample = SimulationSeconds + 10;
            SaveNow();
        }

        public void TrackSite(ConstructionSite site, int id)
        {
            var key = id.ToString(CultureInfo.InvariantCulture);
            Record("construction_changed", key, "planned");
            site.Prepared += () => Record("construction_changed", key, "prepared");
            site.Completed += () => Record("construction_changed", key, "completed");
        }
        private void TutorialChanged(TutorialStage step, string state) => Record("tutorial_step_changed", step.ToString(), state);
        private void ToolsCompleted() => Record("progression_changed", "primitive_tools", "completed");
        private void MasonryCompleted() => Record("progression_changed", "masonry", "completed");
        private void AssignmentsChanged()
        {
            var jobs = village.Jobs;
            Record(jobs.ChangingWorkforce ? "workforce_changed" : "player_decision", "assignments",
                jobs.Lumberjacks + "/" + jobs.Builders + "/" + jobs.Gatherers + "/" + jobs.StoneGatherers + "/" + jobs.Farmers + "/" + jobs.Researchers);
        }
        public void MarkDebug(string action)
        {
            manifest.debug_assisted = true;
            Record("debug_intervention", action, "accepted");
        }
        private void ResourceFlow(string resource, int amount, int balance, string cause)
        {
            if (cause == "debug" || cause == "supply") manifest.debug_assisted = true;
            var key = resource + "/" + cause;
            flows.TryGetValue(key, out var total);
            flows[key] = total + amount;
            Record("resource_flow", resource, cause, amount, balance);
        }
        public void Record(string name, string subject, string outcome, int amount = 0, int balance = 0)
        {
            if (closed || events == null || Error != null) return;
            Protect(() => events.WriteLine(JsonUtility.ToJson(new Entry {
                session_id = manifest.session_id, sequence = ++sequence, event_name = name,
                subject = subject, outcome = outcome, amount = amount, balance = balance,
                simulation_seconds = SimulationSeconds, real_seconds = RealSeconds
            })));
        }
        private void LateUpdate()
        {
            if (closed || manifest == null) return;
            if (lastSpeed != Time.timeScale)
            {
                lastSpeed = Time.timeScale;
                Record("simulation_control_changed", "speed", Number(lastSpeed));
            }
            var population = village.Population;
            if (population != null)
            {
                demand += population.RequiredFoodPerMinute * Time.deltaTime / 60d;
                if (population.Hungry) shortageSeconds += Time.deltaTime;
                if (population.Current != lastPopulation)
                {
                    Record("population_changed", "residents", "changed", population.Current - lastPopulation, population.Current);
                    lastPopulation = population.Current;
                }
                if (population.FoodState != lastFoodState)
                {
                    lastFoodState = population.FoodState;
                    Record("crisis_changed", "food", lastFoodState.ToString());
                }
                foodTravelDistance = 0;
                foodUnreachableTrips = 0;
                foreach (var worker in village.Jobs.Workers)
                {
                    if (worker == null) continue;
                    var foodWorker = worker.GetComponent<FoodGathering>();
                    if (foodWorker != null)
                    {
                        foodTravelDistance += foodWorker.TravelDistance;
                        foodUnreachableTrips += foodWorker.UnreachableTrips;
                    }
                    var jobs = village.Jobs;
                    var role = jobs.IsGatherer(worker) ? "food" : jobs.IsStoneGatherer(worker) ? "stone" :
                        jobs.IsLumberjack(worker) ? "wood" : jobs.IsBuilder(worker) ? "builder" :
                        jobs.IsFarmer(worker) ? "farmer" : jobs.IsResearcher(worker) ? "researcher" :
                        jobs.TradeOf(worker) != Trade.None ? jobs.TradeOf(worker).ToString() : "unassigned";
                    var key = role + "/" + worker.State;
                    // Status labels can contain coordinates. Aggregate by stable activity instead.
                    if (worker.Routine != null && worker.Routine.Resting) key = role + "/resting";
                    else if (worker.Routine != null && worker.Routine.Returning) key = role + "/return_home";
                    else if (jobs.IsGatherer(worker)) key = role + "/" + worker.GetComponent<FoodGathering>().TelemetryActivity;
                    else if (jobs.IsStoneGatherer(worker)) key = role + "/" + worker.GetComponent<StoneGathering>().TelemetryActivity;
                    else if ((jobs.IsFarmer(worker) || jobs.IsResearcher(worker)) && worker.GetComponent<VillageSpecialWork>() is VillageSpecialWork special) key = role + "/" + special.Activity;
                    else key = role + "/" + worker.State;
                    workerSeconds.TryGetValue(key, out var seconds);
                    workerSeconds[key] = seconds + Time.deltaTime;
                }
            }
            CaptureSnapshot();
            if (SimulationSeconds >= nextSample) { Sample(); nextSample = SimulationSeconds + 10; }
            if (RealSeconds >= nextSave) { SaveNow(); nextSave = RealSeconds + 10; }
        }
        private static string Number(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);
        private void CaptureSnapshot()
        {
            if (village.Population == null) return;
            var pop = village.Population;
            var r = village.Resources;
            var j = village.Jobs;
            lastHouses = village.CompletedHouseCount;
            lastStocks = r.StoredWood + "/" + r.StoredStone + "/" + r.StoredFood;
            if (world != null && SimulationSeconds >= nextSample)
            {
                foodAvailability = world.GetFoodAvailability(village.VillageCenter);
            }
            if (world != null)
            {
                harvested = world.FoodHarvested;
                regrown = world.FoodRegrown;
                searchAttempts = world.FoodSearchAttempts;
                searchMisses = world.FoodSearchMisses;
            }
            snapshot = string.Join(",", pop.Current, pop.Capacity, r.StoredWood, r.StoredStone,
                r.StoredFood, j.Lumberjacks, j.Builders, j.Gatherers, j.StoneGatherers,
                j.Unassigned, Number(pop.RequiredFoodPerMinute), pop.PendingRations, lastHouses, foodAvailability.knownSources,
                foodAvailability.loadedStock, foodAvailability.freeLoadedSources, foodAvailability.nearbyStock,
                harvested, regrown, searchAttempts, searchMisses, Number(foodTravelDistance), foodUnreachableTrips, foodAvailability.loadedSources,
                foodAvailability.knownRegrowingBushes, foodAvailability.nearbySources, Number(foodAvailability.radius), j.Farmers, j.Researchers,
                village.Development == null ? 1 : village.Development.Era, r.CurrentFoodCapacity, CropStock(), CultivatedCells(), FieldWorkerSlots(),
                r.FoodUnits, r.Berries, r.Mushrooms, r.GrainStock, r.Bread, r.Eggs, r.Supplies, r.Spoiled);
            // Cache both clocks before Unity resets its play-mode state during teardown.
            _ = SimulationSeconds;
            _ = RealSeconds;
        }
        private int CultivatedCells()
        {
            var cells = 0;
            if (village.Development != null)
                foreach (var field in village.Development.Fields) cells += field.CellCount;
            return cells;
        }
        private int FieldWorkerSlots()
        {
            var slots = 0;
            if (village.Development != null)
                foreach (var field in village.Development.Fields) slots += field.WorkerLimit;
            return slots;
        }
        private int CropStock()
        {
            var total = 0;
            if (village.Development != null)
                foreach (var field in village.Development.Fields) total += field.Stock;
            return total;
        }
        private void Sample()
        {
            if (series == null || snapshot == null) return;
            Protect(() => series.WriteLine(Number(SimulationSeconds) + "," + Number(RealSeconds) + "," + snapshot));
        }
        private void WriteAtomic(string name, string contents)
        {
            var path = Path.Combine(DirectoryPath, name);
            var temporary = path + ".tmp";
            File.WriteAllText(temporary, contents, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
        public void SaveNow()
        {
            if (manifest == null || events == null || Error != null) return;
            Protect(() => {
                events.Flush();
                series.Flush();
                manifest.saved_utc = DateTime.UtcNow.ToString("o");
                manifest.simulation_seconds = SimulationSeconds;
                manifest.real_seconds = RealSeconds;
                var metrics = new StringBuilder("metric,value,unit\n");
                metrics.AppendLine("food_demand," + Number(demand) + ",food");
                metrics.AppendLine("food_shortage," + Number(shortageSeconds) + ",simulation_seconds");
                foreach (var pair in flows) metrics.AppendLine(pair.Key + "," + pair.Value + ",resource_units");
                foreach (var pair in workerSeconds) metrics.AppendLine(pair.Key + "," + Number(pair.Value) + ",worker_seconds");
                metrics.AppendLine("food_harvested," + harvested + ",food");
                metrics.AppendLine("food_regrown," + regrown + ",food");
                metrics.AppendLine("food_search_attempts," + searchAttempts + ",attempts");
                metrics.AppendLine("food_search_misses," + searchMisses + ",attempts");
                metrics.AppendLine("food_travel_distance," + Number(foodTravelDistance) + ",world_units");
                metrics.AppendLine("food_unreachable_trips," + foodUnreachableTrips + ",trips");
                WriteAtomic("metrics.csv", metrics.ToString());
                WriteAtomic("summary.txt", "Rapporto di bilanciamento\nSessione " + manifest.session_id +
                    "\nScena " + manifest.scene + "\nVersione " + manifest.version + "\nSeed " + manifest.seed +
                    "\nStato " + manifest.status + "\nSecondi simulati " + Number(SimulationSeconds) +
                    "\nSecondi reali " + Number(RealSeconds) + "\nAssistenza debug " + manifest.debug_assisted +
                    "\nDomanda cibo " + Number(demand) + "\nSecondi in carenza " + Number(shortageSeconds) +
                    "\nAbitanti " + lastPopulation +
                    "\nCase completate " + lastHouses +
                    "\nScorte legno/pietra/cibo " + lastStocks +
                    "\nDettagli in metrics.csv, timeseries.csv ed events.jsonl.\n");
                WriteAtomic("manifest.json", JsonUtility.ToJson(manifest, true));
                RebuildIndex(ArchivePath);
            });
        }
        public static void RebuildIndex(string archive)
        {
            var rows = new StringBuilder("session_id,started_utc,scene,seed,status,debug_assisted,simulation_seconds,summary\n");
            foreach (var file in Directory.GetFiles(archive, "manifest.json", SearchOption.AllDirectories))
            {
                try {
                    var m = JsonUtility.FromJson<Manifest>(File.ReadAllText(file));
                    if (m == null || string.IsNullOrEmpty(m.session_id)) continue;
                    rows.AppendLine(string.Join(",", m.session_id, m.started_utc, Csv(m.scene), m.seed,
                        m.status, m.debug_assisted, Number(m.simulation_seconds),
                        Path.GetFileName(Path.GetDirectoryName(file)) + "/summary.txt"));
                }
                catch (ArgumentException) { }
            }
            File.WriteAllText(Path.Combine(archive, "index.csv"), rows.ToString(), new UTF8Encoding(false));
        }
        private static string Csv(string value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";

        private void Protect(Action action)
        {
            try { action(); }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Error = exception.Message;
                Debug.LogWarning("Salvataggio rapporti: " + Error);
            }
        }
        public void OpenArchive()
        {
            SaveNow();
            if (Directory.Exists(ArchivePath)) Application.OpenURL(new Uri(ArchivePath + Path.DirectorySeparatorChar).AbsoluteUri);
        }
        private void CloseStreams()
        {
            events?.Dispose();
            series?.Dispose();
            events = series = null;
        }
        private void OnDestroy()
        {
            if (manifest == null || closed) return;
            if (tutorial != null) tutorial.StepChanged -= TutorialChanged;
            Record("session_ended", "session", "closed");
            Sample();
            manifest.status = "closed";
            SaveNow();
            closed = true;
            Protect(CloseStreams);
        }
    }
}
