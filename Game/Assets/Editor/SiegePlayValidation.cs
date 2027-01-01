using System.Collections.Generic;
using System.Linq;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static partial class CityTradePlayValidation
{
    private static bool siege, defenses;
    private static Vector3Int gate, wall, tower, post;
    private static int before;
    private static readonly List<Vector3Int> trail = new();

    public static void RunSiege() { siege = true; Run(); }
    public static void RunDefenses() { defenses = true; Run(); }

    private static void Reload(PrototypeBootstrap village)
    {
        original = village.GetInstanceID();
        var save = village.GetComponent<VillageSave>();
        Require(save.SaveVillage() && save.LoadVillage(), "reload siege state");
    }

    private static void CheckSiege(PrototypeBootstrap v)
    {
        var port = v.Commerce;
        var map = Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
        var city = map.WorldToCell(port.CityCenter(0));
        Time.timeScale = 10;
        v.GetComponent<VillageMessenger>().AutoPauseUrgent = false;
        if (v.Resources.StoredFood < 8) v.Resources.DepositFood(10);
        if (step == 1)
        {
            v.Exploration.Expedition.Assign(false);
            Require(!port.Siege(0, true) && v.Jobs.TrySetAssignments(0, 0, 0, 0), "peaceful city");
            for (int i = 0; i < 3; i++) Require(v.Development.Production.Assign(Trade.Militia, true), "militia");
            var squad = v.Jobs.Companies.Single();
            bool deployed = false;
            for (int turns = 0; turns < 2 && !deployed; turns++)
            for (int x = -3; x <= 3 && !deployed; x++)
            for (int y = -3; y <= 3 && !deployed; y++)
            {
                var cell = city + new Vector3Int(x, y);
                if (Enumerable.Range(0, 3).All(i => (cell + MilitaryCompany.Offset(Formation.Line, i, turns) - city).sqrMagnitude <= 16))
                    deployed = squad.Deploy(Formation.Line, cell, turns: turns);
            }
            Require(deployed && port.Negotiate(0, DiplomaticAction.War) && !port.Siege(0, true), "out of range");
            step++;
        }
        else if (step == 2)
        {
            if (!port.Siege(0, true)) return;
            step++;
        }
        else if (step == 3)
        {
            if (port.SiegeHealth(0) >= 240 || !v.Jobs.Workers.Any(w => w.Vitality < 100)) return;
            before = port.SiegeHealth(0);
            Reload(v);
            step++;
        }
        else if (step == 4)
        {
            Require(port.Besieged(0) && port.SiegeHealth(0) == before, "saved breach");
            Require(port.Siege(0, false) && !port.Besieged(0), "lift siege");
            foreach (var w in v.Jobs.Workers)
                typeof(WorkerController).GetProperty("Spear").SetValue(w, ToolMetal.Iron);
            step++;
        }
        else if (step == 5)
        {
            if (!port.Siege(0, true)) return;
            step++;
        }
        else if (step == 6 && !port.AtWar(0))
        {
            Require(!port.Besieged(0) && port.Raid == null && port.Relations(0) == -25 && port.Visit(0), "surrender");
            var winners = v.Jobs.Companies.Single();
            Debug.Log($"SIEGE_MORALE survivors={winners.Count} record={winners.BattleRecord}");
            Require(winners.BattleRecord == 10 - (3 - winners.Count) * 15, "one victory bonus net of casualties");
            Debug.Log("SIEGE_PASS range, assault, retaliation, reload, withdrawal, surrender");
            EditorApplication.Exit(0);
        }
    }

    private static void CheckDefenses(PrototypeBootstrap v)
    {
        var map = Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
        var port = v.Commerce;
        var forts = v.Forts;
        var stock = v.Resources;
        v.GetComponent<VillageMessenger>().AutoPauseUrgent = false;
        Time.timeScale = 12;
        if (stock.StoredFood < 8) stock.DepositFood(10);
        if (step == 1)
        {
            v.Exploration.Expedition.Assign(false);
            Require(v.Jobs.TrySetAssignments(0, 0, 0, 0) && port.Negotiate(0, DiplomaticAction.War), "hostilities");
            step++;
        }
        else if (step == 2)
        {
            if (port.Raid == null)
            {
                if (trail.Count > 0) step++;
                return;
            }
            var current = map.WorldToCell(port.Raid.Position);
            if (!trail.Contains(current)) trail.Add(current);
        }
        else if (step == 3)
        {
            stock.TryDeposit(stock.FreeWoodSpace);
            stock.DepositStone(12);
            gate = trail.Last(c => forts.CanPlace(c, FortKind.Gate));
            Require(forts.Order(gate, FortKind.Gate) && !forts.Order(gate, FortKind.Wall), "no overlap");
            var land = (from x in Enumerable.Range(-4, 9) from y in Enumerable.Range(-4, 9)
                let c = gate + new Vector3Int(x, y) where !trail.Contains(c) && forts.CanPlace(c, FortKind.Tower)
                orderby x*x+y*y select c).ToList();
            tower = land.First(c => land.Any(p => (p-c).sqrMagnitude <= 4 && p != c));
            post = land.First(p => (p-tower).sqrMagnitude <= 4 && p != tower);
            wall = land.Last(c => c != tower && c != post);
            Require(forts.Order(wall, FortKind.Wall) && forts.Order(tower, FortKind.Tower), "wall and tower");
            Require(v.Jobs.TrySetAssignments(0, 1, 0, 0), "builder");
            Reload(v);
            step++;
        }
        else if (step == 4)
        {
            if (forts.At(tower).health == 0 || forts.At(wall).health == 0 || forts.At(gate).health == 0) return;
            Require(v.Development.Production.Assign(Trade.Militia, true), "guard");
            var squad = v.Jobs.Companies.Single();
            Require(!squad.CanStand(wall, Formation.Line) && squad.CanStand(gate, Formation.Line) &&
                !squad.CanStand(tower, Formation.Line), "friendly gate");
            step++;
        }
        else if (step == 5)
        {
            if (forts.At(gate).health >= forts.At(gate).Capacity) return;
            Require(port.Raid != null, "gate attacked");
            before = forts.At(gate).health;
            Reload(v);
            step++;
        }
        else if (step == 6)
        {
            Require(forts.At(gate).health == before && port.Raid != null, "saved gate damage");
            step++;
        }
        else if (step == 7)
        {
            if (port.Raid != null) return;
            stock.TryDeposit(stock.FreeWoodSpace);
            stock.DepositStone(4);
            Require(forts.At(gate).health == 0 && forts.Repair(gate) && !forts.Repair(gate), "breach and repair");
            Require(forts.Remove(wall) && forts.At(wall) == null, "demolish");
            Require(v.Jobs.Companies.Single().Deploy(Formation.Line, post), "staff tower");
            step++;
        }
        else if (step == 8)
        {
            if (port.Raid == null || forts.At(tower).cooldown <= .5f) return;
            Require(forts.At(gate).health > 0, "rebuilt gate");
            Debug.Log("FORTS_PASS construction, friendly gate, blocking, breach, two reloads, repair, demolition, tower fire");
            EditorApplication.Exit(0);
        }
    }
}
