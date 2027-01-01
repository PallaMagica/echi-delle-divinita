#if ECHI_BENCHMARK
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Echi.Gameplay
{
    public sealed partial class PopulationBenchmark
    {
        private static readonly Vector3Int[] Directions =
            { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };

        private static bool Lane(WorkerMovement mover, Vector3Int start, out Vector3Int end)
        {
            foreach (var direction in Directions)
            {
                end = start + direction * 3;
                if (mover.CanStand(end) && mover.CanStand(start + direction) && mover.CanStand(start + direction * 2))
                    return true;
            }
            end = default;
            return false;
        }

        private sealed class Window
        {
            private readonly List<double> frames = new(8192);
            private readonly Stopwatch timer = new();
            private double previous, start;
            private int gc;

            internal void Begin(double simulation)
            {
                frames.Clear();
                previous = 0;
                start = simulation;
                gc = GC.CollectionCount(0);
                timer.Restart();
            }

            internal double Sample()
            {
                double now = timer.Elapsed.TotalSeconds;
                frames.Add((now - previous) * 1000);
                return previous = now;
            }

            internal void Report(string mode, double simulation, string details, int speed = 1)
            {
                frames.Sort();
                double p99 = frames[(int)Math.Ceiling(frames.Count * .99) - 1];
                double sim = (simulation - start) / previous;
                Debug.Log(FormattableString.Invariant($"FIELD_RESULT mode={mode} seconds={previous:F3} fps={frames.Count/previous:F1} p99={p99:F3} max={frames.Last():F3} slow={frames.Count(t => t > 1000d/60)} frames={frames.Count} sim={sim:F3} gc={GC.CollectionCount(0)-gc} {details}"));
                if (sim < speed * .95 || sim > speed * 1.05) throw new InvalidOperationException("Simulation clock drift");
            }
        }

        private IEnumerator FieldLoad(string[] args)
        {
            yield return null;
            yield return null;
            Time.timeScale = 0;
            var v = FindFirstObjectByType<PrototypeBootstrap>();
            v.Population.SetArrivalsAllowed(false);
            v.GetComponent<VillageMessenger>().AutoPauseUrgent = false;
            bool march = args.Contains("-march"), bows = args.Contains("-volleys"), service = args.Contains("-service");
            if (!march && !bows && !service) Fortify(v, 200);
            var posts = Deploy(v, march || service ? 1000 : bows ? 512 : 500, march, bows);
            var army = v.Jobs.Companies.SelectMany(c => Enumerable.Range(0, MilitaryCompany.Capacity)
                .Select(c.Member)).Where(w => w != null).ToArray();
            if (army.Length != posts.Length) throw new InvalidOperationException("Missing soldiers");
            // Keep scene creation and recruitment outside the measured frames.
            yield return null;
            yield return null;
            if (service) yield return ServiceLoad(v, army);
            else if (march) yield return MarchLoad(v, army);
            else if (bows) yield return VolleyLoad(v, army);
            else yield return EnduranceLoad(v, army, posts);
        }

        // Five eight-hour shifts at x4. The village has stock for the whole run,
        // but no provisions are added to companies and no energy is restored by the fixture.
        private static IEnumerator ServiceLoad(PrototypeBootstrap v, WorkerController[] army)
        {
            var units = v.Jobs.Companies;
            var watches = new List<GuardWatch>();
            var origin = v.Terrain.GroundTilemap.WorldToCell(v.VillageCenter);
            v.Exploration.RevealDistrict((Vector2Int)origin, 48);
            v.Resources.AddFoodCapacity(16000);
            v.Resources.DepositFood(16000);
            foreach (var post in units)
            {
                if (watches.Count == 20) break;
                if (post.Watch != null || post.Count != MilitaryCompany.Capacity ||
                    !post.CanDeploy(post.Shape, post.First, null, post.Turns)) continue;
                var reserves = units.Reverse().Where(c => c != post && c.Watch == null &&
                    c.Count == post.Count && c.CanDeploy(post.Shape, post.First, null, post.Turns)).Take(2).ToArray();
                if (reserves.Length != 2) continue;
                foreach (var reserve in reserves) reserve.Recall();
                if (!v.Jobs.StartWatch(post, reserves[0], reserves[1])) throw new InvalidOperationException("Cannot schedule watch");
                watches.Add(post.Watch);
            }
            if (watches.Count < 8) throw new InvalidOperationException($"Insufficient watches: {watches.Count}");
            var duty = watches.Select(w => w.Duty).ToArray();
            int provisions = 0, handovers = 0, depleted = 0, recovered = 0;
            var exhausted = new HashSet<WorkerController>();
            var exhaustedOnce = new HashSet<WorkerController>();
            void CountFood(string item, int delta, int stock, string cause)
            {
                if (cause == "field_rations") provisions -= delta;
            }
            v.Resources.Flow += CountFood;
            Time.timeScale = 4;
            yield return new WaitForSeconds(2);
            Debug.Log($"SERVICE_START soldiers={army.Length} companies={units.Count} watches={watches.Count} hour={v.Life.Hour:F2}");
            var window = new Window();
            int last = -1;
            var updates = new List<double>(8192);
            for (int part = 1; part <= 5; part++)
            {
                updates.Clear();
                window.Begin(v.Life.Elapsed);
                double seconds;
                do
                {
                    yield return null;
                    seconds = window.Sample();
                    updates.Add(v.CombatMilliseconds);
                    if (last == (int)v.Life.Elapsed) continue;
                    last = (int)v.Life.Elapsed;
                    for (int i = 0; i < duty.Length; i++)
                    {
                        if (watches[i].Duty == duty[i]) continue;
                        duty[i] = watches[i].Duty;
                        handovers++;
                    }
                    foreach (var soldier in army)
                    {
                        if (soldier.NeedsSleep)
                        {
                            if (exhausted.Add(soldier)) depleted++;
                            exhaustedOnce.Add(soldier);
                        }
                        else if (exhausted.Remove(soldier)) recovered++;
                    }
                } while (seconds < 30);
                updates.Sort();
                window.Report("service", v.Life.Elapsed, FormattableString.Invariant($"part={part} hour={v.Life.Hour:F1} handovers={handovers} watches={watches.Count} field={units.Sum(c => c.FieldStrength)} supplies={provisions} shortages={units.Count(c => c.OutOfSupply)} energy={army.Average(s => s.Energy):F1} morale={units.Average(c => c.Morale):F1} exhausted={depleted} recovered={recovered} military99={updates[(int)(updates.Count*.99)]:F3} militaryMax={updates.Last():F3} deaths={v.Life.Deaths}"), 4);
                if (army.Any(s => s.Company == null) || watches.Any(w => w.Duty.Watch != w) || v.Population.Hungry)
                    throw new InvalidOperationException("Service cohort disrupted");
            }
            v.Resources.Flow -= CountFood;
            if (handovers < 4 * watches.Count || provisions == 0 || depleted == 0 || recovered == 0)
                throw new InvalidOperationException("Incomplete service cycle");
            Debug.Log($"SERVICE_PASS unique={exhaustedOnce.Count} onWatch={exhaustedOnce.Count(s => s.Company.Watch != null)} resting={exhausted.Count}");
        }

        private static IEnumerator MarchLoad(PrototypeBootstrap v, WorkerController[] army)
        {
            var movers = army.Select(w => w.GetComponent<WorkerMovement>()).ToArray();
            var window = new Window();
            Time.timeScale = 1;
            window.Begin(v.Life.Elapsed);
            int arrived = 0;
            double nearComplete = 0;
            double seconds;
            do
            {
                yield return null;
                seconds = window.Sample();
                arrived = 0;
                foreach (var w in army) if (Skirmish.Ready(w)) arrived++;
                if (nearComplete == 0 && arrived >= army.Length * .99) nearComplete = seconds;
            } while (seconds < 30);
            window.Report("march", v.Life.Elapsed, $"ready={arrived} to99ms={(int)(nearComplete*1000)} routes={movers.Sum(m => m.RoutesPlanned)} blocked={movers.Count(m => m.Unreachable)}");
            if (arrived < army.Length * .99 || movers.Any(m => m.Unreachable))
                throw new InvalidOperationException("Incomplete march");
        }

        // Assign one stationary target per archer. Exercise real sight, ammunition,
        // attack cooldowns, pooled projectiles and impacts without melee interference.
        private static IEnumerator VolleyLoad(PrototypeBootstrap v, WorkerController[] army)
        {
            var troops = new ForeignRaid.Soldier[army.Length];
            for (int i = 0; i < army.Length; i++)
            {
                var w = army[i];
                w.BenchmarkBow();
                var mover = w.GetComponent<WorkerMovement>();
                if (!Lane(mover, w.CombatCell, out var end)) throw new InvalidOperationException("No firing lane");
                troops[i] = new ForeignRaid.Soldier { health = 90, position = mover.FieldCellCenter(end) };
            }
            var raid = new ForeignRaid(v, new ForeignCity(1234, 1, 0),
                new ForeignRaid.Column { origin = 1, troops = troops, remaining = 150 });
            Time.timeScale = 1;
            yield return new WaitForSeconds(1);
            var window = new Window();
            window.Begin(v.Life.Elapsed);
            const int perWave = 500;
            var ready = new List<int>(perWave);
            int waves = 0, impacts = 0;
            double firstRelease = 0, maxRepeat = 0;
            double seconds;
            do
            {
                yield return null;
                seconds = window.Sample();
                for (int i = 0; i < troops.Length; i++)
                    impacts += troops[i].volley.Advance(Time.deltaTime);
                if (waves >= WorkerController.QuiverSize) continue;
                ready.Clear();
                // Terrain can change while the quivers empty. Use a reserve when
                // a previously clear lane closes or its occupant leaves the post.
                for (int i = 0; i < army.Length && ready.Count < perWave; i++)
                {
                    var w = army[i];
                    if (w.AttackDelay > 0 || !w.Bow || w.Arrows == 0 || !Skirmish.Ready(w)) continue;
                    var target = troops[i].mover;
                    float distance = (troops[i].position - (Vector2)w.transform.position).sqrMagnitude;
                    if (distance <= w.Reach * w.Reach || distance > BattlePositions.Radius * BattlePositions.Radius) continue;
                    if (ArcherVolley.ClearShot(v, target, w.CombatCell, target.CurrentGroundCell)) ready.Add(i);
                }
                if (ready.Count < perWave) continue;
                long begin = Stopwatch.GetTimestamp();
                foreach (int i in ready)
                {
                    var t = troops[i];
                    t.volley.Fire(v, army[i], t.mover, t.position - (Vector2)army[i].transform.position, t.health);
                    if (t.volley.shots.Count != 1)
                        throw new InvalidOperationException($"Missing arrow {i} wave {waves}");
                }
                double release = (Stopwatch.GetTimestamp() - begin) * 1000d / Stopwatch.Frequency;
                if (waves == 0) firstRelease = release;
                else maxRepeat = Math.Max(maxRepeat, release);
                waves++;
            } while (seconds < 23 && impacts < perWave * WorkerController.QuiverSize * 12);
            int shot = army.Length * WorkerController.QuiverSize - army.Sum(w => w.Arrows);
            window.Report("volleys", v.Life.Elapsed, FormattableString.Invariant($"waves={waves} arrows={shot} damage={impacts} first={firstRelease:F3} maxRepeat={maxRepeat:F3}"));
            raid.Clear();
            if (waves != WorkerController.QuiverSize || shot != perWave * waves || impacts != shot * 12)
                throw new InvalidOperationException("Incomplete volleys");
        }

        private static IEnumerator EnduranceLoad(PrototypeBootstrap v, WorkerController[] army, Vector2[] posts)
        {
            var troops = v.Commerce.BenchmarkFront(posts, army.Length);
            Time.timeScale = 1;
            yield return new WaitForSeconds(1);
            var window = new Window();
            for (int part = 1; part <= 4; part++)
            {
                int damage = 0;
                window.Begin(v.Life.Elapsed);
                double seconds;
                do
                {
                    yield return null;
                    seconds = window.Sample();
                    foreach (var w in army) w.BenchmarkHeal();
                    foreach (var t in troops)
                    {
                        damage += 90 - t.health;
                        t.health = 90;
                    }
                    var city = v.Commerce.City(0);
                    city.Breach(city.FortHealth - city.FortStrength);
                } while (seconds < 30);
                window.Report("endurance", v.Life.Elapsed, $"part={part} hour={v.Life.Hour:F1} damage={damage} ready={army.Count(Skirmish.Ready)} enemies={v.Commerce.Raid?.Count} deaths={v.Life.Deaths} managed={GC.GetTotalMemory(false)}");
                if (damage == 0 || army.Count(Skirmish.Ready) < army.Length * .95 || v.Commerce.Raid?.Count != troops.Length || v.Life.Deaths != 0)
                    throw new InvalidOperationException("Battle ended early");
            }
            CheckPositions(v, posts);
        }
    }
}
#endif
