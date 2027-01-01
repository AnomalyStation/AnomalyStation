using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// DV1769: a golf cart that drives freely is two entities, tg's cart and its bed, each with a continuous place. The bed names the cart as its mount
// (NetField.Mount) while carts drive freely; without it the cart steps from tile to tile and its two tiles are solid.
public sealed partial class ReplicaWorld
{
    private const string CartPath = "/obj/vehicle/ridden/golfcart", CartBedPath = "/obj/golfcart_rear";

    // the beds of the freely driven carts, by the cart's id, gathered once per applied tick (the predictor asks every step)
    private readonly Dictionary<long, long> _cartBeds = new();
    private long _cartBedsTick = long.MinValue;
    private int _cartBedsCount = -1;

    /// <summary>The bed of the golf cart <paramref name="cart"/> (its entity's id) while it drives freely; null for any other thing and for a cart that steps from tile to tile.</summary>
    public ReplicaEntity FreeCartBed(long cart)
    {
        if (_cartBedsTick != Tick || _cartBedsCount != Count)
        {
            (_cartBedsTick, _cartBedsCount) = (Tick, Count);
            _cartBeds.Clear();
            foreach (ReplicaEntity e in Entities)
                if (IsCartBed(e) && e.State.Mount != 0)
                    _cartBeds[e.State.Mount] = e.Id;
        }
        return _cartBeds.TryGetValue(cart, out long id) && TryGet(id, out ReplicaEntity bed) ? bed : null;
    }

    /// <summary>DV1769: <see cref="ICollisionView.StairShift"/> over the replica, as the server's <c>LocomotionSeam.StairShift</c>.</summary>
    public int StairShift(int x, int y, int z, byte dir)
    {
        (int dx, int dy, byte back) = dir switch
        {
            MotionDir.North => (0, 1, MotionDir.South),
            MotionDir.South => (0, -1, MotionDir.North),
            MotionDir.East => (1, 0, MotionDir.West),
            _ => (-1, 0, MotionDir.East),
        };
        if (TopStair(x, y, z, dir, dx, dy))
            return StairLeadsUp(x, y, z, dx, dy) ? 1 : 0;
        return TopStair(x + dx, y + dy, z - 1, back, -dx, -dy) && StairLeadsUp(x + dx, y + dy, z - 1, -dx, -dy) ? -1 : 0;
    }

    private static bool IsCart(ReplicaEntity e) => e.HasPos && IsOrUnder(e.TypePath, CartPath);

    private static bool IsCartBed(ReplicaEntity e) => e.HasPos && IsOrUnder(e.TypePath, CartBedPath);

    // The people and monkeys without a player, gathered once per applied tick. A client knows no mob's density, and these are dense while they stand;
    // the server alone knows it of the other creatures, so running into one of those is corrected.
    private readonly List<ReplicaEntity> _tileBodies = new();
    private long _tileBodiesTick = long.MinValue;
    private int _tileBodiesCount = -1;

    private void GatherBodies(int x, int y, int z, int range, List<CapsuleObstacle> into)
    {
        if (_tileBodiesTick != Tick || _tileBodiesCount != Count)
        {
            (_tileBodiesTick, _tileBodiesCount) = (Tick, Count);
            _tileBodies.Clear();
            foreach (ReplicaEntity e in Entities)
                if (!e.HasPos && IsOrUnder(e.TypePath, "/mob/living/carbon"))
                    _tileBodies.Add(e);
        }
        foreach (ReplicaEntity e in _tileBodies)
        {
            EntityState s = e.State;
            if (s.Z != z || PostureBits.IsLying(s.Posture) || PostureBits.IsBuckled(s.Posture) && TryGet(s.Mount, out ReplicaEntity mount)
                && (IsOrUnder(mount.TypePath, "/mob") || IsOrUnder(mount.TypePath, "/obj/vehicle/ridden") || IsCartBed(mount)))
                continue; // a rider's mount stands for it
            TrailerMotion.GatherBody(s.Id, s.X, s.Y, x, y, range, into);
        }
    }

    // The circles of a freely driven cart, as the server's LocomotionSeam.GatherCart.
    private void GatherCart(ReplicaEntity cart, int x, int y, int z, int range, List<CapsuleObstacle> into)
    {
        if (FreeCartBed(cart.Id) is not ReplicaEntity rear)
            return;
        EntityState front = cart.State, bed = rear.State;
        TrailerMotion.GatherRod((front.Id, front.PosX, front.PosY, front.Z), (bed.Id, bed.PosX, bed.PosY, bed.Z), TrailerMotion.EndRadius, x, y, z, range, into);
    }
}
