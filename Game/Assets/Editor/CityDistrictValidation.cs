using System;
using System.Linq;
using Echi.Gameplay;
using UnityEngine;
using B = Echi.Gameplay.VillageBuilding;

public static partial class CityProgressionValidation
{
    private static readonly B[] District = { B.Well, B.Latrine, B.Sheepfold, B.Weaver, B.Tailor,
        B.Infirmary, B.HerbGarden, B.Apothecary };
    private static readonly Trade[] Crew = { Trade.Caretaker, Trade.Shepherd, Trade.CraftPorter, Trade.Weaver,
        Trade.Tailor, Trade.Doctor, Trade.Herbalist, Trade.Apothecary };
    private const int Cycle = 4 * VillageLife.DaySeconds;
    private static bool integrated, districtReserve;
    private static double districtStart, nextLog;
    private static int tunics, herbs, visits, remedies, routeSales, imports, cycle;
    private static string manifest, health, hygiene, crafts;

    public static void RunIntegrated()
    {
        integrated = true;
        Run();
    }

    private static void Observe()
    {
        v.Commerce.Exchanged += (partner, item, quantity, delta) =>
        {
            revenue += delta;
            if (v.Commerce.Known(0) && partner == v.Commerce.Name(0))
            {
                if (delta > 0) routeSales += quantity;
                else imports += quantity;
            }
        };
        v.Economy.Crafts.Delivered += (item, quantity) =>
        {
            if (item == Good.Tunic) tunics += quantity;
            if (item == Good.Herbs) herbs += quantity;
        };
        v.Health.VisitCompleted += used => { visits++; if (used) remedies++; };
    }

    private static bool RunDistrict(double now)
    {
        var port = v.Commerce;
        var routes = port.Caravans;
        var jobs = v.Jobs;
        var production = v.Development.Production;
        if (!port.Known(0) && !jobs.Staffed(Trade.Explorer)) production.Assign(Trade.Explorer, true);
        if (port.Known(0) && jobs.Staffed(Trade.Explorer)) production.Assign(Trade.Explorer, false);
        if (port.Known(0) && port.Open && !routes.HasRoute(0))
        {
            if (!routes.OpenRoute(0, port) || !routes.SetOrder(0, TradeItem.Wool, false, 2, 100, 5) ||
                !routes.SetOrder(0, TradeItem.Tunic, true, 1, 300, 4))
                throw new Exception("Cannot authorize textile trade");
        }
        int built = 0;
        foreach (var kind in District)
        {
            var site = jobs.Constructions.FirstOrDefault(b => b.Kind == kind);
            if (site == null) v.Development.Build(kind);
            if (site == null || !site.IsComplete) break;
            built++;
        }
        foreach (var job in Crew)
            if (!jobs.Staffed(job) && jobs.Unassigned > 0) production.Assign(job, true);
        if (now >= nextLog)
        {
            nextLog = now + VillageLife.DaySeconds;
            Debug.Log($"DISTRICT t={now:F0} built={built} missing={string.Join(",", Crew.Where(t => !jobs.Staffed(t)))} " +
                $"route={routes.HasRoute(0)} wool={routeSales} imports={imports} tunics={tunics} herbs={herbs} doses={v.Health.Doses} visits={visits} " +
                $"water={v.Hygiene.WaterUsers} toilets={v.Hygiene.SanitationUsers} clean={v.Hygiene.CleaningSeconds:F0} repairs={v.Hygiene.RepairSeconds:F0}");
        }
        if (districtStart == 0)
        {
            if (built < District.Length || !routes.HasRoute(0) || wages == 0 || !Crew.All(jobs.Staffed)) return false;
            districtStart = now;
        }
        if (now - districtStart < (cycle + 1) * Cycle) return false;
        cycle++;
        manifest = routes.ExportJson();
        health = v.Health.ExportJson();
        hygiene = v.Hygiene.ExportJson();
        crafts = v.Economy.Crafts.ExportJson();
        Debug.Log($"CITY_CYCLE seed={seed} reserve={districtReserve} cycle={cycle} t={now:F0} people={v.Population.Current} food={v.Resources.StoredFood} " +
            $"cash={port.Balance} arrears={v.Economy.Payroll.ArrearsCents} revenue={revenue} wool={routeSales} imports={imports} tunics={tunics} " +
            $"visits={visits} remedies={remedies} doses={v.Health.Doses} water={v.Hygiene.WaterUsers} toilets={v.Hygiene.SanitationUsers}");
        return true;
    }

    private static void Check(string name, string before, string after)
    {
        if (!SnapshotTimes.Match(before, after)) throw new Exception(name + " changed on reload");
    }

    private static bool ResumeCampaign(PrototypeBootstrap restored)
    {
        v = restored;
        Check("caravans", manifest, v.Commerce.Caravans.ExportJson());
        Check("health", health, v.Health.ExportJson());
        Check("hygiene", hygiene, v.Hygiene.ExportJson());
        Check("crafts", crafts, v.Economy.Crafts.ExportJson());
        if (!v.Commerce.Caravans.HasRoute(0) || !Crew.All(v.Jobs.Staffed))
            throw new Exception("Route or crew lost on reload");
        if (cycle == 4)
        {
            if (tunics == 0 || herbs == 0 || routeSales + imports == 0 || remedies == 0 ||
                v.Hygiene.CleaningSeconds == 0 || v.Hygiene.RepairSeconds == 0)
                throw new Exception("Inactive district service");
            return false;
        }
        reload = false;
        Observe();
        return true;
    }
}
