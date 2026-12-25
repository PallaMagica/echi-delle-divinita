using System;
using System.Linq;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ExpeditionDemoValidation
{
    private static double start;
    private static float savedProgress;
    private static int original, count, stage;

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch validation only");
        EditorSceneManager.OpenScene("Assets/Scenes/ExpeditionDemo.unity");
        start = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup - start > 210) throw new Exception($"Demo timed out at stage {stage}");
            if (!Application.isPlaying) return;
            EditorApplication.QueuePlayerLoopUpdate();
            var village = UnityEngine.Object.FindFirstObjectByType<PrototypeBootstrap>();
            if (village == null || !village.VillageStarted) return;
            var map = village.Exploration;
            if (original != 0 && original == village.GetInstanceID()) return;
            Time.timeScale = 6;
            if (original == 0)
            {
                if (map.DiscoveryCount < 2) return;
                count = map.DiscoveryCount;
                original = village.GetInstanceID();
                var save = village.GetComponent<VillageSave>();
                if (map.PendingDiscoveries != count || !save.SaveVillage() || !save.LoadVillage())
                    throw new Exception("Could not resume a demo journey");
                return;
            }
            if (map.DiscoveryCount < count) throw new Exception("Lost discoveries on reload");
            if (map.Expedition.Completed == 0 || village.Jobs.Staffed(Trade.Explorer)) return;
            var mining = map.Mining;
            var copper = new Vector2Int(50, 19);
            var iron = new Vector2Int(54, 13);
            var stock = village.Resources;
            if (stage == 0)
            {
                var reports = village.GetComponent<VillageMessenger>().Messages;
                var sprites = village.GetComponentsInChildren<SpriteRenderer>()
                    .Select(r => r.sprite).Intersect(Resources.LoadAll<Sprite>("Discoveries")).Count();
                if (sprites != 5 || map.DiscoveryCount != 5 || map.PendingDiscoveries != 0 ||
                    reports.Count(m => m.Detail.Contains("ha segnalato un luogo")) != 5)
                    throw new Exception($"Incomplete demo: {sprites} sprites, {map.DiscoveryCount} discoveries");
                if (mining.Open(new Vector2Int(59, 21)) || mining.Assign(copper))
                    throw new Exception("Invalid mine accepted");
                if (Resources.Load<Sprite>("Buildings/mine_entry") == null)
                    throw new Exception("Missing mine entrance");
                int wood = stock.StoredWood, stone = stock.StoredStone;
                if (!mining.Open(copper) || mining.Open(copper) || stock.StoredWood != wood - 6 ||
                    stock.StoredStone != stone - 4 || !mining.Assign(copper))
                    throw new Exception("Copper mine setup failed");
                var miner = village.Residents.Single(w => village.Jobs.TradeOf(w) == Trade.Miner);
                if (!village.Jobs.TrySetAssignments(1, 0) || village.Jobs.TradeOf(miner) != Trade.Miner ||
                    !village.Jobs.TrySetAssignments(0, 0) || mining.Open(iron))
                    throw new Exception("Miner reassigned or unaffordable mine opened");
                stage++;
                return;
            }
            if (stage == 1)
            {
                if (!village.Residents.Any(w => w.CarryingOre)) return;
                original = village.GetInstanceID();
                var save = village.GetComponent<VillageSave>();
                if (stock.Copper != 0 || village.Development.Production.MetallurgyUnlocked || !save.SaveVillage() || !save.LoadVillage())
                    throw new Exception("Could not resume ore delivery");
                stage++;
                return;
            }
            var production = village.Development.Production;
            if (stage >= 4)
            {
                TestMetallurgy(village, production, stock);
                return;
            }
            if (!village.Jobs.Staffed(Trade.Miner)) throw new Exception("Lost miner");
            if (stock.Copper == 0) return;
            if (stage == 2)
            {
                stock.TryDeposit(stock.FreeWoodSpace);
                if (mining.Open(copper) || !mining.Open(iron) || !mining.Assign(iron))
                    throw new Exception("Iron mine setup failed");
                stage++;
                return;
            }
            if (stock.Iron == 0) return;
            if (stock.Copper != 2 || stock.Iron != 2) throw new Exception("Incorrect ore totals");
            Debug.Log("EXPEDITION_DEMO_PASS five discoveries, mining and ore delivery after reload");
            if (!production.MetallurgyUnlocked || !production.Assign(Trade.Miner, false) ||
                !village.Jobs.TrySetAssignments(0, 1)) throw new Exception("Metallurgy unlock failed");
            stage++;
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    private static void TestMetallurgy(PrototypeBootstrap village, VillageProduction production, ResourceLedger stock)
    {
        if (stage == 4)
        {
            // Supply construction materials only. All ore comes from the two mine trips.
            stock.TryDeposit(stock.FreeWoodSpace);
            if (production.Kiln == null) { village.Development.Build(VillageBuilding.Kiln); return; }
            if (!production.Kiln.IsComplete) return;
            if (production.Foundry == null) { village.Development.Build(VillageBuilding.Foundry); return; }
            if (!production.Foundry.IsComplete) return;
            if (village.Development.Build(VillageBuilding.Kiln) || !village.Jobs.TrySetAssignments(0, 0) ||
                !production.Assign(Trade.CharcoalBurner, true) || !production.Assign(Trade.Smelter, true))
                throw new Exception("Workshop setup failed");
            stage++;
            return;
        }
        if (!village.Jobs.Staffed(Trade.CharcoalBurner) || !village.Jobs.Staffed(Trade.Smelter))
            throw new Exception("Lost metalworkers");
        if (stage == 5)
        {
            if (production.SmeltingProgress < .25f) return;
            savedProgress = production.SmeltingProgress;
            original = village.GetInstanceID();
            var save = village.GetComponent<VillageSave>();
            if (stock.Copper != 2 || stock.Iron != 2 || stock.Charcoal != 2 || stock.StoredWood != 6 ||
                !save.SaveVillage() || !save.LoadVillage()) throw new Exception("First charcoal batch or save failed");
            stage++;
            return;
        }
        if (stage == 6)
        {
            if (production.SmeltingProgress < savedProgress - .001f)
                throw new Exception("Lost smelting progress");
            stage++;
        }
        if (stock.IronIngots == 0) return;
        if (stock.Copper != 0 || stock.Iron != 0 || stock.CopperIngots != 1 || stock.IronIngots != 1 ||
            stock.StoredWood != 4 || stock.Charcoal != 2 || !production.MetallurgyUnlocked)
            throw new Exception("Incorrect metallurgy balance");
        Debug.Log("METALLURGY_PASS both workshops, reserve, ingots and mid-cycle reload");
        EditorApplication.Exit(0);
    }
}
