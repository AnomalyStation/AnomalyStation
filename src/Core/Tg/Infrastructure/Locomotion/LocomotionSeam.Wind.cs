using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV357): the space wind and gravity pulls carry a body continuously. tg steps it a tile now and then (experience_pressure_difference's step once an air pass,
// LINDA_turf_tile.dm:410; the singularity's, the gravitational anomaly's, the vortex's, the supermatter's and the HFR's step_towards): a jump and a pause each time, and no
// client can foresee it. Here they are a speed that the body takes on and loses evenly (Motion.Flow), a knot of which is set a period before it acts, so that its client
// predicts it exactly; the body's own wish is added, so it can lean against it. A weightless body with nothing to hold on to gets at least the speed of tg's drift, has no
// drift beside the flow while it lasts, and drifts on when it ends.

public static partial class LocomotionSeam
{
    /// <summary>
    /// The largest share of tg's chance to be pushed (its <c>move_prob</c>, percent) that counts toward the wind's speed: tg's pass pushes
    /// at most a tile, at 100; four tiles a pass (8 tiles a second) let a strong wind outrun a running mob, a weaker one be walked against.
    /// </summary>
    public const float MaxWindProb = 400f;

    /// <summary>A gravity pull's pace before its own is measured (ticks a tile): the singularity's step every 1.5 s.</summary>
    public const int DefaultPullTicks = 30;

    /// <summary>The longest pace a gravity pull is measured at (ticks a tile); its steps further apart than that are separate pulls.</summary>
    public const int MaxPullTicks = 60;

    // What the wind and a pull do to a body.
    internal sealed class Force
    {
        // The wind's last push: its speed (subunits a tick) and the count of SSair's finished passes when it blew.
        internal float WindSpeed;
        internal long WindCycle;

        // The pull: what it goes out from, its tile, its speed (subunits a tick), the tick of its last step and the tick it ends.
        internal long PullBy;
        internal int PullX, PullY, PullZ;
        internal float PullSpeed;
        internal long PullTick, PullUntil;

        internal bool Acts(World world, Seam seam)
            => WindSpeed > 0f && WindCycle >= seam.WindCycles - 1 && seam.Winds.Count > 0 || PullSpeed > 0f && world.Tick <= PullUntil;

        internal void Hash(ref StateHasher h)
        {
            if (WindSpeed == 0f && PullSpeed == 0f)
                return; // hashed only when set, as NoClip
            h.Add(0x5750);
            h.Add(WindSpeed);
            h.Add(WindCycle);
            h.Add(PullBy);
            h.Add(PullX);
            h.Add(PullY);
            h.Add(PullZ);
            h.Add(PullSpeed);
            h.Add(PullTick);
            h.Add(PullUntil);
        }
    }

    private static long WindKey(int x, int y, int z) => ((long)z << 40) | ((long)y << 20) | (uint)x;

    private static bool Cardinal(byte dir) => dir == MotionDir.North || dir == MotionDir.South || dir == MotionDir.East || dir == MotionDir.West;

    /// <summary>SSair's pressure pass is about to push the movables on <paramref name="turf"/>: its wind joins the pass's (a cardinal one only, DV179).</summary>
    public static void NoteWind(turf_open turf)
    {
        World world = World.CurrentOrNull;
        if (world == null || turf == null || !(turf.pressure_difference > 0))
            return;
        byte dir = (byte)Dm.num(turf.pressure_direction);
        if (Cardinal(dir))
            Seam.Of(world).NextWinds[WindKey((int)turf.x, (int)turf.y, (int)turf.z)] = (dir, turf.pressure_difference);
    }

    /// <summary>SSair finished a pass over <c>high_pressure_delta</c>: its wind is the wind until the next pass ends.</summary>
    public static void WindCycleEnd()
    {
        World world = World.CurrentOrNull;
        if (world == null)
            return;
        Seam seam = Seam.Of(world);
        if (seam.Winds.Count == 0 && seam.NextWinds.Count == 0)
            return; // calm: nothing to expire (and the hash of a world without wind stays as it was)
        seam.Winds = seam.NextWinds;
        seam.NextWinds = new();
        seam.WindCycles++;
    }

    /// <summary>
    /// tg's wind pushes <paramref name="moving"/> toward <paramref name="direction"/> with <paramref name="moveProb"/> percent (its
    /// <c>move_prob</c>) on a tile of <paramref name="difference"/> kPa: true when the bridge carries it (a body, <see cref="TryBody"/>), which then
    /// takes no tg step; the push holds through the next air pass. A thing goes a tile a pass at the most, as tg's step takes it.
    /// </summary>
    public static bool Blow(atom_movable moving, float direction, float difference, float moveProb)
    {
        byte dir = (byte)direction;
        if (!Cardinal(dir) || !TryBody(moving, out _, out Seam seam, out Force force, out float scale))
            return false;
        if (force == null || moving.loc is not turf on)
            return true;
        long key = WindKey((int)on.x, (int)on.y, (int)on.z);
        seam.Winds[key] = seam.NextWinds[key] = (dir, difference); // a push outside a pass (a test, an admin) blows its tile at once
        float waitTicks = Math.Max(1f, Dm.num(SSair?.wait) / MotionMath.TickDeciseconds); // a tile a pass at 100
        float most = moving is mob_living or obj_vehicle_sealed_mecha || moving is obj_vehicle_ridden { buckled_mobs: not null } ? MaxWindProb : 100f;
        force.WindSpeed = Math.Clamp(moveProb, 0f, most) / 100f / waitTicks * scale * MotionMath.SubunitsPerTile;
        force.WindCycle = seam.WindCycles;
        return true;
    }

    /// <summary>
    /// A gravity pull (tg's <c>step_towards(<paramref name="moving"/>, <paramref name="center"/>)</c>) of a body or a thing: true when
    /// it is carried toward the centre's tile (on another level, toward the point over or under it) at the pace the pull's steps come, and tg's step is not taken.
    /// </summary>
    public static bool Pull(atom_movable moving, atom center)
    {
        if (get_turf(center) is not turf t || !TryBody(moving, out World world, out _, out Force force, out float scale))
            return false;
        if (force == null)
            return true;
        long now = world.Tick, since = now - force.PullTick;
        if (force.PullSpeed == 0f || since != 0) // two pulls in one tick keep the pace
        {
            long pace = force.PullBy == center.dm_id && since > 0 && since <= MaxPullTicks ? since : DefaultPullTicks;
            force.PullSpeed = MotionMath.SubunitsPerTile / (float)pace * scale;
            force.PullUntil = now + pace + (pace + 1) / 2;
            force.PullTick = now;
            force.PullBy = center.dm_id;
        }
        (force.PullX, force.PullY, force.PullZ) = ((int)t.x, (int)t.y, (int)moving.z);
        return true;
    }

    /// <summary><see cref="Pull"/>, else tg's own <c>step_towards</c>.</summary>
    public static async DmTask<object> PullOrStep(atom_movable moving, atom center)
        => Pull(moving, center) ? Dm.TRUE : await Builtins.step_towards(moving, center);

    /// <summary>
    /// DEVIATION(DV416): tg's newtonian_move of a thing with no body of its own: it floats off in one motion (<see cref="FlightSeam.Float"/>), at the speed tg's drift loop steps it at.
    /// False where that loop has to: a mob, an exosuit, a vehicle that is driven, a room without the seam.
    /// </summary>
    public static bool Float(atom_movable thing, float angle, float newtons, float? most = null)
    {
        if (thing is not obj || World.CurrentOrNull is not { } world || Seam.Of(world) is not { Installed: true } seam || seam.Mechs.ContainsKey(thing.dm_id)
            || seam.Rides.TryGetValue(thing.dm_id, out RideCapsule ride) && ride.DriverId != 0)
            return false;
        if (most != null || thing.dm_flight.IsMoving)
            newtons = Math.Clamp(newtons / thing.inertia_force_weight, 0, most ?? INERTIA_FORCE_CAP); // tg's newtonian_impulse
        double radians = angle * Math.PI / 180;
        return FlightSeam.Float(thing, Math.Sin(radians), Math.Cos(radians), newtons < 0.1f ? 0 : MotionMath.TickDeciseconds / InertiaDelayFromRest(thing, newtons));
    }

    /// <summary>
    /// DEVIATION(DV2018): tg's singularity steps a tile when more than a second has passed since the last step, and drifts on that way, weightless, a tile every half second. Here
    /// that is one motion: it goes that way as fast as both together take it, at the pace of all that walks here. False in a room without the seam: tg steps it.
    /// </summary>
    internal static bool Roam(atom_movable hole, float dir)
    {
        const double stepTicks = 21;
        if (hole == null || World.CurrentOrNull is not { } world || Seam.Of(world) is not { Installed: true } seam)
            return false;
        int to = (int)dir;
        (int x, int y) = ((to >> 2 & 1) - (to >> 3 & 1), (to & 1) - (to >> 1 & 1));
        double way = Math.Sqrt(x * x + y * y);
        return way > 0 && FlightSeam.Float(hole, x / way, y / way, (way / stepTicks + MotionMath.TickDeciseconds / InertiaDelayFromRest(hole)) * seam.SpeedScale);
    }

    // What the wind or a pull takes hold of: a mob's own body, an exosuit's, its driver's for a vehicle that is driven, with what its speeds are scaled by; a thing by itself
    // (FlightSeam.Slides), at tg's own pace. No force for a mob that sits on something: that is pushed itself. False for what tg goes on to step, and for a body nothing holds
    // back (the dev noclip).
    private static bool TryBody(atom_movable moving, out World world, out Seam seam, out Force force, out float scale)
    {
        (world, seam, force, scale) = (World.CurrentOrNull, null, null, 1f);
        if (world == null || moving?.dm_loc_raw is not turf)
            return false;
        seam = Seam.Of(world);
        scale = seam.SpeedScale;
        switch (moving)
        {
            case obj_vehicle_sealed_mecha mech:
                force = seam.Mechs.GetValueOrDefault(mech.dm_id)?.Force;
                return force != null;
            case obj_vehicle_ridden vehicle:
                force = seam.Rides.TryGetValue(vehicle.dm_id, out RideCapsule r) && DriverCapsule(seam, r) is { } driver && driver.Id == r.DriverId ? driver.Force : null;
                if (force == null)
                    goto default;
                return true;
            case mob_living mob when seam.Capsules.TryGetValue(mob.dm_id, out Capsule c) && ReferenceEquals(c.Mob, mob) && !IsNoClip(mob):
                if (!Dm.truthy(mob.buckled))
                    (force, scale) = (c.Force, c.Scaled(scale));
                c.WakeUntil = Math.Max(c.WakeUntil, world.Tick + WakeTicks);
                return true;
            default:
                (force, scale) = (seam.Installed ? FlightSeam.ForceOn(moving) : null, 1f);
                return force != null;
        }
    }

    // What carries a body in its next step: at a knot of its flow, the knot after the next one is set to what the wind and a pull do to it now.
    private static async DmTask<Flow> FlowOf(World world, Seam seam, atom_movable body, Force force, MotionState state, bool weightless)
    {
        Flow flow = state.Flow;
        if (flow.Tick != 0 || !flow.Active && !force.Acts(world, seam))
            return flow;
        double speed = Math.Sqrt((double)flow.FromX * flow.FromX + (double)flow.FromY * flow.FromY) / Flow.Unit;
        var angle = (float)((Math.Atan2(flow.FromX, flow.FromY) * 180 / Math.PI + 360) % 360);
        bool floats = weightless && !Dm.truthy(await body.Process_Spacemove(speed > 0 ? Dm.num(angle2dir(angle)) : 0, Dm.TRUE));
        double drift = floats ? MotionMath.SubunitsPerTile * MotionMath.TickDeciseconds / InertiaDelayFromRest(body) : 0; // tg's from rest
        (double x, double y) = SpeedOf(world, seam, body, force, state.X, state.Y, state.Z, drift, steps: false);
        bool calm = x == 0 && y == 0;
        if (!floats || calm && !flow.Active)
            return flow.Toward(x, y);
        if (!flow.Active && body is mob_living mob)
        {
            (short east, short north) = DriftOf(mob);
            flow = Flow.Steady(east, north);
        }
        if (body.drift_handler != null)
            qdel(body.drift_handler);
        if (!calm || speed == 0)
            return flow.Toward(x, y);
        // Nothing stops it: as soon as it is as fast as a drift, tg's takes it on, by the force that gives it that speed (get_loop_delay the other way round).
        if (speed < drift - 1)
            return flow.Toward(drift / speed * flow.FromX / Flow.Unit, drift / speed * flow.FromY / Flow.Unit);
        var newtons = (float)((speed / drift - (1 - INERTIA_SPEED_COEF)) / INERTIA_SPEED_COEF);
        return Dm.truthy(await body.newtonian_move(angle, drift_force: newtons)) ? default : flow.Toward(0, 0);
    }

    // The speed (subunits a tick) the wind of its tile and a pull give a body or a thing at (atX, atY), subunits, each at least `least`. A pull goes straight to the centre,
    // or by tg's own `steps`, from tile to tile and across their corners, for what fills its tile.
    internal static (double X, double Y) SpeedOf(World world, Seam seam, atom_movable body, Force force, int atX, int atY, int z, double least, bool steps)
    {
        double x = 0, y = 0;
        if (force.WindSpeed > 0f && force.WindCycle >= seam.WindCycles - 1 && seam.Winds.TryGetValue(WindKey(MotionMath.TileOf(atX), MotionMath.TileOf(atY), z), out (byte Dir, float Difference) wind)
            && !(body.pressure_resistance > 0 && wind.Difference / body.pressure_resistance * 75 - 25 <= 25)) // tg's chance to push it there (PROBABILITY_OFFSET)
        {
            double speed = Math.Max(force.WindSpeed, least);
            (x, y) = wind.Dir switch { MotionDir.North => (0.0, speed), MotionDir.South => (0.0, -speed), MotionDir.East => (speed, 0.0), _ => (-speed, 0.0) };
        }
        if (force.PullSpeed > 0f && world.Tick <= force.PullUntil && force.PullZ == z)
        {
            if (steps)
                return (x + Math.Sign(force.PullX - body.x) * Math.Max(force.PullSpeed, least), y + Math.Sign(force.PullY - body.y) * Math.Max(force.PullSpeed, least));
            double east = force.PullX * MotionMath.SubunitsPerTile - atX, north = force.PullY * MotionMath.SubunitsPerTile - atY, way = Math.Sqrt(east * east + north * north);
            if (way > 0)
            {
                double speed = Math.Min(Math.Max(force.PullSpeed, least), way / (2 * Flow.Period)); // (what is set now acts up to two periods later: it comes to rest in the middle)
                (x, y) = (x + east / way * speed, y + north / way * speed);
            }
        }
        return (x, y);
    }
}
