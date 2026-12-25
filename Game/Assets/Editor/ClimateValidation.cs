using System;
using System.Collections.Generic;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEngine;

public static class ClimateValidation
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception("Climate validation failed: " + message);
    }

    [MenuItem("Echi/Check Seasons and Weather")]
    public static void Check()
    {
        var climate = new VillageClimate(1234);
        Require(climate.At(0).Hour == 6 && climate.At(0).Weather == Weather.Clear, "opening weather");
        var seen = new HashSet<Weather>();
        bool variation = false;
        for (int i = 0; i < 160; i++)
        {
            double elapsed = i * VillageClimate.PeriodSeconds + 37.125;
            var forecast = climate.At(elapsed);
            seen.Add(forecast.Weather);
            Require(forecast.Day == (i + 1) / 4 + 1 && forecast.Season == (Season)((i + 1) / 4 % 4),
                "midnight changes day and season together");
            Require(forecast.Weather == new VillageClimate(1234).At(elapsed).Weather, "reload repeatability");
            variation |= forecast.Weather != new VillageClimate(456).At(elapsed).Weather;
            Require(climate.At(forecast.EndsAt).Period == i + 2, "six hour boundary");
            float duration = climate.TimeToGrow(elapsed, 180);
            Require(Math.Abs(climate.Growth(elapsed, duration) - 180) < .001f, "forecast across multiple periods");
            float split = climate.Growth(elapsed, 60) + climate.Growth(elapsed + 60, 120);
            Require(Math.Abs(split - climate.Growth(elapsed, 180)) < .001f, "frame independence");
        }
        Require(variation && seen.Count == 6, "seed variation and weather coverage");
        Require(climate.At(450).Weather == Weather.Heat && climate.At(1080).Weather == Weather.Snow,
            "summer noon and winter morning");
        CheckField();
        Debug.Log("CLIMATE_PASS four seasons, six weather types, tutorial protection, forecast and field growth");
    }

    private static void CheckField()
    {
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        var root = new GameObject("Climate validation");
        root.SetActive(false);
        try
        {
            var village = root.AddComponent<PrototypeBootstrap>();
            var ledger = root.AddComponent<ResourceLedger>();
            var development = root.AddComponent<VillageDevelopment>();
            var life = (VillageLife)Activator.CreateInstance(typeof(VillageLife), hidden, null, new object[] { village, 1234 }, null);
            typeof(PrototypeBootstrap).GetField("workers", hidden).SetValue(village, Array.Empty<WorkerController>());
            typeof(PrototypeBootstrap).GetField("ledger", hidden).SetValue(village, ledger);
            typeof(PrototypeBootstrap).GetProperty("Life").SetValue(village, life);
            typeof(PrototypeBootstrap).GetProperty("Development").SetValue(village, development);
            development.Initialize(village, null);
            var field = (FieldPlot)typeof(VillageDevelopment).GetMethod("CreateField", hidden)
                .Invoke(development, new object[] { "Campo", Vector2.zero, 3, 3 });
            field.Claim(1);
            field.Work(1, 8);
            field.Work(1, 4);
            var advance = typeof(VillageLife).GetMethod("Advance", hidden);
            void Step(float seconds) => advance.Invoke(life, new object[] { seconds });
            Step(30);
            Require(field.RemainingGrowth == 60, "unmodified opening crop");
            Step(0);
            Require(life.Elapsed == 30 && field.RemainingGrowth == 60, "pause");
            ledger.DepositFood(2, "agriculture");
            float eta = field.RemainingGrowth;
            Require(Math.Abs(eta - 60 / 1.1f) < .001f, "spring growth after delivery");
            Step(eta - .1f);
            Require(field.Stage == CropStage.Growing, "no early harvest");
            Step(.2f);
            Require(field.Stage == CropStage.Harvesting, "harvest on schedule");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
