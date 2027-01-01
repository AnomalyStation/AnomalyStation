using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.Infrastructure_Locomotion_LocomotionSeam_Rides;

namespace Anomaly.Core.Tg;

// DEVIATION(DV1719): a ridden vehicle drives off the tile grid, steered by its driver's capsule (docs/ai/specs/free-vehicles.md). tg steps it a
// tile per vehicle_move_delay in the eight directions (riding_vehicle.dm handle_ride). Here the driver's capsule walks at that speed with the
// vehicle's radius; handle_ride's head stays as the gate at tg's cadence, each tile crossing is the vehicle's Move (which carries its riders),
// each press is that Move into the blocked tile (Bump), each touch of another capsule is the vehicle's Bump of it. The vehicle faces the way
// it goes (tg's step turns it) and turns its riders (vehicle_turned). The rider stays the client's own entity, unlike an exosuit's pilot.
public static partial class LocomotionSeam
{
    // One ridden vehicle's continuous place: its driver's while one drives it, else where tg's moves leave it.
    internal sealed class RideCapsule
    {
        internal obj_vehicle_ridden Vehicle;
        internal long Id;
        internal MotionState State;
        internal bool Bridging;
        internal long DriverId; // the capsule whose place it is: its driver's, once that capsule sat down where the vehicle is
        internal BedPlace Bed; // DV1769: a golf cart's second half, null for every other vehicle

        // handle_ride's answer: it holds until the riding component's cooldown is over.
        internal bool GateAnswer = true;

        internal static RideCapsule Create(obj_vehicle_ridden vehicle)
        {
            var r = new RideCapsule { Vehicle = vehicle, Id = vehicle.dm_id };
            ushort yaw = YawOfVehicle(vehicle);
            turf where = get_turf(vehicle) as turf;
            r.State = where != null ? MotionState.AtTile((int)where.x, (int)where.y, (int)where.z, yaw) : new MotionState { Yaw = yaw };
            return r;
        }

        internal void Hash(ref StateHasher h)
        {
            h.Add(0x52494445); // "RIDE": a ridden vehicle's place
            h.Add(Id);
            h.Add(State.X);
            h.Add(State.Y);
            h.Add(State.Z);
            h.Add((int)State.Yaw);
            h.Add(State.Slide.TargetX);
            h.Add(State.Slide.TargetY);
            h.Add((int)State.Slide.TicksLeft);
            h.Add(GateAnswer);
            h.Add(DriverId);
            Bed?.Hash(ref h);
        }

        // The tile the place stands for: a slide's target while it slides (tg already moved the vehicle there).
        internal (int X, int Y, int Z) Tile => State.Slide.Active
            ? (MotionMath.TileOf(State.Slide.TargetX), MotionMath.TileOf(State.Slide.TargetY), State.Z)
            : (State.TileX, State.TileY, State.Z);
    }

    /// <summary>
    /// Whether <paramref name="thing"/> is a ridden vehicle that drives freely: every <c>/obj/vehicle/ridden</c>, a golf cart and its bed while the
    /// world's carts do (<see cref="CartDrive.Free"/>, DV1769). Such a vehicle does not make its tile solid; its capsule place is the obstacle.
    /// </summary>
    public static bool RidesFree(object thing) => thing switch
    {
        obj_vehicle_ridden_golfcart cart => cart.dm_drives_free,
        obj_golfcart_rear rear => rear.parent is { dm_drives_free: true },
        _ => thing is obj_vehicle_ridden,
    };

    /// <summary>Whether <paramref name="thing"/> is sent with a continuous place: a ridden vehicle, or a golf cart's bed, whichever way the carts drive now.</summary>
    public static bool HasRidePlace(object thing) => thing is obj_vehicle_ridden or obj_golfcart_rear;

    /// <summary>From now on the bridge keeps <paramref name="vehicle"/>'s place and its driver drives it freely (its Initialize).</summary>
    public static void RegisterRide(obj_vehicle_ridden vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        World world = World.CurrentOrNull;
        if (world == null || !RidesFree(vehicle))
            return;
        Seam seam = Seam.Of(world);
        if (!seam.Installed || QDELETED(vehicle) || seam.Rides.ContainsKey(vehicle.dm_id))
            return;
        seam.Rides.Add(vehicle.dm_id, RideCapsule.Create(vehicle));
    }

    /// <summary>The bridge forgets <paramref name="vehicle"/> (its Destroy).</summary>
    public static void UnregisterRide(obj_vehicle_ridden vehicle)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        World world = World.CurrentOrNull;
        if (world != null)
            Seam.Of(world).Rides.Remove(vehicle.dm_id);
    }

    /// <summary>Whether the bridge drives <paramref name="vehicle"/> freely.</summary>
    public static bool IsRideWalked(obj_vehicle_ridden vehicle)
    {
        World world = World.CurrentOrNull;
        return vehicle != null && world != null && Seam.Of(world).Rides.ContainsKey(vehicle.dm_id);
    }

    // The vehicle's facing as a compass yaw (its dir, a diagonal too).
    private static ushort YawOfVehicle(obj_vehicle_ridden vehicle)
    {
        int dir = (int)Dm.num(vehicle.dir);
        int dx = ((dir & MotionDir.East) != 0 ? 1 : 0) - ((dir & MotionDir.West) != 0 ? 1 : 0);
        int dy = ((dir & MotionDir.North) != 0 ? 1 : 0) - ((dir & MotionDir.South) != 0 ? 1 : 0);
        return dx == 0 && dy == 0 ? MotionFacing.YawOf(MotionDir.South) : YawToward(dx, dy);
    }

    private static datum_component_riding_vehicle RidingOf(obj_vehicle_ridden vehicle)
        => vehicle.GetComponent(typeof(datum_component_riding_vehicle)) as datum_component_riding_vehicle;

    // The ride a capsule mob sits on (as its driver or a passenger), or null.
    internal static RideCapsule RideOf(Seam seam, mob_living mob)
        => mob.buckled is obj_vehicle_ridden vehicle && seam.Rides.TryGetValue(vehicle.dm_id, out RideCapsule r) && !QDELETED(vehicle) && (r.Bed == null || seam.Cart.Free) ? r : null;

    // The ride this capsule mob drives now: it sits on it, on its turf, as a driver. Null otherwise.
    internal static RideCapsule DrivenRide(Seam seam, mob_living mob)
    {
        RideCapsule r = RideOf(seam, mob);
        if (r == null || mob.loc is not turf || !ReferenceEquals(mob.loc, r.Vehicle.loc) || !Dm.truthy(r.Vehicle.is_driver(mob)))
            return null;
        return r;
    }

    // tg's relaymove chain up to handle_ride's step, run when the riding component's cooldown is over; between, its answer holds.
    private static async DmTask<bool> RideGate(World world, RideCapsule r, mob_living driver, byte wishDir)
    {
        datum_component_riding_vehicle riding = RidingOf(r.Vehicle);
        if (riding == null)
            return false;
        if (Dm.world.time >= riding.vehicle_move_cooldown)
            r.GateAnswer = await r.Vehicle.capsule_ride_gate(driver, (float)wishDir);
        return r.GateAnswer;
    }

    // Whether the driver may set off now, for the predictor when no key is held (the gate's checks without their messages and timers).
    private static bool RidePreview(RideCapsule r, mob_living driver)
    {
        datum_component_riding_vehicle riding = RidingOf(r.Vehicle);
        // driver_move's refusals (riding_vehicle.dm:35), read without their messages and falls
        return riding != null && Dm.truthy(r.Vehicle.canmove) && Dm.truthy(riding.keycheck(driver)) && !HAS_TRAIT(driver, TRAIT_INCAPACITATED)
            && !(Dm.truthy(Dm.bitand(riding.ride_check_flags, RIDER_NEEDS_LEGS)) && HAS_TRAIT(driver, TRAIT_FLOORED))
            && !(Dm.truthy(Dm.bitand(riding.ride_check_flags, RIDER_NEEDS_ARMS)) && HAS_TRAIT(driver, TRAIT_HANDS_BLOCKED))
            && r.Vehicle.capsule_ride_preview(driver);
    }

    // The driver's step parameters: the vehicle's speed (handle_ride's delay a tile) and bulk.
    private static MotionParams RideParams(RideCapsule r, mob_living driver, MotionParams parameters, bool canMove, float speedScale)
    {
        float delay = RidingOf(r.Vehicle)?.capsule_move_delay(driver) ?? 2f;
        MotionParams ride = parameters with
        {
            TilesPerTick = MotionMath.TilesPerTickFor(delay, speedScale),
            Radius = MotionMath.VehicleRadius,
            CanMove = canMove,
            MoveDelayTicks = MoveDelayTicks(delay / speedScale),
            IntentTilesPerTick = 0f,
            IntentMoveDelayTicks = 0,
            Belt = default,
        };
        return r.Bed == null ? ride : Seam.Of(World.Current).Cart.On(ride);
    }

    // tg's step turns the vehicle toward the way it went; here the way it travels, with the facing hysteresis, so a slide along a wall does not flicker it.
    private static async DmTask RideFace(RideCapsule r, int dx, int dy)
    {
        if (dx == 0 && dy == 0 || QDELETED(r.Vehicle))
            return;
        obj_vehicle_ridden vehicle = r.Vehicle;
        byte current = (byte)Dm.num(vehicle.dir);
        byte facing = MotionFacing.DirOf(YawToward(dx, dy), current);
        if (facing != current)
            await vehicle.setDir((float)facing); // vehicle_turned turns the riders
    }

    // handle_ride's step for a crossing or a press: turf_check (the lava boat), the vehicle's Move (PASSMOB: the bodies on the tile are capsules;
    // update_dir FALSE: RideFace turns it), and the riders' offsets. tg's Move carries the riders. True when the vehicle stands on that turf after it.
    private static async DmTask<bool> RideMove(RideCapsule r, mob_living driver, turf to, byte dir, float speedScale)
    {
        obj_vehicle_ridden vehicle = r.Vehicle;
        datum_component_riding_vehicle riding = RidingOf(vehicle);
        if (to == null || riding == null)
            return false;
        if (!Dm.truthy(riding.turf_check(to, get_turf(vehicle) as turf)))
        {
            to_chat(driver, span_warning(I18n.T(Tx.can_not_go_onto, vehicle, to)));
            return false;
        }
        vehicle.set_glide_size(DELAY_TO_GLIDE_SIZE(riding.vehicle_move_delay / speedScale));
        float pass = vehicle.pass_flags, driverPass = driver.pass_flags;
        if (r.Bed != null)
            Dm.combine(ref driver.pass_flags, PASSMOB); // DV1769: the step has kept the cart clear of every body, so none on the tile stops its driver
        Dm.combine(ref vehicle.pass_flags, r.Bed == null ? PASSMOB : PASSMOB | PASSVEHICLE); // DV1769: nor do other vehicles' places block a cart by their tiles
        r.Bridging = true;
        object moved;
        try
        {
            moved = await vehicle.Move(to, (float)dir, 0, FALSE);
        }
        finally
        {
            r.Bridging = false;
            vehicle.pass_flags = pass;
            driver.pass_flags = driverPass;
        }
        bool arrived = Dm.truthy(moved) && ReferenceEquals(vehicle.loc, to);
        if (arrived && !QDELETED(riding))
            riding.update_parent_layer_and_offsets(vehicle.dir);
        return arrived;
    }

    // After the capsules followed their locs: each ride's place is its driver's capsule, else it follows tg's moves of the vehicle.
    private static void FollowRides(Seam seam)
    {
        if (seam.Rides.Count == 0)
            return;
        var ids = new List<long>(seam.Rides.Keys);
        foreach (long id in ids)
        {
            RideCapsule r = seam.Rides[id];
            obj_vehicle_ridden vehicle = r.Vehicle;
            if (QDELETED(vehicle))
            {
                seam.Rides.Remove(id);
                if (r.Bed != null)
                    seam.Beds.Remove(r.Bed.Id);
                continue;
            }
            if (r.Bed != null)
            {
                FollowCart(seam, r);
                continue;
            }
            r.State.Yaw = YawOfVehicle(vehicle);
            Capsule driver = DriverCapsule(seam, r);
            TakeDriver(r, driver);
            if (driver != null && r.DriverId == driver.Id)
            {
                r.State.X = driver.State.X;
                r.State.Y = driver.State.Y;
                r.State.Z = driver.State.Z;
                r.State.Slide = driver.State.Slide;
                continue;
            }
            turf here = get_turf(vehicle) as turf;
            if (here == null)
                continue;
            (int tx, int ty, int tz) = r.Tile;
            if ((int)here.x != tx || (int)here.y != ty || (int)here.z != tz)
                MotionStep.Displace(ref r.State, (int)here.x, (int)here.y, (int)here.z, GlideTicks(vehicle.glide_size));
            if (r.State.Slide.Active)
                MotionStep.AdvanceSlide(ref r.State); // nobody steps a vehicle no driver drives: its glide to where tg put it (a push) goes on here
        }
    }

    // A new driver slid onto the vehicle's place (Follow): from now on it is that place.
    private static void TakeDriver(RideCapsule r, Capsule driver)
    {
        if (driver == null)
            r.DriverId = 0;
        else if (r.DriverId != driver.Id && !driver.State.Slide.Active && driver.State.X == r.State.X && driver.State.Y == r.State.Y && driver.State.Z == r.State.Z)
            r.DriverId = driver.Id;
    }

    // The capsule of the mob that drives the ride and sits on its turf, else null.
    private static Capsule DriverCapsule(Seam seam, RideCapsule r)
    {
        obj_vehicle_ridden vehicle = r.Vehicle;
        if (vehicle.loc is not turf || !Dm.truthy(vehicle.buckled_mobs))
            return null;
        foreach (mob_living rider in Dm.each<mob_living>(vehicle.buckled_mobs))
        {
            if (ReferenceEquals(rider.loc, vehicle.loc) && seam.Capsules.TryGetValue(rider.dm_id, out Capsule c) && c.OnGrid && Dm.truthy(vehicle.is_driver(rider)))
                return c;
        }
        return null;
    }
}
