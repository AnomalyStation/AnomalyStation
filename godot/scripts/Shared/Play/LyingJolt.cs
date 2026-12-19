using System;
using Anomaly.Core.Motion;

namespace Anomaly.Client.Shared.Play;

/// <summary>
/// DEVIATION(DV1721): a lying body's jolt: a hit or being carried off lifts the side it came from (east, north: the way to that side), rising
/// fast and settling over <see cref="LyingTuning.JoltSeconds"/>. Engine-free.
/// </summary>
public sealed class LyingJolt
{
    private double _east, _north, _strength, _start = double.NegativeInfinity;

    /// <summary>Lifts the side toward (<paramref name="east"/>, <paramref name="north"/>) from <paramref name="now"/> (seconds), by <paramref name="strength"/> (0 to 1).</summary>
    public void Kick(double east, double north, double now, double strength = 1)
    {
        double length = Math.Sqrt(east * east + north * north);
        if (length < 1e-6)
            return;
        (_east, _north, _strength, _start) = (east / length, north / length, Math.Clamp(strength, 0, 1), now);
    }

    /// <summary>The side lifted at <paramref name="now"/> and how much (0 when settled).</summary>
    public (double East, double North, double Amount) At(double now)
    {
        double t = (now - _start) / Math.Max(LyingTuning.JoltSeconds, 0.05);
        if (t <= 0 || t >= 1)
            return (_east, _north, 0);
        return (_east, _north, _strength * Math.Sin(Math.PI * Math.Sqrt(t))); // up in the first quarter, down over the rest
    }
}
