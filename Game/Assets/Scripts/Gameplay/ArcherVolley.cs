using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    // Flights belong to their target, so impact survives a save or the shooter's death.
    [System.Serializable]
    internal sealed class ArcherVolley
    {
        [System.Serializable]
        internal struct Arrow
        {
            public Vector2 origin;
            public float remaining;
            public int damage;
        }

        public List<Arrow> shots = new();
        internal const float Flight = .36f;

        internal bool Valid()
        {
            if (shots == null) return true;
            foreach (var shot in shots)
                if (!(shot.remaining > 0 && shot.remaining <= Flight) || shot.damage is < 7 or > 18 ||
                    !float.IsFinite(shot.origin.x) || !float.IsFinite(shot.origin.y)) return false;
            return true;
        }

        internal void Restore(Fortifications forts, Transform target)
        {
            shots ??= new List<Arrow>();
            foreach (var shot in shots)
                forts.Bolt(shot.origin, target.position, target, shot.remaining);
        }

        internal int Advance(float dt, int armor = 0)
        {
            int damage = 0;
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var shot = shots[i];
                shot.remaining -= dt;
                if (shot.remaining > 0) shots[i] = shot;
                else
                {
                    damage += Mathf.Max(1, shot.damage - armor);
                    shots.RemoveAt(i);
                }
            }
            return damage;
        }

        internal static bool ClearShot(PrototypeBootstrap village, WorkerMovement mover, Vector3Int start, Vector3Int end)
        {
            var span = end - start;
            int steps = Mathf.Max(Mathf.Abs(span.x), Mathf.Abs(span.y));
            for (int i = 1; i < steps; i++)
            {
                var cell = start + Vector3Int.RoundToInt((Vector3)span * ((float)i / steps));
                if (!mover.CanStand(cell) || village.Forts.Blocks(cell)) return false;
            }
            return true;
        }

        internal void Fire(PrototypeBootstrap village, WorkerController shooter, WorkerMovement target, Vector2 delta, int health)
        {
            if (!shooter.Bow || shooter.Arrows == 0 || shooter.AttackDelay > 0 || shooter.Company.Specialty != Infantry.Archers ||
                delta.sqrMagnitude <= shooter.Reach * shooter.Reach || delta.sqrMagnitude > BattlePositions.Radius * BattlePositions.Radius) return;
            foreach (var shot in shots)
                if ((health -= shot.damage) <= 0) return;

            // Check intervening terrain, not allied ranks. Hostile movers ignore walls when pathfinding.
            var start = shooter.Company.Target(shooter.CompanySeat);
            var end = target.CurrentGroundCell;
            if (!ClearShot(village, target, start, end)) return;
            var origin = (Vector2)shooter.transform.position + Vector2.up * .5f;
            shooter.LooseArrow(delta.x);
            shots.Add(new Arrow { origin = origin, remaining = Flight, damage = shooter.EffectiveDamage(12 + 3 * shooter.TrainingLevel) });
            village.Forts.Bolt(origin, target.transform.position, target.transform, Flight);
        }
    }
}
