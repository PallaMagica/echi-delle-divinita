using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public enum VillagerActivity { Idle, Walk, ChopWood, GatherPebbles, MineStone, GatherFood, PrepareField, SowField, HarvestField }

    /// <summary>Plays PNG animation frames from actual movement and active work, not the assigned job.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class VillagerVisual : MonoBehaviour
    {
        private static Dictionary<VillagerActivity, Sprite[]> clips;
        private static Dictionary<VillagerActivity, Sprite[]> eraClips;
        private static Dictionary<VillagerActivity, Sprite[]> farmerClips;
        private static readonly Dictionary<(string stage, bool era, bool walk), Sprite[]> ageClips = new();
        private static readonly float[] IdleFrameDurations = { .45f, .35f, .30f, .35f, .25f, .70f };
        private const float IdleLoopSeconds = 2.4f;
        private SpriteRenderer spriteRenderer;
        private SpriteRenderer impact;
        private static Sprite[,] impactFrames;
        private WorkerController worker;
        private VillageDevelopment development;
        private Vector3 previousPosition;
        private float animationTime;
        private float idleOffset;
        private bool facingRight = true;
        public VillagerActivity Activity { get; private set; }
        public bool HasArtwork => clips != null && clips[VillagerActivity.Idle].Length > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() { clips = null; eraClips = null; farmerClips = null; ageClips.Clear(); }

        private void Awake()
        {
            if (clips == null)
            {
                var walk = LoadFrames("walk", 0, 4);
                clips = new Dictionary<VillagerActivity, Sprite[]>
                {
                    { VillagerActivity.Idle, LoadFrames("idle", 0, 6) },
                    { VillagerActivity.Walk, walk },
                    { VillagerActivity.ChopWood, LoadFrames("wood", 0, 4) },
                    { VillagerActivity.GatherPebbles, LoadFrames("stone", 0, 2) },
                    { VillagerActivity.MineStone, LoadFrames("stone", 2, 2) },
                    { VillagerActivity.GatherFood, LoadFrames("food", 0, 4) }
                };
                eraClips = new Dictionary<VillagerActivity, Sprite[]>
                {
                    { VillagerActivity.Idle, LoadFrames("era_idle", 0, 6, true) },
                    { VillagerActivity.Walk, LoadFrames("era_walk", 0, 4, true) },
                    { VillagerActivity.ChopWood, LoadFrames("era_wood", 0, 4, true) },
                    { VillagerActivity.GatherPebbles, LoadFrames("era_stone", 0, 2, true) },
                    { VillagerActivity.MineStone, LoadFrames("era_stone", 2, 2, true) },
                    { VillagerActivity.GatherFood, LoadFrames("era_food", 0, 4, true) }
                };
                farmerClips = new Dictionary<VillagerActivity, Sprite[]>
                {
                    { VillagerActivity.Idle, LoadFrames("farmer_idle", 0, 6, true) },
                    { VillagerActivity.Walk, LoadFrames("farmer_walk", 0, 4, true) },
                    { VillagerActivity.PrepareField, LoadFrames("farmer_prepare", 0, 4, true) },
                    { VillagerActivity.SowField, LoadFrames("farmer_sow", 0, 4, true) },
                    { VillagerActivity.HarvestField, LoadFrames("farmer_harvest", 0, 4, true) }
                };
            }
            spriteRenderer = GetComponent<SpriteRenderer>();
            previousPosition = transform.position;
            if (HasArtwork)
            {
                spriteRenderer.color = Color.white;
                spriteRenderer.sprite = clips[VillagerActivity.Idle][0];
            }
        }

        public void Initialize(int villagerIndex)
        {
            idleOffset = Mathf.Repeat(villagerIndex * .61803398875f, 1f) * IdleLoopSeconds;
            animationTime = idleOffset;
        }

        private void LateUpdate()
        {
            if (!HasArtwork || Time.deltaTime <= 0f) return;
            if (worker == null) worker = GetComponent<WorkerController>();
            var displacement = transform.position - previousPosition;
            previousPosition = transform.position;
            var moving = displacement.sqrMagnitude > .000001f;
            if (displacement.x > .0001f) facingRight = true;
            else if (displacement.x < -.0001f) facingRight = false;
            var work = worker == null || !worker.isActiveAndEnabled ? VillagerActivity.Idle : worker.VisualWork;
            var nextActivity = moving ? VillagerActivity.Walk : work;
            if (!moving && work != VillagerActivity.Idle && worker.VisualWorkTarget.HasValue)
            {
                var dx = worker.VisualWorkTarget.Value.x - transform.position.x;
                if (Mathf.Abs(dx) > .05f) facingRight = dx > 0f;
            }
            if (nextActivity != Activity)
            {
                Activity = nextActivity;
                animationTime = Activity == VillagerActivity.Idle ? idleOffset : 0f;
            }
            animationTime += Time.deltaTime;
            RenderFrame();
        }

        // Loading a village leaves time paused. Apply the saved age before the first simulation tick.
        internal void RefreshAppearance()
        {
            worker = GetComponent<WorkerController>();
            previousPosition = transform.position;
            Activity = VillagerActivity.Idle;
            animationTime = idleOffset;
            RenderFrame();
        }

        private static string Stage(int age)
        {
            if (age < 5) return "toddler";
            if (age < 12) return "child";
            if (age < 18) return "teen";
            return age >= ResidentRoutine.RetirementAge ? "elder" : null;
        }

        private static Sprite[] AgeFrames(string stage, bool era, bool walk)
        {
            var key = (stage, era, walk);
            if (!ageClips.TryGetValue(key, out var frames))
            {
                var name = (era ? "era_" : "") + stage + (walk ? "_walk" : "_idle");
                frames = LoadFrames(name, 0, walk ? 4 : 6);
                ageClips.Add(key, frames);
            }
            return frames;
        }

        private void RenderFrame()
        {
            if (development == null) development = FindFirstObjectByType<VillageDevelopment>();
            var farmer = worker != null && worker.IsFarmer;
            var era = development != null && development.Era >= 2;
            var routine = worker == null ? null : worker.Routine;
            var stage = routine == null ? null : Stage(routine.Age);
            var frames = stage != null && (Activity == VillagerActivity.Idle || Activity == VillagerActivity.Walk)
                ? AgeFrames(stage, era, Activity == VillagerActivity.Walk) : ResolveFrames(Activity, farmer, era);
            if (frames.Length == 0) frames = clips[VillagerActivity.Idle];
            var secondsPerFrame = Activity != VillagerActivity.Walk ? .2f :
                stage == "elder" ? .18f : stage == "child" || stage == "toddler" ? .105f : .12f;
            var index = Activity == VillagerActivity.Idle ? IdleFrameIndex(animationTime) :
                Mathf.FloorToInt(animationTime / secondsPerFrame) % frames.Length;
            spriteRenderer.flipX = !facingRight;
            spriteRenderer.sprite = frames[index];
            RenderImpact(index, secondsPerFrame);
        }

        private void RenderImpact(int index, float frameSeconds)
        {
            // The axe, pick and hoe all make contact on the second pose.
            var row = Activity switch
            {
                VillagerActivity.ChopWood => 0,
                VillagerActivity.MineStone => 1,
                VillagerActivity.PrepareField => 2,
                _ => -1
            };
            if (row < 0 || index != 1 || !spriteRenderer.enabled)
            {
                if (impact != null) impact.enabled = false;
                return;
            }

            if (impact == null)
            {
                impact = new GameObject("Work impact").AddComponent<SpriteRenderer>();
                impact.transform.SetParent(transform, false);
                impact.sortingLayerID = spriteRenderer.sortingLayerID;
                impact.sortingOrder = spriteRenderer.sortingOrder + 1;
            }
            // Subdivide the current pose so pause, speed changes and interruptions follow the tool.
            var phase = Mathf.Repeat(animationTime / frameSeconds, 1f);
            impact.enabled = true;
            impact.flipX = spriteRenderer.flipX;
            impact.sprite = ImpactFrame(row, Mathf.FloorToInt(phase * 4));
        }

        private static Sprite ImpactFrame(int row, int column)
        {
            if (impactFrames == null || impactFrames[0, 0] == null)
            {
                var sheet = Resources.Load<Texture2D>("work_impacts");
                impactFrames = new Sprite[3, 4];
                // Each cell extends past the tool, keeping the villager's (8, 1) foot pivot.
                for (var y = 0; y < 3; y++)
                for (var x = 0; x < 4; x++)
                    impactFrames[y, x] = Sprite.Create(sheet, new Rect(x * 24, (2 - y) * 12, 24, 12),
                        new Vector2(8f / 24, 1f / 12), 16, 0, SpriteMeshType.FullRect);
            }
            return impactFrames[row, column];
        }

        private static int IdleFrameIndex(float time)
        {
            var phase = Mathf.Repeat(time, IdleLoopSeconds);
            for (var i = 0; i < IdleFrameDurations.Length; i++)
            {
                if (phase < IdleFrameDurations[i]) return i;
                phase -= IdleFrameDurations[i];
            }
            return IdleFrameDurations.Length - 1;
        }

        private static Sprite[] ResolveFrames(VillagerActivity activity, bool farmer, bool era)
        {
            if (farmer && farmerClips.TryGetValue(activity, out var selected) && selected.Length > 0) return selected;
            var fallback = activity == VillagerActivity.PrepareField || activity == VillagerActivity.SowField ||
                activity == VillagerActivity.HarvestField ? VillagerActivity.GatherFood : activity;
            if (era && eraClips.TryGetValue(fallback, out selected) && selected.Length > 0) return selected;
            return clips.TryGetValue(fallback, out selected) ? selected : clips[VillagerActivity.Idle];
        }

        private static Sprite[] LoadFrames(string clip, int start, int count, bool optional = false)
        {
            var frames = new List<Sprite>(count);
            for (var i = start; i < start + count; i++)
            {
                var sprite = Resources.Load<Sprite>("VillagerPng/" + clip + "_" + i);
                if (sprite == null)
                {
                    if (!optional) Debug.LogError("Missing villager PNG frame: " + clip + "_" + i);
                    return System.Array.Empty<Sprite>();
                }
                frames.Add(sprite);
            }
            return frames.ToArray();
        }
    }
}
