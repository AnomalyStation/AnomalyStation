namespace Anomaly.Core.Motion;

// How a body collides (docs/ai/specs/real-3d-bodies.md): over the ground it is a circle, and in its way are the boxes of the tiles around it (WalkTile) and the circles of
// other bodies, as far as they are neither lower than its feet and a step nor higher than its head. The way of a tick is cut into pieces of at most half the radius; after
// each the body is pushed out of whatever it is deepest in, to the nearest point outside, and its feet go to what carries them there. Everything is on whole subunits, and a
// rounded push goes outward, so the server and a prediction agree bit for bit.
public static partial class MotionStep
{
    // Something near the way of a step that the middle of the body keeps a distance from: a box, or the middle of another body (a box without a size).
    private struct Obstacle
    {
        public int West, South, East, North;

        // How near the middle may come, and by how much more the body is to be away from it by the end of the step: it stands in it and is pushed out.
        public int Keep, Out;

        // From how high to how high over the floor of the body's level it is.
        public int Bottom, Top;

        // The id of a body (LadderBody.Id for a rail); 0 for a box.
        public long Body;

        // The id of the loose thing a box is a part of; 0 for what is fixed.
        public long Loose;

        public int TileX, TileY;
        public BoxKind Kind;
        public byte Thing;

        // For a flight of stairs, the direction it goes up in, and how high over the floor of the body's level its foot is (0, or a level more or less).
        public byte Rise;
        public int Lift;

        // Whether nothing answers a press against it: a flight, the level above.
        public bool Silent;

        public static Obstacle Of(in WalkBox box, int tileX, int tileY)
        {
            int cx = tileX * MotionMath.SubunitsPerTile, cy = tileY * MotionMath.SubunitsPerTile;
            return new Obstacle
            {
                West = cx + box.West, South = cy + box.South, East = cx + box.East, North = cy + box.North, Bottom = box.Bottom, Top = box.Top,
                TileX = tileX, TileY = tileY, Kind = box.Kind, Thing = box.Thing,
            };
        }

        // From the nearest point of it to a point.
        public readonly (long X, long Y) To(int x, int y) => (x - Math.Clamp(x, West, East), y - Math.Clamp(y, South, North));

        public readonly long Distance2(int x, int y)
        {
            (long dx, long dy) = To(x, y);
            return dx * dx + dy * dy;
        }

        // A flight beside a body is in its way as far as it is higher than its feet and about a step: one gets on it at its low end, or from another flight beside it.
        public void Lay(int height, int radius, int level)
        {
            int from = Math.Min(Half, (height - Lift) * MotionMath.SubunitsPerTile / level + radius + 1 - Half), cx = TileX * MotionMath.SubunitsPerTile, cy = TileY * MotionMath.SubunitsPerTile;
            (West, South, East, North) = Rise switch
            {
                MotionDir.North => (cx - Half, cy + from, cx + Half, cy + Half),
                MotionDir.South => (cx - Half, cy - Half, cx + Half, cy - from),
                MotionDir.East => (cx + from, cy - Half, cx + Half, cy + Half),
                _ => (cx - Half, cy - Half, cx - from, cy + Half),
            };
            (Bottom, Top) = (Lift, Lift + (from < Half ? level + StepUp : 0));
        }
    }

    private const int RoomForObstacles = 48, MostPushes = 8;

    // A body in the course of a step, with what is near its way.
    private ref partial struct Body
    {
        private readonly ICollisionView _view;
        private readonly ref readonly MotionParams _parameters;
        private readonly int _z, _radius, _level;
        private readonly bool _lying, _flies, _cargo;

        // How far the outline of a loose thing goes past the circle around its middle, to each side; how high a body or a thing is, and how high one who flies is under a ceiling: a
        // high creature stoops to pass something, but its picture stays below the ceiling.
        private readonly int _west, _south, _east, _north, _tall, _crown;
        private Span<Obstacle> _near;
        private int _count;

        // The flight of stairs it stands on, and whether there is one near.
        private Flight _on;
        private bool _flights;

        // Whether something near lifts who comes over it; how high what carries the feet is, which may still be on their way there; how high they were when the tick began.
        private bool _lifts;
        private int _carried, _from;

        // For one who flies: from where to where its feet may get in this step, by the floor under it and the ceiling over it.
        private int _lowest, _highest;

        /// <summary>Where its middle is, and how high its feet are over the floor of its level.</summary>
        public int X, Y, Height;

        /// <summary>Whether nothing carries it.</summary>
        public bool Air;

        public Body(scoped in MotionState state, in MotionParams parameters, ICollisionView view, int radius, Span<Obstacle> room)
        {
            (_view, _z, _radius, _level) = (view, state.Z, radius, view.LevelHeight);
            _parameters = ref parameters;
            (_lying, _flies, _cargo, _tall) = (state.Posture == Posture.Lying, Flies(in state, in parameters), parameters.Cargo.Id != 0, TallOf(in parameters, state.Posture == Posture.Lying));
            if (_cargo)
            {
                WalkBox box = parameters.Cargo.Box;
                (_west, _south, _east, _north) = (Math.Max(0, -box.West - radius), Math.Max(0, -box.South - radius), Math.Max(0, box.East - radius), Math.Max(0, box.North - radius));
                _tall = box.Top;
            }
            _crown = _lying || _cargo ? _tall : Math.Max(_tall, Math.Min(parameters.Tall, _level - HeadGap));
            _near = room;
            (X, Y) = (state.X, state.Y);
            _from = Height = Math.Clamp(state.Height, 0, _flies ? _level - 1 : int.MaxValue); // (below the floor: it was to fall through a hole, and tg held it; one who fell to where he weighs nothing is under it)
            if (parameters.NoClip)
                return;
            Air = !_flies && state.VelH != 0 && (Height > 0 || state.Height == 0 && _view.ShapeAt(state.TileX, state.TileY, _z).Open);
            Settle();
        }

        /// <summary>What is near its way (its room is on the stack, and past that on the heap).</summary>
        public readonly Span<Obstacle> Near => _near[.._count];

        /// <summary>How high it is under a ceiling, for one who flies.</summary>
        public readonly int Crown => _crown;

        /// <summary>How far its outline goes past the circle around its middle, at the most: no corner is farther.</summary>
        public readonly int Wide => Math.Max(_west, _east) + Math.Max(_south, _north);

        /// <summary>Whether it is on the slope of a flight of stairs.</summary>
        public readonly bool OnFlight => _on.Is;

        private readonly int Stood => _flies ? Height : Math.Max(Height, _carried);

        // How high it gets by a step on its way: from the floor nobody steps onto a box.
        private readonly int Step => Air || _flies || _cargo || Stood == 0 ? 0 : StepUp;

        /// <summary>Whether something is in its way by its height.</summary>
        public readonly bool Meets(in Obstacle one) => one.Top > Stood + Step && one.Bottom < Height + _tall;

        /// <summary>Widens what is in the way of a loose thing by its outline, so that its middle keeps the right distance.</summary>
        public readonly void Widen(ref Obstacle one)
        {
            if (_cargo)
                (one.West, one.South, one.East, one.North) = (one.West - _east, one.South - _north, one.East + _west, one.North + _south);
        }

        // How far the outline goes out in a direction.
        private readonly int Outward(byte dir) => dir switch { MotionDir.North => _north, MotionDir.South => _south, MotionDir.East => _east, _ => _west };

        /// <summary>
        /// Collects the boxes it may come to within <paramref name="furthest"/> of where it is; returns how long a piece of the way may be. <paramref name="rise"/>: how far one
        /// who flies wants up or down.
        /// </summary>
        public int Gather(int furthest, int rise)
        {
            int piece = Math.Max(1, _radius / 2), reach = furthest + furthest / 4 + 4 + _radius + Wide; // (round a corner the way is a little longer than the wish)
            int west = MotionMath.TileOf(X - reach), east = MotionMath.TileOf(X + reach), south = MotionMath.TileOf(Y - reach), north = MotionMath.TileOf(Y + reach);
            (int X, int Y) own = (MotionMath.TileOf(X), MotionMath.TileOf(Y));
            // One who flies gets to the level above or below through the tile it is in, and meets there what it can get to; its head may come to the level over that one. A floor
            // is a sheet: one is over it, under it or beside its edge.
            bool Leads(ref readonly Body body, int z) => body._parameters.NoClip ? body._view.IsLinkedBelow(z) : body._view.ShapeAt(own.X, own.Y, z).Through;
            int head = Height + _crown + Math.Max(rise, 0) + (_on.Is ? furthest * _level / MotionMath.SubunitsPerTile : 0), up = 0;
            while (_flies && up < 2 && head > (up + 1) * _level && Leads(in this, _z + up + 1))
                up++;
            bool down = _flies && Height + rise < 0 && Leads(in this, _z);
            (_lowest, _highest) = (down ? -_level : 0, up < 2 && head > (up + 1) * _level ? (up + 1) * _level - (_parameters.NoClip ? 1 : _crown) : 2 * _level);
            // Under a hole, in the air or on the flight that leads up through it, a body in the upper half of its level is held by the floor of the level above and by what
            // stands on it: nobody gets under a floor from there. In the lower half it ducks. Past the upper end of the flight that floor is where it goes to, and what is
            // there on its own level is under it.
            bool hole = !_flies && (Air || _on.Is) && _view.ShapeAt(own.X, own.Y, _z + 1).Open, above = hole && 2 * (Height + (Air ? 0 : furthest * _level / MotionMath.SubunitsPerTile)) > _level;
            _flights = _on.Is;
            for (int ty = south; ty <= north; ty++)
                for (int tx = west; tx <= east; tx++)
                {
                    if (_parameters.NoClip)
                    {
                        if (_view.IsOutsideMap(tx, ty, _z))
                        {
                            Obstacle edge = Obstacle.Of(in WalkTile.Wall.Boxes[0], tx, ty);
                            (edge.Keep, edge.Bottom, edge.Top) = (_radius, -_level, 3 * _level); // (on whatever level it comes to)
                            Add(edge, ref piece);
                        }
                        continue;
                    }
                    WalkTile tile = _view.ShapeAt(tx, ty, _z);
                    _lifts |= tile.Carries;
                    bool past = (hole || up > 0) && _on.Is && _on.IsBefore(tx, ty);
                    AddFlight(tile, tx, ty, 0, (tx, ty) == own, ref piece);
                    if (!past)
                        AddBoxes(tile, tx, ty, 0, (tx, ty) == own, reach, ref piece);
                    if (down)
                    {
                        if (!tile.Through)
                            AddSheet(tx, ty, 0, ref piece);
                        tile = _view.ShapeAt(tx, ty, _z - 1);
                        AddFlight(tile, tx, ty, -_level, (tx, ty) == own, ref piece);
                        AddBoxes(tile, tx, ty, -_level, (tx, ty) == own, reach, ref piece);
                    }
                    for (int over = 1; over <= up; over++)
                    {
                        tile = _view.ShapeAt(tx, ty, _z + over);
                        if (!tile.Through && !(past && over == 1))
                            AddSheet(tx, ty, over * _level, ref piece);
                        AddFlight(tile, tx, ty, over * _level, (tx, ty) == own, ref piece);
                        AddBoxes(tile, tx, ty, over * _level, (tx, ty) == own, reach, ref piece);
                    }
                    if (!above)
                        continue;
                    tile = _view.ShapeAt(tx, ty, _z + 1);
                    if (!tile.Open && !past)
                    {
                        Obstacle floor = Obstacle.Of(in WalkTile.Wall.Boxes[0], tx, ty);
                        (floor.Keep, floor.Bottom, floor.Top, floor.Silent) = (_radius, _level / 2 + _tall, _level + StepUp, true);
                        Add(floor, ref piece);
                    }
                    AddBoxes(tile, tx, ty, _level, (tx, ty) == own, reach, ref piece);
                }
            return piece;
        }

        // A flight of stairs beside the body's own tile.
        private void AddFlight(WalkTile tile, int tx, int ty, int lift, bool own, ref int piece)
        {
            if (tile.Rise == MotionDir.None)
                return;
            _flights = true;
            if (own)
                return;
            var flight = new Obstacle { TileX = tx, TileY = ty, Rise = tile.Rise, Lift = lift, Keep = _radius, Silent = true };
            flight.Lay(Height, _radius + Outward(tile.Rise), _level);
            Add(flight, ref piece);
        }

        // The floor of a tile at a height, for one who flies past its edge. On a flight of stairs it ducks under it in the lower half, as one who walks.
        private void AddSheet(int tx, int ty, int height, ref int piece)
        {
            Obstacle floor = Obstacle.Of(in WalkTile.Wall.Boxes[0], tx, ty);
            (floor.Keep, floor.Bottom, floor.Top, floor.Silent) = (_radius, height == _level && _on.Is ? _level / 2 + _tall : height, height, true);
            Add(floor, ref piece);
        }

        // The boxes of a tile, `lift` over the floor of the body's level: 0, or a level more or less for the tiles above and below.
        private void AddBoxes(WalkTile tile, int tx, int ty, int lift, bool own, int reach, ref int piece)
        {
            foreach (ref readonly WalkBox box in _cargo ? tile.All : tile.Boxes)
            {
                if (!Holds(in box, in _parameters, _lying) || own && (box.Kind & BoxKind.Shell) != 0
                    || _cargo && ((box.Kind & (BoxKind.GateNorthSouth | BoxKind.GateEastWest)) != 0 || (box.Kind & (BoxKind.Low | BoxKind.Things)) == BoxKind.Low))
                    continue;
                Obstacle one = Obstacle.Of(in box, tx, ty);
                if (box.Thing >= WalkTile.Loose)
                    one.Loose = _view.LooseAt(tx, ty, _z + lift / _level, box.Thing);
                if (_cargo && one.Loose != 0 && (one.Loose == _parameters.Cargo.Id || one.Loose == _parameters.Haul.By))
                    continue;
                if (one.Distance2(X, Y) > (long)reach * reach || _view.LetsThrough(tx, ty, _z + lift / _level, box.Thing))
                    continue;
                one.Keep = IsGate(in one) ? Math.Clamp(BesideGate(in box), 0, _radius) : _radius;
                one.Top = lift + (box.Top >= WalkTile.Full ? _level + (_flies ? 0 : StepUp) : box.Top); // (over a wall is the level above, and no step gets there)
                if (_flies)
                    (one.Bottom, one.Silent) = (lift + box.Bottom, lift != 0);
                else if (lift != 0)
                    (one.Bottom, one.Silent) = (_level / 2 + _tall, true);
                Add(one, ref piece);
            }
        }

        // How near to the frame of an open door a body gets: as near as the middle of the doorway is, less a hair. tg lets everybody through an open door, so one wider than the
        // opening gets through the middle of it.
        private static int BesideGate(in WalkBox frame)
            => ((frame.Kind & BoxKind.GateNorthSouth) != 0 ? Math.Max(frame.West, -frame.East) : Math.Max(frame.South, -frame.North)) - 4;

        /// <summary>
        /// Adds something. A box the body is already in does not push it: a door that shut on it, a crate pulled after it. It may leave it, or go along it, but not deeper;
        /// when its middle is inside, the box is not there for it (tg too lets one leave a dense tile freely). Beside one it came to from above it slides off, and out of
        /// another body it stands in: one who got up under it, a creature that had let it pass.
        /// </summary>
        public void Add(Obstacle one, ref int piece)
        {
            Widen(ref one);
            long distance2 = one.Distance2(X, Y);
            if (distance2 < (long)one.Keep * one.Keep && (!_flies || Meets(in one))) // (what one who flies is over or under stays as it is, for Rise)
            {
                var distance = (int)MathF.Sqrt(distance2);
                if (distance == 0 && _cargo && Air)
                {
                    CutTo(ref one);
                    (distance, one.Keep) = (1, 1 + SlideOff);
                }
                if (distance == 0 && (one.Body == 0 || _cargo))
                    return;
                one.Out = Air || one.Silent || one.Body != 0 && !_cargo ? Math.Min(one.Keep - distance, SlideOff) : 0;
                one.Keep = distance;
                if (Meets(in one))
                    piece = Math.Min(piece, one.Body == 0 ? distance + one.Out : Math.Max(distance, 4)); // (not past its middle, to be pushed out on the other side)
            }
            if (_count == _near.Length)
            {
                var more = new Obstacle[_count * 2];
                _near.CopyTo(more);
                _near = more;
            }
            _near[_count++] = one;
        }

        /// <summary>
        /// Takes the feet of one who flies up or down, as far as the ceiling, the floor and what is over or under it let it. At the edge of what stops it the body slides off it
        /// as fast as it presses, so it finds its way through a hole it is not quite under: that is added to the way (<paramref name="dx"/>, <paramref name="dy"/>).
        /// </summary>
        public void Rise(int way, ref int dx, ref int dy)
        {
            int to = Math.Clamp(Height + way, Math.Min(Height, _lowest), Math.Max(Height, _highest)), edge = -1;
            Span<Obstacle> near = Near;
            for (int i = 0; i < near.Length; i++)
            {
                if (near[i].Distance2(X, Y) >= (long)near[i].Keep * near[i].Keep)
                    continue;
                int stop = way > 0 ? near[i].Bottom - _tall : near[i].Top;
                if (way > 0 && stop >= Height)
                    stop = Math.Max(Height, stop + _tall - _crown);
                if (way > 0 ? stop >= Height && stop < to : stop <= Height && stop > to)
                    (to, edge) = (stop, i);
            }
            int pressed = Math.Abs(Height + way - to);
            Height = to;
            if (_flights)
            {
                Settle();
                LayFlights();
            }
            if (edge < 0)
                return;
            (long ox, long oy) = near[edge].To(X, Y);
            float distance = MathF.Sqrt(ox * ox + oy * oy);
            if (distance == 0f)
                return; // (its middle is over or under it)
            float slide = MathF.Min(pressed, near[edge].Keep - distance) / distance;
            dx += AwayFromZero(ox * slide);
            dy += AwayFromZero(oy * slide);
        }

        private readonly void LayFlights()
        {
            foreach (ref Obstacle one in Near)
                if (one.Rise != MotionDir.None)
                {
                    one.Lay(Height, _radius + Outward(one.Rise), _level);
                    Widen(ref one);
                }
        }

        /// <summary>What pushes the body out does so evenly over the pieces of the way: one who leaves as fast himself is not pushed.</summary>
        public readonly void Ease(int piece, int pieces)
        {
            foreach (ref Obstacle one in Near)
                if (one.Out != 0)
                    one.Keep += one.Out * piece / pieces - one.Out * (piece - 1) / pieces;
        }

        /// <summary>
        /// Takes one piece of the way. False when nothing near lets it (a gap between two bodies): the body stays. <paramref name="stopped"/> gets the boxes that pushed it.
        /// </summary>
        public bool Go(int dx, int dy, Span<int> stopped, out int stops)
        {
            stops = 0;
            Span<Obstacle> near = Near;
            int nx = X + dx, ny = Y + dy;
            bool inBody = false, free = false;
            for (int push = 0; push < MostPushes; push++)
            {
                int deepest = -1;
                float depth = 0f;
                for (int i = 0; i < near.Length; i++)
                {
                    if (!Meets(in near[i]))
                        continue;
                    long distance2 = near[i].Distance2(nx, ny), keep = near[i].Keep;
                    if (distance2 >= keep * keep)
                        continue;
                    float deep = keep - MathF.Sqrt(distance2);
                    if (deep > depth)
                        (deepest, depth) = (i, deep);
                }
                if (deepest < 0)
                {
                    free = true;
                    break;
                }
                ref readonly Obstacle one = ref near[deepest];
                if (one.Body != 0)
                    inBody |= one.Distance2(X, Y) < (long)one.Keep * one.Keep;
                else if (stops < stopped.Length && stopped[..stops].IndexOf(deepest) < 0)
                    stopped[stops++] = deepest;
                PushOut(in one, X, Y, dx, dy, ref nx, ref ny);
            }
            // Between a body it already stood in and something else it goes as far out as that lets it.
            if (!free && !inBody)
                return false;
            if (!free)
                foreach (ref readonly Obstacle one in near)
                    if (one.Body == 0 && Meets(in one) && one.Distance2(nx, ny) < (long)one.Keep * one.Keep)
                        return false;
            (X, Y) = (nx, ny);
            if (_flies ? _flights : Height > 0 || _flights || _lifts)
            {
                Settle();
                if (_flights)
                    LayFlights();
            }
            return true;
        }
    }

    /// <summary>Whether a box is in the way of a body with these parameters that comes to it at its height.</summary>
    public static bool Holds(in WalkBox box, in MotionParams parameters, bool lying)
        => (box.Passes & parameters.Passes) == 0 && !((box.Kind & BoxKind.Flaps) != 0 && (lying || parameters.PassesFlaps));

    // Moves (nx, ny), reached from (x, y) by (dx, dy), to the nearest point outside.
    private static void PushOut(in Obstacle one, int x, int y, int dx, int dy, ref int nx, ref int ny)
    {
        (long ox, long oy) = one.To(nx, ny);
        int qx = nx - (int)ox, qy = ny - (int)oy;
        if (ox == 0 && oy == 0)
        {
            // It got to the middle of a thin box or onto the middle of a body: back to the side it came from.
            (ox, oy) = one.To(x, y);
            if (ox == 0 && oy == 0)
                (ox, oy) = dx != 0 || dy != 0 ? (-dx, -dy) : (0, 1);
            else
                (qx, qy) = (ox == 0 ? nx : x - (int)ox, oy == 0 ? ny : y - (int)oy);
        }
        float length = MathF.Sqrt(ox * ox + oy * oy);
        int px = AwayFromZero(ox * one.Keep / length), py = AwayFromZero(oy * one.Keep / length); // (whole products: straight from the side it is Keep exactly)
        // (a hair short by rounding: a step outward)
        for (int guard = 0; guard < 4 && (long)px * px + (long)py * py < (long)one.Keep * one.Keep; guard++)
        {
            px += Math.Sign(px);
            py += Math.Sign(py);
        }
        (nx, ny) = (qx + px, qy + py);
    }

    private static int AwayFromZero(float v) => v >= 0f ? (int)MathF.Ceiling(v) : -(int)MathF.Ceiling(-v);

    // The boxes among those that stopped the body which it still touches and wants to go through: they lie within 45 degrees of its wish. Two at the most: an exact
    // diagonal into a corner presses both sides, as tg's diagonal step bumps into both. One of two boxes of a thing counts.
    private static int Pressed(int x, int y, ReadOnlySpan<Obstacle> near, Span<int> stopped, int wishX, int wishY)
    {
        int count = 0;
        foreach (int i in stopped)
        {
            ref readonly Obstacle one = ref near[i];
            (long ox, long oy) = one.To(x, y);
            long distance2 = ox * ox + oy * oy, toward = -(ox * wishX + oy * wishY), touch = one.Keep + 2;
            if (one.Silent || distance2 == 0 || distance2 >= touch * touch || toward <= 0 || 2 * toward * toward < distance2 * ((long)wishX * wishX + (long)wishY * wishY))
                continue;
            bool known = false;
            foreach (int j in stopped[..count])
                known |= one.Loose != 0 ? near[j].Loose == one.Loose : near[j].TileX == one.TileX && near[j].TileY == one.TileY && near[j].Thing == one.Thing;
            if (!known)
                stopped[count++] = i;
        }
        return Math.Min(count, 2);
    }

    // The side of the body a box is on.
    private static byte DirTo(in Obstacle one, int x, int y, int wishX, int wishY)
    {
        (long ox, long oy) = one.To(x, y);
        bool eastWest = Math.Abs(ox) != Math.Abs(oy) ? Math.Abs(ox) > Math.Abs(oy) : Math.Abs(wishX) > Math.Abs(wishY);
        return eastWest ? ox < 0 ? MotionDir.East : MotionDir.West : oy < 0 ? MotionDir.North : MotionDir.South;
    }

    /// <summary>
    /// Whether a body gets straight from one point to another with its feet at one height: nothing stands within its radius of the line. A box it is already in at the start
    /// does not count, as in a step, nor does the tile <paramref name="but"/> (the one it goes to). Its feet may rise by <paramref name="rise"/> on the way; with a
    /// <paramref name="height"/> below 0 it comes up through the floor, which must be open for it.
    /// </summary>
    public static bool IsFree(ICollisionView view, int x0, int y0, int x1, int y1, int z, in MotionParams parameters, (int X, int Y)? but = null, int height = 0, int rise = 0)
    {
        int radius = Math.Max(1, RadiusSubunits(parameters.Radius)), step = height > 0 ? StepUp : 0;
        for (int ty = MotionMath.TileOf(Math.Min(y0, y1) - radius); ty <= MotionMath.TileOf(Math.Max(y0, y1) + radius); ty++)
            for (int tx = MotionMath.TileOf(Math.Min(x0, x1) - radius); tx <= MotionMath.TileOf(Math.Max(x0, x1) + radius); tx++)
            {
                Obstacle whole = Obstacle.Of(in WalkTile.Wall.Boxes[0], tx, ty);
                if ((tx, ty) == but || Distance2(in whole, x0, y0, x1, y1) >= (double)radius * radius)
                    continue;
                WalkTile tile = view.ShapeAt(tx, ty, z);
                if (height < 0 && !tile.Through)
                    return false;
                bool own = tx == MotionMath.TileOf(x0) && ty == MotionMath.TileOf(y0);
                if (tile.Rise != MotionDir.None && !own)
                {
                    var flight = new Obstacle { TileX = tx, TileY = ty, Rise = tile.Rise };
                    flight.Lay(height, radius, view.LevelHeight);
                    if (flight.Top > 0 && Distance2(in flight, x0, y0, x1, y1) < (double)radius * radius)
                        return false;
                }
                foreach (ref readonly WalkBox box in tile.Boxes)
                {
                    Obstacle one = Obstacle.Of(in box, tx, ty);
                    if (Holds(in box, in parameters, lying: false) && (box.Top >= WalkTile.Full || box.Top > height + step) && box.Bottom < height + rise + TallOf(in parameters, lying: false)
                        && Distance2(in one, x0, y0, x1, y1) < (radius - 1.0) * (radius - 1.0) && one.Distance2(x0, y0) >= (long)(radius - 1) * (radius - 1)
                        && !((box.Kind & BoxKind.Shell) != 0 && own) && !view.LetsThrough(tx, ty, z, box.Thing))
                        return false;
                }
            }
        return true;
    }

    /// <summary>
    /// The same for a body that flies, which may get higher or lower on the way, and to another level: past the boxes of every level it is in, and through openings as wide
    /// as itself.
    /// </summary>
    public static bool IsFree(ICollisionView view, int x0, int y0, int z0, int height0, int x1, int y1, int z1, int height1, in MotionParams parameters, (int X, int Y)? but = null)
    {
        int level = view.LevelHeight, rise = (z1 - z0) * level + height1 - height0, pieces = 1 + Math.Abs(rise) / StepUp;
        for (int i = 0; i < pieces; i++)
        {
            int from = height0 + rise * i / pieces, to = height0 + rise * (i + 1) / pieces, low = Math.Min(from, to), high = Math.Max(from, to);
            for (int up = (int)Math.Floor(low / (double)level); up * level < high + TallOf(in parameters, lying: false); up++)
                if (!IsFree(view, x0 + (x1 - x0) * i / pieces, y0 + (y1 - y0) * i / pieces, x0 + (x1 - x0) * (i + 1) / pieces, y0 + (y1 - y0) * (i + 1) / pieces, z0 + up,
                        in parameters, z0 + up == z1 ? but : null, low - up * level, high - low))
                    return false;
        }
        return true;
    }

    // The squared distance between a box and the line from one point to another.
    private static double Distance2(in Obstacle box, double x0, double y0, double x1, double y1)
    {
        double wx = x1 - x0, wy = y1 - y0, enter = 0, leave = 1;
        bool Cut(double from, double way, double low, double high)
        {
            if (way == 0)
                return from >= low && from <= high;
            double a = (low - from) / way, b = (high - from) / way;
            (enter, leave) = (Math.Max(enter, Math.Min(a, b)), Math.Min(leave, Math.Max(a, b)));
            return enter <= leave;
        }
        if (Cut(x0, wx, box.West, box.East) && Cut(y0, wy, box.South, box.North))
            return 0;
        double nearest = Math.Min(box.Distance2((int)x0, (int)y0), box.Distance2((int)x1, (int)y1)), length2 = wx * wx + wy * wy;
        if (length2 > 0)
            for (int corner = 0; corner < 4; corner++)
            {
                double px = (corner & 1) == 0 ? box.West : box.East, py = (corner & 2) == 0 ? box.South : box.North;
                double t = Math.Clamp(((px - x0) * wx + (py - y0) * wy) / length2, 0, 1), dx = x0 + wx * t - px, dy = y0 + wy * t - py;
                nearest = Math.Min(nearest, dx * dx + dy * dy);
            }
        return nearest;
    }
}
