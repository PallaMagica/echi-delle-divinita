using System;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using B = Echi.Gameplay.VillageBuilding;

// Exercise the same decisions available to the sovereign, without seeding stock or residents.
public static partial class CityProgressionValidation
{
    private static int attempts, seed, candidate;
    private static double started, next, report, city, previous, hungry;
    private static PrototypeBootstrap v;
    private static int low = int.MaxValue, exports, firstCityPopulation;
    private static long revenue;
    private static double firstCity, wages;
    private static bool reload, funded;
    private static int original;
    private static long cash, debt;
    private static int residents, food;

    private static readonly Trade[] MetalCrew = { Trade.Miner, Trade.CharcoalBurner, Trade.Smelter, Trade.Smith };

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run on a batch copy.");
        var args = Environment.GetCommandLineArgs();
        districtReserve = integrated && Array.IndexOf(args, "-districtReserve") >= 0;
        funded = integrated || Array.IndexOf(args, "-fundPayroll") >= 0;
        int i = Array.IndexOf(args, "-balanceSeed");
        seed = i < 0 ? 1234 : int.Parse(args[i + 1]);
        EditorSceneManager.OpenScene("Assets/Scenes/IslandBiomeDemo.unity");
        var world = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>());
        world.FindProperty("randomizeSeedOnPlay").boolValue = false;
        world.FindProperty("seed").intValue = seed;
        world.ApplyModifiedPropertiesWithoutUndo();
        started = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup - started > 600) throw new Exception("Progression timeout");
            if (!Application.isPlaying) return;
            EditorApplication.QueuePlayerLoopUpdate();
            if (reload)
            {
                var restored = UnityEngine.Object.FindFirstObjectByType<PrototypeBootstrap>();
                if (restored == null || restored.GetInstanceID() == original || !restored.VillageStarted) return;
                if (restored.Development.Era != 3 || !restored.Economy.WagesActive ||
                    restored.Population.Current != residents || restored.Resources.StoredFood != food ||
                    restored.Commerce.Balance != cash || restored.Economy.Families.TotalCents != revenue - cash ||
                    restored.Economy.Payroll.ArrearsCents != debt)
                    throw new Exception("City ledger changed on reload");
                if (integrated && ResumeCampaign(restored)) return;
                Debug.Log($"PROGRESSION_PASS seed={seed} funded={funded} city={firstCity:F0} citizens={firstCityPopulation} " +
                    $"market={city:F0} wages={wages:F0} end={previous:F0} pop={restored.Population.Current} food={restored.Resources.StoredFood} minimum={low} " +
                    $"hunger={hungry:F1} " +
                    $"exports={exports} revenue={revenue} " +
                    $"cash={restored.Commerce.Balance} " +
                    $"households={restored.Economy.Families.TotalCents} arrears={debt}");
                EditorApplication.Exit(0);
                return;
            }
            Time.timeScale = 15;
            Time.captureDeltaTime = .02f;
            if (v == null) v = UnityEngine.Object.FindFirstObjectByType<PrototypeBootstrap>();
            if (v == null) return;
            if (!v.VillageStarted)
            {
                DevelopmentPlayValidation.TryLanding(v, Camera.main.transform.position, ref attempts);
                return;
            }
            double now = v.Life.Elapsed;
            if (city > 0) low = Math.Min(low, v.Resources.StoredFood);
            if (v.Population.Hungry) hungry += now - previous;
            previous = now;
            if (now < next) return;
            next = now + 2;
            Govern(now);
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }

    private static void Govern(double now)
    {
        var d = v.Development;
        var p = d.Production;
        var r = v.Resources;
        var j = v.Jobs;
        var pop = v.Population;
        var map = v.Exploration;
        if (now >= report)
        {
            report += 180;
            Debug.Log($"PROGRESSION seed={seed} t={now:F0} era={d.Era} pop={pop.Current}/{pop.Capacity} " +
                $"adults={j.Workers.Count} stoneHomes={d.StoneHouseCount} food={r.StoredFood} " +
                $"hunger={hungry:F1} wood={r.StoredWood} stone={r.StoredStone} " +
                $"fields={d.Fields.Count} grain={r.GrainStock} bread={r.Bread} trips={map.Expedition.Completed} " +
                $"ore={r.Copper+r.Iron} ingots={r.CopperIngots+r.IronIngots} tools={p.Smithy.HasMetalTools} " +
                $"cash={v.Commerce.Balance} reserved={v.Economy.Payroll.ReservedCents} {d.Message}");
        }
        if (now > (integrated ? 16000 : 9000)) throw new Exception("Campaign stalled");
        int n = j.Workers.Count;
        if (!v.Research.StoneHousesUnlocked && r.FreeStoneSpace == 0) r.TryConsumeStone(5);
        if (v.Research.StoneHousesUnlocked && !d.CampaignActive && d.StoneHouseCount < 10) d.StartCampaign();
        int wood = n >= 20 ? 3 : n >= 14 ? 2 : 1;
        int stone = n < 4 || v.Research.StoneHousesUnlocked && r.StoredStone >= 20 ? 0 : n >= 15 ? 2 : 1;
        int free = j.Unassigned + j.Gatherers + j.Lumberjacks + j.Builders + j.StoneGatherers;
        int gather = Math.Max(0, Math.Min(n >= 12 ? n / 3 : (n + 1) / 2, free - wood - stone - 1));
        if (integrated && d.Era >= 3)
        {
            if (districtReserve)
            {
                wood = 2;
                stone = Math.Min(stone, 1);
            }
            gather = Math.Min(gather, districtReserve ? 9 : 7);
        }
        if (!j.TrySetAssignments(wood, 1, gather, stone))
            throw new Exception($"Invalid staffing at {now:F0} s");
        if (d.Era < 2) return;
        pop.SetArrivalsAllowed(pop.Current < 42);
        if (d.ResearchHall == null) d.Build(B.ResearchHall);
        if (d.ResearchHall != null && d.ResearchHall.IsComplete && !d.AgricultureUnlocked)
        { d.StartAgriculture(); d.SetResearchWorkers(1); }
        if (d.Granary == null) d.Build(B.Granary);
        if (!d.AgricultureUnlocked) return;
        if (j.Researchers > 0) d.SetResearchWorkers(0);
        int targetFields = districtReserve && d.Era >= 3 ? Math.Max(n / 5, pop.Current / 5) : n / 5;
        if (d.Fields.Count < targetFields)
        {
            for (int k = 0; k < 16; k++)
            {
                int i = candidate++ % 2401;
                if (d.TryPlaceField(v.VillageCenter + new Vector2(i % 49 - 24, i / 49 - 24))) break;
            }
        }
        foreach (var field in d.Fields)
            if (field.WorkersAssigned == 0 && j.Unassigned > 0) d.SetFieldWorkers(field, 1);
        void Staff(Trade t)
        {
            if (!j.Staffed(t) && j.Unassigned > 0) p.Assign(t, true);
        }
        if (!p.Smithy.HasMetalTools)
        {
            if (!j.Staffed(Trade.Miner))
            {
                Staff(Trade.Explorer);
                if (j.Unassigned > 0)
                    foreach (var cell in map.Mining.KnownDeposits)
                        if (map.Mining.Assign(cell) || map.Mining.Open(cell) && map.Mining.Assign(cell)) break;
            }
            else if (j.Staffed(Trade.Explorer)) p.Assign(Trade.Explorer, false);
            if (p.MetallurgyUnlocked)
            {
                if (p.Kiln == null) d.Build(B.Kiln);
                if (p.Foundry == null) d.Build(B.Foundry);
                Staff(Trade.CharcoalBurner);
                Staff(Trade.Smelter);
                if (p.Smithy.Unlocked)
                {
                    if (p.Forge == null) d.Build(B.Forge);
                    Staff(Trade.Smith);
                    if (p.Smithy.Order == ForgedTool.None)
                        p.Smithy.Commission(ForgedTool.Sickles, r.CopperIngots > 0 ? ToolMetal.Copper : ToolMetal.Iron);
                }
            }
        }
        else
        {
            foreach (var job in MetalCrew)
                if (j.Staffed(job)) p.Assign(job, false);
        }
        if (p.Unlocked)
        {
            if (p.Mill == null) d.Build(B.Mill);
            if (p.Bakery == null) d.Build(B.Bakery);
            Staff(Trade.Miller);
            Staff(Trade.Baker);
            Staff(Trade.Porter);
        }
        if (pop.Current >= 40) v.GetComponent<VillageSteward>().Nominate();
        if (d.Era >= 3) RunMarket(now);
    }

    private static void RunMarket(double now)
    {
        var p = v.Development.Production;
        var j = v.Jobs;
        var r = v.Resources;
        var pop = v.Population;
        if (firstCity == 0)
        {
            firstCity = now;
            firstCityPopulation = pop.Current;
            if (integrated) Observe();
        }
        if (p.Market == null) v.Development.Build(B.Market);
        if (!j.Staffed(Trade.Merchant) && j.Unassigned > 0) p.Assign(Trade.Merchant, true);
        if (v.Commerce.Open)
        {
            if (city == 0)
            {
                city = now;
                v.Economy.Payroll.TryScheduleTax(VillagePayroll.Tax.Progressive);
                if (funded)
                    for (int job = 1; job <= 6 + (int)Trade.Caretaker; job++)
                        if (!v.Economy.Payroll.TryScheduleRate(job, 100)) throw new Exception("Invalid rate");
            }
            var routes = v.Commerce.Caravans;
            long before = v.Commerce.Balance + v.Economy.Families.TotalCents;
            if (r.StoredWood > 6 && routes.Trade(TradeItem.Wood, 1, v.Commerce)) exports++;
            if (v.Economy.ExportLimit > 0 && routes.Trade(TradeItem.Bread, 1, v.Commerce)) exports++;
            if (!integrated) revenue += v.Commerce.Balance + v.Economy.Families.TotalCents - before;
            bool ready = !funded || now - city >= VillageLife.DaySeconds && v.Commerce.Balance >= 100L * (j.Workers.Count - j.Unassigned);
            if (districtReserve) ready &= v.Commerce.Balance >= 200L * (j.Workers.Count - j.Unassigned);
            if (ready && v.Commerce.Balance > 0 && !v.Economy.WagesActive && v.Economy.Activate()) wages = now;
        }
        if (integrated)
        {
            if (!RunDistrict(now)) return;
        }
        else if (wages == 0 || now - wages < 4 * VillageLife.DaySeconds) return;
        cash = v.Commerce.Balance;
        residents = pop.Current;
        food = r.StoredFood;
        long funds = cash + v.Economy.Families.TotalCents;
        debt = v.Economy.Payroll.ArrearsCents;
        if (funds != revenue) throw new Exception($"Money imbalance {funds} vs {revenue}");
        Time.timeScale = 0;
        original = v.GetInstanceID();
        var save = v.GetComponent<VillageSave>();
        if (!save.SaveVillage() || !save.LoadVillage()) throw new Exception("City save failed");
        reload = true;
    }
}
