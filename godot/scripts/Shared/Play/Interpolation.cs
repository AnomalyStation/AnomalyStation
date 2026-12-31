namespace Anomaly.Client.Shared;

// Owner: M2 P8 (client play). Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).
//
// How other entities are drawn (scope 2d, 1.6; replaces M1's tile glide, which is what produced the peak_speed hitch): a
// capsule mob sends its continuous position in every tick it moves, so the client draws it from those samples at the render
// time. A sample (T, p) says "after tick T the entity is at p"; the move of tick T happened during (T - 1, T]. So between two
// samples at most StrideTicks apart the entity goes in a straight line (a far creature's position comes every other tick, and a
// Motion can be lost), and between two samples that are further apart it stands still until the last tick before the later one
// (it stopped, then started again), then moves.

/// <summary>One state of a capsule mob at a server tick: continuous position in 1/256 tile, level, yaw (256 per turn), posture and the height of its feet over the level's floor (1/256 tile).</summary>
public readonly record struct PoseSample(long Tick, int PosX, int PosY, int Z, byte Yaw, byte Posture, int Height = 0);

/// <summary>What the interpolation yields for one entity at one render time.</summary>
/// <param name="X">BYOND x with a fraction (a tile centre is a whole number).</param>
/// <param name="Y">BYOND y with a fraction.</param>
/// <param name="Z">The level.</param>
/// <param name="Yaw">256 per turn, compass, with a fraction (the caller rounds).</param>
/// <param name="Posture">tg's posture byte of the newest sample at or before the render time.</param>
/// <param name="Moving">The entity is on its way between two samples (it is moving now).</param>
/// <param name="Height">How high its feet are over the floor of <paramref name="Z"/>, tiles.</param>
public readonly record struct SampledPose(float X, float Y, int Z, float Yaw, byte Posture, bool Moving, float Height = 0f);

/// <summary>Settings of the interpolation.</summary>
public sealed class InterpolationOptions
{
    /// <summary>The most an entity is extrapolated past the latest data the client has (ticks): a late Delta is bridged, a long stall holds.</summary>
    public double MaxExtrapolationTicks { get; init; } = 1.0;

    /// <summary>A move of more than this many tiles between two samples is a teleport: no motion is drawn between them.</summary>
    public float TeleportTiles { get; init; } = 2.5f;
}

/// <summary>The sample interpolation of other capsule mobs (a pure function of the samples and the render time).</summary>
public static class SampleInterpolator
{
    public const float SubunitsPerTile = 256f;

    /// <summary>Two samples up to this many ticks apart belong to one move.</summary>
    public const int StrideTicks = 2;

    /// <summary>
    /// The entity at <paramref name="renderTick"/>. <paramref name="newestFirst"/> are its kept samples, the newest first (at
    /// least one). <paramref name="latestTick"/> is the newest tick the client has heard of at all (the replica's tick): an
    /// entity whose newest sample is older than that has been standing still since, and one whose newest sample is that tick
    /// may have moved on in a Delta that is still on its way, so only then it is extrapolated, by at most
    /// <see cref="InterpolationOptions.MaxExtrapolationTicks"/>. <paramref name="level"/> is the height of a level (1/256 tile): a body that comes
    /// to another one about as high in the world as it was (over the top of the stairs, through a hole) goes on as within a level.
    /// </summary>
    public static bool TryEvaluate(ReadOnlySpan<PoseSample> newestFirst, double renderTick, long latestTick, InterpolationOptions options, out SampledPose pose, int level = (int)SubunitsPerTile)
    {
        int count = newestFirst.Length;
        if (count == 0)
        {
            pose = default;
            return false;
        }
        options ??= Default;
        PoseSample newest = newestFirst[0];
        if (renderTick >= newest.Tick)
        {
            float x = newest.PosX / SubunitsPerTile, y = newest.PosY / SubunitsPerTile, height = newest.Height / SubunitsPerTile;
            bool extrapolated = false;
            if (count >= 2 && newest.Tick == latestTick && renderTick > latestTick)
            {
                PoseSample before = newestFirst[1];
                if (newest.Tick - before.Tick <= StrideTicks && before.Z == newest.Z && !IsTeleport(before, newest, options))
                {
                    double extra = Math.Min(renderTick - latestTick, options.MaxExtrapolationTicks) / (newest.Tick - before.Tick);
                    x += (float)((newest.PosX - before.PosX) * extra / SubunitsPerTile);
                    y += (float)((newest.PosY - before.PosY) * extra / SubunitsPerTile);
                    height = Math.Max(0f, height + (float)((newest.Height - before.Height) * extra / SubunitsPerTile));
                    extrapolated = true;
                }
            }
            pose = new SampledPose(x, y, newest.Z, newest.Yaw, newest.Posture, extrapolated, height);
            return true;
        }

        // The pair of samples around the render time.
        for (int i = 0; i < count - 1; i++)
        {
            PoseSample later = newestFirst[i];
            PoseSample earlier = newestFirst[i + 1];
            if (earlier.Tick > renderTick)
                continue;
            // The move of `later` happens during the last tick before it, or since the sample just before it.
            double moveStart = later.Tick - earlier.Tick <= StrideTicks ? earlier.Tick : later.Tick - 1;
            double u = renderTick <= moveStart ? 0.0 : (renderTick - moveStart) / (later.Tick - moveStart);
            if (u > 1.0)
                u = 1.0;
            float yaw = LerpYaw(earlier.Yaw, later.Yaw, (float)u);
            int climbed = Climb(earlier, later, level);
            bool put = later.Z != earlier.Z && Math.Abs(climbed) > level * 3 / 4 && !(i + 2 < count && FliesOn(newestFirst[i + 2], earlier, later, level));
            if (put || IsTeleport(earlier, later, options))
            {
                // No motion between the two: the entity is where it was until the later sample's tick.
                pose = new SampledPose(earlier.PosX / SubunitsPerTile, earlier.PosY / SubunitsPerTile, earlier.Z, yaw, earlier.Posture, false, earlier.Height / SubunitsPerTile);
                return true;
            }
            float px = (float)(earlier.PosX + (later.PosX - earlier.PosX) * u) / SubunitsPerTile;
            float py = (float)(earlier.PosY + (later.PosY - earlier.PosY) * u) / SubunitsPerTile;
            bool moving = u > 0.0 && (later.PosX != earlier.PosX || later.PosY != earlier.PosY || climbed != 0);
            pose = new SampledPose(px, py, earlier.Z, yaw, earlier.Posture, moving, (float)(earlier.Height + climbed * u) / SubunitsPerTile);
            return true;
        }

        // Before the oldest sample: the entity has just appeared.
        PoseSample oldest = newestFirst[count - 1];
        pose = new SampledPose(oldest.PosX / SubunitsPerTile, oldest.PosY / SubunitsPerTile, oldest.Z, oldest.Yaw, oldest.Posture, false, oldest.Height / SubunitsPerTile);
        return true;
    }

    private static readonly InterpolationOptions Default = new();

    // How far up an entity went between two samples, over the levels' floors (1/256 tile).
    private static int Climb(in PoseSample earlier, in PoseSample later, int level) => later.Height - earlier.Height + (later.Z - earlier.Z) * level;

    // Whether a climb goes on from the one before it, about as fast: a body in flight, not one that was put on another level.
    private static bool FliesOn(in PoseSample before, in PoseSample earlier, in PoseSample later, int level)
        => Math.Abs(Climb(earlier, later, level) / (double)(later.Tick - earlier.Tick) - Climb(before, earlier, level) / (double)(earlier.Tick - before.Tick)) <= level / 2.0;

    private static bool IsTeleport(in PoseSample a, in PoseSample b, InterpolationOptions options)
    {
        float dx = Math.Abs(b.PosX - a.PosX) / SubunitsPerTile, dy = Math.Abs(b.PosY - a.PosY) / SubunitsPerTile;
        return Math.Max(dx, dy) > options.TeleportTiles;
    }

    /// <summary>The yaw (256 per turn) from <paramref name="a"/> to <paramref name="b"/> by the short way.</summary>
    public static float LerpYaw(byte a, byte b, float t)
    {
        int delta = ((b - a + 384) & 255) - 128; // -128 to 127
        float yaw = a + delta * t;
        if (yaw < 0f)
            yaw += 256f;
        else if (yaw >= 256f)
            yaw -= 256f;
        return yaw;
    }
}

/// <summary>
/// The visible-error limit of one drawn entity: the drawn position follows the target, and a jump of the target (a Delta
/// that was late, then caught up; a correction) is caught up at a bounded speed instead of in one frame, so no frame shows
/// a speed far above the entity's own. A small distance is closed at once; more than a teleport is a snap.
/// </summary>
public sealed class PoseSmoother
{
    private float _x, _y;
    private int _z;
    private float _lastTargetX, _lastTargetY;
    private bool _started;
    private float _targetSpeed;

    /// <summary>
    /// The slowest catch-up speed in tiles per second: above the fastest an entity runs (6.67 tiles per second at tg's run
    /// delay, 7.3 with the render clock 10 % fast), so that the limit never holds back a plain steady run, and low enough that
    /// a pop of the target is spread over a few frames.
    /// </summary>
    public float MinCatchUpTilesPerSecond { get; init; } = 9.0f;

    /// <summary>The catch-up speed relative to the target's own speed.</summary>
    public float CatchUpFactor { get; init; } = 1.4f;

    /// <summary>A gap above this many tiles snaps.</summary>
    public float SnapTiles { get; init; } = 2.5f;

    /// <summary>A gap below this many tiles is closed at once (0.1 of a pixel of a 2 m tile at 1080p is far smaller).</summary>
    public float CloseTiles { get; init; } = 0.004f;

    public float X => _x;

    public float Y => _y;

    /// <summary>Moves the drawn position toward the target over <paramref name="dtSeconds"/> and returns it.</summary>
    public (float X, float Y) Follow(float targetX, float targetY, int z, double dtSeconds)
    {
        if (!_started || z != _z || dtSeconds <= 0)
        {
            if (!_started || z != _z)
            {
                _x = targetX;
                _y = targetY;
                _z = z;
                _started = true;
                _lastTargetX = targetX;
                _lastTargetY = targetY;
                _targetSpeed = 0f;
            }
            return (_x, _y);
        }
        float tdx = targetX - _lastTargetX, tdy = targetY - _lastTargetY;
        float instant = MathF.Sqrt(tdx * tdx + tdy * tdy) / (float)dtSeconds;
        // The target's speed, smoothed: a one-frame spike of the target must not raise the limit it is meant to bound.
        _targetSpeed += (Math.Min(instant, 40f) - _targetSpeed) * (float)Math.Min(1.0, dtSeconds / 0.1);
        _lastTargetX = targetX;
        _lastTargetY = targetY;

        float dx = targetX - _x, dy = targetY - _y;
        float distance = MathF.Sqrt(dx * dx + dy * dy);
        if (distance > SnapTiles || distance <= CloseTiles)
        {
            _x = targetX;
            _y = targetY;
            return (_x, _y);
        }
        float limit = MathF.Max(MinCatchUpTilesPerSecond, CatchUpFactor * _targetSpeed) * (float)dtSeconds;
        if (distance <= limit)
        {
            _x = targetX;
            _y = targetY;
        }
        else
        {
            _x += dx / distance * limit;
            _y += dy / distance * limit;
        }
        return (_x, _y);
    }

    /// <summary>Starts over at a position.</summary>
    public void Snap(float x, float y, int z)
    {
        _x = x;
        _y = y;
        _z = z;
        _started = true;
        _lastTargetX = x;
        _lastTargetY = y;
        _targetSpeed = 0f;
    }
}

/// <summary>
/// How far beside its place a thing is drawn (tiles; height in metres). What puts that place elsewhere at once, a correction or another source of it, is taken on from where the thing was
/// drawn and as fast as it went, and closes like a spring that is damped just enough not to swing.
/// </summary>
public struct SpringOffset
{
    /// <summary>How fast it closes (1/s): 95 % of it within 0.8 s.</summary>
    public const double Stiffness = 6;

    private (double X, double Y, double Up) _off, _speed;

    public readonly (float X, float Y, float Up) Value => ((float)_off.X, (float)_off.Y, (float)_off.Up);

    /// <summary>The place moved by the opposite of this at once, and its speed (a second) changed by the opposite of the other: what is drawn goes on as it did.</summary>
    public void Add((double X, double Y, double Up) off, (double X, double Y) speed)
    {
        _off = (_off.X + off.X, _off.Y + off.Y, _off.Up + off.Up);
        _speed = (_speed.X + speed.X, _speed.Y + speed.Y, _speed.Up);
    }

    /// <summary>Closes it for the time of a frame.</summary>
    public void Close(double seconds)
    {
        if (this is { _off: (0, 0, 0), _speed: (0, 0, 0) })
            return;
        double left = Math.Exp(-Stiffness * seconds);
        (_off.X, _speed.X) = Closed(_off.X, _speed.X);
        (_off.Y, _speed.Y) = Closed(_off.Y, _speed.Y);
        (_off.Up, _speed.Up) = Closed(_off.Up, _speed.Up);
        if (Math.Abs(_off.X) + Math.Abs(_off.Y) + Math.Abs(_off.Up) < 1e-4 && Math.Abs(_speed.X) + Math.Abs(_speed.Y) + Math.Abs(_speed.Up) < 1e-3)
            this = default;

        (double, double) Closed(double off, double speed)
        {
            double pull = speed + Stiffness * off;
            return ((off + pull * seconds) * left, (speed - Stiffness * pull * seconds) * left);
        }
    }
}

/// <summary>
/// The per-frame speed of the entities that are drawn (the run summary's <c>p99_speed</c> and <c>peak_speed</c>, scope 1.6:
/// "report the p99 per-frame speed instead of the maximum"): for every entity and every frame, the distance it was drawn
/// to move divided by the frame's real time, in metres per second, teleports left out. One bad frame in 200,000 moves the
/// maximum and not the 99th percentile; a habit moves both.
/// </summary>
public sealed class FrameSpeedStats
{
    private const double BinWidth = 0.25;
    private const int Bins = 600; // up to 150 m/s; the rest goes into the last bin
    private readonly long[] _histogram = new long[Bins + 1];
    private readonly Dictionary<long, (float X, float Y, int Z, double At)> _last = new();
    private long _count;

    /// <summary>A jump of more than this many tiles in one frame is a teleport and no speed.</summary>
    public float TeleportTiles { get; init; } = 2.5f;

    /// <summary>Samples taken.</summary>
    public long Count => _count;

    /// <summary>The largest speed, m/s.</summary>
    public double Max { get; private set; }

    /// <summary>Records where an entity is drawn at local time <paramref name="nowSeconds"/> (call once per entity per frame).</summary>
    public void Observe(long id, float x, float y, int z, double nowSeconds)
    {
        if (_last.TryGetValue(id, out var last) && last.Z == z && nowSeconds - last.At > 0.0005)
        {
            double dtiles = Math.Sqrt((x - last.X) * (double)(x - last.X) + (y - last.Y) * (double)(y - last.Y));
            if (dtiles <= TeleportTiles)
            {
                double speed = dtiles * TileSpace.TileSize / (nowSeconds - last.At);
                int bin = (int)Math.Min(Bins, speed / BinWidth);
                _histogram[bin]++;
                _count++;
                if (speed > Max)
                    Max = speed;
            }
        }
        _last[id] = (x, y, z, nowSeconds);
    }

    /// <summary>Forgets an entity (it despawned).</summary>
    public void Forget(long id) => _last.Remove(id);

    /// <summary>The speed below which <paramref name="fraction"/> of the samples fall (the upper edge of its bin), m/s; 0 with no samples.</summary>
    public double Percentile(double fraction)
    {
        if (_count == 0)
            return 0;
        long target = (long)Math.Ceiling(fraction * _count);
        long seen = 0;
        for (int i = 0; i <= Bins; i++)
        {
            seen += _histogram[i];
            if (seen >= target)
                return (i + 1) * BinWidth;
        }
        return Max;
    }

    /// <summary>The 99th percentile, m/s.</summary>
    public double P99 => Percentile(0.99);
}
