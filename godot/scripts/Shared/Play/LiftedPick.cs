using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

internal static class LiftedPick
{
    // ChunkPlanner adds whole levels to a cobweb's height when it hangs in an open shaft.
    public static int Levels(in Placed placed, string typePath)
        => placed.Kind == PlacedKind.Billboard && placed.Height >= TileSpace.LevelHeight - 1e-3
            && typePath != null && PropKinds.Is(typePath, ChunkPlanner.CobwebType)
            ? (int)Math.Floor((placed.Height + 1e-3) / TileSpace.LevelHeight) : 0;

    // The pick walks one level at a time. Keep the entity ID and world height while expressing the picture in the drawn level.
    public static PickShape StandingPicture(in Placed placed, int levels, double east, double north, double up, SpriteRect rect, ComposedRaster raster)
        => PickShape.StandingPicture(placed.EntityId, PickSurface.StaticProp, placed.X, placed.Y, placed.Z + levels,
            east, north, up - levels * TileSpace.LevelHeight, rect, raster.Image, raster.OriginX, raster.OriginY);

    // The crosshair's reach estimate uses the cobweb's turf, as the server does when it receives the entity ID.
    public static PickHit ForReach(in PickHit hit, ReplicaWorld replica)
        => hit.Surface == PickSurface.StaticProp && hit.Kind == TargetKind.Entity && replica != null
            && replica.TryGet(hit.Id, out ReplicaEntity entity)
            && entity.State.Z < hit.Z && entity.TypePath != null && PropKinds.Is(entity.TypePath, ChunkPlanner.CobwebType)
            ? hit with { Z = entity.State.Z } : hit;
}
