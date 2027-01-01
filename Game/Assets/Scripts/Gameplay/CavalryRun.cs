using UnityEngine;

namespace Echi.Gameplay
{
    // One straight run towards the enemy's position at launch. No homing or path detours.
    [System.Serializable]
    internal struct CavalryRun
    {
        public Vector2 origin, goal;
        public float cooldown;
        public bool moving;

        internal bool Valid(Vector2 position) => cooldown >= 0 && cooldown <= 6 &&
            (!moving || cooldown == 0 && (goal - origin).sqrMagnitude is >= 9 and <= 25 &&
            (position - origin).sqrMagnitude <= 25.01f);

        internal void Start(WorkerMovement mover, Vector2 delta)
        {
            if (moving || cooldown > 0 || delta.sqrMagnitude is < 9 or > 25) return;
            Vector2 start = mover.transform.position;
            if (!mover.ClearLane(start + delta)) return;
            origin = start;
            goal = start + delta;
            moving = true;
            mover.ClearRoute();
        }

        internal bool Advance(WorkerMovement mover, float distance)
        {
            Vector2 position = mover.transform.position;
            if (Vector2.Distance(position, goal) < .05f) return false;
            var next = Vector2.MoveTowards(position, goal, distance);
            if (!mover.ClearLane(next)) return false;
            mover.transform.position = next;
            return true;
        }

        internal bool Impact(Vector2 position, Vector2 delta)
        {
            var run = position - origin;
            return moving && run.sqrMagnitude >= 2.25f && Vector2.Dot(run, delta) >= 0;
        }

        internal void Stop()
        {
            if (moving) cooldown = 6;
            moving = false;
        }
    }
}
