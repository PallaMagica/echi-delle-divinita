using System;
using UnityEngine;

namespace Echi.Gameplay
{
    // Foreign towns simulate their population in aggregate. Only mobilized troops need paths.
    public sealed class ForeignRaid
    {
        internal const int SpecialistInterval = 3;
        private const int Quiver = 4;
        internal enum Role { Regular, ShieldBearer, Breaker, CentaurArcher }
        private static Role Specialist(int city) => city switch
        {
            0 => Role.ShieldBearer, 1 => Role.Breaker, _ => Role.CentaurArcher
        };

        [Serializable]
        internal sealed class Soldier
        {
            public Vector2 position;
            public int health;
            public Role role;
            public int arrows;
            public Vector2 aim, launch;
            public float flight;
            internal bool Bow => arrows > 0 && !charge.moving;
            [NonSerialized] internal bool showingBow;
            internal int Breach(int city) => role == Role.Breaker ? 40 : city == 1 ? 20 : 12;
            public float delay, cooldown;
            public CavalryRun charge;
            public ArcherVolley volley = new();
            [NonSerialized] internal WorkerMovement mover;
            [NonSerialized] internal SpriteRenderer body, spear;
            [NonSerialized] internal float hit, thrust;
            [NonSerialized] internal int frame, facing;
            [NonSerialized] internal bool wounded, left;
            [NonSerialized] internal float swing;
        }

        [Serializable]
        internal sealed class Column
        {
            public int origin;
            public float remaining;
            public Soldier[] troops;
        }

        private readonly PrototypeBootstrap village;
        internal readonly Column Data;
        public ForeignCity City { get; }
        public int Count { get; private set; }
        public int Specialists
        {
            get
            {
                int count = 0;
                foreach (var w in Data.troops) if (w.health > 0 && w.role != Role.Regular) count++;
                return count;
            }
        }
        internal string Composition => $"{City.SpecialistName} · {Specialists}" +
            (City.Id == 2 ? $" · Frecce rimaste {Arrows}" : "");
        public int Arrows
        {
            get
            {
                int total = 0;
                foreach (var w in Data.troops) if (w.health > 0) total += w.arrows;
                return total;
            }
        }
        public Vector2 Position => Array.Find(Data.troops, w => w.health > 0).position;
        public int Health => Vitality(City.Id);
        private static int Vitality(int id) => id == 1 ? 90 : id == 2 ? 55 : 65;
        private const float Duration = 150;
        private float Speed => City.Id == 1 ? 1.15f : City.Id == 2 ? 2.1f : 1.5f;

        internal static bool Valid(Column column, int city, int limit)
        {
            if (column.origin != city || !(column.remaining > 0 && column.remaining <= Duration) ||
                column.troops == null || column.troops.Length < 2 || column.troops.Length > limit) return false;
            bool alive = false;
            for (int i = 0; i < column.troops.Length; i++)
            {
                var w = column.troops[i];
                // Older saves have regular soldiers even in specialist slots.
                if (w == null || w.role != Role.Regular && (w.role != Specialist(city) || (i + 1) % SpecialistInterval != 0) ||
                    w.arrows is < 0 or > Quiver || !(w.flight >= 0 && w.flight <= ArcherVolley.Flight) ||
                    w.role != Role.CentaurArcher && (w.arrows != 0 || w.flight != 0) ||
                    w.flight > 0 && (w.arrows == Quiver || !float.IsFinite(w.aim.x) || !float.IsFinite(w.aim.y) ||
                        !float.IsFinite(w.launch.x) || !float.IsFinite(w.launch.y)) ||
                    !w.charge.Valid(w.position) || w.charge.moving && (city != 2 || w.arrows > 0) || w.volley?.Valid() == false || w.health < 0 || w.health > Vitality(city) ||
                    !(w.delay >= 0 && w.delay <= 7 && w.cooldown >= 0 && w.cooldown <= 2) ||
                    !float.IsFinite(w.position.x) || !float.IsFinite(w.position.y)) return false;
                alive |= w.health > 0;
            }
            return alive;
        }

        internal static Column Muster(ForeignCity city, Vector2 start)
        {
            var troops = new Soldier[city.Strength];
            for (int i = 0; i < troops.Length; i++)
            {
                var role = (i + 1) % SpecialistInterval == 0 ? Specialist(city.Id) : Role.Regular;
                troops[i] = new Soldier { position = start, health = Vitality(city.Id), delay = i * 1.1f,
                    cooldown = 1.5f, role = role, arrows = role == Role.CentaurArcher ? Quiver : 0 };
            }
            return new Column { origin = city.Id, remaining = Duration, troops = troops };
        }

        internal ForeignRaid(PrototypeBootstrap owner, ForeignCity city, Column column)
        {
            village = owner;
            City = city;
            Data = column;
            foreach (var w in column.troops)
            {
                if (w.flight > 0) ShowArrow(w);
                if (w.health == 0) continue;
                Count++;
                var actor = new GameObject("Incursore · " + city.PeopleName);
                actor.transform.position = w.position;
                w.mover = actor.AddComponent<WorkerMovement>();
                w.mover.Bind(village.Terrain, village.Jobs);
                w.mover.Attacker = true;
                w.volley ??= new ArcherVolley();
                w.volley.Restore(village.Forts, actor.transform);
                w.body = new GameObject("Soldato").AddComponent<SpriteRenderer>();
                w.body.transform.SetParent(actor.transform, false);
                w.body.sortingOrder = 36;
                w.spear = new GameObject("Lancia").AddComponent<SpriteRenderer>();
                w.spear.transform.SetParent(w.body.transform, false);
                w.spear.sortingOrder = 37;
                Equip(w);
                Pose(w, false);
                actor.SetActive(w.delay <= 0);
            }
        }

        private static void Equip(Soldier w, bool melee = false)
        {
            w.showingBow = w.Bow && !melee;
            string item = w.role switch
            {
                Role.ShieldBearer => "port_shield",
                Role.Breaker => "breach_hammer",
                Role.CentaurArcher when w.showingBow => "bow",
                _ => "copper_spear"
            };
            w.spear.gameObject.name = item;
            w.spear.sprite = Resources.Load<Sprite>("Buildings/" + item);
        }

        private void Pose(Soldier w, bool walking)
        {
            // Keep the animation clock continuous without rewriting unchanged renderers.
            int frame = (walking ? 4 : 0) + (int)(Time.time * (walking ? 6 : 2)) % 4;
            if (w.facing == 0 || frame != w.frame)
            {
                w.body.sprite = City.Person(frame);
                w.frame = frame;
            }
            bool wounded = Time.time < w.hit;
            if (wounded != w.wounded)
            {
                w.body.color = wounded ? new Color(1, .35f, .3f) : Color.white;
                w.wounded = wounded;
            }
            int side = w.left ? -1 : 1;
            float thrust = w.charge.moving ? .85f : Skirmish.Swing(w.thrust);
            if (side == w.facing && thrust == w.swing) return;
            if (side != w.facing)
            {
                w.body.flipX = w.spear.flipX = w.left;
                w.facing = side;
            }
            w.swing = thrust;
            w.spear.transform.localPosition = new Vector3(side * (.31f + thrust * .24f), .48f);
            w.spear.transform.localRotation = Quaternion.Euler(0, 0, -side * (12 + thrust * 68));
        }

        internal void Clear()
        {
            foreach (var w in Data.troops)
                if (w.mover != null) UnityEngine.Object.Destroy(w.mover.gameObject);
        }

        // Every deployed company can intercept. Patrols, civilians and resting soldiers stay out.
        private WorkerController Defend(Soldier w)
        {
            if (village.Jobs.Workers.Count < 2) return null;
            WorkerController nearest = null;
            float best = BattlePositions.Radius * BattlePositions.Radius;
            foreach (var entry in village.Front.Near(w.position))
            {
                Vector2 delta = w.position - entry.Position;
                float distance = delta.sqrMagnitude;
                if (distance > BattlePositions.Radius * BattlePositions.Radius) continue;
                // A previous attacker can have killed this soldier during the same tick.
                var defender = entry.Soldier;
                if (defender.Company == null) continue;
                defender.Company.DefendingRaid();
                if (distance < best)
                {
                    nearest = defender;
                    best = distance;
                }
                // Recovering soldiers remain targets, but cannot strike, fire or start a charge.
                if (defender.AttackDelay > 0) continue;
                if (defender.Bow) w.volley.Fire(village, defender, w.mover, delta, w.health);
                if (!defender.Company.ChargeEnabled && distance > defender.Reach * defender.Reach) continue;
                int damage = Skirmish.Counter(defender, delta, w.mover);
                if (damage == 0) continue;
                w.hit = Time.time + .18f;
                if (w.charge.moving && Skirmish.Braced(defender, w.position))
                {
                    w.charge.Stop();
                    damage += defender.EffectiveDamage(12);
                }
                w.health = Mathf.Max(0, w.health - Mathf.Max(1, damage - Armor(w)));
                if (w.health == 0) return null;
            }
            return nearest;
        }

        private int Armor(Soldier w)
        {
            if (City.Id != 0) return 0;
            foreach (var ally in Data.troops)
                if (ally.role == Role.ShieldBearer && ally.health > 0 && ally.delay <= 0 &&
                    (ally.position - w.position).sqrMagnitude <= 2.25f * 2.25f) return 3;
            return 0;
        }

        private void ShowArrow(Soldier w) =>
            village.Forts.Bolt(w.launch, w.aim + Vector2.up * .45f, remaining: w.flight);

        // A defender who moves away before impact can dodge the arrow.
        private void ResolveArrow(Soldier w, float dt)
        {
            w.flight = Mathf.Max(0, w.flight - dt);
            if (w.flight > 0 || village.Jobs.Workers.Count < 2) return;
            foreach (var entry in village.Front.Near(w.aim))
            {
                if (entry.Soldier.Company == null || (entry.Position - w.aim).sqrMagnitude > .25f) continue;
                if (Skirmish.Hit(entry.Soldier, 12)) village.Life.Fallen(entry.Soldier);
                break;
            }
        }

        internal void Shoot(Soldier w, Vector2 origin)
        {
            w.hit = Time.time + .2f;
            w.health = Mathf.Max(0, w.health - 14 + Armor(w));
            village.Forts.Bolt(origin, w.position + Vector2.up * .45f);
            if (w.health > 0) return;
            UnityEngine.Object.Destroy(w.mover.gameObject);
            Count--;
        }

        internal void Advance(float dt)
        {
            Data.remaining -= dt;
            if (Data.remaining <= 0) { village.Commerce.FinishRaid("Incursori in ritirata"); return; }
            if (City.Id == 2)
                foreach (var shooter in Data.troops)
                    if (shooter.flight > 0) ResolveArrow(shooter, dt);
            village.Forts.Defend(this, dt);
            if (Count == 0) { village.Commerce.FinishRaid("Incursione respinta"); return; }
            Vector2 depot = village.Jobs.SharedStorage.transform.position;
            foreach (var w in Data.troops)
            {
                if (w.health == 0) continue;
                if (w.delay > 0)
                {
                    w.delay = Mathf.Max(0, w.delay - dt);
                    if (w.delay == 0) w.mover.gameObject.SetActive(true);
                    continue;
                }
                if (w.charge.cooldown > 0) w.charge.cooldown = Mathf.Max(0, w.charge.cooldown - dt);
                int impact = w.volley.Advance(dt, w.volley.shots.Count == 0 ? 0 : Armor(w));
                if (impact > 0)
                {
                    w.hit = Time.time + .18f;
                    w.health = Mathf.Max(0, w.health - impact);
                }
                var target = w.health == 0 ? null : Defend(w);
                if (w.health == 0)
                {
                    UnityEngine.Object.Destroy(w.mover.gameObject);
                    if (--Count == 0) { village.Commerce.FinishRaid("Incursione respinta"); return; }
                    continue;
                }
                Vector2 goal = target == null ? depot : target.transform.position;
                w.left = goal.x < w.position.x;
                bool melee = target != null && (goal - w.position).sqrMagnitude <= 1.1f &&
                    Skirmish.Adjacent(w.mover.CurrentGroundCell, target.CombatCell);
                if (w.showingBow != (w.Bow && !melee)) Equip(w, melee);
                if (!melee)
                {
                    if (w.Bow && target != null && (goal - w.position).sqrMagnitude >= 4 &&
                        ArcherVolley.ClearShot(village, w.mover, w.mover.CurrentGroundCell, target.CombatCell))
                    {
                        if ((w.cooldown -= dt) <= 0)
                        {
                            w.arrows--;
                            w.launch = w.position + Vector2.up * .5f;
                            w.aim = goal;
                            w.flight = ArcherVolley.Flight;
                            w.cooldown = 2;
                            ShowArrow(w);
                            if (!w.Bow) Equip(w);
                        }
                        Pose(w, false);
                        continue;
                    }
                    if (City.Id == 2 && target != null && !w.charge.moving && !w.Bow)
                        w.charge.Start(w.mover, goal - w.position);
                    if (w.charge.moving)
                    {
                        if (target != null && w.charge.Advance(w.mover, 4.2f * dt))
                        {
                            w.position = w.mover.transform.position;
                            Pose(w, true);
                            continue;
                        }
                        w.charge.Stop();
                    }
                    bool arrived = w.mover.MoveTo(goal, Speed);
                    w.position = w.mover.transform.position;
                    if (w.mover.Barrier is { } fort)
                    {
                        if ((w.cooldown -= dt) <= 0)
                        {
                            w.cooldown = 2;
                            w.thrust = Time.time + .35f;
                            village.Forts.Damage(fort, w.Breach(City.Id));
                        }
                        Pose(w, false);
                        continue;
                    }
                    if (target == null && arrived) { village.Commerce.FinishRaid("Deposito raggiunto", true); return; }
                    if (w.mover.Unreachable) { village.Commerce.FinishRaid("Passaggio bloccato"); return; }
                }
                else if (w.charge.moving || (w.cooldown -= dt) <= 0)
                {
                    w.thrust = Time.time + .35f;
                    w.cooldown = 2;
                    int power = City.Id == 1 ? 20 : 16;
                    if (w.charge.Impact(w.position, goal - w.position) && !Skirmish.Braced(target, w.position))
                        power += 14;
                    w.charge.Stop();
                    if (Skirmish.Hit(target, power)) village.Life.Fallen(target);
                }
                Pose(w, !melee);
            }
        }
    }

    public sealed partial class VillageCommerce
    {
        public ForeignRaid Raid { get; private set; }

        private void Launch(Contact contact)
        {
            var city = contact.city;
            Raid = new ForeignRaid(village, city, city.Mobilize(CityCenter(city.Id)));
            village.GetComponent<VillageMessenger>()?.Report("Incursione da " + city.Name,
                $"{Raid.Count} soldati in marcia verso il deposito. {Raid.Composition}.",
                Raid.Position, true);
        }

        internal void FinishRaid(string reason, bool loot = false)
        {
            int amount = loot ? Math.Min(Raid.Count, Available(TradeItem.Wood)) : 0;
            if (amount > 0)
            {
                if (Stock.TryConsume(amount, "raid")) Raid.City.ReceiveLoot(amount);
                else amount = 0;
            }
            string result = loot ? $"Legname perso · {amount}." : $"Incursori sconfitti · {Raid.Data.troops.Length - Raid.Count}.";
            village.GetComponent<VillageMessenger>()?.Report(reason,
                $"{Raid.City.Name} · {result}", village.Jobs.SharedStorage.transform.position, false);
            foreach (var group in village.Jobs.Companies)
                group.RaidEnded(Raid.Count == 0, amount > 0);
            Raid.Clear();
            Raid = null;
        }
    }
}
