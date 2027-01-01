using System;
using UnityEngine;

namespace Echi.Gameplay
{
    // Foreign towns simulate their population in aggregate. Only mobilized troops need paths.
    public sealed class ForeignRaid
    {
        [Serializable]
        internal sealed class Soldier
        {
            public Vector2 position;
            public int health;
            public float delay, cooldown;
            public CavalryRun charge;
            public ArcherVolley volley = new();
            [NonSerialized] internal WorkerMovement mover;
            [NonSerialized] internal SpriteRenderer body, spear;
            [NonSerialized] internal float hit, thrust;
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
        public Vector2 Position => Array.Find(Data.troops, w => w.health > 0).position;
        public int Health => Vitality(City.Id);
        private static int Vitality(int id) => id == 1 ? 90 : id == 2 ? 55 : 65;
        private const float Duration = 150;
        private float Speed => City.Id == 1 ? 1.15f : City.Id == 2 ? 2.1f : 1.5f;

        internal static bool Valid(Column column, int city)
        {
            if (column.origin != city || !(column.remaining > 0 && column.remaining <= Duration) ||
                column.troops == null || column.troops.Length is < 2 or > 4) return false;
            bool alive = false;
            foreach (var w in column.troops)
            {
                if (w == null || !w.charge.Valid(w.position) || w.charge.moving && city != 2 || w.volley?.Valid() == false || w.health < 0 || w.health > Vitality(city) ||
                    !(w.delay >= 0 && w.delay <= 4 && w.cooldown >= 0 && w.cooldown <= 2) ||
                    !float.IsFinite(w.position.x) || !float.IsFinite(w.position.y)) return false;
                alive |= w.health > 0;
            }
            return alive;
        }

        internal static Column Muster(ForeignCity city, Vector2 start)
        {
            var troops = new Soldier[city.Strength];
            for (int i = 0; i < troops.Length; i++)
                troops[i] = new Soldier { position = start, health = Vitality(city.Id), delay = i * 1.1f, cooldown = 1.5f };
            return new Column { origin = city.Id, remaining = Duration, troops = troops };
        }

        internal ForeignRaid(PrototypeBootstrap owner, ForeignCity city, Column column)
        {
            village = owner;
            City = city;
            Data = column;
            foreach (var w in column.troops)
            {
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
                w.spear.sprite = Resources.Load<Sprite>("Buildings/copper_spear");
                Pose(w, false);
                actor.SetActive(w.delay <= 0);
            }
        }

        private void Pose(Soldier w, bool walking)
        {
            w.body.sprite = City.Person((walking ? 4 : 0) + (int)(Time.time * (walking ? 6 : 2)) % 4);
            w.body.color = Time.time < w.hit ? new Color(1, .35f, .3f) : Color.white;
            int side = w.body.flipX ? -1 : 1;
            float thrust = w.charge.moving ? .85f : Skirmish.Swing(w.thrust);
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
                if (distance < best)
                {
                    nearest = defender;
                    best = distance;
                }
                w.volley.Fire(village, defender, w.mover, delta, w.health);
                int damage = Skirmish.Counter(defender, delta, w.mover);
                if (damage == 0) continue;
                w.hit = Time.time + .18f;
                if (w.charge.moving && Skirmish.Braced(defender, w.position))
                {
                    w.charge.Stop();
                    damage += 12;
                }
                w.health = Mathf.Max(0, w.health - damage);
                if (w.health == 0) return null;
            }
            return nearest;
        }

        internal void Shoot(Soldier w, Vector2 origin)
        {
            w.hit = Time.time + .2f;
            w.health = Mathf.Max(0, w.health - 14);
            village.Forts.Bolt(origin, w.position + Vector2.up * .45f);
            if (w.health > 0) return;
            UnityEngine.Object.Destroy(w.mover.gameObject);
            Count--;
        }

        internal void Advance(float dt)
        {
            Data.remaining -= dt;
            if (Data.remaining <= 0) { village.Commerce.FinishRaid("Incursori in ritirata"); return; }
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
                int impact = w.volley.Advance(dt);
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
                w.body.flipX = goal.x < w.position.x;
                bool melee = target != null && (goal - w.position).sqrMagnitude <= 1.1f &&
                    Skirmish.Adjacent(w.mover.CurrentGroundCell, target.CombatCell);
                if (!melee)
                {
                    if (City.Id == 2 && target != null && !w.charge.moving)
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
                            village.Forts.Damage(fort, City.Id == 1 ? 20 : 12);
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
            city.Mobilize();
            Raid = new ForeignRaid(village, city, ForeignRaid.Muster(city, CityCenter(city.Id)));
            village.GetComponent<VillageMessenger>()?.Report("Incursione da " + city.Name,
                $"{Raid.Count} soldati in marcia verso il deposito. Schiera una compagnia lungo il percorso.",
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
            Raid.Clear();
            Raid = null;
        }
    }
}
