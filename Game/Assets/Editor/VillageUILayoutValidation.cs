using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Echi.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Visual regression fixture. Run on a validation copy, never on a player's save.</summary>
public static class VillageUILayoutValidation
{
    private static double started;
    private static bool configured;
    private static int candidate;
    private static string output;
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    public static void RunCapture()
    {
        var args = Environment.GetCommandLineArgs();
        var enabled = Array.IndexOf(args, "-uiValidationCopy");
        if (enabled < 0) throw new InvalidOperationException("Use -uiValidationCopy on an isolated validation project.");
        output = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "UICaptures");
        Directory.CreateDirectory(output);
        File.Delete(Path.Combine(output, "errors.txt"));
        File.Delete(Path.Combine(output, "result.txt"));
        TutorialValidation.Check();
        VillageMessengerValidation.Check();
        DevelopmentRulesValidation.Check();
        EditorSceneManager.OpenScene("Assets/Scenes/IslandBiomeDemo.unity");
        var world = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>();
        typeof(InfiniteBiomeWorld).GetField("seed", Private).SetValue(world, 1234);
        typeof(InfiniteBiomeWorld).GetField("randomizeSeedOnPlay", Private).SetValue(world, false);
        EditorApplication.playModeStateChanged += StateChanged;
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    private static void ResumeAfterReload()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-uiValidationCopy") < 0) return;
        EditorApplication.playModeStateChanged -= StateChanged;
        EditorApplication.playModeStateChanged += StateChanged;
    }

    private static void StateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        output = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "UICaptures");
        started = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        Application.logMessageReceived += OnLog;
        var gameViewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        var view = EditorWindow.GetWindow(gameViewType);
        view.position = new Rect(40, 40, 1672, 941);
        SetResolution(1672, 900);
        view.Focus();
    }

    public static void SetResolution(int width, int height)
    {
        var editor = typeof(Editor).Assembly;
        var sizesType = editor.GetType("UnityEditor.GameViewSizes");
        var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var sizes = singleton.GetProperty("instance").GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new object[] { 0 });
        var sizeType = editor.GetType("UnityEditor.GameViewSize");
        var type = editor.GetType("UnityEditor.GameViewSizeType");
        var size = Activator.CreateInstance(sizeType, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
            null, new object[] { Enum.ToObject(type, 1), width, height, "UI validation " + width }, null);
        group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
        var count = (int)group.GetType().GetMethod("GetBuiltinCount").Invoke(group, null) +
            (int)group.GetType().GetMethod("GetCustomCount").Invoke(group, null);
        var view = EditorWindow.GetWindow(editor.GetType("UnityEditor.GameView"));
        view.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(view, count - 1);
        view.Repaint();
    }

    private static void OnLog(string message, string trace, LogType type)
    {
        if (type != LogType.Exception && type != LogType.Error) return;
        // A copied Search cache can fail indexation during isolated editor startup.
        if (trace.Contains("UnityEditor.Search.SearchDatabase"))
        {
            File.AppendAllText(Path.Combine(output, "editor-search.txt"), message + "\n" + trace + "\n");
            return;
        }
        File.AppendAllText(Path.Combine(output, "errors.txt"), message + "\n" + trace + "\n");
    }

    private static void Tick()
    {
        try
        {
            if (!Application.isPlaying) return;
            EditorApplication.isPaused = false;
            Application.runInBackground = true;
            EditorApplication.QueuePlayerLoopUpdate();
            if (EditorApplication.timeSinceStartup - started > 120) throw new Exception("UI capture timed out");
            var village = UnityEngine.Object.FindFirstObjectByType<PrototypeBootstrap>();
            var world = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>();
            if (village == null || world == null || configured) return;
            Time.timeScale = 0;
            if (!village.VillageStarted)
            {
                DevelopmentPlayValidation.TryLanding(village, Camera.main.transform.position, ref candidate);
                return;
            }
            configured = true;
            var camera = Camera.main.GetComponent<WorldCameraController>();
            typeof(WorldCameraController).GetMethod("FocusVillage", Private).Invoke(camera, new object[] { village.VillageCenter });
            Camera.main.orthographicSize = 12;
            typeof(ResourceLedger).GetMethod("AddWoodCapacity", Private).Invoke(village.Resources, new object[] { 32 });
            village.Resources.TryDeposit(24);
            village.Resources.DepositStone(12);
            village.Resources.DepositFood(17);
            village.Jobs.TrySetAssignments(1, 0, 1, 0, 0, 0);
            var dev = village.Development;
            SetAuto(dev, "Era", 2);
            var create = typeof(VillageDevelopment).GetMethod("CreateField", Private);
            var field = (FieldPlot)create.Invoke(dev, new object[] { "Campo di grano 1", village.VillageCenter + new Vector2(5, 0), 3, 3 });
            SetAuto(field, "Stage", CropStage.Growing);
            typeof(FieldPlot).GetField("progress", Private).SetValue(field, 45f);
            SetAuto(village.GetComponent<VillageTutorial>(), "Stage", TutorialStage.Harvest);
            dev.Inspect(field);
            var ui = village.GetComponent<PrototypeUI>();
            typeof(PrototypeUI).GetField("operationOpen", Private).SetValue(ui, true);
            var petitions = village.GetComponent<VillagePetitions>();
            var open = typeof(VillagePetitions).GetMethod("Open", Private);
            open.Invoke(petitions, new object[] { Petition.Families });
            open.Invoke(petitions, new object[] { Petition.Woodcutters });
            var messenger = village.GetComponent<VillageMessenger>();
            messenger.MarkAllRead();
            messenger.Report("Il villaggio cresce", "Controlla la cronaca del villaggio.", village.VillageCenter, false);
            village.gameObject.AddComponent<VillageUICaptureRunner>().Begin(output);
        }
        catch (Exception error)
        {
            File.AppendAllText(Path.Combine(output, "errors.txt"), error + "\n");
            EditorApplication.Exit(1);
        }
    }

    private static void SetAuto(object target, string property, object value) =>
        target.GetType().GetField("<" + property + ">k__BackingField", Private).SetValue(target, value);
}

public sealed class VillageUICaptureRunner : MonoBehaviour
{
    private string output;
    public void Begin(string directory) { output = directory; StartCoroutine(Capture()); }
    private IEnumerator Capture()
    {
        // Let the landing clouds open before freezing the weather samples.
        Time.timeScale = 1;
        yield return new WaitForSeconds(1);
        Time.timeScale = 0;
        yield return new WaitForSecondsRealtime(1);
        yield return new WaitForEndOfFrame();
        Save("desktop");
        var ui = GetComponent<PrototypeUI>();
        Require(ui.BlocksWorldInput(VillageUILayout.Header.center), "header intercepts clicks");
        Require(ui.BlocksWorldInput(VillageUILayout.Navigation.center), "navigation intercepts clicks");
        Require(ui.BlocksWorldInput(VillageUILayout.Operation(true).center), "work panel intercepts clicks");
        Require(ui.BlocksWorldInput(new Vector2(Screen.width * .55f, Screen.height * .5f)), "gallery intercepts map clicks");
        foreach (var section in new[] { "Forecast", "Supplies", "Construction", "Residents", "Government", "Audiences", "Chronicle", "Menu" })
        {
            Open(ui, section);
            yield return new WaitForEndOfFrame();
            Save(section.ToLowerInvariant());
        }
        Open(ui, "Residents");
        SelectCategory(ui, "residentPage", 3);
        yield return new WaitForEndOfFrame();
        Save("community");
        var life = GetComponent<PrototypeBootstrap>().Life;
        var elapsed = typeof(VillageLife).GetProperty("Elapsed");
        var savedTime = life.Elapsed;
        Open(ui, "Forecast");
        foreach (var weather in new[] { Weather.Heat, Weather.Rain, Weather.Storm, Weather.Snow })
        {
            int period = 0;
            while (period < 160 && life.Climate.At(period * VillageClimate.PeriodSeconds + 10).Weather != weather) period++;
            Require(period < 160, "weather sample " + weather);
            elapsed.SetValue(life, (double)(period * VillageClimate.PeriodSeconds + 10));
            yield return null;
            yield return new WaitForEndOfFrame();
            Save("forecast-" + weather);
        }
        elapsed.SetValue(life, savedTime);
        Open(ui, "Knowledge");
        Require(ui.IsResearchOpen && !ui.ShowInspector && !ui.ShowTutorialPanel, "knowledge gallery");
        yield return new WaitForEndOfFrame();
        Save("sapere");
        SelectCategory(ui, "knowledgePage", 1);
        yield return new WaitForEndOfFrame();
        Save("ricercatori");
        SelectCategory(ui, "knowledgePage", 2);
        yield return new WaitForEndOfFrame();
        Save("ere");
        Open(ui, "Work");
        VillageUILayoutValidation.SetResolution(1280, 720);
        yield return new WaitForSecondsRealtime(.5f);
        yield return new WaitForEndOfFrame();
        Save("desktop-1280");
        VillageUILayoutValidation.SetResolution(800, 600);
        yield return new WaitForSecondsRealtime(.5f);
        yield return new WaitForEndOfFrame();
        Require(!ui.ShowInspector, "compact work view hides inspector");
        Save("compact-work");
        var escape = typeof(PrototypeUI).GetMethod("HandleEscape", BindingFlags.NonPublic | BindingFlags.Instance);
        escape.Invoke(ui, null);
        Require(!ui.IsOperationOpen && GetComponent<VillageDevelopment>().HasSelection, "escape closes visible operation and retains hidden selection");
        var tutorial = GetComponent<VillageTutorial>();
        typeof(VillageTutorial).GetField("expanded", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(tutorial, true);
        Require(!ui.ShowInspector, "expanded compact tutorial hides selection");
        yield return new WaitForEndOfFrame();
        Save("compact-tutorial");
        escape.Invoke(ui, null);
        Require(!tutorial.IsExpanded && ui.ShowInspector, "escape collapses tutorial and reveals selection");
        ui.InspectSelection();
        yield return new WaitForEndOfFrame();
        Require(ui.ShowInspector && !ui.IsOperationOpen, "compact selection replaces operation");
        Save("compact-inspector");
        var dev = GetComponent<VillageDevelopment>();
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(VillageDevelopment).GetField("<AgricultureUnlocked>k__BackingField", flags).SetValue(dev, true);
        dev.BeginFieldPlacement();
        yield return null;
        var panel = (Rect)typeof(VillageDevelopment).GetProperty("FieldPanel", flags).GetValue(dev);
        Require(dev.PlacingField && ui.BlocksWorldInput(panel.center), "field panel intercepts clicks");
        Require(panel.yMin >= VillageUILayout.Header.yMax && panel.yMax < VillageUILayout.Navigation.yMin,
            "field panel fits between header and navigation");
        // Set the drag after Update so the fixture is independent of the desktop pointer.
        var map = UnityEngine.Object.FindFirstObjectByType<InfiniteBiomeWorld>().GroundTilemap;
        var origin = map.WorldToCell(GetComponent<PrototypeBootstrap>().VillageCenter) + new Vector3Int(-7, -3, 0);
        typeof(VillageDevelopment).GetField("showFieldPreview", flags).SetValue(dev, true);
        typeof(VillageDevelopment).GetField("draggingField", flags).SetValue(dev, true);
        var preview = typeof(VillageDevelopment).GetMethod("UpdateFieldPreview", flags);
        var wood = GetComponent<PrototypeBootstrap>().Resources.StoredWood;
        var count = dev.Fields.Count;
        preview.Invoke(dev, new object[] { origin + new Vector3Int(4, 2, 0), origin });
        Require(dev.FieldWidth == 5 && dev.FieldHeight == 3 && dev.Fields.Count == count &&
            GetComponent<PrototypeBootstrap>().Resources.StoredWood == wood, "reverse drag previews without committing");
        yield return new WaitForEndOfFrame();
        Save("compact-field-placement");
        escape.Invoke(ui, null);
        Require(!dev.PlacingField && !ui.BlocksWorldInput(panel.center), "escape releases field panel input");
        File.WriteAllText(Path.Combine(output, "result.txt"), "UI_CAPTURE_PASS: desktop, 1280x720, 800x600, all management views and input regions");
        EditorApplication.Exit(File.Exists(Path.Combine(output, "errors.txt")) ? 1 : 0);
    }

    private void Save(string name)
    {
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(output, name + ".png"), image.EncodeToPNG());
        Destroy(image);
    }
    private static void SelectCategory(PrototypeUI ui, string field, int index)
    {
        var selection = typeof(PrototypeUI).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
        selection.GetType().GetField("category").SetValue(selection, index);
    }

    private static void Open(PrototypeUI ui, string name)
    {
        var type = typeof(PrototypeUI).GetNestedType("VillageSection", BindingFlags.NonPublic);
        typeof(PrototypeUI).GetMethod("OpenSection", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(ui, new[] { Enum.Parse(type, name) });
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception("UI validation: " + message);
    }
}
