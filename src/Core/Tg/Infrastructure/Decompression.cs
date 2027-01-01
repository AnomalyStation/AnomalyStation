using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV2053): a hull breach empties a room in seconds and pulls from all of it. tg's LINDA hands air on from tile to tile, a share an air pass: a room of 7 x 7 tiles needs minutes, and
// three tiles from the hole nothing is felt. Here all tiles that are joined to space through air are solved together once a pass. Each pair of neighbours passes on air by the
// difference of their pressures at the end of the pass, each tile of space takes as much as one hole lets through, and LINDA does not share in these tiles in the meantime. That gives
// every tile its loss and a wind, the sum of what flows through it: it leads to the hole from any side, round corners and through the openings between levels. No gas is made or lost
// but to space; what a tile passes on is its own mix. The air that stays thins out and cools as it does so, which closes the firelocks as tg's loss of heat to space does. Under Calm the
// rest is LINDA's again.

/// <summary>The air's settings: how fast a breach empties a room, and how hard the wind pushes each kind of thing (1: as made).</summary>
/// <param name="Seconds">In how many seconds a room of 7 x 7 tiles loses nearly all of its air through a hole of one tile; 0: at tg's own pace.</param>
public readonly record struct AirFeel(float Seconds, float People, float Creatures, float Items, float Objects)
{
    public const float LongestSeconds = 600f, StrongestPush = 5f;

    public static readonly AirFeel Default = new(10f, 1f, 1f, 1f, 1f);

    public bool IsValid => Seconds is 0f or >= 1f and <= LongestSeconds && IsPush(People) && IsPush(Creatures) && IsPush(Items) && IsPush(Objects);

    private static bool IsPush(float push) => push is >= 0f and <= StrongestPush;

    /// <summary>The five numbers in their order, as the dev command and the command log write them.</summary>
    public override string ToString() => FormattableString.Invariant($"{Seconds:R} {People:R} {Creatures:R} {Items:R} {Objects:R}");

    /// <summary>Reads what <see cref="ToString"/> writes.</summary>
    public static bool TryParse(ReadOnlySpan<string> words, out AirFeel feel)
    {
        Span<float> n = stackalloc float[5];
        feel = default;
        if (words.Length != n.Length)
            return false;
        for (int i = 0; i < n.Length; i++)
            if (!float.TryParse(words[i], System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out n[i]))
                return false;
        feel = new AirFeel(n[0], n[1], n[2], n[3], n[4]);
        return feel.IsValid;
    }

    /// <summary>How hard the wind pushes <paramref name="thing"/>.</summary>
    public float On(atom_movable thing) => thing switch
    {
        obj_item => Items,
        mob_living_carbon_human => People,
        mob => Creatures,
        _ => Objects,
    };
}

/// <summary>The air that rushes out through the breaches of a world.</summary>
public sealed class Decompression
{
    /// <summary>The most tiles one breach empties at once; the air behind them follows at LINDA's pace.</summary>
    public const int MostTiles = 1200;

    /// <summary>The pressure (kPa) under which a breach is over.</summary>
    public const float Calm = 2f;

    // What a hole of one tile lets through in an air pass, in tiles of air at the pressure before it, when the room of AirFeel.Seconds is to be empty in one second; and how much more
    // easily air goes from tile to tile than through a hole.
    private const double HoleSecond = 110, Inside = 2;

    // How the temperature of air that expands goes with its pressure (1 - 1 / 1.4, of a gas of two atoms).
    private const double Cooling = 0.2857;

    // How much of a jet's wind is left on the tiles of space before the hole, from the nearest on.
    private static readonly ImmutableArray<float> Jet = [1f, 0.6f, 0.35f, 0.2f];

    // The share of a stream's strength that the still air beside it is drawn along with.
    private const double Drags = 0.25;

    private const int Roof = int.MinValue;

    // Where the air of a tile can go: another tile, a tile of space (its complement), out through the roof.
    private struct Link
    {
        internal int To;
        internal sbyte X, Y, Z;
        internal double Lets;
    }

    private struct Void
    {
        internal turf_open Tile;
        internal int Links;
        internal double X, Y, Z, Total;
    }

    private readonly List<turf_open> _leaks = new();
    private readonly Dictionary<turf_open, int> _at = new(ReferenceEqualityComparer.Instance);
    private readonly List<turf_open> _tiles = new();
    private readonly List<int> _first = new();
    private readonly List<Link> _links = new();
    private readonly List<Void> _voids = new();
    private readonly List<object> _gases = new();
    private readonly List<double> _heats = new();
    private double[] _was = [], _now = [], _sum = [], _rest = [], _way = [], _there = [], _energy = [], _moles = [], _keys = [];
    private int[] _order = [];

    public static Decompression Of(World world) => world.GetExtension(static _ => new Decompression());

    public AirFeel Feel { get; private set; } = AirFeel.Default;

    public void Set(AirFeel feel) => Feel = feel.IsValid ? feel : throw new ArgumentOutOfRangeException(nameof(feel), feel, "an air setting outside its range");

    /// <summary>How many tiles the breaches empty now.</summary>
    public int Count => _tiles.Count;

    /// <summary>Air went from <paramref name="tile"/> out into space.</summary>
    internal void Leaks(turf_open tile)
    {
        if (Feel.Seconds > 0f && !_leaks.Contains(tile))
            _leaks.Add(tile);
    }

    /// <summary>One air pass of all breaches, after LINDA's.</summary>
    internal void Pass(World world)
    {
        foreach (turf_open tile in _tiles)
            tile.airflow_rush = false;
        int before = _tiles.Count;
        _at.Clear();
        _tiles.Clear();
        _first.Clear();
        _links.Clear();
        _voids.Clear();
        if (_leaks.Count == 0 || Feel.Seconds <= 0f)
        {
            _leaks.Clear();
            return;
        }
        CeilingSystem ceilings = CeilingSystem.Of(world);
        double hole = HoleSecond / Feel.Seconds;
        List<turf_open> leaks = [.. _leaks];
        _leaks.Clear();
        foreach (turf_open leak in leaks)
        {
            if (!ReferenceEquals(MapView.TurfAt(world, (int)leak.x, (int)leak.y, (int)leak.z), leak) || !Holds(leak) || _at.ContainsKey(leak))
                continue;
            (int from, int links, int voids, int found) = (_tiles.Count, _links.Count, _voids.Count, _leaks.Count);
            Flood(ceilings, leak, from);
            if (_leaks.Count > found && Pressures(from) >= Calm)
            {
                Solve(from, hole);
                Carry(from);
                Blow(world, from, voids);
                continue;
            }
            // nothing left to go, or no way out any more
            for (int i = from; i < _tiles.Count; i++)
                _at.Remove(_tiles[i]);
            _tiles.RemoveRange(from, _tiles.Count - from);
            _first.RemoveRange(from, _first.Count - from);
            _links.RemoveRange(links, _links.Count - links);
            _voids.RemoveRange(voids, _voids.Count - voids);
            _leaks.RemoveRange(found, _leaks.Count - found);
        }
        if (_tiles.Count == 0 && before > 0) // (a breach of half a station leaves large ones behind)
            (_was, _now, _sum, _rest, _way, _there, _energy, _moles, _keys, _order) = ([], [], [], [], [], [], [], [], [], []);
    }

    private static bool Holds(turf_open tile) => tile.air is { } air and not datum_gas_mixture_immutable && !Dm.truthy(tile.planetary_atmos) && !Dm.truthy(tile.run_later) && !Dm.truthy(tile.blocks_air);

    private int Add(turf_open tile)
    {
        _at[tile] = _tiles.Count;
        _tiles.Add(tile);
        return _tiles.Count - 1;
    }

    // All that is joined to a leak through air, the nearest first.
    private void Flood(CeilingSystem ceilings, turf_open leak, int from)
    {
        Add(leak);
        for (int i = from; i < _tiles.Count; i++)
        {
            turf_open tile = _tiles[i];
            _first.Add(_links.Count);
            int voids = 0, links = _links.Count;
            DmList beside = tile.atmos_adjacent_turfs;
            for (int k = 1; beside != null && k <= beside.Count; k++)
            {
                if (beside[(float)k] is not turf_open next)
                    continue;
                var link = new Link { X = (sbyte)(next.x - tile.x), Y = (sbyte)(next.y - tile.y), Z = (sbyte)(next.z - tile.z), Lets = Inside };
                if (Dm.truthy(next.run_later))
                {
                    voids++;
                    link.To = ~VoidOf(next);
                }
                else if (_at.TryGetValue(next, out int there))
                {
                    if (there < from)
                        continue; // (another breach empties it)
                    link.To = there;
                }
                else if (Holds(next) && _tiles.Count - from < MostTiles)
                    link.To = Add(next);
                else
                    continue;
                _links.Add(link);
            }
            foreach (ref Link link in CollectionsMarshal.AsSpan(_links)[links..])
                if (link.To < 0)
                    link.Lets = 1.0 / voids;
            if (ceilings.IsOpenToSpace((int)tile.x, (int)tile.y, (int)tile.z))
                _links.Add(new Link { To = Roof, Z = 1, Lets = 1 });
            if (voids > 0 || _links.Count > links && _links[^1].To == Roof)
                _leaks.Add(tile);
        }
        // one tile of space lets no more through than one hole, from however many sides
        foreach (ref Link link in CollectionsMarshal.AsSpan(_links))
            if (link.To < 0 && link.To != Roof)
                link.Lets = Math.Min(link.Lets, 1.0 / _voids[~link.To].Links);
    }

    private int VoidOf(turf_open tile)
    {
        for (int v = 0; v < _voids.Count; v++)
        {
            if (!ReferenceEquals(_voids[v].Tile, tile))
                continue;
            CollectionsMarshal.AsSpan(_voids)[v].Links++;
            return v;
        }
        _voids.Add(new Void { Tile = tile, Links = 1 });
        return _voids.Count - 1;
    }

    // The pressures of a region's tiles before the pass; returns the highest.
    private double Pressures(int from)
    {
        int count = _tiles.Count;
        if (_was.Length < count)
        {
            int size = Math.Max(count, _was.Length * 2);
            Array.Resize(ref _was, size);
            Array.Resize(ref _now, size);
            (_sum, _rest, _way, _there, _energy, _keys, _order) = (new double[size], new double[size], new double[size], new double[size], new double[size], new double[size], new int[size]);
        }
        double most = 0;
        for (int i = from; i < count; i++)
            most = Math.Max(most, _was[i] = Dm.num(_tiles[i].air.return_pressure()));
        return most;
    }

    private Span<Link> LinksOf(int tile)
    {
        int first = _first[tile];
        return CollectionsMarshal.AsSpan(_links)[first..(tile + 1 < _first.Count ? _first[tile + 1] : _links.Count)];
    }

    // The pressures after the pass: what a tile had is what it keeps and what flows on, x + sum(lets * (x - x beside)) = was. Conjugate gradients, from the pressures before on.
    private void Solve(int from, double hole)
    {
        int count = _tiles.Count;
        foreach (ref Link link in CollectionsMarshal.AsSpan(_links)[_first[from]..])
            link.Lets *= hole;
        double size = 0, product = 0;
        for (int i = from; i < count; i++)
        {
            double lets = 1;
            foreach (ref readonly Link link in LinksOf(i))
                lets += link.Lets;
            _sum[i] = lets;
            _now[i] = _was[i] * 0.9;
            size += _was[i] * _was[i];
        }
        Through(_now, from);
        for (int i = from; i < count; i++)
        {
            _rest[i] = _was[i] - _there[i];
            _way[i] = _rest[i] / _sum[i];
            product += _rest[i] * _way[i];
        }
        const double exact = 1e-4;
        for (int round = 0; round < 100; round++)
        {
            Through(_way, from);
            double along = 0, left = 0, next = 0;
            for (int i = from; i < count; i++)
                along += _way[i] * _there[i];
            if (!(along > 0))
                break;
            double step = product / along;
            for (int i = from; i < count; i++)
            {
                _now[i] += step * _way[i];
                _rest[i] -= step * _there[i];
                left += _rest[i] * _rest[i];
                next += _rest[i] * _rest[i] / _sum[i];
            }
            if (left <= exact * exact * size)
                break;
            double turn = next / product;
            product = next;
            for (int i = from; i < count; i++)
                _way[i] = _rest[i] / _sum[i] + turn * _way[i];
        }
        for (int i = from; i < count; i++)
            _now[i] = Math.Max(0, _now[i]);
    }

    private void Through(double[] of, int from)
    {
        for (int i = from; i < _tiles.Count; i++)
        {
            double sum = _sum[i] * of[i];
            foreach (ref readonly Link link in LinksOf(i))
                if (link.To >= 0)
                    sum -= link.Lets * of[link.To];
            _there[i] = sum;
        }
    }

    private double FlowOver(int tile, in Link link) => link.Lets * (_now[tile] - (link.To >= 0 ? _now[link.To] : 0));

    // The gas itself, from the highest pressure down: each tile has what came in by then, and passes on its share of that mix.
    private void Carry(int from)
    {
        int count = _tiles.Count;
        _gases.Clear();
        _heats.Clear();
        var heats = (DmList)datum_gas_mixture.gas_meta[META_GAS_SPECIFIC_HEAT];
        for (int i = from; i < count; i++)
        {
            (_keys[i], _order[i]) = (-_now[i], i);
            foreach ((object gas, object _) in Dm.pairs(_tiles[i].air.moles))
            {
                if (_gases.Contains(gas))
                    continue;
                _gases.Add(gas);
                _heats.Add(Dm.num(heats[gas]));
            }
        }
        int gases = _gases.Count;
        if (_moles.Length < count * gases)
            _moles = new double[count * gases];
        Array.Clear(_moles, from * gases, (count - from) * gases);
        for (int i = from; i < count; i++)
        {
            datum_gas_mixture air = _tiles[i].air;
            double heat = 0;
            foreach ((object gas, object moles) in Dm.pairs(air.moles))
            {
                int g = _gases.IndexOf(gas);
                heat += (_moles[i * gases + g] = Dm.num(moles)) * _heats[g];
            }
            _energy[i] = heat * air.temperature;
        }
        Array.Sort(_keys, _order, from, count - from);
        for (int n = from; n < count; n++)
        {
            int i = _order[n];
            double total = _now[i];
            foreach (ref readonly Link link in LinksOf(i))
                total += Math.Max(0, FlowOver(i, in link));
            if (total <= 0)
                continue;
            foreach (ref readonly Link link in LinksOf(i))
            {
                double part = FlowOver(i, in link) / total;
                if (link.To < 0 || part <= 0)
                    continue;
                _energy[link.To] += _energy[i] * part;
                for (int g = 0; g < gases; g++)
                    _moles[link.To * gases + g] += _moles[i * gases + g] * part;
            }
            double keeps = _now[i] / total;
            _energy[i] *= keeps;
            for (int g = 0; g < gases; g++)
                _moles[i * gases + g] *= keeps;
        }
        for (int i = from; i < count; i++)
        {
            turf_open tile = _tiles[i];
            datum_gas_mixture air = tile.air;
            double heat = 0;
            bool cut = false;
            for (int g = 0; g < gases; g++)
            {
                double moles = _moles[i * gases + g];
                heat += moles * _heats[g];
                if (moles > MOLAR_ACCURACY)
                    air.moles[_gases[g]] = (float)moles;
                else if (Dm.@in(_gases[g], air.moles))
                    (air.moles[_gases[g]], cut) = (0f, true);
            }
            if (heat > 0)
                air.temperature = (float)Math.Max(TCMB, _energy[i] / heat * (_now[i] < _was[i] ? Math.Pow(_now[i] / _was[i], Cooling) : 1));
            if (cut)
                air.garbage_collect();
            tile.airflow_rush = true;
            tile.excited_group?.reset_cooldowns();
            SSair.add_to_active(tile);
        }
    }

    // The wind on every tile, as strong as half of what comes in and half of what goes out, each its own way. It blows more the way the air goes out than the way it came: by
    // halves it would press what it carries past the hole and into the corner beside it. A nook beside a strong stream is drawn along by it. And the jets before the holes.
    private void Blow(World world, int from, int voids)
    {
        for (int n = _tiles.Count - 1; n >= from; n--) // from the lowest pressure up: where a tile's air goes is done before it
        {
            int i = _order[n];
            double x = 0, y = 0, z = 0, toX = 0, toY = 0, toZ = 0, beside = 0;
            foreach (ref readonly Link link in LinksOf(i))
            {
                double flow = FlowOver(i, in link);
                (x, y, z) = (x + link.X * flow / 2, y + link.Y * flow / 2, z + link.Z * flow / 2);
                double share = flow > 0 ? flow * 2 : flow;
                (toX, toY, toZ) = (toX + link.X * share, toY + link.Y * share, toZ + link.Z * share);
                if (flow > 0 && link.To >= 0)
                    beside = Math.Max(beside, _way[link.To]);
                if (link.To >= 0 || link.To == Roof)
                    continue;
                ref Void hole = ref CollectionsMarshal.AsSpan(_voids)[~link.To];
                (hole.X, hole.Y, hole.Z, hole.Total) = (hole.X + link.X * flow, hole.Y + link.Y * flow, hole.Z + link.Z * flow, hole.Total + flow);
            }
            double goes = Math.Sqrt(toX * toX + toY * toY + toZ * toZ), strength = _way[i] = Math.Max(Math.Sqrt(x * x + y * y + z * z), beside * Drags);
            double by = goes > 0 ? strength / goes : 0;
            Blows(_tiles[i], toX * by, toY * by, toZ * by);
        }
        for (int v = voids; v < _voids.Count; v++)
        {
            Void hole = _voids[v];
            double way = Math.Sqrt(hole.X * hole.X + hole.Y * hole.Y + hole.Z * hole.Z);
            bool around = way < 0.4 * hole.Total; // from all sides
            if (hole.Z > -0.4 * hole.Total && hole.Z <= 0 && (around || !GoesOut(world, hole.Tile, hole.X / way, hole.Y / way)) && OpenSpace.Below(hole.Tile) is turf_open_space)
            {
                BlowDown(world, in hole);
                continue;
            }
            if (around)
                continue;
            (double east, double north, double up) = (hole.X / way, hole.Y / way, hole.Z / way);
            for (int k = 0; k < Jet.Length; k++)
            {
                turf at = MapView.TurfAt(world, (int)hole.Tile.x + (int)Math.Round(east * k), (int)hole.Tile.y + (int)Math.Round(north * k), (int)hole.Tile.z);
                for (int levels = (int)Math.Round(Math.Abs(up) * k); levels > 0 && at != null; levels--)
                    at = (up > 0 ? GET_TURF_ABOVE(at) : OpenSpace.Below(at)) as turf;
                if (at is turf_open_space before)
                    Blows(before, east * hole.Total * Jet[k], north * hole.Total * Jet[k], up * hole.Total * Jet[k]);
            }
        }
    }

    // Whether the air goes on sideways into space from a hole, past no part of the hull: the hole is in a wall, or at an edge. Else it is in a floor.
    // shortcut: a hole in a floor that is wider than this blows sideways in its middle, until somebody makes such a one.
    private const int WidestHole = 10;

    private static bool GoesOut(World world, turf from, double east, double north)
    {
        for (int k = 1; k <= WidestHole; k++)
            if (MapView.Ask(world, (int)from.x + (int)Math.Round(east * k), (int)from.y + (int)Math.Round(north * k), (int)from.z) is turf and not turf_open_space)
                return false;
        return true;
    }

    // The jet of a hole in a floor: from every side toward its middle and down through it, so that nothing is left hanging where the streams meet.
    private static void BlowDown(World world, in Void hole)
    {
        (double east, double north) = (hole.X / hole.Total, hole.Y / hole.Total);
        double all = Math.Sqrt(east * east + north * north + 1);
        turf under = hole.Tile;
        for (int k = 0; k < Jet.Length; k++)
        {
            double strength = hole.Total * Jet[k];
            if (MapView.TurfAt(world, (int)hole.Tile.x + (int)Math.Round(east * k), (int)hole.Tile.y + (int)Math.Round(north * k), (int)hole.Tile.z) is turf_open_space over)
                Blows(over, east / all * strength, north / all * strength, -strength / all);
            if (k > 0 && (under = OpenSpace.Below(under)) is turf_open_space lower)
                Blows(lower, 0, 0, -strength);
        }
    }

    private static void Blows(turf_open tile, double x, double y, double z)
    {
        if (tile is turf_open_space) // (the jets of two holes beside each other)
            (x, y, z) = (x + tile.airflow.X, y + tile.airflow.Y, z + tile.airflow.Z);
        double strength = Math.Sqrt(x * x + y * y + z * z);
        if (strength < 1)
        {
            (tile.pressure_difference, tile.airflow) = (0, default);
            return;
        }
        tile.airflow = new AirWind((float)x, (float)y, (float)z, true);
        tile.pressure_difference = (float)strength;
        int dir = tile.airflow.Dir;
        (tile.pressure_direction, tile.airflow_vertical) = dir is (int)UP or (int)DOWN ? (0, dir) : (dir, 0);
        Dm.combine(ref SSair.high_pressure_delta, tile);
    }
}

/// <summary>Which way the air goes on a tile (east, north, up; its length is the wind's strength in kPa). <paramref name="Rush"/>: out through a breach.</summary>
public readonly record struct AirWind(float X, float Y, float Z, bool Rush = false)
{
    public float Strength => MathF.Sqrt(X * X + Y * Y + Z * Z);

    /// <summary>A wind along one of tg's six directions.</summary>
    public static AirWind Toward(int dir, float strength) => dir switch
    {
        MotionDir.North => new(0, strength, 0),
        MotionDir.South => new(0, -strength, 0),
        MotionDir.East => new(strength, 0, 0),
        MotionDir.West => new(-strength, 0, 0),
        MotionDir.Up => new(0, 0, strength),
        _ => new(0, 0, -strength),
    };

    /// <summary>The nearest of BYOND's directions: a cardinal, UP or DOWN; 0 in a calm.</summary>
    public int Dir => Math.Abs(Z) > Math.Max(Math.Abs(X), Math.Abs(Y)) ? (int)(Z > 0 ? UP : DOWN)
        : Math.Abs(X) >= Math.Abs(Y) ? X == 0 ? 0 : (int)(X > 0 ? EAST : WEST) : (int)(Y > 0 ? NORTH : SOUTH);
}
