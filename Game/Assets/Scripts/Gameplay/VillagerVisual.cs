using System;
using UnityEngine;

namespace Echi.Gameplay
{
    /// <summary>Plays the imported Aseprite frames according to actual world movement.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class VillagerVisual : MonoBehaviour
    {
        private const string ResourcePath = "Villager/";
        private static Sprite[] idleFrames;
        private static Sprite[] leftFrames;
        private static Sprite[] rightFrames;
        private static bool loaded;
        private SpriteRenderer spriteRenderer;
        private Vector3 previousPosition;
        private float animationTime;
        private bool facingRight = true;

        public bool HasArtwork { get { return idleFrames != null && idleFrames.Length > 0; } }

        private void Awake()
        {
            if (!loaded)
            {
                idleFrames = LoadFrames("villager_male_idle");
                leftFrames = LoadFrames("villager_male_walk_left");
                rightFrames = LoadFrames("villager_male_walk_right");
                loaded = true;
                if (idleFrames.Length == 0 || leftFrames.Length == 0 || rightFrames.Length == 0)
                    Debug.LogWarning("Villager Aseprite frames missing from Characters/Resources/Villager. Check Unity import.");
            }
            spriteRenderer = GetComponent<SpriteRenderer>();
            previousPosition = transform.position;
            if (HasArtwork)
            {
                spriteRenderer.color = Color.white;
                spriteRenderer.sprite = idleFrames[0];
            }
        }

        public void Initialize(int villagerIndex)
        {
            // An irrational step spreads villagers evenly across the idle cycle.
            // The clock keeps running through state changes, so they do not line up
            // again each time they stop walking.
            animationTime = Mathf.Repeat(villagerIndex * .61803398875f, 1f) * 1.2f;
            if (HasArtwork)
                spriteRenderer.sprite = idleFrames[Mathf.FloorToInt(animationTime / .4f) % idleFrames.Length];
        }

        private void LateUpdate()
        {
            if (!HasArtwork) return;
            var displacement = transform.position - previousPosition;
            previousPosition = transform.position;
            var moving = displacement.sqrMagnitude > .000001f;
            if (displacement.x > .0001f) facingRight = true;
            else if (displacement.x < -.0001f) facingRight = false;

            var frames = moving ? (facingRight ? rightFrames : leftFrames) : idleFrames;
            if (frames == null || frames.Length == 0) frames = idleFrames;
            // Native Aseprite timing: 400 ms idle, 100 ms walking.
            animationTime += Time.deltaTime;
            var secondsPerFrame = moving ? .1f : .4f;
            var frameIndex = Mathf.FloorToInt(animationTime / secondsPerFrame) % frames.Length;
            spriteRenderer.sprite = frames[frameIndex];
        }

        private static Sprite[] LoadFrames(string assetName)
        {
            var frames = Resources.LoadAll<Sprite>(ResourcePath + assetName);
            Array.Sort(frames, (a, b) => FrameNumber(a.name).CompareTo(FrameNumber(b.name)));
            return frames;
        }

        private static int FrameNumber(string name)
        {
            var separator = name.LastIndexOf('_');
            return separator >= 0 && int.TryParse(name.Substring(separator + 1), out var number)
                ? number : 0;
        }
    }
}
