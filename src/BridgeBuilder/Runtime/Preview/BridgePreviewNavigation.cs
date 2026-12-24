using Game;
using Game.Input;
using HarmonyLib;
using Unity.Mathematics;
using UnityEngine;

namespace BridgeBuilder.Runtime;

internal static class BridgePreviewNavigation
{
    private const string Owner = "BridgeBuilder.PreviewCamera";
    private static bool _installed;
    private static string _visit = "";
    private static Vector2 _angles;
    private static readonly BridgePreviewAnimation Animation = new();
    private static readonly Vector2 HomeAngles = new(45f, Mathf.Atan(1f / Mathf.Sqrt(2f)) * Mathf.Rad2Deg);
    private static Vector2 _targetAngles;
    private static Quaternion _startYaw, _startPitch, _targetYaw, _targetPitch;
    private static Quaternion _submitted, _published;
    internal static Quaternion ViewRotation => BridgePreviewState.InDetail &&
        _visit == BridgePreviewState.DetailToken ? _published : BridgePreviewCamera.ViewRotation;
    private static string _hoverVisit = "";
    private static Vector3 _hover;
    internal static Vector3 Hover => _hoverVisit == BridgePreviewState.DetailToken && !CameraLocked
        ? _hover : Vector3.zero;

    internal static void HoverPatch(string visit, string command)
    {
        if (!BridgePreviewState.InDetail || visit != BridgePreviewState.DetailToken) return;
        _hoverVisit = visit;
        _hover = !CameraLocked && BridgePreviewAnimation.TryView(command, 0, out _, out _)
            ? new Vector3(command[5]-'1', command[6]-'1', command[7]-'1') : Vector3.zero;
    }

    internal static string CameraState => BridgePreviewState.InDetail &&
        _visit == BridgePreviewState.DetailToken ? Animation.State : "parallel";
    internal static bool CameraLocked => BridgePreviewState.InDetail &&
        _visit == BridgePreviewState.DetailToken && Animation.Locked;

    internal static void Published(string visit, int revision)
    {
        if (visit != _visit || visit != BridgePreviewState.DetailToken) return;
        _published = _submitted;
        if (revision == Revision) Animation.Published();
    }

    private static Vector3 _pan;
    private static float _zoom;
    private const float HomeZoom = 100f;
    private const float ArrowPanMultiplier = 4f;
    internal static int Revision { get; private set; }

    private static void Home()
    {
        _angles = HomeAngles;
        _pan = Vector3.zero;
        _zoom = HomeZoom;
    }

    private static void BeginVisit()
    {
        if (_visit == BridgePreviewState.DetailToken) return;
        _visit = BridgePreviewState.DetailToken;
        Animation.Reset();
        _published = _submitted = BridgePreviewCamera.ViewRotation;
        Home();
    }

    private static void StartRotation(Vector2 target)
    {
        _targetAngles = target;
        _startYaw = Quaternion.AngleAxis(_angles.x, Vector3.up);
        _startPitch = Quaternion.AngleAxis(_angles.y, Vector3.right);
        _targetYaw = Quaternion.AngleAxis(target.x, Vector3.up);
        _targetPitch = Quaternion.AngleAxis(target.y, Vector3.right);
    }

    internal static void Control(string visit, string command)
    {
        if (!BridgePreviewState.InDetail || visit != BridgePreviewState.DetailToken) return;
        BeginVisit();
        switch (command)
        {
            case "parallel":
            case "perspective":
                if (!Animation.Switch(command == "perspective", Time.realtimeSinceStartupAsDouble)) return;
                break;
            case "reset":
                if (_pan == Vector3.zero && _zoom == HomeZoom &&
                    _angles.y == HomeAngles.y && Mathf.DeltaAngle(_angles.x, HomeAngles.x) == 0f) return;
                if (!Animation.BeginReset(Time.realtimeSinceStartupAsDouble)) return;
                StartRotation(HomeAngles);
                break;
            default:
                if (!BridgePreviewAnimation.TryView(command, _angles.x, out float yaw, out float pitch)) return;
                if (_angles.y == pitch && Mathf.DeltaAngle(_angles.x, yaw) == 0f) return;
                if (!Animation.BeginView(Time.realtimeSinceStartupAsDouble)) return;
                StartRotation(new Vector2(yaw, pitch));
                break;
        }
        Revision++;
    }

    internal static void Install()
    {
        if (_installed) return;
        var harmony = new Harmony(Owner);
        try
        {
            harmony.Patch(AccessTools.Method(typeof(CameraController), nameof(CameraController.UpdateCamera)),
                prefix: new HarmonyMethod(typeof(BridgePreviewNavigation), nameof(RouteInput)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(Game.Rendering.CameraUpdateSystem), "RefreshInput"),
                prefix: new HarmonyMethod(typeof(BridgePreviewNavigation), nameof(RefreshPreviewInput)));
            _installed = true;
        }
        catch
        {
            harmony.UnpatchAll(Owner);
            throw;
        }
    }

    internal static void Stop()
    {
        BridgePreviewState.Exit(BridgePreviewState.DetailToken);
        if (_installed) new Harmony(Owner).UnpatchAll(Owner);
        _installed = false;
    }

    // RefreshInput normally blocks mouse actions whenever the pointer is over UI.
    // The preview viewport is UI too. Leave other input owners and tool barriers alone.
    private static bool RefreshPreviewInput(Game.Rendering.CameraUpdateSystem __instance,
        InputActivator[] ___m_CameraActionActivators, InputBarrier[] ___m_CameraActionBarriers)
    {
        if (!BridgePreviewState.HasCameraInput || __instance.activeCameraController is not CameraController) return true;
        foreach (var activator in ___m_CameraActionActivators) activator.enabled = true;
        foreach (var barrier in ___m_CameraActionBarriers) barrier.blocked = false;
        return false;
    }

    // Consume the native actions before the city controller can move its pivot.
    private static bool RouteInput(CameraController __instance, ProxyActionMap ___m_CameraMap,
        ProxyAction ___m_MoveAction, ProxyAction ___m_MoveFastAction, ProxyAction ___m_RotateAction,
        ProxyAction ___m_ZoomAction, CameraSettingsGameplay ___m_CameraSettings, float2 ___m_TiltRange)
    {
        if (!BridgePreviewState.HasCameraInput) return true;
        if (CameraLocked || !___m_CameraMap.enabled) return false;
        BeginVisit();
        Vector2 move = Colossal.Mathematics.MathUtils.MaxAbs(___m_MoveAction.ReadValue<Vector2>(),
            ___m_MoveFastAction.ReadValue<Vector2>());
        var input = InputManager.instance;
        // Scale only native pan axes driven by arrow keys. Add edge scroll afterwards.
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (input.activeControlScheme == InputManager.ControlScheme.KeyboardAndMouse && keyboard != null)
        {
            if (keyboard.leftArrowKey.isPressed || keyboard.rightArrowKey.isPressed) move.x *= ArrowPanMultiplier;
            if (keyboard.upArrowKey.isPressed || keyboard.downArrowKey.isPressed) move.y *= ArrowPanMultiplier;
        }
        if (__instance.edgeScrolling && input.activeControlScheme == InputManager.ControlScheme.KeyboardAndMouse &&
            input.mouseOnScreen)
        {
            float2 point = ((float3)input.mousePosition).xy * 2f / new float2(Screen.width, Screen.height) - 1f;
            float2 margin = new float2((float)Screen.height / Screen.width, 1f) * 0.02f;
            float amount = math.saturate(math.cmax((math.abs(point) - (1f - margin)) / margin));
            move += (Vector2)(math.normalizesafe(point) * (amount * __instance.edgeScrollingSensitivity * Time.deltaTime));
        }
        var rotate = ___m_RotateAction.ReadValue<Vector2>();
        float zoom = ___m_ZoomAction.ReadValue<float>();
        if (move.sqrMagnitude <= 1e-7f && rotate.sqrMagnitude <= 1e-7f && Mathf.Abs(zoom) <= 1e-7f) return false;
        var range = __instance.zoomRange;
        float next = Mathf.Clamp(Mathf.Pow(_zoom, 1f + zoom), range.min, range.max);
        bool legacy = __instance.useLegacyCamera;
        float min = legacy ? ___m_TiltRange.x : ___m_CameraSettings.MinTiltZoomCurve.Evaluate(next);
        float max = legacy ? ___m_TiltRange.y : ___m_CameraSettings.TiltRange.y;
        // A snapped view can lie outside the city tilt range. Allow movement back
        // toward that range without changing pitch on the first pan or zoom.
        var angle = new Vector2(_angles.x + rotate.x, Mathf.Clamp(_angles.y - rotate.y,
            Mathf.Min(min, _angles.y), Mathf.Max(max, _angles.y)));
        var pan = _pan + Quaternion.Euler(0, angle.x, 0) * new Vector3(move.x, 0, move.y) * (next / HomeZoom);
        if (angle != _angles || pan != _pan || next != _zoom)
        {
            _zoom = next;
            _angles = angle;
            _pan = pan;
            Revision++;
        }
        return false;
    }

    internal static void Apply(BridgePreviewCamera camera, Bounds bounds, Vector3 origin)
    {
        BeginVisit();
        double strength = Animation.Sample(Time.realtimeSinceStartupAsDouble);
        bool rotating = Animation.Resetting || Animation.Navigating;
        if (rotating && !Animation.Moving)
        {
            if (Animation.Resetting) Home();
            else _angles = _targetAngles;
        }
        float s = (float)Animation.Progress;
        _submitted = rotating && Animation.Moving
            ? Quaternion.Slerp(_startYaw, _targetYaw, s) * Quaternion.Slerp(_startPitch, _targetPitch, s)
            : Quaternion.Euler(_angles.y, _angles.x, 0);
        var pan = Animation.Resetting ? _pan * (1f - s) : _pan;
        float zoom = Animation.Resetting ? Animation.ResetZoom(_zoom / HomeZoom) : _zoom / HomeZoom;
        camera.FrameDetail(bounds, origin, _submitted, pan, zoom, strength);
    }
}
