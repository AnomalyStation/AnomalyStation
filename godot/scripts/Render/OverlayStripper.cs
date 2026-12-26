using System.Linq;
using System.Threading;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.Models;
using Anomaly.Protocol;

namespace Anomaly.Client.Render;

/// <summary>
/// The appearances of things whose pictures leave some overlays out because those are drawn another way (a C-4 charge stuck to a wall, a door, a table:
/// a model at its attach point, docs/ai/specs/models.md): <see cref="Strip"/> names a copy of an appearance without them, which this source resolves (everything
/// else is the inner source's). The copy has a reference of its own, so the compositor's and the atlas's caches keep the two apart (an item or a mob that
/// carries the same overlay keeps it in its picture). <see cref="FullSize"/> names a display case's item at its own size in the same way.
/// </summary>
public sealed class OverlayStripper : IAppearanceSource
{
    private const uint Base = 0xF0000000u;
    private static int _count; // static: the caches outlive a map's renderer

    private readonly IAppearanceSource _inner;
    private readonly Func<TableRef, bool> _hidden;
    private readonly Func<AppearanceEntry, TableRef> _shown;
    private readonly Dictionary<TableRef, TableRef> _stripped = new(), _full = new();
    private readonly Dictionary<TableRef, AppearanceEntry> _entries = new();
    private readonly HashSet<TableRef> _plain = new();

    /// <param name="inner">The appearances.</param>
    /// <param name="hidden">Whether an overlay is left out, whatever wears it.</param>
    /// <param name="shown">The one overlay left out of this appearance alone (a display case's item), or none.</param>
    public OverlayStripper(IAppearanceSource inner, Func<TableRef, bool> hidden, Func<AppearanceEntry, TableRef> shown = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _hidden = hidden ?? throw new ArgumentNullException(nameof(hidden));
        _shown = shown ?? (_ => TableRef.None);
    }

    /// <summary>The appearance without its hidden overlays: itself when it has none.</summary>
    public TableRef Strip(TableRef appearance)
    {
        if (appearance.IsNone || _entries.ContainsKey(appearance))
            return appearance;
        if (_stripped.TryGetValue(appearance, out TableRef known))
            return known;
        if (_plain.Contains(appearance) || !_inner.TryGetAppearance(appearance, out AppearanceEntry entry))
            return appearance;
        TableRef shown = entry.OverlayCount == 0 ? TableRef.None : _shown(entry);
        if (entry.OverlayCount == 0 || shown.IsNone && !entry.Overlays.Any(o => _hidden(o)))
        {
            _plain.Add(appearance); // an appearance never changes (a look that gains an overlay is a new one)
            return appearance;
        }
        return _stripped[appearance] = Name(entry.WithOverlays(o => !_hidden(o) && o != shown));
    }

    private TableRef Name(AppearanceEntry entry)
    {
        var look = new TableRef(unchecked(Base + (uint)Interlocked.Increment(ref _count)), true);
        _entries[look] = entry;
        return look;
    }

    /// <summary>A display case's item without the case's shrinking (<see cref="Showpieces.FullSize"/>); itself when the appearance is not known.</summary>
    public TableRef FullSize(TableRef showpiece)
    {
        if (_full.TryGetValue(showpiece, out TableRef known))
            return known;
        return _inner.TryGetAppearance(showpiece, out AppearanceEntry entry) ? _full[showpiece] = Name(Showpieces.FullSize(entry)) : showpiece;
    }

    /// <summary>True when <paramref name="appearance"/> has an overlay drawn another way.</summary>
    public bool HasHidden(TableRef appearance) => Strip(appearance) != appearance;

    public bool TryGetAppearance(TableRef reference, out AppearanceEntry entry)
        => _entries.TryGetValue(reference, out entry) || _inner.TryGetAppearance(reference, out entry);

    public string ResolveString(TableRef reference) => _inner.ResolveString(reference);

    public string ResolveResource(TableRef reference) => _inner.ResolveResource(reference);
}
