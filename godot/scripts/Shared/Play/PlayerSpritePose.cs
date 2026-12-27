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

    /// <summary>
    /// DEVIATION(DV154): whether another's standing body may be raised onto the structure on the tile it is drawn over. It is drawn a moment behind the
    /// server, so a crate it pulls is already on the tile it is still drawn leaving: only one the server has on a solid tile climbed, and one
    /// that <paramref name="stood"/> on a structure stays up until it is drawn off it.
    /// </summary>
    public static bool StandsOnTop(ReplicaWorld replica, in EntityState state, bool stood) => stood || replica.IsSolid(state.X, state.Y, state.Z);

    // Both pillows rise 75 mm above the mattress, the full depth of a human. Leave 10 mm above a
    // sheet (5 mm over the mattress), keeping the face clear of the pillow without raising the floor pose.
    public static float Clearance(string model)
        => model is "station_bed" or "emergency_stretcher" ? 0.015f : FloorLayers.BaseLift;

    public static float Yaw(byte posture, byte facing, string model, float modelYaw)
    {
        // The raster already contains tg's clockwise lying rotation. Its head points east at 90 degrees.
        float rotation = PostureBits.LyingAngle(posture) * (MathF.PI / 180f);
        return HeadYaw(facing, model, modelYaw) + rotation;
    }

    /// <summary>The yaw the head points at (the flat shader's convention: its up, (-sin, 0, -cos), points to the head).</summary>
    public static float HeadYaw(byte facing, string model, float modelYaw)
        => HeadTurn(model) is float turn ? modelYaw + turn : -facing * (MathF.Tau / 256f);

    /// <summary>DV1747: the bed of a golf cart as what a body lies on, its head toward the cab.</summary>
    public const string CartBed = "golf_cart_bed";

    /// <summary>The yaw from a support model's -Z to its head end (the model unturned); null for a model with no head end of its own.</summary>
    public static float? HeadTurn(string model) => model switch
    {
        "operating_table" or "station_bed" => -MathF.PI / 2,
        "emergency_stretcher" => MathF.PI / 2,
        "morgue_tray" or "crematorium_tray" => 0f,
        // the capsule's raised headrest (stasis_v3_*.glb, Stasis_Head_Backplate) is at its -Z end
        "stasis" => 0f,
        CartBed => 0f,
        _ => null
    };

    /// <summary>
    /// The yaw of a body bag's picture (drawn from west to east): along the bed or tray it lies on, unturned elsewhere. A lying body's picture is
    /// turned already, clockwise by <paramref name="turn"/> radians (0: a bag's), and points its head the way <see cref="HeadYaw"/> does.
    /// </summary>
    public static float BagYaw(string model, float modelYaw, float turn = 0f)
        => HeadTurn(model) is float head ? modelYaw + head + (turn != 0f ? turn : MathF.PI / 2) : 0f;

    /// <summary>The way <see cref="HeadYaw"/> points, east and north.</summary>
    public static (double East, double North) HeadWay(float headYaw) => (-Math.Sin(headYaw), Math.Cos(headYaw));

    /// <summary>
    /// DEVIATION(DV1721): the lying card's picture right and up in the shaders' frame (x east, y up, z south) for tg's turned raster: its head is
    /// at the picture's right at <paramref name="lyingAngle"/> 90 and at its left at 270, and right x up is the card's normal (toward the viewer).
    /// </summary>
    public static (Vec3 Right, Vec3 Up) CardBasis(in LyingFrame frame, int lyingAngle)
    {
        LyingVec right = frame.Axis * (lyingAngle == 270 ? -1 : 1);
        LyingVec up = frame.Normal.Cross(right);
        return (Shader(right), Shader(up));
    }

    /// <summary>A point or a direction (east, north, up) in the shaders' frame (x east, y up, z south).</summary>
    public static Vec3 Shader(LyingVec v) => new(v.East, v.Up, -v.North);

    /// <summary>
    /// DEVIATION(DV1721): the frame a humanoid's card shows: its front (tg's south) seen from above when it lies face up, its back (north) when face
    /// down, and past the side switch the side frame whose face (turned by tg's lying angle: east's face is the picture's down at 90, its up at
    /// 270, west's the other way) points up for a body face up and down for one face down.
    /// </summary>
    public static byte CardDir(in LyingFrame frame, int lyingAngle, bool faceUp)
    {
        if (!frame.Side)
            return faceUp ? ByondDir.South : ByondDir.North;
        double upward = frame.Normal.Cross(frame.Axis * (lyingAngle == 270 ? -1 : 1)).Up;
        int faceY = (upward >= 0 ? 1 : -1) * (faceUp ? 1 : -1);
        bool east = lyingAngle == 270 ? faceY > 0 : faceY < 0;
        return east ? ByondDir.East : ByondDir.West;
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
