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
    // Disposable load fixture. The shipping game keeps the normal raid and save limits.
    public sealed partial class PopulationBenchmark
    {
        private static Vector2[] Deploy(PrototypeBootstrap village, int count, bool march = false, bool bows = false)
        {
            var jobs = village.Jobs;
            var map = village.Terrain.GroundTilemap;
            var origin = map.WorldToCell(village.VillageCenter);
            int staff = jobs.CaptureTrades().Length;
            for (int i = 0; i < count; i++)
                if (!village.DebugSpawnResident(village.VillageCenter) || !jobs.Recruit(Trade.Militia))
                    throw new InvalidOperationException("Could not recruit benchmark cohort");

            // Fill non-overlapping 4x2 formations, leaving vacancies on blocked cells.
            var mover = jobs.Workers[0].GetComponent<WorkerMovement>();
            var records = new List<MilitaryCompany.Record>();
            var positions = new List<Vector2>();
            var centers = from x in Enumerable.Range(-9, 19) from y in Enumerable.Range(-18, 37)
                let offset = new Vector3Int(x * 4, y * 2) orderby offset.sqrMagnitude select origin + offset;
            foreach (var center in centers)
            {
                var r = new MilitaryCompany.Record { role = Trade.Militia, number = records.Count + 1,
                    first = center, second = center, order = CompanyOrder.Hold, formation = Formation.ShieldWall,
                    infantry = bows ? Infantry.Archers : Infantry.Spearmen };
                int before = positions.Count;
                for (int i = 0; i < MilitaryCompany.Capacity && positions.Count < count; i++)
                {
                    var cell = center + MilitaryCompany.Offset(r.formation, i);
                    if (!mover.CanStand(cell) || village.Forts.At(cell) != null) continue;
                    if (march && positions.Count > 0 && !mover.CanMarch(map.WorldToCell(positions[0]), cell)) continue;
                    if (bows && !Lane(mover, cell, out _)) continue;
                    positions.Add(map.GetCellCenterWorld(cell));
                    r.seats[i] = staff + positions.Count;
                }
                if (positions.Count > before) records.Add(r);
                if (positions.Count == count) break;
            }
            if (positions.Count != count) throw new InvalidOperationException("Insufficient terrain");
            jobs.RestoreCompanies(records.ToArray());
            int n = 0;
            foreach (var group in jobs.Companies)
                for (int i = 0; i < MilitaryCompany.Capacity; i++)
                    if (group.Member(i) is WorkerController soldier) soldier.transform.position = positions[march ? 0 : n++];
            return positions.ToArray();
        }

        private static int Fortify(PrototypeBootstrap v, int count)
        {
            var origin = v.Terrain.GroundTilemap.WorldToCell(v.VillageCenter);
            v.Exploration.RevealDistrict((Vector2Int)origin, 24);
            var cells = from x in Enumerable.Range(-24, 49) from y in Enumerable.Range(-24, 49)
                let cell = origin + new Vector3Int(x, y)
                where v.Forts.CanPlace(cell, FortKind.Wall)
                orderby InfiniteBiomeWorld.Hash(cell.x, cell.y, 1234) select cell;
            var sites = cells.Take(count).Select((cell, i) => new Fortifications.Section
                { cell = cell, kind = i % 5 == 0 ? FortKind.Tower : FortKind.Wall, health = i % 5 == 0 ? 100 : 120 }).ToArray();
            v.Forts.Restore(sites);
            return sites.Length;
        }

        // Compare both membership and priority with a full scan, outside timed frames.
        private static void CheckPositions(PrototypeBootstrap village, Vector2[] posts)
        {
            var index = village.Front;
            index.Refresh(village.Jobs.Companies);
            var expected = new List<WorkerController>();
            foreach (var group in village.Jobs.Companies)
                for (int seat = 0; seat < MilitaryCompany.Capacity; seat++)
                    if (group.Order == CompanyOrder.Hold && Skirmish.Ready(group.Member(seat)))
                        expected.Add(group.Member(seat));
            if (expected.Count == 0) throw new InvalidOperationException("No ready soldiers");
            var offsets = new[] { Vector2.zero, Vector2.left * 4, Vector2.up * 4.99f, Vector2.right * 2 };
            foreach (var post in posts)
            foreach (var offset in offsets)
            {
                var point = post + offset;
                int next = 0;
                foreach (var entry in index.Near(point))
                {
                    if ((entry.Position - point).sqrMagnitude >= 25) continue;
                    while (next < expected.Count && ((Vector2)expected[next].transform.position - point).sqrMagnitude >= 25) next++;
                    if (next == expected.Count || entry.Soldier != expected[next++])
                        throw new InvalidOperationException("Unexpected target or changed priority");
                }
                for (; next < expected.Count; next++)
                    if (((Vector2)expected[next].transform.position - point).sqrMagnitude < 25)
                        throw new InvalidOperationException("Missing nearby target");
            }
            index.Refresh(null);
            if (posts.Any(p => index.Near(p).Count != 0)) throw new InvalidOperationException("Stale battlefield");
            Debug.Log($"MIL_INDEX_PASS ready={expected.Count} queries={posts.Length * offsets.Length}");
        }

        private IEnumerator MilitaryLoad()
        {
            distant = Array.Empty<ForeignCity>();
            var args = Environment.GetCommandLineArgs();
            if (args.Contains("-march") || args.Contains("-volleys") || args.Contains("-endurance") || args.Contains("-service"))
            {
                yield return FieldLoad(args);
                Application.Quit();
                yield break;
            }
            int seconds = Option("SECONDS", 5);
            foreach (var (count, enemies) in new[] { (64, 4), (256, 64), (512, 128), (500, 500) })
            {
                if (count != 64) SceneManager.LoadScene(0);
                yield return null;
                yield return null;
                Time.timeScale = 0;
                var v = FindFirstObjectByType<PrototypeBootstrap>();
                v.Population.SetArrivalsAllowed(false);
                v.GetComponent<VillageMessenger>().AutoPauseUrgent = false;
                int forts = Fortify(v, count == 64 ? 40 : 200);
                var posts = Deploy(v, count);
                var troops = v.Commerce.BenchmarkFront(posts, enemies);
                Time.timeScale = 1;
                yield return new WaitForSeconds(1);
                var samples = new List<double>(8192);
                var combat = new List<double>(8192);
                var timer = Stopwatch.StartNew();
                double previous = 0, start = v.Life.Elapsed;
                int gc = GC.CollectionCount(0), hits = 0, gateDamage = 0;
                renders = 0;
                while (previous < seconds)
                {
                    yield return null;
                    double now = timer.Elapsed.TotalSeconds;
                    samples.Add((now - previous) * 1000);
                    combat.Add(v.CombatMilliseconds);
                    previous = now;
                    // Keep the number of participants constant across the measured frames.
                    foreach (var w in troops)
                    {
                        hits += 90 - w.health;
                        w.health = 90;
                    }
                    var city = v.Commerce.City(0);
                    int damage = city.FortStrength - city.FortHealth;
                    city.Breach(-damage);
                    gateDamage += damage;
                }
                Time.timeScale = 0;
                // With one opponent per post, soldiers spend their attacks in melee before
                // the siege tick. Only the outnumbered raids leave attackers free for the gate.
                bool expectedSiege = enemies == count ? gateDamage == 0 : gateDamage > 0;
                if (v.Commerce.Raid?.Count != enemies || !v.Commerce.Besieged(0) || hits <= 0 ||
                    !expectedSiege || v.Life.Deaths != 0 || v.Life.Elapsed - start < seconds * .95)
                    throw new InvalidOperationException($"Incomplete combat sample {count} raid={v.Commerce.Raid?.Count} damage={hits} gate={gateDamage} deaths={v.Life.Deaths}");
                samples.Sort();
                combat.Sort();
                double P(List<double> values, double p) => values[(int)Math.Ceiling(values.Count * p) - 1];
                Debug.Log(FormattableString.Invariant($"MIL_RESULT soldiers={count} enemies={enemies} forts={forts} companies={v.Jobs.Companies.Count} fps={samples.Count/previous:F1} p50={P(samples,.5):F3} p95={P(samples,.95):F3} p99={P(samples,.99):F3} max={samples.Last():F3} combat50={P(combat,.5):F3} combat99={P(combat,.99):F3} sim={(v.Life.Elapsed-start)/previous:F3} gc={GC.CollectionCount(0)-gc} frames={samples.Count} paints={renders} damage={hits} gate={gateDamage}"));
                CheckPositions(v, posts);
            }
            Application.Quit();
        }
    }

    public sealed partial class VillageCommerce
    {
        internal ForeignRaid.Soldier[] BenchmarkFront(Vector2[] positions, int count)
        {
            var city = new ForeignCity(1234, 0, village.Life.Elapsed);
            var marker = new GameObject("Benchmark gate").AddComponent<SpriteRenderer>().transform;
            marker.position = positions[0];
            contacts[0] = new Contact { city = city, id = 0, site = new ExpeditionSite { marker = marker } };
            city.PlaceDistrict(marker, Vector2Int.zero, Array.Empty<Lot>());
            city.Record(DiplomaticAction.War, 0);
            city.SetSiege(true);
            var troops = new ForeignRaid.Soldier[count];
            for (int i = 0; i < count; i++)
                troops[i] = new ForeignRaid.Soldier { health = 90, cooldown = 2,
                    position = positions[(i + 1) * positions.Length / count - 1] + Vector2.right * .4f };
            Raid = new ForeignRaid(village, new ForeignCity(1234, 1, village.Life.Elapsed),
                new ForeignRaid.Column { origin = 1, troops = troops, remaining = 150 });
            return troops;
        }
    }
}
#endif
