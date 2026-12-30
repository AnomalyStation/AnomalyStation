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

        // The pull: what it goes out from, its speed (subunits a tick), the tick of its last step and the tick it ends.
        internal long PullBy;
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
            h.Add(PullSpeed);
            h.Add(PullTick);
            h.Add(PullUntil);
        }
    }

    // The tile a pull goes to now: its centre's, wherever that has moved since it took hold. Null when the pull is over or its centre gone.
    private static turf PullsTo(World world, Force force)
        => force.PullSpeed > 0f && world.Tick <= force.PullUntil && world.Objects.TryGet(force.PullBy, out object by) && by is atom centre && !QDELETED(centre) ? get_turf(centre) : null;

    private static long WindKey(int x, int y, int z) => ((long)z << 40) | ((long)y << 20) | (uint)x;

    private static bool Cardinal(byte dir) => dir == MotionDir.North || dir == MotionDir.South || dir == MotionDir.East || dir == MotionDir.West;

    /// <summary>
    /// SSair's pressure pass is about to push the movables on <paramref name="turf"/>: its wind joins the pass's. A cardinal one, or the one up or down through an opening between
    /// two levels; what blows out of a hole in the roof carries nobody (DV179).
    /// </summary>
    public static void NoteWind(turf_open turf)
    {
        World world = World.CurrentOrNull;
        if (world == null || turf == null || !(turf.pressure_difference > 0))
            return;
        byte dir = (byte)Dm.num(turf.pressure_direction);
        if (dir == MotionDir.None)
            dir = (byte)turf.airflow_vertical;
        else if (!Cardinal(dir))
            return;
        if (dir != MotionDir.None)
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
    /// takes no tg step; the push holds through the next air pass. A thing goes a tile a pass at the most, as tg's step takes it, and an item nowhere by a wind up or down.
    /// </summary>
    public static bool Blow(atom_movable moving, float direction, float difference, float moveProb)
    {
        byte dir = (byte)direction;
        bool upright = dir is MotionDir.Up or MotionDir.Down, body = moving is mob_living or obj_vehicle_sealed_mecha || moving is obj_vehicle_ridden { buckled_mobs: not null };
        if (upright && !body && !(moving is obj and not obj_item && World.CurrentOrNull is World here && Seam.Of(here).Installed && IsLoose(here, moving)))
            return true;
        if (!upright && !Cardinal(dir) || !TryBody(moving, out _, out Seam seam, out Force force, out float scale))
            return upright;
        if (force == null || moving.loc is not turf on)
            return true;
        long key = WindKey((int)on.x, (int)on.y, (int)on.z);
        seam.Winds[key] = seam.NextWinds[key] = (dir, difference); // a push outside a pass (a test, an admin) blows its tile at once
        float waitTicks = Math.Max(1f, Dm.num(SSair?.wait) / MotionMath.TickDeciseconds); // a tile a pass at 100
        force.WindSpeed = Math.Clamp(moveProb, 0f, body ? MaxWindProb : 100f) / 100f / waitTicks * scale * MotionMath.SubunitsPerTile;
        force.WindCycle = seam.WindCycles;
        return true;
    }

    /// <summary>
    /// A gravity pull (tg's <c>step_towards(<paramref name="moving"/>, <paramref name="center"/>)</c>) of a body or a thing: true when
    /// it is carried toward the centre at the pace the pull's steps come, and tg's step is not taken. The centre may be on another level: a body goes straight to it as far as it gets
    /// off its floor (<see cref="SpeedOf(World, Seam, atom_movable, Force, in MotionState, double, bool)"/>), a thing to the point over or under it.
    /// </summary>
    /// <param name="every">The ticks from pull to pull, where they are known and the pulls do not come evenly: a singularity takes hold of a thing once in every bite, sooner or
    /// later in it as the thing comes nearer (up to two bites may lie between two pulls).</param>
    public static bool Pull(atom_movable moving, atom center, int every = 0)
    {
        if (get_turf(center) == null || !TryBody(moving, out World world, out _, out Force force, out float scale))
            return false;
        if (force == null)
            return true;
        long now = world.Tick, since = now - force.PullTick;
        if (force.PullSpeed == 0f || since != 0) // two pulls in one tick keep the pace
        {
            long pace = every > 0 ? every : force.PullBy == center.dm_id && since > 0 && since <= MaxPullTicks ? since : DefaultPullTicks;
            force.PullSpeed = MotionMath.SubunitsPerTile / (float)pace * scale;
            force.PullUntil = now + pace + (every > 0 ? pace : (pace + 1) / 2);
            force.PullTick = now;
        }
        force.PullBy = center.dm_id;
        return true;
    }

    /// <summary><see cref="Pull"/>, else tg's own <c>step_towards</c>.</summary>
    public static async DmTask<object> PullOrStep(atom_movable moving, atom center, int every = 0)
        => Pull(moving, center, every) ? Dm.TRUE : await Builtins.step_towards(moving, center);

    /// <summary>
    /// DEVIATION(DV416): tg's newtonian_move of a thing with no body of its own: it floats off in one motion (<see cref="FlightSeam.Float"/>), at the speed tg's drift loop steps it at.
    /// False where that loop has to: a mob, an exosuit, a vehicle that is driven, a room without the seam.
    /// </summary>
    public static bool Float(atom_movable thing, float angle, float newtons, float? most = null)
    {
        if (thing is not obj || World.CurrentOrNull is not { } world || Seam.Of(world) is not { Installed: true } seam || seam.Mechs.ContainsKey(thing.dm_id)
            || seam.Rides.TryGetValue(thing.dm_id, out RideCapsule ride) && ride.DriverId != 0)
            return false;
        if (thing.dm_lies_in != null)
            return true; // (DV2024: it goes with that)
        LoosePlace place = PlaceToCarry(world, seam, thing);
        if (most != null || thing.dm_flight.IsMoving || place is { State.Flow.Active: true })
            newtons = Math.Clamp(newtons / thing.inertia_force_weight, 0, most ?? INERTIA_FORCE_CAP); // tg's newtonian_impulse
        double radians = angle * Math.PI / 180, speed = newtons < 0.1f ? 0 : MotionMath.TickDeciseconds / InertiaDelayFromRest(thing, newtons);
        (double east, double north) = (Math.Sin(radians), Math.Cos(radians));
        if (place == null)
            return FlightSeam.Float(thing, east, north, speed);
        speed *= MotionMath.SubunitsPerTile;
        (double vx, double vy, double vz) = place.State.Flow.Now;
        if (speed == 0 || vx * east + vy * north < speed)
            place.Drift = (east * speed, north * speed, vz);
        return true;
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
    // (LocomotionSeam.Slides, FlightSeam.Slides), at tg's own pace. No force for a mob that sits on something, that is pushed itself, nor for what somebody has on a rope: it goes with
    // them. False for what tg goes on to step, and for a body nothing holds back (the dev noclip).
    private static bool TryBody(atom_movable moving, out World world, out Seam seam, out Force force, out float scale)
    {
        (world, seam, force, scale) = (World.CurrentOrNull, null, null, 1f);
        if (world == null || moving?.dm_loc_raw is not turf)
            return false;
        seam = Seam.Of(world);
        if (moving.dm_lies_in != null)
            return true; // (DV2024: that shields it, and takes it along)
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
                scale = 1f;
                if (moving.pulledby is { } puller && IsOnRope(puller, moving))
                    return true;
                force = PlaceToCarry(world, seam, moving) is { } place ? place.Force ??= new Force() : seam.Installed ? FlightSeam.ForceOn(moving) : null;
                return force != null;
        }
    }

    // What carries a body in its next step: at a knot of its flow, the knot after the next one is set to what the wind and a pull do to it now.
    private static async DmTask<Flow> FlowOf(World world, Seam seam, atom_movable body, Force force, MotionState state, bool weightless)
    {
        Flow flow = state.Flow;
        if (flow.Tick != 0 || !flow.Active && !force.Acts(world, seam))
            return flow;
        double speed = Math.Sqrt((double)flow.FromX * flow.FromX + (double)flow.FromY * flow.FromY + (double)flow.FromZ * flow.FromZ) / Flow.Unit;
        var angle = (float)((Math.Atan2(flow.FromX, flow.FromY) * 180 / Math.PI + 360) % 360);
        bool floats = weightless && !Dm.truthy(await body.Process_Spacemove(speed > 0 ? Dm.num(angle2dir(angle)) : 0, Dm.TRUE));
        double drift = floats ? MotionMath.SubunitsPerTile * MotionMath.TickDeciseconds / InertiaDelayFromRest(body) : 0; // tg's from rest
        (double x, double y, double z) = SpeedOf(world, seam, body, force, in state, drift, weightless || Floats(body));
        bool calm = x == 0 && y == 0 && z == 0;
        if (!floats || calm && !flow.Active)
            return flow.Toward(x, y, z);
        if (!flow.Active && body is mob_living mob)
        {
            (short east, short north, short up) = DriftOf(mob);
            flow = Flow.Steady(east, north, up);
        }
        if (body.drift_handler != null)
            qdel(body.drift_handler);
        if (!calm || speed == 0)
            return flow.Toward(x, y, z);
        // Nothing stops it: as soon as it is as fast as a drift, tg's takes it on, by the force that gives it that speed (get_loop_delay the other way round).
        double share = drift / speed / Flow.Unit;
        if (speed < drift - 1)
            return flow.Toward(share * flow.FromX, share * flow.FromY, share * flow.FromZ);
        var newtons = (float)((speed / drift - (1 - INERTIA_SPEED_COEF)) / INERTIA_SPEED_COEF);
        return Dm.truthy(await body.newtonian_move(angle, drift_force: newtons, dm_rise: (float)(flow.FromZ / speed / Flow.Unit))) ? default : flow.Toward(0, 0);
    }

    // The speed (subunits a tick) the wind of its tile and a pull give a body, each at least `least`; a pull goes straight to its centre. DEVIATION(DV2021): up and down too for
    // one who flies. What has weight they lift only where there is nothing over it: a wind that is sure to push it (tg's chance), a centre more over it than beside it. Up there it
    // hangs in what carries it until there is a floor under it.
    private static (double X, double Y, double Z) SpeedOf(World world, Seam seam, atom_movable body, Force force, in MotionState state, double least, bool flies)
    {
        // (one that leans over a tile that does not let it on is still on the one beside)
        (int tileX, int tileY) = body.loc is turf on ? ((int)on.x, (int)on.y) : (state.TileX, state.TileY);
        (double x, double y, double z) = WindOn(seam, body, force, tileX, tileY, state.Z, least, out bool sure);
        bool lifts = z > 0 && sure;
        if (PullsTo(world, force) is { } centre)
        {
            double east = centre.x * MotionMath.SubunitsPerTile - state.X, north = centre.y * MotionMath.SubunitsPerTile - state.Y;
            double up = (centre.z - state.Z) * seam.View.LevelHeight - state.Height, way = Math.Sqrt(east * east + north * north + up * up);
            if (way > 0)
            {
                double speed = Math.Min(Math.Max(force.PullSpeed, least), way / (2 * Flow.Period)); // (what is set now acts up to two periods later: it comes to rest in the middle)
                (x, y, z) = (x + east / way * speed, y + north / way * speed, z + up / way * speed);
                lifts |= up > Math.Sqrt(east * east + north * north);
            }
        }
        if (flies || x == 0 && y == 0 && z == 0)
            return (x, y, z);
        const double hold = 1.0 / Flow.Unit;
        bool hangs = state.Flow.Lifts && seam.View.ShapeAt(state.TileX, state.TileY, state.Z).Through;
        return (x, y, hangs || lifts && seam.View.ShapeAt(state.TileX, state.TileY, state.Z + 1).Through ? Math.Max(z, hold) : 0);
    }

    // The same for a thing with no body of its own, along its floor. What fills its tile goes by tg's `steps`, from tile to tile and across their corners.
    internal static (double X, double Y) SpeedOf(World world, Seam seam, atom_movable thing, Force force, int atX, int atY, int z, double least, bool steps)
    {
        (double x, double y, _) = WindOn(seam, thing, force, MotionMath.TileOf(atX), MotionMath.TileOf(atY), z, least, out _);
        if (PullsTo(world, force) is not { } centre)
            return (x, y);
        double speed = Math.Max(force.PullSpeed, least);
        if (steps)
            return (x + Math.Sign(centre.x - thing.x) * speed, y + Math.Sign(centre.y - thing.y) * speed);
        double east = centre.x * MotionMath.SubunitsPerTile - atX, north = centre.y * MotionMath.SubunitsPerTile - atY, way = Math.Sqrt(east * east + north * north);
        speed = Math.Min(speed, way / (2 * Flow.Period));
        return way > 0 ? (x + east / way * speed, y + north / way * speed) : (x, y);
    }

    // The wind of a tile for what it blows on. `sure`: tg's chance to push it there is a whole one.
    private static (double X, double Y, double Z) WindOn(Seam seam, atom_movable moving, Force force, int x, int y, int z, double least, out bool sure)
    {
        sure = false;
        if (!(force.WindSpeed > 0f) || force.WindCycle < seam.WindCycles - 1 || !seam.Winds.TryGetValue(WindKey(x, y, z), out (byte Dir, float Difference) wind))
            return default;
        float chance = moving.pressure_resistance > 0 ? wind.Difference / moving.pressure_resistance * 75 - 25 : 100;
        if (chance <= 25) // PROBABILITY_OFFSET
            return default;
        sure = chance >= 100;
        double speed = Math.Max(force.WindSpeed, least);
        return wind.Dir switch
        {
            MotionDir.North => (0, speed, 0),
            MotionDir.South => (0, -speed, 0),
            MotionDir.East => (speed, 0, 0),
            MotionDir.West => (-speed, 0, 0),
            MotionDir.Up => (0, 0, speed),
            _ => (0, 0, -speed),
        };
    }
}
