namespace Anomaly.Client.Shared.Models;

/// <summary>Where a bedsheet lies on the bed under it.</summary>
public static class LaidSheet
{
    /// <summary>
    /// A bedsheet covering the share <paramref name="from"/> to <paramref name="to"/> of a bed: its rectangle in a frame with the bed's foot at -X and its head
    /// at +X, and that frame's yaw in the model's. A bed with its head at -Z is measured by its mattress (null without one), any other by its face and depth.
    /// </summary>
    public static (float X0, float X1, float Z0, float Z1, float Turn)? OnBed(string model, (float Min, float Max) width, float depth,
        (float MinX, float MinZ, float MaxX, float MaxZ)? mattress, float from, float to)
    {
        if (PlayerSpritePose.HeadTurn(model) != 0f)
            // shortcut: the depth is taken as symmetric about the origin and the head as at +X; measure the mattress when such a bed is not centred
            return (width.Min + from * (width.Max - width.Min), width.Min + to * (width.Max - width.Min), -depth, depth, 0f);
        if (mattress is not { } m)
            return null;
        float length = m.MaxZ - m.MinZ;
        return (-m.MaxZ + from * length, -m.MaxZ + to * length, m.MinX, m.MaxX, MathF.PI / 2);
    }
}
