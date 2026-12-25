using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DevelopmentPlayValidation
{
    private static PrototypeBootstrap village;
    private static InfiniteBiomeWorld world;
    private static double began;
    private static int candidate, fieldCandidate;
    private static int delivered;
    private static float firstHarvestAt;
    private static double benchmarkAt;
    private static int benchmarkDeliveries;
    private static int seed;
    private static float berryRegrowth = 60;
    private static WorkerController researcherSeenInside;
    private static bool researcherSeenOutsideAfterReassignment;
    private static bool farmersSeenOnDifferentCells;
    private static bool checkSave;
    private static bool checkBackup;
    private static string expectedVillage;
    private static int originalVillage;
    private static float loadedAt;
    private static WorkerController sleeper;
    private static bool witnessedWake;
    private static bool checkingMemorial;
    private static bool checkProduction;
    private static bool sawMilling, sawBaking, sawFeeding;
    private static bool checkExplorer, recalled;
    private static int tripCharges, knownBefore;

    public static void RunExplorer()
    {
        var sprites = Resources.LoadAll<Sprite>("Discoveries");
        if (sprites.Length != 5 || sprites.Any(s => s.pixelsPerUnit != 16 || s.texture.filterMode != FilterMode.Point))
            throw new Exception("Missing or incorrectly imported discovery art");
        checkExplorer = true;
        Run();
    }

    private static void TrackExpedition(string resource, int amount, int balance, string cause)
    {
        if (cause == "expedition") tripCharges++;
    }

    private static void CheckExplorer()
    {
        var expedition = village.Exploration.Expedition;
        var jobs = village.Jobs;
        if (!jobs.Staffed(Trade.Explorer))
        {
            village.Population.SetArrivalsAllowed(false);
            if (!jobs.TrySetAssignments(1, 1, 4, 1, 0, 0)) throw new Exception("Invalid explorer workforce");
            int free = jobs.Unassigned;
            if (!expedition.Assign(true) || expedition.Assign(true) || jobs.Unassigned != free - 1)
                throw new Exception("Explorer must occupy exactly one adult slot");
            expedition.SetDirection(ScoutDirection.East);
            knownBefore = village.Exploration.KnownCells;
            village.Resources.Flow += TrackExpedition;
        }
        if (expedition.Traveller == null || expedition.Discovered == 0 || expedition.Returning) return;
        if (tripCharges != 1 || expedition.Target.x <= jobs.SharedStorage.transform.position.x ||
            village.Exploration.KnownCells <= knownBefore) throw new Exception("Invalid expedition cost, direction or visibility");
        if (seed == 1234)
        {
            if (village.Exploration.PendingDiscoveries == 0)
            {
                if (expedition.Target.x - expedition.Traveller.transform.position.x < 2)
                    throw new Exception("No discovery along the reference route");
                return;
            }
            if (village.GetComponent<VillageMessenger>().Messages.Any(m => m.Title == "Giacimento di rame"))
                throw new Exception("Discovery announced before return");
        }
        Debug.Log("EXPLORER_OUTBOUND_PASS " + expedition.Target);
        if (!jobs.TrySetAssignments(1, 1, 3, 1, 0, 0) || jobs.TradeOf(expedition.Traveller) != Trade.Explorer)
            throw new Exception("Changing gatherers replaced the explorer");
        SaveAndReload();
    }

    private static void CheckExplorerReturn()
    {
        var expedition = village.Exploration.Expedition;
        if (expedition.Completed == 0)
        {
            if (tripCharges != 1) throw new Exception("Reload charged the trip twice");
            return;
        }
        if (!recalled)
        {
            expedition.SetDirection(ScoutDirection.Automatic);
            if (expedition.Traveller == null || expedition.Discovered == 0) return;
            if (!expedition.Assign(false) || !expedition.Returning) throw new Exception("Recall failed");
            recalled = true;
            return;
        }
        if (expedition.Traveller != null) return;
        if (expedition.Completed != 1 || tripCharges != 2 || village.Jobs.Staffed(Trade.Explorer))
            throw new Exception("Incorrect expedition count or food cost");
        if (seed == 1234)
        {
            var marker = GameObject.Find("Giacimento di rame");
            var reports = village.GetComponent<VillageMessenger>().Messages.Where(m => m.Title == "Giacimento di rame").ToArray();
            if (marker == null || marker.GetComponent<SpriteRenderer>().sprite != Resources.Load<Sprite>("Discoveries/Copper") ||
                reports.Length != 1 || reports[0].Location != (Vector2)marker.transform.position ||
                village.Exploration.PendingDiscoveries != 0)
                throw new Exception("Lost or duplicated discovery after reload");
            Debug.Log("DISCOVERY_RELOAD_PASS " + marker.transform.position);
        }
        var stocks = village.Resources;
        int reserve = village.Population.ArrivalReserve;
        if (!stocks.ConsumeFood(stocks.StoredFood - reserve) || expedition.CanPack)
            throw new Exception("Explorer can spend the protected meal reserve");
        stocks.DepositFood(1, "berries");
        if (!expedition.CanPack) throw new Exception("Explorer cannot use surplus food");
        Debug.Log($"EXPLORER_RETURN_PASS charges={tripCharges} known={village.Exploration.KnownCells} reserve={reserve}");
        EditorApplication.Exit(0);
    }
    private static int bread, eggs;
    private static int balancePopulation, initialFood, initialLoss, minimumFood, peakPending;
    private static double sampleStart, previousSample, hungrySeconds;
    private static int grain, wildFood, grainUsed, grainLimit = -1;
    private static int balanceDays, balanceGatherers, balanceFields;

    public static void RunFoodBalance()
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-balancePopulation");
        if (index < 0 || index + 1 >= args.Length || !int.TryParse(args[index + 1], out balancePopulation) ||
            (balancePopulation != 20 && balancePopulation != 30 && balancePopulation != 40))
            throw new ArgumentException("Specify -balancePopulation 20, 30 or 40");
        int limitIndex = Array.IndexOf(args, "-grainLimit");
        if (limitIndex >= 0) grainLimit = int.Parse(args[limitIndex + 1]);
        int Option(string name, int fallback)
        {
            int position = Array.IndexOf(args, name);
            if (position < 0) return fallback;
            if (position + 1 >= args.Length || !int.TryParse(args[position + 1], out int value))
                throw new ArgumentException("Missing integer for " + name);
            return value;
        }
        balanceDays = Option("-balanceDays", 2);
        balanceGatherers = Option("-balanceGatherers", balancePopulation * 3 / 10);
        balanceFields = Option("-balanceFields", balancePopulation / 5);
        if (balanceDays < 1 || balanceDays > 4 || balanceFields < 1 || balanceGatherers < 0 ||
            balanceFields + balanceGatherers > balancePopulation - 6)
            throw new ArgumentException("Use 1–4 days and leave six workers for wood and workshops");
        RunProduction();
    }

    private static void MeasureFood()
    {
        var pop = village.Population;
        var jobs = village.Jobs;
        var dev = village.Development;
        var stock = village.Resources;
        int fields = balanceFields;
        int gatherers = balanceGatherers;
        if (pop.Current < balancePopulation)
        {
            village.Reports.MarkDebug("validation_population_" + balancePopulation);
            stock.SetFoodLimit("agriculture", grainLimit);
            while (pop.Current < balancePopulation) pop.DebugAddResident();
            if (!jobs.TrySetAssignments(2, 0, gatherers, 0, jobs.Farmers, 0))
                throw new Exception("Invalid food workforce");
        }
        if (pop.Current != balancePopulation || jobs.Gatherers != gatherers || pop.Policy != FoodPolicy.Ordinary)
            throw new Exception("Food benchmark conditions changed");
        if (dev.Fields.Count < fields)
        {
            PlaceNextField();
            return;
        }
        if (sampleStart == 0)
        {
            foreach (var field in dev.Fields)
                if (field.WorkersAssigned == 0 && !dev.SetFieldWorkers(field, 1))
                    throw new Exception("Cannot staff field");
            sampleStart = previousSample = Time.timeAsDouble;
            minimumFood = initialFood = stock.StoredFood;
            initialLoss = stock.Spoiled;
            stock.Flow += TrackProduction;
            stock.Flow += (resource, amount, balance, cause) => {
                if (resource != "food") return;
                if (amount < 0 && (cause == "mill" || cause == "coop")) grainUsed -= amount;
                if (amount <= 0) return;
                if (cause == "agriculture") grain += amount;
                if (cause == "berries" || cause == "mushrooms") wildFood += amount;
            };
        }
        double now = Time.timeAsDouble;
        if (pop.Hungry) hungrySeconds += now - previousSample;
        previousSample = now;
        minimumFood = Math.Min(minimumFood, stock.StoredFood);
        peakPending = Math.Max(peakPending, pop.PendingRations);
        if (now - sampleStart < balanceDays * VillageLife.DaySeconds) return;
        double netMeals = (grain - grainUsed) * .5 + wildFood + bread + eggs;
        village.Reports.SaveNow();
        if (village.Reports.Error != null) throw new Exception(village.Reports.Error);
        Debug.Log($"FOOD_BALANCE seed={seed} residents={pop.Current} seconds={now - sampleStart:F2} " +
            $"gatherers={jobs.Gatherers} farmers={jobs.Farmers} start={initialFood} min={minimumFood} end={stock.StoredFood} " +
            $"wild={wildFood} grain={grain} grainLimit={stock.FoodLimit("agriculture")} storedGrain={stock.GrainStock} bread={bread} eggs={eggs} spoiled={stock.Spoiled - initialLoss} " +
            $"processedGrain={grainUsed} netMeals={netMeals:F1} demand={(now - sampleStart) * pop.RequiredFoodPerMinute / 60:F1} " +
            $"hungrySeconds={hungrySeconds:F2} peakPending={peakPending} pending={pop.PendingRations}");
        EditorApplication.Exit(0);
    }

    private static void PlaceNextField()
    {
        var center = village.VillageCenter;
        for (var attempt = 0; attempt < 16; attempt++)
        {
            var i = fieldCandidate++ % 4225;
            var offset = new Vector2(i % 65 - 32, i / 65 - 32);
            if (village.Development.TryPlaceField(center + offset)) break;
        }
    }
    public static void RunProduction()
    {
        PopulationValidation.Check();
        checkProduction = true;
        Run();
    }

    private static void TrackProduction(string resource, int amount, int balance, string cause)
    {
        if (cause == "bread") bread += amount;
        if (cause == "eggs") eggs += amount;
    }

    public static void RunSaveRegression()
    {
        checkSave = true;
        Run();
    }

    public static void RunBackupRegression()
    {
        checkBackup = true;
        Run();
    }

    private static void SaveAndReload()
    {
        Time.timeScale = 0;
        originalVillage = village.GetInstanceID();
        expectedVillage = VillageState();
        var saves = village.GetComponent<VillageSave>();
        if (!saves.SaveVillage() || !saves.SaveVillage())
            throw new Exception("Cannot save or replace village");
        if (checkBackup)
            File.WriteAllText(Path.Combine(Application.temporaryCachePath, "validation-village.save"), "broken");
        if (!saves.LoadVillage()) throw new Exception("Cannot reload village");
    }

    private static string VillageState()
    {
        var d = village.Development;
        var r = village.Resources;
        var j = village.Jobs;
        var audiences = village.GetComponent<VillagePetitions>();
        var morale = village.Population.Morale;
        var expedition = village.Exploration.Expedition;
        return string.Join("|", world.Seed, village.VillageCenter, village.Population.Current,
            expedition.Direction, expedition.Target, expedition.Discovered, expedition.Completed, expedition.Returning,
            expedition.Traveller?.Routine.Name, village.Exploration.DiscoveryCount, village.Exploration.PendingDiscoveries,
            r.GranaryActive, r.Spoiled, r.NextExpirySeconds, r.GrainStock, r.Berries, r.Mushrooms, r.Bread, r.Eggs, d.Production.Inventory,
            r.FoodLimit("agriculture"), r.FoodLimit("mushrooms"), r.FoodLimit("bread"),
            string.Join(",", j.Workers.Select(w => $"{j.TradeOf(w)}/{w.Cargo}/{w.Parcels}")),
            village.Life.Clock, village.Life.Forecast.Season, village.Life.Forecast.Weather, village.Life.Retirees, village.Life.Deaths, string.Join(",", village.Life.Memorial),
            string.Join(",", village.Residents.Select(w =>
                $"{w.Routine.Name}/{w.Routine.HouseNumber}/{w.Routine.Resting}/{w.Routine.Age}/{w.Routine.Parents}/{w.Routine.HasFamily}/{w.Routine.Retired}")),
            string.Join(",", j.Workers.Select(w => w.Routine.Name)),
            village.Population.Policy, village.Population.Variety,
            morale.Active, morale.Trust.ToString("F4"), morale.Unrest.ToString("F4"), morale.Wellbeing,
            audiences.Outcome(Petition.Families), audiences.Outcome(Petition.Woodcutters), audiences.Outcome(Petition.Farmers),
            village.Population.RequireArrivalReserve, r.WoodCapacity,
            village.GetComponent<VillageSteward>().Profile, village.GetComponent<VillageSteward>().ManagesFields,
            village.Population.Capacity, village.Population.PendingRations, village.Population.ArrivalsAllowed,
            r.StoredFood, r.StoredWood, r.StoredStone, r.CurrentFoodCapacity, r.TotalDeposited,
            r.TotalFoodDeposited, r.TotalExtractedStoneDeposited, d.Era, d.AgricultureUnlocked,
            j.Lumberjacks, j.Builders, j.Gatherers, j.StoneGatherers, j.Farmers, j.Researchers,
            string.Join(",", j.Constructions.Select(c => $"{c.Kind}/{c.transform.position}/{c.State}/{c.IsStone}/{c.Progress:F3}")),
            string.Join(",", d.Fields.Select(f => $"{f.transform.position}/{f.Stage}/{f.Stock}/{f.WorkersAssigned}/{f.HarvestYield}")));
    }

    private static void CheckReload()
    {
        if (village.GetInstanceID() == originalVillage || !village.VillageStarted) return;
        if (loadedAt == 0)
        {
            if (Time.timeScale != 0f) throw new Exception("Loaded village should be paused");
            if (VillageState() != expectedVillage)
                throw new Exception("Save mismatch: " + expectedVillage + " vs " + VillageState());
            if (checkingMemorial)
            {
                var jobs = village.Jobs;
                var field = village.Development.Fields.First(f => f.WorkersAssigned > 0);
                var farmer = jobs.Workers.First(w => village.Development.AssignedField(w) == field);
                var count = field.WorkersAssigned;
                jobs.TrySetAssignments(jobs.Lumberjacks, jobs.Builders, jobs.Gatherers, jobs.StoneGatherers,
                    jobs.Farmers, jobs.Researchers + jobs.Unassigned);
                var steward = village.GetComponent<VillageSteward>();
                VillageStewardValidation.DelegateOnlyFields(steward);
                SetAge(farmer, 65);
                if (steward.IsPaused || !farmer.Routine.Retired || field.WorkersAssigned != count - 1 ||
                    jobs.Farmers != village.Development.Fields.Sum(f => f.WorkersAssigned))
                    throw new Exception("Retirement left an invalid field assignment");
                Debug.Log("RETIREMENT_RELOAD_PASS");
                EditorApplication.Exit(0);
                return;
            }
            if (checkBackup)
            {
                var building = village.Houses.First(h => h.State == ConstructionState.Building && h.Progress > .4f);
                var art = building.GetComponentInChildren<SpriteRenderer>();
                if (!art.enabled || art.sprite.texture != Resources.Load<Texture2D>("Buildings/construction") ||
                    art.sprite.rect.x != 24 * (1 + (int)(building.Progress * 5)) ||
                    building.GetComponentInChildren<ConstructionDust>() != null)
                    throw new Exception("Restored construction stage does not match the saved progress");
                if (!village.GetComponent<VillageMessenger>().Messages.Any(m => m.Title.Contains("riserva")))
                    throw new Exception("Missing recovery notice");
                if (!village.GetComponent<VillageSave>().SaveVillage()) throw new Exception("Cannot save after recovery");
                Debug.Log("VILLAGE_BACKUP_PASS");
                EditorApplication.Exit(0);
                return;
            }
            foreach (var field in village.Development.Fields)
                foreach (var cell in field.Footprint)
                    if (!world.IsFarmlandCell(cell)) throw new Exception("Lost field reservation");
            loadedAt = Time.time;
            if (checkExplorer) village.Resources.Flow += TrackExpedition;
            if (checkProduction) village.Resources.Flow += TrackProduction;
            delivered = 0;
            village.Resources.Flow += (resource, amount, balance, cause) => {
                if (resource == "food" && cause == "agriculture") delivered += amount;
            };
        }
        if (checkExplorer) { CheckExplorerReturn(); return; }
        if (checkProduction)
        {
            var workshops = village.Development.Production;
            sawBaking |= CheckWorkshop(workshops.Bakery, 2);
            sawFeeding |= CheckWorkshop(workshops.Coop, 4);
            if (bread < 5 || eggs < 2) return;
            if (!sawMilling || !sawBaking || !sawFeeding)
                throw new Exception($"Missing production animation: mill={sawMilling}, bakery={sawBaking}, coop={sawFeeding}");
            Debug.Log($"PRODUCTION_RELOAD_PASS bread={bread} eggs={eggs}");
            CheckMealReserve();
            EditorApplication.Exit(0);
            return;
        }
        if (delivered <= 0) return;
        if (checkFamilies)
        {
            var child = village.Residents.Single(w => w.Routine.IsChild);
            var adults = village.Jobs.Workers.Count;
            var advance = typeof(VillageLife).GetMethod("Advance", BindingFlags.Instance | BindingFlags.NonPublic);
            var size = child.transform.localScale.x;
            advance.Invoke(village.Life, new object[] { (17 - child.Routine.Age) * (float)VillageLife.DaySeconds });
            if (child.Routine.Age != 17 || !child.Routine.IsChild || village.Jobs.Workers.Contains(child) ||
                child.transform.localScale.x != size || !child.GetComponent<SpriteRenderer>().sprite.name.StartsWith("era_teen_idle_"))
                throw new Exception("Invalid adolescent");
            advance.Invoke(village.Life, new object[] { (float)VillageLife.DaySeconds });
            if (child.Routine.Age != 18 || child.Routine.IsChild || village.Jobs.Workers.Count != adults + 1 ||
                !village.Jobs.Workers.Contains(child)) throw new Exception("Invalid coming of age");
            Debug.Log("FAMILY_GROWTH_PASS " + child.Routine.Name);
            var parent = village.Residents.First(w => child.Routine.Parents.StartsWith(w.Routine.Name + " e "));
            var names = child.Routine.Parents;
            var total = village.Population.Current;
            var beds = village.Population.AvailableHousing;
            var loggers = village.Jobs.Lumberjacks;
            SetAge(parent, 65);
            if (!parent.Routine.Retired || !parent.GetComponent<SpriteRenderer>().sprite.name.StartsWith("era_elder_idle_") ||
                village.Jobs.Workers.Contains(parent) ||
                village.Jobs.Lumberjacks != loggers || village.Population.Current != total)
                throw new Exception("Invalid retirement or missing replacement");
            // Keep a second birth from claiming the released bed during this isolated check.
            village.Resources.ConsumeFood(village.Resources.StoredFood);
            SetAge(parent, 91);
            if (village.Population.Current != total - 1 || village.Population.AvailableHousing != beds + 1 ||
                village.Life.Deaths != 1 || child.Routine.Parents != names)
                throw new Exception("Invalid death or family data");
            SetAge(village.Jobs.Workers.Last(), 65);
            checkingMemorial = true;
            loadedAt = 0;
            SaveAndReload();
            return;
        }
        Debug.Log("VILLAGE_RELOAD_PASS restored fields=" + village.Development.Fields.Count + " grain=" + delivered);
        EditorApplication.Exit(0);
    }
    private static void CheckMealReserve()
    {
        // Use empty workshop buffers and a known stock only after the end-to-end run.
        var stocks = village.Resources;
        var production = new VillageProduction(village);
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var register = typeof(VillageProduction).GetMethod("Register", flags);
        foreach (var site in village.Jobs.Constructions) register.Invoke(production, new object[] { site });
        var work = typeof(VillageProduction).GetMethod("Work", flags);
        var reserve = village.Population.ArrivalReserve;
        stocks.ConsumeFood(stocks.StoredFood);
        if (stocks.GrainStock > 1 || stocks.StoredFood != 0) throw new Exception("Consumed grain counted twice");
        var giveBack = typeof(VillageProduction).GetMethod("ReturnGoods", flags);
        var next = typeof(VillageProduction).GetMethod("NextPickup", flags);
        var collect = typeof(VillageProduction).GetMethod("Collect", flags);
        giveBack.Invoke(production, new object[] { Freight.Bread, 5 });
        giveBack.Invoke(production, new object[] { Freight.Eggs, 2 });
        stocks.SetFoodLimit("bread", 0);
        if ((Freight)next.Invoke(production, null) != Freight.Eggs)
            throw new Exception("Blocked bread prevents egg pickup");
        stocks.SetFoodLimit("bread", 2);
        if ((int)collect.Invoke(production, new object[] { Freight.Bread }) != 2)
            throw new Exception("Porter exceeded remaining bread space");
        stocks.SetFoodLimit("bread", -1);
        if ((int)collect.Invoke(production, new object[] { Freight.Bread }) != 3 ||
            (int)collect.Invoke(production, new object[] { Freight.Eggs }) != 2)
            throw new Exception("Missing workshop goods after partial pickup");
        Debug.Log("FOOD_LIMIT_PICKUP_PASS");
        stocks.DepositFood(2 * reserve - stocks.GrainStock, "agriculture");
        work.Invoke(production, new object[] { Trade.Miller, 12f });
        work.Invoke(production, new object[] { Trade.Breeder, 30f });
        if (stocks.StoredFood != reserve || stocks.GrainStock != 2 * reserve) throw new Exception("Meal reserve spent");
        stocks.DepositFood(1, "berries");
        work.Invoke(production, new object[] { Trade.Miller, 12f });
        if (stocks.StoredFood != reserve || stocks.GrainStock != 2 * reserve - 2)
            throw new Exception("Milling did not consume exactly two grain");
        stocks.ConsumeFood(1);
        if (stocks.GrainStock != 2 * reserve - 2) throw new Exception("Meals should use other food first");
        stocks.ConsumeFood(stocks.StoredFood);
        stocks.DepositFood(3, "agriculture");
        if (stocks.StoredFood != 1 || stocks.ConsumeFood(2) || !stocks.ConsumeFood(1) ||
            stocks.FoodUnits != 1 || stocks.StoredFood != 0 || stocks.GrainStock != 1)
            throw new Exception("Odd grain stock did not retain the last half ration");
        Debug.Log("PRODUCTION_RESERVE_PASS");
    }

    private static void SetAge(WorkerController resident, int years)
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(ResidentRoutine).GetField("birthTime", flags).SetValue(resident.Routine,
            village.Life.Elapsed - years * VillageLife.DaySeconds);
        typeof(VillageLife).GetMethod("Advance", flags).Invoke(village.Life, new object[] { 1f });
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run this check in Unity batch mode on a validation copy.");
        var args = Environment.GetCommandLineArgs();
        seed = 1234;
        for (var i = 0; i + 1 < args.Length; i++) if (args[i] == "-balanceSeed") seed = int.Parse(args[i + 1]);
        for (var i = 0; i + 1 < args.Length; i++) if (args[i] == "-berryRegrowth") berryRegrowth = float.Parse(args[i + 1]);
        EditorSceneManager.OpenScene("Assets/Scenes/IslandBiomeDemo.unity");
        world = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(InfiniteBiomeWorld).GetField("seed", flags).SetValue(world, seed);
        typeof(InfiniteBiomeWorld).GetField("berryRegrowthSeconds", flags).SetValue(world, berryRegrowth);
        typeof(InfiniteBiomeWorld).GetField("randomizeSeedOnPlay", flags).SetValue(world, false);
        began = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }
    public static void RunTutorialRegression()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch validation only");
        EditorApplication.update += KeepPlaying;
        TutorialPlayValidation.CheckBatch();
    }

    public static void RunHarvestTutorial()
    {
        PopulationValidation.Check();
        TutorialValidation.Check();
        checkHarvestTutorial = true;
        Run();
    }

    private static bool checkHarvestTutorial;
    private static bool checkFamilies;
    public static void RunFamilies()
    {
        VillagerAnimationValidation.Check();
        checkFamilies = true;
        RunPetitions();
    }
    private static bool checkPetitions;
    public static void RunPetitions()
    {
        PopulationValidation.Check();
        PetitionValidation.Check();
        checkPetitions = true;
        Run();
    }
    private static bool checkSteward, delegated, releasedDuringGrowth, earlyTravel;

    public static void RunFarmSteward()
    {
        VillageStewardValidation.Check();
        checkSteward = true;
        Run();
    }
    private static void KeepPlaying()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        EditorApplication.isPaused = false;
        Application.runInBackground = true;
    }
    private static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying || !Application.isPlaying) return;
            EditorApplication.isPaused = false;
            EditorApplication.QueuePlayerLoopUpdate();
            Application.runInBackground = true;
            if (expectedVillage == null || loadedAt > 0) Time.timeScale = 15;
            village = UnityEngine.Object.FindFirstObjectByType<PrototypeBootstrap>();
            world = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>();
            if (village == null || world == null) return;
            if (EditorApplication.timeSinceStartup - began > 330)
                throw new Exception("Timed out " + seed + " pop " + village.Population?.Current + " status " + village.HousingStatus +
                    " masonry " + village.Research?.MasonryStoneProgress + " stone " + village.Resources?.StoredStone +
                    " era " + village.Development?.Era + " research " + village.Development?.ResearchProgress + " crops " + delivered);
            if (expectedVillage != null) { CheckReload(); return; }
            if (!village.VillageStarted)
            {
                if (TryLanding(village, Camera.main.transform.position, ref candidate))
                    village.Resources.Flow += (resource, amount, balance, cause) => {
                        if (resource == "food" && cause == "agriculture") delivered += amount;
                    };
                return;
            }
            var dev = village.Development;
            var guide = village.GetComponent<VillageTutorial>();
            if (checkExplorer && dev.Era >= 2) { CheckExplorer(); return; }
            if (checkProduction && delivered > 0 && dev.Granary != null && dev.Granary.IsComplete)
            {
                var p = dev.Production;
                var j = village.Jobs;
                if (balancePopulation > 0 && j.Staffed(Trade.Porter)) { MeasureFood(); return; }
                if (!j.TrySetAssignments(1,1,2,1,1,0)) throw new Exception("Invalid production workforce");
                if (p.Mill == null) { dev.Build(VillageBuilding.Mill); return; }
                if (!p.Mill.IsComplete) return;
                if (p.Bakery == null) { dev.Build(VillageBuilding.Bakery); return; }
                if (!p.Bakery.IsComplete) return;
                if (p.Coop == null) { dev.Build(VillageBuilding.Coop); return; }
                if (!p.Coop.IsComplete) return;
                if (!j.Staffed(Trade.Porter))
                {
                    foreach (var job in new[] { Trade.Miller, Trade.Baker, Trade.Breeder, Trade.Porter })
                        if (!p.Assign(job, true) || p.Assign(job, true)) throw new Exception("Trade assignment " + job);
                    if (j.Unassigned != j.Workers.Count - 10 || j.TrySetAssignments(2 + j.Unassigned,1,2,1,1,0))
                        throw new Exception("Trade workers double counted");
                    if (dev.Build(VillageBuilding.Mill)) throw new Exception("Duplicate mill");
                    if (CheckWorkshop(p.Mill, 0) || CheckWorkshop(p.Bakery, 2) || CheckWorkshop(p.Coop, 4))
                        throw new Exception("Unstaffed workshops should be idle");
                    if (!village.Resources.GranaryActive) throw new Exception("Completed granary not preserving food");
                    Debug.Log("PRODUCTION_STAFF_PASS");
                }
                sawMilling |= CheckWorkshop(p.Mill, 0);
                sawFeeding |= CheckWorkshop(p.Coop, 4);
                if (!j.Workers.Any(w => w.Cargo == Freight.Flour && w.Parcels == 2)) return;
                village.Population.SetFoodPolicy(FoodPolicy.Feast);
                village.Resources.SetFoodLimit("agriculture", 80);
                village.Resources.SetFoodLimit("mushrooms", 0);
                Debug.Log("PRODUCTION_FREIGHT_PASS");
                SaveAndReload();
                return;
            }
            if (guide.IsCompleted && delivered == 0)
                throw new Exception("Tutorial completed before the first grain delivery");
            if (checkBackup && village.Houses.Any(h => h.State == ConstructionState.Building && h.Progress > .4f))
            {
                SaveAndReload();
                return;
            }
            var pop = village.Jobs.Workers.Count;
            if (checkPetitions && !witnessedWake)
            {
                if (sleeper == null)
                    sleeper = village.Jobs.Workers.FirstOrDefault(w => w.Routine.Resting && w.Routine.HouseNumber > 0 &&
                        !w.GetComponent<SpriteRenderer>().enabled);
                else if (!sleeper.Routine.ShouldRest && !sleeper.Routine.Resting && sleeper.GetComponent<SpriteRenderer>().enabled)
                {
                    witnessedWake = true;
                    Debug.Log("HOME_WAKE_PASS " + sleeper.Routine.Name);
                }
            }
            var gatherers = Mathf.Min(Mathf.Max(1, Mathf.CeilToInt(pop * .5f)), pop - 2);
            // Use the same discard action as Scorte when pebbles fill the depot before masonry.
            if (!village.Research.StoneHousesUnlocked && village.Resources.FreeStoneSpace == 0)
                village.Resources.TryConsumeStone(5);
            var stone = village.Research.StoneHousesUnlocked && village.Resources.StoredStone >= 20 ? 0 : pop >= 4 ? 1 : 0;
            gatherers = Mathf.Min(gatherers, pop - 2 - stone);
            var researchers = village.Jobs.Researchers;
            var farmers = village.Jobs.Farmers;
            if (benchmarkAt > 0) { gatherers = 0; stone = 0; }
            if (!village.Jobs.TrySetAssignments(1, 1, gatherers, stone, farmers, researchers))
                throw new Exception("Invalid validation assignments");
            if (village.Research.StoneHousesUnlocked && !dev.CampaignActive && dev.StoneHouseCount == 0) dev.StartCampaign();
            if (dev.Era < 2) return;
            if (dev.SetResearchWorkers(3)) throw new Exception("Research worker cap exceeded");
            foreach (var existing in dev.Fields)
                if (dev.SetFieldWorkers(existing, existing.WorkerLimit + 1)) throw new Exception("Field worker cap exceeded");
            if (village.Population.ArrivalsAllowed) dev.ToggleArrivals();
            if (dev.ResearchHall == null) dev.Build(VillageBuilding.ResearchHall);
            if (dev.ResearchHall != null && dev.ResearchHall.IsComplete && !dev.AgricultureUnlocked)
            { dev.StartAgriculture(); dev.SetResearchWorkers(1); }
            foreach (var inhabitant in village.Jobs.Workers)
            {
                var special = inhabitant.GetComponent<VillageSpecialWork>();
                var visual = inhabitant.GetComponent<SpriteRenderer>();
                if (special != null && special.Activity == "researching" && visual != null && !visual.enabled &&
                    Vector2.Distance(inhabitant.transform.position, dev.ResearchHall.transform.position) < .1f)
                    researcherSeenInside = inhabitant;
            }
            if (dev.AgricultureUnlocked && village.Jobs.Researchers > 0) dev.SetResearchWorkers(0);
            if (researcherSeenInside != null && !village.Jobs.IsResearcher(researcherSeenInside) &&
                researcherSeenInside.GetComponent<SpriteRenderer>().enabled &&
                Vector2.Distance(researcherSeenInside.transform.position, dev.ResearchHall.transform.position) > .5f)
                researcherSeenOutsideAfterReassignment = true;
            if (dev.Granary == null) dev.Build(VillageBuilding.Granary);
            if (!dev.AgricultureUnlocked) return;
            var targetFields = benchmarkAt > 0 ? 8 : 1;
            if (checkSteward)
            {
                var steward = village.GetComponent<VillageSteward>();
                if (!delegated)
                {
                    VillageStewardValidation.DelegateOnlyFields(steward);
                    typeof(VillageSteward).GetField("profile", BindingFlags.Instance | BindingFlags.NonPublic)
                        .SetValue(steward, StewardProfile.Mirto);
                    delegated = true;
                }
                if (steward.IsPaused || village.Jobs.Farmers > 1 || dev.Fields.Sum(f => f.WorkersAssigned) != village.Jobs.Farmers)
                    throw new Exception("Invalid delegated assignments");
                if (dev.Fields.Count > 0 && dev.Fields[0].Stage == CropStage.Growing && village.Jobs.Farmers == 0)
                    releasedDuringGrowth = true;
                if (releasedDuringGrowth && dev.Fields[0].Stage == CropStage.Growing &&
                    village.Jobs.Workers.Any(w => w.GetComponent<VillageSpecialWork>()?.FieldVisualTarget != null))
                    earlyTravel = true;
            }
            else foreach (var field in dev.Fields)
                if (field.WorkersAssigned == 0) dev.SetFieldWorkers(field, 1);
            if (benchmarkAt > 0 && dev.Fields.Count > 0 && dev.Fields[0].WorkerLimit >= 2 &&
                dev.Fields[0].WorkersAssigned < 2 && village.Jobs.Unassigned > 0)
                dev.SetFieldWorkers(dev.Fields[0], 2);
            if (benchmarkAt > 0 && dev.Fields.Count > 0 && !farmersSeenOnDifferentCells)
            {
                Vector2? firstCell = null;
                foreach (var inhabitant in village.Jobs.Workers)
                {
                    if (dev.AssignedField(inhabitant) != dev.Fields[0]) continue;
                    var target = inhabitant.GetComponent<VillageSpecialWork>()?.FieldVisualTarget;
                    if (!target.HasValue) continue;
                    if (firstCell.HasValue && Vector2.Distance(firstCell.Value, target.Value) > .5f)
                    { farmersSeenOnDifferentCells = true; break; }
                    firstCell = target;
                }
            }
            if (dev.Fields.Count < targetFields) PlaceNextField();
            if (delivered == 0 || dev.Granary == null || !dev.Granary.IsComplete) return;
            guide.EvaluateProgress();
            if (!guide.IsCompleted || guide.WasSkipped) throw new Exception("Tutorial stalled at " + guide.Stage);
            if (checkPetitions)
            {
                var audiences = village.GetComponent<VillagePetitions>();
                if (audiences.Outcome(Petition.Farmers) != PetitionOutcome.Pending || village.Resources.StoredStone < 4) return;
                if (checkFamilies && village.Life.Children == 0) return;
                if (!village.Jobs.Workers.Any(w => w.Routine.Resting && !w.GetComponent<SpriteRenderer>().enabled)) return;
                if (checkFamilies)
                {
                    var baby = village.Residents.Single(w => w.Routine.IsChild);
                    if (!baby.Routine.BornHere || baby.Routine.HouseNumber == 0 || village.Jobs.Workers.Contains(baby) ||
                        village.Population.Current != pop + 1 || village.Jobs.TrySetAssignments(pop + 1, 0, 0, 0, 0, 0))
                        throw new Exception("Birth changed workforce or missing bed");
                    var house = baby.Routine.HouseNumber;
                    var parents = village.Residents.Where(w => baby.Routine.Parents.Split(new[] { " e " },
                        StringSplitOptions.None).Contains(w.Routine.Name)).ToArray();
                    var together = parents.Single(w => w.Routine.HouseNumber == house);
                    var other = parents.Single(w => w != together);
                    var oldHome = other.Routine.HouseNumber;
                    if (!village.Houses[house - 1].IsStone || !baby.Routine.ShareWith(other.Routine) ||
                        baby.Routine.ShareWith(other.Routine) || together.Routine.HouseNumber != oldHome ||
                        other.Routine.HouseNumber != house || baby.Routine.HouseNumber != house ||
                        village.Population.Capacity != village.Houses.Sum(h => h.IsStone ? 2 : h.HasBaseHouse ? 1 : 0))
                        throw new Exception("Family swap changed capacity or lost a bed");
                    Debug.Log("FAMILY_HOME_PASS " + house);
                    Debug.Log("BIRTH_PASS " + baby.Routine.Name);
                }
                var field = dev.Fields[0];
                if (!witnessedWake || village.Jobs.Workers.Select(w => w.Routine.Name).Distinct().Count() != pop ||
                    village.Jobs.Workers.Any(w => w.Routine.HouseNumber <= 0) ||
                    village.Residents.GroupBy(w => w.Routine.HouseNumber).Any(group =>
                        group.Count() > (village.Houses[group.Key - 1].IsStone ? 2 : 1)))
                    throw new Exception("Invalid resident names, beds or sleep cycle");
                var beforeYield = field.HarvestYield;
                var beforeStock = field.Stock;
                var morale = village.Population.Morale;
                var beforeTrust = morale.Trust;
                if (!audiences.Decide(Petition.Farmers, PetitionOutcome.Sickles) ||
                    field.HarvestYield != beforeYield + 3 || field.Stock != beforeStock ||
                    audiences.Decide(Petition.Farmers, PetitionOutcome.Bins) ||
                    !morale.Active || Math.Abs(morale.Trust - beforeTrust - 8) > .001)
                    throw new Exception("Harvest decision was not exclusive or changed existing stock");
                Debug.Log("PETITIONS_PASS yield=" + field.HarvestYield);
                SaveAndReload();
                return;
            }
            if (checkSteward)
            {
                if (!releasedDuringGrowth) throw new Exception("Farmer never released during growth");
                if (!earlyTravel) throw new Exception("Mirto did not send a worker before maturity");
                Debug.Log("FARM_STEWARD_PASS grain=" + delivered);
                SaveAndReload();
                return;
            }
            if (checkHarvestTutorial)
            {
                Debug.Log("HARVEST_TUTORIAL_PASS grain=" + delivered + " population=" + pop);
                EditorApplication.Exit(0);
                return;
            }
            if (benchmarkAt == 0)
            {
                // Replacing a 3x3 field costs two wood; wait for normal deliveries.
                if (village.Resources.StoredWood < 2) return;
                if (researcherSeenInside == null || !researcherSeenOutsideAfterReassignment)
                    throw new Exception("Researcher did not enter the hall and return to the village after reassignment");
                CheckBuildingVisual(dev.ResearchHall, "research_hall_early");
                CheckBuildingVisual(dev.Granary, "granary");
                var stoneHouse = village.Houses.First(house => house != null && house.IsStone);
                CheckBuildingVisual(stoneHouse, "stone_house_early");
                firstHarvestAt = Time.time;
                var before = village.Resources.StoredWood;
                if (dev.TryPlaceField(dev.Fields[0].transform.position) || village.Resources.StoredWood != before)
                    throw new Exception("Overlapping field accepted or charged");
                dev.BeginFieldPlacement();
                if (!dev.PlacingField) throw new Exception("Field placement failed to start");
                var woodBeforeCancel = village.Resources.StoredWood;
                dev.CancelFieldPlacement();
                if (dev.PlacingField || village.Resources.StoredWood != woodBeforeCancel)
                    throw new Exception("Field placement cancellation changed resources");
                var removedField = dev.Fields[0];
                var savedCells = new System.Collections.Generic.List<Vector3Int>(removedField.Footprint);
                var fieldPosition = world.GroundTilemap.GetCellCenterWorld(savedCells[0]);
                var otherFarmers = village.Jobs.Farmers - removedField.WorkersAssigned;
                if (!dev.RemoveField(removedField) || dev.RemoveField(removedField) || village.Jobs.Farmers != otherFarmers)
                    throw new Exception("Field removal did not release its workers exactly once");
                foreach (var cell in savedCells)
                    if (world.IsFarmlandCell(cell)) throw new Exception("Removed field still reserves its footprint");
                if (!dev.TryPlaceField(fieldPosition)) throw new Exception("Could not reuse removed field terrain");
                if (village.Reports.Error != null) throw new Exception(village.Reports.Error);
                Debug.Log("FIRST_HARVEST_PASS seed=" + seed + " simulation=" + firstHarvestAt + " food=" + village.Resources.StoredFood);
                village.Reports.MarkDebug("validation_population_40");
                while (village.Population.Current < 40) village.Population.DebugAddResident();
                benchmarkAt = Time.time;
                benchmarkDeliveries = delivered;
            }
            if (dev.Fields.Count < 8 || Time.time - benchmarkAt < 600) return;
            if (!farmersSeenOnDifferentCells) throw new Exception("Farmers assigned to one field did not reserve distinct cells");
            village.Reports.SaveNow();
            var text = "DEVELOPMENT_PASS seed=" + seed + " berry_regrowth=" + berryRegrowth + " first_harvest=" + firstHarvestAt +
                " benchmark_seconds=" + (Time.time - benchmarkAt) + " crop_deliveries=" + (delivered - benchmarkDeliveries) +
                " population=" + village.Population.Current + " pending=" + village.Population.PendingRations +
                " fields=" + dev.Fields.Count + " farmers=" + village.Jobs.Farmers + " food=" + village.Resources.StoredFood;
            File.WriteAllText("Temp/development-result-" + seed + ".txt", text);
            Debug.Log(text);
            if (checkSave)
            {
                SaveAndReload();
                return;
            }
            EditorApplication.Exit(0);
        }
        catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
    }

    public static bool TryLanding(PrototypeBootstrap owner, Vector2 center, ref int attempts)
    {
        var exploration = owner.Exploration;
        var camera = Camera.main.GetComponent<WorldCameraController>();
        if (camera == null || exploration == null || exploration.Checking) return false;
        if (!exploration.Arrived)
        {
            if (!camera.IsMapView) return false;
            if (owner.TryFoundVillage(center)) throw new Exception("Founding before arrival");
            if (attempts++ > 0) throw new Exception("No viable landing near " + center);
            if (!exploration.ChooseRegion(center)) throw new Exception("Cannot choose region");
            return false;
        }
        var arrival = exploration.Arrival;
        var distant = arrival + Vector2.right * 64;
        if (camera.IsMapView || exploration.ChooseRegion(distant) || owner.TryFoundVillage(distant) ||
            exploration.Known(Vector3Int.FloorToInt(distant)) || !owner.TryFoundVillage(arrival) ||
            owner.Population.Current != 3 || !exploration.Known(Vector3Int.FloorToInt(arrival)))
            throw new Exception("Invalid landing or founding visibility");
        Debug.Log("LANDING_PASS " + arrival);
        return true;
    }

    private static bool CheckWorkshop(ConstructionSite site, int row)
    {
        var renderer = site.GetComponentInChildren<SpriteRenderer>();
        var sprite = renderer.sprite;
        if (!renderer.enabled || renderer.color != Color.white || sprite == null ||
            sprite.texture != Resources.Load<Texture2D>("Buildings/workshop_animation") ||
            sprite.texture.filterMode != FilterMode.Point || sprite.pixelsPerUnit != 16 ||
            sprite.pivot != new Vector2(12, 12) || sprite.rect.size != new Vector2(24, 32))
            throw new Exception("Invalid workshop artwork: " + site.Kind);
        var actual = (sprite.texture.height - (int)sprite.rect.y) / 32 - 1;
        if (actual != row && actual != row + 1) throw new Exception("Wrong workshop row: " + site.Kind);
        // A stopped mill can flutter its canvas, but the rotor stays on column zero until work begins.
        return row == 0 ? sprite.rect.x != 0 : actual == row;
    }

    private static void CheckBuildingVisual(ConstructionSite site, string resourceName)
    {
        var sprite = Resources.Load<Sprite>("Buildings/" + resourceName);
        var renderer = site.GetComponentInChildren<SpriteRenderer>();
        if (sprite == null || renderer == null || renderer.sprite != sprite || renderer.color != Color.white)
            throw new InvalidOperationException("Finished building sprite not displayed: " + resourceName);
    }
}
