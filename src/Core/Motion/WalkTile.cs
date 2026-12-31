using System.Collections.Immutable;
using System.Linq;

namespace Anomaly.Core.Motion;

/// <summary>What a box is besides something in the way of bodies.</summary>
[Flags]
public enum BoxKind : byte
{
    None = 0,

    /// <summary>Something one climbs onto (what tg elevates one on: a table, a crate, a canister): who is put onto its tile, or gets it under them, stands on top.</summary>
    Climbed = 1,

    /// <summary>An airlock or a windoor: a press opens it, so it draws the body to the middle of its doorway (DV915).</summary>
    Door = 2,

    /// <summary>One who lies crawls under it (plastic flaps, DV360).</summary>
    Flaps = 4,

    /// <summary>It stands around its tile (the two leaves of a firelock): it keeps others out, but nobody in.</summary>
    Shell = 8,

    /// <summary>In no body's way, but it carries (a bed, the small steps): who comes over it stands on it.</summary>
    Low = 16,

    /// <summary>In no body's way: what is pushed or pulled stops at it (a chair, a bed).</summary>
    Things = 32,

    /// <summary>The frame of an open door, or the end of its leaf, that one goes past to the north or the south: nothing answers a press on it, it draws the body into the doorway.</summary>
    GateNorthSouth = 64,

    /// <summary>The same of a door one goes through to the east or the west.</summary>
    GateEastWest = 128,
}

/// <summary>A box of what stands on a tile, in subunits from the middle of the tile (east and north) and from the floor.</summary>
/// <param name="Passes">tg's pass flags that go through it (<c>pass_flags_self</c>).</param>
/// <param name="Thing">Whose it is: 0 the ground itself (a wall), else the number of the thing among those of the tile.</param>
public readonly record struct WalkBox(short West, short South, short East, short North, short Bottom, short Top, ushort Passes = 0, BoxKind Kind = BoxKind.None, byte Thing = 0);

/// <summary>
/// What bodies meet on one tile (docs/ai/specs/real-3d-bodies.md). Tiles that look alike share one: the server names a tile's boxes to the clients by a number, so that
/// both collide with the same ones.
/// </summary>
public sealed class WalkTile : IEquatable<WalkTile>
{
    private const short Half = MotionMath.SubunitsPerTile / 2;

    /// <summary>As high as a level.</summary>
    public const short Full = MotionMath.SubunitsPerTile;

    /// <summary>From this number on, <see cref="WalkBox.Thing"/> is a loose thing that reaches into the tile (<see cref="LooseThings"/>).</summary>
    public const byte Loose = 128;

    /// <summary>Nothing in the way.</summary>
    public static readonly WalkTile Empty = new([]);

    /// <summary>Open space: nothing in the way, and those who fly get through it to the levels above and below.</summary>
    public static readonly WalkTile Space = new([], through: true);

    /// <summary>A wall: the whole tile.</summary>
    public static readonly WalkTile Wall = new([new WalkBox(-Half, -Half, Half, Half, 0, Full)]);

    private static readonly ImmutableArray<WalkTile> Faced = [.. Enumerable.Range(0, 16).Select(faces => new WalkTile(Lines((TileEdges)faces)))];

    private readonly WalkBox[] _boxes;
    private readonly int _blocking, _hash;

    public WalkTile(WalkBox[] boxes, bool open = false, byte rise = MotionDir.None, bool through = false)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        _blocking = boxes.Count(Blocks);
        _boxes = _blocking is 0 || _blocking == boxes.Length ? boxes : [.. boxes.Where(Blocks), .. boxes.Where(b => !Blocks(b))];
        Carries = Array.Exists(boxes, b => (b.Kind & (BoxKind.Climbed | BoxKind.Low)) != 0);
        StopsThings = Array.Exists(boxes, b => (b.Kind & BoxKind.Things) != 0);
        (Open, Rise, Through) = (open, rise, open || through);
        var hash = new HashCode();
        hash.Add(open);
        hash.Add(rise);
        hash.Add(Through);
        foreach (WalkBox box in _boxes)
            hash.Add(box);
        _hash = hash.ToHashCode();
    }

    private static bool Blocks(WalkBox box) => (box.Kind & (BoxKind.Low | BoxKind.Things)) == 0;

    /// <summary>What is in the way of bodies.</summary>
    public ReadOnlySpan<WalkBox> Boxes => _boxes.AsSpan(0, _blocking);

    /// <summary>All of them: after those in the way, the ones that only carry bodies (<see cref="BoxKind.Low"/>) or stop things (<see cref="BoxKind.Things"/>).</summary>
    public ReadOnlySpan<WalkBox> All => _boxes;

    /// <summary>Whether something here lifts who comes over it (<see cref="LiftAt"/>).</summary>
    public bool Carries { get; }

    /// <summary>Whether something stands here that bodies go through and pushed things do not.</summary>
    public bool StopsThings { get; }

    /// <summary>Whether it has no floor: who comes onto it falls to the level below.</summary>
    public bool Open { get; }

    /// <summary>Whether a body that flies gets through it to the level below, and back up: a hole, and open space, where nobody falls.</summary>
    public bool Through { get; }

    /// <summary>The direction (a cardinal <see cref="MotionDir"/>) in which a flight of stairs goes up over the whole tile, to the level above; none without one.</summary>
    public byte Rise { get; }

    /// <summary>Whether something in the way of bodies is over the point, in tiles from the middle.</summary>
    public bool IsOver(float east, float north)
        => Array.Exists(_boxes, box => Blocks(box) && east * MotionMath.SubunitsPerTile > box.West && east * MotionMath.SubunitsPerTile < box.East
                                       && north * MotionMath.SubunitsPerTile > box.South && north * MotionMath.SubunitsPerTile < box.North);

    /// <summary>
    /// How high whatever is under a point (subunits from the middle) carries a body with these pass flags, however low its feet are: a bed, the small steps, a crate that
    /// shut or came under it. 0 without one. A loose thing (<paramref name="cargo"/>) is only lifted by the small steps, as it may be one of the others itself, and by the table
    /// that is not in its way: tg lets some be moved onto one.
    /// </summary>
    public int LiftAt(int east, int north, ushort passes, bool cargo = false)
    {
        int top = 0;
        if (Carries)
            foreach (ref readonly WalkBox box in _boxes.AsSpan())
                if (Lifts(in box, (box.Passes & passes) != 0, cargo) && box.Top > top && box.Top < Full
                    && east > box.West - Foot && east < box.East + Foot && north > box.South - Foot && north < box.North + Foot)
                    top = box.Top;
        return top;
    }

    private static bool Lifts(in WalkBox box, bool passes, bool cargo)
        => !cargo ? !passes && (box.Kind & (BoxKind.Climbed | BoxKind.Low)) != 0
            : passes ? (box.Kind & BoxKind.Climbed) != 0 : (box.Kind & (BoxKind.Low | BoxKind.Things)) == BoxKind.Low;

    /// <summary>The tile with the parts of loose things that reach into it (<see cref="TryCut"/>).</summary>
    public WalkTile With(ReadOnlySpan<WalkBox> loose) => new([.. _boxes, .. loose], Open, Rise, Through);

    /// <summary>The part of a loose thing's box that is over a tile; false when none is.</summary>
    /// <param name="x">How far the middle of the thing is from the middle of the tile, east.</param>
    /// <param name="height">How high its feet are.</param>
    /// <param name="number">Its place among the loose things of the tile, from 0.</param>
    public static bool TryCut(in WalkBox box, int x, int y, int height, int number, out WalkBox part)
    {
        int west = Math.Max(x + box.West, -Half), south = Math.Max(y + box.South, -Half), east = Math.Min(x + box.East, Half), north = Math.Min(y + box.North, Half);
        int top = box.Top >= Full ? Full : Math.Min(height + box.Top, Full - 1); // (as high as a level is what carries nobody, not what stands so high)
        part = box with
        {
            West = (short)west, South = (short)south, East = (short)east, North = (short)north, Bottom = (short)Math.Min(height + box.Bottom, top), Top = (short)top, Thing = (byte)(Loose + number),
        };
        return west < east && south < north;
    }

    /// <summary>The tile once its doors are open.</summary>
    public WalkTile Opened() => new(Array.FindAll(_boxes, box => (box.Kind & BoxKind.Door) == 0), Open, Rise, Through);

    // How far from the middle of a body a foot is.
    private const int Foot = 16;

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

    public bool Equals(WalkTile other) => other != null && _hash == other._hash && Open == other.Open && Rise == other.Rise && Through == other.Through && _boxes.AsSpan().SequenceEqual(other._boxes);

    public override bool Equals(object obj) => Equals(obj as WalkTile);

    public override int GetHashCode() => _hash;
}
