using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV2059): the items (and big things without a box of their own) that drift or were thrown without weight and are far from everybody are looked at once in a while (FarDrift). A tick costs nothing for them.
public sealed partial class FlightSeam
{
    // Those of _bodies that a tick looks at, and the others by the tick that wakes them.
    private readonly SortedSet<long> _awake = new();
    private readonly Dictionary<long, List<Body>> _asleep = new();

    private void Keep(Body body)
    {
        body.WakesAt = 0;
        _bodies[body.Thing.dm_id] = body;
        _awake.Add(body.Thing.dm_id);
    }

    private void Release(long id)
    {
        _bodies.Remove(id);
        _awake.Remove(id);
    }

    // The naps that are over with this tick, and those near which somebody arrived.
    private void WakeUp(World world)
    {
        if (_asleep.Count == 0)
            return;
        if (_asleep.Remove(world.Tick, out List<Body> due))
        {
            foreach (Body body in due)
                if (body.WakesAt == world.Tick && Drives(body))
                    _awake.Add(body.Thing.dm_id);
        }
        FarDrift far = FarDrift.Of(world);
        if (!far.HasArrivals(world))
            return;
        foreach (Body body in _asleep.Values.SelectMany(bodies => bodies))
        {
            if (body.WakesAt == 0 || !Drives(body))
                continue;
            (double x, double y, double lift) = body.Arc.At(world.Tick);
            if (far.IsNearArrival(x, y, body.Arc.Z + lift / LevelPixels))
                _awake.Add(body.Thing.dm_id);
        }
    }

    // The tick until which nothing can happen to a body, as it drifts at an even speed and is lonely; 0 when it has to be looked at in every tick.
    private long NapsUntil(World world, Body body)
    {
        FlightArc arc = body.Arc;
        if (body.Thing is not obj thing || body.Force != null || body.Drift != null || body.Gusts || body.Again || body.HeldX != 0 || body.HeldY != 0
            || !arc.IsMoving || arc.Gravity != 0f || arc.RampTicks > 0f && world.Tick < arc.StartTick + arc.RampTicks
            || !OpenSpace.Has(arc.Z) || IsHole(thing) || thing.pulledby != null || thing.throwing != body.Throw)
            return 0;
        (double x, double y, double lift) = arc.At(world.Tick);
        (double vx, double vy, double vl) = arc.VelocityAt(world.Tick);
        long until = FarDrift.Of(world).WakesAt(world, thing.dm_id, (x, y, arc.Z + lift / LevelPixels), (vx, vy, vl / LevelPixels));
        return until != 0 && !truthy(thing.has_gravity()) ? until : 0;
    }

    // What flies through open space is fixed to nothing there, a railing, a grille or a cable that lost its floor (and would count as something built: OpenSpace.IsBuilt).
    private static async DmTask ComeLoose(atom_movable am)
    {
        if (am is obj { anchored: not 0, loc: turf_open_space })
            await am.set_anchored(Dm.FALSE);
    }

    // A body goes on for this tick. A lonely one goes to sleep instead; one that slept is where it came to meanwhile, and sleeps on or goes on by itself.
    private async DmTask GoOn(World world, Body body)
    {
        atom_movable am = body.Thing;
        await ComeLoose(am);
        if (body.WakesAt != 0 && !await Resume(world, body))
            return;
        if (!Nap(world, body))
            await Advance(body, world.Tick);
    }

    // What slept is where it came to meanwhile. False when the seam has it no more.
    private async DmTask<bool> Resume(World world, Body body)
    {
        atom_movable am = body.Thing;
        long now = Math.Min(world.Tick, body.WakesAt); // (SSthrowing may come to it later: from there on it goes by itself)
        (body.WakesAt, body.Clock, body.Next) = (0, now, now);
        _awake.Add(am.dm_id);
        if (QDELETED(am) || am.loc is not turf here)
        {
            Drop(body);
            return false;
        }
        (double x, double y, double lift) = body.Arc.At(body.Clock);
        (int tileX, int tileY) = ((int)Math.Round(x), (int)Math.Round(y));
        if (body.Throw is { } tt)
            tt.dist_travelled += Math.Max(Math.Abs(tileX - here.dm_grid_x), Math.Abs(tileY - here.dm_grid_y)); // (tg counts its steps, also those across)
        int levels = (int)Math.Floor(lift / LevelPixels);
        if (levels != 0)
        {
            (double vx, double vy, double vl) = body.Arc.VelocityAt(body.Clock);
            Restart(body, x, y, body.Arc.Z + levels, lift - levels * LevelPixels, vx, vy, vl, 0);
        }
        float inertia = am.inertia_moving;
        (body.Bridging, am.inertia_moving) = (true, Dm.TRUE); // (tg's Moved starts no drift of its own beside the slide)
        try
        {
            await FarDrift.TakeTo(am, tileX, tileY, body.Arc.Z);
        }
        finally
        {
            (body.Bridging, am.inertia_moving) = (false, inertia);
        }
        return Drives(body);
    }

    // A lonely body goes to sleep. False for one that has to be looked at.
    private bool Nap(World world, Body body)
    {
        if (body.Throw != null && body.Force is { } past && !past.Acts(world, LocomotionSeam.Seam.Of(world)))
            body.Force = null; // (a throw keeps what blew when it began)
        body.WakesAt = NapsUntil(world, body);
        if (body.WakesAt == 0)
            return false;
        _awake.Remove(body.Thing.dm_id);
        if (!_asleep.TryGetValue(body.WakesAt, out List<Body> then))
            _asleep[body.WakesAt] = then = new List<Body>();
        then.Add(body);
        return true;
    }
}
