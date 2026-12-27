using System.Linq;
using System.Numerics;
using Anomaly.Client.Shared.Icons;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Models;

// Engine-free. The item a display case shows (docs/ai/specs/models.md, "Attach points").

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
