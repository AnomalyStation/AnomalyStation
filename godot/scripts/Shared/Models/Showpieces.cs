using System.Linq;
using System.Numerics;
using Anomaly.Client.Shared.Icons;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Models;

// Engine-free. The item a display case shows (docs/ai/specs/models.md, "Attach points").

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

/// <summary>
/// tg's showpiece (displaycase.dm update_overlays): the item's icon, state and own overlays as one overlay of the case, its <c>transform</c> shrunk
/// (<c>*= 0.6</c>). That shrinking tells it from every other overlay of a case: its glass, a charge stuck to it.
/// </summary>
public static class Showpieces
{
    /// <summary>True for an overlay drawn evenly smaller than its icon and not turned.</summary>
    public static bool Is(AppearanceEntry overlay)
        => overlay.Transform is { Length: 6 } t && t[0] > 0f && t[0] < 0.99f && MathF.Abs(t[0] - t[4]) < 0.001f && MathF.Abs(t[1]) < 0.001f && MathF.Abs(t[3]) < 0.001f;

    /// <summary>The showpiece among the overlays of <paramref name="root"/>, or none.</summary>
    public static TableRef Of(IAppearanceSource source, AppearanceEntry root)
        => root.OverlayCount == 0 ? TableRef.None : root.Overlays.FirstOrDefault(o => source.TryGetAppearance(o, out AppearanceEntry overlay) && Is(overlay), TableRef.None);

    /// <summary>A copy of the showpiece without the shrinking, so that all its pixels are drawn; the model's <see cref="ShowpieceSpot"/> gives its size.</summary>
    public static AppearanceEntry FullSize(AppearanceEntry showpiece)
    {
        AppearanceEntry copy = showpiece.WithOverlays(_ => true);
        copy.Transform = null;
        return copy;
    }
}
