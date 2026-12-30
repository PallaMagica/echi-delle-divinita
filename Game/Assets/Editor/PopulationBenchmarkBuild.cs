using UnityEditor;
using UnityEditor.Build.Reporting;

public static class PopulationBenchmarkBuild
{
    public static void Build()
    {
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Playtest/Era3_Inverno.unity" },
            target = BuildTarget.StandaloneOSX,
            locationPathName = "TempBench/Population.app",
            extraScriptingDefines = new[] { "ECHI_BENCHMARK" }
        });
        if (result.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Population benchmark build failed");
    }
}
