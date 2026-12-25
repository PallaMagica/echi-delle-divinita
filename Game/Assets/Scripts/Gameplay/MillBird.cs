using UnityEngine;

namespace Echi.Gameplay
{
    // One visitor per mill. Only its own sprite moves, never the stationary sails.
    internal sealed class MillBird
    {
        private enum State { Waiting, Landing, Perched, Leaving }
        // Roof pixels relative to the building pivot, one safe perch for each rotor pose.
        private static readonly Vector2Int[] Perches =
        {
            new(0, 8), new(0, 8), new(0, 8), new(1, 7), new(4, 5), new(4, 5),
            new(4, 5), new(-4, 6), new(-3, 7), new(-1, 8), new(-1, 8), new(-1, 8)
        };
        private static Sprite[] frames;
        private readonly SpriteRenderer bird;
        private State state;
        private float elapsed;
        private float delay = 5f;
        private int visits;
        private int side;
        private Vector2 perch, departure;

        internal MillBird(SpriteRenderer mill)
        {
            if (frames == null || frames[0] == null)
            {
                var sheet = Resources.Load<Texture2D>("mill_bird");
                frames = new Sprite[6];
                for (int i = 0; i < frames.Length; i++)
                    frames[i] = Sprite.Create(sheet, new Rect(i * 8, 0, 8, 8),
                        new Vector2(.5f, 0), 16, 0, SpriteMeshType.FullRect);
            }
            bird = new GameObject("Mill bird").AddComponent<SpriteRenderer>();
            bird.transform.SetParent(mill.transform, false);
            bird.sortingLayerID = mill.sortingLayerID;
            bird.sortingOrder = mill.sortingOrder + 1;
            var properties = new MaterialPropertyBlock();
            properties.SetTexture("_MainTex", frames[0].texture);
            bird.SetPropertyBlock(properties);
            bird.enabled = false;
        }

        internal void Advance(float seconds, bool working, int angle)
        {
            if (seconds <= 0) return;
            if (state == State.Waiting)
            {
                elapsed = working ? 0 : elapsed + seconds;
                if (elapsed < delay) return;
                elapsed = 0;
                state = State.Landing;
                perch = Perches[angle];
                side = perch.x < 0 ? -1 : 1;
                bird.enabled = true;
            }

            // Start from the current position even if work interrupts the approach.
            if ((working && state != State.Leaving) || (state == State.Perched && elapsed >= 6f))
            {
                departure = (Vector2)bird.transform.localPosition * 16;
                state = State.Leaving;
                elapsed = 0;
            }
            elapsed += seconds;
            if (state == State.Landing && elapsed >= 1.2f)
            {
                elapsed -= 1.2f;
                state = State.Perched;
            }
            if (state == State.Perched)
            {
                var lookBack = elapsed >= 1.4f && elapsed < 3.6f;
                var pose = elapsed < .22f || (elapsed > 4.2f && elapsed < 4.55f) ? 2 :
                    lookBack || elapsed > 5.3f ? 1 : 0;
                // Keep the feet on the same roof pixel when turning.
                bool left = (side > 0) != lookBack;
                Draw(pose, perch + (left ? Vector2.right : Vector2.zero), left, 1);
                return;
            }

            bool leaving = state == State.Leaving;
            var t = Mathf.Clamp01(elapsed / (leaving ? .9f : 1.2f));
            if (leaving && t >= 1)
            {
                bird.enabled = false;
                state = State.Waiting;
                elapsed = 0;
                delay = 14 + (++visits * 7) % 13;
                return;
            }
            // Climb clear of the sails before gaining horizontal speed.
            var flight = leaving ? t : 1 - t;
            var position = (leaving ? departure : perch) +
                new Vector2(side * 28 * flight * flight, 20 * flight);
            int wing = (int)(elapsed * 14) % 4;
            Draw(wing == 3 ? 4 : 3 + wing, position, leaving ? side < 0 : side > 0,
                Mathf.Clamp01((1 - flight) * 5));
        }

        private void Draw(int pose, Vector2 position, bool left, float opacity)
        {
            bird.sprite = frames[pose];
            bird.flipX = left;
            bird.transform.localPosition = (Vector2)Vector2Int.RoundToInt(position) / 16;
            bird.color = new Color(1, 1, 1, opacity);
        }
    }
}
