using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public enum FortKind { Wall, Gate, Tower }

    public sealed class Fortifications
    {
        [System.Serializable]
        public sealed class Section
        {
            public FortKind kind;
            public Vector3Int cell;
            public int health;
            public float work, cooldown;
            [System.NonSerialized] internal SpriteRenderer art;
            [System.NonSerialized] internal WorkerController builder;
            [System.NonSerialized] internal float retry;
            [System.NonSerialized] internal Vector2? approach;
            public int Capacity => kind == FortKind.Wall ? 120 : kind == FortKind.Gate ? 80 : 100;
            public string Status => work > 0 ? $"Cantiere · {Mathf.CeilToInt(work)} s" :
                health > 0 ? $"{health}/{Capacity} PV" : "Breccia";
        }

        internal static readonly string[] Names = { "Mura", "Porta", "Torre" };
        internal static readonly string[] Art = { "curtain_wall", "gatehouse", "watchtower" };
        internal static readonly int[] Wood = { 1, 3, 4 }, Stone = { 2, 1, 5 };
        private readonly Dictionary<Vector3Int, Section> defenses = new();
        private readonly List<Section> towers = new();
        private readonly List<Section> projects = new();
        private readonly PrototypeBootstrap village;
        internal Fortifications(PrototypeBootstrap owner) => village = owner;
        public Section At(Vector3Int cell) => defenses.TryGetValue(cell, out var item) ? item : null;
        internal bool Blocks(Vector3Int cell) => defenses.Count > 0 && At(cell) is { health: > 0, kind: not FortKind.Gate };
        internal bool HasWork => projects.Count > 0;

        public bool CanPlace(Vector3Int cell, FortKind kind)
        {
            if ((uint)kind > 2 || cell.z != 0 || village.Development.Era < 2 || village.Terrain == null ||
                defenses.ContainsKey(cell) || !village.Exploration.Known(cell)) return false;
            var terrain = village.Terrain;
            Vector2 point = terrain.GroundTilemap.GetCellCenterWorld(cell);
            return (point - village.VillageCenter).sqrMagnitude <= 24 * 24 &&
                (point - village.VillageCenter).sqrMagnitude >= 4 &&
                (point - (Vector2)village.Jobs.SharedStorage.transform.position).sqrMagnitude >= 2 &&
                village.FortLot(cell, kind == FortKind.Gate) && terrain.IsWalkableCell(cell) &&
                !terrain.IsFarmlandCell(cell) && !terrain.DistrictCells.Contains(cell) &&
                !terrain.DecorationTilemap.HasTile(cell) && !terrain.HasTreeAt(cell);
        }

        public bool Order(Vector3Int cell, FortKind kind)
        {
            if (!CanPlace(cell, kind)) return false;
            var map = village.Terrain.GroundTilemap;
            var start = map.WorldToCell(village.Jobs.SharedStorage.transform.position);
            if (!WorkerMovement.TryFindPath(start, cell, next => next == start ||
                village.Terrain.IsWalkableCell(next) && !village.Jobs.BlocksMovement(next, map) &&
                !village.Terrain.HasTreeAt(next) && !village.Terrain.DistrictPlots.Contains(next) &&
                !village.Terrain.DecorationTilemap.HasTile(next), new List<Vector3Int>())) return false;
            if (!Pay(Wood[(int)kind], Stone[(int)kind])) return false;
            Add(new Section { cell = cell, kind = kind, work = kind == FortKind.Tower ? 12 : 6 });
            return true;
        }

        private bool Pay(int wood, int stone)
        {
            var stock = village.Resources;
            return stock.StoredWood >= wood && stock.StoredStone >= stone &&
                stock.TryConsume(wood, "defense") && stock.TryConsumeStone(stone, "defense");
        }

        public bool Repair(Vector3Int cell)
        {
            var item = At(cell);
            if (item == null || item.work > 0 || item.health == item.Capacity || !Pay(1, 1)) return false;
            item.work = 5;
            projects.Add(item);
            Paint(item);
            return true;
        }

        public bool Remove(Vector3Int cell)
        {
            if (!defenses.Remove(cell, out var item)) return false;
            village.SetFortLot(cell, false);
            if (item.kind == FortKind.Tower) towers.Remove(item);
            projects.Remove(item);
            Object.Destroy(item.art.gameObject);
            return true;
        }

        private void Add(Section item)
        {
            defenses.Add(item.cell, item);
            if (item.kind == FortKind.Tower) towers.Add(item);
            village.SetFortLot(item.cell, true);
            if (item.work > 0) projects.Add(item);
            item.art = new GameObject(Names[(int)item.kind]).AddComponent<SpriteRenderer>();
            item.art.sprite = Resources.Load<Sprite>("Buildings/" + Art[(int)item.kind]);
            item.art.sortingOrder = 32;
            item.art.transform.position = village.Terrain.GroundTilemap.GetCellCenterWorld(item.cell) - Vector3.up * .45f;
            Paint(item);
        }

        private static void Paint(Section item)
        {
            bool ruined = item.health == 0 && item.work == 0;
            item.art.transform.localScale = new Vector3(1, ruined ? .22f : 1, 1);
            item.art.color = item.work > 0 ? new Color(1, .85f, .5f, .55f) :
                Color.Lerp(new Color(.55f, .35f, .35f), Color.white, (float)item.health / item.Capacity);
        }

        internal bool Build(WorkerController worker, WorkerMovement mover, float speed, float dt)
        {
            foreach (var item in projects)
            {
                if (item.retry > Time.time || item.builder != null && item.builder != worker &&
                    village.Jobs.IsBuilder(item.builder) && !item.builder.Routine.ShouldRest) continue;
                if (item.builder != worker) item.approach = null;
                item.builder = worker;
                Vector2 site = mover.FieldCellCenter(item.cell);
                if ((site - (Vector2)worker.transform.position).sqrMagnitude > 1.1f)
                {
                    if (Blocks(item.cell))
                    {
                        if (!item.approach.HasValue)
                        {
                            if (!mover.TryGetConstructionApproach(site, out var adjacent)) { Defer(item); continue; }
                            item.approach = adjacent;
                        }
                        site = item.approach.Value;
                    }
                    mover.MoveTo(site, speed);
                    if (mover.Unreachable) { Defer(item); continue; }
                    return true;
                }
                worker.FortWork = site;
                item.work = Mathf.Max(0, item.work - dt);
                if (item.work == 0)
                {
                    projects.Remove(item);
                    item.builder = null;
                    item.health = item.Capacity;
                    Paint(item);
                }
                return true;
            }
            return false;
        }

        private static void Defer(Section item)
        {
            item.approach = null;
            item.retry = Time.time + 4;
            item.builder = null;
        }

        internal void Damage(Section item, int amount)
        {
            item.health = Mathf.Max(0, item.health - amount);
            Paint(item);
            if (item.health == 0)
                village.GetComponent<VillageMessenger>().Report("Breccia nelle difese",
                    "Gli incursori possono passare. Ordina una riparazione.", item.art.transform.position, true);
        }

        private sealed class Shot
        {
            internal SpriteRenderer art;
            internal Vector2 origin, delta;
            internal float progress, duration;
            internal Transform target;
        }
        private readonly List<Shot> arrows = new();
        private int flying;
        private Sprite arrowArt;

        internal void Bolt(Vector2 origin, Vector2 target, Transform follow = null, float remaining = 0)
        {
            if ((target - origin).sqrMagnitude < .01f) return;
            if (flying == arrows.Count)
            {
                var art = new GameObject("Dardo").AddComponent<SpriteRenderer>();
                if (arrowArt == null) arrowArt = Resources.Load<Sprite>("Buildings/arrow");
                art.sprite = arrowArt;
                art.sortingOrder = 39;
                art.transform.localScale = Vector3.one * .85f;
                arrows.Add(new Shot { art = art });
            }
            var shot = arrows[flying++];
            shot.origin = origin;
            shot.delta = target - origin;
            shot.target = follow;
            shot.duration = remaining > 0 ? ArcherVolley.Flight : .26f;
            shot.progress = remaining > 0 ? 1 - remaining / shot.duration : 0;
            shot.art.transform.position = origin;
            shot.art.transform.up = shot.delta;
            shot.art.enabled = true;
        }

        internal void Animate(float dt)
        {
            for (int i = flying - 1; i >= 0; i--)
            {
                var shot = arrows[i];
                shot.progress += dt / shot.duration;
                if (shot.target != null) shot.delta = (Vector2)shot.target.position + Vector2.up * .45f - shot.origin;
                if (shot.progress >= 1)
                {
                    shot.art.enabled = false;
                    arrows[i] = arrows[--flying];
                    arrows[flying] = shot;
                    continue;
                }
                float t = shot.progress;
                float arc = shot.target == null ? 1.6f : 3.2f;
                shot.art.transform.position = shot.origin + shot.delta * t + Vector2.up * (arc * t * (1 - t));
                shot.art.transform.up = shot.delta + Vector2.up * (arc * (1 - 2 * t));
            }
        }

        internal void Defend(ForeignRaid raid, float dt)
        {
            foreach (var item in towers)
            {
                if (item.health <= 0) continue;
                item.cooldown = Mathf.Max(0, item.cooldown - dt);
                if (item.cooldown > 0) continue;
                item.cooldown = .5f;
                Vector2 center = village.Terrain.GroundTilemap.GetCellCenterWorld(item.cell);
                if (!Staffed(center)) continue;
                ForeignRaid.Soldier target = null;
                float best = 36.01f;
                foreach (var enemy in raid.Data.troops)
                {
                    float d = (enemy.position - center).sqrMagnitude;
                    if (enemy.health <= 0 || enemy.delay > 0 || d >= best) continue;
                    target = enemy;
                    best = d;
                }
                if (target == null) continue;
                item.cooldown = 2;
                raid.Shoot(target, center + Vector2.up);
                if (raid.Count == 0) return;
            }
        }

        private bool Staffed(Vector2 center)
        {
            foreach (var entry in village.Front.Near(center))
                if ((entry.Position - center).sqrMagnitude <= 4.1f) return true;
            return false;
        }

        internal Section[] Capture() => new List<Section>(defenses.Values).ToArray();
        internal void Restore(Section[] saved)
        {
            if (saved != null) foreach (var item in saved) Add(item);
        }

        internal static bool Valid(VillageSnapshot data)
        {
            if (data.forts == null || data.forts.Length == 0) return true;
            if (data.era < 2) return false;
            var cells = new HashSet<Vector3Int>();
            foreach (var site in data.sites)
                if (site?.footprint != null) cells.UnionWith(site.footprint);
            foreach (var field in data.fields)
                if (field?.cells != null) cells.UnionWith(field.cells);
            foreach (var item in data.forts)
                if (item == null || (uint)item.kind > 2 || item.cell.z != 0 || !cells.Add(item.cell) ||
                    ((Vector2)(Vector3)item.cell - data.center).sqrMagnitude > 26 * 26 ||
                    (uint)item.health > item.Capacity || !(item.work >= 0 && item.work <= 12) ||
                    item.health == item.Capacity && item.work > 0 ||
                    !(item.cooldown >= 0 && item.cooldown <= 2)) return false;
            return true;
        }
    }

    public sealed partial class PrototypeBootstrap
    {
        public Fortifications Forts { get; private set; }
        internal bool FortLot(Vector3Int cell, bool gate) =>
            !reservedHouseCells.Contains(cell) && (gate || !reservedPathCells.Contains(cell));
        internal void SetFortLot(Vector3Int cell, bool occupied)
        {
            if (occupied) reservedHouseCells.Add(cell);
            else reservedHouseCells.Remove(cell);
        }
    }
}
