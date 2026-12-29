namespace Anomaly.Core.Motion;

// DEVIATION(DV416): a movable's free motion as the server announces it (protocol version 81): a thrown thing's ballistic arc, a thing
// falling or sliding after it, a thing the wind or a gravity pull carries, and the point it came to rest at. The server moves the thing
// along the same closed form, so every client draws exactly the server's path from one segment until the next one replaces it.
// Shared by the server (FlightSeam), the wire and the client.

/// <summary>
/// DV416: one segment of a movable's free motion. From <see cref="StartTick"/> (server ticks with a fraction) the point is
/// (<see cref="X0"/>, <see cref="Y0"/>) tiles (BYOND coordinates: a tile's centre is a whole number) plus the velocity times the time,
/// on level <see cref="Z"/>, <see cref="Lift0"/> tile pixels above that level's floor (32 to a level) plus <see cref="VLift"/> times the
/// time, less half <see cref="Gravity"/> times its square. With <see cref="RampTicks"/> it slides: its velocity over the ground changes
/// evenly to (<see cref="ToX"/>, <see cref="ToY"/>) in that time and stays so (friction: to none). A segment with no speed and no gravity
/// is a rest point: the thing lies there (it is drawn there until it is moved). <see cref="None"/> (level 0) for none: the thing is drawn
/// on its tile as before.
/// </summary>
public readonly record struct FlightArc(double StartTick, float X0, float Y0, int Z, float Lift0, float VX, float VY, float VLift, float Gravity,
    float ToX = 0f, float ToY = 0f, float RampTicks = 0f)
{
    /// <summary>Tile pixels to a tile, and from a level's floor to its ceiling.</summary>
    public const float PixelsPerTile = 32f;

    public static readonly FlightArc None = default;

    public bool IsNone => Z == 0;

    /// <summary>Whether the segment moves (it has a speed, takes one on, or falls); false for a rest point and for none.</summary>
    public bool IsMoving => !IsNone && (VX != 0f || VY != 0f || VLift != 0f || Gravity != 0f || RampTicks > 0f);

    /// <summary>A rest point at (<paramref name="x"/>, <paramref name="y"/>) tiles, <paramref name="lift"/> pixels up, from <paramref name="tick"/>.</summary>
    public static FlightArc Rest(double tick, float x, float y, int z, float lift) => new(tick, x, y, z, lift, 0f, 0f, 0f, 0f);

    /// <summary>The ticks after the start at which it stops over the ground (infinity: it goes on).</summary>
    public double StopTicks => RampTicks > 0f && ToX == 0f && ToY == 0f ? RampTicks : double.PositiveInfinity;

    /// <summary>The point at <paramref name="tick"/> (never before the start): tiles, tiles, tile pixels above <see cref="Z"/>'s floor.</summary>
    public (double X, double Y, double Lift) At(double tick)
    {
        double dt = Math.Max(0, tick - StartTick);
        return (X0 + Way(VX, ToX, dt), Y0 + Way(VY, ToY, dt), Lift0 + VLift * dt - 0.5 * Gravity * dt * dt);
    }

    /// <summary>The velocity at <paramref name="tick"/>: tiles a tick, tiles a tick, tile pixels a tick.</summary>
    public (double VX, double VY, double VLift) VelocityAt(double tick)
    {
        double dt = Math.Max(0, tick - StartTick), share = RampTicks > 0f ? Math.Min(1, dt / RampTicks) : 0;
        return (VX + (ToX - VX) * share, VY + (ToY - VY) * share, VLift - Gravity * dt);
    }

    /// <summary>The flow that takes a loose thing on along this slide from the end of tick <paramref name="tick"/>.</summary>
    public Flow FlowAt(long tick)
    {
        const double tile = MotionMath.SubunitsPerTile;
        (double x, double y, _) = VelocityAt(tick);
        (x, y) = (x * tile, y * tile);
        (double goalX, double goalY) = (ToX * tile, ToY * tile);
        double left = RampTicks > 0f ? StartTick + RampTicks - tick : 0;
        if (left < 0.5)
            return Flow.Turn((x, y, 0), RampTicks > 0f ? (goalX, goalY, 0) : (x, y, 0));
        // it comes to the speed at the next knot in the same number of ticks; a longer ramp gets as far as it does within a period
        (double toX, double toY) = After(Flow.Period);
        int ticks = (int)Math.Round(Math.Min(left, Flow.Period));
        double back = Flow.Period / (double)ticks;
        Flow flow = Flow.Turn((toX - (toX - x) * back, toY - (toY - y) * back, 0), (toX, toY, 0));
        if (!flow.Active)
            return flow;
        (toX, toY) = After(2 * Flow.Period);
        return left > Flow.Period ? flow.Toward(toX, toY) : flow with { Tick = (byte)(Flow.Period - ticks) };

        (double X, double Y) After(int ticks)
        {
            double share = Math.Min(1, ticks / left);
            return (x + (goalX - x) * share, y + (goalY - y) * share);
        }
    }

    // The way along one axis after dt ticks.
    private double Way(double v, double to, double dt)
    {
        if (RampTicks <= 0f)
            return v * dt;
        double ramp = Math.Min(dt, RampTicks);
        return v * ramp + (to - v) * ramp * ramp / (2 * RampTicks) + to * (dt - ramp);
    }
}
