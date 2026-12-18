namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// DEVIATION(DV1443): a ladder's climb is drawn as rung-by-rung effort: the climber's picture rocks side to side and the own eye bobs and sways
/// a little with each rung, scaled by how far the body is drawn on the ladder (<see cref="LadderPull.Share"/>, carried as
/// <see cref="RenderPose.Climb"/>), so both fade in and out with the climb. tg's climb is a still sprite on a timer.
/// </summary>
public static class ClimbShake
{
    /// <summary>Rungs a second: one hand over the other, five rungs over a stepladder's two-second climb.</summary>
    public const double RungsPerSecond = 2.5;

    /// <summary>The picture's tilt to each side at full climb, radians (3 degrees).</summary>
    public const double SwayRadians = 0.052;

    /// <summary>The eye's lift at each rung (metres) and its sideways sway (metres).</summary>
    public const double EyeBobMetres = 0.045, EyeSwayMetres = 0.03;

    /// <summary>The picture's roll at <paramref name="clock"/> seconds for a body <paramref name="climb"/> of the way onto the ladder.</summary>
    public static float Sway(double clock, float climb)
        => climb <= 0f ? 0f : (float)(climb * SwayRadians * Math.Sin(clock * Math.PI * RungsPerSecond));

    /// <summary>The own eye's offset: up (metres, a lift at each rung) and to its right (metres, a sway with each pull).</summary>
    public static (float Up, float Right) Eye(double clock, float climb)
    {
        if (climb <= 0f)
            return (0f, 0f);
        double phase = clock * Math.PI * RungsPerSecond;
        return ((float)(climb * EyeBobMetres * Math.Abs(Math.Sin(2 * phase))), (float)(climb * EyeSwayMetres * Math.Sin(phase)));
    }
}
