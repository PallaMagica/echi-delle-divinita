using System;
using System.Linq;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ExpeditionDemoValidation
{
    private static double start;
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
            if (EditorApplication.timeSinceStartup - start > 150) throw new Exception("Demo timed out");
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
                if (stock.Copper != 0 || !save.SaveVillage() || !save.LoadVillage())
                    throw new Exception("Could not resume ore delivery");
                stage++;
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
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }
}
