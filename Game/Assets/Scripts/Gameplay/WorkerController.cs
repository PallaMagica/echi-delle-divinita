using UnityEngine;

namespace Echi.Gameplay
{
    public enum WorkerState
    {
        Idle,
        FindResource,
        MoveToResource,
        Gathering,
        MoveToStorage,
        Depositing,
        MoveToClearance,
        Clearing,
        MoveToConstruction,
        Building,
        MoveToRoad,
        ImproveRoad
    }

    public sealed class WorkerController : MonoBehaviour
    {
        private const int CarryCapacity = 2;
        private const float Speed = 2.2f;
        private const float GatherSeconds = .8f;
        // World trees may be several chunks from the village; a short timeout
        // would make the worker abandon every distant forest before reaching it.
        private const float TravelTimeout = 45f;
        private const float GatherTimeout = 3f;
        private const float DecisionInterval = .35f;

        private VillageJobCoordinator coordinator;
        private PrototypeBootstrap village;
        private Storage storage;
        private ConstructionSite construction;
        private WorkerMovement movement;
        private VillageRoads.Segment road;
        private VillageExpedition expedition;
        private Ore ore;
        private bool mining;
        public bool CarryingOre => ore != Ore.None;
        private ConstructionSite workplace;
        private Vector2 entrance;
        private float retryEntrance;
        public Freight Cargo { get; private set; }
        public int Parcels { get; private set; }
        public ResidentRoutine Routine { get; internal set; }
        private TreeResource target;
        private TreeResource unreachableTree;
        private float unreachableTreeUntil;
        public bool CanReachTree(TreeResource tree) => tree != unreachableTree || Time.time >= unreachableTreeUntil;
        private TreeResource preparationTree;
        private bool preparationWasTree;
        private Vector3Int preparationCell;
        private Vector2 targetPosition;
        private int carried;
        private float workTimer;
        private float stateTimer;
        private float nextDecisionTime;

        public string DebugStatus
        {
            get
            {
                if (Routine != null && Routine.Resting) return "Riposo";
                if (Routine != null && Routine.Returning) return "Rientro";
                if (specialWork != null && coordinator != null && (coordinator.IsFarmer(this) || coordinator.IsResearcher(this)))
                    return specialWork.Activity;
                if (State != WorkerState.FindResource && State != WorkerState.Idle)
                    return State + " - " + TargetName;
                if (coordinator != null && coordinator.IsGatherer(this) && foodGathering != null)
                    return foodGathering.DebugStatus;
                if (coordinator != null && coordinator.IsStoneGatherer(this) && stoneGathering != null)
                    return stoneGathering.DebugStatus;
                return State.ToString();
            }
        }
        public WorkerState State { get; private set; }
        public bool IsFarmer => coordinator != null && coordinator.IsFarmer(this);
        internal Trade VisualTrade => expedition?.Traveller == this ? Trade.Explorer :
            coordinator != null ? coordinator.TradeOf(this) : Trade.None;
        internal Trade ActiveTrade { get; private set; }

        internal Vector2? FortWork { get; set; }
        public VillagerActivity VisualWork
        {
            get
            {
                if (Routine != null && (Routine.Resting || Routine.Returning)) return VillagerActivity.Idle;
                if (mining) return VillagerActivity.MineStone;
                if (FortWork.HasValue || State == WorkerState.ImproveRoad) return VillagerActivity.Build;
                if (State == WorkerState.Building && construction != null && construction.IsClaimedBy(WorkerId))
                    return VillagerActivity.Build;
                if (IsFarmer && specialWork != null && specialWork.isActiveAndEnabled)
                {
                    if (specialWork.Activity == "Preparation") return VillagerActivity.PrepareField;
                    if (specialWork.Activity == "Sowing") return VillagerActivity.SowField;
                    if (specialWork.Activity == "Harvesting") return VillagerActivity.HarvestField;
                }
                if (foodGathering != null && foodGathering.IsGathering) return VillagerActivity.GatherFood;
                if (stoneGathering != null && stoneGathering.IsGathering)
                    return stoneGathering.IsMiningRock ? VillagerActivity.MineStone : VillagerActivity.GatherPebbles;
                if (State == WorkerState.Gathering || (State == WorkerState.Clearing && preparationWasTree))
                    return VillagerActivity.ChopWood;
                return VillagerActivity.Idle;
            }
        }
        private CargoKind ParcelKind => Cargo switch
        {
            Freight.Flour => CargoKind.Flour,
            Freight.Bread => CargoKind.Bread,
            Freight.Eggs => CargoKind.Eggs,
            _ => CargoKind.None
        };

        private CargoKind OreKind => ore == Ore.Copper ? CargoKind.CopperOre : CargoKind.IronOre;

        // A resident finishes personal deliveries before handling the shared workshop batch.
        internal CargoKind CargoFor(Trade role)
        {
            if (CarryingOre) return OreKind;
            if (Parcels > 0) return ParcelKind;
            var grain = specialWork != null && specialWork.HasCargo;
            if (grain && storage != null && storage.FoodSpaceFor("agriculture") > 0) return CargoKind.Grain;
            if (foodGathering != null && foodGathering.Delivering) return foodGathering.Basket;
            if (stoneGathering != null && stoneGathering.HasCargo) return CargoKind.Stone;
            if (carried > 0) return CargoKind.Wood;
            if (grain) return CargoKind.Grain;
            var basket = foodGathering != null ? foodGathering.Basket : CargoKind.None;
            if (basket != CargoKind.None || village == null) return basket;

            if (role == Trade.CraftPorter)
            {
                if (village.Dispensary.Carrying) return CargoKind.Remedy;
                if (village.Economy.Crafts.CargoProduct is Good product)
                    return CargoKind.Wool + (int)product;
            }
            if (role == Trade.Doctor && Routine != null &&
                village.Health.CarriesDose(Routine.EconomyId)) return CargoKind.Remedy;
            return CargoKind.None;
        }

        public int Carried { get { return carried; } }
        public Vector2? VisualWorkTarget
        {
            get
            {
                if (FortWork.HasValue) return FortWork;
                if (State == WorkerState.ImproveRoad) return targetPosition;
                if (State == WorkerState.Building && construction != null)
                    return (Vector2)construction.transform.position + construction.VisualOffset;
                if (IsFarmer && specialWork != null && specialWork.FieldVisualTarget.HasValue)
                    return specialWork.FieldVisualTarget;
                if (foodGathering != null && foodGathering.IsGathering) return foodGathering.WorkTarget;
                if (stoneGathering != null && stoneGathering.IsGathering) return stoneGathering.WorkTarget;
                var tree = State == WorkerState.Clearing ? preparationTree : target;
                return tree == null ? (Vector2?)null : (Vector2)tree.transform.position;
            }
        }
        public MilitaryCompany Company { get; internal set; }
        internal int CompanySeat { get; set; }
        internal bool AlertDuty => Company != null && !Company.Rallying && Company.Watch == null &&
            (village.Population.Alert >= MilitaryAlert.Mobilization ||
                village.Population.Alert == MilitaryAlert.Vigilance && Company.Role == Trade.Guard);
        internal bool HomeDefense => AlertDuty && village.Population.Alert >= MilitaryAlert.War;
        internal bool Deployed => Company != null && Company.Order != CompanyOrder.Garrison;
        internal bool CanStand(Vector3Int cell) => cell.z == 0 && village.Exploration.Known(cell) && movement.CanStand(cell);
        internal bool CanMarch(Vector3Int first, Vector3Int? second)
        {
            // Validate recall too. A sequence of short marches must not strand
            // the soldier beyond the pathfinder's maximum range.
            var post = village.Development.Production.Post(Company.Role, PostIndex);
            var home = village.Terrain.GroundTilemap.WorldToCell(post);
            return movement.CanMarch(movement.CurrentGroundCell, first) && movement.CanMarch(first, home) &&
                (!second.HasValue || movement.CanMarch(first, second.Value) && movement.CanMarch(second.Value, home));
        }

        private CavalryRun charge;
        private bool regrouping;
        public bool Charging => charge.moving;
        internal Vector3Int CombatCell => !Deployed || charge.moving || regrouping ? movement.CurrentGroundCell : Company.Target(CompanySeat);

        internal void TryCharge(Vector2 delta)
        {
            if (Company.ChargeEnabled && Mounted && Spear != ToolMetal.None && !regrouping && AttackDelay <= 0)
                charge.Start(movement, delta);
        }

        internal int ResolveCharge(Vector2 delta)
        {
            if (!charge.moving) return 0;
            bool impact = charge.Impact(transform.position, delta);
            charge.Stop();
            regrouping = true;
            return impact ? EffectiveDamage(18) : 0;
        }

        internal void ResumeMarch()
        {
            charge.Stop();
            regrouping = false;
            retryPost = 0;
            ActiveTrade = Trade.None;
            TendingHorse = false;
            Drilling = false;
        }

        private float retryPost;
        internal bool PostBlocked => retryPost > Time.time;
        private bool horse;
        public bool Mounted => horse && Company?.Specialty == Infantry.Cavalry;
        public bool TendingHorse { get; private set; }
        public const int QuiverSize = 12;
        public bool Bow { get; private set; }
        public int Arrows { get; private set; }
        public ToolMetal Spear { get; private set; }
        public ToolMetal Sword { get; private set; }
        public ToolMetal Weapon => Sword != ToolMetal.None ? Sword : Spear;
        public bool HeavyEquipped => Company?.Specialty == Infantry.Heavy && Sword != ToolMetal.None && Cuirass != ToolMetal.None;
        internal bool Unpaid => village.Economy?.WagesActive == true &&
            village.Economy.Payroll.HasArrears(Routine.EconomyId);
        public bool EquippedForRole => Company != null && Company.Specialty switch
        {
            Infantry.Cavalry => Mounted && Spear != ToolMetal.None,
            Infantry.Spearmen => Spear != ToolMetal.None,
            Infantry.Swordsmen => Sword != ToolMetal.None,
            Infantry.Archers => Bow && Arrows > 0,
            _ => HeavyEquipped
        };
        public float MarchFactor => Pace * (1f + .05f * TrainingLevel) * (Mounted ? 1.6f : HeavyEquipped ? .8f : 1f);
        public float Reach => Spear == ToolMetal.None ? 1.48f : 2.05f;
        public float StrikePeriod => Sword != ToolMetal.None && Company?.Specialty == Infantry.Swordsmen ? 1.2f : StrikeInterval;
        public int StrikeDamage => EffectiveDamage(9 + (int)Weapon * 6 + TrainingLevel * 3);
        public int GateDamage => EffectiveDamage(4 + 3 * (int)Weapon + TrainingLevel + (HeavyEquipped ? 5 : 0));
        public int Protection => (int)Cuirass * 5 + TrainingLevel + (HeavyEquipped ? 3 : 0);
        public ToolMetal Cuirass { get; private set; }
        public float DrillSeconds { get; private set; }
        public const int FullTraining = 60;
        public int TrainingLevel => DrillSeconds >= FullTraining ? 2 : DrillSeconds >= 20 ? 1 : 0;
        public const float StrikeInterval = 1.65f;
#if ECHI_BENCHMARK
        internal void BenchmarkHeal() => wounds = 0;
        internal void BenchmarkBow()
        {
            Bow = true;
            Arrows = QuiverSize;
        }
#endif
        // Store spent energy so residents from older saves start fully rested.
        private float fatigue;
        public int Energy => fatigue >= 100 ? 0 : Mathf.Max(1, Mathf.FloorToInt(100 - fatigue));
        public bool NeedsSleep { get; private set; }
        public string EnergyState => Energy switch
        {
            0 => "Sfinito", < 20 => "Esausto", < 40 => "Stanco", < 60 => "Affaticato",
            < 80 => "Operativo", _ => "Riposato"
        };
        private float Pace => fatigue > 40 ? .9f : 1f;
        internal int EffectiveDamage(int power) =>
            Mathf.RoundToInt(power * (fatigue > 80 ? .6f : fatigue > 60 ? .8f : 1f));

        // Use the previous frame's assignment before Update clears ActiveTrade.
        private void AdvanceEnergy(float seconds)
        {
            if (Routine == null || (Company == null && fatigue == 0)) return;
            if (Routine.Resting)
            {
                fatigue = Mathf.Max(0, fatigue - seconds * (Routine.InBarracks ? 1.75f : 1.25f));
                if (fatigue <= 40) NeedsSleep = false;
                return;
            }
            bool fighting = InCombat || Charging;
            if (fatigue >= 100 && !fighting) NeedsSleep = true;
            if (NeedsSleep || Routine.Returning || Routine.Sick || Company == null) return;
            bool moving = ActiveTrade != Company.Role && !Drilling;
            if (!Deployed && !Drilling && !moving && !AlertDuty && !fighting)
            {
                fatigue = Mathf.Max(0, fatigue - seconds * .25f);
                return;
            }
            float rate = fighting ? .55f : Drilling ? .15f : moving ? .35f : .2f;
            if (Company.OutOfSupply) rate *= 1.25f;
            if (HeavyEquipped) rate *= 1.25f;
            if (village.Life.Hour is >= 21 or < 5) rate *= 1.25f;
            fatigue = Mathf.Min(100, fatigue + seconds * rate);
            // Finish contact before leaving the line, even at zero energy.
            if (fatigue >= 100 && !fighting) NeedsSleep = true;
        }

        private float wounds;
        public int Vitality => Mathf.CeilToInt(100 - wounds);
        private float melee;
        internal bool AtWatchPost => ((Vector2)transform.position -
            movement.FieldCellCenter(Company.Target(CompanySeat))).sqrMagnitude <= .05f * .05f;
        internal bool InCombat => Company?.Battle != null ||
            melee > 0 && (Company?.Order == CompanyOrder.Hold || HomeDefense);
        internal bool Recovering => wounds >= 50 && !InCombat;
        internal float AttackDelay { get; private set; }
        internal float Swing => Skirmish.Swing(attackUntil);
        internal bool Hit => Time.time < hitUntil;
        internal bool StrikeRight { get; private set; }
        private float attackUntil, hitUntil;

        internal void Strike(float dx)
        {
            if (Company?.Battle == null) melee = 3;
            StrikeRight = dx >= 0;
            attackUntil = Time.time + .35f;
            AttackDelay = StrikePeriod;
        }

        internal bool Wound(int damage)
        {
            if (Company?.Battle == null) melee = 3;
            hitUntil = Time.time + .2f;
            wounds += damage;
            return wounds >= 100;
        }

        public bool Drilling { get; private set; }

        private void ReturnBow(ForgeState store)
        {
            if (!Bow) return;
            store.bows++;
            store.arrows += Arrows;
            Bow = false;
            Arrows = 0;
        }

        internal void LooseArrow(float dx)
        {
            Arrows--;
            Strike(dx);
        }

        private void Dismount()
        {
            if (!horse) return;
            village.Development.Production.ReturnHorse();
            horse = false;
        }

        internal void ReturnEquipment()
        {
            charge = default;
            regrouping = false;
            Dismount();
            if (Bow || Weapon != ToolMetal.None || Cuirass != ToolMetal.None)
            {
                var store = village.Resources.Tools;
                store.Store(ForgedTool.Spear, Spear);
                store.Store(ForgedTool.Sword, Sword);
                ReturnBow(store);
                store.Store(ForgedTool.Cuirass, Cuirass);
                Sword = Spear = Cuirass = ToolMetal.None;
            }
            TendingHorse = false;
            Drilling = false;
            ActiveTrade = Trade.None;
            retryPost = 0;
        }

        internal int PostIndex { get; set; }
        internal int WorkforceSlot { get; set; } = -1;
        public int WorkerId { get { return GetInstanceID(); } }
        public string TargetName { get { return road != null ? "Sentiero" : target != null ? target.name : preparationTree != null ? preparationTree.name :
            State == WorkerState.MoveToClearance || State == WorkerState.Clearing ? "Sgombero" :
            State == WorkerState.MoveToConstruction || State == WorkerState.Building ? "Cantiere" : "nessuno"; } }

        public void Initialize(VillageJobCoordinator jobCoordinator, Storage sharedStorage, ConstructionSite site)
        {
            coordinator = jobCoordinator;
            village = coordinator.GetComponent<PrototypeBootstrap>();
            expedition = coordinator.GetComponent<VillageExploration>()?.Expedition;
            storage = sharedStorage;
            construction = site;
            movement = gameObject.AddComponent<WorkerMovement>();
            movement.Bind(village?.Terrain, coordinator);
            foodGathering = gameObject.AddComponent<FoodGathering>();
            foodGathering.Initialize(sharedStorage, movement);
            stoneGathering = gameObject.AddComponent<StoneGathering>();
            stoneGathering.Initialize(sharedStorage, movement);
            State = WorkerState.FindResource;
            nextDecisionTime = Time.time;
        }

        internal VillageSnapshot.Resident Capture()
        {
            var data = new VillageSnapshot.Resident
            {
                position = specialWork == null ? (Vector2)transform.position : specialWork.ResumePosition,
                charge = this.charge, regrouping = this.regrouping,
                horse = this.horse, bow = Bow, arrows = Arrows, spear = Spear, sword = Sword, cuirass = Cuirass, drillSeconds = DrillSeconds,
                wounds = this.wounds, attackDelay = AttackDelay, melee = this.melee,
                fatigue = this.fatigue, needsSleep = NeedsSleep,
                ore = ore, wood = carried, grain = specialWork == null ? 0 : specialWork.CropCargo
            };
            foodGathering.Capture(data);
            data.freight = Cargo;
            data.parcels = Parcels;
            Routine?.Capture(data);
            stoneGathering.Capture(data);
            return data;
        }

        internal void Restore(VillageSnapshot.Resident data)
        {
            transform.position = data.position;
            Routine?.Restore(data);
            charge = data.charge;
            regrouping = data.regrouping;
            horse = data.horse;
            Bow = data.bow;
            Arrows = data.arrows;
            Spear = data.spear;
            Sword = data.sword;
            Cuirass = data.cuirass;
            DrillSeconds = data.drillSeconds;
            fatigue = data.fatigue;
            NeedsSleep = data.needsSleep;
            wounds = data.wounds;
            AttackDelay = data.attackDelay;
            melee = data.melee;
            ore = data.ore;
            carried = data.wood;
            Cargo = data.freight;
            Parcels = data.parcels;
            foodGathering.Restore(data);
            stoneGathering.Restore(data);
            if (data.grain == 0) return;
            specialWork = gameObject.AddComponent<VillageSpecialWork>();
            specialWork.Initialize(coordinator.GetComponent<VillageDevelopment>(), movement, storage);
            specialWork.CropCargo = data.grain;
        }

        public void SetConstructionSite(ConstructionSite site)
        {
            // Preserve the site of an in-flight job when a new house is ordered.
            if (State != WorkerState.MoveToClearance && State != WorkerState.Clearing &&
                State != WorkerState.MoveToConstruction && State != WorkerState.Building)
                construction = site;
        }

        private VillageSpecialWork specialWork;
        private StoneGathering stoneGathering;
        private FoodGathering foodGathering;
        internal void EndCareer()
        {
            ReturnEquipment();
            StopRoadWork();
            target = preparationTree = null;
            construction = null;
            State = WorkerState.Idle;
            movement.ClearRoute();
            // Their disable hooks release gatherable, field and hall claims, preserving cargo.
            foodGathering.enabled = false;
            stoneGathering.enabled = false;
            if (specialWork != null) specialWork.enabled = false;
        }

        private bool AtWorkshop(ConstructionSite site)
        {
            if (site == null || !site.IsComplete || Time.time < retryEntrance) return false;
            if (workplace != site)
            {
                if (!movement.TryGetConstructionApproach(site.transform.position, out entrance))
                { retryEntrance = Time.time + 1; return false; }
                workplace = site;
                movement.ClearRoute();
            }
            if (movement.MoveTo(entrance, Speed)) return true;
            if (movement.Unreachable) { workplace = null; retryEntrance = Time.time + 1; }
            return false;
        }

        internal bool UnderRoof => indoorsAtWork || specialWork != null && specialWork.InsideHall;
        private bool indoorsAtWork;
        private float ManualSeconds => Time.deltaTime * (Routine?.OutdoorRate ?? 1);
        private static bool Outdoor(Trade job) => job == Trade.Breeder || job == Trade.Shepherd || job == Trade.OliveGrower ||
            job == Trade.VineGrower || job == Trade.Beekeeper || job == Trade.ClayDigger || job == Trade.Herbalist;

        private void WorkTrade(Trade job)
        {
            if (VillageProduction.Military(job))
            {
                if (PostBlocked) return;
                var command = village.Development.Production;
                bool deployed = Deployed;
                if (charge.moving)
                {
                    if (Company.ChargeEnabled && Mounted && (Company.Battle != null || village.Commerce.Raid != null) &&
                        charge.Advance(movement, 5f * Pace * Time.deltaTime))
                    {
                        ActiveTrade = job;
                        return;
                    }
                    charge.Stop();
                    regrouping = true;
                }
                // A returning rider remains exposed until back in formation.
                if (regrouping) ActiveTrade = job;
                if (!deployed && Company.Specialty == Infantry.Cavalry && !horse &&
                    command.Stable?.IsComplete == true && (command.Horses > 0 || command.HorseOrders > 0))
                {
                    TendingHorse = true;
                    if (AtWorkshop(command.Stable)) horse = command.TakeHorse(ManualSeconds);
                    return;
                }
                bool drill = !deployed && TrainingLevel < 2 && command.TrainingEnabled(job);
                var destination = deployed ? movement.FieldCellCenter(Company.Target(CompanySeat)) :
                    drill ? command.DrillPost(job, PostIndex) : command.Post(job, PostIndex);
                if (deployed && !movement.CanStand(Company.Target(CompanySeat)))
                {
                    retryPost = Time.time + 2f;
                    return;
                }
                if (movement.MoveTo(destination, Speed * MarchFactor, marching: deployed))
                {
                    if (deployed)
                    {
                        ActiveTrade = job;
                        regrouping = false;
                        Company.Arrived();
                        return;
                    }
                    if (Company.Specialty != Infantry.Cavalry) Dismount();
                    var store = village.Resources.Tools;
                    if (Company.Specialty != Infantry.Archers) ReturnBow(store);
                    if (Company.Specialty == Infantry.Archers)
                    {
                        store.Store(ForgedTool.Spear, Spear);
                        store.Store(ForgedTool.Sword, Sword);
                        Spear = Sword = ToolMetal.None;
                        if (!Bow && store.bows > 0)
                        {
                            store.bows--;
                            Bow = true;
                        }
                        if (Bow)
                        {
                            int refill = Mathf.Min(QuiverSize - Arrows, store.arrows);
                            Arrows += refill;
                            store.arrows -= refill;
                        }
                    }
                    else if (Company.Specialty is Infantry.Spearmen or Infantry.Cavalry)
                    {
                        store.Store(ForgedTool.Sword, Sword);
                        Sword = ToolMetal.None;
                        Spear = ForgeState.Issue(Spear, ref store.copperSpears, ref store.ironSpears);
                    }
                    else
                    {
                        store.Store(ForgedTool.Spear, Spear);
                        Spear = ToolMetal.None;
                        Sword = ForgeState.Issue(Sword, ref store.copperSwords, ref store.ironSwords);
                    }
                    Cuirass = ForgeState.Issue(Cuirass, ref store.copperCuirasses, ref store.ironCuirasses);
                    if (drill)
                    {
                        Drilling = true;
                        DrillSeconds = Mathf.Min(FullTraining, DrillSeconds + ManualSeconds);
                    }
                    else ActiveTrade = job;
                }
                else if (movement.Unreachable)
                {
                    movement.ClearRoute();
                    retryPost = Time.time + 2f + PostIndex % 16 / 32f;
                }
                return;
            }
            if (job == Trade.Miner)
            {
                ore = coordinator.GetComponent<VillageExploration>().Mining.Work(movement, Speed, out mining, ManualSeconds);
                return;
            }
            if (job == Trade.Explorer)
            {
                expedition?.Prepare(this, movement, Speed);
                return;
            }
            var production = coordinator.GetComponent<VillageDevelopment>().Production;
            if (job == Trade.Doctor && village.Health.Destination is Vector3 patient)
            {
                if (movement.MoveTo(patient, Speed))
                {
                    indoorsAtWork = true;
                    ActiveTrade = Trade.Doctor;
                    village.Health.DoctorWork(Time.deltaTime);
                }
                return;
            }
            if (job == Trade.Caretaker)
            {
                if (village.Hygiene.Destination(Routine.EconomyId) is Vector3 service)
                {
                    if (movement.MoveTo(service, Speed)) village.Hygiene.Maintain(Routine.EconomyId, ManualSeconds);
                    else village.Hygiene.Travel(Time.deltaTime);
                }
                return;
            }
            if (job == Trade.CraftPorter)
            {
                var crafts = village.Economy.Crafts;
                var pharmacy = village.Dispensary;
                if (pharmacy.Carrying || crafts.HasCargo) ActiveTrade = job;
                if (pharmacy.Carrying)
                {
                    if (AtWorkshop(production.Infirmary))
                    {
                        pharmacy.Deliver();
                        if (!pharmacy.Carrying) GetComponent<VillagerVisual>()?.Unload(CargoKind.Remedy);
                    }
                }
                else if (crafts.HasCargo)
                {
                    if (movement.MoveTo(storage.transform.position, Speed))
                    {
                        var batch = CargoFor(job);
                        crafts.Deliver();
                        GetComponent<VillagerVisual>()?.Unload(batch);
                    }
                }
                else if (pharmacy.Ready && production.Infirmary?.IsComplete == true && village.Health.Doses < 12)
                {
                    if (AtWorkshop(production.Apothecary)) pharmacy.PickUp();
                }
                else if (crafts.NextPickup() is VillageBuilding source && AtWorkshop(production.Site(CityGoods.Job(source))))
                    crafts.PickUp(source);
                return;
            }
            if (job != Trade.Porter)
            {
                if (AtWorkshop(production.Site(job)))
                {
                    indoorsAtWork = !Outdoor(job);
                    if (job == Trade.Merchant || (job == Trade.Smith && production.Smithy.Blocked == null))
                        ActiveTrade = job;
                    production.Work(job, indoorsAtWork ? Time.deltaTime : ManualSeconds);
                }
                return;
            }
            var next = production.NextPickup();
            if (next == Freight.None || !AtWorkshop(production.Source(next))) return;
            Parcels = production.Collect(next);
            Cargo = next;
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            FortWork = null;
            if (charge.cooldown > 0) charge.cooldown = Mathf.Max(0, charge.cooldown - Time.deltaTime);
            if (AttackDelay > 0) AttackDelay = Mathf.Max(0, AttackDelay - Time.deltaTime);
            if (melee > 0) melee = Mathf.Max(0, melee - Time.deltaTime);
            if (wounds > 0 && !InCombat)
                wounds = Mathf.Max(0, wounds - Time.deltaTime * (Routine.Resting ? 1f : .4f));
            AdvanceEnergy(Time.deltaTime);
            TendingHorse = false;
            Drilling = false;
            ActiveTrade = Trade.None;
            mining = false;
            indoorsAtWork = false;
            // Deliver before changing jobs or resting. The load belongs to this resident.
            if (CarryingOre)
            {
                if (movement.MoveTo(storage.transform.position, Speed))
                {
                    village.Resources.DeliverOre(ore);
                    GetComponent<VillagerVisual>()?.Unload(OreKind);
                    ore = Ore.None;
                }
                return;
            }
            var rest = Routine != null && Routine.ShouldRest;
            if (rest && (charge.moving || regrouping))
            {
                charge.Stop();
                regrouping = false;
            }
            if (rest && !NeedsSleep && !Routine.Sick && coordinator.TradeOf(this) == Trade.Doctor &&
                village.Health.Destination.HasValue) rest = false;
            if (road != null && (rest || !coordinator.IsBuilder(this)))
                StopRoadWork();
            if (expedition != null && expedition.Traveller == this)
            {
                expedition.Travel(this, movement, Speed, rest || coordinator.TradeOf(this) != Trade.Explorer);
                return;
            }
            if (Routine != null && Routine.IsChild)
            {
                if (rest) Routine.ReturnHome(movement);
                else { Routine.Wake(); Routine.Play(movement); }
                return;
            }
            if (!rest) Routine?.Wake();
            else if (Routine.Resting || Routine.Returning)
            {
                Routine.ReturnHome(movement);
                return;
            }
            if (specialWork != null && specialWork.ExitHallIfNeeded(!rest && coordinator != null && coordinator.IsResearcher(this))) return;
            if (Parcels > 0 && (!rest || Cargo == Freight.Flour || storage.FreeFoodSpace > 0))
            {
                var production = coordinator.GetComponent<VillageDevelopment>().Production;
                // A lower limit in transit must not tie up the village's only porter.
                if (Cargo != Freight.Flour && production.DeliverySpace(Cargo) == 0 && storage.FreeFoodSpace > 0)
                {
                    if (AtWorkshop(production.Source(Cargo)))
                    {
                        production.ReturnGoods(Cargo, Parcels);
                        GetComponent<VillagerVisual>()?.Unload(ParcelKind);
                        Parcels = 0;
                        Cargo = Freight.None;
                    }
                }
                else if (Cargo == Freight.Flour ? AtWorkshop(production.Bakery) : movement.MoveTo(storage.transform.position, Speed))
                {
                    var accepted = production.Deliver(Cargo, Parcels);
                    if (accepted > 0) GetComponent<VillagerVisual>()?.Unload(ParcelKind);
                    Parcels -= accepted;
                    if (Parcels == 0) Cargo = Freight.None;
                }
                return;
            }
            // Finish a crop delivery even if the worker has been reassigned after a field was removed.
            if (specialWork != null && specialWork.HasCargo && storage.FoodSpaceFor("agriculture") > 0 &&
                specialWork.Tick(false, false)) return;
            if (foodGathering != null && foodGathering.Tick(!rest && coordinator.IsGatherer(this) && carried == 0 &&
                (State == WorkerState.FindResource || State == WorkerState.Idle), rest)) return;
            if (stoneGathering != null && stoneGathering.Tick(!rest && coordinator.IsStoneGatherer(this) && carried == 0 &&
                (State == WorkerState.FindResource || State == WorkerState.Idle), rest)) return;
            if (Routine != null && Routine.Retired)
            {
                if (carried > 0 && storage.FreeWoodSpace > 0)
                {
                    if (movement.MoveTo(storage.transform.position, Speed)) DepositWood();
                }
                else if (rest) Routine.ReturnHome(movement);
                else Routine.Play(movement);
                return;
            }
            if (specialWork == null && coordinator.GetComponent<VillageDevelopment>() is VillageDevelopment development)
            {
                specialWork = gameObject.AddComponent<VillageSpecialWork>();
                specialWork.Initialize(development, movement, storage);
            }
            if (rest && (Routine.Sick || NeedsSleep) && !Routine.Returning && !Routine.Resting)
            {
                if (State == WorkerState.MoveToClearance || State == WorkerState.Clearing) AbandonPreparationJob();
                if (State == WorkerState.MoveToConstruction || State == WorkerState.Building) ReleaseConstructionClaim();
                ReleaseTreeReservation();
                State = WorkerState.FindResource;
                if (carried > 0 && storage.FreeWoodSpace > 0)
                {
                    if (movement.MoveTo(storage.transform.position, Speed)) DepositWood();
                    return;
                }
            }
            if (rest && (State == WorkerState.FindResource || State == WorkerState.Idle))
            {
                if (specialWork != null && !specialWork.HasCargo) specialWork.Tick(false, false);
                if (carried > 0 && storage.FreeWoodSpace > 0) GoToStorage();
                else Routine.ReturnHome(movement);
                return;
            }
            var available = carried == 0 && (State == WorkerState.FindResource || State == WorkerState.Idle);
            if (specialWork != null && specialWork.Tick(available && coordinator.IsFarmer(this),
                available && coordinator.IsResearcher(this))) return;
            if (available && coordinator.Forts?.HasWork == true && coordinator.IsBuilder(this) &&
                coordinator.Forts.Build(this, movement, Speed, ManualSeconds))
            {
                coordinator.CancelWaiting(this);
                return;
            }
            var trade = coordinator.TradeOf(this);
            if (available && trade != Trade.None)
            {
                coordinator.CancelWaiting(this);
                WorkTrade(trade);
                return;
            }
            switch (State)
            {
                case WorkerState.Idle:
                    State = WorkerState.FindResource;
                    break;
                case WorkerState.FindResource:
                    FindNextJob();
                    break;
                case WorkerState.MoveToResource:
                    MoveToReservedTree();
                    break;
                case WorkerState.Gathering:
                    GatherReservedLog();
                    break;
                case WorkerState.MoveToStorage:
                    MoveToStorage();
                    break;
                case WorkerState.Depositing:
                    DepositCargo();
                    break;
                case WorkerState.MoveToClearance:
                    MoveToClearance();
                    break;
                case WorkerState.Clearing:
                    ClearObstacle();
                    break;
                case WorkerState.MoveToRoad:
                    stateTimer += Time.deltaTime;
                    if (movement.MoveTo(targetPosition, Speed)) State = WorkerState.ImproveRoad;
                    else if (movement.Unreachable || stateTimer >= TravelTimeout)
                    {
                        road.retryAt = Time.time + 10f;
                        StopRoadWork();
                    }
                    break;
                case WorkerState.ImproveRoad:
                    if (coordinator.Roads.Advance(road, ManualSeconds)) StopRoadWork();
                    break;
                case WorkerState.MoveToConstruction:
                    MoveToConstruction();
                    break;
                case WorkerState.Building:
                    Build();
                    break;
            }
        }

        private void FindNextJob()
        {
            if (Time.time < nextDecisionTime) return;
            // A full depot must not keep every reassigned builder from clearing
            // the lot or spending the wood already stored for construction.
            if (carried > 0 && coordinator != null && coordinator.HasPendingConstruction &&
                coordinator.IsBuilder(this) &&
                (storage == null || storage.FreeWoodSpace == 0)) carried = 0;
            if (carried >= CarryCapacity)
            {
                if (storage != null && storage.FreeWoodSpace > 0) GoToStorage();
                else WaitForWork();
                return;
            }

            if (carried == 0 && coordinator != null &&
                coordinator.TryClaimPreparation(this, out var preparationSite, out preparationTree,
                    out preparationCell, out targetPosition))
            {
                construction = preparationSite;
                preparationWasTree = preparationTree != null;
                target = null;
                stateTimer = 0;
                State = WorkerState.MoveToClearance;
                return;
            }

            if (carried == 0 && coordinator != null &&
                coordinator.TryClaimBuilder(this, out var buildingSite, out targetPosition))
            {
                construction = buildingSite;
                target = null;
                stateTimer = 0;
                State = WorkerState.MoveToConstruction;
                return;
            }

            // Retry site jobs between segments, even if a site is currently waiting for materials.
            if (carried == 0 && coordinator != null && coordinator.IsBuilder(this) &&
                coordinator.Roads?.Claim(WorkerId) is VillageRoads.Segment segment)
            {
                road = segment;
                targetPosition = movement.FieldCellCenter(road.cell);
                stateTimer = 0;
                State = WorkerState.MoveToRoad;
                return;
            }

            if (coordinator != null && coordinator.TryReserveTree(this, out target, out targetPosition))
            {
                stateTimer = 0;
                State = WorkerState.MoveToResource;
                return;
            }

            if (carried > 0 && storage != null && storage.FreeWoodSpace > 0)
            {
                GoToStorage();
                return;
            }

            WaitForWork();
        }

        private void WaitForWork()
        {
            State = WorkerState.Idle;
            nextDecisionTime = Time.time + DecisionInterval;
        }

        private void MoveToReservedTree()
        {
            if (target == null || !target.IsReservedBy(WorkerId))
            {
                AbandonResourceJob();
                return;
            }

            stateTimer += Time.deltaTime;
            if (movement.MoveTo(targetPosition, Speed))
            {
                workTimer = 0;
                stateTimer = 0;
                State = WorkerState.Gathering;
            }
            else if (movement.Unreachable || stateTimer >= TravelTimeout)
            {
                AbandonResourceJob();
            }
        }

        private void GatherReservedLog()
        {
            if (target == null || !target.IsReservedBy(WorkerId))
            {
                AbandonResourceJob();
                return;
            }

            workTimer += ManualSeconds * storage.WorkRate(ForgedTool.Axes);
            stateTimer += Time.deltaTime;
            if (stateTimer >= GatherTimeout)
            {
                AbandonResourceJob();
                return;
            }

            if (workTimer >= GatherSeconds)
            {
                if (!target.TryHarvestReserved(WorkerId))
                {
                    AbandonResourceJob();
                    return;
                }

                carried++;
                target = null;
                if (carried >= CarryCapacity) GoToStorage();
                else State = WorkerState.FindResource;
            }
        }

        private void GoToStorage()
        {
            if (coordinator != null) coordinator.CancelWaiting(this);
            ReleaseTreeReservation();
            if (storage == null)
            {
                State = WorkerState.Idle;
                nextDecisionTime = Time.time + DecisionInterval;
                return;
            }

            targetPosition = coordinator != null ? coordinator.GetStorageApproach(this) : storage.transform.position;
            stateTimer = 0;
            State = WorkerState.MoveToStorage;
        }

        private void MoveToStorage()
        {
            if (storage == null)
            {
                State = WorkerState.Idle;
                nextDecisionTime = Time.time + DecisionInterval;
                return;
            }

            stateTimer += Time.deltaTime;
            if (movement.MoveTo(targetPosition, Speed)) State = WorkerState.Depositing;
            else if (movement.Unreachable || stateTimer >= TravelTimeout) State = WorkerState.FindResource;
        }

        private bool DepositWood()
        {
            if (storage == null || !storage.Deposit(ref carried)) return false;
            GetComponent<VillagerVisual>()?.Unload(CargoKind.Wood);
            return true;
        }

        private void DepositCargo()
        {
            if (DepositWood())
            {
                State = WorkerState.FindResource;
                return;
            }

            WaitForWork();
        }

        private void MoveToClearance()
        {
            if (construction == null || !construction.IsPreparationClaimedBy(WorkerId) ||
                (preparationWasTree && (preparationTree == null || !preparationTree.IsReservedBy(WorkerId))))
            {
                AbandonPreparationJob();
                return;
            }

            stateTimer += Time.deltaTime;
            if (movement.MoveTo(targetPosition, Speed))
            {
                workTimer = 0;
                stateTimer = 0;
                State = WorkerState.Clearing;
            }
            else if (movement.Unreachable || stateTimer >= TravelTimeout) AbandonPreparationJob();
        }

        private void ClearObstacle()
        {
            if (construction == null || !construction.IsPreparationClaimedBy(WorkerId) ||
                (preparationWasTree && (preparationTree == null || !preparationTree.IsReservedBy(WorkerId))))
            {
                AbandonPreparationJob();
                return;
            }

            workTimer += ManualSeconds;
            stateTimer += Time.deltaTime;
            if (stateTimer >= GatherTimeout)
            {
                AbandonPreparationJob();
                return;
            }
            if (workTimer < GatherSeconds) return;

            if (preparationTree != null)
            {
                if (!preparationTree.TryHarvestReserved(WorkerId))
                {
                    AbandonPreparationJob();
                    return;
                }
                // Recovered wood goes to the shared ledger when there is room.
                // An overflowing log is discarded so a full depot cannot stall the site.
                if (storage != null && storage.FreeWoodSpace > 0)
                {
                    var recoveredLog = 1;
                    storage.Deposit(ref recoveredLog, "clearance");
                }
            }
            else if (!construction.TryClearDecoration(WorkerId, preparationCell))
            {
                AbandonPreparationJob();
                return;
            }

            construction.ReleasePreparation(WorkerId);
            preparationTree = null;
            preparationWasTree = false;
            construction = null;
            State = WorkerState.FindResource;
        }

        private void AbandonPreparationJob()
        {
            if (construction != null) construction.ReleasePreparation(WorkerId);
            preparationTree = null;
            preparationWasTree = false;
            construction = null;
            State = WorkerState.FindResource;
            nextDecisionTime = Time.time + DecisionInterval;
        }

        private void MoveToConstruction()
        {
            if (construction == null || !construction.IsClaimedBy(WorkerId))
            {
                ReleaseConstructionClaim();
                State = WorkerState.FindResource;
                return;
            }

            stateTimer += Time.deltaTime;
            if (movement.MoveTo(targetPosition, Speed))
            {
                if (construction.State == ConstructionState.NotStarted && !construction.TryStart(WorkerId))
                {
                    ReleaseConstructionClaim();
                    State = WorkerState.FindResource;
                }
                else
                {
                    workTimer = 0;
                    State = construction.IsComplete ? WorkerState.FindResource : WorkerState.Building;
                }
            }
            else if (movement.Unreachable || stateTimer >= TravelTimeout)
            {
                ReleaseConstructionClaim();
                State = WorkerState.FindResource;
                nextDecisionTime = Time.time + DecisionInterval;
            }
        }

        private void Build()
        {
            if (construction == null || construction.IsComplete)
            {
                State = WorkerState.FindResource;
                return;
            }

            if (!construction.AdvanceBuild(WorkerId, ManualSeconds))
            {
                State = WorkerState.FindResource;
                return;
            }

            if (construction.IsComplete)
            {
                construction = null;
                State = WorkerState.FindResource;
            }
        }

        private void AbandonResourceJob()
        {
            if (movement != null && movement.Unreachable && target != null)
            {
                unreachableTree = target;
                unreachableTreeUntil = Time.time + 10f;
            }
            ReleaseTreeReservation();
            target = null;
            if (carried > 0 && storage != null) GoToStorage();
            else
            {
                State = WorkerState.FindResource;
                nextDecisionTime = Time.time + DecisionInterval;
            }
        }

        private void ReleaseTreeReservation()
        {
            if (target != null) target.ReleaseReservation(WorkerId);
            target = null;
        }

        private void ReleaseConstructionClaim()
        {
            if (construction != null) construction.ReleaseBuilder(WorkerId);
            construction = null;
            // A later claim must retry against the current obstacles rather than reuse a failed route.
            if (movement != null) movement.ClearRoute();
        }

        private void StopRoadWork()
        {
            if (road == null) return;
            road.owner = 0;
            road = null;
            movement.ClearRoute();
            State = WorkerState.FindResource;
        }

        private void OnDisable()
        {
            StopRoadWork();
            if (coordinator != null) coordinator.ReleaseWorker(this);
        }
    }
}
