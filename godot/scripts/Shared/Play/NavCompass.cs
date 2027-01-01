using System.Numerics;

namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// The navigation compass's ball: where a direction of the world stands on it for a view, and the own velocity it shows. The ball's middle is
/// where the view looks, so what lies ahead is in the middle, what lies beside is at the rim, and what lies behind is on the far side. The view
/// may lie at any angle, as a ship's does. Directions are (east, north, up).
/// </summary>
public sealed class NavCompass
{
    /// <summary>The ball's side, the speed's line with it, on a 1080-line screen at 100 per cent.</summary>
    public const float BaseSide = 230f;

    /// <summary>Metres a second under which the body counts as still: no marks.</summary>
    public const float StillBelow = 0.15f;

    // How much the flight goes ahead for it to be on course (within 6 degrees of the look, and 9 while it is; against it, the same) and not to be
    // backwards yet (11 degrees behind the side, and 6 to be no longer): the two bounds keep the marks from flickering, and who flies straight sideways
    // or up does not fly backwards.
    private const float ComesOnCourse = 0.9945f, StaysOnCourse = 0.9877f, TurnsBackwards = -0.2f, StaysBackwards = -0.1f;

    private const float SettleSeconds = 0.15f, LongestStep = 0.1f, FastestTilesPerSecond = 60f, LongestRise = 1f;

    /// <summary>A direction on the ball: right and up from its middle (1: the rim) and how much it faces the viewer (negative: the far side).</summary>
    public readonly record struct Spot(float Right, float Up, float Ahead);

    /// <summary>A view: what is right, up and ahead in it, each a direction of length 1 (X east, Y north, Z up).</summary>
    public readonly record struct View(Vector3 Right, Vector3 Up, Vector3 Ahead)
    {
        /// <summary>The view of one who stands upright, turned by <paramref name="yaw"/> (Godot's: 0 north, counterclockwise) and raised by <paramref name="pitch"/>.</summary>
        public static View Of(float yaw, float pitch)
        {
            (float sinH, float cosH) = MathF.SinCos(-yaw);
            (float sinP, float cosP) = MathF.SinCos(pitch);
            return new View(new(cosH, -sinH, 0f), new(-sinH * sinP, -cosH * sinP, cosP), new(sinH * cosP, cosH * cosP, sinP));
        }
    }

    /// <summary>Where a direction (of length 1) stands for a view.</summary>
    public static Spot Project(float east, float north, float up, in View view)
    {
        var way = new Vector3(east, north, up);
        return new Spot(Vector3.Dot(way, view.Right), Vector3.Dot(way, view.Up), Vector3.Dot(way, view.Ahead));
    }

    /// <summary>Where a direction (of length 1) stands for an upright view (<see cref="View.Of"/>).</summary>
    public static Spot Project(float east, float north, float up, float yaw, float pitch) => Project(east, north, up, View.Of(yaw, pitch));

    /// <summary>
    /// The place at the rim that is nearest to a spot on the far side, which is the way to turn to see it, and how plain that way is: 1 beside the
    /// viewer, 0 straight behind, where every way is as short.
    /// </summary>
    public static (float Right, float Up, float Plain) Edge(Spot at)
    {
        float off = MathF.Sqrt(at.Right * at.Right + at.Up * at.Up);
        return off < 0.01f ? (0f, 0f, 0f) : (at.Right / off, at.Up / off, Math.Clamp((off - 0.1f) / 0.25f, 0f, 1f));
    }

    /// <summary>The own velocity in metres a second (east, north, up), smoothed.</summary>
    public (float East, float North, float Up) Velocity { get; private set; }

    public float Speed => MathF.Sqrt(Velocity.East * Velocity.East + Velocity.North * Velocity.North + Velocity.Up * Velocity.Up);

    private (long Body, float X, float Y, float Height)? _last;

    /// <summary>Where the way of the flight stands on the ball (<see cref="Look"/>); none while the body is still.</summary>
    public Spot? Flight { get; private set; }

    /// <summary>Whether one looks where one flies (<see cref="Look"/>).</summary>
    public bool OnCourse { get; private set; }

    /// <summary>Whether one looks where one comes from, straight against the flight (<see cref="Look"/>).</summary>
    public bool AgainstCourse { get; private set; }

    /// <summary>Whether one flies away from where one looks (<see cref="Look"/>).</summary>
    public bool Backwards { get; private set; }

    /// <summary>One frame of the view, after the velocity of that frame.</summary>
    public void Look(in View view)
    {
        float speed = Speed;
        Flight = speed < StillBelow ? null : Project(Velocity.East / speed, Velocity.North / speed, Velocity.Up / speed, view);
        float ahead = Flight?.Ahead ?? 0f;
        OnCourse = ahead >= (OnCourse ? StaysOnCourse : ComesOnCourse);
        AgainstCourse = -ahead >= (AgainstCourse ? StaysOnCourse : ComesOnCourse);
        Backwards = ahead < (Backwards ? StaysBackwards : TurnsBackwards);
    }

    /// <summary>One frame of somebody whose velocity is known: who steers a ship goes as fast as it does.</summary>
    public void Take(float east, float north, float up) => (_last, Velocity) = (null, (east, north, up));

    /// <summary>One frame: the body drawn at (<paramref name="x"/>, <paramref name="y"/>) tiles, its feet <paramref name="height"/> metres up (<see cref="TileSpace.WorldY"/>). A jump (a teleport, a ladder) is no motion.</summary>
    public void Observe(long body, float x, float y, float height, float seconds)
    {
        if (seconds <= 0f)
            return;
        if (_last is { } last && last.Body == body && Math.Abs(height - last.Height) < LongestRise && seconds <= LongestStep)
        {
            float east = (x - last.X) / seconds, north = (y - last.Y) / seconds;
            if (east * east + north * north <= FastestTilesPerSecond * FastestTilesPerSecond)
            {
                float k = 1f - MathF.Exp(-seconds / SettleSeconds);
                Velocity = (Velocity.East + (east * TileSpace.TileSize - Velocity.East) * k, Velocity.North + (north * TileSpace.TileSize - Velocity.North) * k,
                    Velocity.Up + ((height - last.Height) / seconds - Velocity.Up) * k);
            }
        }
        else if (_last?.Body != body)
            Velocity = default;
        _last = (body, x, y, height);
    }
}
