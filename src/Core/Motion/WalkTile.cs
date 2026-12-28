using System.Collections.Immutable;
using System.Linq;

namespace Anomaly.Core.Motion;

/// <summary>What else a body has to know of a box that is in its way.</summary>
[Flags]
public enum BoxKind : byte
{
    None = 0,

    /// <summary>Something one climbs on (tg's <c>climb_walkable</c>: tables, closed crates): who is put onto its tile stands on top.</summary>
    Climbed = 1,

    /// <summary>An airlock or a windoor: a press opens it, so it draws the body to the middle of its doorway (DV915).</summary>
    Door = 2,

    /// <summary>One who lies crawls under it (plastic flaps, DV360).</summary>
    Flaps = 4,

    /// <summary>It stands around its tile (the two leaves of a firelock): it keeps others out, but nobody in.</summary>
    Shell = 8,
}

/// <summary>A box in the way of bodies, in subunits from the middle of its tile (east and north) and from the floor.</summary>
/// <param name="Passes">tg's pass flags that go through it (<c>pass_flags_self</c>).</param>
/// <param name="Thing">Whose it is: 0 the ground itself (a wall), else the number of the thing among those of the tile.</param>
public readonly record struct WalkBox(short West, short South, short East, short North, short Bottom, short Top, ushort Passes = 0, BoxKind Kind = BoxKind.None, byte Thing = 0);

/// <summary>
/// What is in the way of bodies on one tile (docs/ai/specs/real-3d-bodies.md, part A). Tiles that look alike share one: the server names a tile's boxes to the clients
/// by a number, so that both collide with the same ones.
/// </summary>
public sealed class WalkTile : IEquatable<WalkTile>
{
    private const short Half = MotionMath.SubunitsPerTile / 2;

    /// <summary>As high as a level.</summary>
    public const short Full = MotionMath.SubunitsPerTile;

    /// <summary>Nothing in the way.</summary>
    public static readonly WalkTile Empty = new([]);

    /// <summary>A wall: the whole tile.</summary>
    public static readonly WalkTile Wall = new([new WalkBox(-Half, -Half, Half, Half, 0, Full)]);

    private static readonly ImmutableArray<WalkTile> Faced = [.. Enumerable.Range(0, 16).Select(faces => new WalkTile(Lines((TileEdges)faces)))];

    private readonly WalkBox[] _boxes;
    private readonly int _hash;

    public WalkTile(WalkBox[] boxes, bool open = false, byte rise = MotionDir.None)
    {
        _boxes = boxes ?? throw new ArgumentNullException(nameof(boxes));
        (Open, Rise) = (open, rise);
        var hash = new HashCode();
        hash.Add(open);
        hash.Add(rise);
        foreach (WalkBox box in boxes)
            hash.Add(box);
        _hash = hash.ToHashCode();
    }

    public ReadOnlySpan<WalkBox> Boxes => _boxes;

    /// <summary>Whether it has no floor: who comes onto it falls to the level below.</summary>
    public bool Open { get; }

    /// <summary>The direction (a cardinal <see cref="MotionDir"/>) in which a flight of stairs goes up over the whole tile, to the level above; none without one.</summary>
    public byte Rise { get; }

    /// <summary>Whether a box is over the point, in tiles from the middle.</summary>
    public bool IsOver(float east, float north)
        => Array.Exists(_boxes, box => east * MotionMath.SubunitsPerTile > box.West && east * MotionMath.SubunitsPerTile < box.East && north * MotionMath.SubunitsPerTile > box.South
                                       && north * MotionMath.SubunitsPerTile < box.North);

    /// <summary>The tile once a thing of it is gone.</summary>
    public WalkTile Without(byte thing) => new(Array.FindAll(_boxes, box => box.Thing != thing), Open, Rise);

    /// <summary>The tile once its doors are open.</summary>
    public WalkTile Opened() => new(Array.FindAll(_boxes, box => (box.Kind & BoxKind.Door) == 0), Open, Rise);

    /// <summary>The tile once a thing of another came onto it.</summary>
    public WalkTile With(WalkTile other, byte thing)
        => new([.. _boxes, .. Array.FindAll(other._boxes, box => box.Thing == thing).Select(box => box with { Thing = Newcomer })], Open, Rise);

    /// <summary>Whether a thing of the tile is only a strip along its border: a window, a railing.</summary>
    public bool IsPane(byte thing) => Array.TrueForAll(_boxes, box => box.Thing != thing || Math.Min(box.East - box.West, box.North - box.South) <= Pane);

    // The number of a thing a client puts on a tile itself, past those the server counts from 1; and how thick a strip at the border is at the most.
    private const byte Newcomer = byte.MaxValue;
    private const int Pane = MotionMath.SubunitsPerTile / 16;

    /// <summary>A tile of which only is known whether it is solid and which of its faces are closed.</summary>
    public static WalkTile Of(bool solid, TileEdges faces) => solid ? Wall : Faced[(int)faces & 15];

    private static WalkBox[] Lines(TileEdges faces)
    {
        var lines = new List<WalkBox>();
        if ((faces & TileEdges.North) != 0) lines.Add(new WalkBox(-Half, Half, Half, Half, 0, Full, Thing: 1));
        if ((faces & TileEdges.South) != 0) lines.Add(new WalkBox(-Half, -Half, Half, -Half, 0, Full, Thing: 1));
        if ((faces & TileEdges.East) != 0) lines.Add(new WalkBox(Half, -Half, Half, Half, 0, Full, Thing: 1));
        if ((faces & TileEdges.West) != 0) lines.Add(new WalkBox(-Half, -Half, -Half, Half, 0, Full, Thing: 1));
        return lines.ToArray();
    }

    public bool Equals(WalkTile other) => other != null && _hash == other._hash && Open == other.Open && Rise == other.Rise && _boxes.AsSpan().SequenceEqual(other._boxes);

    public override bool Equals(object obj) => Equals(obj as WalkTile);

    public override int GetHashCode() => _hash;
}
