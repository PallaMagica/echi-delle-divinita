using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>A small flame flicker; the approved stone ring and logs stay fixed.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class CampfireVisual : MonoBehaviour
    {
        private const float FrameSeconds = .2f;
        private SpriteRenderer artwork;
        private Sprite[] frames;
        private float elapsed;

        public void Initialize(Sprite original)
        {
            artwork = GetComponent<SpriteRenderer>();
            frames = new Sprite[4];
            frames[0] = original;
            for (var i = 1; i < frames.Length; i++)
                frames[i] = Resources.Load<Sprite>("Buildings/campfire_idle_" + i);
            foreach (var frame in frames)
            {
                if (frame != null) continue;
                Debug.LogError("Missing campfire idle sprite", this);
                enabled = false;
                artwork.sprite = original;
                return;
            }
            elapsed = 0f;
            artwork.sprite = original;
            enabled = true;
        }

        private void Update() => Advance(Time.deltaTime);

        private void Advance(float seconds)
        {
            if (frames == null || seconds <= 0f) return;
            elapsed = Mathf.Repeat(elapsed + seconds, FrameSeconds * frames.Length);
            artwork.sprite = frames[Mathf.Min(frames.Length - 1, (int)(elapsed / FrameSeconds))];
        }
    }
}
