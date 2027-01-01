using System.Collections.Generic;
using UnityEngine;

namespace Echi.Gameplay
{
    public enum VillagerActivity { Idle, Walk, ChopWood, GatherPebbles, MineStone, GatherFood, PrepareField, SowField, HarvestField, Build }
    // Columns in villager_cargo.png, excluding None.
    internal enum CargoKind
    {
        None, Wood, Stone, Berries, Mushrooms, Grain, Flour, Bread, Eggs,
        // Keep Wool through Robe in Good order.
        Wool, Milk, Cloth, Tunic, Cheese, Olives, Oil, Grapes, Wine, Honey, Wax, Clay, Herbs, Ash,
        Table, Rug, Vase, Soap, Perfume, Balm, Bracelet, FineVase, Ornament, Robe,
        CopperOre, IronOre, Remedy, CopperIngot, IronIngot
    }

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
        private static Sprite[] cargoFrames;
        private SpriteRenderer load;
        private SpriteRenderer unloading;
        private float unloadStart;
        private Vector3 unloadOrigin;
        private Vector3 unloadStep;
        private WorkerController worker;
        private VillageDevelopment development;
        private Vector3 previousPosition;
        private float animationTime;
        private float idleOffset;
        private bool facingRight = true;
        private Trade displayedTrade;
        private static readonly Sprite[] riders = new Sprite[5];
        private bool riding;
        private static Sprite militiaBadge, guardBadge;
        private static Sprite bow, copperSpear, ironSpear, copperSword, ironSword, copperCuirass, ironCuirass;
        private SpriteRenderer weapon, cuirass;
        private bool reactingToBlow;
        private bool working;
        private Gesture gesture;
        private float gestureStart = -10f;
        private float focusX;
        internal bool CanReact => spriteRenderer.enabled && (worker ??= GetComponent<WorkerController>()) != null &&
            worker.CargoFor(worker.VisualTrade) == CargoKind.None && worker.VisualWork == VillagerActivity.Idle;

        internal void React(Gesture reaction, Vector2 focus, float delay)
        {
            gesture = reaction;
            gestureStart = Time.time + delay;
            focusX = focus.x;
        }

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
                    { VillagerActivity.Build, HammerFrames(1) },
                    { VillagerActivity.ChopWood, LoadFrames("wood", 0, 4) },
                    { VillagerActivity.GatherPebbles, LoadFrames("stone", 0, 2) },
                    { VillagerActivity.MineStone, LoadFrames("stone", 2, 2) },
                    { VillagerActivity.GatherFood, LoadFrames("food", 0, 4) }
                };
                eraClips = new Dictionary<VillagerActivity, Sprite[]>
                {
                    { VillagerActivity.Idle, LoadFrames("era_idle", 0, 6, true) },
                    { VillagerActivity.Walk, LoadFrames("era_walk", 0, 4, true) },
                    { VillagerActivity.Build, HammerFrames(0) },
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
            if (!HasArtwork) return;
            if (Time.deltaTime <= 0f)
            {
                if (!spriteRenderer.enabled) HideCargo();
                else if (worker != null && (displayedTrade != worker.VisualTrade || riding && !worker.Mounted)) RefreshAppearance();
                return;
            }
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
            float swing = worker == null || worker.AttackDelay <= 0 ? 0 : worker.Swing;
            if (swing > 0) facingRight = worker.StrikeRight;
            spriteRenderer.flipX = !facingRight;
            if (swing > 0 || reactingToBlow || worker != null && worker.Vitality < 100 && worker.Hit)
            {
                bool hit = worker != null && worker.Hit;
                spriteRenderer.color = hit ? new Color(1, .4f, .35f) : Color.white;
                transform.localRotation = Quaternion.Euler(0, 0, (facingRight ? 1 : -1) * (hit ? 10 : -16 * swing));
                reactingToBlow = hit || swing > 0;
            }
            var frame = frames[index];
            var role = worker != null ? worker.VisualTrade : Trade.None;
            var cargo = worker != null ? worker.CargoFor(role) : CargoKind.None;
            var active = worker != null && worker.isActiveAndEnabled && role != Trade.None &&
                (worker.ActiveTrade == role || (role == Trade.Porter && worker.Parcels > 0));
            if (stage == null && CityCharacters.Row(role) >= 0 &&
                (Activity == VillagerActivity.Idle || Activity == VillagerActivity.Walk))
            {
                if (Activity == VillagerActivity.Idle && active && (!working || displayedTrade != role))
                    animationTime = 0;
                frame = CityCharacters.Resident(role, Activity == VillagerActivity.Walk, active, animationTime, index);
            }
            displayedTrade = role;
            working = active;
            if (stage == null && routine != null && (Activity == VillagerActivity.Idle || Activity == VillagerActivity.Walk))
            {
                float elapsed = Time.time - gestureStart;
                bool reacting = elapsed >= 0 && elapsed < VillageReactions.Duration;
                // Let an exhausted villager straighten briefly on each idle breath.
                bool tired = routine.Hungry && (Activity == VillagerActivity.Walk || index != 2);
                if ((reacting || tired) && spriteRenderer.enabled && cargo == CargoKind.None)
                {
                    var pose = VillageReactions.Frame(gesture, elapsed, tired, farmer, era,
                        Activity == VillagerActivity.Walk ? index + 1 : 0);
                    if (pose != null) frame = pose;
                    if (reacting && Activity == VillagerActivity.Idle && Mathf.Abs(focusX - transform.position.x) > .05f)
                        spriteRenderer.flipX = focusX < transform.position.x;
                }
            }
            riding = worker != null && worker.Mounted && VillageProduction.Military(role) &&
                cargo == CargoKind.None && Activity is VillagerActivity.Idle or VillagerActivity.Walk &&
                !routine.ShouldRest && !routine.Resting;
            if (riding)
            {
                int pose = Activity == VillagerActivity.Idle ? 0 : 1 + Mathf.FloorToInt(animationTime * 12) % 4;
                if (riders[pose] == null) riders[pose] = Resources.Load<Sprite>("VillagerPng/rider_" + pose);
                frame = riders[pose];
            }
            spriteRenderer.sprite = frame;
            RenderImpact(index, secondsPerFrame);
            RenderCargo(index, cargo);
        }

        private static Sprite CargoSprite(CargoKind kind)
        {
            if (cargoFrames == null || cargoFrames[0] == null)
            {
                var sheet = Resources.Load<Texture2D>("villager_cargo");
                cargoFrames = new Sprite[sheet.width / 8];
                for (var i = 0; i < cargoFrames.Length; i++)
                    cargoFrames[i] = Sprite.Create(sheet, new Rect(i * 8, 0, 8, 8),
                        new Vector2(.5f, 0), 16, 0, SpriteMeshType.FullRect);
            }
            return cargoFrames[(int)kind - 1];
        }

        private SpriteRenderer CargoRenderer(string label)
        {
            var item = new GameObject(label).AddComponent<SpriteRenderer>();
            item.transform.SetParent(transform, false);
            item.sortingLayerID = spriteRenderer.sortingLayerID;
            return item;
        }

        private void RenderEquipment(float height)
        {
            if (worker.Bow || worker.Weapon != ToolMetal.None)
            {
                if (weapon == null) weapon = CargoRenderer("Arma");
                bool blade = worker.Sword != ToolMetal.None;
                weapon.flipX = worker.Bow && !facingRight;
                if (worker.Bow)
                {
                    if (bow == null) bow = Resources.Load<Sprite>("Buildings/bow");
                    weapon.sprite = bow;
                }
                else if (blade)
                {
                    if (ironSword == null) ironSword = Resources.Load<Sprite>("Buildings/iron_sword");
                    if (copperSword == null) copperSword = Resources.Load<Sprite>("Buildings/copper_sword");
                    weapon.sprite = worker.Sword == ToolMetal.Iron ? ironSword : copperSword;
                }
                else
                {
                    if (ironSpear == null) ironSpear = Resources.Load<Sprite>("Buildings/iron_spear");
                    if (copperSpear == null) copperSpear = Resources.Load<Sprite>("Buildings/copper_spear");
                    weapon.sprite = worker.Spear == ToolMetal.Iron ? ironSpear : copperSpear;
                }
                weapon.sortingOrder = spriteRenderer.sortingOrder + 1;
                float swing = worker.Drilling ? Mathf.Pow(Mathf.Max(0, Mathf.Sin(Time.time * 4f)), 4) : worker.Swing;
                int side = facingRight ? 1 : -1;
                float angle = worker.Charging ? 76 : worker.Bow ? 12 - 24 * swing : blade ? 22 + 105 * swing : 8 + 65 * swing;
                var rotation = Quaternion.Euler(0, 0, -side * angle);
                weapon.transform.localRotation = rotation;
                weapon.transform.localPosition = (new Vector3(side * (5 + 2 * swing), height) +
                    rotation * Vector3.up * (worker.Bow ? 0 : 4)) / 16f;
                weapon.enabled = true;
            }
            else if (weapon != null) weapon.enabled = false;
            if (worker.Cuirass != ToolMetal.None)
            {
                if (cuirass == null) cuirass = CargoRenderer("Corazza");
                if (ironCuirass == null) ironCuirass = Resources.Load<Sprite>("Buildings/iron_cuirass");
                if (copperCuirass == null) copperCuirass = Resources.Load<Sprite>("Buildings/copper_cuirass");
                cuirass.sprite = worker.Cuirass == ToolMetal.Iron ? ironCuirass : copperCuirass;
                cuirass.sortingOrder = spriteRenderer.sortingOrder + 1;
                cuirass.transform.localPosition = Vector3.up * (height + 1) / 16f;
                cuirass.enabled = true;
            }
        }

        private void HideEquipment()
        {
            if (weapon != null) weapon.enabled = false;
            if (cuirass != null) cuirass.enabled = false;
        }

        private void HideCargo()
        {
            HideEquipment();
            if (load != null) load.enabled = false;
            if (unloading != null) unloading.enabled = false;
        }

        private void RenderCargo(int index, CargoKind kind)
        {
            if (!spriteRenderer.enabled)
            {
                HideCargo();
                return;
            }
            if (unloading != null && unloading.enabled)
            {
                var step = Mathf.FloorToInt((Time.time - unloadStart) / .06f);
                unloading.enabled = step < 4;
                unloading.transform.position = unloadOrigin + unloadStep * step;
            }
            // The badge uses the existing hand layer. Goods being delivered
            // take precedence and resting residents put the badge away.
            if (kind == CargoKind.None && VillageProduction.Military(displayedTrade) &&
                Activity is VillagerActivity.Walk or VillagerActivity.Idle &&
                !worker.Routine.ShouldRest && !worker.Routine.Resting)
            {
                if (load == null) load = CargoRenderer("Carried goods");
                if (militiaBadge == null) militiaBadge = Resources.Load<Sprite>("Buildings/militia_badge");
                if (guardBadge == null) guardBadge = Resources.Load<Sprite>("Buildings/guard_badge");
                load.sprite = displayedTrade == Trade.Guard ? guardBadge : militiaBadge;
                load.sortingOrder = spriteRenderer.sortingOrder + 2;
                load.flipX = !facingRight;
                float height = Activity == VillagerActivity.Walk && index % 2 == 1 ? 4 : 5;
                if (riding) height = Activity == VillagerActivity.Walk && Mathf.FloorToInt(animationTime * 12) % 2 == 1 ? 9 : 10;
                RenderEquipment(height);
                int side = !worker.Bow && worker.Weapon == ToolMetal.None ? 4 : -4;
                load.transform.localPosition = new Vector3(facingRight ? side : -side, height) / 16f;
                load.enabled = true;
                return;
            }
            HideEquipment();
            if (kind == CargoKind.None || (Activity != VillagerActivity.Walk && Activity != VillagerActivity.Idle))
            {
                if (load != null) load.enabled = false;
                return;
            }

            if (load == null) load = CargoRenderer("Carried goods");
            var shoulder = kind == CargoKind.Wood || kind == CargoKind.Grain;
            var (x, y) = kind switch
            {
                CargoKind.Wood => (-3, 5),
                CargoKind.Grain => (-3, 4),
                CargoKind.Flour => (4, 2),
                >= CargoKind.Wool => (5, 2),
                _ => (4, 3)
            };
            if (Activity == VillagerActivity.Walk && index % 2 == 1) y--;
            load.transform.localPosition = new Vector3(facingRight ? x : -x, y) / 16f;
            load.sortingOrder = spriteRenderer.sortingOrder + (shoulder ? -1 : 1);
            load.flipX = !facingRight;
            load.sprite = CargoSprite(kind);
            load.enabled = true;
        }

        // Only successful transfers call this. Keep the drop at the delivery point even
        // if the worker starts the next trip immediately or still holds a partial load.
        internal void Unload(CargoKind kind)
        {
            if (kind == CargoKind.None || !isActiveAndEnabled || !spriteRenderer.enabled) return;
            if (unloading == null) unloading = CargoRenderer("Unloading");
            unloading.sprite = CargoSprite(kind);
            unloading.sortingOrder = spriteRenderer.sortingOrder + 1;
            unloading.flipX = !facingRight;
            unloadStart = Time.time;
            var side = facingRight ? 1 : -1;
            var shoulder = kind == CargoKind.Wood || kind == CargoKind.Grain;
            int x = shoulder ? 1 : kind >= CargoKind.Wool ? 5 : 4;
            unloadOrigin = transform.TransformPoint(new Vector3(side * x, 3) / 16f);
            unloadStep = transform.TransformVector(new Vector3(side * (shoulder ? 2 : 1), -1) / 16f);
            unloading.transform.position = unloadOrigin;
            unloading.enabled = true;
        }

        private void RenderImpact(int index, float frameSeconds)
        {
            // The axe, hammer, pick and hoe all make contact on the second pose.
            var row = Activity switch
            {
                VillagerActivity.ChopWood => 0,
                VillagerActivity.Build => 0,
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

        private static Sprite[] HammerFrames(int row)
        {
            var sheet = Resources.Load<Texture2D>("builder");
            var frames = new Sprite[4];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Sprite.Create(sheet, new Rect(i * 16, row * 16, 16, 16),
                    new Vector2(.5f, 1f / 16), 16, 0, SpriteMeshType.FullRect);
            return frames;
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
