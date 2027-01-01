using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV416): the wind and gravity pulls carry a thing as they carry a body (LocomotionSeam.Wind): it takes on their speed evenly and keeps it while they last, then the
// floor's friction stops it, or it flies on where it is weightless, and there a push has it float off the same way, at the speed of tg's drift. tg steps it a tile once an air
// pass, once a pull or once in a drift's delay: a jump and a pause each time. Every tile it comes to is
// still tg's own Move, asked for before the thing is drawn there. An item goes anywhere and asks where its side would touch a wall. A loose thing goes by its own box
// (LocomotionSeam.Slides.cs). What else fills its tile (a machine or a girder torn off the floor, a window, a vehicle) goes tg's own way over the tiles' middles: it asks for the
// next tile a little before the middle of its own, so where it is refused it brakes onto that middle and is never drawn inside a wall, it turns only near a middle, and it comes to
// rest in one.

public sealed partial class FlightSeam
{
    /// <summary>In how many ticks a slide takes on another speed.</summary>
    public const float TakeTicks = 10f;

    // In how many ticks a singularity slows down before what stops it.
    private const float EaseTicks = 5f;

    /// <summary>How often (ticks) what carries a thing is looked at again; a push, a pull and a new tile have it looked at at once.</summary>
    public const int LookTicks = 10;

    // DV2055: how often (ticks) an item in the rush of a breach turns to it, the least that lifts one (tiles a tick), the lowest height it flies at and how fast it comes to that (pixels
    // a tick).
    private const int GustTicks = 4;
    private const double GustPace = 0.02, GustPixels = 6, MostRise = 1.5;

    // How far (tiles) before the middle of its tile a big thing asks for the next one, and how far off the middle of the other axis it may be then.
    private const double BrakeWay = 0.2, TurnWay = 0.3;

    // How often a slide asks again for a tile that something loose is on, a tick later each time: that may be on its way too.
    private const int MostTries = 4;

    // A speed that differs from the one a segment was made for by less than this share is no reason for another segment.
    private const double SameShare = 0.08;

    // The speed at which a thing sets off that is where it cannot stay, and the speed that is none (tiles a tick).
    private const double SettleSpeed = 0.05, NoSpeed = 1e-3;

    // Nearer than this (tiles) to a middle is in it. An item farther than the second from the middle of its tile is over the next one, and goes on until it is within the third.
    private const double There = 1e-3, OffTile = 0.49, OnTile = 0.45;

    // The things pushed since the last flight phase, in their order: a pull takes the nearest first, so it has left its tile when the one behind it asks for that.
    private readonly List<long> _pushed = new();

    /// <summary>
    /// What the wind and pulls do to <paramref name="thing"/>, which they carry from now on. Null for what tg goes on to step: no object, an effect or a shot with a motion of its
    /// own, a thing somebody drags, one on no turf.
    /// </summary>
    internal static LocomotionSeam.Force ForceOn(atom_movable thing, bool blows) => Hold(thing, blows) is { } body ? body.Force ??= new LocomotionSeam.Force() : null;

    /// <summary>
    /// tg's newtonian_move of <paramref name="thing"/>: the push adds to the speed it floats at (<see cref="LocomotionSeam.Pushed"/>), or it floats on from the end of its throw at what the
    /// push gives. <paramref name="unit"/>: the speed of one newton (tiles a tick). False for what the seam does not carry: tg's own loop steps that.
    /// </summary>
    internal static bool Float(atom_movable thing, (double X, double Y, double Z) way, float newtons, float? most, double unit)
    {
        if (Hold(thing) is not { } body)
            return false;
        if (body.Bridging && body.Throw == null)
            return true; // (a tile of its own way is no push)
        (double vx, double vy, _) = body.Throw != null ? default : body.Drift is { } to ? (to.X, to.Y, 0) : body.Arc.VelocityAt(body.Clock);
        (vx, vy, _) = LocomotionSeam.Pushed((vx, vy, 0), way, newtons, most, unit);
        body.Drift = (vx, vy);
        return true;
    }

    /// <summary>From now on <paramref name="thing"/> floats at this speed (tiles a tick), whatever it had. False for what the seam does not carry.</summary>
    internal static bool Float(atom_movable thing, double vx, double vy)
    {
        if (Hold(thing) is not { } body)
            return false;
        body.Drift = (vx, vy);
        return true;
    }

    // The body of a thing something pushes, looked at again in the next flight phase; null for what ForceOn leaves to tg. `blows`: see LocomotionSeam.TryBody.
    private static Body Hold(atom_movable thing, bool blows = false)
    {
        if (thing is not obj || thing is obj_effect or obj_projectile || QDELETED(thing) || thing.loc is not turf here || Dm.truthy(thing.pulledby))
            return null;
        World world = World.Current;
        FlightSeam seam = Of(world);
        if (!seam._bodies.TryGetValue(thing.dm_id, out Body body))
        {
            FlightArc was = thing.dm_flight;
            (double x, double y, double lift) = LiesAt(world, thing);
            if (!was.IsNone && was.Z == (int)here.z)
                (x, y, lift) = was.At(world.Tick);
            body = new Body { Thing = thing, Kind = Kind.Slide, Clock = world.Tick, Unmoved = !was.IsMoving, Arc = FlightArc.Rest(world.Tick, (float)x, (float)y, (int)here.z, (float)lift) };
            seam.Keep(body);
        }
        if (blows && seam._work.Items.IsOver && body.Next > world.Tick && body.Force is { } force && force.Acts(world, LocomotionSeam.Seam.Of(world)))
            return body;
        (body.HeldX, body.HeldY, body.Tries, body.Next) = (0, 0, 0, world.Tick); // it tries again what stood in its way
        seam._pushed.Add(thing.dm_id);
        return body;
    }

    /// <summary>What comes to lie on a flight of stairs does not stay there: it slides down it.</summary>
    internal static void SlipOff(obj_item item)
    {
        if (item.loc is turf here && !Of(World.Current).IsFlying(item) && IsOnSlope(item, here))
            Hold(item);
    }

    private static bool IsOnSlope(atom_movable am, turf here)
        => am is obj_item && !Dm.truthy(am.anchored) && LocomotionSeam.SlopeOn(World.Current, (int)here.x, (int)here.y, (int)here.z) != default && Dm.truthy(am.has_gravity(here));

    /// <summary>Where the seam moves <paramref name="thing"/> along now (tiles); false when it does not.</summary>
    public bool TryPlace(atom_movable thing, out double x, out double y)
    {
        (x, y) = (0, 0);
        if (!_bodies.TryGetValue(thing.dm_id, out Body body))
            return false;
        (x, y, _) = body.Arc.At(body.Clock);
        return true;
    }

    // Whether it stands in its tile's middle only: neither an item nor a body, nor a singularity, which goes through everything.
    private static bool Fills(atom_movable am) => am is not obj_item && !IsHole(am) && !(am is mob_living mob && LocomotionSeam.HasCapsule(World.Current, mob));

    // Whether it slows down before what stops it (a containment field) instead of running into it.
    private static bool IsHole(atom_movable am) => am is obj_singularity or obj_narsie;

    // From here on it slides, at the speed it has.
    private static void Slides(Body body, double x, double y, int z, double lift, double vx, double vy)
    {
        (body.Kind, body.Next, body.Turn) = (Kind.Slide, body.Clock, body.Clock);
        body.Arc = new FlightArc(body.Clock, (float)x, (float)y, z, (float)lift, (float)vx, (float)vy, 0f, 0f); // (Steer sends its own)
    }

    // Follows a slide to `until`: nothing is done between two of its events.
    private async DmTask Slide(Body body, double until)
    {
        atom_movable am = body.Thing;
        for (int guard = 0; guard < 64 && body.Next <= until; guard++)
        {
            body.Clock = Math.Max(body.Clock, body.Next);
            (double x, double y, _) = body.Arc.At(body.Clock);
            if (QDELETED(am) || am.loc is not turf here || Dm.truthy(am.pulledby) || body.Arc.Z != (int)here.z || Math.Abs(x - here.x) > 1.5 || Math.Abs(y - here.y) > 1.5)
            {
                Drop(body); // tg moved it, or somebody took hold of it
                return;
            }
            if (!await Steer(body))
                return;
            if (!body.Arc.IsMoving && !body.Again)
            {
                await Rest(body);
                if (!Drives(body))
                    return;
            }
        }
        body.Next = Math.Max(body.Next, Math.BitIncrement(until));
        body.Clock = until;
        PlaceCapsule(body);
    }

    // DEVIATION(DV2055): the rush of a breach has an item off the floor and takes it along through the air, over tables too, up and down where the air goes so; every few ticks it turns
    // to the wind where it is. True while it does so. When that is over it falls, or flies on where it weighs nothing.
    private bool Gust(Body body, turf here)
    {
        atom_movable am = body.Thing;
        World world = World.Current;
        if (body.Force is { } past && !past.Acts(world, LocomotionSeam.Seam.Of(world)))
            body.Force = null; // (or what the wind blew out would be looked at for as long as it drifts)
        if (!body.Gusts && (body.Force == null || am is not obj_item))
            return false;
        _work.Count(UpdateBudget.Work.ItemInWind);
        (double x, double y, double lift) = body.Arc.At(body.Clock);
        (double vx, double vy, double vl) = body.Arc.VelocityAt(body.Clock);
        (double X, double Y, double Z)? rush = body.Force is { } force ? LocomotionSeam.RushOn(world, am, force, Math.Clamp(x, here.x - OffTile, here.x + OffTile), Math.Clamp(y, here.y - OffTile, here.y + OffTile), (int)here.z) : null;
        (double toX, double toY, double toZ) = rush ?? default;
        (toX, toY) = (Carried(toX, vx, body.HeldX, false), Carried(toY, vy, body.HeldY, false));
        if (Math.Abs(toX) + Math.Abs(toY) + Math.Abs(toZ) < GustPace)
        {
            if (body.Gusts)
            {
                body.Gusts = false;
                Restart(body, x, y, body.Arc.Z, lift, vx, vy, vl, Dm.truthy(am.has_gravity(here)) ? Gravity(world) : 0);
            }
            return false;
        }
        if (body.Kind == Kind.Slide)
            (body.Kind, lift) = (Kind.Fall, lift + StairsLift(here, x, y));
        int wait = _work.Items.Next(world, am.dm_id, GustTicks, (x, y, here.z));
        // where the air goes along the floor it flies at a height of its own over that (or over a table's top), up to that of a hole's middle
        double floor = FloorLift(here, am), height = floor + GustPixels * (1 + am.dm_id % 5 * 0.5), rises = 2 * Math.Abs(toZ) > Math.Abs(toX) + Math.Abs(toY) ? toZ * LevelPixels : Math.Clamp((height - lift) / Math.Max(LookTicks, wait), -MostRise, MostRise);
        if (rises < 0 && lift <= floor + Epsilon && !(lift <= Epsilon && OpenSpace.Below(here) is turf below && Dm.truthy(am.can_z_move(DOWN, here, below, 0))))
            (rises, vl) = (0, 0); // (air that goes down takes it along the floor: pressed against that it would land and rise without an end; as Floor, a table over a hole holds it)
        double takes = 1 - Math.Pow(0.5, wait / (double)GustTicks); // (half of the difference at each look, if none waits)
        (body.Gusts, body.Next) = (true, body.Clock + wait);
        Restart(body, x, y, (int)here.z, lift, vx + (toX - vx) * takes, vy + (toY - vy) * takes, vl + (rises - vl) * takes, 0);
        return true;
    }

    private bool Drives(Body body) => _bodies.TryGetValue(body.Thing.dm_id, out Body live) && ReferenceEquals(live, body);

    // What its slide does from this point on: tg's Move into the tile it comes to, the speed that carries it, or a stop. False when it does not slide any more: it fell, it is gone.
    private async DmTask<bool> Steer(Body body)
    {
        _work.Count(UpdateBudget.Work.Sliding);
        World world = World.Current;
        LocomotionSeam.Seam seam = LocomotionSeam.Seam.Of(world);
        atom_movable am = body.Thing;
        bool fills = Fills(am), hole = IsHole(am), waits;
        double Brakes(double v, double to) => hole ? Math.Max(Math.Abs(v), Math.Abs(to)) * EaseTicks / 2 : 0;
        double x, y, lift, toX, toY;
        (double vx, double vy, _) = body.Arc.VelocityAt(body.Clock);
        if (body.Again)
            (body.Again, body.HeldX, body.HeldY) = (false, 0, 0);
        for (int guard = 0; ; guard++)
        {
            var here = (turf)am.loc;
            if (Gust(body, here))
                return false; // it is off the floor
            (x, y, lift) = body.Arc.At(body.Clock);
            bool weightless = !Dm.truthy(am.has_gravity(here));
            double Stopped(double speed)
            {
                (double back, body.Turn) = (weightless ? Bounced(speed) : 0, body.Clock);
                if (back != 0)
                    body.Drift = null;
                return back;
            }
            if (!fills && !hole && body.HeldX != 0 && body.HeldX == Math.Sign(vx))
                vx = Stopped(vx);
            if (!fills && !hole && body.HeldY != 0 && body.HeldY == Math.Sign(vy))
                vy = Stopped(vy);

            body.Blown = weightless && (body.Blown || Dm.num(Dm.world.time) - am.dm_blown_at <= atom_movable.BlownWindow);
            bool floats = weightless && (body.Blown || !Dm.truthy(await am.Process_Spacemove(DirOf(Math.Sign(vx), Math.Sign(vy)), Dm.TRUE)));
            (toX, toY) = (0, 0);
            if (body.Force is { } force && !force.Acts(world, seam))
                body.Force = null;
            else if (body.Force != null)
            {
                double least = floats ? MotionMath.SubunitsPerTile * MotionMath.TickDeciseconds / LocomotionSeam.InertiaDelayFromRest(am) : 0;
                (toX, toY) = LocomotionSeam.SpeedOf(world, seam, am, body.Force, Within(x, here.x), Within(y, here.y), (int)here.z, least, fills);
                (toX, toY) = (toX / MotionMath.SubunitsPerTile, toY / MotionMath.SubunitsPerTile);
            }
            if ((toX, toY) == (0, 0) && am is obj_item && !weightless)
                (toX, toY) = LocomotionSeam.SlopeOn(world, (int)here.x, (int)here.y, (int)here.z);
            if (!floats || Math.Abs(toX) >= NoSpeed || Math.Abs(toY) >= NoSpeed)
                body.Drift = null;
            else if (body.Drift is not { } drift || Math.Abs(drift.X - vx) < NoSpeed && Math.Abs(drift.Y - vy) < NoSpeed)
                (toX, toY, body.Drift) = (vx, vy, null); // nothing stops it
            else
            {
                (toX, toY) = drift;
                body.Drift = (Carried(toX, vx, body.HeldX, false), Carried(toY, vy, body.HeldY, false)); // (what holds it takes that speed)
            }
            (toX, toY) = (Carried(toX, vx, body.HeldX, fills), Carried(toY, vy, body.HeldY, fills));

            (double offX, double offY) = (x - here.x, y - here.y);
            bool ends = fills && toX == 0 && toY == 0;
            int askX = ends ? Ends(am, here, offX, vx, body.HeldX, 1, 0) : Asks(offX, vx, toX, fills, body.FarX, Brakes(vx, toX));
            int askY = ends ? Ends(am, here, offY, vy, body.HeldY, 0, 1) : Asks(offY, vy, toY, fills, body.FarY, Brakes(vy, toY));
            (askX, askY) = (hole && askX == body.HeldX ? 0 : askX, hole && askY == body.HeldY ? 0 : askY);
            waits = fills && (askX != 0 && askY == 0 && Math.Abs(offY) > TurnWay || askY != 0 && askX == 0 && Math.Abs(offX) > TurnWay);
            if (waits)
                (toX, toY) = (askX != 0 ? 0 : toX, askY != 0 ? 0 : toY); // it does not cut the corner
            if (waits || askX == 0 && askY == 0 || guard == 4)
                break;
            if (!await Enter(body, here, askX, askY, weightless, vx, vy))
                return false;
        }

        var on = (turf)am.loc;
        double turnX = toX - body.AimX, turnY = toY - body.AimY;
        if (body.Clock >= body.Turn - Epsilon || Math.Sqrt(turnX * turnX + turnY * turnY) > SameShare * Math.Sqrt(toX * toX + toY * toY))
        {
            (body.AimX, body.AimY) = (toX, toY);
            float take = hole && (body.HeldX != 0 || body.HeldY != 0) ? EaseTicks : TakeTicks;
            body.Arc = fills ? ToMiddle(body, on, x, y, lift, vx, vy, toX, toY)
                : Loosely(body, on, x, y, lift, vx, vy, toX, toY, hole ? Math.Max(NoSpeed, Math.Sqrt(vx * vx + vy * vy)) / take : Friction(world), take);
            body.Unmoved &= !body.Arc.IsMoving;
            if (!body.Unmoved && (body.Arc.IsMoving || body.Again))
                SetArc(am, body.Arc);
        }

        FlightArc arc = body.Arc;
        body.Next = Math.Min(body.Turn, body.Force != null ? body.Clock + _work.Items.Next(world, am.dm_id, LookTicks, (x, y, arc.Z)) : double.PositiveInfinity);
        if (waits)
            body.Next = Math.Min(body.Next, body.Clock + 2);
        if (body.Again)
            body.Next = Math.Min(body.Next, body.Clock + body.Tries);
        foreach (int way in (ReadOnlySpan<int>)[1, -1])
        {
            if (hole ? body.HeldX != way : !fills || Math.Sign(toX) == way)
                body.Next = Math.Min(body.Next, arc.StartTick + WhenAt(body.Clock - arc.StartTick, way * (arc.X0 - on.x), way * arc.VX, way * arc.ToX, arc.RampTicks, AskAt(fills, body.FarX == way, Brakes(vx, toX))));
            if (hole ? body.HeldY != way : !fills || Math.Sign(toY) == way)
                body.Next = Math.Min(body.Next, arc.StartTick + WhenAt(body.Clock - arc.StartTick, way * (arc.Y0 - on.y), way * arc.VY, way * arc.ToY, arc.RampTicks, AskAt(fills, body.FarY == way, Brakes(vy, toY))));
        }
        return true;
    }

    // Where it is on one axis (subunits), for the wind there: at its tile's very edge still on that tile.
    private static int Within(double at, double tile) => MotionMath.Quantize((float)(Math.Abs(at - tile) <= 0.5 + There ? Math.Clamp(at, tile - OffTile, tile + OffTile) : at));

    // The speed that carries it on one axis: none against what holds it; a big thing that goes the other way comes to a stop in a middle first.
    private static double Carried(double to, double v, int held, bool fills)
        => Math.Abs(to) < NoSpeed || held != 0 && held == Math.Sign(to) || fills && Math.Abs(v) > NoSpeed && v * to < 0 ? 0 : to;

    // How far past the middle of its tile a slide asks for the next tile: at the edge itself where there is open space below. `brake`: how much sooner, to come to a stop there.
    private static double AskAt(bool fills, bool far, double brake = 0) => far ? 0.5 : fills ? -BrakeWay : 0.5 - WallMargin - brake;

    // Which way a slide asks for its next tile on one axis, `off` from its tile's middle; 0 for not yet. A big thing goes only where it is carried, an item wherever it slides.
    private static int Asks(double off, double v, double to, bool fills, int far, double brake)
    {
        int way = Math.Sign(fills || Math.Abs(v) < NoSpeed ? to : v);
        return way != 0 && way * off >= AskAt(fills, far == way, brake) - There ? way : 0;
    }

    // Which way a big thing that nothing carries any more goes on to the next tile on one axis (`east`, `north`): where the middle of its own is too near to brake evenly onto it.
    private static int Ends(atom_movable am, turf here, double off, double v, int held, int east, int north)
    {
        int way = Math.Sign(v);
        return Math.Abs(v) > SettleSpeed / 2 && way != held && -way * off < Math.Abs(v) * TakeTicks / 2 - There
            && get_step(here, DirOf(way * east, way * north)) is turf next && !OpenBelow(am, next) ? way : 0;
    }

    // The next segment of a big thing: on an axis that nothing carries it goes on toward the middle of its tile and brakes evenly onto that at the end.
    private static FlightArc ToMiddle(Body body, turf on, double x, double y, double lift, double vx, double vy, double toX, double toY)
    {
        double ticks = TakeTicks, turn = double.PositiveInfinity;
        // the time an even braking from here on takes (0: it is carried on this axis, or in the middle)
        double Brakes(double to, double way, double v)
        {
            if (to != 0 || Math.Abs(way) < There)
                return 0;
            double time = Math.Max(CentreTicks, 2 * Math.Abs(way) / Onward(way, v));
            ticks = Math.Min(ticks, time);
            turn = Math.Min(turn, time > TakeTicks + 1 ? (time - TakeTicks) / 2 : time);
            return time;
        }
        (double wayX, double wayY) = (on.x - x, on.y - y);
        (double ticksX, double ticksY) = (Brakes(toX, wayX, vx), Brakes(toY, wayY, vy));
        body.Turn = body.Clock + turn;
        if (toX == 0 && toY == 0 && ticksX == 0 && ticksY == 0)
            return FlightArc.Rest(body.Clock, on.x, on.y, body.Arc.Z, (float)lift);
        (double At, double V, double To) Goes(double at, double v, double to, double way, double time)
            => to != 0 ? (at, v, to) : time == 0 ? (at + way, 0, 0) : (at, 2 * way / time, 2 * way / time * (time > TakeTicks + 1 ? 1 : 1 - ticks / time));
        (x, vx, toX) = Goes(x, vx, toX, wayX, ticksX);
        (y, vy, toY) = Goes(y, vy, toY, wayY, ticksY);
        return new FlightArc(body.Clock, (float)x, (float)y, body.Arc.Z, (float)lift, (float)vx, (float)vy, 0f, 0f, (float)toX, (float)toY, (float)ticks);
    }

    // The next segment of an item or a body: friction stops it where nothing carries it, but not before it is on its own tile.
    private static FlightArc Loosely(Body body, turf on, double x, double y, double lift, double vx, double vy, double toX, double toY, double friction, double take)
    {
        bool stops = toX == 0 && toY == 0;
        double ticks = stops ? Math.Sqrt(vx * vx + vy * vy) / friction : take;
        (double wayX, double wayY) = (toX == 0 ? Back(x - on.x) : 0, toY == 0 ? Back(y - on.y) : 0);
        if (stops && wayX == 0 && wayY == 0 && ticks * friction < NoSpeed)
        {
            body.Turn = double.PositiveInfinity;
            return FlightArc.Rest(body.Clock, (float)x, (float)y, body.Arc.Z, (float)lift);
        }
        ticks = Math.Max(ticks, Math.Max(wayX == 0 ? 0 : 2 * Math.Abs(wayX) / Onward(wayX, vx), wayY == 0 ? 0 : 2 * Math.Abs(wayY) / Onward(wayY, vy)));
        if (wayX != 0 && vx * ticks / 2 / wayX < 1)
            vx = 2 * wayX / ticks;
        if (wayY != 0 && vy * ticks / 2 / wayY < 1)
            vy = 2 * wayY / ticks;
        body.Turn = stops || wayX != 0 || wayY != 0 ? body.Clock + ticks : double.PositiveInfinity;
        return new FlightArc(body.Clock, (float)x, (float)y, body.Arc.Z, (float)lift, (float)vx, (float)vy, 0f, 0f, (float)toX, (float)toY, (float)ticks);
    }

    // The way onto its own tile on one axis, for an item `off` from the middle of it.
    private static double Back(double off) => Math.Abs(off) <= OffTile ? 0 : Math.Sign(off) * OnTile - off;

    // The speed on its way to a point: the one it has, if it has any that way.
    private static double Onward(double way, double v) => v * Math.Sign(way) > 5 * NoSpeed ? Math.Abs(v) : SettleSpeed;

    // When, in a segment's own ticks from `from` on, it comes to `reach` past the middle of its tile on one axis, going up (infinity: never). It starts `p0` past the middle.
    private static double WhenAt(double from, double p0, double v, double to, double ramp, double reach)
    {
        if (ramp <= 0)
            return double.PositiveInfinity; // at rest
        double a = (to - v) / ramp;
        double Place(double t) => p0 + (t < ramp ? v * t + a * t * t / 2 : (v + to) / 2 * ramp + to * (t - ramp));
        // from when on it goes up (slower than NoSpeed it does not: Asks would not ask for that tile, and it would be looked at again at once, for ever)
        double start = (from < ramp ? v + a * from : to) >= NoSpeed ? from : from < ramp && to > 0 ? Math.Max(from, -v / a) : double.PositiveInfinity;
        if (double.IsPositiveInfinity(start) || Place(start) >= reach - Epsilon)
            return start;
        double root = v * v + 2 * a * (reach - p0), when = Math.Abs(a) < 1e-12 ? (reach - p0) / v : root >= 0 ? (Math.Sqrt(root) - v) / a : double.PositiveInfinity;
        return when <= ramp ? Math.Max(start, when) : to > 0 ? Math.Max(start, ramp + (reach - Place(ramp)) / to) : double.PositiveInfinity;
    }

    internal static float DirOf(int dirX, int dirY) => (dirX > 0 ? EAST : dirX < 0 ? WEST : 0) + (dirY > 0 ? NORTH : dirY < 0 ? SOUTH : 0);

    // tg's Move into the next tile on one axis or both; a way it does not get is held until the next push. False when the thing slides on here no more: it falls, or is gone.
    private async DmTask<bool> Enter(Body body, turf from, int dirX, int dirY, bool weightless, double vx, double vy)
    {
        _work.Count(UpdateBudget.Work.Tile);
        atom_movable am = body.Thing;
        float dir = DirOf(dirX, dirY);
        (double x, double y, double lift) = body.Arc.At(body.Clock);
        double high = weightless ? lift : lift + StairsLift(from, x, y); // over the level's floor
        if (get_step(from, dir) is turf to && (weightless || !IsBesideStairs(to, x, y, high)))
        {
            if (!weightless && (dirX != 0 && body.FarX != dirX || dirY != 0 && body.FarY != dirY) && OpenBelow(am, to))
            {
                (body.FarX, body.FarY) = (dirX != 0 ? dirX : body.FarX, dirY != 0 ? dirY : body.FarY); // it goes on to the edge of a hole before it falls in (each way by itself: at a corner both sides may be open)
                return true;
            }
            float inertia = am.inertia_moving;
            (body.Bridging, am.inertia_moving) = (true, TRUE); // (tg's Moved starts no drift of its own beside the slide)
            try
            {
                await am.Move(to, dir);
            }
            finally
            {
                (body.Bridging, am.inertia_moving) = (false, inertia);
            }
        }
        if (!Drives(body) || Dm.truthy(am.throwing))
            return false; // (what it came to threw it)
        if (QDELETED(am) || am.loc is not turf now)
        {
            Drop(body);
            return false;
        }
        (body.FarX, body.FarY) = (0, 0);
        int wentX = (int)(now.x - from.x), wentY = (int)(now.y - from.y), fell = (int)(from.z - now.z);
        if (Climbed(now, get_step(from, DirOf(wentX, wentY)) as turf))
        {
            (body.Arc, body.Turn, body.Tries) = (new FlightArc(body.Clock, (float)x, (float)y, (int)now.z, 0f, (float)vx, (float)vy, 0f, 0f), body.Clock, 0);
            return true;
        }
        bool astray = wentX != 0 && wentX != dirX || wentY != 0 && wentY != dirY;
        if (astray || fell != 0 && LevelsBelow(now, get_step(from, DirOf(wentX, wentY)) as turf) == 0)
        {
            // tg took it elsewhere (a teleporter, the end of a space level): a weightless thing goes on from there
            if (!weightless)
            {
                Drop(body);
                return false;
            }
            (body.Arc, body.Turn) = (new FlightArc(body.Clock, now.x, now.y, (int)now.z, (float)lift, (float)vx, (float)vy, 0f, 0f), body.Clock);
            return true;
        }
        (double edgeX, double edgeY) = (x + dirX * WallMargin, y + dirY * WallMargin); // (it asks for the next tile that much before it is there: at the foot of stairs it is still on them)
        double drop = weightless ? 0 : StairsLift(from, edgeX, edgeY) - StairsLift(now, edgeX, edgeY);
        if (fell > 0 || !ReferenceEquals(now, from) && Dm.truthy(am.has_gravity(now)) && (lift + drop > FloorLift(now, am) + 0.5 || OpenBelow(am, now)))
        {
            Fall(body, x, y, high + fell * LevelPixels, vx, vy, 0, now); // over open space, off a table or the side of stairs, or into gravity from a height
            return false;
        }
        (int heldX, int heldY) = (wentX != dirX ? dirX : 0, wentY != dirY ? dirY : 0);
        if (heldX == 0 && heldY == 0)
        {
            body.Tries = 0;
            return true;
        }
        (body.HeldX, body.HeldY) = (heldX != 0 ? heldX : body.HeldX, heldY != 0 ? heldY : body.HeldY);
        if (body.Tries < MostTries && (heldX != 0 && MayClear(am, now, heldX, 0) || heldY != 0 && MayClear(am, now, 0, heldY)))
            (body.Again, body.Tries) = (true, body.Tries + 1);
        return true;
    }

    // Whether something that can move stands on the next tile, in the way of a thing.
    private bool MayClear(atom_movable am, turf from, int dirX, int dirY)
        => get_step(from, DirOf(dirX, dirY)) is turf next && Dm.each<atom_movable>(next).Any(a => (Dm.truthy(a.density) || LocomotionSeam.Obstructs(a, am))
            && (!Dm.truthy(a.anchored) || _bodies.ContainsKey(a.dm_id)));
}
