using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// DEVIATION(DV1769): the golf cart drives off the tile grid too (docs/ai/specs/free-vehicles.md, "The golf cart"). tg's cart is two things a tile
// apart, the cart and its bed, stepped together. Here the driver's capsule is the front, as for any ridden vehicle (LocomotionSeam.Rides.cs), and the
// bed follows it on a rigid rod (TrailerMotion). tg's bed stands on the tile under its end of the rod, so its load, its passengers, clicks and blows
// find it as they do in tg. A move that tg makes itself (a pull, a push, a throw) is still tg's step of both halves, onto two tiles in a row; the
// cart glides into line with them.

/// <summary>How golf carts drive in a world. The lengths are tiles, <paramref name="Back"/> the share of the speed.</summary>
/// <param name="Free">Whether they drive freely; false: tg's steps from tile to tile.</param>
/// <param name="Turn">The radius of the tightest circle the front can drive.</param>
/// <param name="Length">How far the bed's end is behind the front's.</param>
/// <param name="Radius">The radius of both ends.</param>
/// <param name="Back">The speed backward (tg: half of the speed forward).</param>
public readonly record struct CartDrive(bool Free, float Turn, float Length, float Radius, float Back)
{
    public const float MinTurn = 0.6f, MaxTurn = 6f;

    /// <summary>The bed's end stays between half a tile and a tile and a half behind, so that it stands on the next tile when the cart stands in line with the grid.</summary>
    public const float MinLength = 0.6f, MaxLength = 1.4f;

    /// <summary>Under half a tile, or the cart would fit no door.</summary>
    public const float MinRadius = 0.1f, MaxRadius = 0.45f;

    public const float MinBack = 0.1f, MaxBack = 1f;

    public static CartDrive Default => new(true, 1.25f, 1f, TrailerMotion.EndRadius, 0.5f);

    public bool IsValid => Turn >= MinTurn && Turn <= MaxTurn && Length >= MinLength && Length <= MaxLength
        && Radius >= MinRadius && Radius <= MaxRadius && Back >= MinBack && Back <= MaxBack;

    /// <summary>What <see cref="IsValid"/> asks for, in words.</summary>
    public static string Limits { get; } = string.Create(System.Globalization.CultureInfo.InvariantCulture,
        $"a golf cart's turning circle is {MinTurn} to {MaxTurn} tiles, its bed {MinLength} to {MaxLength} tiles behind, its ends' radius {MinRadius} to {MaxRadius} tiles, its speed backward {MinBack:0.##} to {MaxBack} of that forward");

    /// <summary>The driver's step parameters: <paramref name="walk"/> (the vehicle's speed is in it) with the cart's bulk, rod, steering and speed backward (<see cref="MotionParams.TrailerLength"/>).</summary>
    public MotionParams On(MotionParams walk)
        => walk with
        {
            Radius = Radius,
            IntentTilesPerTick = Length,
            IntentMoveDelayTicks = 0,
            Feel = walk.Feel with { BackSlow = Math.Clamp(1f - Back, 0f, MoveFeel.MaxSlow), StrafeSlow = Math.Clamp(1f - Length / Turn, 1f - TrailerMotion.MaxSteer, MoveFeel.MaxSlow) },
        };
}

public partial class obj_vehicle_ridden_golfcart
{
    // DV1769: whether the bridge drives this cart freely: it has a place in a world whose carts do (LocomotionSeam.RidesFree).
    internal bool dm_drives_free;

    // DV1769: driver_move's refusals of a cart without a charge
    public override bool capsule_ride_preview(mob_living driver) => cell != null ? Dm.num(cell.charge) > 0 : is_hotrod();
}

public static partial class LocomotionSeam
{
    // The bed of a golf cart's place (RideCapsule.Bed; the front is the RideCapsule's own State, whose Yaw is the cart's heading).
    internal sealed class BedPlace
    {
        internal obj_golfcart_rear Rear;
        internal long Id;
        internal int X, Y, Z;

        // Where it was when its passengers were last put on it (FollowCart): the driver's step has moved it on since. X, Y, Z again after each tick.
        internal (int X, int Y, int Z) Seat;

        // The tile tg's bed was on when it was last looked at or put somewhere: on another one, tg has moved it.
        internal (int X, int Y, int Z) Tile;

        // The heading a cart glides to that tg moved, while its front slides.
        internal ushort Toward;

        // The cart is to be brought into line with the grid (free driving was turned off).
        internal bool LineUp;

        internal void Hash(ref StateHasher h)
        {
            h.Add(Id);
            h.Add(X);
            h.Add(Y);
            h.Add(Z);
            h.Add(Tile.X);
            h.Add(Tile.Y);
            h.Add(Tile.Z);
            h.Add((int)Toward);
            h.Add(LineUp);
        }
    }

    /// <summary>How the golf carts of <paramref name="world"/> drive.</summary>
    public static CartDrive CartDriveOf(World world)
    {
        ArgumentNullException.ThrowIfNull(world);
        return Seam.Of(world).Cart;
    }

    /// <summary>Sets how the golf carts of <paramref name="world"/> drive (the dev command <c>golfcart</c>), those standing in it included.</summary>
    public static void SetCartDrive(World world, CartDrive drive)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (!drive.IsValid)
            throw new ArgumentOutOfRangeException(nameof(drive), drive, CartDrive.Limits);
        Seam seam = Seam.Of(world);
        bool lineUp = seam.Cart.Free && !drive.Free;
        seam.Cart = drive;
        foreach (RideCapsule r in seam.Rides.Values)
        {
            if (r.Vehicle is not obj_vehicle_ridden_golfcart cart)
                continue;
            cart.dm_drives_free = drive.Free;
            r.Bed.LineUp = lineUp;
            if (!drive.Free)
                r.DriverId = 0;
        }
    }

    /// <summary>From now on the bridge keeps the places of <paramref name="cart"/> and its bed (its Initialize, once the bed stands behind it).</summary>
    public static void RegisterCart(obj_vehicle_ridden_golfcart cart)
    {
        ArgumentNullException.ThrowIfNull(cart);
        World world = World.CurrentOrNull;
        if (world == null || cart.child == null)
            return;
        Seam seam = Seam.Of(world);
        if (!seam.Installed || QDELETED(cart) || seam.Rides.ContainsKey(cart.dm_id))
            return;
        RideCapsule r = RideCapsule.Create(cart);
        r.Bed = new BedPlace { Rear = cart.child, Id = cart.child.dm_id, Tile = TileUnder(cart.child) ?? default, Toward = r.State.Yaw };
        PlaceBed(seam, r);
        r.Bed.Seat = (r.Bed.X, r.Bed.Y, r.Bed.Z);
        seam.Rides.Add(cart.dm_id, r);
        seam.Beds.Add(r.Bed.Id, r);
        cart.dm_drives_free = seam.Cart.Free;
    }

    /// <summary>The bridge forgets <paramref name="cart"/> and its bed (its Destroy, while it still has one).</summary>
    public static void UnregisterCart(obj_vehicle_ridden_golfcart cart)
    {
        ArgumentNullException.ThrowIfNull(cart);
        World world = World.CurrentOrNull;
        if (world == null)
            return;
        Seam seam = Seam.Of(world);
        if (!seam.Rides.Remove(cart.dm_id, out RideCapsule r))
            return;
        if (r.Bed != null)
            seam.Beds.Remove(r.Bed.Id);
        cart.dm_drives_free = false;
    }

    /// <summary>Whether <paramref name="cart"/>'s Move runs now for its driver's capsule: the cart alone moves, its bed follows by <see cref="DriveCart"/>.</summary>
    public static bool IsCartDriven(obj_vehicle_ridden_golfcart cart)
        => cart is { dm_drives_free: true } && World.CurrentOrNull is World world && Seam.Of(world).Rides.TryGetValue(cart.dm_id, out RideCapsule r) && r.Bridging;

    /// <summary>
    /// Whether <paramref name="mover"/> crosses onto a tile as a continuous place now (a capsule's, an exosuit's or a ridden vehicle's Move): what stands
    /// there as another continuous place has blocked it by its circles, not by its tile.
    /// </summary>
    public static bool CrossesByPlace(atom_movable mover)
        => IsBridging(mover) || mover is obj_vehicle_ridden && World.CurrentOrNull is World world && Seam.Of(world).Rides.TryGetValue(mover.dm_id, out RideCapsule r) && r.Bridging;

    // The cart on whose freely driven bed a mob sits, or null.
    private static RideCapsule BedUnder(Seam seam, mob_living mob)
        => seam.Cart.Free && mob.buckled is obj_golfcart_rear rear && seam.Beds.TryGetValue(rear.dm_id, out RideCapsule r) && !QDELETED(r.Vehicle) ? r : null;

    private static (int X, int Y, int Z)? TileUnder(atom_movable thing)
        => thing.loc is turf t ? ((int)t.x, (int)t.y, (int)t.z) : null;

    // Where the bed is, from the front and the heading.
    private static void PlaceBed(Seam seam, RideCapsule r)
    {
        BedPlace bed = r.Bed;
        (bed.X, bed.Y) = TrailerMotion.BedOf(r.State.X, r.State.Y, r.State.Yaw, seam.Cart.Free ? seam.Cart.Length : 1f);
        bed.Z = TrailerMotion.LevelAt(seam.View, r.State.TileX, r.State.TileY, r.State.Z, MotionMath.TileOf(bed.X), MotionMath.TileOf(bed.Y));
    }

    // After the driver's step: tg's bed onto the tile under its end of the rod, and tg's dir of both halves after the heading.
    private static async DmTask DriveCart(Seam seam, RideCapsule r, Capsule driver)
    {
        var cart = (obj_vehicle_ridden_golfcart)r.Vehicle;
        BedPlace bed = r.Bed;
        if (QDELETED(cart) || QDELETED(bed.Rear) || driver.State.Slide.Active) // (while tg moves the cart its halves are where tg puts them)
            return;
        r.State = driver.State;
        PlaceBed(seam, r);
        // put down somewhere else (a fall, a teleport) with the bed's end in something solid: it swings to the nearest side that is free
        bool put = bed.Z != bed.Tile.Z || Math.Abs(MotionMath.TileOf(bed.X) - bed.Tile.X) > 1 || Math.Abs(MotionMath.TileOf(bed.Y) - bed.Tile.Y) > 1;
        if (put && seam.View.IsSolid(MotionMath.TileOf(bed.X), MotionMath.TileOf(bed.Y), bed.Z))
        {
            ushort heading = r.State.Yaw;
            foreach (int turn in new[] { 0, 1, 3, 2 })
            {
                r.State.Yaw = MotionFacing.YawOf(MotionFacing.Nearest(unchecked((ushort)(heading + turn * MotionFacing.QuarterTurn))));
                PlaceBed(seam, r);
                if (!seam.View.IsSolid(MotionMath.TileOf(bed.X), MotionMath.TileOf(bed.Y), bed.Z))
                    break;
            }
            driver.State.Yaw = r.State.Yaw;
        }
        if (locate(MotionMath.TileOf(bed.X), MotionMath.TileOf(bed.Y), bed.Z) is turf under)
        {
            if (!ReferenceEquals(bed.Rear.loc, under))
                await bed.Rear.follow_rod(under);
            if (QDELETED(cart) || QDELETED(bed.Rear))
                return;
            bed.Tile = TileUnder(bed.Rear) ?? bed.Tile;
        }
        byte current = (byte)Dm.num(cart.dir), facing = MotionFacing.DirOf(r.State.Yaw, current);
        if (facing != current)
        {
            await cart.setDir((float)facing); // vehicle_turned turns the driver
            if (!QDELETED(cart))
                cart.update_appearance(UPDATE_ICON); // turns the bed, which turns its passengers
        }
    }

    // After the capsules followed their locs: the cart's front is its driver's capsule, else it follows tg's moves; the bed is behind it on the rod, and
    // who sits on it with it.
    private static void FollowCart(Seam seam, RideCapsule r)
    {
        obj_vehicle_ridden vehicle = r.Vehicle;
        BedPlace bed = r.Bed;
        Capsule driver = seam.Cart.Free ? DriverCapsule(seam, r) : null;
        TakeDriver(r, driver);
        (int X, int Y, int Z)? stands = QDELETED(bed.Rear) ? null : TileUnder(bed.Rear);
        bool bedMoved = stands is { } at && at != bed.Tile;
        if (bedMoved)
            bed.Tile = stands.Value;
        if (driver != null && r.DriverId == driver.Id)
        {
            ushort heading = bedMoved ? LineOf(r) : r.State.Yaw;
            r.State = driver.State;
            r.State.Yaw = bed.Toward = driver.State.Yaw = heading; // the driver's own state carries the cart's heading, which its client predicts
        }
        else if (get_turf(vehicle) is turf here)
        {
            bool moved = ((int)here.x, (int)here.y, (int)here.z) != r.Tile;
            int cx = (int)here.x * MotionMath.SubunitsPerTile, cy = (int)here.y * MotionMath.SubunitsPerTile;
            // one that steps from tile to tile stands on the middles of its tiles, also when free driving was turned off just now
            bool aside = !seam.Cart.Free && !r.State.Slide.Active && (r.State.X != cx || r.State.Y != cy || r.State.Yaw != LineOf(r));
            if (moved || bedMoved || aside)
            {
                bed.Toward = LineOf(r);
                ushort ticks = GlideTicks(vehicle.glide_size);
                MotionStep.Displace(ref r.State, (int)here.x, (int)here.y, (int)here.z, ticks);
                if (!r.State.Slide.Active && moved && r.State.X == cx && r.State.Y == cy)
                    r.State.Yaw = bed.Toward; // put down somewhere else
                else if (!r.State.Slide.Active)
                    r.State.Slide = new Slide(cx, cy, Math.Max((ushort)1, ticks));
            }
            if (r.State.Slide.Active)
            {
                int turn = (short)(ushort)(bed.Toward - r.State.Yaw); // the short way round
                r.State.Yaw = unchecked((ushort)(r.State.Yaw + turn / r.State.Slide.TicksLeft));
                MotionStep.AdvanceSlide(ref r.State);
            }
        }
        PlaceBed(seam, r);
        (int X, int Y, int Z) before = bed.Seat;
        bed.Seat = (bed.X, bed.Y, bed.Z);
        if (!seam.Cart.Free || QDELETED(bed.Rear) || !Dm.truthy(bed.Rear.buckled_mobs))
            return;
        foreach (mob_living rider in Dm.each<mob_living>(bed.Rear.buckled_mobs))
        {
            if (seam.Capsules.TryGetValue(rider.dm_id, out Capsule c))
                SeatOnBed(ref c.State, bed, before);
        }
    }

    // A passenger's capsule is where the bed is; one that has just got on glides there.
    private static void SeatOnBed(ref MotionState rider, BedPlace bed, (int X, int Y, int Z) before)
    {
        bool seated = !rider.Slide.Active && (rider.X, rider.Y) == (before.X, before.Y);
        if (seated || rider.Z != bed.Z)
        {
            (rider.X, rider.Y, rider.Z) = (bed.X, bed.Y, bed.Z);
            rider.Slide = default;
        }
        else
            rider.Slide = new Slide(bed.X, bed.Y, rider.Slide.Active ? rider.Slide.TicksLeft : SeatTicks);
    }

    // tg's glide of a tile at the default glide size.
    private const ushort SeatTicks = 4;

    // The heading of a cart whose halves tg put on two tiles in a row, else its dir's.
    private static ushort LineOf(RideCapsule r)
    {
        if (TileUnder(r.Vehicle) is { } front && Math.Abs(front.X - r.Bed.Tile.X) + Math.Abs(front.Y - r.Bed.Tile.Y) == 1)
            return YawToward(front.X - r.Bed.Tile.X, front.Y - r.Bed.Tile.Y);
        return YawOfVehicle(r.Vehicle);
    }

    // The carts to bring into line, now that they step from tile to tile: the bed behind the cart, or on the first side with room.
    private static void LineUpCarts(World world, Seam seam)
    {
        foreach (RideCapsule r in new List<RideCapsule>(seam.Rides.Values))
        {
            if (r.Bed is not { LineUp: true } bed)
                continue;
            bed.LineUp = false;
            if (!QDELETED(r.Vehicle) && !QDELETED(bed.Rear) && r.Vehicle.loc is turf)
                Waiting.Detach(LineUp((obj_vehicle_ridden_golfcart)r.Vehicle));
        }
    }

    private static async DmTask LineUp(obj_vehicle_ridden_golfcart cart)
    {
        float facing = Dm.num(cart.dir);
        foreach (float turn in new[] { 0f, 90f, 270f, 180f })
        {
            float dir = Dm.turn(facing, turn);
            atom behind = get_step(cart, Dm.turn(dir, 180));
            if (behind == null || behind != cart.child.loc && !Dm.truthy(await behind.Enter(cart.child, cart.child.loc)))
                continue;
            await cart.setDir(dir);
            cart.update_appearance(UPDATE_ICON);
            await cart.child.move_from_parent(behind);
            return;
        }
    }

    // The circles of a freely driven cart for a capsule near (x, y).
    private static void GatherCart(Seam seam, RideCapsule r, int x, int y, int z, int range, List<CapsuleObstacle> into)
        => TrailerMotion.GatherRod((r.Id, r.State.X, r.State.Y, r.State.Z), (r.Bed.Id, r.Bed.X, r.Bed.Y, r.Bed.Z), seam.Cart.Radius, x, y, z, range, into);

    // The dense mobs near (x, y) that no capsule stands for (creatures, a person without a player), but for riders, whose mount stands for them.
    private static IEnumerable<mob_living> TileBodies(World world, Seam seam, int x, int y, int z, int range)
    {
        for (int ty = MotionMath.TileOf(y - range); ty <= MotionMath.TileOf(y + range); ty++)
        {
            for (int tx = MotionMath.TileOf(x - range); tx <= MotionMath.TileOf(x + range); tx++)
            {
                if (z < 1 || MapView.TurfAt(world, tx, ty, z) is not turf cell)
                    continue;
                foreach (atom thing in cell.dm_held)
                {
                    if (thing is mob_living body && body.gc_destroyed == null && Dm.truthy(body.density) && !seam.Capsules.ContainsKey(body.dm_id)
                        && body.buckled is not mob && !RidesFree(body.buckled))
                        yield return body;
                }
            }
        }
    }

    // The mob that a cart's step touched: a capsule's, or one without a capsule near the end that touched it.
    private static mob_living TouchedBody(World world, Seam seam, RideCapsule ride, bool byBed, long id)
    {
        if (seam.Capsules.TryGetValue(id, out Capsule other))
            return other.Mob;
        (int x, int y, int z) = byBed ? (ride.Bed.X, ride.Bed.Y, ride.Bed.Z) : (ride.State.X, ride.State.Y, ride.State.Z);
        foreach (mob_living body in TileBodies(world, seam, x, y, z, 2 * MotionMath.SubunitsPerTile))
        {
            if (body.dm_id == id)
                return body;
        }
        return null;
    }

    /// <summary>DV1769: <see cref="ICollisionView.StairShift"/> over the tg world, as the replica's <c>LevelShiftGuess</c> reads it: tg's stair_ascend off a flight's top stair.</summary>
    public static int StairShift(World world, int x, int y, int z, byte dir)
    {
        ArgumentNullException.ThrowIfNull(world);
        (int nx, int ny, byte back) = dir switch
        {
            MotionDir.North => (x, y + 1, MotionDir.South),
            MotionDir.South => (x, y - 1, MotionDir.North),
            MotionDir.East => (x + 1, y, MotionDir.West),
            _ => (x - 1, y, MotionDir.East),
        };
        if (LeadsUp(world, x, y, z, dir, nx, ny))
            return 1;
        return LeadsUp(world, nx, ny, z - 1, back, x, y) ? -1 : 0;
    }

    private static bool LeadsUp(World world, int x, int y, int z, byte dir, int toX, int toY)
    {
        if (!StairsAt(world, x, y, z, dir) || StairsAt(world, toX, toY, z, dir))
            return false;
        return MapView.TurfAt(world, x, y, z) is turf from && get_step_multiz(from, UP) is turf_open_openspace over
            && MapView.TurfAt(world, toX, toY, (int)over.z) is turf and not turf_open_openspace;
    }

    private static bool StairsAt(World world, int x, int y, int z, byte dir)
    {
        if (z < 1 || MapView.TurfAt(world, x, y, z) is not turf cell)
            return false;
        foreach (atom thing in cell.dm_held)
        {
            if (thing is obj_structure_stairs stairs && Dm.eq(stairs.dir, (float)dir))
                return true;
        }
        return false;
    }
}
