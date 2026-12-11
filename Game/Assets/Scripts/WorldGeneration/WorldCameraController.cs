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
    [SerializeField, Min(0.1f)] private float zoomSpeed = 16f;
    [SerializeField, Min(0.1f)] private float minimumOrthographicSize = 4f;
    [SerializeField, Min(0.1f)] private float maximumOrthographicSize = 20f;

    private Camera controlledCamera;
    private Echi.Gameplay.PrototypeUI gameplayUi;
    private Echi.Gameplay.VillageTutorial tutorial;
    private Echi.Gameplay.DebugToolsUI debugUi;
    private Vector2 panVelocity;
    private Vector2 panAcceleration;

    private void Awake()
    {
        controlledCamera = GetComponent<Camera>();
        controlledCamera.orthographicSize = Mathf.Clamp(
            controlledCamera.orthographicSize,
            minimumOrthographicSize,
            maximumOrthographicSize);
    }

    private void Update()
    {
        if (gameplayUi == null) gameplayUi = FindFirstObjectByType<Echi.Gameplay.PrototypeUI>();
        if (gameplayUi != null && gameplayUi.IsResearchOpen)
        {
            ResetPan();
            return;
        }
        var direction = ReadMovement();
        if (direction.sqrMagnitude > 1f)
            direction.Normalize();

        AdvancePan(direction, Time.unscaledDeltaTime);

        var scroll = Mouse.current == null ? 0f : Mouse.current.scroll.ReadValue().y / 120f;
        if (!Mathf.Approximately(scroll, 0f))
        {
            if (tutorial == null) tutorial = FindFirstObjectByType<Echi.Gameplay.VillageTutorial>();
            var pointer = Mouse.current.position.ReadValue();
            var guiPoint = new Vector2(pointer.x, Screen.height - pointer.y);
            if (debugUi == null) debugUi = FindFirstObjectByType<Echi.Gameplay.DebugToolsUI>();
            if ((debugUi != null && debugUi.BlocksWorldInput(guiPoint)) ||
                (gameplayUi != null && gameplayUi.BlocksWorldInput(guiPoint)) ||
                (tutorial != null && tutorial.BlocksWorldInput(guiPoint))) return;
            controlledCamera.orthographicSize = Mathf.Clamp(
                controlledCamera.orthographicSize - scroll * zoomSpeed,
                minimumOrthographicSize,
                maximumOrthographicSize);
        }
    }

    private void AdvancePan(Vector2 direction, float realDeltaTime)
    {
        if (realDeltaTime <= 0f) return;
        var targetVelocity = direction * movementSpeed;
        var smoothTime = direction.sqrMagnitude > 0f ? accelerationTime : decelerationTime;
        panVelocity = Vector2.SmoothDamp(panVelocity, targetVelocity, ref panAcceleration,
            smoothTime, Mathf.Infinity, realDeltaTime);
        if (direction == Vector2.zero && panVelocity.sqrMagnitude < .0001f &&
            panAcceleration.sqrMagnitude < .0001f) ResetPan();
        transform.position += new Vector3(panVelocity.x, panVelocity.y, 0f) * realDeltaTime;
    }

    private void ResetPan() { panVelocity = Vector2.zero; panAcceleration = Vector2.zero; }
    private void OnDisable() { ResetPan(); }
    private void OnApplicationFocus(bool hasFocus) { if (!hasFocus) ResetPan(); }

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
