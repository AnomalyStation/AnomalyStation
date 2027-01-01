using System.Linq;
using System.Numerics;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV2023): what nobody bolted down stands where it was left, not in the middle of a tile (docs/ai/specs/real-3d-things.md). A body has what it drags on a rope and
// pushes what it walks against. Its own step takes both along (MotionStep.Things.cs), by their boxes, and tg's Move follows over each border of a tile that the middle of the
// thing crossed, as it does for a body. A thing that tg does not let onto the tile under its middle leans over it, as a body does (DV2008).
public static partial class LocomotionSeam
{
    /// <summary>What moves off the tile grid while tg has it on a tile: a body, an exosuit, a ridden vehicle, a loose thing.</summary>
    internal abstract class Mover
    {
        internal long Id;
        internal MotionState State;

        // DV2008: the tile tg has it on while its middle is over another.
        internal Footing Lean;

        internal readonly FallMark Fall = new();

        internal abstract atom_movable What { get; }

        internal (int X, int Y, int Z) Tile => TileOf(in State, Lean);
    }

    /// <summary>What walks by itself, and into things: a body, an exosuit.</summary>
    internal abstract class Walker : Mover
    {
        // Whether tg's Move or Bump runs that its step makes.
        internal bool Bridging;

        // Per other body or loose thing: the tick from which it is bumped into again (once per move delay per pair); and the things among them that tg lets it push.
        internal readonly SortedDictionary<long, long> ContactReady = new();
        internal readonly SortedSet<long> Shoves = new();
    }

    /// <summary>The place of a loose thing that is somewhere else than at rest in the middle of its tile. There a thing needs none.</summary>
    internal sealed class LoosePlace(obj thing) : Mover
    {
        internal readonly obj Thing = thing;

        internal override atom_movable What => Thing;

        // DV2025: what carries it: the wind and a pull, and a push that it has not taken on yet (subunits a tick). Whether the wind blew it to where it weighs nothing: no handhold stops it.
        internal Force Force;
        internal (double X, double Y, double Z)? Drift;
        internal bool Blown;

        // The ticks from which on it goes by itself, in which what carries it is looked at again, and in which friction will have stopped it (0: it does not brake).
        internal long From, Look, StandsAt;

        // It drifts far from everybody, and its state is that of the end of the tick before this one (0: every tick takes it on); it is looked at again in the other.
        // LocomotionSeam.Naps.cs.
        internal long SleepsSince, WakesAt;

        // The loose thing that it came up against on each axis (0: none).
        internal long BeforeX, BeforeY;

        // What the clients were told of where it goes; which share of this tick was over when something stopped it.
        internal FlightArc Arc;
        internal float Share = 1f;

        internal bool IsCarried => Force != null || Drift != null;

        internal void Hash(ref StateHasher h)
        {
            h.Add(0x5448494E); // "THIN": a loose thing's place
            h.Add(Id);
            h.Add(State.X);
            h.Add(State.Y);
            h.Add(State.Z);
            h.Add(State.Height);
            h.Add(State.VelX);
            h.Add(State.VelY);
            h.Add(State.VelH);
            h.Add(State.Slide.TargetX);
            h.Add(State.Slide.TargetY);
            h.Add((int)State.Slide.TicksLeft);
            h.Add(Lean.X);
            h.Add(Lean.Y);
            h.Add(Fall.Levels);
            if (State.Flow.Active)
            {
                (double x, double y, double z) = State.Flow.Now; // hashed only when set, as NoClip
                (double toX, double toY, double toZ) = State.Flow.Goal;
                foreach (double speed in (ReadOnlySpan<double>)[x, y, z, toX, toY, toZ])
                    h.Add(speed);
                h.Add(StandsAt);
            }
            if (IsCarried)
            {
                h.Add(Look);
                Force?.Hash(ref h);
                h.Add(Drift?.X ?? 0);
                h.Add(Drift?.Y ?? 0);
            }
            if (SleepsSince != 0)
                h.Add(SleepsSince);
        }
    }

    // How much longer than the rope a pull may get before it ends (2.5 m): one takes hold of a thing as far off as a hand reaches.
    private const int RopeGives = 320;

    // How long after its last move a thing is told to the client of who moved it: long enough for its place to have come the other way too.
    private const int TakenTicks = 40;

    // How long somebody goes on with moving a thing to a point.
    private const int PutTicks = 60;

    // How many who drag each other a step takes along.
    private const int LongestRow = 8;

    // How often tg hears that a thing is taken against the same wall or machine: about as often as one who runs steps in tg.
    private const int BumpTicks = 5;

    // ---- where things are ----

    /// <summary>Where a thing is that tg has on a tile: at its own place, an item on the point where it lies, all else in the middle.</summary>
    internal static MotionState WhereIs(World world, atom_movable thing, turf on)
    {
        MotionState state = RestsAt(thing, on);
        if (Seam.Of(world).Things.TryGetValue(thing.dm_id, out LoosePlace place) && IsNear(place.State, on))
            return place.State with { Yaw = state.Yaw };
        if (thing is obj_item)
        {
            (double x, double y, double lift) = FlightSeam.LiesAt(world, thing);
            (state.X, state.Y, state.Height) = (MotionMath.Quantize((float)x), MotionMath.Quantize((float)y), Subunits(lift));
        }
        return state;
    }

    /// <summary>How a thing stands that rests in the middle of its tile: on the floor, or on the table there.</summary>
    internal static MotionState RestsAt(atom_movable thing, turf on)
        => MotionState.AtTile((int)on.x, (int)on.y, (int)on.z, MotionFacing.YawOf((byte)Dm.num(thing.dir))) with { Height = Subunits(FlightSeam.LiftOn(thing, on)) };

    private static int Subunits(double pixels) => (int)(pixels * MotionMath.SubunitsPerTile / FlightArc.PixelsPerTile);

    /// <summary>What held a loose thing up is gone: it falls by its own step from where it is. False for what is not loose.</summary>
    internal static bool Unsupport(World world, obj thing)
    {
        if (!IsLoose(world, thing))
            return false;
        PlaceFor(world, Seam.Of(world), thing); // (the next step sees that nothing is under it: FollowThing)
        return true;
    }

    /// <summary>Whether a loose thing has a place of its own: it is somewhere else than in the middle of its tile, or on the way.</summary>
    internal static bool HasPlace(World world, atom_movable thing) => Seam.Of(world).Things.ContainsKey(thing.dm_id);

    /// <summary>The place that a thing has beside its tile's middle; false for what stands there, and while tg has just put it somewhere else.</summary>
    internal static bool TryPlaceOf(World world, atom_movable thing, turf on, out MotionState state)
    {
        if (thing is mob or obj_vehicle)
            return TryGetState(world, thing.dm_id, out state, out _) && IsNear(state, on);
        bool found = Seam.Of(world).Things.TryGetValue(thing.dm_id, out LoosePlace place);
        state = found ? place.State : default;
        return found && IsNear(state, on);
    }

    // Whether tg has a thing on a tile that its place is over, or on one beside that.
    private static bool IsNear(in MotionState state, turf on) => state.Z == (int)on.z && Math.Abs(state.TileX - (int)on.x) <= 1 && Math.Abs(state.TileY - (int)on.y) <= 1;

    private static bool IsLoose(World world, atom_movable thing) => ShapeIndex.Of(world).Loose.TryGet(thing.dm_id, out _, out _);

    // Whose box on a tile has that number (WalkBox.Thing), a fixed thing's or a loose one's; null for the ground.
    private static atom_movable ThingAt(World world, int x, int y, int z, byte thing)
    {
        ShapeIndex shapes = ShapeIndex.Of(world);
        if (thing >= WalkTile.Loose)
            return world.Objects.TryGet(shapes.Loose.At(x, y, z, thing), out object loose) ? loose as atom_movable : null;
        IReadOnlyList<atom_movable> there = shapes.WalkAt(x, y, z).Things;
        return thing > 0 && thing <= there.Count ? there[thing - 1] : null;
    }

    // The body with that id: a person's, that of a vehicle, which is its driver's while one drives it. Null for a thing.
    private static Mover FindBody(Seam seam, long id)
        => seam.Capsules.TryGetValue(id, out Capsule c) ? c
            : !seam.Rides.TryGetValue(id, out RideCapsule r) ? null
            : r.DriverId != 0 && DriverCapsule(seam, r) is { } driver && driver.Id == r.DriverId ? driver : r;

    // What a step takes along: a loose thing, a person, a vehicle. Not what flies on an arc.
    private static bool GoesAlong(World world, Seam seam, long id, out atom_movable thing, out MotionState state, out MotionParams parameters)
    {
        (thing, state, parameters) = (null, default, default);
        if (!world.Objects.TryGet(id, out object known) || known is not atom_movable { dm_loc_raw: turf } there || FlightSeam.Of(world).IsFlying(there))
            return false;
        thing = there;
        if (FindBody(seam, id) is not { } body)
        {
            if (!ShapeIndex.Of(world).Loose.TryGet(id, out state, out parameters))
                return false;
            if (seam.Things.TryGetValue(id, out LoosePlace place))
                state = place.State; // (what carries it may have changed since it moved)
            return true;
        }
        (state, parameters) = (body.State, there is mob_living ? BodyOf((Capsule)body) : VehicleBody);
        return true;
    }

    private static bool TryGetThing(World world, Seam seam, long id, out MotionState state, out MotionParams parameters)
    {
        if (!GoesAlong(world, seam, id, out atom_movable thing, out state, out parameters))
            return false;
        parameters = parameters with { CanMove = false, Floats = Floats(thing) };
        return true;
    }

    // A step took a thing along: it is there now, and tg hears of it once the step is over (Settle).
    private static void PutThing(World world, Seam seam, long id, in MotionState state)
    {
        world.Objects.TryGet(id, out object thing);
        Mover moved = FindBody(seam, id) ?? PlaceFor(world, seam, (obj)thing);
        if (!seam.Shifted.Exists(s => s.Thing == moved))
            seam.Shifted.Add((moved, moved.State));
        moved.State = state;
        if (moved is LoosePlace place)
            Shift(world, place);
    }

    // The place of a loose thing, from now on one of its own.
    private static LoosePlace PlaceFor(World world, Seam seam, obj thing)
    {
        if (seam.Things.TryGetValue(thing.dm_id, out LoosePlace place))
            return place;
        ShapeIndex.Of(world).Loose.TryGet(thing.dm_id, out MotionState at, out _);
        seam.Keep(place = new LoosePlace(thing) { Id = thing.dm_id, State = at });
        FlightSeam.Glide(thing, FlightArc.None); // (an item's rest point is no longer where it is)
        return place;
    }

    private static void Shift(World world, LoosePlace place) => ShapeIndex.Of(world).Shift(place.Thing, in place.State);

    // ---- the phase ----

    // The places follow what tg did to their things: it moved one, bolted it down, threw it. Whose thing lies in the middle of its tile, or about as items do, goes.
    private static void FollowThings(World world, Seam seam)
    {
        if (seam.Takers.Count > 0)
            foreach ((long id, (_, long tick, _)) in seam.Takers.ToList())
                if (world.Tick - tick > TakenTicks)
                    seam.Takers.Remove(id);
        if (seam.Bumps.Count > 0)
            foreach (((long Id, long Into) two, long tick) in seam.Bumps.ToList())
                if (world.Tick >= tick)
                    seam.Bumps.Remove(two);
        if (seam.Awake.Count == 0)
            return;
        foreach (LoosePlace place in seam.Awake.Values.ToList())
            if (!FollowThing(world, seam, place))
            {
                seam.Release(place.Id);
                if (!place.Arc.IsNone && !QDELETED(place.Thing))
                    FlightSeam.Glide(place.Thing, FlightArc.None);
                if (!QDELETED(place.Thing))
                    ShapeIndex.Of(world).Changed(place.Thing);
            }
    }

    // False once it needs no place any more.
    private static bool FollowThing(World world, Seam seam, LoosePlace place)
    {
        obj thing = place.Thing;
        if (QDELETED(thing) || thing.loc is not turf here || FlightSeam.Of(world).IsFlying(thing) || !ShapeIndex.Of(world).Loose.TryGet(place.Id, out _, out MotionParams body))
            return false;
        bool moved = FollowTile(seam, place, here, in body);
        if (!MotionStep.IsUnderWay(in place.State) && MotionStep.Hangs(seam.View, in place.State, in body) && !Floats(thing))
            (place.State.VelH, moved) = (-1, true); // what held it up is gone: the table, who lifted it, that it weighed nothing
        if (moved)
            Shift(world, place);
        if (MotionStep.IsUnderWay(in place.State) || place.IsCarried || thing.pulledby != null || Slips(world, place))
            return true;
        MotionState at = place.State;
        if (thing is not obj_item)
            return RestsAt(thing, here) is var rest && (at.X, at.Y, at.Height) != (rest.X, rest.Y, rest.Height);
        const float subunits = MotionMath.SubunitsPerTile;
        FlightSeam.Glide(thing, FlightArc.Rest(world.Tick, at.X / subunits, at.Y / subunits, at.Z, at.Height * FlightArc.PixelsPerTile / subunits));
        return false;
    }

    // What nobody steps goes where tg moved it: a tile on it glides, taken down a hole it begins to fall (it goes on by itself: MotionStep.IsUnderWay).
    private static bool FollowTile(Seam seam, Mover thing, turf here, in MotionParams body)
    {
        bool falls = thing.Fall.New;
        thing.Fall.New = false;
        (int x, int y, int z) = ((int)here.x, (int)here.y, (int)here.z);
        if (!falls && thing.Tile == (x, y, z))
            return false;
        if (!falls && z != thing.State.Z)
            thing.Fall.Clear(); // tg took it to another level: no impact waits for it
        MotionStep.Displace(ref thing.State, x, y, z, GlideTicks(thing.What.glide_size), seam.View, in body, thing.Lean.Leans ? 2 : 1, falls);
        thing.Lean = default;
        if (falls && thing is LoosePlace place && Floats(place.Thing))
            Sink(place);
        else if (falls)
            thing.State.VelH = -1;
        return true;
    }

    // What falls, glides where tg moved it, or is carried goes on without anybody.
    private static void CoastThings(World world, Seam seam)
    {
        seam.WakeUp(world);
        foreach (LoosePlace place in seam.Awake.Count == 0 ? [] : seam.Awake.Values.ToList())
            Waiting.Detach(GoOnOrNap(world, seam, place));
        foreach (RideCapsule ride in seam.Rides.Count == 0 ? [] : seam.Rides.Values.ToList())
            if (ride.State.VelH != 0 && ride.DriverId == 0)
                Waiting.Detach(Coast(world, seam, ride));
    }

    private static async DmTask Coast(World world, Seam seam, Mover thing)
    {
        MotionStep.Coast(seam.View, thing.Id);
        await Settle(world, seam, null);
        if (!QDELETED(thing.What))
            await Falls(world, seam, thing.Fall, thing.What, thing.State);
    }

    // ---- pushing and dragging ----

    // Pushes the loose things that a step went against, as far as tg lets it: its Bump of one, asked once a move delay, says so (Shoves). True when one went along.
    private static async DmTask<bool> PushAlong(World world, Seam seam, Walker w, MotionEvents events, MotionParams parameters, MotionState before)
    {
        bool gave = false;
        for (int i = 0, last = events.Count; i < last; i++)
        {
            if (events[i] is not { Kind: MotionEventKind.Shoving } push || !world.Objects.TryGet(push.OtherId, out object known) || known is not obj thing || QDELETED(thing))
                continue;
            if (!w.ContactReady.ContainsKey(push.OtherId))
            {
                w.ContactReady[push.OtherId] = world.Tick + parameters.MoveDelayTicks;
                (int x, int y) = w.Lean.Of(push.FromX, push.FromY);
                if (w is MechCapsule m)
                {
                    m.Mech.capsule_bump_dir = push.Dir;
                    await MechBump(m, thing, x, y, push, seam.SpeedScale);
                    m.Mech.capsule_bump_dir = 0;
                }
                else if (w is Capsule rider && DrivenRide(seam, rider.Mob) is { } ride)
                {
                    w.Shoves.Add(push.OtherId); // (tg's vehicles only bump into things)
                    await RideBump(ride, thing, x, y, push, seam.SpeedScale);
                }
                else if (w is Capsule c)
                    await BridgeBump(c, thing, x, y, push, c.Scaled(seam.SpeedScale), events.Drifting);
                if (QDELETED(w.What))
                    return false;
            }
            if (!events.Drifting && w.Shoves.Contains(push.OtherId) && seam.View.TryGetThing(push.OtherId, out _, out MotionParams body) && MotionStep.Pushes(in parameters, body.Cargo))
                gave |= MotionStep.Take(seam.View, push.OtherId, MotionStep.Shove(in push, in before, in w.State, events.Wanted, body.Cargo, w.Id), seam.Met);
        }
        await Settle(world, seam, w);
        return gave;
    }

    /// <summary>
    /// Whether a push of tg's is one that the body makes itself which walks against the thing: it takes it along by its box, and tg's step of a tile is not to be made.
    /// </summary>
    internal static bool PushesAlong(atom_movable pusher, atom_movable thing)
    {
        if (World.CurrentOrNull is not World world)
            return false;
        Seam seam = Seam.Of(world);
        Walker w = pusher is obj_vehicle_sealed_mecha ? seam.Mechs.GetValueOrDefault(pusher.dm_id) : seam.Capsules.GetValueOrDefault(pusher.dm_id);
        if (w is not { Bridging: true } || !ReferenceEquals(w.What, pusher) || !ShapeIndex.Of(world).Loose.TryGet(thing.dm_id, out _, out MotionParams body) || !body.Cargo.Gives)
            return false;
        w.Shoves.Add(thing.dm_id);
        return true;
    }

    // What a body has on its rope of what it pulls, by its id: that thing or person, or what a patient lies on. 0: tg's Move takes that along a tile at a time (what is larger
    // than a tile, a window), as it does for one who sits on something and does not drive it.
    private static long DraggedOf(World world, Seam seam, atom_movable puller)
    {
        if (puller is not mob_living mob || mob.pulling is not { } pulled || !seam.Capsules.TryGetValue(mob.dm_id, out Capsule c) || !c.OnGrid || Dm.truthy(mob.buckled) && DrivenRide(seam, mob) == null)
            return 0;
        if (pulled is mob_living { buckled: { } seat })
            pulled = seat;
        return GoesAlong(world, seam, pulled.dm_id, out _, out _, out _) ? pulled.dm_id : 0;
    }

    /// <summary>Whether somebody drags a thing or a person by a rope, not tile by tile.</summary>
    internal static bool IsOnRope(atom_movable puller, atom_movable pulled)
        => World.CurrentOrNull is World world && puller?.pulling == pulled && DraggedOf(world, Seam.Of(world), puller) != 0;

    /// <summary>
    /// Whether two are too far apart for the one to go on pulling the other: in tg on another level (unless <paramref name="any_level"/>) or farther than the next tile. A rope
    /// gives way, and reaches to another level where the lower of them is on the stairs or right before them, or what is dragged weighs nothing.
    /// </summary>
    internal static bool OutOfPull(atom_movable puller, atom_movable pulled, bool any_level = false)
    {
        if (World.CurrentOrNull is World world && Seam.Of(world) is { } seam && puller.pulling == pulled && DraggedOf(world, seam, puller) is not 0 and long id
            && seam.Capsules.TryGetValue(puller.dm_id, out Capsule c) && puller.loc is turf on && IsNear(in c.State, on)
            && TryGetThing(world, seam, id, out MotionState at, out MotionParams body) && HasFollowed(world, id, in at))
        {
            (MotionState lower, MotionState upper) = at.Z < c.State.Z ? (at, c.State) : (c.State, at);
            bool Rises(int east, int north) => seam.View.ShapeAt(lower.TileX + east, lower.TileY + north, lower.Z).Rise != 0;
            if (at.Z != c.State.Z && !any_level && !body.Floats && !Rises(0, 0) && !Rises(Math.Sign(upper.TileX - lower.TileX), Math.Sign(upper.TileY - lower.TileY)))
                return true;
            long dx = c.State.X - at.X, dy = c.State.Y - at.Y, dz = (c.State.Z - at.Z) * seam.View.LevelHeight + c.State.Height - at.Height;
            long longest = MotionStep.RopeLength(in body, DrivenRide(seam, c.Mob) != null ? VehicleBody : BodyOf(c)) + RopeGives;
            return dx * dx + dy * dy + dz * dz > longest * longest;
        }
        return puller.z != pulled.z && !any_level || Distances.Steps(puller, pulled) > 1;
    }

    // Whether a body is about where tg has it: it follows a teleport at the end of the tick.
    private static bool HasFollowed(World world, long id, in MotionState at)
        => world.Objects.TryGet(id, out object known) && known is atom_movable { dm_loc_raw: turf on }
            && Math.Abs(at.TileX - (int)on.x) <= 1 && Math.Abs(at.TileY - (int)on.y) <= 1 && Math.Abs(at.Z - (int)on.z) <= 1;

    // Whether somebody who flies holds a thing up by the rope, or the patient on it.
    private static bool HangsOn(atom_movable thing)
    {
        if (thing.pulledby is mob_living puller)
            return World.CurrentOrNull is World world && Seam.Of(world) is { } seam && seam.Capsules.TryGetValue(puller.dm_id, out Capsule c)
                && MotionStep.Flies(in c.State, in c.NextParams) && DraggedOf(world, seam, puller) != 0;
        foreach (mob_living patient in Dm.each<mob_living>(thing.buckled_mobs))
            if (HangsOn(patient))
                return true;
        return false;
    }

    // Takes along what a body has on its rope, once it made its own step from `before`.
    private static async DmTask DragAlong(World world, Seam seam, Capsule puller, MotionState before, MotionParams parameters, int row = 0)
    {
        long id = DraggedOf(world, seam, puller.Mob);
        if (id == 0)
            return;
        if (OutOfPull(puller.Mob, puller.Mob.pulling))
        {
            await puller.Mob.stop_pulling();
            return;
        }
        if (!TryGetThing(world, seam, id, out MotionState at, out _) || !HasFollowed(world, id, in at))
            return;
        bool puts = row == 0 && PutOn(world, seam, puller, id, in before, in parameters);
        if (!puts)
            MotionStep.Drag(seam.View, in before, in puller.State, parameters with { Pulling = id }, puller.Id, seam.Met);
        await Settle(world, seam, puller, puts ? 1 : row); // (his client does not foretell what he puts somewhere: NoteTaker)
    }

    /// <summary>
    /// DEVIATION(DV2033): tg moves what one pulls a tile toward the turf one clicked on. What is on a rope goes to the very point: where the crosshair comes down to the floor that it
    /// stands on, or the middle of <paramref name="to"/> without a crosshair, as far off as the pull lasts; what weighs nothing to a point in the air too. It is on its way while its
    /// puller stands (<see cref="PutOn"/>).
    /// </summary>
    internal static void BringTo(mob_living puller, turf to)
    {
        World world = World.Current;
        Seam seam = Seam.Of(world);
        long id = DraggedOf(world, seam, puller);
        if (!TryGetThing(world, seam, id, out MotionState at, out MotionParams body))
            return;
        Capsule c = seam.Capsules[puller.dm_id];
        MotionParams own = DrivenRide(seam, puller) != null ? VehicleBody : BodyOf(c);
        const float pixel = MotionMath.SubunitsPerTile / FlightArc.PixelsPerTile;
        bool flies = MotionStep.Flies(in at, in body);
        int level = seam.View.LevelHeight, feet = c.State.Z * level + c.State.Height;
        float floor = at.Z * level + (flies ? 0 : at.Height), longest = MotionStep.RopeLength(in body, in own) + RopeGives - 2 * pixel;
        var goal = new Vector3(to.x * MotionMath.SubunitsPerTile, to.y * MotionMath.SubunitsPerTile, floor);
        if (ClientSeam.TryReadAim(ClientSeam.ClickAim(puller, to), out double east, out double north, out double up, out double yaw, out double pitch))
        {
            (double ux, double uy) = ShotGeometry.Heading(yaw);
            double flat = Math.Cos(pitch * Math.PI / 180), rises = Math.Sin(pitch * Math.PI / 180);
            var eye = new Vector3((float)east * pixel, (float)north * pixel, puller.z * level + (float)up * pixel);
            double far = flies ? longest - (eye.Z - feet) : 8 * longest; // (level with the eyes there is no floor to come down to)
            if (rises < 0)
                far = Math.Min(far, (eye.Z - floor) / -rises);
            goal = eye + new Vector3((float)(ux * flat), (float)(uy * flat), (float)rises) * (float)Math.Max(far, 0);
        }
        Vector2 off = new(goal.X - c.State.X, goal.Y - c.State.Y);
        if (off.Length() < 1f)
            off = new Vector2(at.X - c.State.X, at.Y - c.State.Y + 0.01f);
        float apart = (flies ? goal.Z : floor) - feet, least = MotionStep.Past(in body, in own);
        off *= Math.Clamp(off.Length(), least, Math.Max(least, MathF.Sqrt(Math.Max(longest * longest - apart * apart, 0f)))) / off.Length();
        c.Puts = (id, (c.State.X + (int)off.X, c.State.Y + (int)off.Y, (int)goal.Z), world.Tick + PutTicks);
        c.WakeUntil = Math.Max(c.WakeUntil, world.Tick + PutTicks);
        seam.Takers.Remove(id);
    }

    // One tick of what somebody moves to a point. When they walk themselves, their rope has it again.
    private static bool PutOn(World world, Seam seam, Capsule puller, long id, in MotionState before, in MotionParams parameters)
    {
        if (puller.Puts is not { } put)
            return false;
        MotionState now = puller.State;
        if (put.Thing == id && world.Tick <= put.Until && (now.X, now.Y, now.Z, now.Height) == (before.X, before.Y, before.Z, before.Height)
            && MotionStep.Bring(seam.View, id, in now, in parameters, put.To, puller.Id, seam.Met))
            return true;
        puller.Puts = null;
        return false;
    }

    // ---- tg's part ----

    // tg's part of what a step did to the things it took along and of what those met, and what those drag who are among them.
    private static async DmTask Settle(World world, Seam seam, Mover by, int row = 0)
    {
        bool stopped = false;
        while (seam.Shifted.Count > 0)
        {
            (Mover thing, MotionState was) = seam.Shifted[0];
            seam.Shifted.RemoveAt(0);
            if (stopped)
                (thing.State.X, thing.State.Y) = (was.X, was.Y); // (what pushed it comes after it, and stays behind it)
            seam.Settling = WhatOf(seam, thing);
            stopped |= await Settle(world, seam, thing, was, by);
            seam.Settling = null;
            if (thing is LoosePlace { Thing: obj_structure_table_rolling } table && by is Walker)
                await TakeRiders(world, seam, table, was, by, row);
            if (row == 0)
                NoteTaker(world, seam, thing, by);
            if (thing is Capsule c && row < LongestRow && !QDELETED(c.Mob))
                await DragAlong(world, seam, c, was, BodyOf(c), row + 1);
        }
        while (seam.Met.Count > 0)
        {
            (long id, MotionEvent press) = seam.Met[0];
            seam.Met.RemoveAt(0);
            await BumpInto(world, seam, id, press);
        }
    }

    // Who stands or lies on a rolling table goes with it where somebody takes it, whatever they do there themselves.
    private static async DmTask TakeRiders(World world, Seam seam, LoosePlace table, MotionState was, Mover by, int row)
    {
        MotionState now = table.State;
        if (now.Z != was.Z || (now.X, now.Y) == (was.X, was.Y) || !ShapeIndex.Of(world).Loose.TryGet(table.Id, out _, out MotionParams body))
            return;
        var haul = new Haul((short)(now.X - was.X), (short)(now.Y - was.Y), 0, by.Id);
        foreach (Capsule rider in seam.Near(was.X, was.Y, was.Z, MotionMath.SubunitsPerTile).Where(c => c != by && IsOver(c, in was, body.Cargo.Box)).ToList())
        {
            MotionState stood = rider.State;
            if (!MotionStep.Take(seam.View, rider.Id, in haul, seam.Met))
                continue;
            seam.Shifted.RemoveAll(s => s.Thing == rider);
            if (rider.State.VelH == 0)
                (rider.State.VelX, rider.State.VelY) = (stood.VelX, stood.VelY); // (their own walk goes on)
            await Settle(world, seam, rider, stood, by);
            if (row < LongestRow && !QDELETED(rider.Mob))
                await DragAlong(world, seam, rider, stood, BodyOf(rider), row + 1);
        }
    }

    // Whether a body stands or lies on top of a thing that is at a place.
    private static bool IsOver(Capsule c, in MotionState at, in WalkBox box)
    {
        int radius = MotionMath.Quantize(c.Radius), east = c.State.X - at.X, north = c.State.Y - at.Y;
        return c.OnGrid && c.State.Z == at.Z && !MotionStep.Falls(in c.State) && Math.Abs(c.State.Height - at.Height - box.Top) <= MotionStep.StepUp
            && east > box.West - radius && east < box.East + radius && north > box.South - radius && north < box.North + radius;
    }

    /// <summary>The rolling table that somebody stands or lies on, or null.</summary>
    public static atom_movable TableUnder(World world, mob_living who)
    {
        if (!Seam.Of(world).Capsules.TryGetValue(who.dm_id, out Capsule c) || c.State.Height == 0)
            return null;
        LooseThings loose = ShapeIndex.Of(world).Loose;
        for (int i = WalkTile.Loose; loose.At(c.State.TileX, c.State.TileY, c.State.Z, (byte)i) is not 0 and long id; i++)
            if (loose.TryGet(id, out MotionState at, out MotionParams body) && IsOver(c, in at, body.Cargo.Box) && world.Objects.TryGet(id, out object thing) && thing is obj_structure_table_rolling table)
                return table;
        return null;
    }

    /// <summary>Whether tg moves a thing now after its own step, which took along whom it carries.</summary>
    internal static bool IsSettling(atom_movable thing) => World.CurrentOrNull is World world && Seam.Of(world).Settling == thing;

    // tg's Bump of a thing, or of somebody on a rope, into what it was taken against: a chute, a teleporter or a crystal takes it.
    private static async DmTask BumpInto(World world, Seam seam, long id, MotionEvent press)
    {
        if (!world.Objects.TryGet(id, out object known) || known is not atom_movable { dm_loc_raw: turf on } what || QDELETED(what))
            return;
        atom into = press.OtherId != 0 ? world.Objects.TryGet(press.OtherId, out object loose) ? loose as atom : null
            : press.Thing == 0 ? locate(press.ToX, press.ToY, on.z) : ThingAt(world, press.ToX, press.ToY, (int)on.z, press.Thing);
        if (into != null && !QDELETED(into) && seam.Bumps.TryAdd((id, into.dm_id), world.Tick + BumpTicks))
            await Attempt(what, into, (int)on.x, (int)on.y, press);
    }

    // What a body dragged or pushed is his: his client predicts it (TakenBy). What falls or glides on by itself stays with him.
    private static void NoteTaker(World world, Seam seam, Mover thing, Mover by)
    {
        atom_movable what = WhatOf(seam, thing);
        long taker = by is Walker ? by.Id : seam.Takers.GetValueOrDefault(what.dm_id).By;
        if (taker != 0 && !QDELETED(what))
            seam.Takers[what.dm_id] = (taker, world.Tick, Floats(what));
    }

    /// <summary>
    /// What a body dragged or pushed in the last two seconds and nobody else took from it since, where that is now, in increasing id order. Its client's prediction goes on from there.
    /// Read outside the world, after a step.
    /// </summary>
    public static IReadOnlyList<(long Id, MotionState State, MotionParams Params)> TakenBy(World world, long body)
    {
        Seam seam = Seam.Of(world);
        List<(long, MotionState, MotionParams)> taken = null;
        foreach ((long id, (long by, _, bool floats)) in seam.Takers)
            if (by == body && GoesAlong(world, seam, id, out _, out MotionState state, out MotionParams parameters))
                (taken ??= new()).Add((id, state, parameters with { CanMove = false, Floats = floats }));
        return taken ?? (IReadOnlyList<(long, MotionState, MotionParams)>)[];
    }

    private static atom_movable WhatOf(Seam seam, Mover thing) => thing is Capsule rider && DrivenRide(seam, rider.Mob) is { } ride ? ride.Vehicle : thing.What;

    // tg's Move of one thing over the border that its middle crossed, as for a body's own step, and to the level it fell or rose to. True when tg let it onto no tile there.
    private static async DmTask<bool> Settle(World world, Seam seam, Mover thing, MotionState was, Mover by)
    {
        bool stopped = false;
        atom_movable what = WhatOf(seam, thing);
        if (by is Walker && thing is LoosePlace own && (own.IsCarried || own.State.Flow.Active || Slips(world, own)))
            (own.StandsAt, own.Look) = (0, world.Tick + FlightSeam.LookTicks); // (he has it now; then what carried it takes hold of it again)
        if (thing.State.Slide.Active || QDELETED(what) || what.loc is not turf here || (int)here.z != was.Z)
            return false; // (tg moved it itself: its place follows)
        (int x, int y) = (thing.State.TileX, thing.State.TileY);
        if ((x, y) != ((int)here.x, (int)here.y))
        {
            var on = new Footing((int)here.x, (int)here.y);
            byte way = SideCrossed(in was, in thing.State);
            Passage passage = way != MotionDir.None ? Cross(world, what, on, x, y, was.Z, way, out turf to, out byte dir, out _)
                : MayStandUnder(world, what, in thing.State, on, out to, out dir) ? Passage.Moves : Passage.Stays;
            if (passage == Passage.Moves)
                await TakeTo(what, to, dir, by?.What is { } puller && DraggedOf(world, seam, puller) == what.dm_id ? puller : null);
            else if (passage == Passage.Squeezes)
                await what.forceMove(to);
            else if (stopped = passage == Passage.Stops)
                MotionStep.ClampToTile(ref thing.State, was.TileX, was.TileY, 0f);
            if (QDELETED(what) || what.loc is not turf)
                return false;
        }
        if (thing.State.Z != was.Z && (int)((turf)what.loc).z == was.Z)
        {
            if (thing.State.Z < was.Z && thing.State.VelH != 0)
                await Falls(world, seam, thing.Fall, what, thing.State with { Z = was.Z, Height = 0 }); // through the hole that it is over
            else
                await FlyLevel(what, (turf)what.loc, locate(x, y, thing.State.Z), thing.State.Z > was.Z ? MotionDir.Up : MotionDir.Down);
            if (QDELETED(what) || what.loc is not turf)
                return false;
        }
        // under its middle, on the tile beside, or somewhere else, where its place follows
        var end = (turf)what.loc;
        if (thing.State.Z == (int)end.z)
            thing.Fall.New = false; // (it is on the level it falls to already)
        thing.Lean = IsNear(in thing.State, end) && (thing.State.TileX, thing.State.TileY) != ((int)end.x, (int)end.y) ? new Footing((int)end.x, (int)end.y) : default;
        if (thing is LoosePlace place)
            Shift(world, place);
        return stopped;
    }

    // The border of a tile that the middle of a thing crossed, the one it moved more toward when it crossed two. None: it is still over the tile it was over.
    private static byte SideCrossed(in MotionState was, in MotionState now)
    {
        int dx = now.X - was.X, dy = now.Y - was.Y;
        bool eastWest = now.TileX != was.TileX, northSouth = now.TileY != was.TileY;
        if (eastWest && northSouth)
            (eastWest, northSouth) = (Math.Abs(dx) > Math.Abs(dy), Math.Abs(dx) <= Math.Abs(dy));
        return northSouth ? dy > 0 ? MotionDir.North : MotionDir.South : eastWest ? dx > 0 ? MotionDir.East : MotionDir.West : MotionDir.None;
    }

    // tg's Move of what a step took along; `puller` drags it. The bodies on that tile are none in its way, its box met them, and it does not turn.
    private static async DmTask TakeTo(atom_movable what, turf to, byte dir, atom_movable puller)
    {
        (float pass, float inertia) = (what.pass_flags, what.inertia_moving);
        Dm.combine(ref what.pass_flags, PASSMOB);
        what.moving_from_pull = puller;
        if (what is obj)
            what.inertia_moving = Dm.TRUE; // (its step keeps its way where it weighs nothing: MotionStep.Take)
        try
        {
            await what.Move(to, (float)dir, puller?.glide_size ?? 0f, Dm.FALSE);
        }
        finally
        {
            what.moving_from_pull = null;
            (what.pass_flags, what.inertia_moving) = (pass, inertia);
        }
    }

    // One who sits on a thing that has a place of its own, or is shut in it, is there too.
    private static bool SitsOn(Seam seam, Capsule c, atom_movable thing, turf here)
    {
        if (thing == null || !seam.Things.TryGetValue(thing.dm_id, out LoosePlace place) || !IsNear(in place.State, here))
            return false;
        (c.State.X, c.State.Y, c.State.Z, c.State.Slide, c.Lean) = (place.State.X, place.State.Y, place.State.Z, default, place.Lean);
        if (!c.OnGrid)
            (c.State.Height, c.State.VelH) = (place.State.Height, 0);
        else if (place.State.Height > 0 || c.Mob.client == null) // (on the floor a player's own step takes it up onto the bed)
            (c.State.Height, c.State.VelH) = (MotionStep.RestHeight(seam.View, c.State.X, c.State.Y, c.State.Z, BodyOf(c), c.State.Posture == Posture.Lying), 0);
        return true;
    }

    /// <summary>
    /// What is on the tile <paramref name="location"/> of a thing, without those who stand beside it (<see cref="StandsAside"/>) and what lies in another one, and who stands on a tile
    /// beside and yet in it.
    /// </summary>
    internal static List<atom_movable> Within(atom_movable thing, atom location)
    {
        var within = new List<atom_movable>();
        foreach (atom_movable held in Dm.each<atom_movable>(location))
            if (!StandsAside(held, thing) && (held.dm_lies_in == null || held.dm_lies_in == thing))
                within.Add(held);
        if (World.CurrentOrNull is World world && HasPlace(world, thing))
            for (int way = 1; way < 16; way++)
                if (get_step(location, way) is turf beside && beside != location)
                    foreach (mob_living mob in Dm.each<mob_living>(beside))
                        if (IsIn(world, mob, thing) && !within.Contains(mob))
                            within.Add(mob);
        return within;
    }
}
