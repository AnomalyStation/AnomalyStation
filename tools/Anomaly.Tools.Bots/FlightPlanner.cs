using Anomaly.Core.Motion;

namespace Anomaly.Tools.Bots;

/// <summary>The box round everything that is built on the levels <paramref name="LowLevel"/> to <paramref name="HighLevel"/>, in tiles: what a flying bot flies round.</summary>
public readonly record struct BuiltBox(int MinX, int MinY, int MaxX, int MaxY, int LowLevel, int HighLevel)
{
    /// <summary>How many levels of open space a bot uses under and over these.</summary>
    public int Under { get; init; }

    public int Over { get; init; }

    /// <summary>
    /// The box of the levels that stand on each other round level <paramref name="z"/>: every tile there that is neither space nor open
    /// air counts as built. Null when nothing is.
    /// </summary>
    public static BuiltBox? Of(IRouteMap map, int z, Func<int, bool> linkedBelow)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(linkedBelow);
        int low = z, high = z;
        while (low > 1 && linkedBelow(low)) low--;
        while (high < map.Levels && linkedBelow(high + 1)) high++;
        return Of(map, low, high);
    }

    /// <summary>The box of the levels <paramref name="low"/> to <paramref name="high"/>; null when nothing is built there.</summary>
    public static BuiltBox? Of(IRouteMap map, int low, int high)
    {
        ArgumentNullException.ThrowIfNull(map);
        int minX = int.MaxValue, minY = int.MaxValue, maxX = 0, maxY = 0;
        for (int level = low; level <= high; level++)
        {
            for (int y = 1; y <= map.Height; y++)
            {
                for (int x = 1; x <= map.Width; x++)
                {
                    if (map.IsSpace(x, y, level) || map.IsOpenAir(x, y, level)) continue;
                    minX = Math.Min(minX, x);
                    maxX = Math.Max(maxX, x);
                    minY = Math.Min(minY, y);
                    maxY = Math.Max(maxY, y);
                }
            }
        }
        return maxX == 0 ? null : new BuiltBox(minX, minY, maxX, maxY, low, high);
    }
}

/// <summary>
/// The decisions of a flying bot: rounds of the box of what is built, in open space, at a distance of its own and in a direction of its
/// own, with a new height at every corner. A bot that something holds up moves outward for a while and takes a wider round.
/// </summary>
public sealed class FlightPlanner
{
    /// <summary>The nearest and the farthest round, in tiles from the box (the map's edge cuts a wide one short).</summary>
    public const int NearTiles = 3, FarTiles = 14;

    /// <summary>Updates without movement after which the bot takes a wider round, and how long it then moves outward.</summary>
    public const int BlockedUpdates = 20, OutwardUpdates = 40;

    private const int Tile = MotionMath.SubunitsPerTile;

    private readonly BotRandom _random;
    private readonly bool _clockwise;
    private int _distance;
    private int _corner = -1;
    private int _height;
    private int _still, _outward;
    private (int X, int Y, int Height) _last;

    public FlightPlanner(BotRandom random)
    {
        _random = random ?? throw new ArgumentNullException(nameof(random));
        _clockwise = random.Chance(0.5);
        _distance = random.Next(NearTiles, FarTiles + 1);
    }

    /// <summary>The corner the bot flies to now (0 to 3, from the south-west one clockwise), -1 before the first update.</summary>
    public int Corner => _corner;

    /// <summary>How often something held the bot up.</summary>
    public int Blocked { get; private set; }

    /// <summary>The place of corner <paramref name="corner"/> of the round <paramref name="distance"/> tiles from the box, in tiles, two tiles inside a map of the given size at the least.</summary>
    public static (int X, int Y) CornerAt(in BuiltBox box, int corner, int distance, int width, int height)
    {
        int west = Math.Max(3, box.MinX - distance), east = Math.Min(width - 2, box.MaxX + distance);
        int south = Math.Max(3, box.MinY - distance), north = Math.Min(height - 2, box.MaxY + distance);
        return (corner is 0 or 1 ? west : east, corner is 0 or 3 ? south : north);
    }

    /// <summary>Forgets the round (a new connection); the bot starts at the nearest corner.</summary>
    public void Reset()
    {
        _corner = -1;
        _still = _outward = 0;
    }

    /// <summary>
    /// The wish of one update of a bot at (<paramref name="x"/>, <paramref name="y"/>), <paramref name="height"/> above the floor of the
    /// box's lowest level (all in 1/256 tile).
    /// </summary>
    public BotWish Update(in BuiltBox box, int x, int y, int height, int width, int mapHeight, int levelHeight)
    {
        if (_corner < 0)
        {
            _corner = Nearest(box, x, y, width, mapHeight);
            _height = PickHeight(box, levelHeight);
        }
        if (_outward > 0) _outward--;
        else if (Math.Abs(x - _last.X) + Math.Abs(y - _last.Y) + Math.Abs(height - _last.Height) >= 4) _still = 0;
        else if (++_still >= BlockedUpdates)
        {
            Blocked++;
            _still = 0;
            _outward = OutwardUpdates;
            _distance = Math.Min(FarTiles, _distance + 2);
            _height = PickHeight(box, levelHeight);
        }
        _last = (x, y, height);

        (int cornerX, int cornerY) = CornerAt(box, _corner, _distance, width, mapHeight);
        double dx = cornerX * Tile - x, dy = cornerY * Tile - y;
        if (_outward > 0)
        {
            dx = x - (box.MinX + box.MaxX) * Tile / 2.0;
            dy = y - (box.MinY + box.MaxY) * Tile / 2.0;
        }
        else if (dx * dx + dy * dy < 1.5 * Tile * (1.5 * Tile))
        {
            _corner = (_corner + (_clockwise ? 1 : 3)) % 4;
            _height = PickHeight(box, levelHeight);
        }

        // up to a third of the speed goes into the height until it is reached
        double up = Math.Clamp((_height - height) / (double)Tile, -1, 1) / 3;
        double flat = Math.Sqrt(Math.Max(0, 1 - up * up)) * 126;
        double bearing = BotWish.BearingOf(dx, dy);
        return BotWish.Toward(bearing, (int)flat) with { MoveZ = (sbyte)Math.Round(up * 126) };
    }

    private int Nearest(in BuiltBox box, int x, int y, int width, int height)
    {
        int best = 0;
        double nearest = double.MaxValue;
        for (int corner = 0; corner < 4; corner++)
        {
            (int cx, int cy) = CornerAt(box, corner, _distance, width, height);
            double dx = cx * Tile - x, dy = cy * Tile - y, d = dx * dx + dy * dy;
            if (d >= nearest) continue;
            nearest = d;
            best = corner;
        }
        return best;
    }

    // A height a body fits in on the box's levels and the space it uses under and over them: from half a tile above the lowest floor to a tile below the highest ceiling.
    private int PickHeight(in BuiltBox box, int levelHeight)
    {
        int lowest = Tile / 2 - box.Under * levelHeight, highest = (box.HighLevel - box.LowLevel + 1 + box.Over) * levelHeight - Tile;
        return _random.Next(lowest, Math.Max(lowest + 1, highest));
    }
}
