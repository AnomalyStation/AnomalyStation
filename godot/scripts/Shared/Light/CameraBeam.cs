using Anomaly.Client.Shared.World;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Light;

// DEVIATION(DV1111): the physical emitter points away from the lens pivot. Recover
// continuous aim from that displacement, before adding large world coordinates.
public static class CameraBeam
{
    public static bool Applies(string path, in LightState light) =>
        light.System == TgLightMath.OverlayLightBeam && light.Angle == FlashlightBeam.Angle * 2f
        && FlashlightBeam.IsBeam(light) && path != null && PropKinds.IsWallFin(path);

    public static (FlashlightBeam.Source Source, float Yaw, float Pitch) Pose(
        float x, float y, int z, float rise, byte mount, in LightState light)
    {
        var pivot = CameraViewPose.Of(0, 0, 1, mount);
        float dx = -light.OffsetX * TileSpace.TileSize - (pivot.X - TileSpace.WorldX(0));
        float dz = light.OffsetY * TileSpace.TileSize - (pivot.Z - TileSpace.WorldZ(0));
        float up = (light.Height - CameraViewPose.HeightShare) * TileSpace.TileSize;
        var source = new FlashlightBeam.Source(x - light.OffsetX, y - light.OffsetY, TileSpace.WorldY(z) + rise + pivot.Y + up);
        return (source, MathF.Atan2(-dx, -dz), MathF.Atan2(up, MathF.Sqrt(dx * dx + dz * dz)));
    }
}
