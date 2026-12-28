using Anomaly.Core.Motion;

namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// DEVIATION(DV67): what tg moves tile by tile (a thing on a conveyor, one that somebody drags near the singularity, a ghost) was drawn by
/// BYOND's glide: each step at its glide size, then still until the next, so it hopped. It is drawn by the own body's glide too: along the tiles at an
/// even speed, the pace its steps come at once three are known (its glide size before), a share of a step behind the server. What flies or slides on the
/// server (a throw, a fall, the wind, a gravity pull, the singularity itself) is drawn along the server's own path instead (<see cref="PoseSource"/>, DV416).
/// </summary>
public static class TileDrift
{
    /// <summary>How far behind the server's steps it aims, as a share of a step's time.</summary>
    public const double MarginShare = 0.35;

    /// <summary>How fast it may speed up (tiles a second, a second): a thing an explosion throws is at its 40 tiles a second within a tenth of one.</summary>
    public const double Acceleration = 400;

    /// <summary>A pause after which a step starts a new flight (seconds): longer than between the slowest pull's steps.</summary>
    public const double RestSeconds = 2.0;

    /// <summary>A new glide for one thing.</summary>
    public static OwnGlide NewGlide() => new(RestSeconds) { MeasuredFirst = true, MarginShare = MarginShare, Acceleration = Acceleration };

    /// <summary>
    /// Feeds <paramref name="glide"/> the server's tile and lets <paramref name="seconds"/> pass, <paramref name="glideSize"/> tg's glide size of the thing
    /// (0: unknown); returns where it is drawn. The first call starts it on that tile.
    /// </summary>
    public static (float X, float Y, int Z) Step(OwnGlide glide, double x, double y, int z, double seconds, float glideSize)
    {
        if (!glide.Active)
            glide.Start((float)x, (float)y, z);
        glide.FollowTile(x, y, z);
        glide.Advance(seconds, glideSize);
        return (glide.X, glide.Y, glide.Z);
    }
}
