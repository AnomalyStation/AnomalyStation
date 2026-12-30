namespace Anomaly.Core.Motion;

// How high a body is (docs/ai/specs/real-3d-bodies.md, part B). Its feet are on the floor of its level, on a flight of stairs or on top of a box, or it falls. The floor of
// its level always carries it here: that a tile has none is a change of level, which tg makes on the server and ChangeLevel foretells on a client. One who flies is at any
// height, and gets to another level within its step (Body.Rise in MotionStep.Boxes.cs).
public static partial class MotionStep
{
    /// <summary>What a tick of falling adds to the speed down: 9.8 m/s2, in velocity units (<see cref="MotionMath.VelocityPerTile"/>).</summary>
    public const int Gravity = 803;

    /// <summary>How high a body steps up without a climb: 0.36 m, in subunits.</summary>
    public const int StepUp = 46;

    /// <summary>How deep it goes down without leaving the ground: 0.56 m, off a bed.</summary>
    public const int StepDown = 72;

    // How far a tick takes the feet up or down to what carries them: onto a bed in 0.2 s (tg's ELEVATE_TIME). On a flight of stairs they are at once.
    private const int Pace = 18;

    /// <summary>How high a person is: 1.5 m with the hair, in subunits. Every body has its own height (<see cref="MotionParams.Tall"/>).</summary>
    public const int BodyHeight = 192;

    /// <summary>How high a body is at the most where it moves itself: 1.8 m, in subunits. A higher one stoops: a dragon and an exosuit pass a door and a room of 2 m.</summary>
    public const int StoopHeight = 230;

    /// <summary>How far under a ceiling the top of a body ends that shrank to fit there: 0.1 m, in subunits.</summary>
    public const int HeadGap = 13;

    /// <summary>The least height to which one who stands on something is pressed under a ceiling: 0.2 m, in subunits.</summary>
    public const int LeastRoom = 26;

    /// <summary>How high a body is in its own movement. One who lies is low and as wide as it was, whichever way it lies: a person 0.5 m.</summary>
    public static int TallOf(in MotionParams parameters, bool lying) => lying ? Math.Max(1, parameters.Tall / 3) : Math.Min((int)parameters.Tall, StoopHeight);

    /// <summary>
    /// How high a body is where it is, all in subunits: <paramref name="tall"/> under an open sky. Where the ceiling is too low for it a high creature shrinks evenly, and its picture
    /// with it, to a little less than a level at the least; it grows again where there is room. Whether it stands or lies makes no difference. The lowest ceiling over the tiles it is over
    /// counts, walls left out: no part of it is in one. On a flight of stairs it is as small as on the floors at the two ends.
    /// </summary>
    public static int SizeAt(ICollisionView view, int x, int y, int z, int height, int radius, int tall)
    {
        int level = view.LevelHeight, least = Math.Min(tall, level - HeadGap);
        if (least == tall || height + tall <= level)
            return tall;
        (int X, int Y) own = (MotionMath.TileOf(x), MotionMath.TileOf(y));
        int room = RoomOver(view, own.X, own.Y, z, height, tall);
        byte rise = view.ShapeAt(own.X, own.Y, z).Rise;
        if (rise != MotionDir.None)
        {
            (int X, int Y) upper = TileFaces.Neighbour(own.X, own.Y, rise), lower = (2 * own.X - upper.X, 2 * own.Y - upper.Y);
            room = Math.Min(room, Math.Min(RoomOver(view, lower.X, lower.Y, z, 0, tall), RoomOver(view, upper.X, upper.Y, z + 1, 0, tall)));
        }
        else
            for (int ty = MotionMath.TileOf(y - radius); ty <= MotionMath.TileOf(y + radius); ty++)
                for (int tx = MotionMath.TileOf(x - radius); tx <= MotionMath.TileOf(x + radius); tx++)
                    if ((tx, ty) != own && Obstacle.Of(in WalkTile.Wall.Boxes[0], tx, ty).Distance2(x, y) < (long)radius * radius && !IsFilled(view.ShapeAt(tx, ty, z)))
                        room = Math.Min(room, RoomOver(view, tx, ty, z, height, tall));
        return room < tall ? Math.Max(least, room - HeadGap) : tall;
    }

    // Whether a wall or something like it leaves no room on a tile.
    private static bool IsFilled(WalkTile tile)
    {
        const int nearly = Half - 16;
        foreach (ref readonly WalkBox box in tile.Boxes)
            if (box is { West: <= -nearly, South: <= -nearly, East: >= nearly, North: >= nearly, Bottom: <= StepUp, Top: >= StoopHeight })
                return true;
        return false;
    }

    // How far over a body's feet the ceiling over a tile is, through the openings in the floors between; `tall` when it is no lower than that.
    private static int RoomOver(ICollisionView view, int tx, int ty, int z, int height, int tall)
    {
        int level = view.LevelHeight;
        for (int up = 1; up * level - height < tall; up++)
            if (view.IsCovered(tx, ty, z + up - 1))
                return up * level - height;
        return tall;
    }

    /// <summary>
    /// A body as it is where it is: as small as it has to be there (<see cref="SizeAt"/>), and one who stands so high on a table that it still does not fit is pressed between the
    /// table and the ceiling, as it is drawn. <paramref name="size"/>: its height without that.
    /// </summary>
    public static CapsuleObstacle Fitted(ICollisionView view, in CapsuleObstacle body, int z, out int size)
    {
        size = body.Tall;
        if (body.Height + size <= view.LevelHeight)
            return body;
        size = SizeAt(view, body.X, body.Y, z, body.Height, RadiusSubunits(body.Radius), size);
        int room = RoomOver(view, MotionMath.TileOf(body.X), MotionMath.TileOf(body.Y), z, body.Height, size);
        return body with { Radius = size == body.Tall ? body.Radius : MotionMath.ToTiles(RadiusSubunits(body.Radius) * size / body.Tall), Tall = Math.Min(size, Math.Max(room, LeastRoom)) };
    }

    // The half width of a body where it is: one that shrank there is as much narrower.
    private static int RadiusAt(ICollisionView view, in MotionState state, in MotionParams parameters)
    {
        int radius = RadiusSubunits(parameters.Radius), tall = parameters.Tall;
        int size = parameters.NoClip ? tall : SizeAt(view, state.X, state.Y, state.Z, state.Height, radius, tall);
        return Math.Max(1, size == tall ? radius : radius * size / tall);
    }

    // How far one who flies goes up or down before it is looked at what is beside it.
    private const int LongestRise = 64;

    // How much farther out a tick moves a body that came beside a box from above, or that stands in another body.
    private const int SlideOff = 16;

    // A flight of stairs: it fills its tile, from the floor to the level above. Rise: the direction it goes up in, none when there is no flight. Lift: how high its foot is.
    private readonly record struct Flight(int X, int Y, byte Rise, int Lift = 0)
    {
        public bool Is => Rise != MotionDir.None;

        // Whether a point is between its sides: on it, before it or past its top.
        public bool Holds(int x, int y) => Rise is MotionDir.North or MotionDir.South ? MotionMath.TileOf(x) == X : MotionMath.TileOf(y) == Y;

        // Whether a tile lies past its upper end.
        public bool IsBefore(int x, int y) => Rise switch { MotionDir.North => y > Y, MotionDir.South => y < Y, MotionDir.East => x > X, _ => x < X };

        // How high it is at such a point: before it as the floor, past its top as the level above.
        public int HeightAt(int x, int y, int level)
        {
            int dx = x - X * MotionMath.SubunitsPerTile, dy = y - Y * MotionMath.SubunitsPerTile;
            int along = Half + Rise switch { MotionDir.North => dy, MotionDir.South => -dy, MotionDir.East => dx, _ => -dx };
            return Lift + Math.Clamp(along, 0, MotionMath.SubunitsPerTile) * level / MotionMath.SubunitsPerTile;
        }
    }

    private ref partial struct Body
    {
        // The feet after a piece of the way: on what carries them there, unless that is too far below: the body has left the ground then. Only stairs carry one who flies.
        private void Settle()
        {
            if (Air)
                return;
            int tx = MotionMath.TileOf(X), ty = MotionMath.TileOf(Y), lift = 0;
            WalkTile tile = _view.ShapeAt(tx, ty, _z);
            if (_lowest < 0 && tile.Through) // (on its way down)
                (tile, lift) = (_view.ShapeAt(tx, ty, _z - 1), -_level);
            var flight = new Flight(tx, ty, tile.Rise, tile.Rise != MotionDir.None ? lift : 0);
            bool along = flight.Is ? flight == _on : _on.Is && _on.Holds(X, Y); // it goes on along its flight, or off the end of it
            if (along)
                flight = _on;
            int slope = flight.Is ? flight.HeightAt(X, Y, _level) : 0;
            if (_flies)
            {
                if (flight.Is)
                    Height = Math.Max(Height, slope);
                _on = flight.Is && Height == slope ? flight : default;
                return;
            }
            int carried = Math.Max(slope, Math.Max(LiftAt(tile, X, Y, in _parameters), TopAt(_view, X, Y, _z, _radius, Stood + Step, in _parameters, _lying)));
            if (carried < Height - StepDown && !along)
            {
                (Air, _on, _carried) = (true, default, 0);
                return;
            }
            _on = flight.Is && carried == slope ? flight : default;
            _carried = carried;
            Height = _on.Is ? _from = carried : Math.Clamp(carried, _from - Pace, _from + Pace);
        }

        // A tick of falling, down to what is under the feet. Where the floor is missing it goes on below it: the body falls to the level below (ChangeLevel).
        public readonly void Fall(ref MotionState state)
        {
            int carried = Under(_view, X, Y, _z, Height, _radius, in _parameters, _lying);
            state.VelH -= Gravity;
            state.Height = Height + (state.VelH >> 8);
            if (state.Height <= carried && (carried > 0 || !_view.ShapeAt(MotionMath.TileOf(X), MotionMath.TileOf(Y), _z).Open))
                (state.Height, state.VelH) = (carried, 0);
        }
    }

    // How high what is right under a body in the air is, no higher than its feet are. (Over a bed, but lower than its top: it stands there, and the next tick takes it up.)
    private static int Under(ICollisionView view, int x, int y, int z, int height, int radius, in MotionParams parameters, bool lying)
        => Math.Max(Math.Max(SlopeAt(view, x, y, z), TopAt(view, x, y, z, radius, height, in parameters, lying)),
            Math.Min(height, LiftAt(view.ShapeAt(MotionMath.TileOf(x), MotionMath.TileOf(y), z), x, y, in parameters)));

    /// <summary>Whether nothing is under a loose thing that is over the floor and does not fall: what held it up is gone.</summary>
    public static bool Hangs(ICollisionView view, in MotionState state, in MotionParams parameters)
        => state.Height > 0 && state.VelH == 0 && state.Height > Under(view, state.X, state.Y, state.Z, state.Height, Math.Max(1, RadiusSubunits(parameters.Radius)), in parameters, lying: false);

    // The highest top under any part of a body that is no higher than `limit`; 0, the floor, when there is none. What is as high as a level carries nobody.
    private static int TopAt(ICollisionView view, int x, int y, int z, int radius, int limit, in MotionParams parameters, bool lying, BoxKind kind = BoxKind.None)
    {
        int top = 0;
        if (limit <= 0)
            return top;
        for (int ty = MotionMath.TileOf(y - radius); ty <= MotionMath.TileOf(y + radius); ty++)
            for (int tx = MotionMath.TileOf(x - radius); tx <= MotionMath.TileOf(x + radius); tx++)
                foreach (ref readonly WalkBox box in view.ShapeAt(tx, ty, z).Boxes)
                    if (box.Top > top && box.Top <= limit && box.Top < WalkTile.Full && (box.Kind & kind) == kind && Holds(in box, in parameters, lying)
                        && Obstacle.Of(in box, tx, ty).Distance2(x, y) < (long)radius * radius && !view.LetsThrough(tx, ty, z, box.Thing)
                        && (parameters.Cargo.Id == 0 || box.Thing < WalkTile.Loose || kind == BoxKind.None && view.LooseAt(tx, ty, z, box.Thing) != parameters.Cargo.Id))
                        top = box.Top;
        return top;
    }

    // How high what is under the middle of a body lifts it (WalkTile.LiftAt).
    private static int LiftAt(WalkTile tile, int x, int y, in MotionParams parameters)
        => tile.LiftAt(x - MotionMath.TileOf(x) * MotionMath.SubunitsPerTile, y - MotionMath.TileOf(y) * MotionMath.SubunitsPerTile, parameters.Passes, parameters.Cargo.Id != 0);

    /// <summary>
    /// How high a body stands at a point it is put to and did not walk to: on the flight of stairs there, on top of what one climbs (<see cref="BoxKind.Climbed"/>) or of a
    /// bed (<see cref="BoxKind.Low"/>), else on the floor. One who goes through things is on the floor. A loose thing stands on a table, but not on another loose one that it
    /// shares its tile with.
    /// </summary>
    public static int RestHeight(ICollisionView view, int x, int y, int z, in MotionParams parameters, bool lying = false)
    {
        if (parameters.NoClip)
            return 0;
        int top = TopAt(view, x, y, z, Math.Max(1, RadiusSubunits(parameters.Radius)), int.MaxValue, in parameters, lying, BoxKind.Climbed);
        return Math.Max(SlopeAt(view, x, y, z), Math.Max(top, LiftAt(view.ShapeAt(MotionMath.TileOf(x), MotionMath.TileOf(y), z), x, y, in parameters)));
    }

    /// <summary>How high a body off the floor gets by walking on: a step over what carries it. In the air no higher than its feet are.</summary>
    public static int OverTop(ICollisionView view, in MotionState state, in MotionParams parameters)
        => state.VelH != 0 ? state.Height : StepUp + Math.Max(state.Height, Math.Max(LiftAt(view.ShapeAt(state.TileX, state.TileY, state.Z), state.X, state.Y, in parameters),
            TopAt(view, state.X, state.Y, state.Z, Math.Max(1, RadiusSubunits(parameters.Radius)), state.Height + StepUp, in parameters, state.Posture == Posture.Lying)));

    /// <summary>
    /// The change of level a step brings to one who walks or falls: up over the top of a flight of stairs, down through a hole. On the server tg makes it (its stairs' <c>stair_ascend</c>, its
    /// <c>zFall</c>) and the body follows its mob (<see cref="Displace(ref MotionState, int, int, int, ushort, ICollisionView, in MotionParams, int, bool)"/>); a client foretells it by this. Both
    /// go by where the step ended, so they agree.
    /// </summary>
    /// <param name="first">The place of the step's first event in <paramref name="events"/>.</param>
    public static void ChangeLevel(ref MotionState state, MotionEvents events, int first, in MotionParams parameters, ICollisionView view)
    {
        if (events.Flies)
            return; // (it got to its level within the step)
        for (int i = first; i < events.Count; i++)
        {
            MotionEvent e = events[i];
            if (e.Kind != MotionEventKind.Crossed)
                continue;
            bool up = view.ShapeAt(e.FromX, e.FromY, state.Z).Rise == e.Dir && view.ShapeAt(e.FromX, e.FromY, state.Z + 1).Open;
            if (!up && !(state.VelH == 0 && view.ShapeAt(e.ToX, e.ToY, state.Z).Open))
                continue;
            ToLevel(ref state, e.ToX, e.ToY, up ? 1 : -1, view);
            return;
        }
        if (state.Height <= 0 && state.VelH < 0 && view.ShapeAt(state.TileX, state.TileY, state.Z).Open)
            ToLevel(ref state, state.TileX, state.TileY, -1, view);
    }

    // A level up or down, onto a tile: where the body is over the ground, and how high in the world, stay as they are (tg's mob is on that tile, so its middle is over it).
    // Whose feet come to the upper end of a flight walks down it.
    private static void ToLevel(ref MotionState state, int x, int y, int way, ICollisionView view)
    {
        int level = view.LevelHeight;
        (int cx, int cy) = (x * MotionMath.SubunitsPerTile, y * MotionMath.SubunitsPerTile);
        state.X = Math.Clamp(state.X, cx - Half, cx + Half - 1);
        state.Y = Math.Clamp(state.Y, cy - Half, cy + Half - 1);
        state.Z += way;
        state.Height = way > 0 ? Math.Max(0, state.Height - level) : state.Height + level;
        state.Slide = default;
        int slope = way < 0 && state.VelH == 0 ? SlopeAt(view, state.X, state.Y, state.Z) : 0;
        if (4 * slope >= 3 * level && state.Height <= level)
            state.Height = slope;
    }

    // How high the flight of stairs under a point is; 0 without one.
    private static int SlopeAt(ICollisionView view, int x, int y, int z)
    {
        int tx = MotionMath.TileOf(x), ty = MotionMath.TileOf(y);
        byte rise = view.ShapeAt(tx, ty, z).Rise;
        return rise != MotionDir.None ? new Flight(tx, ty, rise).HeightAt(x, y, view.LevelHeight) : 0;
    }
}
