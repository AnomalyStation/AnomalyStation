using System.Linq;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Models;

/// <summary>
/// Nested source overlays, including independent slots that happen to display the same state. The emissives and emissive blockers (tg's EMISSIVE_PLANE) are
/// not among them: an emissive shares its visible twin's state (an APC's apcox-1 twice), so a model rule keyed on states would double or mistake it. They
/// are read apart, as <see cref="EmissiveStates"/>.
/// </summary>
public static class ModelOverlays
{
    /// <summary>The source overlay's own colour, including its alpha, without sampling its sprite.</summary>
    public static uint Tint(IAppearanceSource source, AppearanceEntry root, string state)
    {
        foreach (var overlay in All(source, root))
            if (source.ResolveString(overlay.Entry.IconState) == state)
                return overlay.Entry.Rgba;
        return ModelColors.NoTint;
    }

    public static IEnumerable<(TableRef Reference, AppearanceEntry Entry)> All(IAppearanceSource source, AppearanceEntry root)
    {
        var seen = new HashSet<TableRef>();
        // the root's underlays that show (tg's multilayer cable hub: a node per cable layer, alpha 0 while the layer is off), then its overlays
        foreach (TableRef under in root.Underlays)
        {
            if (seen.Add(under) && source.TryGetAppearance(under, out AppearanceEntry entry) && entry.Alpha > 0)
                yield return (under, entry);
        }
        var pending = new Stack<TableRef>(root.Overlays.AsEnumerable().Reverse());
        while (pending.Count > 0)
        {
            TableRef reference = pending.Pop();
            if (!seen.Add(reference) || !source.TryGetAppearance(reference, out AppearanceEntry entry) || FloorLayers.IsEmissive(entry.Plane))
                continue;
            yield return (reference, entry);
            foreach (TableRef child in entry.Overlays.AsEnumerable().Reverse())
                pending.Push(child);
        }
    }

    /// <summary>
    /// The overlay a <see cref="ModelPart.ShowsOverlay"/> part shows: the first one it names (<see cref="ModelPart.Overlays"/>), or, naming none, the first one
    /// no other part of the model names (an AI core's screen, whose face is any of tg's displays, beside its indicator lights).
    /// </summary>
    public static bool TryShownBy(ModelPart part, ModelEntry model, IAppearanceSource source, AppearanceEntry root, out TableRef reference, out string state)
    {
        foreach ((TableRef overlay, AppearanceEntry entry) in All(source, root))
        {
            state = source.ResolveString(entry.IconState) ?? string.Empty;
            string name = state;
            if (part.Overlays.Length > 0 ? !part.Overlays.Contains(name) : model.Parts.Values.Any(p => p.Overlays.Contains(name)))
                continue;
            reference = overlay;
            return true;
        }
        reference = default;
        state = null;
        return false;
    }

    /// <summary>
    /// The states of the root's emissives (EMISSIVE_PLANE overlays whose colour matrix lights a channel, tg's emissive_appearance), nested ones too; the
    /// blockers (alpha only) are not. A model's <c>glowOverlays</c> may name them.
    /// </summary>
    public static IEnumerable<string> EmissiveStates(IAppearanceSource source, AppearanceEntry root)
    {
        var seen = new HashSet<TableRef>();
        var pending = new Stack<TableRef>(root.Overlays);
        while (pending.Count > 0)
        {
            TableRef reference = pending.Pop();
            if (!seen.Add(reference) || !source.TryGetAppearance(reference, out AppearanceEntry entry))
                continue;
            if (FloorLayers.IsEmissive(entry.Plane))
            {
                if (entry.ColorMatrix is { Length: 20 } m && (m[16] > 0f || m[17] > 0f || m[18] > 0f))
                    yield return source.ResolveString(entry.IconState) ?? string.Empty;
                continue;
            }
            foreach (TableRef child in entry.Overlays)
                pending.Push(child);
        }
    }

    public static bool HasSlot(IAppearanceSource source, AppearanceEntry root, IReadOnlyCollection<string> states, short pixelW)
        => All(source, root).Any(o => o.Entry.PixelW == pixelW && states.Contains(source.ResolveString(o.Entry.IconState)));
}
