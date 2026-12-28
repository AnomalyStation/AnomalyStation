using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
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

    /// <summary>The fall of the body that carries a thing: a mob's own, an exosuit's, that of a vehicle's driver. Null for what has none and falls on an arc (<see cref="FlightSeam"/>).</summary>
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
                return seam.Rides.TryGetValue(vehicle.dm_id, out RideCapsule r) && r.DriverId != 0 && seam.Capsules.TryGetValue(r.DriverId, out Capsule driver)
                    && ReferenceEquals(DrivenRide(seam, driver.Mob), r) ? driver.Fall : null;
            default:
                return null;
        }
    }

    /// <summary>Whether a thing's body is in the air: it comes over a hole without falling into it from the floor.</summary>
    internal static bool InTheAir(atom_movable thing)
        => World.CurrentOrNull is World world && thing != null && TryGetState(world, thing is mob_living { buckled: obj_vehicle_ridden ridden } ? ridden.dm_id : thing.dm_id, out MotionState state, out _) && state.VelH != 0;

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

    // Whether nothing takes a mover down through a hole (tg's ZMOVE_FALL_CHECKS).
    private static bool Floats(atom_movable mover)
        => Dm.truthy(Dm.bitand(mover.movement_type, Dm.bitor(FLYING, FLOATING)))
            || (mover is not mob || HAS_TRAIT(mover, TRAIT_SPACEWALK) || HAS_TRAIT(mover, TRAIT_FREE_FLOAT_MOVEMENT)) && !Dm.truthy(mover.has_gravity()); // (any other mob without gravity drifts)

    // The body, for what it stands on and what is in its way.
    private static MotionParams BodyOf(Capsule c) => new(0f, RadiusOf(c), true, 1, IsNoClip(c.Mob), PassesFlaps: PassesFlaps(c.Mob), Passes: PassesOf(c.Mob));

    private static readonly MotionParams GhostBody = new(0f, MotionMath.DefaultRadius, true, 1, NoClip: true), MechBody = new(0f, MotionMath.MechRadius, true, 1),
        VehicleBody = new(0f, MotionMath.VehicleRadius, true, 1);

    /// <summary>
    /// DEVIATION(DV2012): tg lets a mob that stands on a table on to the next one: the table gives it TRAIT_ON_CLIMBABLE when it comes onto it. A body may also come there from something else that is
    /// as high, or out of the air: it gets the trait when its feet are over all that may be climbed on that tile. True when it got it now.
    /// </summary>
    private static bool StandsOver(World world, Capsule c, int x, int y)
    {
        if (c.State.Height <= 0 || HAS_TRAIT(c.Mob, TRAIT_ON_CLIMBABLE))
            return false;
        int feet = c.State.Height + (c.State.VelH == 0 ? MotionStep.StepUp : 0);
        bool any = false;
        foreach (WalkBox box in ShapeIndex.Of(world).WalkAt(x, y, c.State.Z).Boxes.Boxes)
        {
            if ((box.Kind & BoxKind.Climbed) == 0)
                continue;
            if (box.Top > feet)
                return false;
            any = true;
        }
        if (any)
            ADD_TRAIT(c.Mob, TRAIT_ON_CLIMBABLE, ELEMENT_TRAIT(typeof(datum_element_climb_walkable)));
        return any;
    }

    // It got the trait for a move that did not come about.
    private static void StandsNot(Capsule c, atom stood)
    {
        if (!QDELETED(c.Mob) && ReferenceEquals(c.Mob.loc, stood))
            REMOVE_TRAIT(c.Mob, TRAIT_ON_CLIMBABLE, ELEMENT_TRAIT(typeof(datum_element_climb_walkable)));
    }
}
