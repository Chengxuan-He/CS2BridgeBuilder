using System;

namespace BridgeBuilder.Runtime;

/// <summary>One render-paced timeline per visit, including the wait for frame publication.</summary>
internal sealed class BridgePreviewAnimation
{
    private enum Phase { Idle, Dolly, Reset, View }
    private Phase _phase;
    internal const double Duration = 0.4;
    private double _started, _from, _target;
    internal double Strength { get; private set; }
    internal double Progress { get; private set; } = 1d;
    internal bool Locked => _phase != Phase.Idle;
    internal bool Resetting => _phase == Phase.Reset;
    internal bool Navigating => _phase == Phase.View;
    internal bool Moving => Locked && Progress < 1d;
    internal string State => _phase switch
    {
        Phase.View => _target == 1d ? "view-perspective" : "view-parallel",
        Phase.Reset => _target == 1d ? "reset-perspective" : "reset-parallel",
        Phase.Dolly => _target == 1d ? "dolly-perspective" : "dolly-parallel",
        _ => _target == 1d ? "perspective" : "parallel"
    };

    internal void Reset()
    {
        _phase = Phase.Idle;
        Progress = 1d;
        Strength = _from = _target = 0d;
    }

    internal void Published()
    {
        if (!Moving) _phase = Phase.Idle;
    }

    private void Start(Phase phase, double now)
    {
        _phase = phase;
        _started = now;
        Progress = 0d;
    }

    internal bool BeginReset(double now)
    {
        if (Locked) return false;
        Start(Phase.Reset, now);
        return true;
    }

    internal bool BeginView(double now)
    {
        if (Locked) return false;
        Start(Phase.View, now);
        return true;
    }

    internal static bool TryView(string command, float heading, out float yaw, out float pitch)
    {
        yaw = heading;
        pitch = 0f;
        if (command == null || command.Length != 8 || !command.StartsWith("view:", StringComparison.Ordinal))
            return false;
        int x = command[5] - '1', y = command[6] - '1', z = command[7] - '1';
        if (Math.Abs(x) > 1 || Math.Abs(y) > 1 || Math.Abs(z) > 1 || (x | y | z) == 0) return false;
        double horizontal = Math.Sqrt(x * x + z * z);
        if (horizontal > 0) yaw = (float)(Math.Atan2(-x, -z) * 180d / Math.PI);
        pitch = (float)(Math.Atan2(y, horizontal) * 180d / Math.PI);
        return true;
    }

    internal bool Switch(bool perspective, double now)
    {
        double target = perspective ? 1d : 0d;
        if (Navigating || Resetting || _target == target) return false;
        _from = Strength;
        _target = target;
        Start(Phase.Dolly, now);
        if (_from == _target) Progress = 1d;
        return true;
    }

    private static double Quintic(double x) => x * x * x * (10d + x * (6d * x - 15d));

    internal static double Ease(double u)
    {
        double tail = Quintic(Math.Min(u, 1d - u));
        return u <= 0.5d ? tail : 1d - tail;
    }

    internal double Sample(double now)
    {
        if (!Moving || now <= _started) return Strength;
        if (now >= _started + Duration)
        {
            Progress = 1d;
            return Strength = _target;
        }
        double u = (now - _started) / Duration;
        double tail = Quintic(Math.Min(u, 1d - u));
        Progress = u <= 0.5d ? tail : 1d - tail;
        if (_phase != Phase.Dolly) return Strength;
        return Strength = u <= 0.5d ? _from + (_target - _from) * tail
            : _target + (_from - _target) * tail;
    }

    internal float ResetZoom(float relativeZoom) =>
        (float)Math.Pow(relativeZoom, 1d - Progress);
}

// Lens edits share the render clock without changing the navigation action or lock.
internal sealed class BridgePreviewFov
{
    private double _start, _from, _value;
    private int _target;

    internal bool NeedsFrame(int target) => target != _target || _value != target;

    internal double Sample(int target, double strength, double now)
    {
        if (strength == 0 || _target == 0)
            return _value = _target = target;
        if (_target != target)
        {
            _from = _value;
            _target = target;
            _start = now;
        }
        if (_value == target || now >= _start + BridgePreviewAnimation.Duration)
            return _value = target;
        double u = (now - _start) / BridgePreviewAnimation.Duration;
        return _value = _from + (target - _from) * BridgePreviewAnimation.Ease(u);
    }
}

internal static class BridgePreviewProjection
{
    // A dolly changes physical distance without shrinking the visible road.
    // Use the native longest draw range for projectors throughout the visit.
    internal static int DistanceLod(bool decal, int authored) => decal ? 0 : authored;

    // Compute in double precision, especially the cancellation in W near perspective.
    internal static (double Height, double Distance, double K, float VerticalFov) Lens(
        double p, double radius, double depth, double zoom, double orthoDistance,
        double horizontalFov, double aspect, double reach)
    {
        double tanHalf = Math.Tan(horizontalFov * Math.PI / 360d) / aspect;
        float verticalFov = (float)(Math.Atan((p == 0d ? 1d : p) * tanHalf) * 360d / Math.PI);
        double home = Math.Max(0.01d, radius * 1.1d);
        double margin = Math.Max(0d, 1.01d * radius + depth * tanHalf - home);
        double height = zoom * (home + p * margin);
        double k = p * tanHalf / height;
        double end = zoom * (home + margin) / tanHalf;
        // HDRP shades perspective surfaces from the physical camera. Follow the
        // projected eye until its angular error at the finite limit is below 0.12 degrees.
        double distance = p == 0d ? orthoDistance : Math.Min(1d / k, Math.Max(512d * reach, end));
        return (height, distance, k, verticalFov);
    }

    internal static (double A, double B, double W) Depth(double k, double distance, double near, double far)
    {
        double w = Math.Max(0d, 1d - k * distance);
        double nearW = w + k * near;
        double a = (nearW + w + k * far) / (far - near);
        return (a, -nearW - a * near, w);
    }
}
