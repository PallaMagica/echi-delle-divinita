using System;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;
public static class DevelopmentRulesValidation
{
    private static void Require(bool value, string message) { if (!value) throw new Exception(message); }
    [MenuItem("Echi/Check Development Rules")]
    public static void Check()
    {
        var root = new GameObject("Development rule validation");
        root.SetActive(false);
        try
        {
            var ledger = root.AddComponent<ResourceLedger>();
            var population = root.AddComponent<VillagePopulation>();
            population.Initialize(3, 0); population.SetFoodSupply(ledger);
            var house = root.AddComponent<ConstructionSite>();
            house.Initialize(ledger, null, population);
            house.Completed += population.AddHouse;
            ledger.TryDeposit(4); ledger.DepositStone(12);
            Require(house.TryClaimBuilder(1) && house.TryStart(1) && house.AdvanceBuild(1, 4), "base house build");
            Require(population.Capacity == 1, "base bed added once");
            Require(!house.StartUpgrade(6, 7) && ledger.StoredStone == 12, "upgrade reserve prevents spending");
            Require(house.StartUpgrade(6, 4) && !house.StartUpgrade(6, 4) && ledger.StoredStone == 6, "upgrade charged once");
            Require(population.Capacity == 1 && house.HasBaseHouse, "existing shelter retained during upgrade");
            Require(house.TryClaimBuilder(1) && house.AdvanceBuild(1, 4), "upgrade accepts real builder work");
            Require(house.IsStone && population.Capacity == 2 && !house.AdvanceBuild(1, 4), "upgrade adds exactly one bed");
            population.Initialize(10, 11); ledger.DepositFood(25);
            population.AdvanceSimulation(20);
            var progress = population.ArrivalProgressSeconds;
            population.SetArrivalsAllowed(false); population.AdvanceSimulation(60);
            Require(Mathf.Abs(population.ArrivalProgressSeconds - progress) < .001f && population.Current == 10, "arrival suspension preserves timer");
            population.SetArrivalsAllowed(true); population.AdvanceSimulation(40);
            Require(population.Current == 11, "arrival resumes from saved progress");
            var defaults = new VillageDevelopment.Settings();
            var standard = root.AddComponent<FieldPlot>();
            standard.Initialize(defaults.fieldYield, defaults.fieldGrowthSeconds, null);
            Require(standard.HarvestYield == 36, "standard field yields eighteen raw meals");
            typeof(FieldPlot).GetProperty("HasSickles", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).SetValue(standard, true);
            var capacity = (int)typeof(VillageSpecialWork).GetField("GrainCapacity",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetRawConstantValue();
            Require(standard.HarvestYield == 39 && capacity >= standard.HarvestYield,
                "sickles keep a standard harvest within one trip");

            var cropObject = new GameObject("Validation field"); cropObject.transform.SetParent(root.transform);
            var crop = cropObject.AddComponent<FieldPlot>(); crop.Initialize(18, 70, null);
            crop.Claim(1); crop.Work(1, 8); crop.Work(1, 4);
            Require(crop.Stage == CropStage.Growing, "field preparation and sowing");
            crop.AdvanceGrowth(69); Require(crop.Stage == CropStage.Growing, "growth duration");
            crop.AdvanceGrowth(1); crop.Claim(1); crop.Work(1, 8);
            Require(crop.Stock == 18 && crop.Stage == CropStage.Ready, "harvest generated once");
            crop.Release(1); crop.Claim(2);
            Require(crop.Take(1, 6) == 0 && crop.Take(2, 6) == 6 && crop.Stock == 12, "exclusive crop and partial pickup");
            crop.Work(2, 1000); Require(crop.Stock == 12, "waiting harvest not duplicated");
            Require(crop.Take(2, 20) == 12 && crop.Stage == CropStage.Preparation, "next cycle after harvest removed");
            var largeObject = new GameObject("Large field validation"); largeObject.transform.SetParent(root.transform);
            var large = largeObject.AddComponent<FieldPlot>(); large.Initialize(18, 70, null, 5, 3);
            Require(large.WorkerLimit == 3 && crop.WorkerLimit == 2, "worker capacity scales with area");
            large.WorkersAssigned = 3;
            for (var worker = 1; worker <= 4; worker++) large.Claim(worker);
            Require(!large.OwnedBy(4), "large field worker limit enforced");
            large.Work(1, 8); Require(large.Stage == CropStage.Preparation, "large field requires proportional preparation");
            large.Work(1, 6); large.Work(1, 7); large.AdvanceGrowth(70);
            large.Claim(1); large.Work(1, 23);
            Require(large.Stock == 30, "large field yield proportional to cultivated area");
            var rejected = false;
            try { large.Initialize(18, 70, null, 4, 4); }
            catch (ArgumentOutOfRangeException) { rejected = true; }
            Require(rejected, "field above 15 tiles rejected");
            Debug.Log("DEVELOPMENT_RULES_PASS upgrades, reserve, shelter, policies, crop ownership and conservation");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
