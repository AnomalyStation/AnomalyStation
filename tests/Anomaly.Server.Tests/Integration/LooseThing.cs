using Anomaly.Core.DmShim;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;

namespace Anomaly.Server.Tests.Integration;

/// <summary>Where a thing that nobody bolted down stands, for the tests that push and drag one.</summary>
internal static class LooseThing
{
    /// <summary>The place of a thing or a body on the server.</summary>
    public static MotionState At(RealHeadlessWorld w, atom_movable thing)
    {
        using (w.World.Enter())
            return LocomotionSeam.TryGetState(w.World, thing.dm_id, out MotionState state, out _) || ShapeIndex.Of(w.World).TryGetLoose(thing.dm_id, out state, out _) ? state
                : MotionState.AtTile((int)Dm.num(thing.x), (int)Dm.num(thing.y), (int)Dm.num(thing.z));
    }

    /// <summary>How far the middles of two are from each other on the server, in tiles.</summary>
    public static float Apart(RealHeadlessWorld w, atom_movable a, atom_movable b)
    {
        MotionState one = At(w, a), other = At(w, b);
        return MathF.Sqrt(((long)one.X - other.X) * (one.X - other.X) + ((long)one.Y - other.Y) * (one.Y - other.Y)) / MotionMath.SubunitsPerTile;
    }

    /// <summary>How long the rope is on which the player drags <paramref name="id"/>, in tiles.</summary>
    public static float Rope(RealHeadlessWorld.Player p, long id)
    {
        Assert.True(p.Session.Replica.CollisionView.TryGetThing(id, out _, out MotionParams dragged), "the client cannot drag it");
        MotionParams own = p.Session.Prediction.Params;
        return MotionMath.ToTiles(MotionStep.RopeLength(in dragged, in own));
    }

    /// <summary>How near the middle of one who walks (<paramref name="ux"/>, <paramref name="uy"/>) against a thing the thing's middle can be: its box touches the body. In tiles.</summary>
    public static float Contact(RealHeadlessWorld.Player p, long id, int ux, int uy)
    {
        Assert.True(p.Session.Replica.CollisionView.TryGetThing(id, out _, out MotionParams thing), "the client cannot push it");
        WalkBox box = thing.Cargo.Box;
        return MotionMath.DefaultRadius + MotionMath.ToTiles(ux > 0 ? -box.West : ux < 0 ? box.East : uy > 0 ? -box.South : box.North);
    }
}
