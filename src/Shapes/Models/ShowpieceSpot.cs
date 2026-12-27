using System.Numerics;

namespace Anomaly.Client.Shared.Models;

/// <summary>
/// Where and how big a model shows the item inside it (the catalog's <c>showpiece</c>): <paramref name="At"/> is where the item's lowest drawn pixel stands (metres in
/// the fitted model's own frame, before it is turned or placed); <paramref name="Scale"/> is its size as a share of the size it has lying about; an item that is
/// then wider than <paramref name="Width"/> or higher than <paramref name="Height"/> (metres, the room under the glass) is drawn smaller, until it fits.
/// </summary>
public sealed record ShowpieceSpot(Vector3 At, float Scale, float Width, float Height)
{
    /// <summary>
    /// The share of its size lying about that a picture <paramref name="width"/> by <paramref name="height"/> metres (as large as it lies about) is drawn at.
    /// </summary>
    public float ScaleOf(float width, float height)
    {
        float scale = Scale;
        if (width > 0f)
            scale = Math.Min(scale, Width / width);
        if (height > 0f)
            scale = Math.Min(scale, Height / height);
        return scale;
    }
}
