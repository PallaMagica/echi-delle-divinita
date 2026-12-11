using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class ForagingValidation
{
    private const string Request = "Temp/validate-foraging";
    [InitializeOnLoadMethod]
    private static void Install() { EditorApplication.update += CheckRequest; }
    private static void CheckRequest()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Check(); File.WriteAllText("Temp/foraging-validation-result.txt", "PASS"); }
        catch (Exception exception)
        { File.WriteAllText("Temp/foraging-validation-result.txt", exception.ToString()); Debug.LogException(exception); }
    }
    [MenuItem("Echi/Check Foraging Rules")]
    public static void Check()
    {
        var source = new FoodSource(Vector3Int.zero, Vector2.zero, 2) { Loaded = true };
        Require(source.Reserve(1), "first reservation");
        Require(!source.Reserve(2) && !source.Harvest(2), "exclusive ownership");
        Require(source.Harvest(1) && source.Remaining == 1, "finite stock");
        Require(source.Reserve(2), "released after harvest");
        source.Loaded = false;
        Require(!source.Harvest(2), "unloaded source cannot be harvested");
        source.Release(2);
        source.Loaded = true;
        Require(source.Remaining == 1 && source.Reserve(3) && source.Harvest(3), "stock survives unload");
        Require(!source.Reserve(4) && source.Remaining == 0, "depletion");
        var stone = new StoneSource(Vector3Int.one, Vector2.one, 2, StoneSourceKind.Pebbles) { Loaded = true };
        Require(stone.Reserve(10) && !stone.Reserve(11), "stone reservation");
        Require(stone.Harvest(10) && stone.Remaining == 1, "stone stock");
        stone.Loaded = false;
        stone.Loaded = true;
        Require(stone.Kind == StoneSourceKind.Pebbles && stone.Remaining == 1 &&
            stone.Reserve(11) && stone.Harvest(11) && stone.Remaining == 0,
            "stone depletion survives unload");
        Require(!stone.Reserve(12), "depleted stone cannot be reserved");
        CheckPrimitiveStoneGathering();
        CheckStoneExtraction();
        CheckPrimitiveResearch();
        CheckPartialPebbleDelivery();
        CheckResearchCatchup();
        CheckMasonryResearch();
        CheckPartialExtractedStoneDelivery();
        var root = new GameObject("Foraging validation");
        try
        {
            var ledger = root.AddComponent<ResourceLedger>();
            Require(ledger.DepositFood(100) == 25 && ledger.StoredFood == 40, "food capacity");
            Require(ledger.ConsumeFood(5) && ledger.StoredFood == 35 && ledger.StoredWood == 0, "separate food ledger");
            Require(!ledger.ConsumeFood(36) && ledger.StoredFood == 35, "no negative stock");
            Require(ledger.DepositStone(50) == ResourceLedger.StoneCapacity &&
                ledger.StoredStone == ResourceLedger.StoneCapacity && ledger.StoredFood == 35,
                "independent stone capacity");
            var coordinator = root.AddComponent<VillageJobCoordinator>();
            var worker = root.AddComponent<WorkerController>();
            coordinator.RegisterWorker(worker);
            Require(coordinator.TrySetAssignments(0, 0, 1) && coordinator.IsGatherer(worker), "gatherer assignment");
            Require(!coordinator.TrySetAssignments(1, 0, 1) && coordinator.Gatherers == 1, "workforce quota");
            Require(coordinator.TrySetAssignments(1, 0, 0) && !coordinator.IsGatherer(worker), "reassignment");
            Require(coordinator.TrySetAssignments(0, 0, 0, 1) && coordinator.IsStoneGatherer(worker),
                "stone worker assignment");
            Require(!coordinator.TrySetAssignments(0, 0, 1, 1), "shared workforce limit");
            var population = root.AddComponent<VillagePopulation>();
            population.Initialize(3, 3);
            population.SetFoodSupply(ledger);
            ledger.ConsumeFood(35);
            population.AdvanceSimulation(20);
            Require(population.Hungry, "food shortage");
            population.AddHouse();
            Require(population.Current == 3 && population.Capacity == 4, "hunger blocks arrivals");
            var arrivals = 0;
            population.ResidentArrived += () => arrivals++;
            population.DebugAddResident();
            Require(population.Current == 4 && population.Capacity == 5 && arrivals == 1,
                "debug resident maintains population and housing");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        Debug.Log("Foraging validation PASS: reservations, primitive stone gathering, stone extraction, primitive research, masonry research, depletion, unload, storage, jobs and hunger.");
    }
    private static void CheckPrimitiveStoneGathering()
    {
        var root = new GameObject("Primitive stone validation");
        root.SetActive(false);
        try
        {
            var world = root.AddComponent<InfiniteBiomeWorld>();
            var sources = (Dictionary<Vector3Int, StoneSource>)typeof(InfiniteBiomeWorld)
                .GetField("stoneSources", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(world);
            var rock = new StoneSource(Vector3Int.right, Vector2.right, 4, StoneSourceKind.Rock) { Loaded = true };
            var pebbles = new StoneSource(new Vector3Int(3, 0, 0), new Vector2(3, 0), 2,
                StoneSourceKind.Pebbles) { Loaded = true };
            sources.Add(rock.Cell, rock);
            sources.Add(pebbles.Cell, pebbles);

            Require(world.ReserveStone(Vector2.zero, 21) == pebbles && rock.Owner == 0,
                "primitive gatherer skips nearby rock for farther pebbles");
            Require(world.HarvestStone(pebbles, 21) && pebbles.Remaining == 1,
                "primitive gatherer can harvest pebbles");
            pebbles.Loaded = false;
            Require(world.ReserveStone(Vector2.zero, 22) == null && rock.Owner == 0,
                "rock alone cannot be reserved before tools");
            pebbles.Loaded = true;
            Require(pebbles.Kind == StoneSourceKind.Pebbles && pebbles.Remaining == 1 &&
                world.ReserveStone(Vector2.zero, 22) == pebbles,
                "pebble kind and stock survive unload");
            pebbles.Release(22);

            Require(rock.Reserve(23), "prepare already reserved rock");
            Require(!world.HarvestStone(rock, 23) && rock.Remaining == 4,
                "world rejects reserved rock without consuming stock");
            rock.Release(23);
            rock.Loaded = false;
            rock.Loaded = true;
            Require(rock.Kind == StoneSourceKind.Rock && rock.Remaining == 4,
                "rock kind and stock survive unload");
            sources.Remove(pebbles.Cell);
            Require(world.ReserveStone(Vector2.zero, 24) == null && rock.Owner == 0,
                "world with only rock does not reserve it");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
    private static void CheckStoneExtraction()
    {
        var worldRoot = new GameObject("Stone extraction world validation");
        worldRoot.SetActive(false);
        var researchRoot = new GameObject("Stone extraction research validation");
        try
        {
            var world = worldRoot.AddComponent<InfiniteBiomeWorld>();
            var sources = (Dictionary<Vector3Int, StoneSource>)typeof(InfiniteBiomeWorld)
                .GetField("stoneSources", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(world);
            var rock = new StoneSource(Vector3Int.right, Vector2.right, 4, StoneSourceKind.Rock) { Loaded = true };
            var pebbles = new StoneSource(new Vector3Int(3, 0, 0), new Vector2(3, 0), 2,
                StoneSourceKind.Pebbles) { Loaded = true };
            sources.Add(rock.Cell, rock);
            sources.Add(pebbles.Cell, pebbles);
            Require(!world.CanExtractStone && world.ReserveStone(Vector2.zero, 31) == pebbles,
                "missing research permits only pebbles");
            pebbles.Release(31);

            var ledger = researchRoot.AddComponent<ResourceLedger>();
            var storage = researchRoot.AddComponent<Storage>();
            storage.Initialize(ledger);
            var research = researchRoot.AddComponent<VillageResearch>();
            research.Initialize(ledger, 1, 1);
            world.SetResearch(research);
            Require(!world.CanExtractStone && world.ReserveStone(Vector2.zero, 32) == pebbles,
                "incomplete tools research keeps rocks locked");
            pebbles.Release(32);
            Require(ledger.TryDeposit(1) && !world.CanExtractStone,
                "wood requirement alone does not enable extraction");
            Require(storage.DepositStone(1, StoneSourceKind.Pebbles) == 1 && world.CanExtractStone,
                "tools deliveries enable extraction without rebinding research");
            Require(world.ReserveStone(Vector2.zero, 33) == rock &&
                world.HarvestStone(rock, 33) && rock.Remaining == 3,
                "unlocked gatherer selects and extracts nearer rock");
            Require(storage.DepositStone(1, rock.Kind) == 1 && ledger.StoredStone == 2 &&
                ledger.TotalPebblesDeposited == 1,
                "extracted rock deposits shared stone without counting as pebbles");
            rock.Loaded = false;
            Require(world.ReserveStone(Vector2.zero, 34) == pebbles,
                "pebbles remain gatherable after tools unlock");
            pebbles.Release(34);
            rock.Loaded = true;
            Require(rock.Kind == StoneSourceKind.Rock && rock.Remaining == 3 &&
                world.ReserveStone(Vector2.zero, 35) == rock && world.HarvestStone(rock, 35) &&
                rock.Remaining == 2, "rock stock and unlocked extraction survive unload");

            Require(world.ReserveStone(Vector2.zero, 36) == rock, "prepare reserved rock before unbinding research");
            world.SetResearch(null);
            Require(!world.CanExtractStone && !world.HarvestStone(rock, 36) && rock.Remaining == 2,
                "unbinding research rejects already reserved rock without consuming stock");
            rock.Release(36);
            var freshResearch = researchRoot.AddComponent<VillageResearch>();
            world.SetResearch(freshResearch);
            Require(!world.CanExtractStone && world.ReserveStone(Vector2.zero, 37) == pebbles,
                "new locked research does not inherit previous extraction unlock");
            pebbles.Release(37);
            world.SetResearch(research);
            Require(world.CanExtractStone && world.ReserveStone(Vector2.zero, 38) == rock,
                "completed research restores extraction when rebound");
            rock.Release(38);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(worldRoot);
            UnityEngine.Object.DestroyImmediate(researchRoot);
        }
    }

    private static void CheckPrimitiveResearch()
    {
        var root = new GameObject("Primitive research validation");
        try
        {
            var ledger = root.AddComponent<ResourceLedger>();
            var storage = root.AddComponent<Storage>();
            storage.Initialize(ledger);
            var research = root.AddComponent<VillageResearch>();
            var completions = 0;
            research.PrimitiveToolsCompleted += () => completions++;
            research.Initialize(ledger, 2, 3);
            Require(research.RequiredWood == 2 && research.RequiredPebbles == 3 &&
                !research.PrimitiveToolsUnlocked, "configured research starts locked");
            Require(storage.DepositStone(1) == 1 && storage.DepositStone(1, StoneSourceKind.Rock) == 1 &&
                ledger.TotalPebblesDeposited == 0, "debug and extracted stone are not pebble deliveries");
            Require(!ledger.TryDeposit(-1) && !ledger.TryDeposit(0) &&
                storage.DepositStone(-1, StoneSourceKind.Pebbles) == 0 &&
                storage.DepositStone(0, StoneSourceKind.Pebbles) == 0 &&
                ledger.TotalDeposited == 0 && ledger.TotalPebblesDeposited == 0,
                "invalid deposits do not advance research");
            var wood = 2;
            Require(storage.Deposit(ref wood) && wood == 0 && ledger.TotalDeposited == 2 &&
                !research.PrimitiveToolsUnlocked, "wood alone does not unlock primitive tools");
            Require(storage.DepositStone(2, StoneSourceKind.Pebbles) == 2 &&
                !research.PrimitiveToolsUnlocked, "both exact research requirements are needed");
            Require(storage.DepositStone(1, StoneSourceKind.Pebbles) == 1 &&
                research.PrimitiveToolsUnlocked && completions == 1 &&
                ledger.StoredWood == 2 && ledger.StoredStone == 5,
                "exact requirements unlock research without consuming stock");
            Require(ledger.TryConsume(2) && ledger.TotalDeposited == 2 &&
                research.PrimitiveToolsUnlocked, "consuming wood preserves cumulative progress and unlock");
            Require(storage.DepositStone(1, StoneSourceKind.Pebbles) == 1 && completions == 1,
                "later deliveries do not repeat research completion");
            storage.DepositStone(ResourceLedger.StoneCapacity);
            var pebblesBefore = ledger.TotalPebblesDeposited;
            Require(storage.DepositStone(10, StoneSourceKind.Pebbles) == 0 &&
                storage.DepositStone(10, StoneSourceKind.Pebbles) == 0 &&
                ledger.TotalPebblesDeposited == pebblesBefore && completions == 1,
                "repeated deliveries to full stone storage do not add progress");
            wood = ResourceLedger.InitialWoodCapacity + 2;
            Require(storage.Deposit(ref wood) && wood == 2 &&
                ledger.TotalDeposited == 2 + ResourceLedger.InitialWoodCapacity,
                "partial wood delivery counts accepted amount only");
            Require(!storage.Deposit(ref wood) && wood == 2 &&
                !ledger.TryDeposit(1) && ledger.TotalDeposited == 2 + ResourceLedger.InitialWoodCapacity,
                "full wood storage preserves cargo without duplicate progress");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void CheckPartialPebbleDelivery()
    {
        var root = new GameObject("Partial pebble validation");
        try
        {
            var ledger = root.AddComponent<ResourceLedger>();
            var storage = root.AddComponent<Storage>();
            storage.Initialize(ledger);
            var research = root.AddComponent<VillageResearch>();
            research.Initialize(ledger, 1, 2);
            storage.DepositStone(ResourceLedger.StoneCapacity - 1);
            var cargo = 4;
            cargo -= storage.DepositStone(cargo, StoneSourceKind.Pebbles);
            Require(cargo == 3 && ledger.TotalPebblesDeposited == 1,
                "partial pebble delivery counts accepted amount and preserves remainder");
            cargo -= storage.DepositStone(cargo, StoneSourceKind.Pebbles);
            Require(cargo == 3 && ledger.TotalPebblesDeposited == 1,
                "retrying partial pebble cargo at full storage does not duplicate progress");
            Require(ledger.TryDeposit(1) && !research.PrimitiveToolsUnlocked,
                "unaccepted pebble cargo cannot satisfy research");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void CheckResearchCatchup()
    {
        var root = new GameObject("Research catchup validation");
        var freshRoot = new GameObject("Fresh research session validation");
        try
        {
            var ledger = root.AddComponent<ResourceLedger>();
            ledger.TryDeposit(2);
            ledger.DepositStone(3, StoneSourceKind.Pebbles);
            var research = root.AddComponent<VillageResearch>();
            var completions = 0;
            research.PrimitiveToolsCompleted += () => completions++;
            research.Initialize(ledger, 2, 3);
            Require(research.PrimitiveToolsUnlocked && completions == 1 &&
                ledger.StoredWood == 2 && ledger.StoredStone == 3,
                "research counts deliveries made before initialization without spending them");

            var freshLedger = freshRoot.AddComponent<ResourceLedger>();
            var freshResearch = freshRoot.AddComponent<VillageResearch>();
            var freshCompletions = 0;
            freshResearch.PrimitiveToolsCompleted += () => freshCompletions++;
            freshResearch.Initialize(freshLedger, 0, -2, 0);
            Require(freshResearch.RequiredWood == 1 && freshResearch.RequiredPebbles == 1 &&
                freshResearch.RequiredExtractedStone == 1 &&
                !freshResearch.PrimitiveToolsUnlocked && freshLedger.TotalDeposited == 0 &&
                freshLedger.TotalPebblesDeposited == 0, "new session is independent and requirements clamp positive");
            // Invoke lifecycle hooks explicitly because this menu validation also runs outside Play mode.
            InvokeResearchLifecycle(freshResearch, "OnDisable");
            freshLedger.DepositStone(1, StoneSourceKind.Pebbles);
            Require(!freshResearch.PrimitiveToolsUnlocked, "pebbles alone cannot satisfy research");
            freshLedger.TryDeposit(1);
            Require(!freshResearch.PrimitiveToolsUnlocked && freshCompletions == 0,
                "disabled research unsubscribes from deliveries");
            InvokeResearchLifecycle(freshResearch, "OnEnable");
            Require(freshResearch.PrimitiveToolsUnlocked && freshCompletions == 1,
                "re-enabled research catches up missed deliveries");
            InvokeResearchLifecycle(freshResearch, "OnDisable");
            InvokeResearchLifecycle(freshResearch, "OnEnable");
            freshLedger.TryDeposit(1);
            freshLedger.DepositStone(1, StoneSourceKind.Pebbles);
            Require(freshCompletions == 1, "lifecycle cycles and later deliveries do not repeat completion");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(freshRoot);
        }
    }

    private static void CheckMasonryResearch()
    {
        var root = new GameObject("Masonry research validation");
        try
        {
            var ledger = root.AddComponent<ResourceLedger>();
            var storage = root.AddComponent<Storage>();
            storage.Initialize(ledger);
            var research = root.AddComponent<VillageResearch>();
            var completions = 0;
            research.StoneHousesCompleted += () => completions++;
            research.Initialize(ledger, 1, 1, 3);
            Require(research.RequiredExtractedStone == 3 && !research.StoneHousesUnlocked,
                "masonry starts locked with configured extracted stone requirement");
            Require(storage.DepositStone(2, StoneSourceKind.Rock) == 2 &&
                ledger.TotalExtractedStoneDeposited == 2 && research.MasonryStoneProgress == 0 &&
                !research.StoneHousesUnlocked, "rock delivered before tools cannot advance masonry");
            storage.DepositStone(2, StoneSourceKind.Pebbles);
            Require(!research.PrimitiveToolsUnlocked && !research.StoneHousesUnlocked,
                "masonry cannot bypass primitive tools prerequisite");
            Require(ledger.TryDeposit(1) && research.PrimitiveToolsUnlocked &&
                research.MasonryStoneProgress == 0, "tools unlock excludes earlier rock from masonry progress");
            storage.DepositStone(1);
            storage.DepositStone(1, StoneSourceKind.Pebbles);
            Require(research.MasonryStoneProgress == 0 && !research.StoneHousesUnlocked,
                "debug stone and pebbles after tools do not advance masonry");
            Require(storage.DepositStone(2, StoneSourceKind.Rock) == 2 &&
                research.MasonryStoneProgress == 2 && !research.StoneHousesUnlocked && completions == 0,
                "masonry requires the full extracted stone threshold");
            InvokeResearchLifecycle(research, "OnDisable");
            var stockBefore = ledger.StoredStone;
            Require(storage.DepositStone(1, StoneSourceKind.Rock) == 1 &&
                !research.StoneHousesUnlocked && completions == 0,
                "disabled masonry waits without losing accepted deliveries");
            InvokeResearchLifecycle(research, "OnEnable");
            Require(research.StoneHousesUnlocked && research.MasonryStoneProgress == 3 &&
                completions == 1 && ledger.StoredStone == stockBefore + 1 && ledger.StoredWood == 1,
                "masonry catches up at exact threshold without consuming resources");
            InvokeResearchLifecycle(research, "OnDisable");
            InvokeResearchLifecycle(research, "OnEnable");
            ledger.TryConsume(1);
            storage.DepositStone(1, StoneSourceKind.Rock);
            Require(research.StoneHousesUnlocked && research.MasonryStoneProgress >= 3 && completions == 1,
                "masonry unlock and single notification survive later deliveries and lifecycle cycles");
            var extractedBeforeSpending = ledger.TotalExtractedStoneDeposited;
            var progressBeforeSpending = research.MasonryStoneProgress;
            Require(ledger.TryConsumeStone(ledger.StoredStone) && ledger.StoredStone == 0 &&
                ledger.TotalExtractedStoneDeposited == extractedBeforeSpending &&
                research.MasonryStoneProgress == progressBeforeSpending &&
                research.StoneHousesUnlocked && completions == 1,
                "spending all stone preserves cumulative extraction and masonry unlock");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void CheckPartialExtractedStoneDelivery()
    {
        var root = new GameObject("Partial extracted stone validation");
        try
        {
            var ledger = root.AddComponent<ResourceLedger>();
            var storage = root.AddComponent<Storage>();
            storage.Initialize(ledger);
            var research = root.AddComponent<VillageResearch>();
            research.Initialize(ledger, 1, 1, 2);
            Require(!research.StoneHousesUnlocked && ledger.TotalExtractedStoneDeposited == 0 &&
                research.MasonryStoneProgress == 0, "new session has no masonry progress or unlock");
            ledger.TryDeposit(1);
            storage.DepositStone(1, StoneSourceKind.Pebbles);
            storage.DepositStone(ResourceLedger.StoneCapacity - ledger.StoredStone - 1);
            var cargo = 4;
            cargo -= storage.DepositStone(cargo, StoneSourceKind.Rock);
            Require(cargo == 3 && ledger.TotalExtractedStoneDeposited == 1 &&
                research.MasonryStoneProgress == 1 && !research.StoneHousesUnlocked,
                "partial extracted stone delivery counts only accepted cargo");
            cargo -= storage.DepositStone(cargo, StoneSourceKind.Rock);
            Require(cargo == 3 && storage.DepositStone(-1, StoneSourceKind.Rock) == 0 &&
                storage.DepositStone(0, StoneSourceKind.Rock) == 0 &&
                ledger.TotalExtractedStoneDeposited == 1 && research.MasonryStoneProgress == 1 &&
                !research.StoneHousesUnlocked, "full and invalid rock deposits cannot duplicate masonry progress");
            Require(!ledger.TryConsumeStone(-1) && !ledger.TryConsumeStone(0) &&
                !ledger.TryConsumeStone(ResourceLedger.StoneCapacity + 1) &&
                ledger.StoredStone == ResourceLedger.StoneCapacity && ledger.TotalExtractedStoneDeposited == 1,
                "invalid stone spending leaves stock and cumulative deliveries unchanged");
            Require(ledger.TryConsumeStone(5) && ledger.StoredStone == ResourceLedger.StoneCapacity - 5 &&
                ledger.TotalExtractedStoneDeposited == 1 && research.MasonryStoneProgress == 1 &&
                !research.StoneHousesUnlocked, "discarding full storage creates space without erasing research progress");
            cargo -= storage.DepositStone(cargo, StoneSourceKind.Rock);
            Require(cargo == 0 && ledger.StoredStone == ResourceLedger.StoneCapacity - 2 &&
                ledger.TotalExtractedStoneDeposited == 4 && research.MasonryStoneProgress == 4 &&
                research.StoneHousesUnlocked, "freeing full storage lets retained rock cargo advance and complete masonry");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void InvokeResearchLifecycle(VillageResearch research, string method)
    {
        typeof(VillageResearch).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(research, null);
    }

    private static void Require(bool condition, string rule)
    { if (!condition) throw new InvalidOperationException("Foraging validation failed: " + rule); }
}
