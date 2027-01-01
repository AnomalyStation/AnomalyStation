using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV2025): the wind, a pull and a push without weight carry a loose thing (DV2023) by its own box from where it stands, as they carry a body (DV357); so goes on what
// comes down from a flight (DV416). It takes on their speed evenly (Motion.Flow) and keeps it while they last. Then the floor's friction stops it, or it flies on where it weighs
// nothing. It stops at what its box meets, slides along it, and takes what gives way to it along. No client has to foretell it, so its speed turns at once and not a period ahead:
// they draw it along an arc (FlightArc) that says where it goes until something changes that, and on most ticks nothing is sent. tg steps it a tile at a time, a jump and a pause
// each. An item, what is bolted down and what keeps to tg's tiles are carried by the flight seam (FlightSeam.Slides.cs).
public static partial class LocomotionSeam
{
    // How far (subunits) an arc may be off the place that it is to show, and which share its last speed may differ by, before the clients get another.
    private const double ArcOff = 4, SameShare = 0.08;

    // A loose thing goes no faster than another one it came up against and that is not farther before it than this (subunits).
    private const int RightBefore = 32;

    /// <summary>How fast (tiles a tick) what nobody holds slides down a flight of stairs: two metres a second.</summary>
    internal const double SlopePace = 0.05;

    /// <summary>The way down the flight of stairs on a tile, a tick of it (tiles); none where there is no flight.</summary>
    internal static (double X, double Y) SlopeOn(World world, int x, int y, int z)
        => ShapeIndex.Of(world).WalkAt(x, y, z).Boxes.Rise switch
        {
            MotionDir.North => (0, -SlopePace),
            MotionDir.South => (0, SlopePace),
            MotionDir.East => (-SlopePace, 0),
            MotionDir.West => (SlopePace, 0),
            _ => default,
        };

    // Whether a loose thing that nobody holds is on a flight of stairs and does not weigh nothing: it does not stay there.
    private static bool Slips(World world, LoosePlace place)
        => place.State.Height > 0 && place.Thing.pulledby == null && SlopeOn(world, place.State.TileX, place.State.TileY, place.State.Z) != default && !Floats(place.Thing);

    /// <summary>
    /// The place of a loose thing that something carries from now on: its next step looks at it. Null for what the flight seam carries. What is loose only in somebody's hands (an open
    /// locker, which nobody walks against) is so while it has a place. <paramref name="blows"/>: see <see cref="TryBody"/>.
    /// </summary>
    private static LoosePlace PlaceToCarry(World world, Seam seam, atom_movable moving, bool blows = false)
    {
        if (!seam.Installed || moving is not obj { dm_loc_raw: turf here } thing || thing is obj_item or obj_effect or obj_projectile || QDELETED(thing) || FlightSeam.Of(world).IsFlying(thing))
            return null;
        ShapeIndex shapes = ShapeIndex.Of(world);
        if (!IsLoose(world, thing))
        {
            if (!shapes.MayBeLoose(thing))
                return null;
            seam.Keep(new LoosePlace(thing) { Id = thing.dm_id, State = RestsAt(thing, here) });
            shapes.Changed(thing);
        }
        LoosePlace place = PlaceFor(world, seam, thing);
        seam.Wake(place);
        if (!(blows && seam.Work.Things.IsOver && place.Look > world.Tick && place.Force is { } force && force.Acts(world, seam)))
            place.Look = world.Tick;
        return place;
    }

    // One tick of a loose thing that moves by itself.
    private static async DmTask GoOn(World world, Seam seam, LoosePlace place)
    {
        if (world.Tick < place.From)
            return;
        seam.Work.Count(UpdateBudget.Work.Thing);
        if (place.Thing.pulledby != null)
            (place.State.Flow, place.Force, place.Drift) = (default, null, null); // who has it on the rope has it alone
        else if (world.Tick >= place.Look)
            await Steer(world, seam, place);
        MotionState was = place.State;
        if (!MotionStep.IsUnderWay(in was))
            return;
        MotionStep.Coast(seam.View, place.Id, seam.Met);
        if (was.Flow.Active && !was.Slide.Active)
            StopBefore(world, seam, place, was);
        if (was.VelH != 0 && place.State.VelH == 0)
            place.Look = world.Tick; // (it is down: from the next tick on the floor brakes it)
        (int x, int y) = (place.State.X, place.State.Y);
        await Settle(world, seam, null, was.Flow.Active ? 1 : 0);
        if (QDELETED(place.Thing))
            return;
        if (!place.State.Slide.Active && (place.State.X, place.State.Y) != (x, y))
            (place.State.Flow, place.Look) = (default, world.Tick + FlightSeam.LookTicks); // (tg let it onto no tile there)
        await Falls(world, seam, place.Fall, place.Thing, place.State);
    }

    // What fell to where it weighs nothing goes on as it went, and sinks to the floor of that level.
    private static void Sink(LoosePlace place)
    {
        (double x, double y, _) = place.State.Flow.Now;
        double down = Math.Min(place.State.VelH / (double)MotionMath.SubunitsPerTile, -FlightSeam.SinkPixels * MotionMath.SubunitsPerTile / FlightArc.PixelsPerTile);
        (place.State.VelH, place.State.Flow, place.StandsAt) = (0, Flow.Turn((x, y, down), (x, y, down)), 0);
    }

    // What carries a thing from here on: the wind of its tile and a pull; else, where it floats, a push or its own way; else the floor brakes it.
    private static async DmTask Steer(World world, Seam seam, LoosePlace place)
    {
        obj thing = place.Thing;
        if (thing.loc is not turf here)
            return;
        seam.Work.Count(UpdateBudget.Work.ThingSteered);
        (double X, double Y, double Z) now = place.State.Flow.Now, to = default;
        bool weightless = !Dm.truthy(thing.has_gravity(here));
        place.Blown = weightless && (place.Blown || Dm.num(Dm.world.time) - thing.dm_blown_at <= atom_movable.BlownWindow);
        bool floats = weightless && (place.Blown || !Dm.truthy(await thing.Process_Spacemove(FlightSeam.DirOf(Math.Sign(now.X), Math.Sign(now.Y)), Dm.TRUE)));
        if (place.Force != null && !place.Force.Acts(world, seam))
            place.Force = null;
        if (place.Force != null)
            to = SpeedOf(world, seam, thing, place.Force, in place.State, floats ? MotionMath.SubunitsPerTile * MotionMath.TickDeciseconds / InertiaDelayFromRest(thing) : 0, weightless);
        if (to == default && !weightless && place.State.VelH == 0 && SlopeOn(world, place.State.TileX, place.State.TileY, place.State.Z) is var down)
            to = (down.X * MotionMath.SubunitsPerTile, down.Y * MotionMath.SubunitsPerTile, 0);
        bool carried = to != default, brakes = !carried && !floats && place.State.VelH == 0;
        if (!carried && !brakes)
            to = floats ? place.Drift ?? now : (now.X, now.Y, 0); // (nothing slows down what flies or falls)
        place.Drift = null;
        (to.X, to.Y) = (Behind(seam, place, to.X, ref place.BeforeX, true), Behind(seam, place, to.Y, ref place.BeforeY, false));
        if (carried && Length(to.X, to.Y, to.Z) < 0.5)
            to = default; // (it is where the pull takes it)

        Flow flow = place.State.Flow;
        (double X, double Y, double Z) goal = flow.Goal;
        bool goes = brakes ? place.StandsAt != 0 && flow.Tick != 0 : place.StandsAt == 0 && flow.Active && Length(to.X - goal.X, to.Y - goal.Y, to.Z - goal.Z) <= SameShare * Length(to.X, to.Y, to.Z);
        if (!goes)
            TurnTo(world, place, now, to, brakes, world.Tick - 1);
        flow = place.State.Flow;
        int usual = flow.Active ? Flow.Period - flow.Tick : FlightSeam.LookTicks;
        place.Look = world.Tick + (carried && place.Force != null ? seam.Work.Things.Next(world, place.Id, usual, (place.State.TileX, place.State.TileY, place.State.Z)) : usual);
    }

    // From the end of the tick `from` on a thing comes to another speed within a period (subunits a tick), or friction slows it down, evenly from period to period until it stands.
    private static void TurnTo(World world, LoosePlace place, (double X, double Y, double Z) now, (double X, double Y, double Z) to, bool brakes, long from)
    {
        place.StandsAt = 0;
        double speed = Length(now.X, now.Y);
        if (brakes && speed > 0)
        {
            double periods = Math.Max(1, Math.Ceiling(speed / (FlightSeam.Friction(world) * MotionMath.SubunitsPerTile * Flow.Period) - 0.1)); // (speeds are rounded)
            to = (now.X * (periods - 1) / periods, now.Y * (periods - 1) / periods, 0);
            place.StandsAt = from + (long)periods * Flow.Period;
        }
        place.State.Flow = Flow.Turn(now, to);
    }

    // The speed on one axis of a thing that is to go at `to` there: no faster than the loose thing right before it that stopped it and that it does not push.
    private static double Behind(Seam seam, LoosePlace place, double to, ref long before, bool eastWest)
    {
        if (before == 0 || to == 0)
            return to;
        int way = Math.Sign(to);
        if (!seam.View.TryGetThing(before, out MotionState its, out MotionParams other) || !seam.View.TryGetThing(place.Id, out _, out MotionParams own)
            || !IsRightBefore(in place.State, own.Cargo.Box, in its, other.Cargo.Box, eastWest, way))
        {
            before = 0;
            return to;
        }
        double speed = eastWest ? its.Flow.Goal.X : its.Flow.Goal.Y;
        return Math.Sign(speed) == way ? way * Math.Min(Math.Abs(speed), Math.Abs(to)) : 0;
    }

    private static bool IsRightBefore(in MotionState at, in WalkBox box, in MotionState its, in WalkBox other, bool eastWest, int way)
    {
        (int south, int north, int from, int to) = (at.Y + box.South, at.Y + box.North, its.Y + other.South, its.Y + other.North);
        int gap = way > 0 ? its.X + other.West - at.X - box.East : at.X + box.West - its.X - other.East;
        if (!eastWest)
        {
            (south, north, from, to) = (at.X + box.West, at.X + box.East, its.X + other.West, its.X + other.East);
            gap = way > 0 ? its.Y + other.South - at.Y - box.North : at.Y + box.South - its.Y - other.North;
        }
        return at.Z == its.Z && gap <= RightBefore && gap >= -RightBefore && from < north && to > south;
    }

    // What its box met in this step takes a carried thing's speed on that axis, or leaves it that of a loose thing which goes the same way before it. A floor or a ceiling takes it all. What
    // drifts without weight bounces at speed (DV2066).
    private static void StopBefore(World world, Seam seam, LoosePlace place, MotionState was)
    {
        (int wayX, int wayY, int wayZ) = was.Flow.StepOf();
        (int goneX, int goneY) = (place.State.X - was.X, place.State.Y - was.Y);
        int goneZ = (place.State.Z - was.Z) * seam.View.LevelHeight + place.State.Height - was.Height;
        bool stopsZ = wayZ != 0 && Math.Abs(goneZ) < Math.Abs(wayZ);
        bool stopsX = IsStopped(seam, place, wayX, goneX, wayY, goneY, wayX > 0 ? MotionDir.East : MotionDir.West, out long metX, out long beforeX);
        bool stopsY = IsStopped(seam, place, wayY, goneY, wayX, goneX, wayY > 0 ? MotionDir.North : MotionDir.South, out long metY, out long beforeY);
        (double X, double Y, double Z) came = was.Flow.Now; // (the step took it all where it could not go at all)
        bool drifts = place.StandsAt == 0 && place.Force == null && Floats(place.Thing), bounces = false;
        if (!stopsX && !stopsY && !stopsZ || Math.Abs(goneZ) > Math.Abs(wayZ) + 1 && !(drifts && MotionStep.Bounced(Length(came.X, came.Y)) != 0))
            return; // (or it is on its way under or over what stopped it)
        ((double X, double Y, double Z) now, (double X, double Y, double Z) goal) = (place.State.Flow.Now, place.State.Flow.Goal);
        if (stopsX)
        {
            place.BeforeX = beforeX;
            (now.X, goal.X) = drifts && Knocks(world, seam, metX, came.X, true) is { } left ? (left, left) : SpeedBefore(seam, beforeX, wayX, true);
            bounces |= now.X != 0;
        }
        if (stopsY)
        {
            place.BeforeY = beforeY;
            (now.Y, goal.Y) = drifts && Knocks(world, seam, metY, came.Y, false) is { } left ? (left, left) : SpeedBefore(seam, beforeY, wayY, false);
            bounces |= now.Y != 0;
        }
        if (stopsZ)
            now.Z = goal.Z = drifts ? MotionStep.Bounced(came.Z) : 0;
        place.Share = bounces && drifts ? 1f : Math.Clamp(Math.Min(stopsX ? goneX / (float)wayX : 1f, stopsY ? goneY / (float)wayY : 1f), 0f, 1f);
        TurnTo(world, place, now, goal, place.StandsAt != 0, world.Tick);
        place.Look = world.Tick + (place.State.Flow.Active ? 1 + Flow.Period : FlightSeam.LookTicks); // (then it tries that way again)
    }

    // Whether something stopped a step on one axis: it went less than it was to, and did not slip past on the other. `before`: the loose thing that did, if the stepping one does not push that.
    private static bool IsStopped(Seam seam, LoosePlace place, int way, int gone, int wayAside, int goneAside, byte dir, out long met, out long before)
    {
        met = before = 0;
        int left = Math.Abs(way) - Math.Sign(way) * gone;
        if (way == 0 || left <= 0 || Math.Abs(goneAside) > Math.Abs(wayAside) + 1)
            return false;
        bool pressed = false;
        foreach ((long id, MotionEvent press) in seam.Met)
            if (id == place.Id && press.Dir == dir)
                (pressed, met, before) = (true, press.OtherId, press.OtherId);
        if (before != 0 && seam.View.TryGetThing(before, out _, out MotionParams other) && seam.View.TryGetThing(place.Id, out _, out MotionParams own) && MotionStep.Pushes(in own, other.Cargo))
            before = 0;
        return pressed || left > 1;
    }

    // The speed on one axis that is left to a thing without weight when it comes against something at `speed`: two loose ones that meet take an equal share of it, like two of the
    // same weight; what goes ahead of it faster takes none. Null when it is too slow to bounce.
    private static double? Knocks(World world, Seam seam, long met, double speed, bool eastWest)
    {
        obj thing = world.Objects.TryGet(met, out object known) && known is obj loose && Floats(loose) ? loose : null;
        (double X, double Y, double Z) its = thing != null && seam.View.TryGetThing(met, out MotionState at, out _) ? at.Flow.Now : default;
        double against = speed - (eastWest ? its.X : its.Y), back = MotionStep.Bounced(against);
        if (thing != null && against * speed < 0)
            return speed;
        if (back == 0)
            return null;
        if (thing == null || PlaceToCarry(world, seam, thing) is not { } other)
            return back;
        double gives = (against - back) / 2;
        its = eastWest ? (its.X + gives, its.Y, its.Z) : (its.X, its.Y + gives, its.Z);
        TurnTo(world, other, its, its, false, world.Tick);
        other.Look = world.Tick + 1 + Flow.Period;
        return speed - gives;
    }

    // The speed on one axis of the loose thing that is in the way, now and soon, if it goes that way too.
    private static (double Now, double Goal) SpeedBefore(Seam seam, long before, int way, bool eastWest)
    {
        if (before == 0 || !seam.View.TryGetThing(before, out MotionState its, out _))
            return default;
        (double now, double goal) = eastWest ? (its.Flow.Now.X, its.Flow.Goal.X) : (its.Flow.Now.Y, its.Flow.Goal.Y);
        return (Math.Sign(now) == Math.Sign(way) ? now : 0, Math.Sign(goal) == Math.Sign(way) ? goal : 0);
    }

    // What the clients are told of a thing: the arc it goes along while something carries it over the floor, a new one when it leaves the last. Else they get its place.
    private static void Tell(World world, LoosePlace place)
    {
        Flow flow = place.State.Flow;
        var arc = FlightArc.None;
        if (flow.Active && place.State.VelH == 0 && !place.State.Slide.Active && place.Thing.pulledby == null && (flow.FromZ, flow.ToZ, flow.ThenZ) == (0, 0, 0)
            && SlopeOn(world, place.State.TileX, place.State.TileY, place.State.Z) == default)
            arc = Shows(place.Arc, world.Tick, place) ? place.Arc : ArcOf(world.Tick, place);
        place.Share = 1f;
        if (arc.IsNone && place.Arc.IsNone)
            return;
        place.Arc = arc;
        FlightSeam.Glide(place.Thing, arc);
    }

    // Whether an arc is still where a thing is, and comes to the speed that it does.
    private static bool Shows(in FlightArc arc, long tick, LoosePlace place)
    {
        if (arc.Z != place.State.Z)
            return false;
        const double tile = MotionMath.SubunitsPerTile;
        (double x, double y, double lift) = arc.At(tick);
        (double toX, double toY, _) = place.StandsAt != 0 ? default : place.State.Flow.Goal;
        (double offX, double offY) = arc.RampTicks > 0f ? (arc.ToX * tile - toX, arc.ToY * tile - toY) : (arc.VX * tile - toX, arc.VY * tile - toY);
        return Math.Abs(x * tile - place.State.X) <= ArcOff && Math.Abs(y * tile - place.State.Y) <= ArcOff && Math.Abs(lift / FlightArc.PixelsPerTile * tile - place.State.Height) <= ArcOff
            && Length(offX, offY) <= Math.Max(SameShare * Length(toX, toY), 0.3);
    }

    private static FlightArc ArcOf(long tick, LoosePlace place)
    {
        const double tile = MotionMath.SubunitsPerTile;
        MotionState at = place.State;
        if (place.Arc.IsNone && at.Flow.Tick == 1 && place.Share == 1f)
        {
            // it began to move in this tick: from where it was before that
            at.Flow = at.Flow with { Tick = 0 };
            (int x, int y, _) = at.Flow.StepOf();
            (at.X, at.Y, tick) = (at.X - x, at.Y - y, tick - 1);
        }
        (double vx, double vy, _) = at.Flow.Now;
        (double toX, double toY, _) = place.StandsAt != 0 ? default : at.Flow.Goal;
        double since = 1 - place.Share, start = tick - since; // (from the moment in this tick in which something stopped it)
        double ramp = place.StandsAt != 0 ? place.StandsAt - start : (toX, toY) == (vx, vy) ? 0 : Flow.Period - at.Flow.Tick + since;
        return new FlightArc(start, (float)((at.X - vx * since) / tile), (float)((at.Y - vy * since) / tile), at.Z, (float)(at.Height / tile * FlightArc.PixelsPerTile),
            (float)(vx / tile), (float)(vy / tile), 0f, 0f, (float)(toX / tile), (float)(toY / tile), (float)ramp);
    }

    /// <summary>
    /// What flew or fell on an arc of the flight seam is down, at a point (tiles, and pixels over the floor), at a speed (tiles a tick) and with what carries it: from here on it goes
    /// by its own step, from the nearest place to the point that its box gets to. False, and nothing done, for what has none: an item, a mob, what keeps to tg's tiles.
    /// </summary>
    internal static async DmTask<bool> Land(atom_movable thing, double x, double y, double lift, double vx, double vy, Force force, (double X, double Y)? drift)
    {
        World world = World.Current;
        Seam seam = Seam.Of(world);
        if (PlaceToCarry(world, seam, thing) is not { } place || !IsLoose(world, thing))
            return false;
        const int tile = MotionMath.SubunitsPerTile, half = tile / 2 - 1;
        ShapeIndex.Of(world).Loose.TryGet(place.Id, out _, out MotionParams body);
        place.State = RestsAt(thing, (turf)thing.loc);
        place.State.Height = Floats(thing) ? Subunits(lift) : MotionStep.RestHeight(seam.View, place.State.X, place.State.Y, place.State.Z, in body);
        Shift(world, place);
        var way = new Haul((short)Math.Clamp(MotionMath.Quantize((float)x) - place.State.X, -half, half), (short)Math.Clamp(MotionMath.Quantize((float)y) - place.State.Y, -half, half), 0, 0);
        MotionStep.Take(seam.View, place.Id, in way);
        place.State.Flow = Flow.Turn((vx * tile, vy * tile, 0), (vx * tile, vy * tile, 0));
        (place.Force, place.Drift, place.From) = (force, drift is { } push ? (push.X * tile, push.Y * tile, 0) : null, world.Tick + 1);
        await Settle(world, seam, null, 1);
        if (!QDELETED(thing))
            Tell(world, place);
        return true;
    }

    /// <summary>The loose things that fall or slide by themselves: where each is now (tiles), its level, and how high over the floor (tile pixels).</summary>
    internal static IEnumerable<(obj Thing, double X, double Y, int Z, double Lift)> UnderWay(World world)
    {
        const double tile = MotionMath.SubunitsPerTile;
        foreach (LoosePlace place in Seam.Of(world).Things.Values)
            if (MotionStep.IsUnderWay(in place.State))
                yield return (place.Thing, place.State.X / tile, place.State.Y / tile, place.State.Z, place.State.Height / tile * FlightArc.PixelsPerTile);
    }
}
