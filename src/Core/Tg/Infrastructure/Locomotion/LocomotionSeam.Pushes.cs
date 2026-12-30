using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV2013): somebody's force pushes a body straight the way it points, as far as tg's steps would have taken the mob, and by the same step that walks it
// (Motion.Lurch): what stands in its way stops it, it slides round a corner, and over an edge it falls. tg puts the mob onto the next tile. A mob whose body does not walk
// (weightless, buckled, thrown) takes tg's steps.
public static partial class LocomotionSeam
{
    /// <summary>Pushes a body as far as <paramref name="tiles"/> of tg's steps, straight away from the middle of <paramref name="from"/>. False when tg's steps have to move it.</summary>
    public static bool PushAway(atom_movable what, atom from, int tiles = 1) => Push(what, from, tiles, away: true);

    /// <summary>The same toward the middle of <paramref name="to"/>, and no farther than there.</summary>
    public static bool PushToward(atom_movable what, atom to, int tiles = 1) => Push(what, to, tiles, away: false);

    private static bool Push(atom_movable what, atom center, int tiles, bool away)
    {
        if (center == null || !TryWalkingCapsule(what, out _, out Capsule c))
            return false;
        while (center.loc is atom_movable carrier)
            center = carrier;
        (double x, double y) = (Dm.num(center.x) * MotionMath.SubunitsPerTile, Dm.num(center.y) * MotionMath.SubunitsPerTile);
        if (center is atom_movable body)
        {
            (x, y, _, _, _) = Bodies.PlaceOf(World.Current, body);
            (x, y) = (x * SubunitsPerPixel, y * SubunitsPerPixel);
        }
        (x, y) = (c.State.X - x, c.State.Y - y);
        double far = Length(x, y);
        if (far < 1)
            return false;
        double reach = tiles * MotionMath.SubunitsPerTile;
        c.State.Lurch = away ? Lurch.Shove(x, y, (ushort)reach) : Lurch.Shove(-x, -y, (ushort)Math.Min(reach, far));
        return true;
    }

    private const int SubunitsPerPixel = MotionMath.SubunitsPerTile / (int)ShotGeometry.PixelsPerTile;

    /// <summary>
    /// A shove (tg's <c>disarm</c>): the push that drives a body straight away from the shover's, and what it drives it <paramref name="into"/>: the nearest thing or body that it
    /// meets head on within tg's tile, or an open locker. Null when it has that much room. False when there is no body to drive, and tg's rule by tiles holds.
    /// </summary>
    internal static bool ShoveOf(mob_living shover, mob_living target, out Lurch push, out atom into)
    {
        (push, into) = (default, null);
        if (!TryWalkingCapsule(target, out Seam seam, out Capsule c) || !seam.Capsules.TryGetValue(shover.dm_id, out Capsule by) || !ReferenceEquals(by.Mob, shover))
            return false;
        World world = World.Current;
        MotionState from = c.State;
        (double east, double north) = (from.X - by.State.X, from.Y - by.State.Y);
        if (east == 0 && north == 0)
            (east, north) = MotionMath.Facing(by.State.Yaw);
        double length = Length(east, north);
        (east, north) = (east / length, north / length);
        push = Lurch.Shove(east, north);

        CapsuleObstacle self = MotionStep.Fitted(seam.View, NatureOf(c), from.Z, out _);
        double room = MotionMath.SubunitsPerTile - Subunits(self.Radius); // (a body anywhere on the tile beside a wall is shoved into the wall)
        atom met = ThingAhead(world, seam, c, push, ref room);
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (MapView.TurfAt(world, from.TileX + dx, from.TileY + dy, from.Z) is turf cell)
                    foreach (atom thing in cell.dm_held)
                        if (TakesIn(thing) && Meets((from.TileX + dx) * MotionMath.SubunitsPerTile, (from.TileY + dy) * MotionMath.SubunitsPerTile, OverReach) is > 0 and var over && over < room)
                            (room, met) = (over, thing);
        // Bodies: those that stand in the way, and every person as in tg, lying ones too (one falls over them). It gets up to them, not past.
        foreach (Capsule other in seam.Near(from.X, from.Y, from.Z, 2 * MotionMath.SubunitsPerTile))
            if (other.Id != c.Id && other.Mob.buckled is not mob && (other.Mob is mob_living_carbon_human || BodyRadius(world, other) > 0f))
                Reaches(other.Mob, other.State.Z, NatureOf(other), ref push);
        foreach (MechCapsule mech in seam.Mechs.Values)
            Reaches(mech.Mech, mech.State.Z, NatureOf(mech), ref push);
        foreach (RideCapsule ride in seam.Rides.Values)
            Reaches(ride.Vehicle, ride.State.Z, new CapsuleObstacle(ride.Id, ride.State.X, ride.State.Y, MotionMath.VehicleRadius, ride.State.Height, MotionMath.VehicleTall), ref push);
        into = met;
        return true;

        void Reaches(atom_movable body, int z, in CapsuleObstacle nature, ref Lurch push)
        {
            if (QDELETED(body) || body.dm_loc_raw is not turf || z != from.Z)
                return;
            CapsuleObstacle at = MotionStep.Fitted(seam.View, in nature, z, out _);
            if (at.Height >= from.Height + self.Tall || from.Height >= at.Height + at.Tall || Meets(at.X, at.Y, Subunits(self.Radius) + Subunits(at.Radius)) is not { } way || way >= room)
                return;
            (room, met) = (way, body);
            push = push with { Reach = (ushort)way };
        }

        // How far it goes until it is that near to a point it meets head on (within 45 degrees of its way); null when it passes it.
        double? Meets(int x, int y, int near)
        {
            double along = (x - from.X) * east + (y - from.Y) * north, across = (x - from.X) * north - (y - from.Y) * east;
            return along <= 0 || 2 * across * across > (double)near * near ? null : Math.Max(0, along - Math.Sqrt((double)near * near - across * across));
        }
    }

    /// <summary>Starts a push of a body.</summary>
    internal static void Push(mob_living target, in Lurch push)
    {
        if (TryWalkingCapsule(target, out _, out Capsule c))
            c.State.Lurch = push;
    }

    /// <summary>Whether a thing takes in who is shoved over it, instead of stopping them: an open locker.</summary>
    internal static bool TakesIn(atom thing) => thing is obj_structure_closet { } closet && Dm.truthy(closet.opened) && !Dm.truthy(closet.density);

    // What a push drives a body against head on, and how far off that is (within `room`): the push is walked ahead on a copy of the body, as the locomotion will walk it. A thing that
    // the body pushes out of its way (tg's PushAM) stops nobody.
    private static atom ThingAhead(World world, Seam seam, Capsule c, Lurch push, ref double room)
    {
        MotionState state = c.State;
        (state.Lurch, state.PressTimer) = (push, 0);
        MotionInput still = MotionInput.Idle(0, state.Yaw);
        MotionParams body = BodyOf(c) with { CanMove = false };
        var events = new MotionEvents();
        while (state.Lurch.Active)
        {
            events.Clear();
            MotionStep.Step(ref state, in still, in body, seam.View, events, c.Id);
            MotionStep.ChangeLevel(ref state, events, 0, in body, seam.View);
            double way = Length(state.X - c.State.X, state.Y - c.State.Y);
            if (way >= room)
                break;
            atom_movable[] things = PressedThings(world, events, state.Z);
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] is { Kind: MotionEventKind.Shoving } loose && world.Objects.TryGet(loose.OtherId, out object known) && known is atom_movable against)
                {
                    int left = (int)(room - way), gives = Pushable(c.Mob, against) ? RoomOf(seam, loose, left, c.Id) : 0;
                    if (gives >= left)
                        return null;
                    room = way + gives;
                    return against;
                }
                if (events[i].Kind != MotionEventKind.Pressing || Pressed(world, c.Mob, events[i], things?[i], state.Z, out turf through) is not { } thing || through != null)
                    continue;
                if (MovesAside(c.Mob, thing, events[i].Dir))
                    return null;
                room = way;
                return thing;
            }
        }
        return null;
    }

    private static bool MovesAside(mob_living by, atom pressed, byte dir)
        => pressed is atom_movable thing && Pushable(by, thing)
            && Builtins.get_step(thing, (float)dir) is turf next && !Dm.truthy(Waiting.NoSleep(next.is_blocked_turf(source_atom: thing)));

    // tg's PushAM: whether somebody is big and strong enough to push a thing.
    private static bool Pushable(mob_living by, atom_movable thing)
        => !Dm.truthy(thing.anchored) && (by.client != null || Dm.num(by.mob_size) >= MOB_SIZE_SMALL) && Dm.num(by.move_force) >= Dm.num(thing.move_resist) * MOVE_FORCE_PUSH_RATIO;

    // How far a loose thing gets that something pushes `way` subunits along, until the next thing stops it.
    // shortcut: what gives way in its turn, a chair before a crate, counts as standing fast; walk the push ahead on a copy of the things if that knocks people down too often
    private static int RoomOf(Seam seam, in MotionEvent push, int way, long by)
    {
        if (!seam.View.TryGetThing(push.OtherId, out MotionState at, out MotionParams thing) || MotionStep.Falls(in at))
            return 0;
        (int east, int north) = (push.Dir == MotionDir.East ? way : push.Dir == MotionDir.West ? -way : 0, push.Dir == MotionDir.North ? way : push.Dir == MotionDir.South ? -way : 0);
        MotionState to = at;
        MotionStep.Step(ref to, MotionInput.Idle(0, at.Yaw), thing with { Haul = new Haul((short)east, (short)north, 0, by) }, seam.View, null, push.OtherId);
        return Math.Max(Math.Abs(to.X - at.X), Math.Abs(to.Y - at.Y));
    }

    // A registered capsule mob that walks on a grid: not weightless (DV69: tg's steps and drift move it there), buckled (what it is buckled to is moved) or through the dev
    // noclip.
    private static bool TryWalkingCapsule(atom_movable moving, out Seam seam, out Capsule c)
    {
        seam = null;
        c = null;
        World world = World.CurrentOrNull;
        if (moving is not mob_living mob || world == null)
            return false;
        seam = Seam.Of(world);
        return seam.Capsules.TryGetValue(mob.dm_id, out c) && ReferenceEquals(c.Mob, mob) && c.OnGrid && !c.State.Slide.Active && !IsNoClip(mob) && !Dm.truthy(mob.buckled)
            && !UsesZeroG(mob) && (c.State.Driver == MotionDriver.Grounded || c.State.Driver == MotionDriver.Prone);
    }
}
