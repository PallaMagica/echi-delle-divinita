using System;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class CityTradePlayValidation
{
    private static double started;
    private static int attempts, original, step;
    private static long balance;
    private static string manifest;

    private static bool war, ultimatum;
    public static void RunUltimatum()
    {
        ultimatum = true;
        Run();
    }

    private static void CheckUltimatum(PrototypeBootstrap village)
    {
        var port = village.Commerce;
        var store = village.Resources;
        var save = village.GetComponent<VillageSave>();
        var advance = typeof(VillageLife).GetMethod("Advance",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        void Day() => advance.Invoke(village.Life, new object[] { (float)VillageLife.DaySeconds });
        Time.timeScale = 0;
        village.GetComponent<VillageMessenger>().AutoPauseUrgent = false;
        if (step == 1)
        {
            village.Exploration.Expedition.Assign(false);
            store.TryConsume(store.StoredWood);
            Require(port.Negotiate(0, DiplomaticAction.Tribute), "first tribute");
            Day();
            Require(port.Negotiate(0, DiplomaticAction.Tribute) && port.Relations(0) == -50 && !port.AtWar(0),
                "ultimatum before hostilities");
            original = village.GetInstanceID();
            Require(save.SaveVillage() && save.LoadVillage(), "reload ultimatum");
            step++;
        }
        else if (step == 2)
        {
            Day();
            Require(port.Negotiate(0, DiplomaticAction.Talks), "negotiate during grace period");
            Day();
            Require(!port.AtWar(0) && port.Relations(0) == -45, "avert war");
            original = village.GetInstanceID();
            Require(save.LoadVillage(), "replay ultimatum");
            step++;
        }
        else
        {
            Day();
            Require(!port.AtWar(0), "one full day to respond");
            Day();
            Require(port.AtWar(0), "unanswered ultimatum");
            Day();
            Require(port.Raid != null && port.Negotiate(0, DiplomaticAction.Peace) && port.Raid == null,
                "peace recalls active column");
            Debug.Log("ULTIMATUM_PASS saved deadline, talks, foreign declaration and immediate withdrawal");
            EditorApplication.Exit(0);
        }
    }

    private static Vector2 column, approach;
    private static int timber, strength;

    private static bool archerSupport;
    private static float closest = float.MaxValue;

    public static void RunArchers()
    {
        archerSupport = true;
        RunWar();
    }

    public static void RunWar()
    {
        war = true;
        Run();
    }

    private static void CheckWar(PrototypeBootstrap village)
    {
        var port = village.Commerce;
        var routes = port.Caravans;
        var store = village.Resources;
        var save = village.GetComponent<VillageSave>();
        var depot = (Vector2)village.Jobs.SharedStorage.transform.position;
        var production = village.Development.Production;
        village.GetComponent<VillageMessenger>().AutoPauseUrgent = false;
        if (store.StoredFood < 10) store.DepositFood(10);
        Time.timeScale = 12;
        if (step == 3)
        {
            if (!port.Open || !routes.Started) return;
            Require(routes.OpenRoute(0, port) && port.Negotiate(0, DiplomaticAction.War), "declare war");
            Require(port.AtWar(0) && !port.Visit(0) && !routes.HasRoute(0) && port.Relations(0) == -60 &&
                !port.Negotiate(0, DiplomaticAction.Peace), "embargo and daily limit");
            store.TryDeposit(store.FreeWoodSpace);
            step++;
        }
        else if (step == 4)
        {
            if (port.Raid == null || Vector2.Distance(port.Raid.Position, port.CityCenter(0)) < 2) return;
            Require(village.Jobs.TrySetAssignments(0, 0, 0, 0), "stop construction");
            store.TryDeposit(store.FreeWoodSpace);
            column = port.Raid.Position;
            strength = port.Raid.Count;
            timber = store.StoredWood;
            Require(strength >= 3 && port.Raid.Specialists == strength / 3, "mobilized column");
            original = village.GetInstanceID();
            Require(save.SaveVillage() && save.LoadVillage(), "reload during raid");
            step++;
        }
        else if (step == 5)
        {
            Require(port.AtWar(0) && port.Raid?.Count == strength && port.Raid.Specialists == strength / 3 && Vector2.Distance(port.Raid.Position, column) < .01f,
                "army resumes at saved location");
            step++;
        }
        else if (step == 6)
        {
            if (port.Raid != null)
            {
                if (Vector2.Distance(port.Raid.Position, depot) > 5) approach = port.Raid.Position;
                return;
            }
            Require(store.StoredWood == timber - strength, $"wood looted once {timber} to {store.StoredWood}");
            Require(production.Assign(Trade.Merchant, false) && village.Jobs.TrySetAssignments(0, 0, 0, 0), "release crew");
            for (int i = 0; i < 3; i++) Require(production.Assign(Trade.Militia, true), "defenders");
            var squad = village.Jobs.Companies[0];
            var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
            var at = map.WorldToCell(approach);
            bool deployed = false;
            for (int turns = 0; turns < 2 && !deployed; turns++)
                for (int x = -1; x <= 1 && !deployed; x++)
                    for (int y = -1; y <= 1 && !deployed; y++)
                        deployed = squad.Deploy(Formation.ShieldWall, at + new Vector3Int(x, y), turns: turns);
            Require(deployed, "defensive line");
            for (int i = 0; i < 3; i++)
            {
                typeof(WorkerController).GetProperty("Spear").SetValue(squad.Member(i), ToolMetal.Iron);
                typeof(WorkerController).GetProperty("Cuirass").SetValue(squad.Member(i), ToolMetal.Iron);
                typeof(WorkerController).GetProperty("DrillSeconds").SetValue(squad.Member(i), (float)WorkerController.FullTraining);
            }
            if (archerSupport)
            {
                Require(village.DebugSpawnResident(village.VillageCenter) && production.Assign(Trade.Militia, true),
                    "reserve archer");
                var archers = village.Jobs.Companies[1];
                // Choose a clear firing lane behind the line, toward the depot.
                bool ready = false;
                Require(archers.Specialize(Infantry.Archers), "choose archers");
                var rear = map.WorldToCell(depot) - squad.Target(0);
                var axis = squad.Turns == 0 ? Vector3Int.up : Vector3Int.right;
                if (Vector3.Dot(rear, axis) < 0) axis = -axis;
                for (int i = 0; i < 3 && !ready; i++)
                {
                    var front = squad.Target(i);
                    if (archers.CanStand(front - axis, Formation.Line))
                        ready = archers.Deploy(Formation.Line, front + axis);
                }
                Require(ready, "deploy rear rank");
                typeof(WorkerController).GetProperty("Bow").SetValue(archers.Member(0), true);
                typeof(WorkerController).GetProperty("Arrows").SetValue(archers.Member(0), WorkerController.QuiverSize);
            }
            step++;
        }
        else if (step == 7)
        {
            if (port.Raid == null) return;
            timber = store.StoredWood;
            step++;
        }
        else if (step == 8)
        {
            if (port.Raid != null)
            {
                if (archerSupport)
                    closest = Mathf.Min(closest, Vector2.Distance(port.Raid.Position, village.Jobs.Companies[1].Member(0).transform.position));
                return;
            }
            var messages = village.GetComponent<VillageMessenger>().Messages;
            Require(store.StoredWood == timber && village.Life.Deaths == 0 &&
                messages[messages.Count - 1].Title == "Incursione respinta", $"repel second raid {timber} to {store.StoredWood}, deaths {village.Life.Deaths}, {messages[messages.Count - 1].Title}");
            Require(village.Jobs.Companies[0].BattleRecord > 0, "repelled raid raises morale");
            Require(port.Negotiate(0, DiplomaticAction.Peace) && port.Relations(0) == -25 &&
                !port.AtWar(0) && port.Visit(0), "peace and visits");
            if (archerSupport)
            {
                var archers = village.Jobs.Companies[1];
                var archer = archers.Member(0);
                Require(archers.Arrows < WorkerController.QuiverSize,
                    $"rear rank fired, closest {closest}, goal {archers.Target(0)}, at {archer.transform.position}, rest {archer.Routine.ShouldRest}");
                Debug.Log("ARCHERS_PASS mixed defense against a foreign raid");
            }
            Debug.Log("WAR_PASS declaration, embargo, march, reload, looting, defense and peace");
            EditorApplication.Exit(0);
        }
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
            if (siege && step >= 1 && port.Known(0)) { CheckSiege(v); return; }
            if (defenses && step >= 1 && port.Known(0)) { CheckDefenses(v); return; }
            if (ultimatum && step >= 1 && port.Known(0)) { CheckUltimatum(v); return; }
            if (war && step >= 3) { CheckWar(v); return; }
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
