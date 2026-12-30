using System.Numerics;
using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// Whether the own hand reaches a thing as the server measures it (its <c>Reach</c>, DV2004): by where the server has the thing, which is not always where it is drawn. What the
/// client shows of a click before the server answers goes by this, or the server would take it back before the player's eyes.
/// </summary>
public static class OwnReach
{
    /// <summary>The server takes every item to reach so far from where it lies: to each side, and up (metres).</summary>
    public const float ItemSize = 0.25f;

    private const float OnTile = 0.45f; // (an item's pixel offset takes it no farther from the middle of its tile, in tiles)

    /// <param name="world">The replica.</param>
    /// <param name="eye">The eye, metres east, up from the floor of level <paramref name="z"/>, and south.</param>
    /// <param name="z">The level the eye is on.</param>
    /// <param name="thing">A door, or an item.</param>
    public static bool Touches(ReplicaWorld world, Vector3 eye, int z, ReplicaEntity thing)
    {
        EntityState at = thing.State;
        eye.Y -= (at.Z - z) * TileSpace.LevelHeight;
        bool Within(Vector3 low, Vector3 high) => Vector3.Distance(eye, Vector3.Clamp(eye, low, high)) <= world.Own.HandReach;
        if (at.Door != null)
        {
            var middle = new Vector3(TileSpace.WorldX(at.X), 0f, TileSpace.WorldZ(at.Y));
            const float metre = MotionMath.SubunitsPerTile / TileSpace.TileSize;
            foreach (ref readonly WalkBox box in world.ShapeAt(at.X, at.Y, at.Z).Boxes)
                if ((box.Kind & BoxKind.Door) != 0
                    && Within(middle + new Vector3(box.West, box.Bottom, -box.North) / metre, middle + new Vector3(box.East, box.Top, -box.South) / metre))
                    return true;
            return false;
        }
        (float x, float y, float up) = (at.X, at.Y, 0f);
        if (!at.Flight.IsNone && !at.Flight.IsMoving)
            (x, y, up) = (at.Flight.X0, at.Flight.Y0, at.Flight.Lift0 / FlightArc.PixelsPerTile * TileSpace.TileSize);
        else
        {
            if (RiderPose.LiesIn(thing, world) is long into and not 0 && world.TryGet(into, out ReplicaEntity carrier) && carrier.State.HasPos)
                (x, y) = (carrier.State.PosX / 256f, carrier.State.PosY / 256f);
            if (world.TryGetAppearance(at.Appearance, out AppearanceEntry look))
                (x, y) = (x + Math.Clamp(look.PixelX / 32f, -OnTile, OnTile), y + Math.Clamp(look.PixelY / 32f, -OnTile, OnTile));
        }
        int rests = MotionStep.RestHeight(world.CollisionView, MotionMath.Quantize(x), MotionMath.Quantize(y), at.Z, MotionParams.DefaultRun with { Radius = 0f });
        var spot = new Vector3(TileSpace.WorldX(x), Math.Max(up, MotionMath.ToTiles(rests) * TileSpace.TileSize), TileSpace.WorldZ(y));
        return Within(spot - new Vector3(ItemSize, 0f, ItemSize), spot + new Vector3(ItemSize));
    }
}
