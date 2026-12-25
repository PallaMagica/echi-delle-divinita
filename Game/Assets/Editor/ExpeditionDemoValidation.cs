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
                if (stage >= 8) TestForge(village, production, stock);
                else TestMetallurgy(village, production, stock);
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
            if (production.Smithy.Unlocked || village.Development.Build(VillageBuilding.Forge))
                throw new Exception("Forge available before the first ingot");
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
        if (!production.Assign(Trade.CharcoalBurner, false) || !production.Assign(Trade.Smelter, false) ||
            !village.Jobs.TrySetAssignments(0, 1)) throw new Exception("Could not free the construction crew");
        stage++;
    }

    private static void TestForge(PrototypeBootstrap village, VillageProduction production, ResourceLedger stock)
    {
        var smithy = production.Smithy;
        if (stage == 8)
        {
            stock.TryDeposit(stock.FreeWoodSpace);
            if (production.Forge == null) { village.Development.Build(VillageBuilding.Forge); return; }
            if (!production.Forge.IsComplete) return;
            if (!village.Jobs.TrySetAssignments(0, 0) || village.Development.Build(VillageBuilding.Forge) ||
                !production.Assign(Trade.Smith, true) || !smithy.Commission(ForgedTool.Picks, ToolMetal.Copper) ||
                smithy.Commission(ForgedTool.Sickles, ToolMetal.Iron))
                throw new Exception("Forge setup or order exclusivity failed");
            stage++;
            return;
        }
        if (!village.Jobs.Staffed(Trade.Smith)) throw new Exception("Lost smith");
        if (stage == 9)
        {
            if (smithy.Progress < .3f) return;
            savedProgress = smithy.Progress;
            original = village.GetInstanceID();
            var save = village.GetComponent<VillageSave>();
            if (stock.CopperIngots != 1 || stock.Charcoal != 2 || !save.SaveVillage() || !save.LoadVillage())
                throw new Exception("Mid-order save failed");
            stage++;
            return;
        }
        if (stage == 10)
        {
            if (smithy.Order != ForgedTool.Picks || smithy.Progress < savedProgress - .001f)
                throw new Exception("Lost forge order");
            stage++;
        }
        if (smithy.Order != ForgedTool.None) return;
        if (stage == 11)
        {
            if (stock.WorkRate(ForgedTool.Picks) != 1.25f || stock.CopperIngots != 0 || stock.Charcoal != 1 ||
                !smithy.Commission(ForgedTool.Axes, ToolMetal.Iron))
                throw new Exception("Incorrect copper tool delivery");
            stage++;
            return;
        }
        if (stage == 12)
        {
            original = village.GetInstanceID();
            var save = village.GetComponent<VillageSave>();
            if (!save.SaveVillage() || !save.LoadVillage()) throw new Exception("Finished tools save failed");
            stage++;
            return;
        }
        if (!smithy.Unlocked || !production.MetallurgyUnlocked || stock.IronIngots != 0 || stock.Charcoal != 0 ||
            stock.WorkRate(ForgedTool.Axes) != 1.5f || stock.WorkRate(ForgedTool.Picks) != 1.25f ||
            stock.WorkRate(ForgedTool.Sickles) != 1f || smithy.Commission(ForgedTool.Sickles, ToolMetal.Copper))
            throw new Exception("Tool effects, cost or unlock lost on reload");
        Debug.Log("FORGE_PASS copper picks, iron axes, stock and order restoration");
        EditorApplication.Exit(0);
    }
}
