using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Shapes;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// How high a body is, for tg (docs/ai/specs/real-3d-bodies.md, part B). DEVIATION(DV435): a body that comes over a hole falls by gravity on the controller, as its client
// predicts it. tg puts its mover on the level below at once (zMove), and tg's impact (its damage, a fall on to the next level) comes when the body is down.
public static partial class LocomotionSeam
{
    /// <summary>A fall of a body, as tg has it.</summary>
    internal sealed class FallMark
    {
        internal atom_movable Thing; // what falls: the mob, or the vehicle it drives
        internal float Levels; // how many levels so far, 0 while no impact waits
        internal turf From;
        internal bool New; // tg has taken it down a level and the body has not followed yet

        internal void Clear() => (Thing, Levels, From, New) = (null, 0f, null, false);
    }

    /// <summary>
    /// The fall of the body that carries a thing: a mob's own, an exosuit's, that of a vehicle or its driver, a loose thing's. Null for what has none and falls on an arc
    /// (<see cref="FlightSeam"/>): an item.
    /// </summary>
    internal static FallMark FallOf(World world, atom_movable falling)
    {
        Seam seam = Seam.Of(world);
        switch (falling)
        {
            case mob_living { buckled: null } mob:
                return seam.Capsules.TryGetValue(mob.dm_id, out Capsule c) && ReferenceEquals(c.Mob, mob) ? c.Fall : null;
            case obj_vehicle_sealed_mecha mech:
                return seam.Mechs.TryGetValue(mech.dm_id, out MechCapsule m) ? m.Fall : null;
            case obj_vehicle_ridden vehicle:
                return FindBody(seam, vehicle.dm_id)?.Fall;
            case obj thing when thing is not obj_item && IsLoose(world, thing):
                return PlaceFor(world, seam, thing).Fall;
            default:
                return null;
        }
    }

    /// <summary>Whether a thing's body is in the air: it comes over a hole without falling into it from the floor.</summary>
    internal static bool InTheAir(atom_movable thing)
        => World.CurrentOrNull is World world && thing != null && (HangsOn(thing)
            || TryGetState(world, thing is mob_living { buckled: obj_vehicle_ridden ridden } ? ridden.dm_id : thing.dm_id, out MotionState state, out _) && state.VelH != 0);

    // tg's part of a fall, after a step of the body: the impact once it is down, or that it goes through a level that has no floor there.
    private static async DmTask Falls(World world, Seam seam, FallMark fall, atom_movable mover, MotionState state)
    {
        if (fall.New || QDELETED(mover) || mover.loc is not turf here || (int)here.z != state.Z)
            return;
        bool through = state.VelH < 0 && state.Height <= 0 && seam.View.ShapeAt(state.TileX, state.TileY, state.Z).Open;
        if (fall.Levels > 0f && (through || state.VelH == 0))
        {
            (atom_movable thing, float levels, turf from) = (fall.Thing, fall.Levels, fall.From);
            fall.Clear();
            if (!QDELETED(thing))
                await here.zImpact(thing, levels, from); // it falls on from here, something takes it, or it lands
        }
        else if (through)
            await here.zFall(mover);
    }

    // Whether nothing takes a mover down through a hole (tg's ZMOVE_FALL_CHECKS), or somebody holds it up.
    private static bool Floats(atom_movable mover)
        => Dm.truthy(Dm.bitand(mover.movement_type, Dm.bitor(FLYING, FLOATING))) || HangsOn(mover)
            || (mover is not mob || HAS_TRAIT(mover, TRAIT_SPACEWALK) || HAS_TRAIT(mover, TRAIT_FREE_FLOAT_MOVEMENT)) && !Dm.truthy(mover.has_gravity()); // (any other mob without gravity drifts)

    // The body, for what it stands on and what is in its way.
    private static MotionParams BodyOf(Capsule c) => new(0f, RadiusOf(c), true, 1, IsNoClip(c.Mob), PassesFlaps: PassesFlaps(c.Mob), Passes: PassesOf(c.Mob), Tall: TallOf(c));

    private static readonly MotionParams GhostBody = new(0f, MotionMath.DefaultRadius, true, 1, NoClip: true), MechBody = new(0f, MotionMath.MechRadius, true, 1, Tall: MotionStep.StoopHeight),
        VehicleBody = new(0f, MotionMath.VehicleRadius, true, 1, Tall: MotionMath.VehicleTall);

    /// <summary>
    /// DEVIATION(DV2012): whether a body off the floor goes over a thing that stands in tg's way: its feet are over all of it, or no more than a step lower. tg lets one
    /// walk on only from a table to the next one.
    /// </summary>
    internal static bool IsOver(atom_movable mover, atom_movable thing)
    {
        if (mover is not (mob_living or obj_vehicle) || World.CurrentOrNull is not World world || !TryGetState(world, mover.dm_id, out MotionState state, out MotionParams body)
            || state.Height <= 0 || ShapeIndex.Of(world).Find(thing) is not { Stops: Stops.Everybody } solid)
            return false;
        int over = MotionStep.OverTop(Seam.Of(world).View, in state, in body);
        foreach (ShapeBox box in solid.Walk)
            if (box.Y1 > over || box.Y1 >= WalkTile.Full)
                return false;
        return true;
    }
}
