using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;
using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

/// <summary>DV127: orientation and placement of the composed human picture in the support's horizontal plane.</summary>
public static class PlayerSpritePose
{
    private static bool HumanPath(string path) => path == "/mob/living/carbon/human"
        || path?.StartsWith("/mob/living/carbon/human/", StringComparison.Ordinal) == true;

    // Prediction can omit the server's noclip bit from the own pose.
    public static bool IsHuman(string path, byte posture, byte serverPosture = 0) =>
        !PostureBits.IsIncorporeal(posture) && !PostureBits.IsIncorporeal(serverPosture) && HumanPath(path);

    /// <summary>The same support cell for the camera and body. A moving arc can outlast the latest snapshot's flight.</summary>
    public static (int X, int Y, int Z)? SupportCell(string path, in EntityState state, in RenderPose pose, in FlightArc arc)
    {
        if (!PostureBits.IsLying(pose.Posture))
            return null;
        if (HumanPath(path) && (PostureBits.IsIncorporeal(pose.Posture) || PostureBits.IsIncorporeal(state.Posture)
            || arc.IsMoving || MathF.Abs(pose.Rise) >= 0.01f))
            return null;
        // The bed can be a tile ahead of its interpolated patient. A stationary arc is a valid landing point.
        return PostureBits.IsBuckled(state.Posture)
            ? (state.X, state.Y, state.Z)
            : ((int)MathF.Round(pose.X), (int)MathF.Round(pose.Y), pose.Z);
    }

    // Both pillows rise 75 mm above the mattress, the full depth of a human. Leave 10 mm above a
    // sheet (5 mm over the mattress), keeping the face clear of the pillow without raising the floor pose.
    public static float Clearance(string model)
        => model is "station_bed" or "emergency_stretcher" ? 0.015f : FloorLayers.BaseLift;

    public static float Yaw(byte posture, byte facing, string model, float modelYaw)
    {
        // The raster already contains tg's clockwise lying rotation. Its head points east at 90 degrees.
        float rotation = PostureBits.LyingAngle(posture) * (MathF.PI / 180f);
        float head = model switch
        {
            "operating_table" or "station_bed" => modelYaw - MathF.PI / 2,
            "emergency_stretcher" => modelYaw + MathF.PI / 2,
            "morgue_tray" => modelYaw,
            _ => -facing * (MathF.Tau / 256f)
        };
        return head + rotation;
    }

    // self_reflection.gdshaderinc reads the mode from anomaly_self_at.w. Zero clears the hidden body.
    public static (float Height, float Yaw, float Mode) ReflectionPlane(float originY, float facing, bool flat, float flatYaw, float depth)
        => flat && depth > 0f ? (originY + depth, flatYaw, 2f) : (originY, facing, 1f);

    public static (float X, float Y) Centre(Raster body, SpriteRect rect)
        => Centre(body, rect, out _);

    public static (float X, float Y) Centre(Raster body, SpriteRect rect, out (float Length, float Width) halfSize)
    {
        AtlasBuilder.TrimBounds(body, out int x, out int y, out int width, out int height);
        halfSize = ((float)(width * rect.PixelSize / 2), (float)(height * rect.PixelSize / 2));
        if (width == 0 || height == 0)
            return default;
        return ((float)(rect.Left + (x + width / 2.0) * rect.PixelSize),
            (float)(rect.Top - (y + height / 2.0) * rect.PixelSize));
    }
}
