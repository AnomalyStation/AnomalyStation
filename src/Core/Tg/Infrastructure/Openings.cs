using Anomaly.Core.Kernel;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV2029): what is seen and heard from one level to another (docs/ai/specs/real-3d-distances.md): through open space, glass floors and glass ceilings. One sees along a
/// straight line; a sound also goes round the edge of a floor.
/// </summary>
internal sealed class Openings
{
    // The side of the squares of tiles that are known to have an opening or none.
    private const int Side = 8;

    // Half as wide as a person: one who is half behind a corner is seen.
    private const float Beside = 0.15f;

    private readonly World _world;
    private readonly MapGrid _grid;
    private readonly CeilingSystem _ceilings;
    private byte[][] _squares = []; // by lower level (null: not looked at), then row and column: 0 not looked at, 1 all shut, 2 open somewhere
    private int _wide, _long, _levels;

    private Openings(World world)
    {
        (_world, _grid, _ceilings) = (world, MapGrid.Of(world), CeilingSystem.Of(world));
        _ceilings.Changed += Stir;
        _grid.TurfReplaced += (x, y, z) =>
        {
            Stir(x, y, z);
            Stir(x, y, z - 1);
        };
    }

    internal static Openings Of(World world) => world.GetExtension(static w => new Openings(w));

    /// <summary>What is between a level and the one over it may have changed at a tile.</summary>
    internal void Stir(int x, int y, int lower)
    {
        if (lower >= 1 && lower < _levels && x >= 1 && y >= 1 && x <= _wide * Side && y <= _long * Side)
        {
            if (_squares[lower] is { } known)
                known[(y - 1) / Side * _wide + (x - 1) / Side] = 0;
        }
    }

    /// <summary>Whether one sees from a tile of a level into the level over it: its floor is see-through there and no ceiling that shuts out light hangs under it.</summary>
    internal bool At(int x, int y, int lower)
        => (_grid.IsUnmade(x, y, lower + 1) || _grid.TurfAt(x, y, lower + 1) is { } upper && istransparentturf(upper))
            && (!_ceilings.Initialized || _ceilings.At(x, y, lower).TransmitsLight);

    /// <summary>Whether there may be something open between a level and the one over it within so many tiles of a point; false when there is nothing.</summary>
    internal bool Any(int x, int y, int lower, float reach)
    {
        if (lower < 1 || lower >= _grid.maxz)
            return false;
        int around = (int)reach + 1;
        if (_grid.Map.GridOf(lower + 1) != null && (!_grid.Map.HasField(lower + 1) || x <= around || y <= around || x > _grid.maxx - around || y > _grid.maxy - around))
            return true; // open space beside or in place of the field
        if (_levels != _grid.maxz || _wide != (_grid.maxx + Side - 1) / Side || _long != (_grid.maxy + Side - 1) / Side)
        {
            (_levels, _wide, _long) = (_grid.maxz, (_grid.maxx + Side - 1) / Side, (_grid.maxy + Side - 1) / Side);
            _squares = new byte[_levels][];
        }
        byte[] squares = _squares[lower] ??= new byte[_wide * _long];
        for (int row = Math.Max(y - 1 - around, 0) / Side; row <= Math.Min(y - 1 + around, _grid.maxy - 1) / Side; row++)
        {
            for (int column = Math.Max(x - 1 - around, 0) / Side; column <= Math.Min(x - 1 + around, _grid.maxx - 1) / Side; column++)
            {
                ref byte known = ref squares[row * _wide + column];
                if (known == 0)
                    known = IsOpen(column, row, lower) ? (byte)2 : (byte)1;
                if (known == 2)
                    return true;
            }
        }
        return false;
    }

    private bool IsOpen(int column, int row, int lower)
    {
        for (int y = row * Side + 1; y <= Math.Min((row + 1) * Side, _grid.maxy); y++)
            for (int x = column * Side + 1; x <= Math.Min((column + 1) * Side, _grid.maxx); x++)
                if (At(x, y, lower))
                    return true;
        return false;
    }

    /// <summary>The other levels that may be seen from a place within so many tiles, the nearest first.</summary>
    internal IEnumerable<int> LevelsInSight(Distances.Place from, float reach)
    {
        (int up, int down) = (from.Z, from.Z);
        foreach (int z in Distances.LevelsWithin(_world, from.Z, reach))
        {
            if (z > from.Z ? up != z - 1 || !Any(from.TileX, from.TileY, z - 1, reach) : down != z + 1 || !Any(from.TileX, from.TileY, z, reach))
                continue; // (something shuts it in, or a level between)
            if (z > from.Z)
                up = z;
            else
                down = z;
            yield return z;
        }
    }

    private bool IsOpaque(int x, int y, int z) => _grid.Ask(x, y, z) is not { } tile || tile.directional_opacity == ALL_CARDINALS;

    /// <summary>
    /// Whether a straight line between two points meets nothing one does not see through: no opaque tile between the first and the last, no floor or ceiling between the levels.
    /// The heights are in tiles over each one's own floor. For what goes through walls, <paramref name="crossed"/> gets the tiles after the first and none of them stops it.
    /// </summary>
    internal bool IsClear(in Distances.Place from, float fromUp, in Distances.Place to, float toUp, List<turf> crossed = null)
    {
        int x = from.TileX, y = from.TileY, z = from.Z, endX = to.TileX, endY = to.TileY;
        int stepX = Math.Sign(endX - x), stepY = Math.Sign(endY - y), stepZ = Math.Sign(to.Z - z);
        double dx = to.X - from.X, dy = to.Y - from.Y, high = stepZ == 0 ? 0 : Math.Abs(Distances.Rise(_world, z, z + stepZ));
        double low = Math.Clamp(fromUp, 0, high * 0.99), dh = Math.Clamp(toUp, 0, high * 0.99) + (to.Z - z) * high - low;
        // when the line comes to the next tile's edge or the next floor, as shares of its length
        const double never = double.PositiveInfinity;
        double nextX = stepX == 0 ? never : (x + 0.5 * stepX - from.X) / dx, nextY = stepY == 0 ? never : (y + 0.5 * stepY - from.Y) / dy;
        double nextZ = stepZ == 0 ? never : ((stepZ > 0 ? high : 0) - low) / dh;
        while (x != endX || y != endY || z != to.Z)
        {
            if (nextZ <= nextX && nextZ <= nextY)
            {
                if (!At(x, y, stepZ > 0 ? z : z - 1))
                    return false;
                z += stepZ;
                nextZ = z == to.Z ? never : nextZ + high / Math.Abs(dh);
            }
            else
            {
                double next = Math.Min(nextX, nextY);
                bool east = nextX - next < 1e-6, north = nextY - next < 1e-6;
                if (crossed == null && east && north && IsOpaque(x + stepX, y, z) && IsOpaque(x, y + stepY, z))
                    return false; // (through the corner of four tiles, past either of the two beside it)
                if (east)
                    nextX = (x += stepX) == endX ? never : nextX + 1 / Math.Abs(dx);
                if (north)
                    nextY = (y += stepY) == endY ? never : nextY + 1 / Math.Abs(dy);
            }
            if (crossed != null)
            {
                if (_grid.TurfAt(x, y, z) is { } tile)
                    crossed.Add(tile);
            }
            else if ((x != endX || y != endY || z != to.Z) && IsOpaque(x, y, z))
                return false;
        }
        return true;
    }

    /// <summary>
    /// Whether one sees a thing (tg's <c>can_see</c> without its distance): a straight line from the one's eye to the middle of the other or to one of its sides, to the head or the
    /// feet of somebody on another level, to a turf's near edge.
    /// </summary>
    internal bool Sees(object one, object other)
    {
        if (!Distances.TryPlace(_world, one, out Distances.Place from) || !Distances.TryPlace(_world, other, out Distances.Place to))
            return false;
        if (from.Z == to.Z && from.TileX == to.TileX && from.TileY == to.TileY)
            return true;
        if (from.Z != to.Z && float.IsInfinity(Distances.Rise(_world, from.Z, to.Z)))
            return false;
        float eye = from.Up + EyeOver(one), head = to.Up + (other is turf ? 0f : EyeOver(other));
        float dx = to.X - from.X, dy = to.Y - from.Y, away = MathF.Sqrt(dx * dx + dy * dy);
        (float sideX, float sideY) = away > 0f ? (-dy / away * Beside, dx / away * Beside) : (0f, 0f);
        for (int part = 0; part < (from.Z == to.Z ? 1 : 2); part++)
        {
            float up = part == 0 ? head : to.Up + 0.1f;
            if (IsClear(from, eye, to, up) || IsClear(from, eye, to with { X = to.X + sideX, Y = to.Y + sideY }, up) || IsClear(from, eye, to with { X = to.X - sideX, Y = to.Y - sideY }, up)
                || other is turf && IsClear(from, eye, to with { X = Math.Clamp(from.X, to.X - 0.45f, to.X + 0.45f), Y = Math.Clamp(from.Y, to.Y - 0.45f, to.Y + 0.45f) }, up))
                return true;
        }
        return false;
    }

    /// <summary>How high over its feet a thing sees from and is looked at, in tiles: somebody's eyes, the middle of anything else, that of what a turf stands for.</summary>
    internal static float EyeOver(object thing)
        => (float)(thing is not mob ? 0.4 : thing is mob_living living && DeadBasicLying.Lies(living) ? ShotGeometry.LyingEyePixels / ShotGeometry.PixelsPerTile
            : ShotGeometry.StandingEyePixels / ShotGeometry.PixelsPerTile);

    /// <summary>
    /// Whether a tile of another level is seen from an eye at a place, with what is on it: a straight line to something low or high there.
    /// </summary>
    internal bool SeesTile(in Distances.Place from, float eye, int x, int y, int z)
    {
        var tile = new Distances.Place(x, y, 0f, z);
        return IsClear(from, eye, tile, 0.1f) || IsClear(from, eye, tile, 0.8f);
    }

    /// <summary>The tiles near a place that are open from its level to another one and that a straight line on its own level gets to: the ways of a sound.</summary>
    internal List<(int X, int Y)> WaysTo(in Distances.Place from, int z, float reach)
    {
        var ways = new List<(int X, int Y)>();
        int middleX = from.TileX, middleY = from.TileY, around = (int)reach, low = Math.Min(from.Z, z), high = Math.Max(from.Z, z);
        for (int y = middleY - around; y <= middleY + around; y++)
        {
            for (int x = middleX - around; x <= middleX + around; x++)
            {
                if ((x - middleX) * (x - middleX) + (y - middleY) * (y - middleY) > reach * reach)
                    continue;
                bool open = true;
                for (int level = low; open && level < high; level++)
                    open = At(x, y, level);
                if (open && !IsOpaque(x, y, from.Z) && IsClear(from, 0f, new Distances.Place(x, y, 0f, from.Z), 0f))
                    ways.Add((x, y));
            }
        }
        return ways;
    }

    /// <summary>Whether a sound gets from a place to one on another level by one of its <see cref="WaysTo"/> there, no further than so many tiles.</summary>
    internal bool Carries(in Distances.Place from, in Distances.Place to, List<(int X, int Y)> ways, float reach)
    {
        float up = Distances.Rise(_world, from.Z, to.Z) + to.Up - from.Up, middleX = (from.X + to.X) / 2, middleY = (from.Y + to.Y) / 2;
        foreach ((int x, int y) in ways)
        {
            // over the point of the opening that is nearest to the straight way
            float byX = Math.Clamp(middleX, x - 0.5f, x + 0.5f), byY = Math.Clamp(middleY, y - 0.5f, y + 0.5f);
            float flat = Way(byX - from.X, byY - from.Y) + Way(to.X - byX, to.Y - byY);
            if (flat * flat + up * up <= reach * reach && IsClear(to, 0f, new Distances.Place(x, y, 0f, to.Z), 0f))
                return true;
        }
        return false;
    }

    private static float Way(float dx, float dy) => MathF.Sqrt(dx * dx + dy * dy);
}
