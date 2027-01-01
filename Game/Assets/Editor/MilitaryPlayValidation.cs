using System;
using System.Linq;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MilitaryPlayValidation
{
    private static double started;
    private static int attempts, original, step;
    private static int guard, militia;
    private static float training;

    private static bool tiredArcher;
    public static void RunTiredArcher()
    {
        tiredArcher = true;
        Run();
    }

    private static bool logistics;
    public static void RunLogistics()
    {
        logistics = true;
        Run();
    }

    private static void CheckLogistics(PrototypeBootstrap village, WorkerController sentry, MilitaryCompany group)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var food = village.Resources;
        var pop = village.Population;
        var supply = typeof(MilitaryCompany).GetMethod("AdvanceSupply", flags);
        void TickSupply() => supply.Invoke(group, new object[] { village });
        if (step == 3)
        {
            if (sentry.Routine.ShouldRest || !group.CanPack) return;
            Require(group.DispatchSupplies(village) == 1 && group.Provisions == 1 && group.InTransit == 0 &&
                group.DispatchSupplies(village) == 0, "pack at garrison");
            var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
            var center = map.WorldToCell(village.VillageCenter);
            var survey = typeof(VillageExploration).GetMethod("Survey", flags);
            foreach (var direction in new[] { Vector3Int.up, Vector3Int.down, Vector3Int.right, Vector3Int.left })
                survey.Invoke(village.Exploration, new object[] { center + direction * 11 });
            group.AutomaticSupply = false;
            Require((from x in Enumerable.Range(-14, 29) from y in Enumerable.Range(-14, 29)
                where x*x+y*y >= 144 && x*x+y*y <= 196 select center + new Vector3Int(x, y))
                .Any(cell => group.Deploy(Formation.Line, cell)), "distant post");
            typeof(VillageLife).GetMethod("Advance", flags).Invoke(village.Life,
                new object[] { (23 - village.Life.Hour) * VillageLife.DaySeconds / 24 });
            step++;
        }
        else if (step == 4)
        {
            if (!sentry.Routine.InBarracks || group.FieldStrength == 0) return;
            Require(pop.FieldFoodPerMinute == .5f, "field maintenance forecast");
            var fatigue = typeof(WorkerController).GetField("fatigue", flags);
            fatigue.SetValue(sentry, 60f);
            typeof(WorkerController).GetMethod("AdvanceEnergy", flags).Invoke(sentry, new object[] { 4f });
            Require(sentry.Energy == 47, "barracks recovery");
            int initial = group.Morale;
            for (int i = 0; i < 2 * MilitaryCompany.SecondsPerRation; i++) TickSupply();
            Require(group.OutOfSupply && group.Morale == initial - 10, "field shortage");
            Require(food.ConsumeFood(food.StoredFood - pop.ArrivalReserve) && group.DispatchSupplies(village) == 0,
                "civilian reserve protected");
            food.DepositFood(10);
            int before = food.StoredFood;
            Require(group.DispatchSupplies(village) == 1 && group.DispatchSupplies(village) == 0 &&
                food.StoredFood == before - 1 && group.DeliverySeconds == group.FieldDistance, "charge dispatch once");
            TickSupply();
            health = group.DeliverySeconds;
            original = village.GetInstanceID();
            var save = village.GetComponent<VillageSave>();
            Require(save.SaveVillage() && save.LoadVillage(), "reload during delivery");
            step++;
        }
        else if (step == 5)
        {
            Require(sentry.Routine.InBarracks && !group.AutomaticSupply && group.InTransit == 1 &&
                group.DeliverySeconds == health, "saved quarters and shipment");
            int before = food.StoredFood;
            for (int i = 0; i < health; i++) TickSupply();
            Require(!group.OutOfSupply && group.InTransit == 0 && group.Provisions == 0 &&
                food.StoredFood == before, "delivery pays overdue ration once");
            group.AutomaticSupply = true;
            TickSupply();
            Require(group.InTransit == 1 && food.StoredFood == before - 1, "automatic replenishment");
            group.Recall();
            for (int i = 0; i < 130; i++) TickSupply();
            Require(group.FieldStrength == 0 && group.Provisions == 1 && food.StoredFood == before - 1,
                "recall preserves dispatched provisions and ends field cost");
            Debug.Log("LOGISTICS_PASS barracks sleep, recovery, field supply, reserve, reload, automatic dispatch and recall");
            EditorApplication.Exit(0);
        }
    }

    private static bool alert;
    public static void RunAlert()
    {
        alert = true;
        Run();
    }

    private static bool morale;
    public static void RunMorale()
    {
        morale = true;
        Run();
    }

    private static bool energy;
    public static void RunEnergy()
    {
        energy = true;
        Run();
    }

    private static bool rotation;
    public static void RunRotation()
    {
        rotation = true;
        Run();
    }

    private static bool nightWatch;
    public static void RunNightWatch()
    {
        nightWatch = true;
        Run();
    }

    private static bool companies, army;
    public static void RunArmy()
    {
        army = true;
        Run();
    }
    private static Vector3Int a, b;
    private static int[] roster;

    private static bool combat;
    private static int enemyHealth, health;
    public static void RunCombat()
    {
        combat = true;
        Run();
    }

    public static void RunCompanies()
    {
        companies = true;
        Run();
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use a batch validation copy.");
        EditorSceneManager.OpenScene("Assets/Scenes/IslandBiomeDemo.unity");
        var world = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>());
        world.FindProperty("randomizeSeedOnPlay").boolValue = false;
        world.FindProperty("seed").intValue = 1234;
        world.ApplyModifiedPropertiesWithoutUndo();
        started = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new Exception("Military " + step + " · " + message);
    }

    private static void Tick()
    {
        try
        {
            Require(EditorApplication.timeSinceStartup - started < 150, "timeout");
            if (!Application.isPlaying) return;
            EditorApplication.QueuePlayerLoopUpdate();
            var v = UnityEngine.Object.FindFirstObjectByType<PrototypeBootstrap>();
            if (v == null || v.GetInstanceID() == original) return;
            if (!v.VillageStarted)
            {
                if (original == 0) DevelopmentPlayValidation.TryLanding(v, Camera.main.transform.position, ref attempts);
                return;
            }
            if (alert) { CheckAlert(v); return; }
            if (morale) { CheckMorale(v); return; }
            if (energy) { CheckEnergy(v); return; }
            if (rotation) { CheckRotation(v); return; }
            if (nightWatch) { CheckNightWatch(v); return; }
            if (charge) { CheckCharge(v); return; }
            if (cavalry) { CheckCavalry(v); return; }
            if (combat) { CheckCombat(v); return; }
            if (army) { CheckArmy(v); return; }
            if (companies) { CheckCompanies(v); return; }
            var jobs = v.Jobs;
            var production = v.Development.Production;
            var save = v.GetComponent<VillageSave>();
            var depot = v.Resources;
            v.Population.SetArrivalsAllowed(false);
            if (depot.StoredFood < 10) depot.DepositFood(10);
            Time.timeScale = 8;
            WorkerController Find(Trade role) => jobs.Workers.First(w => jobs.TradeOf(w) == role);
            if (logistics && step >= 3)
            {
                CheckLogistics(v, Find(Trade.Guard), Find(Trade.Militia).Company);
                return;
            }
            if (step == 0)
            {
                Require(!v.Development.Build(VillageBuilding.Barracks) && !production.Assign(Trade.Guard, true), "era gates");
                Require(jobs.TrySetAssignments(0, 1, 0, 0), "builder");
                Require(production.Assign(Trade.Militia, true) && production.Assign(Trade.Militia, true), "mobilise");
                Require(jobs.Unassigned == 0 && !production.Assign(Trade.Militia, true) &&
                    !jobs.TrySetAssignments(0, 2, 0, 0), "no double assignments");
                militia = Find(Trade.Militia).Routine.EconomyId;
                Require(production.Assign(Trade.Militia, false) && jobs.Unassigned == 1, "release");
                original = v.GetInstanceID();
                Require(save.SaveVillage() && save.LoadVillage(), "reload first era");
                step++;
            }
            else if (step == 1)
            {
                Require(Find(Trade.Militia).Routine.EconomyId == militia && jobs.Builders == 1, "militia restored");
                typeof(VillageDevelopment).GetProperty("Era").SetValue(v.Development, 2);
                depot.TryDeposit(depot.FreeWoodSpace);
                depot.DepositStone(10);
                Require(v.Development.Build(VillageBuilding.Barracks), "authorize barracks");
                Require(!v.Development.Build(VillageBuilding.Barracks) && !production.Assign(Trade.Guard, true), "unfinished or duplicate");
                step++;
            }
            else if (step == 2)
            {
                depot.TryDeposit(depot.FreeWoodSpace);
                depot.DepositStone(10);
                if (!production.Barracks.IsComplete) return;
                Require(Resources.Load<Sprite>("Buildings/barracks") != null, "barracks artwork");
                Require(production.Assign(Trade.Guard, true), "recruit");
                guard = Find(Trade.Guard).Routine.EconomyId;
                Require(jobs.TrySetAssignments(0, 0, 0, 0) && guard != militia &&
                    Find(Trade.Militia).Routine.EconomyId == militia && Find(Trade.Guard).Routine.EconomyId == guard,
                    "preserve people when civilian crews shift");
                step++;
            }
            else if (step == 3)
            {
                var active = typeof(WorkerController).GetProperty("ActiveTrade",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if ((Trade)active.GetValue(Find(Trade.Guard)) != Trade.Guard ||
                    (Trade)active.GetValue(Find(Trade.Militia)) != Trade.Militia) return;
                original = v.GetInstanceID();
                Require(save.SaveVillage() && save.LoadVillage(), "reload barracks");
                step++;
            }
            else if (step == 4)
            {
                Require(production.Barracks.IsComplete && jobs.Unassigned == 1 &&
                    Find(Trade.Militia).Routine.EconomyId == militia && Find(Trade.Guard).Routine.EconomyId == guard,
                    "restored soldiers");
                Require(production.Assign(Trade.Militia, false) && Find(Trade.Guard).Routine.EconomyId == guard &&
                    production.Assign(Trade.Guard, false) && jobs.Unassigned == 3, "demobilise");
                Require(!production.SetTraining(Trade.Militia, true), "no drill without grounds");
                Require(jobs.TrySetAssignments(0, 1, 0, 0), "military works");
                typeof(ResourceLedger).GetProperty("CopperIngots").SetValue(depot, 1);
                typeof(ResourceLedger).GetProperty("IronIngots").SetValue(depot, 1);
                typeof(ResourceLedger).GetProperty("Charcoal").SetValue(depot, 2);
                step++;
            }
            else if (step == 5)
            {
                depot.TryDeposit(depot.FreeWoodSpace);
                depot.DepositStone(10);
                var smithy = production.Smithy;
                foreach (var kind in new[] { VillageBuilding.Forge, VillageBuilding.Armory, VillageBuilding.TrainingGround })
                {
                    var site = jobs.Constructions.FirstOrDefault(b => b.Kind == kind);
                    if (site == null)
                    {
                        if (kind == VillageBuilding.Armory)
                            Require(!smithy.Commission(ForgedTool.Spear, ToolMetal.Copper), "no armory");
                        Require(v.Development.Build(kind) && !v.Development.Build(kind), "unique " + kind);
                        return;
                    }
                    if (!site.IsComplete) return;
                }
                Require(jobs.TrySetAssignments(0, 0, 0, 0) && production.Assign(Trade.Smith, true) &&
                    production.Assign(Trade.Militia, true), "smith and trainee");
                Require(smithy.Commission(ForgedTool.Spear, ToolMetal.Copper) &&
                    !depot.TryConsumeCopper(1, true) && !smithy.Commission(ForgedTool.Axes, ToolMetal.Iron),
                    "shared forge and reserved ingot");
                step++;
            }
            else if (step == 6)
            {
                if (Find(Trade.Militia).Spear != ToolMetal.Copper) return;
                Require(depot.Charcoal == 1 && depot.CopperIngots == 0 &&
                    production.Smithy.Commission(ForgedTool.Cuirass, ToolMetal.Iron) &&
                    production.SetTraining(Trade.Militia, true), "spear delivered, drill ordered");
                step++;
            }
            else if (step == 7)
            {
                var soldier = Find(Trade.Militia);
                if (soldier.Cuirass != ToolMetal.Iron || soldier.TrainingLevel < 1) return;
                Require(depot.Charcoal == 0 && depot.IronIngots == 0 && !production.Smithy.HasMetalTools, "metal consumed, civilian tools unchanged");
                training = soldier.DrillSeconds;
                original = v.GetInstanceID();
                Require(save.SaveVillage() && save.LoadVillage(), "reload equipment");
                step++;
            }
            else if (step == 8)
            {
                var soldier = Find(Trade.Militia);
                Require(soldier.Spear == ToolMetal.Copper && soldier.Cuirass == ToolMetal.Iron &&
                    soldier.DrillSeconds >= training - .01f && jobs.Staffed(Trade.Smith) &&
                    production.TrainingEnabled(Trade.Militia), "saved equipment and training");
                Require(production.SetTraining(Trade.Militia, false) && production.Assign(Trade.Militia, false) &&
                    soldier.Spear == ToolMetal.None && soldier.Cuirass == ToolMetal.None && soldier.TrainingLevel >= 1,
                    "equipment returned, experience retained");
                Require(production.Assign(Trade.Guard, true) && production.SetTraining(Trade.Guard, true), "reissue");
                step++;
            }
            else if (step == 9)
            {
                var soldier = Find(Trade.Guard);
                if (soldier.TrainingLevel < 2 || soldier.Drilling) return;
                Require(soldier.Spear == ToolMetal.Copper && soldier.Cuirass == ToolMetal.Iron, "reissued equipment");
                Require(soldier.Company.Specialty == Infantry.Spearmen && soldier.Reach > 2 &&
                    soldier.Company.Equipped == 1 && soldier.StrikeDamage == 21, "equipped spearman");
                Require(Resources.Load<Sprite>("Buildings/copper_sword") != null &&
                    Resources.Load<Sprite>("Buildings/iron_sword") != null, "sword sprites");
                typeof(ResourceLedger).GetProperty("CopperIngots").SetValue(depot, 1);
                typeof(ResourceLedger).GetProperty("IronIngots").SetValue(depot, 1);
                typeof(ResourceLedger).GetProperty("Charcoal").SetValue(depot, 2);
                Require(soldier.Company.Specialize(Infantry.Swordsmen) &&
                    production.Smithy.Commission(ForgedTool.Sword, ToolMetal.Copper), "order sword");
                step++;
            }
            else if (step == 10)
            {
                var soldier = Find(Trade.Guard);
                if (soldier.Sword != ToolMetal.Copper) return;
                Require(soldier.Spear == ToolMetal.None && soldier.Reach < 1.5f && soldier.StrikePeriod == 1.2f &&
                    soldier.Protection == 12 && soldier.Company.Equipped == 1 &&
                    production.Smithy.Commission(ForgedTool.Sword, ToolMetal.Iron), "swordsman and upgrade");
                step++;
            }
            else if (step == 11)
            {
                var soldier = Find(Trade.Guard);
                if (soldier.Sword != ToolMetal.Iron) return;
                Require(depot.Charcoal == 0 && depot.IronIngots == 0 && depot.CopperIngots == 0 &&
                    soldier.Company.Specialize(Infantry.Heavy) && soldier.HeavyEquipped &&
                    soldier.MarchFactor < 1 && soldier.StrikePeriod == WorkerController.StrikeInterval &&
                    soldier.GateDamage == 17 && soldier.Protection == 15, "heavy equipment and stats");
                original = v.GetInstanceID();
                Require(save.SaveVillage() && save.LoadVillage(), "reload heavy guard");
                step++;
            }
            else if (step == 12)
            {
                var soldier = Find(Trade.Guard);
                Require(soldier.Company.Specialty == Infantry.Heavy && soldier.Sword == ToolMetal.Iron &&
                    soldier.HeavyEquipped && soldier.Company.Specialize(Infantry.Spearmen), "restore heavy and change");
                step++;
            }
            else if (step == 13)
            {
                var soldier = Find(Trade.Guard);
                if (soldier.Spear != ToolMetal.Copper) return;
                Require(soldier.Sword == ToolMetal.None && !soldier.HeavyEquipped &&
                    soldier.Company.Specialize(Infantry.Swordsmen), "reclaim old spear");
                step++;
            }
            else if (step == 14)
            {
                var soldier = Find(Trade.Guard);
                if (soldier.Sword != ToolMetal.Iron) return;
                Require(production.Assign(Trade.Guard, false) && soldier.Weapon == ToolMetal.None, "return sword");
                Require(Resources.Load<Sprite>("Buildings/bow") != null && Resources.Load<Sprite>("Buildings/arrow") != null, "archery artwork");
                depot.TryDeposit(depot.FreeWoodSpace);
                int wood = depot.StoredWood;
                Require(production.Assign(Trade.Guard, true) && Find(Trade.Guard).Company.Specialize(Infantry.Archers) &&
                    !production.Smithy.Commission(ForgedTool.Bow, ToolMetal.Iron) &&
                    production.Smithy.Commission(ForgedTool.Bow, ToolMetal.None) && depot.StoredWood == wood - 2,
                    "wooden bow order");
                original = v.GetInstanceID();
                Require(save.SaveVillage() && save.LoadVillage(), "reload bow order");
                step++;
            }
            else if (step == 15)
            {
                var archer = Find(Trade.Guard);
                if (!archer.Bow) return;
                int wood = depot.StoredWood;
                Require(archer.Weapon == ToolMetal.None && archer.Arrows == 0 && !archer.EquippedForRole &&
                    production.Smithy.Commission(ForgedTool.Arrows, ToolMetal.None) && depot.StoredWood == wood - 1,
                    "empty bow and arrow order");
                step++;
            }
            else if (step == 16)
            {
                var archer = Find(Trade.Guard);
                if (!archer.EquippedForRole) return;
                var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
                var center = map.WorldToCell(v.VillageCenter);
                var squad = archer.Company;
                var line = (from x in Enumerable.Range(-9, 19) from y in Enumerable.Range(-9, 19)
                    let cell = center + new Vector3Int(x, y)
                    where Enumerable.Range(0, 5).All(i => squad.CanStand(cell + Vector3Int.up * i, Formation.Line))
                    orderby x*x+y*y select cell).First();
                Require(squad.Arrows == 12 && squad.Deploy(Formation.Line, line), "full quiver and deployment");
                step++;
            }
            else if (step == 17)
            {
                Time.timeScale = 1;
                var archer = Find(Trade.Guard);
                if (!v.Battle.Intercept(archer.Company)) return;
                if (tiredArcher)
                    typeof(WorkerController).GetField("fatigue", System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.NonPublic).SetValue(archer, 85f);
                step++;
            }
            else if (step == 18)
            {
                Time.timeScale = 1;
                var archer = Find(Trade.Guard);
                if (archer.Arrows == 12) return;
                Require(archer.Arrows == 11 && archer.Vitality == 100 && v.Battle.EnemyHealth == Skirmish.MaxHealth,
                    "one shot in flight before contact");
                original = v.GetInstanceID();
                Require(save.SaveVillage() && save.LoadVillage(), "save mid-flight");
                step++;
            }
            else if (step == 19)
            {
                Time.timeScale = 1;
                var archer = Find(Trade.Guard);
                Require(archer.Bow && archer.Arrows == 11 && archer.Company.Specialty == Infantry.Archers, "saved ammunition");
                if (v.Battle.EnemyHealth == Skirmish.MaxHealth) return;
                int power = 12 + 3 * archer.TrainingLevel;
                if (tiredArcher)
                {
                    Require(archer.Energy < 20, "archer exhaustion restored");
                    power = Mathf.RoundToInt(power * .6f);
                    Debug.Log($"TIRED_ARCHER impact={Skirmish.MaxHealth - v.Battle.EnemyHealth} expected={power}");
                }
                Require(v.Battle.EnemyHealth == Skirmish.MaxHealth - power && archer.Vitality == 100,
                    "delayed impact once after reload");
                archer.Company.Recall();
                step++;
            }
            else if (step == 20)
            {
                var archer = Find(Trade.Guard);
                if (archer.Arrows != 12) return;
                Require(production.Assign(Trade.Guard, false) && !archer.Bow && archer.Arrows == 0 &&
                    production.Assign(Trade.Militia, true) && Find(Trade.Militia).Company.Specialize(Infantry.Archers),
                    "return bow and remaining ammunition");
                step++;
            }
            else if (step == 21)
            {
                if (Find(Trade.Militia).Arrows != 12) return;
                Debug.Log("MILITARY_PASS barracks, forge, infantry, archery, flight reload, impact, resupply and reissue");
                EditorApplication.Exit(0);
            }
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }

    private static bool charge;
    public static void RunCharge()
    {
        charge = true;
        Run();
    }

    private static void CheckCharge(PrototypeBootstrap village)
    {
        var jobs = village.Jobs;
        var dev = village.Development;
        var stock = village.Resources;
        var production = dev.Production;
        village.Population.SetArrivalsAllowed(false);
        if (stock.StoredFood < 10) stock.DepositFood(10);
        Time.timeScale = step < 3 ? 8 : 1;
        if (step == 0)
        {
            typeof(VillageDevelopment).GetProperty("Era").SetValue(dev, 2);
            typeof(ResourceLedger).GetProperty("CopperIngots").SetValue(stock, 1);
            typeof(ResourceLedger).GetProperty("Charcoal").SetValue(stock, 1);
            Require(jobs.TrySetAssignments(0, 1, 0, 0), "builder");
            step++;
        }
        if (step == 1)
        {
            stock.TryDeposit(stock.FreeWoodSpace);
            stock.DepositStone(10);
            foreach (var kind in new[] { VillageBuilding.Stable, VillageBuilding.Forge, VillageBuilding.Armory })
            {
                var site = jobs.Constructions.FirstOrDefault(c => c.Kind == kind);
                if (site == null) { Require(dev.Build(kind), "build " + kind); return; }
                if (!site.IsComplete) return;
            }
            Require(jobs.TrySetAssignments(0, 0, 0, 0) && production.Assign(Trade.Smith, true) &&
                production.Assign(Trade.Militia, true) && production.Smithy.Commission(ForgedTool.Spear, ToolMetal.Copper) &&
                stock.DepositFood(2, "agriculture") == 2 && production.PrepareHorses(1) &&
                jobs.Companies.Single().Specialize(Infantry.Cavalry), "equip rider");
            step++;
        }
        var squad = jobs.Companies.Single();
        var rider = squad.Member(0);
        if (step == 2)
        {
            if (squad.Equipped != 1) return;
            var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
            var center = map.WorldToCell(village.VillageCenter);
            a = (from x in Enumerable.Range(-9, 19) from y in Enumerable.Range(-9, 19)
                 let cell = center + new Vector3Int(x, y)
                 where Enumerable.Range(0, 5).All(i => squad.CanStand(cell + Vector3Int.up * i, Formation.Line))
                 orderby x*x+y*y select cell).First();
            Require(!squad.SetCharge(true) && squad.Deploy(Formation.Line, a) && squad.SetCharge(true), "arm at post");
            step++;
        }
        else if (step == 3)
        {
            if (village.Battle.Intercept(squad)) step++;
        }
        else if (step == 4)
        {
            if (!rider.Charging) return;
            Require(village.Battle.EnemyHealth == Skirmish.MaxHealth, "wind-up precedes impact");
            var save = village.GetComponent<VillageSave>();
            original = village.GetInstanceID();
            Require(save.SaveVillage() && save.LoadVillage(), "reload during run");
            step++;
        }
        else if (step == 5)
        {
            Require(squad.ChargeEnabled && village.Battle.Company == squad, "charge restored");
            if (village.Battle.EnemyHealth == Skirmish.MaxHealth) return;
            Require(village.Battle.EnemyHealth == Skirmish.MaxHealth - rider.StrikeDamage - 18 &&
                !rider.Charging, "single mounted impact");
            squad.Recall();
            Require(!squad.ChargeEnabled && squad.Specialize(Infantry.Spearmen) && !squad.SetCharge(true) &&
                squad.Deploy(Formation.Line, a), "recall clears stance");
            step++;
        }
        else if (step is 6 or 7)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            if ((float)typeof(WorkerController).GetProperty("AttackDelay", flags).GetValue(rider) > 0 ||
                (Trade)typeof(WorkerController).GetProperty("ActiveTrade", flags).GetValue(rider) != squad.Role) return;
            TestCentaur(village, squad, step == 6);
            if (step == 6)
            {
                Require(squad.Deploy(Formation.Line, a, turns: 2), "turn backs to charging centaur");
                step++;
                return;
            }
            Debug.Log("CHARGE_PASS mounted impact, reload, recall, frontal spear defense and exposed rear");
            EditorApplication.Exit(0);
        }
    }

    private static void TestCentaur(PrototypeBootstrap village, MilitaryCompany squad, bool facing)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var front = typeof(PrototypeBootstrap).GetProperty("Front", flags).GetValue(village);
        front.GetType().GetMethod("Refresh", flags).Invoke(front, new object[] { village.Jobs.Companies });
        var city = new ForeignCity(1234, 2, 0);
        var cell = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap.GetCellCenterWorld(a + Vector3Int.up * 4);
        var column = typeof(ForeignRaid).GetMethod("Muster", System.Reflection.BindingFlags.Static |
            System.Reflection.BindingFlags.NonPublic).Invoke(null, new object[] { city, (Vector2)cell });
        var raid = (ForeignRaid)Activator.CreateInstance(typeof(ForeignRaid), flags, null, new object[] { village, city, column }, null);
        var advance = typeof(ForeignRaid).GetMethod("Advance", flags);
        var leader = ((Array)column.GetType().GetField("troops").GetValue(column)).GetValue(0);
        int before = squad.Member(0).Vitality;
        for (int i = 0; i < 18; i++) advance.Invoke(raid, new object[] { .05f });
        int hp = (int)leader.GetType().GetField("health").GetValue(leader);
        Require(hp == raid.Health - squad.Member(0).StrikeDamage - (facing ? 12 : 0), "spear counter " + hp);
        Require(before - squad.Member(0).Vitality == (facing ? 0 : 30), "directional protection");
        var clear = typeof(ForeignRaid).GetMethod("Clear", flags);
        clear.Invoke(raid, null);
        if (facing) return;

        // Isolate the third centaur and reload between release and impact.
        var muster = typeof(ForeignRaid).GetMethod("Muster", System.Reflection.BindingFlags.Static |
            System.Reflection.BindingFlags.NonPublic);
        column = muster.Invoke(null, new object[] { city, (Vector2)cell });
        var troops = (Array)column.GetType().GetField("troops").GetValue(column);
        for (int i = 0; i < troops.Length; i++)
            leader.GetType().GetField("delay").SetValue(troops.GetValue(i), i == 2 ? 0f : 5f);
        leader.GetType().GetField("cooldown").SetValue(troops.GetValue(2), 0f);
        ForeignRaid Spawn() => (ForeignRaid)Activator.CreateInstance(typeof(ForeignRaid), flags, null,
            new object[] { village, city, column }, null);
        raid = Spawn();
        before = squad.Member(0).Vitality;
        advance.Invoke(raid, new object[] { .05f });
        Require(raid.Arrows == 3 && before == squad.Member(0).Vitality, "centaur arrow in flight");
        clear.Invoke(raid, null);
        column = JsonUtility.FromJson(JsonUtility.ToJson(column), column.GetType());
        raid = Spawn();
        troops = (Array)column.GetType().GetField("troops").GetValue(column);
        var archer = troops.GetValue(2);
        var body = (SpriteRenderer)archer.GetType().GetField("body", flags).GetValue(archer);
        var weapon = (SpriteRenderer)archer.GetType().GetField("spear", flags).GetValue(archer);
        Require(body.sprite != null && weapon.sprite == Resources.Load<Sprite>("Buildings/bow") &&
            weapon.transform.localPosition.x != 0, "pose initialized on reload");
        advance.Invoke(raid, new object[] { .4f });
        advance.Invoke(raid, new object[] { .1f });
        Require(raid.Arrows == 3 && before - squad.Member(0).Vitality == 12 - squad.Member(0).Protection,
            "centaur arrow hits once after reload");
        for (int arrows = 2; arrows >= 0; arrows--)
        {
            leader.GetType().GetField("cooldown").SetValue(archer, 0f);
            advance.Invoke(raid, new object[] { .05f });
            Require(raid.Arrows == arrows, "centaur quiver");
            advance.Invoke(raid, new object[] { .4f });
        }
        var run = leader.GetType().GetField("charge").GetValue(archer);
        Require((bool)run.GetType().GetField("moving").GetValue(run) &&
            weapon.sprite == Resources.Load<Sprite>("Buildings/copper_spear") &&
            Mathf.Abs(weapon.transform.localPosition.x) > .5f && body.flipX == weapon.flipX,
            "empty quiver enables charge and switches to raised spear");
        clear.Invoke(raid, null);
        city = new ForeignCity(1234, 0, 0);
        column = muster.Invoke(null, new object[] { city, (Vector2)cell });
        troops = (Array)column.GetType().GetField("troops").GetValue(column);
        raid = Spawn();
        leader = troops.GetValue(0);
        var shield = troops.GetValue(2);
        var shoot = typeof(ForeignRaid).GetMethod("Shoot", flags);
        int TowerHit()
        {
            var health = leader.GetType().GetField("health");
            int initial = (int)health.GetValue(leader);
            shoot.Invoke(raid, new object[] { leader, (Vector2)cell + Vector2.left });
            return initial - (int)health.GetValue(leader);
        }
        Require(TowerHit() == 14, "shield not deployed");
        shield.GetType().GetField("delay").SetValue(shield, 0f);
        Require(TowerHit() == 11, "shield protects nearby troops");
        shield.GetType().GetField("position").SetValue(shield, (Vector2)cell + Vector2.left * 3);
        Require(TowerHit() == 14, "out of shield range");
        clear.Invoke(raid, null);
        Debug.Log("DOCTRINES_PASS shield range, centaur ranged attack and reload");
    }

    private static bool cavalry;
    public static void RunCavalry()
    {
        cavalry = true;
        Run();
    }

    private static void CheckCavalry(PrototypeBootstrap village)
    {
        var dev = village.Development;
        var production = dev.Production;
        var jobs = village.Jobs;
        var store = village.Resources;
        var save = village.GetComponent<VillageSave>();
        village.Population.SetArrivalsAllowed(false);
        if (store.StoredFood < 10) store.DepositFood(10);
        Time.timeScale = 6;
        if (step == 0)
        {
            Require(!dev.Build(VillageBuilding.Stable) && !production.PrepareHorses(1), "stable gates");
            Require(jobs.TrySetAssignments(0, 1, 0, 0), "builder");
            typeof(VillageDevelopment).GetProperty("Era").SetValue(dev, 2);
            store.TryDeposit(store.FreeWoodSpace);
            store.DepositStone(10);
            Require(dev.Build(VillageBuilding.Stable) && !dev.Build(VillageBuilding.Stable) &&
                !production.PrepareHorses(1), "authorize one stable");
            step++;
            return;
        }
        if (step == 1)
        {
            store.TryDeposit(store.FreeWoodSpace);
            store.DepositStone(10);
            if (!production.Stable.IsComplete) return;
            Require(Resources.Load<Sprite>("Buildings/stable") != null && Enumerable.Range(0, 5).All(i =>
                Resources.Load<Sprite>("VillagerPng/rider_" + i) is Sprite frame && frame.pivot.y < 2), "rider and stable artwork");
            Require(jobs.TrySetAssignments(0, 0, 0, 0) && production.RecruitBatch(Trade.Militia, 2) == 2, "riders");
            Require(jobs.Companies.Single().Specialize(Infantry.Cavalry) && !production.PrepareHorses(1) &&
                store.DepositFood(2, "agriculture") == 2 && !production.PrepareHorses(8) &&
                production.PrepareHorses(1) && store.GrainStock == 0, "fund one mount");
            step++;
            return;
        }
        var group = jobs.Companies.Single();
        if (step == 2)
        {
            if (production.HorseProgress < .2f) return;
            training = production.HorseProgress;
            original = village.GetInstanceID();
            Require(save.SaveVillage() && save.LoadVillage(), "reload training");
            step++;
        }
        else if (step == 3)
        {
            Require(production.Stable.IsComplete && production.HorseOrders == 1 &&
                production.HorseProgress >= training - .001f && group.Specialty == Infantry.Cavalry, "restore stable");
            step++;
        }
        else if (step == 4)
        {
            if (group.Mounted == 0) return;
            var rider = group.Member(0).Mounted ? group.Member(0) : group.Member(1);
            Require(group.Mounted == 1 && production.HorseOrders == 0 && production.Horses == 0 &&
                Mathf.Approximately(rider.MarchFactor, 1.6f), "one horse for two people");
            guard = rider.Routine.EconomyId;
            var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
            var origin = map.WorldToCell(village.VillageCenter);
            var command = new ArmyCommand();
            command.Select(jobs.Companies, group, CommandScope.Squad);
            var cells = (from x in Enumerable.Range(-7, 15) from y in Enumerable.Range(-7, 15)
                let cell = origin + new Vector3Int(x, y)
                where command.Plan(cell, Formation.Column, 0) select cell).ToArray();
            a = cells.First();
            b = cells.Last();
            Require(command.BeginPatrol(a, Formation.Column, 0) && !command.Plan(a, Formation.Column, 0) &&
                command.Plan(b, Formation.Column, 0) && command.Commit(flank: true) &&
                group.Order == CompanyOrder.Flank && group.Destination == a &&
                !group.Specialize(Infantry.Spearmen), "mounted flanking order");
            original = village.GetInstanceID();
            Require(save.SaveVillage() && save.LoadVillage(), "reload mounted order");
            step++;
        }
        else if (step == 5)
        {
            Require(group.Mounted == 1 && jobs.Workers.Single(w => w.Mounted).Routine.EconomyId == guard,
                "rider identity");
            if (group.Order == CompanyOrder.Flank)
            {
                Require(group.Destination == a && group.Second == b, "restore both waypoints");
                return;
            }
            Require(group.Order == CompanyOrder.Hold && group.Destination == b, "hold after one pass");
            var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
            if (Enumerable.Range(0, 2).Any(i => map.WorldToCell(group.Member(i).transform.position) != group.Target(i))) return;
            group.Recall();
            Require(group.Specialize(Infantry.Spearmen), "dismount");
            step++;
        }
        else if (step == 6)
        {
            if (production.Horses != 1) return;
            Require(group.Mounted == 0 && group.Specialize(Infantry.Cavalry), "reuse mount");
            step++;
        }
        else if (step == 7)
        {
            if (group.Mounted != 1) return;
            Require(production.Assign(Trade.Militia, false) && production.Assign(Trade.Militia, false) &&
                production.Horses == 1 && jobs.Companies.Count == 0, "discharge returns mount once");
            Debug.Log("CAVALRY_PASS stable construction, grain, preparation, partial issue, flanking, two reloads, recall and reuse");
            EditorApplication.Exit(0);
        }
    }

    private static void CheckAlert(PrototypeBootstrap village)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var jobs = village.Jobs;
        var pop = village.Population;
        var production = village.Development.Production;
        pop.SetArrivalsAllowed(false);
        village.GetComponent<VillageMessenger>().AutoPauseUrgent = false;
        Time.timeScale = 4;
        if (village.Resources.StoredFood < 10) village.Resources.DepositFood(10);
        if (step == 0)
        {
            for (int i = 0; i < 4; i++) Require(village.DebugSpawnResident(village.VillageCenter), "civilian crew");
            Require(jobs.TrySetAssignments(1, 1, 1, 1) && production.Assign(Trade.Militia, true), "regular militia");
            Require(pop.Alert == MilitaryAlert.Peace && jobs.Mobilize(true) == 0, "peace");
            var soldier = jobs.Companies.Single().Member(0);
            typeof(VillageLife).GetMethod("Advance", flags).Invoke(village.Life,
                new object[] { (23 - village.Life.Hour) * VillageLife.DaySeconds / 24 });
            pop.SetAlert(MilitaryAlert.Vigilance);
            Require(soldier.Routine.ShouldRest && jobs.Mobilize(true) == 0, "vigilance leaves militia off duty");
            pop.SetAlert(MilitaryAlert.Mobilization);
            Require(!soldier.Routine.ShouldRest && jobs.AvailableForLevy(false) == 2 &&
                jobs.AvailableForLevy(true) == 6, "night alert and preview");
            Require(jobs.Mobilize(false) == 2 && jobs.Builders == 1 && jobs.Gatherers == 1, "free adults only");
            Require(jobs.Mobilize(true) == 4 && jobs.Mobilize(true) == 0 && jobs.Unassigned == 0 &&
                jobs.Companies.Count == 2 && jobs.Companies[1].Conscripted && jobs.Companies[1].Count == 6 &&
                jobs.TradeOf(soldier) == Trade.Militia && soldier.Company == jobs.Companies[0], "general levy preserves regulars");
            step++;
            return;
        }
        var regular = jobs.Companies[0].Member(0);
        if (step == 1)
        {
            var active = typeof(WorkerController).GetProperty("ActiveTrade", flags);
            if ((Trade)active.GetValue(regular) != Trade.Militia) return;
            var front = typeof(PrototypeBootstrap).GetProperty("Front", flags).GetValue(village);
            int Nearby()
            {
                front.GetType().GetMethod("Refresh", flags).Invoke(front, new object[] { jobs.Companies });
                var near = front.GetType().GetMethod("Near", flags).Invoke(front, new object[] { (Vector2)regular.transform.position });
                return ((System.Collections.ICollection)near).Count;
            }
            Require(Nearby() == 0, "reserve before war");
            pop.SetAlert(MilitaryAlert.War);
            Require(Nearby() > 0, "home defenders in combat index");
            var city = new ForeignCity(1234, 1, 0);
            var column = typeof(ForeignRaid).GetMethod("Muster", System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.NonPublic).Invoke(null, new object[] { city, (Vector2)regular.transform.position });
            var enemies = (Array)column.GetType().GetField("troops").GetValue(column);
            var enemy = enemies.GetValue(0);
            var hp = enemy.GetType().GetField("health");
            int before = (int)hp.GetValue(enemy);
            var raid = (ForeignRaid)Activator.CreateInstance(typeof(ForeignRaid), flags, null, new object[] { village, city, column }, null);
            typeof(ForeignRaid).GetMethod("Defend", flags).Invoke(raid, new object[] { enemy });
            Require((int)hp.GetValue(enemy) < before, "garrison strikes at actual cell");
            typeof(ForeignRaid).GetMethod("Clear", flags).Invoke(raid, null);
            foreach (var group in jobs.Companies)
                typeof(MilitaryCompany).GetMethod("RaidEnded", flags).Invoke(group, new object[] { false, false });
            float ordinary = pop.RequiredFoodPerMinute;
            pop.SetAlert(MilitaryAlert.Siege);
            Require(Mathf.Approximately(pop.RequiredFoodPerMinute, ordinary * .75f), "siege rationing");
            original = village.GetInstanceID();
            var save = village.GetComponent<VillageSave>();
            Require(save.SaveVillage() && save.LoadVillage(), "reload siege");
            step++;
        }
        else if (step == 2)
        {
            var unit = jobs.Companies.Single(c => c.Conscripted);
            Require(pop.Alert == MilitaryAlert.Siege && pop.Policy == FoodPolicy.Rationing && unit.Count == 6, "saved levy");
            var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
            var center = map.WorldToCell(village.VillageCenter);
            Require((from x in Enumerable.Range(-7, 15) from y in Enumerable.Range(-7, 15)
                     select center + new Vector3Int(x,y)).Any(cell => unit.Deploy(Formation.Line, cell)), "deploy levy");
            pop.SetAlert(MilitaryAlert.Peace);
            Require(pop.Policy == FoodPolicy.Ordinary && jobs.Demobilize() == 0 && unit.Order == CompanyOrder.Hold,
                "peace preserves field orders and restores food");
            unit.Recall();
            Require(jobs.Demobilize() == 6 && jobs.Unassigned == 6 && jobs.Companies.Single().Member(0) == regular &&
                jobs.TradeOf(regular) == Trade.Militia && jobs.Demobilize() == 0, "selective release");
            Debug.Log("ALERT_PASS five levels, levy, crew release, home defense, rationing, save and demobilization");
            EditorApplication.Exit(0);
        }
    }

    private static void CheckMorale(PrototypeBootstrap village)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var jobs = village.Jobs;
        village.Population.SetArrivalsAllowed(false);
        village.GetComponent<VillageMessenger>().AutoPauseUrgent = false;
        Time.timeScale = 5;
        if (village.Resources.StoredFood < 10) village.Resources.DepositFood(10);
        if (step == 0)
        {
            Require(jobs.TrySetAssignments(0, 0, 0, 0), "release workers");
            for (int i = 0; i < 3; i++) Require(village.DebugSpawnResident(village.VillageCenter), "residents");
            Require(village.Development.Production.RecruitBatch(Trade.Militia, 5) == 5, "five defenders");
            var first = jobs.Companies.Single();
            var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
            var center = map.WorldToCell(village.VillageCenter);
            a = (from x in Enumerable.Range(-7, 15) from y in Enumerable.Range(-7, 15)
                 let cell = center + new Vector3Int(x, y)
                 where first.CanStand(cell, Formation.Line) && Enumerable.Range(1, 4)
                     .All(n => first.Member(0).GetComponent<WorkerMovement>().CanReachFieldCell(cell + Vector3Int.up * n))
                 orderby x*x+y*y select cell).First();
            Require(first.Morale == 70 && first.Deploy(Formation.Line, a), "fresh company");
            step++;
            return;
        }
        var group = jobs.Companies.Single();
        void Fallen(int seat) => typeof(VillageLife).GetMethod("Fallen", flags).Invoke(village.Life, new object[] { group.Member(seat) });
        if (step == 1)
        {
            var active = typeof(WorkerController).GetProperty("ActiveTrade", flags);
            if (Enumerable.Range(0, 5).Any(i => (Trade)active.GetValue(group.Member(i)) != group.Role)) return;
            var fatigue = typeof(WorkerController).GetField("fatigue", flags);
            for (int i = 0; i < 5; i++) fatigue.SetValue(group.Member(i), 70f);
            Require(group.FatiguePenalty == 10 && group.Morale == 60, "mean fatigue");
            for (int i = 0; i < 5; i++) fatigue.SetValue(group.Member(i), 0f);
            var spear = typeof(WorkerController).GetProperty("Spear");
            spear.SetValue(group.Member(0), ToolMetal.Iron);
            Require(group.Morale == 71, "equipment proportional to equipped soldiers");
            spear.SetValue(group.Member(0), ToolMetal.None);
            var pending = typeof(VillagePopulation).GetProperty("PendingRations");
            pending.SetValue(village.Population, 1);
            Require(group.Morale == 65, "food shortage");
            pending.SetValue(village.Population, 0);
            var payroll = village.Economy.Payroll;
            string initialPay = payroll.ExportJson();
            var wages = typeof(VillageEconomy).GetProperty("WagesActive");
            wages.SetValue(village.Economy, true);
            for (int i = 0; i < 3; i++)
                payroll.Accrue(group.Member(i).Routine.EconomyId, 6 + (int)Trade.Militia, VillageLife.DaySeconds);
            payroll.CloseDay();
            Require(group.Morale == 64, "arrears affect only unpaid soldiers");
            Require(payroll.TryRestore(initialPay) && group.Morale == 70, "clear arrears");
            wages.SetValue(village.Economy, false);
            Fallen(4);
            Fallen(3);
            Fallen(2);
            Require(group.Morale == 25 && group.Count == 2, "three losses");
            var city = new ForeignCity(1234, 1, 0);
            var position = (Vector2)group.Member(0).transform.position;
            var column = typeof(ForeignRaid).GetMethod("Muster", System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.NonPublic).Invoke(null, new object[] { city, position });
            var troops = (Array)column.GetType().GetField("troops").GetValue(column);
            foreach (var t in troops) t.GetType().GetField("delay").SetValue(t, 0f);
            var raid = (ForeignRaid)Activator.CreateInstance(typeof(ForeignRaid), flags, null, new object[] { village, city, column }, null);
            var front = typeof(PrototypeBootstrap).GetProperty("Front", flags).GetValue(village);
            front.GetType().GetMethod("Refresh", flags).Invoke(front, new object[] { jobs.Companies });
            var current = typeof(VillageCommerce).GetProperty("Raid");
            current.SetValue(village.Commerce, raid);
            var tick = typeof(MilitaryCompany).GetMethod("AdvanceMorale", flags);
            tick.Invoke(group, new object[] { village, true });
            Require(group.Pressure == 2 && group.Morale == 23, "local pressure of four against two");
            foreach (var t in troops) t.GetType().GetField("position").SetValue(t, position + Vector2.left * 10);
            tick.Invoke(group, new object[] { village, true });
            Require(group.Pressure == 0 && group.Morale == 23, "distant enemies excluded");
            typeof(ForeignRaid).GetMethod("Clear", flags).Invoke(raid, null);
            current.SetValue(village.Commerce, null);
            Require(village.Battle.Intercept(group), "engage before collapse");
            Fallen(1);
            step++;
        }
        else if (step == 2)
        {
            if (!group.Rallying) return;
            Require(group.Morale <= 15 && group.Order == CompanyOrder.Garrison && village.Battle.Company == null &&
                !group.Deploy(Formation.Line, a) && village.GetComponent<VillageMessenger>().Messages
                    .Count(m => m.Title == "Ritirata per morale basso") == 1, "one retreat and order lock");
            var order = new ArmyCommand();
            order.Select(jobs.Companies, group, CommandScope.Army);
            Require(!order.Plan(a, Formation.Line, 0) || !order.Commit(), "no mass redeployment during rally");
            health = group.BattleRecord;
            original = village.GetInstanceID();
            var save = village.GetComponent<VillageSave>();
            Require(save.SaveVillage() && save.LoadVillage(), "reload during rally");
            step++;
        }
        else if (step == 3)
        {
            Require(group.Rallying && group.BattleRecord == health && !group.Deploy(Formation.Line, a), "saved rally");
            step++;
        }
        else if (step == 4)
        {
            if (group.Rallying) return;
            Require(group.Morale >= MilitaryCompany.RallyAt && group.Deploy(Formation.Line, a), "deploy after rally");
            int beforeLoot = group.BattleRecord;
            var raidEnded = typeof(MilitaryCompany).GetMethod("RaidEnded", flags);
            raidEnded.Invoke(group, new object[] { true, false });
            Require(group.BattleRecord == beforeLoot, "no victory for absent companies");
            typeof(MilitaryCompany).GetMethod("DefendingRaid", flags).Invoke(group, null);
            raidEnded.Invoke(group, new object[] { false, true });
            raidEnded.Invoke(group, new object[] { false, true });
            Require(group.BattleRecord == beforeLoot - 10, "one penalty for looting");
            Debug.Log("MORALE_PASS equipment, food, pay, fatigue, pressure, losses, retreat, reload, recovery and looting");
            EditorApplication.Exit(0);
        }
    }

    private static void CheckEnergy(PrototypeBootstrap village)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var jobs = village.Jobs;
        village.Population.SetArrivalsAllowed(false);
        village.GetComponent<VillageMessenger>().AutoPauseUrgent = false;
        Time.timeScale = 6;
        if (village.Resources.StoredFood < 10) village.Resources.DepositFood(10);
        if (step == 0)
        {
            Require(jobs.TrySetAssignments(0, 0, 0, 0) && village.Development.Production.Assign(Trade.Militia, true),
                "mobilize for endurance");
            var first = jobs.Companies.Single();
            var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
            var center = map.WorldToCell(village.VillageCenter);
            a = (from x in Enumerable.Range(-6, 13) from y in Enumerable.Range(-6, 13)
                 let cell = center + new Vector3Int(x, y)
                 where Enumerable.Range(0, 5).All(n => first.CanStand(cell + Vector3Int.up * n, Formation.Line))
                 orderby x*x+y*y select cell).First();
            Require(first.Member(0).Energy == 100 && first.Deploy(Formation.Line, a), "fresh soldier");
            step++;
            return;
        }

        var group = jobs.Companies.Single();
        var soldier = group.Member(0);
        void Spend(float seconds) => typeof(WorkerController).GetMethod("AdvanceEnergy", flags)
            .Invoke(soldier, new object[] { seconds });
        if (step == 1)
        {
            if ((Trade)typeof(WorkerController).GetProperty("ActiveTrade", flags).GetValue(soldier) != group.Role) return;
            Require(soldier.Energy < 100 && soldier.StrikeDamage == 9, "march costs energy");
            Spend(220);
            Require(soldier.Energy is >= 40 and < 60 && Mathf.Approximately(soldier.MarchFactor, .9f) &&
                soldier.StrikeDamage == 9, "slower march");
            Spend(100);
            Require(soldier.Energy is >= 20 and < 40 && soldier.StrikeDamage == 7 && soldier.GateDamage == 3,
                "tired melee and gate damage");
            Spend(100);
            Require(soldier.Energy is > 0 and < 20 && soldier.StrikeDamage == 5 && soldier.GateDamage == 2,
                "exhausted soldier");
            Require(village.Battle.Intercept(group), "contact before exhaustion");
            Spend(60);
            Require(soldier.Energy == 0 && !soldier.Routine.ShouldRest && village.Battle.Company == group,
                "do not abandon combat");
            Require(group.Deploy(Formation.Line, a), "break contact");
            step++;
        }
        else if (step == 2)
        {
            if (!soldier.Routine.Resting || soldier.Energy < 10) return;
            Require(soldier.NeedsSleep && !village.Battle.Intercept(group), "mandatory recovery");
            health = soldier.Energy;
            var save = village.GetComponent<VillageSave>();
            original = village.GetInstanceID();
            Require(save.SaveVillage() && save.LoadVillage(), "reload during mandatory rest");
            step++;
        }
        else if (step == 3)
        {
            Require(soldier.Energy == health && soldier.NeedsSleep && soldier.Routine.Resting &&
                group.Order == CompanyOrder.Hold, "preserve fatigue and order");
            step++;
        }
        else if (step == 4)
        {
            if (soldier.NeedsSleep)
            {
                Require(soldier.Energy < 60 && soldier.Routine.ShouldRest, "mandatory rest until 60");
                return;
            }
            Require(soldier.Energy >= 60 && soldier.MarchFactor == 1, $"wake at 60, energy {soldier.Energy}");
            step++;
        }
        else if (step == 5)
        {
            // The walk back to the post consumes energy again.
            if (!village.Battle.Intercept(group)) return;
            Require(!soldier.NeedsSleep && soldier.StrikeDamage == 9, "resume duty after recovery");
            Debug.Log("ENERGY_PASS march, damage, fight to exhaustion, rest, reload and return");
            EditorApplication.Exit(0);
        }
    }

    private static void CheckRotation(PrototypeBootstrap village)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var jobs = village.Jobs;
        var units = jobs.Companies;
        var production = village.Development.Production;
        village.Population.SetArrivalsAllowed(false);
        village.GetComponent<VillageMessenger>().AutoPauseUrgent = false;
        if (village.Resources.StoredFood < 10) village.Resources.DepositFood(10);
        Time.timeScale = 4;
        void AtHour(float hour)
        {
            float hours = (hour - village.Life.Hour + 24) % 24;
            typeof(VillageLife).GetMethod("Advance", flags).Invoke(village.Life,
                new object[] { hours * VillageLife.DaySeconds / 24 + .1f });
        }
        var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
        if (step == 0)
        {
            Require(jobs.TrySetAssignments(0, 0, 0, 0), "release crew");
            for (int i = 0; i < 3; i++) Require(village.DebugSpawnResident(village.VillageCenter), "reserves");
            Require(production.RecruitBatch(Trade.Militia, 2) == 2, "morning crew");
            var center = map.WorldToCell(village.VillageCenter);
            a = (from x in Enumerable.Range(-8, 17) from y in Enumerable.Range(-8, 17)
                 let cell = center + new Vector3Int(x, y)
                 where Enumerable.Range(0, 5).All(n => units[0].CanStand(cell + Vector3Int.up * n, Formation.Line))
                 orderby x*x+y*y descending select cell).First();
            Require(units[0].Deploy(Formation.Line, a) && production.RecruitBatch(Trade.Militia, 2) == 2 &&
                units[1].Deploy(Formation.Line, a) && production.RecruitBatch(Trade.Militia, 2) == 2, "three crews");
            units[1].Recall();
            Require(!jobs.StartWatch(units[0], units[1], units[1]) && jobs.StartWatch(units[0], units[1], units[2]) &&
                !jobs.StartWatch(units[0], units[2], units[1]), "unique watch members");
            step++;
            return;
        }

        var watch = units[0].Watch;
        Require(watch != null && watch.Morning == units[0] && watch.Afternoon == units[1] && watch.Night == units[2],
            "stable rotation");
        bool Arrived(MilitaryCompany unit) => Enumerable.Range(0, 2).All(i =>
            map.WorldToCell(unit.Member(i).transform.position) == unit.Target(i) && !unit.Member(i).Routine.Resting);
        if (step == 1)
        {
            if (!Arrived(units[0]) || !village.Battle.Intercept(units[0])) return;
            AtHour(14);
            step++;
        }
        else if (step == 2)
        {
            if (watch.Status != "Cambio sospeso per combattimento") return;
            Require(watch.Duty == units[0] && watch.Relief == null && units[1].Order == CompanyOrder.Garrison,
                "do not withdraw defenders in combat");
            typeof(Skirmish).GetMethod("End", flags).Invoke(village.Battle, new object[] { "Fine prova" });
            step++;
        }
        else if (step == 3)
        {
            if (watch.Relief == null) return;
            Require(watch.Relief == units[1] && !Arrived(units[1]) && units[0].Order == CompanyOrder.Hold,
                "outgoing crew holds during march");
            original = village.GetInstanceID();
            var save = village.GetComponent<VillageSave>();
            Require(save.SaveVillage() && save.LoadVillage(), "reload during handover");
            step++;
        }
        else if (step == 4)
        {
            Require(watch.Duty == units[0] && watch.Relief == units[1], "restore both marching and holding orders");
            step++;
        }
        else if (step == 5)
        {
            if (watch.Duty == units[0])
            {
                Require(units[0].Order == CompanyOrder.Hold, "keep first crew");
                return;
            }
            Require(watch.Duty == units[1] && Arrived(units[1]) && units[0].Order == CompanyOrder.Garrison,
                "handover after full arrival");
            var tired = units[2].Member(1);
            typeof(WorkerController).GetField("fatigue", flags).SetValue(tired, 100f);
            typeof(WorkerController).GetProperty("NeedsSleep").SetValue(tired, true);
            AtHour(22);
            step++;
        }
        else if (step == 6)
        {
            if (watch.Status != "Cambio in attesa di recupero") return;
            Require(watch.Duty == units[1] && watch.Relief == null, "wait for exhausted replacement");
            step++;
        }
        else if (step == 7)
        {
            if (watch.Duty == units[1]) return;
            Require(watch.Duty == units[2] && Arrived(units[2]) && units[1].Order == CompanyOrder.Garrison,
                "night crew after mandatory rest");
            AtHour(6);
            step++;
        }
        else if (step == 8)
        {
            if (watch.Duty != units[0]) return;
            Require(Arrived(units[0]) && units[2].Order == CompanyOrder.Garrison, "next morning");
            watch.Stop();
            Require(units.All(c => c.Watch == null) && units[0].Order == CompanyOrder.Hold, "stop keeps post");
            Require(jobs.StartWatch(units[0], units[1], units[2]), "restart");
            units[0].Recall();
            Require(units.All(c => c.Watch == null && c.Order == CompanyOrder.Garrison), "recall clears rotation");
            Require(units[0].Deploy(Formation.Line, a) && jobs.StartWatch(units[0], units[1], units[2]), "morning watch");
            AtHour(14);
            typeof(GuardWatch).GetMethod("Advance", flags).Invoke(units[0].Watch, new object[] { village });
            Require(units[0].Watch.Relief == units[1], "relief en route");
            var morale = typeof(MilitaryCompany).GetMethod("AdvanceMorale", flags);
            typeof(MilitaryCompany).GetMethod("AdjustMorale", flags).Invoke(units[0], new object[] { -70 });
            morale.Invoke(units[0], new object[] { village, false });
            Require(units[0].Rallying && units[0].Order == CompanyOrder.Garrison &&
                units[1].Order == CompanyOrder.Hold && units.All(c => c.Watch == null), "retreat preserves relief");
            units[1].Recall();
            for (int i = 0; i < 70; i++) morale.Invoke(units[0], new object[] { village, true });
            AtHour(15);
            Require(units[0].Deploy(Formation.Line, a) && jobs.StartWatch(units[0], units[1], units[2]) &&
                units[0].Watch.Morning == units[2] && units[0].Watch.Afternoon == units[0], "start in afternoon");
            Require(!units[2].Deploy(Formation.Line, a + Vector3Int.up * 200) && units[0].Watch != null,
                "failed orders preserve rotation");
            var records = (Array)jobs.GetType().GetMethod("CaptureCompanies", flags).Invoke(jobs, null);
            var valid = typeof(GuardWatch).GetMethod("Valid", System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.NonPublic);
            var owner = records.GetValue(2);
            var night = owner.GetType().GetField("night");
            Require((bool)valid.Invoke(null, new object[] { records }), "valid afternoon schedule");
            night.SetValue(owner, units[0].ArmySlot);
            Require(!(bool)valid.Invoke(null, new object[] { records }), "reject duplicate shifts");
            night.SetValue(owner, units[1].ArmySlot);
            Require(production.Assign(Trade.Militia, false) && units.All(c => c.Watch == null) &&
                units[0].Order == CompanyOrder.Hold && village.GetComponent<VillageMessenger>().Messages
                    .Any(m => m.Title == "Turni di guardia interrotti"), "discharge cancels with notice");
            Debug.Log("ROTATION_PASS combat, relief, reload, exhaustion, night, next morning, recall, validation and discharge");
            EditorApplication.Exit(0);
        }
    }

    private static void CheckNightWatch(PrototypeBootstrap village)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var jobs = village.Jobs;
        var production = village.Development.Production;
        village.Population.SetArrivalsAllowed(false);
        village.GetComponent<VillageMessenger>().AutoPauseUrgent = false;
        Time.timeScale = 4;
        if (village.Resources.StoredFood < 10) village.Resources.DepositFood(10);
        if (step == 0)
        {
            Require(jobs.TrySetAssignments(0, 0, 0, 0) && production.Assign(Trade.Militia, true), "recruit sentry");
            var first = jobs.Companies.Single();
            var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
            var center = map.WorldToCell(village.VillageCenter);
            a = (from x in Enumerable.Range(-6, 13) from y in Enumerable.Range(-6, 13)
                 let cell = center + new Vector3Int(x, y)
                 where Enumerable.Range(0, 5).All(n => first.CanStand(cell + Vector3Int.up * n, Formation.Line))
                 orderby x*x+y*y select cell).First();
            b = a + Vector3Int.up * 3;
            Require(first.Deploy(Formation.Line, a) && production.Assign(Trade.Militia, true) &&
                jobs.Companies.Count == 2, "one sentry and one reserve");
            step++;
            return;
        }
        var group = jobs.Companies[0];
        var guard = group.Member(0);
        var reserve = jobs.Companies[1].Member(0);
        if (step == 1)
        {
            if (!village.Battle.Intercept(group)) return;
            typeof(VillageLife).GetMethod("Advance", flags).Invoke(village.Life,
                new object[] { (23 - village.Life.Hour) * VillageLife.DaySeconds / 24 });
            Require(!guard.Routine.ShouldRest && reserve.Routine.ShouldRest, "night begins during combat");
            step++;
        }
        else if (step == 2)
        {
            if (guard.Vitality == 100) return;
            Require(village.Battle.Company == group && !guard.Routine.Returning, "sentry still engaged");
            original = village.GetInstanceID();
            var save = village.GetComponent<VillageSave>();
            Require(save.SaveVillage() && save.LoadVillage(), "reload during night watch");
            step++;
        }
        else if (step == 3)
        {
            Require(village.Battle.Company == group && !guard.Routine.ShouldRest && reserve.Routine.ShouldRest,
                "night orders restored");
            group.Recall();
            Require(guard.Routine.ShouldRest && village.Battle.Company == null, "recall restores rest");
            step++;
        }
        else if (step == 4)
        {
            if (!guard.Routine.Resting || !reserve.Routine.Resting) return;
            Require(group.Deploy(Formation.Line, a, b), "wake for patrol");
            step++;
        }
        else if (step == 5)
        {
            if (group.Destination != b) return;
            Require(!guard.Routine.Resting && !guard.Routine.Returning && reserve.Routine.Resting,
                "only recalled sentry wakes and reaches first patrol point");
            Require(group.Deploy(Formation.Line, a), "hold after patrol");
            var lethal = (bool)typeof(WorkerController).GetMethod("Wound", flags).Invoke(guard, new object[] { 55 });
            Require(!lethal && guard.Vitality <= 50, "severe wound on duty");
            step++;
        }
        else if (step == 6)
        {
            if (!guard.Routine.Resting) return;
            Require(group.Order == CompanyOrder.Hold && guard.Routine.ShouldRest && guard.Vitality <= 50,
                "convalescence overrides watch");
            step++;
        }
        else if (step == 7)
        {
            if (guard.Routine.ShouldRest || guard.Routine.Resting || !village.Battle.Intercept(group)) return;
            Require(guard.Vitality > 50 && reserve.Routine.Resting && (village.Life.Hour >= 22 || village.Life.Hour < 4),
                "recovered sentry resumes duty at night");
            Debug.Log("NIGHT_PASS combat, reload, recall, reserve, patrol, recovery and return");
            EditorApplication.Exit(0);
        }
    }

    private static void CheckCombat(PrototypeBootstrap village)
    {
        var jobs = village.Jobs;
        var battle = village.Battle;
        var production = village.Development.Production;
        var save = village.GetComponent<VillageSave>();
        village.Population.SetArrivalsAllowed(false);
        if (village.Resources.StoredFood < 10) village.Resources.DepositFood(10);
        Time.timeScale = 4;
        if (step == 0)
        {
            Require(Resources.Load<Sprite>("Buildings/raider") != null, "enemy artwork");
            Require(jobs.TrySetAssignments(0, 0, 0, 0) && production.Assign(Trade.Militia, true), "mobilize");
            var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
            var origin = map.WorldToCell(village.VillageCenter);
            var squad = jobs.Companies.Single();
            Require(!battle.Intercept(squad), "no ambush at home");
            a = (from x in Enumerable.Range(-6, 13) from y in Enumerable.Range(-6, 13)
                let cell = origin + new Vector3Int(x, y)
                where Enumerable.Range(0, 5).All(n => squad.CanStand(cell + Vector3Int.up * n, Formation.Line)) &&
                    squad.CanStand(cell + Vector3Int.left, Formation.Line)
                orderby x*x+y*y select cell).First();
            Require(squad.Deploy(Formation.Line, a) && !squad.Specialize(Infantry.Heavy), "hold and lock specialty");
            step++;
        }
        else if (step == 1)
        {
            if (!battle.Intercept(jobs.Companies.Single())) return;
            Require(!battle.Intercept(jobs.Companies.Single()), "no overlapping encounter");
            step++;
        }
        else if (step == 2)
        {
            var soldier = jobs.Companies.Single().Member(0);
            if (soldier.Vitality > 50) return;
            health = soldier.Vitality;
            enemyHealth = battle.EnemyHealth;
            Require(health == 49 && enemyHealth < Skirmish.MaxHealth, "three unarmored hits");
            original = village.GetInstanceID();
            Require(save.SaveVillage() && save.LoadVillage(), "reload combat");
            step++;
        }
        else if (step == 3)
        {
            Require(battle.Company == jobs.Companies.Single() && battle.EnemyHealth == enemyHealth &&
                battle.Company.Member(0).Vitality == health, "resume combat with severe wounds");
            step++;
        }
        else if (step == 4)
        {
            if (battle.Company != null) return;
            Require(village.Life.Deaths == 1 && village.Population.Current == 2 && jobs.Workers.Count == 2 &&
                jobs.Companies.Count == 0 && village.Life.Memorial[0].Contains("battaglia"), "permanent loss");
            original = village.GetInstanceID();
            Require(save.SaveVillage() && save.LoadVillage(), "reload casualty");
            step++;
        }
        else if (step == 5)
        {
            Require(village.Life.Deaths == 1 && battle.Company == null && jobs.Unassigned == 2, "no duplicate death");
            Require(production.Assign(Trade.Militia, true) && production.Assign(Trade.Militia, true), "reserve");
            var group = jobs.Companies.Single();
            Require(group.Deploy(Formation.ShieldWall, a), "wall");
            for (int i = 0; i < 2; i++)
            {
                typeof(WorkerController).GetProperty("Cuirass").SetValue(group.Member(i), ToolMetal.Iron);
                typeof(WorkerController).GetProperty("Spear").SetValue(group.Member(i), ToolMetal.Copper);
            }
            step++;
        }
        else if (step == 6)
        {
            if (!battle.Intercept(jobs.Companies.Single())) return;
            health = 100;
            step++;
        }
        else if (step == 7)
        {
            if (battle.Company != null)
            {
                if (health == 100) health = jobs.Workers.Min(w => w.Vitality);
                return;
            }
            Require(health == 96, "iron armor and adjacent shield reduce damage to four");
            var group = jobs.Companies.Single();
            Require(group.Count == 2 && village.Life.Deaths == 1 &&
                Enumerable.Range(0, 2).Any(i => group.Member(i).Vitality < 100 && group.Member(i).Vitality >= 84),
                "armored wall survives");
            Require(group.BattleRecord == 10, "victory bonus after defeating raider");
            Require(battle.Intercept(group), "second interception");
            group.Recall();
            Require(battle.Company == null, "recall stops combat");
            step++;
        }
        else if (step == 8)
        {
            if (jobs.Workers.Any(w => w.Vitality != 100)) return;
            var group = jobs.Companies.Single();
            Require(group.Specialize(Infantry.Heavy) && group.Deploy(Formation.ShieldWall, a), "heavy wall");
            for (int i = 0; i < 2; i++)
            {
                typeof(WorkerController).GetProperty("Spear").SetValue(group.Member(i), ToolMetal.None);
                typeof(WorkerController).GetProperty("Sword").SetValue(group.Member(i), ToolMetal.Iron);
            }
            step++;
        }
        else if (step == 9)
        {
            if (!battle.Intercept(jobs.Companies.Single())) return;
            health = 100;
            step++;
        }
        else if (step == 10)
        {
            if (battle.Company != null)
            {
                if (health == 100) health = jobs.Workers.Min(w => w.Vitality);
                return;
            }
            Require(health == 99 && jobs.Companies.Single().Count == 2, "heavy wall absorbs sixteen damage");
            Debug.Log("COMBAT_PASS strikes, combat reload, casualty, memorial, armor, victory, retreat, healing and heavy wall");
            EditorApplication.Exit(0);
        }
    }

    private static void CheckArmy(PrototypeBootstrap village)
    {
        var jobs = village.Jobs;
        var units = jobs.Companies;
        var production = village.Development.Production;
        village.Population.SetArrivalsAllowed(false);
        var command = new ArmyCommand();
        if (step == 0)
        {
            Require(jobs.TrySetAssignments(0, 0, 0, 0), "release workers");
            for (int i = 0; i < 126; i++) Require(village.DebugSpawnResident(village.VillageCenter), "spawn");
            Require(production.RecruitBatch(Trade.Guard, 8) == 0 &&
                production.RecruitBatch(Trade.Militia, 160) == 129 && jobs.Unassigned == 0, "limited recruitment");
            Require(units.Count == 17 && units[16].Battalion == 2 && units[16].Regiment == 5, "hierarchy");
            command.Select(units, units[0], CommandScope.Army);
            var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
            var center = map.WorldToCell(village.VillageCenter);
            Require(units[1].Specialize(Infantry.Archers) && units[2].Specialize(Infantry.Cavalry) &&
                units[3].Specialize(Infantry.Cavalry), "mixed roles");
            command.Select(units, units[0], CommandScope.Regiment);
            for (int turn = 0; turn < 4; turn++)
            {
                bool placed = false;
                for (int x = -6; x <= 6 && !placed; x++)
                for (int y = -6; y <= 6 && !placed; y++)
                {
                    var anchor = center + new Vector3Int(x, y);
                    if (!command.PlanMixed(anchor, turn)) continue;
                    Vector3Int Local(int i)
                    {
                        var d = command.Preview[i] - anchor;
                        for (int n = 0; n < turn; n++) d = new Vector3Int(-d.y, d.x);
                        return d;
                    }
                    Require(Local(0).y > Local(1).y && Local(2).x > 0 && Local(3).x < 0, "oriented wings");
                    placed = command.Commit();
                }
                Require(placed && units[0].Shape == Formation.ShieldWall && units[1].Shape == Formation.Line &&
                    units[2].Shape == Formation.Wedge && command.Units.SelectMany(u =>
                    Enumerable.Range(0, u.Count).Select(u.Target)).Distinct().Count() == 32, "mixed formation " + turn);
                command.Recall();
            }
            command.Select(units, units[0], CommandScope.Army);
            Require(command.Plan(center, Formation.ShieldWall, 0), "army space");
            var last = units[16].Member(0).transform;
            var home = last.position;
            last.position = map.GetCellCenterWorld(center + Vector3Int.up * 200);
            Require(!command.Commit() && units.All(u => u.Order == CompanyOrder.Garrison),
                "last unreachable soldier cancels entire order");
            last.position = home;
            Require(command.Commit(), "army routes");
            var positions = units.SelectMany(u => Enumerable.Range(0, u.Count).Select(u.Target)).ToArray();
            Require(positions.Distinct().Count() == 129, "distinct destinations");
            Require(!command.Plan(center + Vector3Int.up * 200, Formation.Line, 0) && !command.Commit() &&
                positions.SequenceEqual(units.SelectMany(u => Enumerable.Range(0, u.Count).Select(u.Target))), "atomic rejection");
            command.Select(units, units[0], CommandScope.Battalion);
            Require(command.Units.Count == 16, "first battalion");
            command.Recall();
            Require(units.Take(16).All(u => u.Order == CompanyOrder.Garrison) &&
                units[16].Order == CompanyOrder.Hold, "independent battalions");
            command.Select(units, units[4], CommandScope.Regiment);
            Require(command.Units.Count == 4 && command.BeginPatrol(center, Formation.ShieldWall, 1) &&
                !command.Plan(center, Formation.ShieldWall, 1) &&
                command.Plan(center + Vector3Int.right * 5, Formation.ShieldWall, 1) && command.Commit(), "regiment patrol");
            units[5].Recall();
            original = village.GetInstanceID();
            var save = village.GetComponent<VillageSave>();
            Require(save.SaveVillage() && save.LoadVillage(), "reload army");
            step++;
            return;
        }
        Require(units.Count == 17 && units[16].Battalion == 2 && units[16].Order == CompanyOrder.Hold &&
            units.Count(u => u.Order == CompanyOrder.Patrol) == 3 && units[5].Order == CompanyOrder.Garrison &&
            units[4].Regiment == 2 && units[4].Turns == 1, "restore mixed orders");
        command.Select(units, units[16], CommandScope.Army);
        command.Recall();
        Require(units.All(u => u.Order == CompanyOrder.Garrison), "army recall");
        // Simulate records written before army slots existed.
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var records = (Array)jobs.GetType().GetMethod("CaptureCompanies", flags).Invoke(jobs, null);
        foreach (var record in records) record.GetType().GetField("armySlot").SetValue(record, 0);
        jobs.GetType().GetMethod("RestoreCompanies", flags).Invoke(jobs, new object[] { records });
        Require(units.Select(u => u.ArmySlot).SequenceEqual(Enumerable.Range(1, 17)), "legacy hierarchy");
        for (int i = 129; i < 512; i++) Require(village.DebugSpawnResident(village.VillageCenter), "reinforcements");
        Require(production.RecruitBatch(Trade.Militia, 383) == 383 && units.Count == 64, "four battalions");
        command.Select(units, units[63], CommandScope.Army);
        Require(command.Units.Sum(u => u.Count) == 512 && units[63].Battalion == 4, "full army");
        Debug.Log("ARMY_PASS 129 deployed, independent battalions, patrol, recall, reload, legacy and 512 mobilised");
        EditorApplication.Exit(0);
    }

    private static void CheckCompanies(PrototypeBootstrap village)
    {
        var jobs = village.Jobs;
        var production = village.Development.Production;
        var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
        var origin = map.WorldToCell(village.VillageCenter);
        village.Population.SetArrivalsAllowed(false);
        if (village.Resources.StoredFood < 10) village.Resources.DepositFood(10);
        if (step == 0)
        {
            foreach (Formation shape in Enum.GetValues(typeof(Formation)))
            for (int turns = 0; turns < 4; turns++)
                Require(Enumerable.Range(0, 8).Select(i => MilitaryCompany.Offset(shape, i, turns)).Distinct().Count() == 8,
                    "distinct positions for " + shape);
            Require(jobs.TrySetAssignments(0, 0, 0, 0), "release workers");
            for (int i = 0; i < 7; i++) Require(village.DebugSpawnResident(village.VillageCenter), "spawn");
            for (int i = 0; i < 3; i++) Require(production.Assign(Trade.Militia, true), "recruit");
            var first = jobs.Companies.Single();
            var free = (from x in Enumerable.Range(-9, 19) from y in Enumerable.Range(-9, 19)
                        let cell = origin + new Vector3Int(x, y)
                        where first.CanStand(cell, Formation.Wedge, 1) select cell).ToList();
            Require(free.Count > 1, "formation space");
            a = free.First();
            b = free.Last();
            Require(first.Deploy(Formation.Wedge, a, b, 1), "deploy patrol");
            Require(!first.Deploy(Formation.Line, origin + Vector3Int.right * 200) &&
                !first.Deploy(Formation.Column, a, a) && first.Order == CompanyOrder.Patrol &&
                first.Destination == a, "reject invalid orders atomically");
            for (int i = 0; i < 7; i++) Require(production.Assign(Trade.Militia, true), "reserves");
            Require(first.Count == 3 && jobs.Companies.Count == 2 && jobs.Companies[1].Count == 7,
                "new recruits stay in the village");
            roster = Enumerable.Range(0, 3).Select(i => first.Member(i).Routine.EconomyId).ToArray();
            step++;
        }
        var company = jobs.Companies[0];
        Time.timeScale = 5;
        if (step == 1 && company.Destination == b)
        {
            for (int i = 0; i < 3; i++)
                Require(map.WorldToCell(company.Member(i).transform.position) == a + MilitaryCompany.Offset(Formation.Wedge, i, 1),
                    "all reached first waypoint");
            original = village.GetInstanceID();
            var save = village.GetComponent<VillageSave>();
            Require(save.SaveVillage() && save.LoadVillage(), "reload patrol");
            step++;
        }
        else if (step == 2)
        {
            Require(jobs.Companies.Count == 2 && company.Count == 3 && company.Destination == b &&
                company.Shape == Formation.Wedge && company.Turns == 1 && company.Order == CompanyOrder.Patrol &&
                roster.SequenceEqual(Enumerable.Range(0, 3).Select(i => company.Member(i).Routine.EconomyId)),
                "patrol membership and direction restored");
            step++;
        }
        else if (step == 3 && company.Destination == a)
        {
            Require(company.Deploy(Formation.Wedge, a, turns: 1), "hold order");
            step++;
        }
        else if (step == 4 && Enumerable.Range(0, 3).All(i =>
            map.WorldToCell(company.Member(i).transform.position) == company.Target(i)))
        {
            Require(company.Order == CompanyOrder.Hold, "hold destination");
            company.Recall();
            Require(company.Order == CompanyOrder.Garrison, "recall");
            for (int i = 0; i < 10; i++) Require(production.Assign(Trade.Militia, false), "discharge");
            Require(jobs.Companies.Count == 0 && jobs.Unassigned == 10, "empty companies removed");
            Debug.Log("COMPANIES_PASS formations, reserves, patrol, reload, hold, recall and discharge");
            EditorApplication.Exit(0);
        }
    }
}
