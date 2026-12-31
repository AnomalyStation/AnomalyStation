namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// The navigation compass's ball: where a direction of the world stands on it for a view, and the own velocity it shows. The ball's middle is
/// where the view looks. Directions are (east, north, up).
/// </summary>
public sealed class NavCompass
{
    /// <summary>The ball's side, the speed's line with it, on a 1080-line screen at 100 per cent.</summary>
    public const float BaseSide = 220f;

    /// <summary>Metres a second under which the body counts as still: no marks.</summary>
    public const float StillBelow = 0.15f;

    private const float SettleSeconds = 0.15f, LongestStep = 0.1f, FastestTilesPerSecond = 60f;

    /// <summary>A direction on the ball: right and up from its middle (1: the rim) and how much it faces the viewer (negative: the far side).</summary>
    public readonly record struct Spot(float Right, float Up, float Ahead);

    /// <summary>Where a direction (of length 1) stands for a view turned by <paramref name="yaw"/> (Godot's: 0 north, counterclockwise) and raised by <paramref name="pitch"/>.</summary>
    public static Spot Project(float east, float north, float up, float yaw, float pitch)
    {
        (float sinH, float cosH) = MathF.SinCos(-yaw);
        (float sinP, float cosP) = MathF.SinCos(pitch);
        float level = east * sinH + north * cosH; // along the heading, on the horizon
        return new Spot(east * cosH - north * sinH, up * cosP - level * sinP, level * cosP + up * sinP);
    }

    /// <summary>The own velocity in metres a second (east, north, up), smoothed.</summary>
    public (float East, float North, float Up) Velocity { get; private set; }

    public float Speed => MathF.Sqrt(Velocity.East * Velocity.East + Velocity.North * Velocity.North + Velocity.Up * Velocity.Up);

    private (long Body, float X, float Y, int Z)? _last;

    /// <summary>One frame: the body drawn at (<paramref name="x"/>, <paramref name="y"/>) tiles of level <paramref name="z"/>. A jump (a teleport, another level) is no motion.</summary>
    public void Observe(long body, float x, float y, int z, float seconds)
    {
        if (seconds <= 0f)
            return;
        if (_last is { } last && last.Body == body && last.Z == z && seconds <= LongestStep)
        {
            float east = (x - last.X) / seconds, north = (y - last.Y) / seconds;
            if (east * east + north * north <= FastestTilesPerSecond * FastestTilesPerSecond)
            {
                float k = 1f - MathF.Exp(-seconds / SettleSeconds);
                Velocity = (Velocity.East + (east * TileSpace.TileSize - Velocity.East) * k, Velocity.North + (north * TileSpace.TileSize - Velocity.North) * k, 0f);
            }
        }
        else if (_last?.Body != body)
            Velocity = default;
        _last = (body, x, y, z);
    }
}
