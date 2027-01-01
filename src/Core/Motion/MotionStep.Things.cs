using System.Numerics;

namespace Anomaly.Core.Motion;

// Loose things (docs/ai/specs/real-3d-things.md): a body pushes what it walks against, a rope takes along what one drags. The thing itself is moved by the step of a body
// (MotionStep.cs), whose outline is its box with rounded corners: a small circle among boxes that are wider by the rest of its size.
public static partial class MotionStep
{
    /// <summary>The radius that the corners of a loose thing are rounded with, in tiles: 6 cm. Its <see cref="MotionParams.Radius"/>.</summary>
    public const float CargoRadius = 8f / MotionMath.SubunitsPerTile;

    // How far to one side a thing slips that is stopped straight ahead: on the rope 0.6 m, so that the widest gets round a corner that its owner walked round
    // close to the wall, and 0.3 m before who pushes it. How far ahead it looks whether it would get on there.
    private const short RopeSlip = 77, PushSlip = 38;
    private const int SlipAhead = 16;

    // The rope: from hand to thing 0.3 m. A tick takes a thing half a tile along at the most.
    private const int Arm = 38, MostHaul = 128;

    /// <summary>How long the rope is that somebody drags a thing or a person by, from middle to middle.</summary>
    public static int RopeLength(in MotionParams dragged, in MotionParams puller)
    {
        WalkBox box = dragged.Cargo.Box;
        int half = dragged.Cargo.Id != 0 ? Math.Max(box.East - box.West, box.North - box.South) / 2 : RadiusSubunits(dragged.Radius);
        return half + RadiusSubunits(puller.Radius) + Arm;
    }

    /// <summary>
    /// What the rope takes a thing along by in the tick in which its puller went from <paramref name="before"/> to <paramref name="puller"/>: toward them by as much as it is too
    /// long, but not much faster than they go. So what was taken hold of from farther off is reeled in on the way, and while the puller stands nothing moves.
    /// </summary>
    /// <param name="flies">Whether the thing goes up and down with them (<see cref="Flies"/>).</param>
    public static Haul Rope(in MotionState thing, in MotionState before, in MotionState puller, int length, int level, bool flies, long by)
    {
        long dx = puller.X - thing.X, dy = puller.Y - thing.Y, dz = flies ? (puller.Z - thing.Z) * level + puller.Height - thing.Height : 0;
        long mx = puller.X - before.X, my = puller.Y - before.Y, mz = flies ? (puller.Z - before.Z) * level + puller.Height - before.Height : 0;
        float moved = MathF.Sqrt(mx * mx + my * my + mz * mz), distance = MathF.Sqrt(dx * dx + dy * dy + dz * dz);
        float way = MathF.Min(MathF.Min(distance - length, moved * 1.25f + 2f), MostHaul);
        if (moved == 0f || way <= 0f)
            return default;
        way /= distance;
        return new Haul((short)RoundVelocity(dx * way), (short)RoundVelocity(dy * way), (short)RoundVelocity(dz * way), by, RopeSlip);
    }

    /// <summary>
    /// What is left of a pull when something stopped the thing on the way from <paramref name="was"/> to <paramref name="thing"/>: it slides along it, as far as to where its puller
    /// is straight ahead. Not when it slipped to the side already, past a corner.
    /// </summary>
    public static Haul Along(in Haul haul, in MotionState was, in MotionState thing, in MotionState puller)
    {
        int movedX = thing.X - was.X, movedY = thing.Y - was.Y, shortX = Math.Abs(haul.X - movedX), shortY = Math.Abs(haul.Y - movedY);
        int left = (int)MathF.Sqrt(haul.X * haul.X + haul.Y * haul.Y) - (int)MathF.Sqrt(movedX * movedX + movedY * movedY);
        bool eastWest = shortY > shortX; // (held to the north or the south)
        int way = eastWest ? puller.X - thing.X : puller.Y - thing.Y;
        way = left > 1 && Math.Min(shortX, shortY) <= 1 ? Math.Clamp(way, -left, left) : 0;
        return way == 0 ? default : eastWest ? new Haul((short)way, 0, 0, haul.By) : new Haul(0, (short)way, 0, haul.By);
    }

    /// <summary>
    /// What a body takes a loose thing along by that it walked against (a <see cref="MotionEventKind.Shoving"/> of the step from <paramref name="before"/> to
    /// <paramref name="after"/>): what is left of its own way toward it, no faster than one goes who drags it.
    /// </summary>
    public static Haul Shove(in MotionEvent push, in MotionState before, in MotionState after, (int X, int Y) wanted, in Cargo thing, long by)
    {
        bool eastWest = push.Dir is MotionDir.East or MotionDir.West;
        int sign = push.Dir is MotionDir.East or MotionDir.North ? 1 : -1;
        int along = sign * (eastWest ? wanted.X : wanted.Y), went = sign * (eastWest ? after.X - before.X : after.Y - before.Y);
        var speed = (int)MathF.Sqrt((long)wanted.X * wanted.X + (long)wanted.Y * wanted.Y);
        int way = Math.Min(Math.Min(along - went, along * MotionMath.SubunitsPerTile / (MotionMath.SubunitsPerTile + thing.Weight * speed)), MostHaul);
        if (way <= 0)
            return default;
        return eastWest ? new Haul((short)(sign * way), 0, 0, by, PushSlip) : new Haul(0, (short)(sign * way), 0, by, PushSlip);
    }

    /// <summary>Whether what moves with these parameters pushes a loose thing: a body does, and a heavy thing a light one, a crate a chair.</summary>
    public static bool Pushes(in MotionParams mover, in Cargo thing) => thing.Gives && (mover.Cargo.Id == 0 || thing.Light && !mover.Cargo.Light);

    /// <summary>
    /// One tick of a body that pushes the loose things in its way. It steps up to them, takes them along as far as they go, and takes its own step again. The server does the
    /// same, with tg's rules in between.
    /// </summary>
    public static void StepPushing(ref MotionState state, in MotionInput input, in MotionParams parameters, ICollisionView view, MotionEvents events, long selfId = 0)
    {
        MotionState before = state;
        int first = events.Count;
        Step(ref state, in input, in parameters, view, events, selfId);
        bool gave = false;
        for (int i = first, last = events.Count; i < last; i++)
            if (!events.Drifting && events[i] is { Kind: MotionEventKind.Shoving } push && view.TryGetThing(push.OtherId, out _, out MotionParams thing) && Pushes(in parameters, thing.Cargo))
                gave |= Take(view, push.OtherId, Shove(in push, in before, in state, events.Wanted, thing.Cargo, selfId));
        if (gave)
            StepAgain(ref state, in before, in input, in parameters, view, events, selfId);
    }

    /// <summary>Takes along what a body drags (<see cref="MotionParams.Pulling"/>), once it made its own step from <paramref name="before"/> to <paramref name="puller"/>.</summary>
    /// <param name="met">Gets what stopped it (<see cref="Take"/>).</param>
    public static void Drag(ICollisionView view, in MotionState before, in MotionState puller, in MotionParams parameters, long selfId, List<(long Id, MotionEvent Press)> met = null)
    {
        long id = parameters.Pulling;
        if (id == 0 || !view.TryGetThing(id, out MotionState was, out MotionParams dragged))
            return;
        Haul haul = Rope(in was, in before, in puller, RopeLength(in dragged, in parameters), view.LevelHeight, Flies(in was, in dragged), selfId);
        if (haul != default)
            TakeToward(view, id, in was, in haul, in puller, met);
    }

    // Takes a thing along, and what something in its way left of that along it.
    private static void TakeToward(ICollisionView view, long id, in MotionState was, in Haul haul, in MotionState to, List<(long Id, MotionEvent Press)> met)
    {
        Take(view, id, in haul, met);
        view.TryGetThing(id, out MotionState now, out _);
        Take(view, id, Along(in haul, in was, in now, in to), met);
    }

    /// <summary>How near the middle of a thing comes to that of the one who moves it past themselves: its corners do not touch them.</summary>
    public static int Past(in MotionParams dragged, in MotionParams puller)
    {
        WalkBox box = dragged.Cargo.Box;
        float half = dragged.Cargo.Id != 0 ? new Vector2(box.East - box.West, box.North - box.South).Length() / 2f : RadiusSubunits(dragged.Radius);
        return (int)half + RadiusSubunits(puller.Radius) + 4;
    }

    /// <summary>
    /// One tick of a thing that somebody who stands still moves to a point, as fast as they walk: straight there, round themselves where they stand in between, along what stops it.
    /// False once it is there or gets no nearer.
    /// </summary>
    /// <param name="to">The point in subunits, its height counted from the floor of level 0, which only counts for what flies (<see cref="Flies"/>).</param>
    public static bool Bring(ICollisionView view, long id, in MotionState puller, in MotionParams parameters, (int X, int Y, int Height) to, long selfId, List<(long Id, MotionEvent Press)> met = null)
    {
        if (!view.TryGetThing(id, out MotionState was, out MotionParams dragged))
            return false;
        Vector2 way = new(to.X - was.X, to.Y - was.Y), apart = new(puller.X - was.X, puller.Y - was.Y);
        float far = way.Length(), distance = apart.Length(), keep = Past(in dragged, in parameters), speed = Math.Clamp(parameters.TilesPerTick * MotionMath.SubunitsPerTile, 1f, MostHaul);
        if (far > 0f)
            way /= far;
        float passes = Vector2.Dot(apart, way); // (where it would be nearest to them)
        if (passes > 0f && distance > 0f && Vector2.Distance(way * Math.Min(passes, far), apart) < keep - 2f)
        {
            float side = apart.X * way.Y - apart.Y * way.X >= 0f ? 1f : -1f;
            way = Vector2.Transform(apart / distance, Matrix3x2.CreateRotation(side * MathF.Asin(Math.Min(keep / distance, 1f))));
            far = speed;
        }
        way *= Math.Min(far, speed);
        float up = Flies(in was, in dragged) ? Math.Clamp(to.Height - was.Z * view.LevelHeight - was.Height, -speed, speed) : 0f;
        var haul = new Haul((short)RoundVelocity(way.X), (short)RoundVelocity(way.Y), (short)up, selfId);
        if ((haul.X, haul.Y, haul.Z) == (0, 0, 0))
            return false;
        TakeToward(view, id, in was, in haul, puller with { X = to.X, Y = to.Y }, met);
        view.TryGetThing(id, out MotionState now, out _);
        return (now.X, now.Y, now.Z, now.Height) != (was.X, was.Y, was.Z, was.Height);
    }

    /// <summary>
    /// One tick of the own body and of what it takes along, as a client foretells it: what moves by itself goes on (it let that go in the air, or the wind has it), it pushes what it
    /// walks against, goes up or down a level, and the rope takes along what it drags. The server does the same in this order, with tg's rules in between.
    /// </summary>
    public static void StepWithThings(ref MotionState state, in MotionInput input, in MotionParams parameters, ICollisionView view, MotionEvents events)
    {
        IReadOnlyList<long> under = view.UnderWay;
        if (under.Count > 0)
        {
            view.StandsAt(state);
            foreach (long id in under)
                Coast(view, id);
            view.StandsAt(null);
        }
        MotionState before = state;
        int first = events.Count;
        StepPushing(ref state, in input, in parameters, view, events);
        ChangeLevel(ref state, events, first, in parameters, view);
        Drag(view, in before, in state, in parameters, 0);
    }

    /// <summary>One tick of a loose thing that something takes along. Whether it moved: what falls or glides is not taken along.</summary>
    /// <param name="met">Gets what it was taken against, each with the id of the thing: walls and what is bolted down, for a thing also what is as loose as itself.</param>
    public static bool Take(ICollisionView view, long id, in Haul haul, List<(long Id, MotionEvent Press)> met = null)
        => haul != default && view.TryGetThing(id, out MotionState state, out MotionParams parameters) && !Falls(in state) && Move(view, id, state, parameters with { Haul = haul }, met);

    /// <summary>One tick of a loose thing that moves by itself (<see cref="IsUnderWay"/>). Whether it moved.</summary>
    /// <param name="met">Gets what stopped it, as for <see cref="Take"/>.</param>
    public static bool Coast(ICollisionView view, long id, List<(long Id, MotionEvent Press)> met = null)
        => view.TryGetThing(id, out MotionState state, out MotionParams parameters) && IsUnderWay(in state) && Move(view, id, state, parameters, met);

    /// <summary>Whether a loose thing moves without anybody: it falls, or the wind, a pull or its own way without weight carries it (<see cref="MotionState.Flow"/>).</summary>
    public static bool IsUnderWay(in MotionState thing) => Falls(in thing) || thing.Flow.Active;

    /// <summary>Whether a loose thing is in the air, or glides to the tile that tg moved it to: nobody takes it along then.</summary>
    public static bool Falls(in MotionState thing) => thing.VelH != 0 || thing.Slide.Active;

    private static bool Move(ICollisionView view, long id, MotionState state, MotionParams parameters, List<(long Id, MotionEvent Press)> met = null)
    {
        MotionState before = state;
        var events = new MotionEvents();
        (double X, double Y, double Z) flew = state.Flow.Now;
        if (parameters.Haul != default)
            state.Flow = default; // whoever takes it along has it: the wind does not
        StepPushing(ref state, new MotionInput(0, 0, 0, state.Yaw, MotionInputFlags.None), in parameters, view, events, id);
        for (int i = 0; met != null && i < events.Count; i++)
            if (events[i] is { Kind: MotionEventKind.Pressing } press && (press.OtherId == 0 || parameters.Cargo.Id != 0))
                met.Add((id, press));
        ChangeLevel(ref state, events, 0, in parameters, view);
        if (!events.Flies && state.Z < before.Z && state.VelH == 0 && state.Height > SlopeAt(view, state.X, state.Y, state.Z)) // (its middle is over a hole)
        {
            state.VelH = -1;
            if (!state.Flow.Active)
                (state.VelX, state.VelY) = ((state.X - before.X) * MotionMath.SubunitsPerTile, (state.Y - before.Y) * MotionMath.SubunitsPerTile);
        }
        if (parameters.Floats && parameters.Haul.Slip == PushSlip) // what is pushed where it weighs nothing flies on as it goes
        {
            (double X, double Y, double Z) flies = (flew.X + state.X - before.X, flew.Y + state.Y - before.Y, flew.Z);
            state.Flow = Flow.Turn(flies, flies);
        }
        if ((state.X, state.Y, state.Z, state.Height, state.VelH, state.Slide, state.Flow) == (before.X, before.Y, before.Z, before.Height, before.VelH, before.Slide, before.Flow))
            return false;
        view.PutThing(id, in state);
        return true;
    }

    // Takes a thing that something stopped straight ahead to the side, by what is left of its way, when it would get on a little further there: past the corner that the one who
    // drags it walked round, into the doorway it is pushed at. Whether it does.
    private static bool SlipPast(int x0, int y0, ref Body body, int wishX, int wishY, int reach, MotionEvents events)
    {
        bool northSouth = Math.Abs(wishY) > Math.Abs(wishX);
        int wish = northSouth ? wishY : wishX, way = Math.Sign(wish), left = Math.Abs(wish) - way * (northSouth ? body.Y - y0 : body.X - x0);
        int side = left > 0 ? Math.Clamp(body.SideOf(northSouth, way, reach), -left, left) : 0;
        bool slips = side != 0;
        while (side != 0)
        {
            int part = Math.Clamp(side, -4, 4);
            (int fromX, int fromY) = (body.X, body.Y);
            if (!body.Go(northSouth ? part : 0, northSouth ? 0 : part, [], out _))
                return slips;
            if (events != null)
                AddCrossings(fromX, fromY, body.X, body.Y, events);
            side -= part;
        }
        return slips;
    }

    // The same up or down for what flies: in a room two levels high it hangs higher than the doorway, and what carries it would press it against the wall over that.
    private static bool SlipOver(int x0, int y0, ref Body body, int wishX, int wishY)
    {
        bool northSouth = Math.Abs(wishY) > Math.Abs(wishX);
        int wish = northSouth ? wishY : wishX, way = Math.Sign(wish), left = Math.Min(Math.Abs(wish) - way * (northSouth ? body.Y - y0 : body.X - x0), LongestRise);
        int rise = left > 0 ? Math.Clamp(body.RiseOf(northSouth, way), -left, left) : 0, was = body.Height, aside = 0;
        if (rise != 0)
            body.Rise(rise, ref aside, ref aside);
        return body.Height != was;
    }

    private ref partial struct Body
    {
        /// <summary>How far up or down the way straight ahead is free, at the nearest. 0 when it is nowhere on the levels that it reaches into, or free as it is.</summary>
        public readonly int RiseOf(bool northSouth, int way)
        {
            (int x, int y) = northSouth ? (X, Y + way * SlipAhead) : (X + way * SlipAhead, Y);
            int nearest = 0, highest = Math.Min(_highest, ((Height + _crown - 1) / _level + 1) * _level - _crown); // (what is over the level of its head it does not know)
            for (int to = -1; to <= 1; to += 2)
            {
                int at = Height;
                for (bool held = true; held && at >= _lowest && at <= highest;)
                {
                    held = false;
                    foreach (ref readonly Obstacle one in Near)
                        if (one.Top > at && one.Bottom < at + _tall && one.Distance2(x, y) < (long)one.Keep * one.Keep)
                            (at, held) = (to > 0 ? one.Top : one.Bottom - _tall, true);
                }
                if (at >= _lowest && at <= highest && (nearest == 0 || Math.Abs(at - Height) < Math.Abs(nearest)))
                    nearest = at - Height;
            }
            return nearest;
        }

        /// <summary>How far to one side the way straight ahead is free, at the nearest (<paramref name="way"/> 1 to the north or the east, else -1). 0 when it is not within reach, or free as it is.</summary>
        public readonly int SideOf(bool northSouth, int way, int reach)
        {
            int nearest = 0;
            for (int to = -1; to <= 1; to += 2)
            {
                int side = 0;
                for (bool held = true; held && Math.Abs(side) <= reach;)
                {
                    held = false;
                    foreach (ref readonly Obstacle one in Near)
                    {
                        (int x, int y) = northSouth ? (X + side, Y + way * SlipAhead) : (X + way * SlipAhead, Y + side);
                        if (!Meets(in one) || one.Distance2(x, y) >= (long)one.Keep * one.Keep)
                            continue;
                        side = (northSouth, to) switch
                        {
                            (true, > 0) => one.East + one.Keep - X,
                            (true, _) => one.West - one.Keep - X,
                            (false, > 0) => one.North + one.Keep - Y,
                            _ => one.South - one.Keep - Y,
                        };
                        held = true;
                    }
                }
                if (Math.Abs(side) <= reach && (nearest == 0 || Math.Abs(side) < Math.Abs(nearest)))
                    nearest = side;
            }
            return nearest;
        }

        // Cuts a box that a falling thing is half in down to its side of the thing's middle, by the nearest side: that way it slides off it.
        private readonly void CutTo(ref Obstacle one)
        {
            int west = X - one.West, east = one.East - X, south = Y - one.South, north = one.North - Y, nearest = Math.Min(Math.Min(west, east), Math.Min(south, north));
            if (nearest == east)
                one.East = Math.Max(one.West, X - 1);
            else if (nearest == west)
                one.West = Math.Min(one.East, X + 1);
            else if (nearest == north)
                one.North = Math.Max(one.South, Y - 1);
            else
                one.South = Math.Min(one.North, Y + 1);
        }
    }
}
