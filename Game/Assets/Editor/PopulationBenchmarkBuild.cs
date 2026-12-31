using UnityEditor;
using UnityEditor.Build.Reporting;

public static class PopulationBenchmarkBuild
{
    public static void Build() => BuildScene("Era3_Inverno");
    public static void BuildMilitary() => BuildScene("Era3_Mercato");

    private static void BuildScene(string scene)
    {
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { $"Assets/Scenes/Playtest/{scene}.unity" },
            target = BuildTarget.StandaloneOSX,
            locationPathName = "TempBench/Population.app",
            extraScriptingDefines = new[] { "ECHI_BENCHMARK" }
        });
        if (result.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Population benchmark build failed");
    }
}
