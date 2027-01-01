using System.Linq;
using UnityEngine;

namespace Echi.Gameplay
{
    // One voluntary interception at a time. Only the company holding the ground is exposed.
    public sealed class Skirmish
    {
        [System.Serializable]
        internal sealed class Encounter
        {
            public Vector2 position;
            public int health, losses;
            public ArcherVolley volley = new();
            public float cooldown, remaining;
            public bool Valid => volley?.Valid() != false && health > 0 && health <= MaxHealth && (uint)losses < MilitaryCompany.Capacity &&
                cooldown >= 0 && cooldown <= Interval && remaining > 0 && remaining <= Duration &&
                float.IsFinite(position.x) && float.IsFinite(position.y);
        }

        public const int MaxHealth = 120;
        private const float Interval = 2f, Duration = 60f;
        private readonly PrototypeBootstrap village;
        private Encounter state;
        private WorkerMovement enemy;
        private SpriteRenderer sprite;
        private float hitUntil, attackUntil;
        public MilitaryCompany Company { get; private set; }
        public int EnemyHealth => state?.health ?? 0;
        internal Vector2 Position => state.position;

        internal Skirmish(PrototypeBootstrap village) => this.village = village;

        internal static bool Ready(WorkerController w) => w != null && !w.Routine.ShouldRest &&
            !w.Routine.Resting && w.ActiveTrade == w.Company.Role;

        public bool Intercept(MilitaryCompany group)
        {
            if (Company != null || village.Commerce.Raid != null || village.Commerce.SiegeActive || group == null || group.Order != CompanyOrder.Hold || group.NeedsRecovery ||
                village.Jobs.Workers.Count < 2 || !village.Jobs.Companies.Contains(group)) return false;
            for (int i = 0; i < MilitaryCompany.Capacity; i++)
            {
                var soldier = group.Member(i);
                if (!Ready(soldier)) continue;
                var mover = soldier.GetComponent<WorkerMovement>();
                var origin = group.Target(i);
                for (int j = 0; j < 4; j++)
                {
                    var cell = origin + Directions[(group.Turns + j) % 4] * 4;
                    if (village.Forts.At(cell)?.health > 0 || !soldier.CanStand(cell) || !mover.CanMarch(cell, origin)) continue;
                    bool occupied = false;
                    for (int k = 0; k < MilitaryCompany.Capacity; k++)
                        if (group.Member(k) != null && group.Target(k) == cell) occupied = true;
                    if (occupied) continue;
                    Begin(group, new Encounter { position = mover.FieldCellCenter(cell), health = MaxHealth,
                        cooldown = Interval, remaining = Duration });
                    return true;
                }
            }
            return false;
        }

        private static readonly Vector3Int[] Directions =
            { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };

        internal void Begin(MilitaryCompany group, Encounter saved)
        {
            Company = group;
            group.Battle = this;
            state = saved;
            hitUntil = attackUntil = 0;
            var actor = new GameObject("Predone");
            actor.transform.position = state.position;
            enemy = actor.AddComponent<WorkerMovement>();
            enemy.Bind(village.Terrain, village.Jobs);
            enemy.Attacker = true;
            state.volley ??= new ArcherVolley();
            state.volley.Restore(village.Forts, actor.transform);
            sprite = new GameObject("Bandito").AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(actor.transform, false);
            sprite.sprite = Resources.Load<Sprite>("Buildings/raider");
            sprite.sortingOrder = 36;
        }

        internal Encounter Capture() => state;

        private void Victory()
        {
            Company.WonBattle();
            End("Predone sconfitto");
        }

        internal void End(string result)
        {
            // The automatic retreat has its own urgent report.
            if (!Company.Rallying)
                village.GetComponent<VillageMessenger>()?.Report(result,
                    $"{Company.Name} · Caduti {state.losses}.", state.position, false);
            Object.Destroy(enemy.gameObject);
            Company.Battle = null;
            Company = null;
            state = null;
        }

        internal static bool Adjacent(Vector3Int a, Vector3Int b) =>
            Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) <= 1;

        internal void Advance(float dt)
        {
            if (Company == null || Time.timeScale == 0 || dt <= 0) return;
            state.remaining -= dt;
            if (state.remaining <= 0 || village.Jobs.Workers.Count < 2)
            {
                End("Il predone si allontana");
                return;
            }
            int impact = state.volley.Advance(dt);
            if (impact > 0)
            {
                state.health -= impact;
                hitUntil = Time.time + .18f;
                if (state.health <= 0) { Victory(); return; }
            }
            WorkerController target = null;
            float nearest = float.MaxValue;
            var cell = enemy.CurrentGroundCell;
            for (int i = 0; i < MilitaryCompany.Capacity; i++)
            {
                var soldier = Company.Member(i);
                if (!Ready(soldier)) continue;
                var delta = state.position - (Vector2)soldier.transform.position;
                float distance = delta.sqrMagnitude;
                if (distance < nearest)
                {
                    nearest = distance;
                    target = soldier;
                }
                state.volley.Fire(village, soldier, enemy, delta, state.health);
                int damage = Counter(soldier, delta, enemy);
                if (damage == 0) continue;
                state.health -= damage;
                hitUntil = Time.time + .18f;
                if (state.health <= 0)
                {
                    Victory();
                    return;
                }
            }
            if (target == null)
            {
                End("Contatto perduto");
                return;
            }

            var goal = target.CombatCell;
            sprite.flipX = target.transform.position.x < state.position.x;
            bool walking = nearest > 1.1f || !Adjacent(cell, goal);
            if (walking)
            {
                enemy.MoveTo(enemy.FieldCellCenter(goal), 1.6f);
                state.position = enemy.transform.position;
                if (enemy.Barrier is { } fort)
                {
                    walking = false;
                    if ((state.cooldown -= dt) <= 0)
                    {
                        attackUntil = Time.time + .35f;
                        state.cooldown = Interval;
                        village.Forts.Damage(fort, 12);
                    }
                }
                if (enemy.Unreachable) { End("Il predone si ritira"); return; }
            }
            else if ((state.cooldown -= dt) <= 0)
            {
                attackUntil = Time.time + .35f;
                state.cooldown = Interval;
                if (Hit(target, 17))
                {
                    state.losses++;
                    village.Life.Fallen(target);
                    if (Company == null) return;
                }
            }
            float swing = Swing(attackUntil);
            sprite.transform.localPosition = new Vector3((sprite.flipX ? -1 : 1) * swing * .24f,
                walking ? .05f * Mathf.Abs(Mathf.Sin(Time.time * 10)) : 0);
            sprite.transform.localRotation = Quaternion.Euler(0, 0, (sprite.flipX ? 1 : -1) * swing * 24);
            sprite.color = Time.time < hitUntil ? new Color(1, .35f, .3f) : Color.white;
        }

        internal static float Swing(float until)
        {
            float remaining = until - Time.time;
            return remaining <= 0 ? 0 : Mathf.Sin(Mathf.PI * remaining / .35f);
        }

        internal static int Counter(WorkerController soldier, Vector2 delta, WorkerMovement enemy)
        {
            soldier.TryCharge(delta);
            float range = soldier.Charging ? 1.25f : soldier.Reach;
            if (delta.sqrMagnitude > range * range || soldier.AttackDelay > 0 ||
                !ClearStrike(enemy, soldier.CombatCell, enemy.CurrentGroundCell)) return 0;
            soldier.Strike(delta.x);
            return soldier.StrikeDamage + soldier.ResolveCharge(delta);
        }

        internal static bool Braced(WorkerController target, Vector2 attacker)
        {
            var group = target.Company;
            if (!target.Deployed || group.Specialty != Infantry.Spearmen || target.Spear == ToolMetal.None ||
                group.Shape is not (Formation.Line or Formation.ShieldWall)) return false;
            var incoming = attacker - (Vector2)target.transform.position;
            return Vector2.Dot(incoming.normalized, (Vector2)(Vector3)Directions[group.Turns]) >= .707f;
        }

        internal static bool Hit(WorkerController target, int power)
        {
            var company = target.Company;
            int damage = power - target.Protection;
            if (target.Deployed && company.Shape == Formation.ShieldWall && Supported(company, company.Target(target.CompanySeat), target))
                damage -= 3;
            return target.Wound(Mathf.Max(1, damage));
        }

        private static bool ClearStrike(WorkerMovement enemy, Vector3Int from, Vector3Int to)
        {
            if (Adjacent(from, to)) return true;
            var delta = to - from;
            if (Mathf.Abs(delta.x) + Mathf.Abs(delta.y) != 2) return false;
            // Spears can reach over a rank, but never through scenery or across water.
            if (delta.x == 0 || delta.y == 0) return enemy.CanStand(from + new Vector3Int(delta.x / 2, delta.y / 2));
            return enemy.CanStand(from + new Vector3Int(delta.x, 0)) && enemy.CanStand(from + new Vector3Int(0, delta.y));
        }

        private static bool Supported(MilitaryCompany company, Vector3Int goal, WorkerController target)
        {
            for (int i = 0; i < MilitaryCompany.Capacity; i++)
            {
                var ally = company.Member(i);
                if (ally != target && Ready(ally) && Adjacent(goal, company.Target(i))) return true;
            }
            return false;
        }
    }
}
