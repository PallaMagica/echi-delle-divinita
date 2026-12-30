using System;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CityTradePlayValidation
{
    private static double started;
    private static int attempts, original, step;
    private static long balance;
    private static string manifest;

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
        if (!ok) throw new Exception("City trade " + step + " · " + message);
    }

    private static Vector2 districtCenter;
    private static void Focus(VillageCommerce port)
    {
        var center = port.CityCenter(0);
        Camera.main.transform.position = new Vector3(center.x, center.y, Camera.main.transform.position.z);
    }

    private static void CheckTerrain()
    {
        var world = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>();
        var ground = world.GroundTilemap;
        for (int x = -48; x <= 64; x += 2)
        for (int y = -48; y <= 64; y += 2)
        {
            var cell = new Vector3Int(x, y, 0);
            bool passable = ground.HasTile(cell);
            for (int dx = 0; dx < 2; dx++)
            for (int dy = 0; dy < 2; dy++)
            {
                var point = ground.GetCellCenterWorld(cell + new Vector3Int(dx, dy, 0));
                passable &= world.TrySampleMapBiome(point, out int biome) && biome >= 2 && biome <= 8;
            }
            Require(world.IsWalkableCell(cell) == passable, "terrain cache");
        }
    }

    private static void CheckDistrict(VillageCommerce port)
    {
        var market = GameObject.Find("Thalassia");
        Require(market != null && port.CityCenter(0) == districtCenter &&
            market.GetComponent<SpriteRenderer>().sprite.texture == Resources.Load<Texture2D>("foreign_architecture"),
            "world market");
        int buildings = 0, residents = 0, lanes = 0;
        foreach (var renderer in market.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!renderer.enabled || renderer.sprite == null) continue;
            if (renderer.sprite.texture.name == "foreign_architecture") buildings++;
            if (renderer.sprite.texture.name == "foreign_people") residents++;
            if (renderer.name == "Via") lanes++;
        }
        Debug.Log($"DISTRICT buildings={buildings} residents={residents} lanes={lanes}");
        Require(buildings >= 10 && residents >= 8 && lanes > 0, "populated world district");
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
            var treasury = v.TradeOffer.Treasury;
            var depot = v.Resources;
            var production = v.Development.Production;
            var port = v.Commerce;
            var routes = port.Caravans;
            if (step == 4)
            {
                Require(port.Visiting < 0 && port.Known(0) && routes.HasRoute(0), "contact and route");
                Require(port.Balance == balance && SnapshotTimes.Match(manifest, routes.ExportJson()), "cargo on reload");
                Require(port.Relations(0) == 10 && !port.Negotiate(0, DiplomaticAction.Gift), "saved diplomacy");
                var district = GameObject.Find("Thalassia").transform.Find("Quartiere di Thalassia");
                Require(!district.gameObject.activeSelf, "distant district sleeps on reload");
                Focus(port);
                Require(port.Visit(0), "revisit");
                port.Leave();
                Time.timeScale = 15;
                step++;
                return;
            }
            if (step == 5)
            {
                if (port.Count(TradeItem.Tunic) == 0) return;
                Require(port.Count(TradeItem.Tunic) == 1 && port.Balance == balance - 300, "single imported tunic");
                CheckDistrict(port);
                Require(port.Relations(0) == 15, "trade improves relations");
                Debug.Log("CITY_TRADE_PASS expedition, caravan, route, visit, reload and settlement");
                EditorApplication.Exit(0);
                return;
            }
            Time.timeScale = 15;
            v.Population.SetArrivalsAllowed(false);
            if (step == 0)
            {
                CheckTerrain();
                Require(!v.Development.Build(VillageBuilding.Market), "early market");
                typeof(VillageDevelopment).GetProperty("Era").SetValue(v.Development, 2);
                depot.DepositFood(15);
                Require(!port.Negotiate(0, DiplomaticAction.Gift), "unconfirmed contact");
                Require(v.Exploration.Expedition.Assign(true), "explorer");
                step = 1;
            }
            else if (step == 1)
            {
                if (!port.Known(0)) return;
                districtCenter = port.CityCenter(0);
                Focus(port);
                v.Exploration.Expedition.Assign(false);
                typeof(VillageDevelopment).GetProperty("Era").SetValue(v.Development, 3);
                v.Jobs.TrySetAssignments(0, 1, 0, 0);
                depot.TryDeposit(depot.FreeWoodSpace);
                depot.DepositStone(10);
                Require(v.Development.Build(VillageBuilding.Market) && !v.Development.Build(VillageBuilding.Market), "single market");
                step++;
            }
            else if (step == 2)
            {
                depot.TryDeposit(depot.FreeWoodSpace);
                if (!production.Market.IsComplete) return;
                CheckDistrict(port);
                Require(production.Assign(Trade.Merchant, true), "activate market");
                Require(treasury.TryCredit(2000, "Test"), "fund city");
                step++;
            }
            else if (step == 3)
            {
                if (!port.Open || !routes.Started) return;
                Time.timeScale = 0;
                int wood = depot.StoredWood;
                Require(routes.Trade(TradeItem.Wood, 1, port) && port.Balance == 2100 &&
                    depot.StoredWood == wood - 1, "visitor sale");
                Require(port.Relations(0) == 0 && !port.Negotiate(0, DiplomaticAction.Tribute), "no room for tribute");
                Require(port.Negotiate(0, DiplomaticAction.Gift) && depot.StoredWood == wood - 3 &&
                    port.Relations(0) == 10 && !port.Negotiate(0, DiplomaticAction.Tribute), "gift and daily limit");
                Require(routes.OpenRoute(0, port) && routes.SetOrder(0, TradeItem.Tunic, true, 1, 500, 5), "route");
                Require(port.Visit(0), "visit");
                balance = port.Balance;
                manifest = routes.ExportJson();
                original = v.GetInstanceID();
                var save = v.GetComponent<VillageSave>();
                Require(save.SaveVillage() && save.LoadVillage(), "reload");
                step = 4;
            }
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
}
