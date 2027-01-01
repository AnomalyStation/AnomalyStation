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
// drift beside the flow while it lasts, unless a jet gives it one (DV2046), and drifts on when it ends.
// DEVIATION(DV2054): the wind goes any way, not along the tiles alone, and changes evenly from the middle of one tile to that of the next; what it carries has the speed of the wind
// where it is now. DEVIATION(DV2055): the rush out of a breach (Decompression) takes everything along faster than tg's wind, and sweeps people off their feet near the hole.
// DEVIATION(DV2061): it pulls for as long as it blows.

public static partial class LocomotionSeam
{
    /// <summary>
    /// The largest share of tg's chance to be pushed (its <c>move_prob</c>, percent) that counts toward the wind's speed: tg's pass pushes
    /// at most a tile, at 100; four tiles a pass (8 tiles a second) let a strong wind outrun a running mob, a weaker one be walked against.
    /// </summary>
    public const float MaxWindProb = 400f;

    /// <summary>The fastest (metres a second) that the rush of a breach carries a body, an item and anything else, and how fast an item and a thing go in it for each kPa that they feel.</summary>
    public const double MostRushBody = 12, MostRushItem = 14, MostRushThing = 10, RushItem = 0.04, RushThing = 0.06;

    /// <summary>How much more of the rush of a breach an item feels than what is heavier: it flies out from most of a room.</summary>
    public const float ItemInRush = 3f;

    /// <summary>tg's chance to be pushed (percent) from which on the rush of a breach sweeps somebody off their feet.</summary>
    public const float SweptOffProb = 250f;

    // Subunits a tick for a metre a second.
    private const double MetrePace = MotionMath.SubunitsPerTile / 2.0 / 20;

    /// <summary>A gravity pull's pace before its own is measured (ticks a tile): the singularity's step every 1.5 s.</summary>
    public const int DefaultPullTicks = 30;

    /// <summary>The longest pace a gravity pull is measured at (ticks a tile); its steps further apart than that are separate pulls.</summary>
    public const int MaxPullTicks = 60;

    // What the wind and a pull do to a body.
    internal sealed class Force
    {
        // The wind's last push: how much of the wind's strength it feels, what is added to tg's chance to be pushed, the scale of its speed, and the count of SSair's finished passes
        // when it blew.
        internal float WindShare, WindMore, WindScale;
        internal long WindCycle;

        // The pull: what it goes out from, its speed (subunits a tick), the tick of its last step and the tick it ends.
        internal long PullBy;
        internal float PullSpeed;
        internal long PullTick, PullUntil;

        internal bool Acts(World world, Seam seam)
            => WindShare > 0f && WindCycle >= seam.WindCycles - 1 && seam.Winds.Count > 0 || PullSpeed > 0f && world.Tick <= PullUntil;

        internal void Hash(ref StateHasher h)
        {
            if (WindShare == 0f && PullSpeed == 0f)
                return; // hashed only when set, as NoClip
            h.Add(0x5750);
            h.Add(WindShare);
            h.Add(WindMore);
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

    private static bool Cardinal(byte dir) => dir == MotionDir.North || dir == MotionDir.South || dir == MotionDir.East || dir == MotionDir.West;

    /// <summary>
    /// SSair's pressure pass is about to push the movables on <paramref name="turf"/>: its wind joins the pass's. What blows out of a hole in the roof carries nobody (DV179).
    /// </summary>
    public static void NoteWind(turf_open turf)
    {
        World world = World.CurrentOrNull;
        if (world == null || turf == null || !(turf.pressure_difference > 0))
            return;
        if (WindOf(turf) is { Strength: > 0 } wind)
            Seam.Of(world).NextWinds[TileKey.Of((int)turf.x, (int)turf.y, (int)turf.z)] = wind;
    }

    /// <summary>The wind of a tile in this air pass: tg's strength, and the way that all its neighbours give it.</summary>
    internal static AirWind WindOf(turf_open turf)
    {
        AirWind flow = turf.airflow;
        if (flow.Strength is not (> 0 and var length)) // set by hand, with tg's direction alone
            return (byte)(turf.airflow_vertical != 0 ? turf.airflow_vertical : (int)turf.pressure_direction) is not 0 and var dir ? AirWind.Toward(dir, turf.pressure_difference) : default;
        float share = turf.pressure_difference / length;
        return new AirWind(flow.X * share, flow.Y * share, flow.Z * share, flow.Rush);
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
    /// takes no tg step; the push holds through the next air pass. A thing goes a tile a pass at the most, as tg's step takes it, and an item nowhere by a wind up or down, but for
    /// the rush of a breach.
    /// </summary>
    public static bool Blow(atom_movable moving, float direction, float difference, float moveProb)
    {
        byte dir = (byte)direction;
        AirWind wind = moving.loc is turf_open { pressure_difference: > 0 } blown ? WindOf(blown) : default;
        bool upright = dir is MotionDir.Up or MotionDir.Down, body = moving is mob_living or obj_vehicle_sealed_mecha || moving is obj_vehicle_ridden { buckled_mobs: not null };
        if (upright && !body && !(wind.Rush && moving is obj_item) && !(moving is obj and not obj_item && World.CurrentOrNull is World here && Seam.Of(here).Installed && IsLoose(here, moving)))
            return true;
        if (!upright && !Cardinal(dir) || !TryBody(moving, out _, out Seam seam, out Force force, out float scale, blows: true))
            return upright;
        if (force == null || moving.loc is not turf on)
            return true;
        long key = TileKey.Of((int)on.x, (int)on.y, (int)on.z);
        float strength = wind.Strength;
        if (strength == 0) // a push outside a pass (a test, an admin)
            (wind, strength) = (AirWind.Toward(dir, difference), difference);
        seam.Winds[key] = seam.NextWinds[key] = wind; // it blows on its tile at once
        (force.WindShare, force.WindMore, force.WindScale) = (difference / strength, moveProb - ChanceIn(moving, difference), scale);
        force.WindCycle = seam.WindCycles;
        if (wind.Rush && moveProb >= SweptOffProb && moving is mob_living swept)
            Waiting.NoSleep(swept.Knockdown(20));
        return true;
    }

    // tg's chance (percent) that a wind of so many kPa pushes something.
    private static float ChanceIn(atom_movable moving, float felt) => moving.pressure_resistance > 0 ? felt / moving.pressure_resistance * 75 - 25 : 100;

    /// <summary>
    /// Whether the rush of a breach takes <paramref name="moving"/> along however weak it gets. Not the structures and machines that tg's wind of a whole atmosphere leaves where they
    /// are (a window, a canister, a water tank): nobody could put a window into a hole while air comes out of it.
    /// </summary>
    internal static bool GoesWithRush(atom_movable moving) => moving is mob or obj_item || ChanceIn(moving, ONE_ATMOSPHERE) > 25; // PROBABILITY_OFFSET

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
    /// DEVIATION(DV416): tg's newtonian_move of a thing with no body of its own: it floats off in one motion (<see cref="FlightSeam.Float"/>), as a body does (<see cref="Pushed"/>).
    /// False where that loop has to: a mob, an exosuit, a vehicle that is driven, a room without the seam.
    /// </summary>
    public static bool Float(atom_movable thing, float angle, float newtons, float? most = null)
    {
        if (thing is not obj || World.CurrentOrNull is not { } world || Seam.Of(world) is not { Installed: true } seam || seam.Mechs.ContainsKey(thing.dm_id)
            || seam.Rides.TryGetValue(thing.dm_id, out RideCapsule ride) && ride.DriverId != 0)
            return false;
        if (thing.dm_lies_in != null)
            return true; // (DV2024: it goes with that)
        (double X, double Y, double Z) way = new Thrust(angle, 0).Way(1);
        double unit = MotionMath.TickDeciseconds / InertiaDelayFromRest(thing);
        if (PlaceToCarry(world, seam, thing) is not { } place)
            return FlightSeam.Float(thing, way, newtons, most, unit);
        place.Drift = Pushed(place.Drift ?? place.State.Flow.Goal, way, newtons, most, unit * MotionMath.SubunitsPerTile);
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
        double share = (1 / stepTicks + MotionMath.TickDeciseconds / InertiaDelayFromRest(hole) / way) * seam.SpeedScale;
        return way > 0 && FlightSeam.Float(hole, x * share, y * share);
    }

    // What the wind or a pull takes hold of: a mob's own body, an exosuit's, its driver's for a vehicle that is driven, with what its speeds are scaled by; a thing by itself
    // (LocomotionSeam.Slides, FlightSeam.Slides), at tg's own pace. No force for a mob that sits on something, that is pushed itself, nor for what somebody has on a rope: it goes with
    // them. False for what tg goes on to step, and for a body nothing holds back (the dev noclip). `blows`: it is the wind, which SSair lets push all that is in it twice a second: what it
    // carries already has no reason to look sooner for that while there are too many of them (LookPace).
    private static bool TryBody(atom_movable moving, out World world, out Seam seam, out Force force, out float scale, bool blows = false)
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
                force = PlaceToCarry(world, seam, moving, blows) is { } place ? place.Force ??= new Force() : seam.Installed ? FlightSeam.ForceOn(moving, blows) : null;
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
        bool jets = body is mob_living flier && JetOf(flier).Thrust > 0; // (what the jet gave it stays its own)
        if (!flow.Active && !jets && body is mob_living mob)
        {
            (short east, short north, short up) = DriftOf(mob);
            flow = new Flow(east, north, east, north, east, north, 0, up, up, up); // (both in the same parts of a subunit)
        }
        if (!jets && body.drift_handler != null)
            qdel(body.drift_handler);
        if (!calm)
            return flow.Toward(x, y, z);
        // Nothing stops it: once it has the speed that it was told to take on, a drift goes on at that, by the force that gives it from rest.
        if (speed == 0 || (flow.FromX, flow.FromY, flow.FromZ) != (flow.ToX, flow.ToY, flow.ToZ))
            return flow.Toward(flow.Goal.X, flow.Goal.Y, flow.Goal.Z);
        float newtons = NewtonsFor(speed / drift) * body.inertia_force_weight;
        return Dm.truthy(await body.newtonian_move(angle, drift_force: newtons, dm_rise: (float)(flow.FromZ / speed / Flow.Unit))) ? default : flow.Toward(0, 0);
    }

    // The speed (subunits a tick) the wind of its tile and a pull give a body, each at least `least`; a pull goes straight to its centre. DEVIATION(DV2021): up and down too for
    // one who flies. What has weight they lift only where there is nothing over it: a wind that is sure to push it (tg's chance), a centre more over it than beside it. Up there it
    // hangs in what carries it until there is a floor under it.
    private static (double X, double Y, double Z) SpeedOf(World world, Seam seam, atom_movable body, Force force, in MotionState state, double least, bool flies)
    {
        // (one that leans over a tile that does not let it on is still on the one beside)
        (int tileX, int tileY) = body.loc is turf on ? ((int)on.x, (int)on.y) : (state.TileX, state.TileY);
        const int tile = MotionMath.SubunitsPerTile;
        (double x, double y, double z) = WindOn(seam, body, force, Math.Clamp(state.X, tileX * tile - tile / 2, tileX * tile + tile / 2 - 1),
            Math.Clamp(state.Y, tileY * tile - tile / 2, tileY * tile + tile / 2 - 1), state.Z, least, out bool sure, out bool rush);
        if (rush)
            (x, y, z) = BlownAhead(seam, body, force, in state, least) ?? (x, y, z);
        bool lifts = sure && z > 0 && z * z > x * x + y * y && !(rush && IsTall(seam, state.TileX, state.TileY, state.Z));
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

    // What is set at a knot acts from the next one to the one after. In the rush of a breach a body gets past a hole in that time, so it takes on the mean of what blows on that part of
    // its way; null where that leads out of the wind.
    private static (double X, double Y, double Z)? BlownAhead(Seam seam, atom_movable body, Force force, in MotionState state, double least)
    {
        Flow flow = state.Flow;
        (double x, double y, double z, int points) = (0, 0, 0, 0);
        for (int ticks = Flow.Period / 2; ticks <= 2 * Flow.Period; ticks += Flow.Period / 2)
        {
            double turned = Math.Min(ticks, Flow.Period), on = ticks - turned;
            double Way(double from, double to) => (from * turned + (to - from) * turned * turned / (2 * Flow.Period) + to * on) / Flow.Unit;
            (double east, double north, double up) = WindOn(seam, body, force, state.X + (int)Way(flow.FromX, flow.ToX), state.Y + (int)Way(flow.FromY, flow.ToY), state.Z, least, out _, out bool rush);
            if (!rush)
                break;
            if (ticks >= Flow.Period)
                (x, y, z, points) = (x + east, y + north, z + up, points + 1);
        }
        return points > 0 ? (x / points, y / points, z / points) : null;
    }

    // Whether a tile is one of a room two or more levels high, and not under a mere hole: the rush of a breach up there takes along only what is light.
    private static bool IsTall(Seam seam, int x, int y, int z)
    {
        int open = 0;
        foreach ((int east, int north) in (ReadOnlySpan<(int, int)>)[(1, 0), (-1, 0), (0, 1), (0, -1)])
            open += seam.View.ShapeAt(x + east, y + north, z + 1).Through ? 1 : 0;
        return open > 1;
    }

    /// <summary>The speed (tiles a tick, up too) that the rush of a breach gives an item at a point (tiles); null where there is none, or too little to lift it.</summary>
    internal static (double X, double Y, double Z)? RushOn(World world, atom_movable thing, Force force, double x, double y, int z)
    {
        const double tile = MotionMath.SubunitsPerTile;
        Seam seam = Seam.Of(world);
        (double east, double north, double up) = WindOn(seam, thing, force, MotionMath.Quantize((float)x), MotionMath.Quantize((float)y), z, 0, out _, out bool rush);
        return rush && (east, north, up) != default ? (east / tile, north / tile, up / tile) : null;
    }

    // The same for a thing with no body of its own, along its floor. What fills its tile goes by tg's `steps`, from tile to tile and across their corners.
    internal static (double X, double Y) SpeedOf(World world, Seam seam, atom_movable thing, Force force, int atX, int atY, int z, double least, bool steps)
    {
        (double x, double y, _) = WindOn(seam, thing, force, atX, atY, z, least, out _, out _);
        if (steps && Math.Abs(x) >= Math.Abs(y))
            y = 0;
        else if (steps)
            x = 0;
        if (PullsTo(world, force) is not { } centre)
            return (x, y);
        double speed = Math.Max(force.PullSpeed, least);
        if (steps)
            return (x + Math.Sign(centre.x - thing.x) * speed, y + Math.Sign(centre.y - thing.y) * speed);
        double east = centre.x * MotionMath.SubunitsPerTile - atX, north = centre.y * MotionMath.SubunitsPerTile - atY, way = Math.Sqrt(east * east + north * north);
        speed = Math.Min(speed, way / (2 * Flow.Period));
        return way > 0 ? (x + east / way * speed, y + north / way * speed) : (x, y);
    }

    // The speed that the wind gives at a point (subunits) to what it blows on. `sure`: tg's chance to push it there is a whole one.
    private static (double X, double Y, double Z) WindOn(Seam seam, atom_movable moving, Force force, int x, int y, int z, double least, out bool sure, out bool rush)
    {
        (sure, rush) = (false, false);
        if (!(force.WindShare > 0f) || force.WindCycle < seam.WindCycles - 1)
            return default;
        AirWind wind = WindAt(seam, x, y, z);
        float strength = wind.Strength, felt = strength * force.WindShare, chance = ChanceIn(moving, felt) + force.WindMore;
        if (wind.Rush && moving.pressure_resistance > 0) // DEVIATION(DV2061): under tg's threshold it falls evenly to nothing with the wind
            chance = Math.Max(chance, felt / moving.pressure_resistance * 37.5f);
        else if (chance <= 25) // PROBABILITY_OFFSET
            return default;
        if (strength == 0)
            return default;
        (sure, rush) = (chance >= 100, wind.Rush);
        bool body = moving is mob_living or obj_vehicle_sealed_mecha || moving is obj_vehicle_ridden { buckled_mobs: not null };
        double ticks = Math.Max(1f, Dm.num(SSair?.wait) / MotionMath.TickDeciseconds); // a tile a pass at 100
        double Pace(double most) => Math.Min(chance, most) / 100 / ticks * force.WindScale * MotionMath.SubunitsPerTile;
        double speed = !rush ? Pace(body ? MaxWindProb : 100)
            : body ? Math.Min(Pace(double.PositiveInfinity), MostRushBody * MetrePace)
            : moving is obj_item ? Math.Min(felt * RushItem, MostRushItem) * MetrePace
            : Math.Min(felt * RushThing, MostRushThing) * MetrePace;
        speed = Math.Max(speed, least) / strength;
        return (wind.X * speed, wind.Y * speed, wind.Z * speed);
    }

    // The wind at a point (subunits): from the middle of its tile to that of the next it changes evenly, as far as there is wind on that. What comes down onto a floor turns there:
    // else it would press down along the hull who goes out over the floor's edge. The rush of a breach leads to the middle of its tile where a wall or calm air is on one side, so
    // that it takes one round the edge of a hole; between tiles of the same wind that cancels out.
    private static AirWind WindAt(Seam seam, int x, int y, int z)
    {
        const int tile = MotionMath.SubunitsPerTile;
        (int tileX, int tileY) = (MotionMath.TileOf(x), MotionMath.TileOf(y));
        if (!seam.Winds.ContainsKey(TileKey.Of(tileX, tileY, z)))
            return default;
        (int offX, int offY) = (x - tileX * tile, y - tileY * tile);
        (double east, double north, double up, double all, double inX, double inY) = (0, 0, 0, 0, 0, 0);
        bool Take(int atX, int atY, double share)
        {
            if (!seam.Winds.TryGetValue(TileKey.Of(atX, atY, z), out AirWind wind))
                return false;
            float rise = wind.Z < 0 && !seam.View.ShapeAt(atX, atY, z).Through ? 0 : wind.Z;
            (east, north, up, all) = (east + wind.X * share, north + wind.Y * share, up + rise * share, all + share);
            double leads = share * wind.Strength / tile;
            (inX, inY) = (inX + (atX * tile - x) * leads, inY + (atY * tile - y) * leads);
            return wind.Rush;
        }
        (double besideX, double besideY) = (Math.Abs(offX) / (double)tile, Math.Abs(offY) / (double)tile);
        bool rush = Take(tileX, tileY, (1 - besideX) * (1 - besideY));
        if (offX != 0)
            Take(tileX + Math.Sign(offX), tileY, besideX * (1 - besideY));
        if (offY != 0)
            Take(tileX, tileY + Math.Sign(offY), (1 - besideX) * besideY);
        if (offX != 0 && offY != 0)
            Take(tileX + Math.Sign(offX), tileY + Math.Sign(offY), besideX * besideY);
        double strength = Math.Sqrt(east * east + north * north + up * up), way = Math.Sqrt((east + inX) * (east + inX) + (north + inY) * (north + inY) + up * up);
        if (rush && way > 0)
            (east, north, up) = ((east + inX) / way * strength, (north + inY) / way * strength, up / way * strength);
        return new AirWind((float)(east / all), (float)(north / all), (float)(up / all), rush);
    }
}
