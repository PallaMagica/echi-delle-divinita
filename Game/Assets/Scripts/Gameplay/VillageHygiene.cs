using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using B = Echi.Gameplay.VillageBuilding;
using Point = Echi.Gameplay.VillageHygieneNetwork.Point;
using Resident = Echi.Gameplay.VillageHygieneNetwork.Resident;
using Task = Echi.Gameplay.VillageHygieneMaintenance.Task;
using static Echi.Gameplay.VillageHygieneNetwork;

namespace Echi.Gameplay
{
    public sealed partial class VillageHygiene
    {
        [Serializable]
        private sealed class Wait
        {
            public int id, water, sanitation;
            [NonSerialized] public Vector3Int door;
        }

        [Serializable]
        private sealed class Link { public int fountain, well; }

        [Serializable]
        private sealed class State
        {
            public int version;
            public List<Link> links = new List<Link>();
            public List<Wait> people = new List<Wait>();
            public VillageHygieneMaintenance maintenance = new VillageHygieneMaintenance();
        }

        private readonly PrototypeBootstrap village;
        private readonly InfiniteBiomeWorld world;
        private State data = new State { version = 1 };
        private VillageHygieneMaintenance Crew => data.maintenance;
        private IReadOnlyList<ConstructionSite> Sites => village.Jobs.Constructions;
        private readonly List<Point> points = new List<Point>();
        private readonly HashSet<Vector3Int> blocked = new HashSet<Vector3Int>();
        private readonly Dictionary<Vector3Int, bool> passable = new Dictionary<Vector3Int, bool>();
        private readonly List<Task> occupied = new List<Task>();
        private readonly Dictionary<B, Task> workshops = new Dictionary<B, Task>();
        private VillageHygieneNetwork water, sanitation;
        public double CleaningSeconds => Crew.cleaning;
        public double RepairSeconds => Crew.repairs;
        public int WaterUsers => water?.Count ?? 0;
        public int SanitationUsers => sanitation?.Count ?? 0;
        private double refresh;
        private int siteCount;
        private int terrainRevision;
        private readonly List<(bool prepared, bool complete)> siteStates = new();
        private readonly List<(Task task, bool closed)> latrines = new();

        private bool NetworkChanged()
        {
            if (terrainRevision != (world == null ? 0 : world.PlacementRevision) ||
                siteStates.Count != Sites.Count) return true;
            for (int i = 0; i < Sites.Count; i++)
                if (siteStates[i] != (Sites[i].IsPrepared, Sites[i].IsComplete)) return true;
            foreach (var (task, closed) in latrines)
                if (task.Closed != closed) return true;
            return false;
        }

        private int[] homes = Array.Empty<int>();

        private bool Moved()
        {
            if (homes.Length != village.Residents.Count) return true;
            for (int i = 0; i < homes.Length; i++)
            {
                var r = village.Residents[i].Routine;
                if (r == null || homes[i] != r.HouseNumber || data.people[i].id != r.EconomyId) return true;
            }
            return false;
        }

        public VillageHygiene(PrototypeBootstrap village)
        {
            this.village = village;
            if (village != null) world = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>();
        }

        private Vector3Int Cell(Vector3 position) => world != null ? world.GroundTilemap.WorldToCell(position) :
            Vector3Int.FloorToInt(position);

        // The first road cell survives a save even when Plan.EntranceCell is absent.
        private Vector3Int Door(ConstructionSite site) => site.Plan?.PathCells?.Count > 0
            ? site.Plan.PathCells[0] : Cell(site.transform.position) + Vector3Int.down;

        private bool Open(Vector3Int cell)
        {
            if (blocked.Contains(cell)) return false;
            if (world == null) return true;
            if (!passable.TryGetValue(cell, out bool ok))
                passable[cell] = ok = world.IsWalkableCell(cell) &&
                    (world.DecorationTilemap == null || !world.DecorationTilemap.HasTile(cell));
            return ok;
        }

        private VillageHygieneNetwork Allocate(bool toilets, Point? extra = null)
        {
            var services = points.Where(p => (p.kind == B.Latrine) == toilets);
            if (extra.HasValue) services = services.Append(extra.Value);
            // The future entrance is cleared during site preparation.
            bool Walkable(Vector3Int cell) => (extra.HasValue && cell == extra.Value.door) || Open(cell);
            return new VillageHygieneNetwork(services, data.people.Select(p => new Resident
                { id = p.id, door = p.door, wait = toilets ? p.sanitation : p.water }), Walkable);
        }

        private void Ensure()
        {
            if (refresh <= 0 || siteCount != Sites.Count || data.people.Count != village.Residents.Count)
                Rebuild();
        }

        private void Rebuild()
        {
            refresh = 2;
            siteCount = Sites.Count;
            terrainRevision = world == null ? 0 : world.PlacementRevision;
            siteStates.Clear();
            latrines.Clear();
            blocked.Clear();
            passable.Clear();
            points.Clear();
            occupied.Clear();
            workshops.Clear();
            if (world != null)
                foreach (var tree in world.HarvestableTrees)
                    if (tree != null) blocked.Add(Cell(tree.transform.position));
            for (int i = 0; i < Sites.Count; i++)
            {
                var site = Sites[i];
                siteStates.Add((site.IsPrepared, site.IsComplete));
                if (site.IsPrepared) blocked.Add(Cell(site.transform.position));
                if (!site.IsComplete) continue;
                int id = i + 1;
                var door = Door(site);
                if (site.Kind == B.Latrine)
                {
                    var latrine = Crew.Register(door, id);
                    latrines.Add((latrine, latrine.Closed));
                    if (latrine.Closed) continue;
                }
                else if (site.Kind != B.Well && site.Kind != B.Fountain)
                {
                    if (site.Kind != B.House) workshops[site.Kind] = Crew.Register(door);
                    continue;
                }
                points.Add(new Point { id = id, kind = site.Kind, door = door });
            }
            var previous = data.people.ToDictionary(p => p.id);
            data.people.Clear();
            if (homes.Length != village.Residents.Count) homes = new int[village.Residents.Count];
            foreach (var worker in village.Residents)
            {
                var r = worker.Routine;
                if (r == null) continue;
                if (!previous.TryGetValue(r.EconomyId, out var p)) p = new Wait { id = r.EconomyId };
                p.door = r.HouseNumber > 0 ? Door(village.Houses[r.HouseNumber - 1]) : Cell(village.VillageCenter);
                if (r.HouseNumber > 0) occupied.Add(Crew.Register(p.door));
                homes[data.people.Count] = r.HouseNumber;
                data.people.Add(p);
            }
            for (int i = 0; i < points.Count; i++)
            {
                var point = points[i];
                if (point.kind != B.Fountain) continue;
                var link = data.links.Find(l => l.fountain == point.id);
                if (link == null)
                {
                    int well = BestSource(point, out _);
                    if (well == 0) continue;
                    data.links.Add(link = new Link { fountain = point.id, well = well });
                }
                point.source = link.well;
                points[i] = point;
            }
            water = Allocate(false);
            sanitation = Allocate(true);
            previews.Clear();
        }

        private int BestSource(Point point, out VillageHygieneNetwork best)
        {
            best = null;
            int id = 0;
            foreach (var well in points)
            {
                if (well.kind != B.Well) continue;
                point.source = well.id;
                var test = Allocate(false, point);
                if (best != null && (test.Count < best.Count ||
                    (test.Count == best.Count && test.Used(well.id) >= best.Used(id)))) continue;
                best = test;
                id = well.id;
            }
            return id;
        }

        internal void Advance(double elapsed, double seconds)
        {
            if (seconds <= 0) return;
            if (data.people.Count == village.Residents.Count && Moved()) refresh = 0;
            Ensure();
            const int day = VillageLife.DaySeconds;
            while (seconds > 0)
            {
                double untilDawn = day - elapsed % day;
                double step = Math.Min(seconds, untilDawn);
                // One second of sweeping per occupant per day, two per full workshop day.
                foreach (var task in occupied) task.work += step / day;
                Crew.Advance(step);
                foreach (var task in Crew.tasks)
                {
                    if (!task.active) continue;
                    bool available = false;
                    foreach (var worker in village.Residents)
                        if (worker.Routine.EconomyId == task.worker)
                        {
                            available = village.Jobs.TradeOf(worker) == Trade.Caretaker && !worker.Routine.ShouldRest;
                            break;
                        }
                    if (!available) task.worker = 0;
                }
                refresh -= step;
                // Keep the regular two-second check. Only rerun both flow solvers
                // for changed inputs. Moves, dawn and explicit edits still force Ensure.
                if (refresh <= 0 && !NetworkChanged()) refresh = 2;
                if (step == untilDawn)
                {
                    int newWater = 0, newToilets = 0;
                    foreach (var p in data.people)
                    {
                        p.water = water.Service(p.id) == 0 ? p.water + 1 : 0;
                        p.sanitation = sanitation.Service(p.id) == 0 ? p.sanitation + 1 : 0;
                        if (p.water == 1) newWater++;
                        if (p.sanitation == 1) newToilets++;
                    }
                    if (newWater + newToilets > 0)
                        village.GetComponent<VillageMessenger>()?.Report("Richieste di igiene",
                            $"Nuove richieste · acqua {newWater}, latrine {newToilets}. Controlla distanze e posti in Abitanti → Igiene.",
                            village.VillageCenter, false);
                    refresh = 0;
                }
                elapsed += step;
                seconds -= step;
                Ensure();
            }
        }

        internal void Activity(B kind, float seconds)
        {
            if (seconds <= 0) return;
            Ensure();
            if (workshops.TryGetValue(kind, out var t)) t.work += seconds * 2.0 / VillageLife.DaySeconds;
        }

        internal Vector3? Destination(int worker)
        {
            var task = Crew.Select(worker);
            if (task == null) return null;
            return world != null ? world.GroundTilemap.GetCellCenterWorld(task.cell) :
                (Vector3)task.cell + new Vector3(.5f, .5f);
        }

        internal void Travel(float seconds) => Crew.travel += Math.Max(0, seconds);
        internal void Maintain(int worker, float seconds)
        {
            if (Crew.Work(seconds, worker)) refresh = 0;
        }

        public string ExportJson() => JsonUtility.ToJson(data);
        public static bool IsValid(string json) => Decode(json) != null;

        internal static bool ValidSites(string json, VillageSnapshot.Site[] sites)
        {
            var state = Decode(json);
            if (state == null || sites == null) return false;
            bool Is(int id, B kind) => id > 0 && id <= sites.Length && sites[id - 1]?.kind == kind &&
                sites[id - 1].state == ConstructionState.Complete;
            return state.links.All(l => Is(l.fountain, B.Fountain) && Is(l.well, B.Well)) &&
                state.maintenance.tasks.All(t => t.latrine == 0 || Is(t.latrine, B.Latrine));
        }

        private static State Decode(string json)
        {
            if (string.IsNullOrEmpty(json)) return new State { version = 1 };
            try
            {
                var state = JsonUtility.FromJson<State>(json);
                if (state == null || state.version != 1 || state.people == null || state.links == null ||
                    state.maintenance == null || !state.maintenance.Valid()) return null;
                var ids = new HashSet<int>();
                foreach (var p in state.people)
                    if (p == null || p.id <= 0 || !ids.Add(p.id) || p.water < 0 || p.sanitation < 0 ||
                        p.water == int.MaxValue || p.sanitation == int.MaxValue) return null;
                ids.Clear();
                foreach (var l in state.links)
                    if (l == null || l.fountain <= 0 || l.well <= 0 || !ids.Add(l.fountain)) return null;
                return state.links.Any(l => ids.Contains(l.well)) ? null : state;
            }
            catch (ArgumentException) { return null; }
        }

        public bool TryRestore(string json)
        {
            var state = Decode(json);
            if (state == null) return false;
            if (village != null && village.Jobs != null)
            {
                bool Is(int id, B kind) => id <= Sites.Count && Sites[id - 1].Kind == kind && Sites[id - 1].IsComplete;
                if (state.links.Any(l => !Is(l.fountain, B.Fountain) || !Is(l.well, B.Well)) ||
                    state.maintenance.tasks.Any(t => t.latrine > 0 && !Is(t.latrine, B.Latrine))) return false;
            }
            data = state;
            refresh = 0;
            return true;
        }
    }
}
