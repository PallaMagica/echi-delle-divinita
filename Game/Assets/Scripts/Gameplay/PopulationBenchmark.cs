#if ECHI_BENCHMARK
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Echi.Gameplay
{
    // Only the dedicated benchmark build includes this driver.
    public sealed partial class PopulationBenchmark : MonoBehaviour
    {
        private static int[] targets;
        private WorkerMovement[] walkers;
        private WorkerController[] marchers;
        private VillageJobCoordinator roster;
        private Vector2[] stops;
        private int[] destination;
        private float departure;
        private int arrivals;
        private ForeignCity[] distant;
        private int groupSize;
        private static int Option(string key, int fallback) =>
            int.Parse(Environment.GetEnvironmentVariable("ECHI_" + key) ?? fallback.ToString());

        // Force otherwise idle adults to use the normal pathfinder between road cells.
        // Stagger departures so a single frame never requests the entire population.
        private void Update()
        {
            if (Time.timeScale == 0) return;
            foreach (var city in distant) city.Advance(city.TimeSeconds, Time.deltaTime, false);
            if (walkers == null) return;
            for (int i = 0; i < walkers.Length; i++)
            {
                if (Time.time - departure < (i / groupSize) % 60 / 20f) continue;
                // Never compete with a real order, sick leave or the trip home.
                var person = marchers[i];
                if (person == null || roster.SlotOf(person) < roster.WorkforceCount - roster.Unassigned ||
                    person.Routine.ShouldRest || person.Routine.Resting || person.Routine.Returning) continue;
                var mover = walkers[i];
                if (!mover.MoveTo(stops[destination[i]], 2.2f) && !mover.Unreachable) continue;
                if (!mover.Unreachable) arrivals++;
                destination[i] = (destination[i] + stops.Length / 2 + 1) % stops.Length;
            }
        }

        private static int speed;
        private int renders;
        private void OnGUI() { if (Event.current.type == EventType.Repaint) renders++; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            Application.logMessageReceived += (_, _, type) =>
            {
                if (type == LogType.Exception) Application.Quit(1);
            };
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Option("CAP", -1);
            targets = (Environment.GetEnvironmentVariable("ECHI_COUNTS") ?? "55,100,200,300,500,750,1000")
                .Split(',').Select(int.Parse).ToArray();
            speed = int.Parse(Environment.GetEnvironmentVariable("ECHI_SPEED") ?? "1");
            Debug.Log($"BENCH_DEVICE {SystemInfo.processorType} {SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height}");
            var driver = new GameObject("Population benchmark");
            DontDestroyOnLoad(driver);
            driver.AddComponent<PopulationBenchmark>();
        }

        private IEnumerator Start()
        {
            if (Environment.GetCommandLineArgs().Contains("-militaryBench"))
            {
                yield return MilitaryLoad();
                yield break;
            }
            bool district = Option("DISTRICT", 0) == 1;
            groupSize = Math.Max(1, Option("GROUP", 1));
            bool traffic = Environment.GetEnvironmentVariable("ECHI_TRAFFIC") == "1";
            int seconds = Option("SECONDS", traffic ? 8 : 4);
            for (int test = 0; test < targets.Length; test++)
            {
                walkers = null;
                if (test > 0) SceneManager.LoadScene(0);
                yield return null;
                yield return null;
                var v = FindFirstObjectByType<PrototypeBootstrap>();
                var jobs = v.Jobs;
                v.Population.SetArrivalsAllowed(false);
                v.GetComponent<VillageMessenger>().AutoPauseUrgent = false;
                int target = targets[test];
                int extra = target - v.Residents.Count;
                if (extra < 0 || speed is < 1 or > 3) throw new ArgumentOutOfRangeException();
                distant = Enumerable.Range(0, Option("CITIES", 0)).Select(i =>
                    new ForeignCity(1234 + i, i % 3, v.Life.Elapsed)).ToArray();
                if (district) stops = v.PopulateDistrict(target);
                else for (int i = 0; i < extra; i++)
                {
                    if (!v.DebugSpawnResident(v.VillageCenter))
                        throw new InvalidOperationException("Failed to place resident");
                }
                int crew = extra / 10;
                if (!jobs.TrySetAssignments(jobs.Lumberjacks + crew, jobs.Builders + crew,
                    jobs.Gatherers + crew, jobs.StoneGatherers + crew))
                    throw new InvalidOperationException("Assignment failed");
                var movement = v.Residents.Select(r => r.GetComponent<WorkerMovement>()).ToArray();
                if (traffic)
                {
                    if (!district) stops = jobs.Roads.Capture().OrderBy(r => r.cell.x).ThenBy(r => r.cell.y)
                        .Select(r => (Vector2)v.Terrain.GroundTilemap.GetCellCenterWorld(r.cell)).ToArray();
                    if (stops.Length < 4) throw new InvalidOperationException("Insufficient roads");
                    roster = jobs;
                    marchers = jobs.Workers.Skip(jobs.WorkforceCount - jobs.Unassigned).ToArray();
                    walkers = marchers.Select(w => w.GetComponent<WorkerMovement>()).ToArray();
                    destination = Enumerable.Range(0, walkers.Length).Select(i => (groupSize == 1 ? i : i / groupSize * 17) % stops.Length).ToArray();
                    departure = Time.time;
                }
                // Exclude the frame used to instantiate and register the entire cohort.
                yield return null;
                Time.timeScale = speed;
                var timer = Stopwatch.StartNew();
                while (timer.Elapsed.TotalSeconds < (traffic ? 4 : 2)) yield return null;
                var samples = new List<double>(Math.Max(4096, seconds * 120));
                long memory = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
                long peak = memory;
                int initial = movement.Sum(m => m.RoutesPlanned);
                int reused = movement.Sum(m => m.RoutesReused);
                int gc = GC.CollectionCount(0);
                double start = v.Life.Elapsed;
                arrivals = 0;
                renders = 0;
                timer.Restart();
                double prev = 0;
                while (prev < seconds || samples.Count < 60)
                {
                    yield return null;
                    double now = timer.Elapsed.TotalSeconds;
                    samples.Add((now - prev) * 1000);
                    if ((int)now != (int)prev)
                        peak = Math.Max(peak, UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong());
                    prev = now;
                    if (prev > seconds + 10) break;
                }
                int collections = GC.CollectionCount(0) - gc;
                long end = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
                Debug.Log($"BENCH_LOAD cities={distant.Length} group={groupSize} seconds={seconds} startBytes={memory} endBytes={end} peakBytes={Math.Max(peak, end)} reused={movement.Sum(m => m.RoutesReused)-reused}");
                samples.Sort();
                double Percentile(double p) => samples[(int)Math.Ceiling(samples.Count * p) - 1];
                Debug.Log(FormattableString.Invariant($"BENCH_RESULT n={v.Residents.Count} speed={speed} fps={samples.Count/prev:F1} p50={Percentile(.5):F2} p95={Percentile(.95):F2} p99={Percentile(.99):F2} max={samples[samples.Count-1]:F2} sim={(v.Life.Elapsed-start)/prev:F2} gc={collections} routes={movement.Sum(m => m.RoutesPlanned)-initial} free={jobs.Unassigned} frames={samples.Count} paints={renders} walkers={walkers?.Length ?? 0} arrivals={arrivals}"));
                Time.timeScale = 0;
            }
            Application.Quit();
        }
    }
}
#endif
