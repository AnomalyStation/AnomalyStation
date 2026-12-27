namespace Anomaly.Client.Shared;

/// <summary>
/// Whether the viewer sees the speaker of an overhead line, and the pointer and the point of tg's point arrow. Both are drawn over everything, so
/// nothing else hides them behind a wall. tg hangs them on an atom (an image on the speaker, an object on the pointer's tile), and BYOND draws
/// neither while that atom is out of view. An answer is kept for a while, so a line over a head costs a few <see cref="SightLine"/>s
/// <see cref="LooksPerSecond"/> times a second.
/// </summary>
public sealed class OverheadSight
{
    /// <summary>How many times a second a speaker or an arrow is looked for while its line or itself is up. A new one is looked for at once.</summary>
    public const double LooksPerSecond = 4;

    private const double Again = 1 / LooksPerSecond;

    // Those who start together (a crowd) are looked for again in this many turns, not all in one frame.
    private const int Turns = 8;

    // Where a body is looked for: its middle and head, in levels over its floor, and as far to its sides as it is wide, in tiles.
    private const double Middle = 0.5, Head = 0.85, Side = 0.3;

    // A body up the stairs may show no more than its legs under the deck above, so it is looked for low down too.
    private const double Low = 0.1, Lifted = 0.05;

    private static double EyeOver => TileSpace.EyeHeight / TileSpace.LevelHeight;

    private const int KeptAtMost = 128;

    private readonly ISightCells _cells;
    private readonly Dictionary<long, (bool Seen, double At, double Until)> _known = new();
    private readonly List<long> _old = new();
    private SightPoint _eye, _camera;
    private SightPoint? _floorEye;
    private double _reach = double.PositiveInfinity;

    public OverheadSight(ISightCells cells) => _cells = cells ?? throw new ArgumentNullException(nameof(cells));

    /// <summary>
    /// Whether the view covers a cell (the static of a camera eye where no camera sees); null: none. It hides the arrow drawn there, not speech: in tg
    /// the camera static (CAMERA_STATIC_PLANE) lies over POINT_PLANE and under RUNECHAT_PLANE.
    /// </summary>
    public Func<int, int, int, bool> Covered { get; set; }

    /// <summary>
    /// The level whose speakers are all in sight, behind walls too: the station AI's eye's, as tg shows the AI every mob there
    /// (<see cref="ObserverVision.AiSpeechLevel"/>); 0: none.
    /// </summary>
    public int AiLevel { get; set; }

    /// <summary>The lines looked along so far.</summary>
    public long Lines { get; private set; }

    /// <summary>
    /// Where the viewer looks from this frame: the camera, or the own mob's eye while the third person shows only what the mob sees. The view
    /// ends <paramref name="reach"/> tiles from the camera (the distance fog, the draw distance). A mob on the stairs is between two decks and the
    /// third person shows it both: <paramref name="floorEye"/> is its eye without the stairs' height, and what either eye sees is seen.
    /// </summary>
    public void LookFrom(in SightPoint eye, in SightPoint camera, double reach, SightPoint? floorEye = null)
        => (_eye, _camera, _reach, _floorEye) = (eye, camera, reach, floorEye);

    /// <summary>
    /// Whether the speaker <paramref name="id"/> is in sight, its feet at <paramref name="feet"/> as it is drawn (up the stairs' flight, not at its
    /// level's floor). <paramref name="since"/>: when its newest line appeared, for which no older answer will do.
    /// </summary>
    public bool SeesBody(long id, in SightPoint feet, double now, double since = double.NegativeInfinity)
    {
        if (AiLevel != 0 && (int)Math.Floor(feet.Level + Lifted) == AiLevel)
            return _camera.DistanceTo(feet) <= _reach;
        if (!Kept(id, now, since, out bool seen))
            Keep(id, seen = Body(feet), now, since);
        return seen;
    }

    /// <summary>
    /// Whether both ends of the arrow <paramref name="id"/> are in sight: the pointer's place <paramref name="pointer"/> (its feet, as drawn) and the
    /// side of the point <paramref name="aim"/> that the pointer sees.
    /// </summary>
    public bool SeesArrow(long id, in SightPoint pointer, in SightPoint aim, double now)
    {
        if (!Kept(id, now, double.NegativeInfinity, out bool seen))
            Keep(id, seen = Uncovered(SightLine.InFrontOf(_cells, aim, Over(pointer, EyeOver))) && Body(pointer), now, double.NegativeInfinity);
        return seen;
    }

    private bool Uncovered(in SightPoint point)
    {
        (int x, int y, int z) = point.Cell;
        return Covered?.Invoke(x, y, z) != true && Spot(point);
    }

    private bool Body(SightPoint feet)
    {
        SightPoint middle = Over(feet, Middle);
        if (Spot(middle) || Spot(Over(feet, Head)))
            return true;
        if (feet.Level - Math.Floor(feet.Level + Lifted) > Lifted && Spot(Over(feet, Low)))
            return true;
        double wayX = feet.X - _eye.X, wayY = feet.Y - _eye.Y, way = Math.Sqrt(wayX * wayX + wayY * wayY);
        if (way < 1e-6)
            return false;
        double acrossX = -wayY / way * Side, acrossY = wayX / way * Side;
        (int, int, int) own = middle.Cell;
        return Beside(acrossX, acrossY) || Beside(-acrossX, -acrossY);

        // (a side that reaches into the wall beside the body is not looked for: it would be seen from the other side of that wall)
        bool Beside(double dx, double dy)
        {
            var side = new SightPoint(feet.X + dx, feet.Y + dy, middle.Level);
            (int cx, int cy, int cz) = side.Cell;
            return ((cx, cy, cz) == own || !_cells.IsOpaque(cx, cy, cz)) && Spot(side);
        }
    }

    private static SightPoint Over(in SightPoint feet, double levels) => feet with { Level = feet.Level + levels };

    private bool Spot(in SightPoint at)
    {
        if (_camera.DistanceTo(at) > _reach)
            return false;
        Lines++;
        if (SightLine.Clear(_cells, _eye, at))
            return true;
        if (_floorEye is not { } floorEye)
            return false;
        Lines++;
        return SightLine.Clear(_cells, floorEye, at);
    }

    private bool Kept(long id, double now, double since, out bool seen)
    {
        bool known = _known.TryGetValue(id, out (bool Seen, double At, double Until) had) && now >= had.At && now < had.Until && had.At >= since;
        seen = known && had.Seen;
        return known;
    }

    private void Keep(long id, bool seen, double now, double since)
    {
        if (_known.Count >= KeptAtMost)
        {
            _old.Clear();
            foreach ((long old, (bool _, double _, double until)) in _known)
                if (now >= until)
                    _old.Add(old);
            foreach (long old in _old)
                _known.Remove(old);
        }
        bool followed = _known.TryGetValue(id, out (bool Seen, double At, double Until) had) && had.At >= since && now >= had.At && now - had.At < 2 * Again;
        _known[id] = (seen, now, now + (followed ? Again : Again * (1 + (id & (Turns - 1))) / Turns));
    }
}
