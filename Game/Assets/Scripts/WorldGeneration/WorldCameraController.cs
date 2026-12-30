using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Moves an orthographic world camera with WASD/arrow keys and zooms with the mouse wheel.
/// The default maximum zoom remains safely inside InfiniteBiomeWorld's default streamed area.
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class WorldCameraController : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float movementSpeed = 18f;
    [SerializeField, Min(0.01f)] private float accelerationTime = .12f;
    [SerializeField, Min(0.01f)] private float decelerationTime = .10f;
    [SerializeField, Min(0.1f)] private float tileZoomStep = 2f;
    [SerializeField, Min(0.1f)] private float mapZoomStep = 40f;
    [SerializeField, Min(0.01f)] private float zoomSmoothTime = .08f;
    [SerializeField, Min(0.1f)] private float minimumOrthographicSize = 4f;
    [SerializeField, Min(0.1f)] private float maximumOrthographicSize = 20f;

    [SerializeField, Min(40f)] private float maximumMapSize = 256f;
    private InfiniteBiomeWorld biomeWorld;
    private Echi.Gameplay.PrototypeBootstrap village;
    private BiomeMapView mapView;
    private Vector2 mapCenter;
    public bool IsMapView { get; private set; }
    public Vector2 MapCenter => mapCenter;
    public float MapSize => Mathf.Max(maximumOrthographicSize, targetZoom);

    public void CenterMapOn(Vector2 position) { mapCenter = position; }

    private Camera controlledCamera;
    private Echi.Gameplay.PrototypeUI gameplayUi;
    private Echi.Gameplay.VillageTutorial tutorial;
    private Echi.Gameplay.DebugToolsUI debugUi;
    private Vector2 panVelocity;
    private Vector2 panAcceleration;
    private float targetZoom;
    private float zoomVelocity;

    private void Awake()
    {
        controlledCamera = GetComponent<Camera>();
        controlledCamera.orthographicSize = Mathf.Clamp(
            controlledCamera.orthographicSize,
            minimumOrthographicSize,
            maximumOrthographicSize);
        ResetZoom();
    }

    internal void FocusVillage(Vector2 center)
    {
        ResetPan();
        transform.position = new Vector3(center.x, center.y, transform.position.z);
        IsMapView = false;
        controlledCamera.orthographicSize = Mathf.Clamp(9f, minimumOrthographicSize, maximumOrthographicSize);
        ResetZoom();
    }

    private void Start()
    {
        // Bootstrap positions the camera in Awake. Begin with a regional overview
        // only when the biome village is still waiting for its founding location.
        biomeWorld = FindFirstObjectByType<InfiniteBiomeWorld>();
        village = FindFirstObjectByType<Echi.Gameplay.PrototypeBootstrap>();
        if (biomeWorld == null || village == null || village.VillageStarted) return;
        mapCenter = transform.position;
        targetZoom = Mathf.Max(maximumOrthographicSize + 1f, maximumMapSize);
        IsMapView = true;
        EnsureMap();
    }

    private void EnsureMap()
    {
        if (biomeWorld == null || mapView != null) return;
        mapView = gameObject.GetComponent<BiomeMapView>();
        if (mapView == null) mapView = gameObject.AddComponent<BiomeMapView>();
        mapView.Initialize(this, biomeWorld);
    }

    public Vector2 MapPosition(Vector2 guiPoint) => mapCenter +
        new Vector2(guiPoint.x - Screen.width * .5f, Screen.height * .5f - guiPoint.y) * (2f * MapSize / Screen.height);

    private void Update()
    {
        if (gameplayUi == null) gameplayUi = FindFirstObjectByType<Echi.Gameplay.PrototypeUI>();
        if (gameplayUi != null && gameplayUi.IsResearchOpen)
        {
            ResetPan();
            ResetZoom();
            return;
        }
        if (biomeWorld == null) biomeWorld = FindFirstObjectByType<InfiniteBiomeWorld>();
        EnsureMap();
        bool founding = village != null && !village.VillageStarted;
        if (village != null && village.Commerce?.Visiting >= 0) { ResetPan(); return; }
        if (founding && village.Exploration != null && village.Exploration.Checking) { ResetPan(); return; }
        if (!IsMapView && village != null && village.VillageStarted && Keyboard.current?.hKey.wasPressedThisFrame == true)
        {
            FocusVillage(village.VillageCenter);
            return;
        }
        var direction = ReadMovement();
        if (direction.sqrMagnitude > 1f)
            direction.Normalize();

        AdvancePan(direction, Time.unscaledDeltaTime);
        if (founding && !IsMapView && village.Exploration != null)
        {
            var origin = village.Exploration.Arrival;
            Vector2 point = origin + Vector2.ClampMagnitude((Vector2)transform.position - origin, 8f);
            transform.position = new Vector3(point.x, point.y, transform.position.z);
        }

        // Input System scroll units vary by device and platform (often 1 or 120).
        // Treat each reported scroll event as a step so a wheel works at either scale.
        var rawScroll = Mouse.current == null ? 0f : Mouse.current.scroll.ReadValue().y;
        var scroll = Mathf.Approximately(rawScroll, 0f) ? 0f : Mathf.Sign(rawScroll);
        if (!Mathf.Approximately(scroll, 0f))
        {
            if (tutorial == null) tutorial = FindFirstObjectByType<Echi.Gameplay.VillageTutorial>();
            var pointer = Mouse.current.position.ReadValue();
            var guiPoint = new Vector2(pointer.x, Screen.height - pointer.y);
            if (debugUi == null) debugUi = FindFirstObjectByType<Echi.Gameplay.DebugToolsUI>();
            if ((debugUi != null && debugUi.BlocksWorldInput(guiPoint)) ||
                (gameplayUi != null && gameplayUi.BlocksWorldInput(guiPoint)) ||
                (tutorial != null && tutorial.BlocksWorldInput(guiPoint))) scroll = 0f;
            var previousMap = IsMapView;
            var zoomStep = previousMap ? mapZoomStep : tileZoomStep;
            var nextZoom = targetZoom - scroll * zoomStep;
            // Enter the detailed view at its widest zoom; don't let a large map
            // step skip straight to the closest view.
            if (previousMap && scroll > 0f && nextZoom <= maximumOrthographicSize)
                nextZoom = maximumOrthographicSize;
            float min = founding && previousMap ? Mathf.Min(64f, maximumMapSize) : minimumOrthographicSize;
            float max = biomeWorld == null || (founding && !previousMap) ? maximumOrthographicSize : maximumMapSize;
            targetZoom = Mathf.Clamp(nextZoom, min, max);
            IsMapView = targetZoom > maximumOrthographicSize;
            if (!previousMap && IsMapView)
            {
                mapCenter = transform.position;
                ResetPan();
            }
            else if (previousMap && !IsMapView)
            {
                transform.position = new Vector3(mapCenter.x, mapCenter.y, transform.position.z);
                ResetPan();
            }
        }
        AdvanceZoom(Time.unscaledDeltaTime);
    }

    private void AdvancePan(Vector2 direction, float realDeltaTime)
    {
        if (realDeltaTime <= 0f) return;
        var targetVelocity = direction * movementSpeed * (IsMapView ? Mathf.Max(1f, MapSize / 20f) : 1f);
        var smoothTime = direction.sqrMagnitude > 0f ? accelerationTime : decelerationTime;
        panVelocity = Vector2.SmoothDamp(panVelocity, targetVelocity, ref panAcceleration,
            smoothTime, Mathf.Infinity, realDeltaTime);
        if (direction == Vector2.zero && panVelocity.sqrMagnitude < .0001f &&
            panAcceleration.sqrMagnitude < .0001f) ResetPan();
        if (IsMapView) mapCenter += panVelocity * realDeltaTime;
        else transform.position += new Vector3(panVelocity.x, panVelocity.y, 0f) * realDeltaTime;
    }

    private void ResetPan() { panVelocity = Vector2.zero; panAcceleration = Vector2.zero; }
    private void AdvanceZoom(float realDeltaTime)
    {
        if (realDeltaTime <= 0f) return;
        controlledCamera.orthographicSize = Mathf.Clamp(Mathf.SmoothDamp(controlledCamera.orthographicSize,
            Mathf.Min(targetZoom, maximumOrthographicSize), ref zoomVelocity, zoomSmoothTime, Mathf.Infinity, realDeltaTime),
            minimumOrthographicSize, maximumOrthographicSize);
        if (Mathf.Abs(controlledCamera.orthographicSize - Mathf.Min(targetZoom, maximumOrthographicSize)) < .001f && Mathf.Abs(zoomVelocity) < .001f)
        {
            controlledCamera.orthographicSize = Mathf.Min(targetZoom, maximumOrthographicSize);
            zoomVelocity = 0f;
        }
    }

    private void ResetZoom()
    {
        if (controlledCamera != null && !IsMapView) targetZoom = controlledCamera.orthographicSize;
        zoomVelocity = 0f;
    }

    private void OnDisable() { ResetPan(); ResetZoom(); }
    private void OnApplicationFocus(bool hasFocus) { if (!hasFocus) { ResetPan(); ResetZoom(); } }

    private static Vector2 ReadMovement()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return Vector2.zero;

        var horizontal = 0f;
        var vertical = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontal -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) vertical -= 1f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) vertical += 1f;
        return new Vector2(horizontal, vertical);
    }
}

/// <summary>Coarse map tiles sampled independently from the streamed, detailed world.</summary>
public sealed class BiomeMapView : MonoBehaviour
{
    private const int TilePixels = 32;
    private const int TileWorldSize = 128;
    private const int SamplesPerFrame = 256;
    private const int CacheLimit = 128;
    private sealed class MapTile
    {
        public Texture2D texture;
        public Color32[] pixels = new Color32[TilePixels * TilePixels];
        public int completed;
        public int lastUsed;
    }

    private static readonly Color32[] Colors =
    {
        new Color32(38, 74, 105, 255), new Color32(69, 125, 150, 255),
        new Color32(211, 194, 139, 255), new Color32(80, 112, 93, 255),
        new Color32(194, 172, 103, 255), new Color32(139, 172, 94, 255),
        new Color32(62, 120, 71, 255), new Color32(139, 133, 111, 255),
        new Color32(229, 232, 224, 255), new Color32(111, 80, 72, 255)
    };
    private readonly System.Collections.Generic.Dictionary<Vector2Int, MapTile> tiles =
        new System.Collections.Generic.Dictionary<Vector2Int, MapTile>();
    private WorldCameraController controller;
    private InfiniteBiomeWorld world;
    private Echi.Gameplay.PrototypeBootstrap village;
    private Texture2D backdrop;

    public void Initialize(WorldCameraController cameraController, InfiniteBiomeWorld biomeWorld)
    {
        controller = cameraController;
        world = biomeWorld;
    }

    private void Update()
    {
        if (controller == null || world == null || !controller.IsMapView) return;
        if (village == null) village = FindFirstObjectByType<Echi.Gameplay.PrototypeBootstrap>();
        if (village != null && village.VillageStarted && Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
            controller.CenterMapOn(village.VillageCenter);
        var center = controller.MapCenter;
        var aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        var halfHeight = controller.MapSize;
        var minX = Mathf.FloorToInt((center.x - halfHeight * aspect) / TileWorldSize);
        var maxX = Mathf.FloorToInt((center.x + halfHeight * aspect) / TileWorldSize);
        var minY = Mathf.FloorToInt((center.y - halfHeight) / TileWorldSize);
        var maxY = Mathf.FloorToInt((center.y + halfHeight) / TileWorldSize);
        var remaining = SamplesPerFrame;
        for (var y = minY; y <= maxY; y++)
        for (var x = minX; x <= maxX; x++)
        {
            var key = new Vector2Int(x, y);
            if (!tiles.TryGetValue(key, out var tile))
            {
                tile = new MapTile();
                tiles.Add(key, tile);
            }
            tile.lastUsed = Time.frameCount;
            while (tile.texture == null && remaining > 0 && tile.completed < tile.pixels.Length)
            {
                var index = tile.completed++;
                var px = index % TilePixels;
                var py = index / TilePixels;
                var pos = new Vector2(x * TileWorldSize + (px + .5f) * TileWorldSize / TilePixels,
                    y * TileWorldSize + (py + .5f) * TileWorldSize / TilePixels);
                tile.pixels[index] = world.TrySampleMapBiome(pos, out var biome) && biome >= 0 && biome < Colors.Length
                    ? Colors[biome] : new Color32(28, 33, 38, 255);
                remaining--;
            }
            if (tile.texture == null && tile.completed == tile.pixels.Length)
            {
                tile.texture = new Texture2D(TilePixels, TilePixels, TextureFormat.RGBA32, false);
                tile.texture.filterMode = FilterMode.Point;
                tile.texture.wrapMode = TextureWrapMode.Clamp;
                tile.texture.SetPixels32(tile.pixels);
                tile.texture.Apply(false, true);
                tile.pixels = null;
            }
        }
        // Retain visible and recently visited tiles, but bound memory during long exploration.
        while (tiles.Count > CacheLimit)
        {
            var oldest = int.MaxValue;
            var victim = default(Vector2Int);
            var found = false;
            foreach (var item in tiles)
                if (item.Value.lastUsed < Time.frameCount && item.Value.lastUsed < oldest)
                { oldest = item.Value.lastUsed; victim = item.Key; found = true; }
            if (!found) break;
            if (tiles[victim].texture != null) Destroy(tiles[victim].texture);
            tiles.Remove(victim);
        }
    }

    private void OnGUI()
    {
        GUI.depth = 1000;
        if (village != null && village.Commerce?.Visiting >= 0) return;
        if (controller == null || !controller.IsMapView || Event.current.type != EventType.Repaint && Event.current.type != EventType.MouseDown && Event.current.type != EventType.MouseUp && Event.current.type != EventType.Layout) return;
        if (backdrop == null)
        {
            backdrop = new Texture2D(1, 1);
            backdrop.SetPixel(0, 0, new Color(.10f, .13f, .15f));
            backdrop.Apply();
        }
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), backdrop);
        var center = controller.MapCenter;
        var scale = Screen.height / (2f * controller.MapSize);
        foreach (var item in tiles)
        {
            if (item.Value.texture == null) continue;
            var left = Screen.width * .5f + (item.Key.x * TileWorldSize - center.x) * scale;
            var top = Screen.height * .5f - ((item.Key.y + 1) * TileWorldSize - center.y) * scale;
            var size = TileWorldSize * scale;
            if (left > Screen.width || top > Screen.height || left + size < 0 || top + size < 0) continue;
            GUI.DrawTexture(new Rect(left, top, size + .5f, size + .5f), item.Value.texture);
        }
        if (village == null) village = FindFirstObjectByType<Echi.Gameplay.PrototypeBootstrap>();
        if (village != null && village.VillageStarted)
        {
            village.Exploration?.Sites.DrawChart(center, scale);
            var pos = village.VillageCenter;
            var x = Screen.width * .5f + (pos.x - center.x) * scale;
            var y = Screen.height * .5f - (pos.y - center.y) * scale;
            if (x >= 0 && x < Screen.width && y >= 0 && y < Screen.height)
                GUI.Box(new Rect(x - 9, y - 9, 18, 18), "✦");
            if (GUI.Button(new Rect((Screen.width - 150) * .5f, Screen.height - 100, 150, 30), "H: centra villaggio"))
                controller.CenterMapOn(pos);
        }
        Echi.Gameplay.VillageUITheme.Ensure();
        float width = Mathf.Min(Screen.width - 24, 780 * Echi.Gameplay.VillageUILayout.Scale);
        var legend = new Rect((Screen.width - width) / 2, Screen.height - 68, width, 60);
        var style = new GUIStyle(Echi.Gameplay.VillageUITheme.ScreenQuietButton)
            { fontSize = Mathf.Clamp(Mathf.RoundToInt(width / 40), 11, 18) };
        GUI.Box(legend, "Carta dei biomi   ·   WASD per spostarti   ·   Rotellina per la scala\n" +
            "Blu  Acqua     Beige  Coste e terre aride     Verde  Pianure e foreste     Grigio  Montagne", style);
    }

    private void OnDestroy()
    {
        foreach (var tile in tiles.Values) if (tile.texture != null) Destroy(tile.texture);
        if (backdrop != null) Destroy(backdrop);
    }
}
