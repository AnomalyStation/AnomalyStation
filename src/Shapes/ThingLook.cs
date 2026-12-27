using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;

namespace Anomaly.Shapes;

/// <summary>One overlay of a thing, nested ones too: what a model's parts depend on.</summary>
public readonly record struct OverlayLook(string Icon, string State, byte Dir = 0, short PixelX = 0, short PixelY = 0, short PixelW = 0, float[] Transform = null);

/// <summary>
/// What a thing looks like as far as its shape depends on it. The client fills it from the replica and the server from the atom, so both get the same shape.
/// </summary>
public sealed class ThingLook
{
    /// <summary>The icon's path; a thing without one draws only its overlays, whose icon finds its model.</summary>
    public string Icon;

    public string State;

    public float[] Transform;

    /// <summary>The drawn pixel offset, which only the gateway's model reads (the rest is in the placement).</summary>
    public short PixelX, PixelY;

    /// <summary>The visible overlays in <c>ModelOverlays.All</c>'s order, without the emissives.</summary>
    public readonly List<OverlayLook> Overlays = new();

    private HashSet<string> _states;

    /// <summary>The overlays' icon states.</summary>
    public HashSet<string> OverlayStates
    {
        get
        {
            if (_states == null)
            {
                _states = new HashSet<string>(StringComparer.Ordinal);
                foreach (OverlayLook overlay in Overlays)
                    if (overlay.State != null)
                        _states.Add(overlay.State);
            }
            return _states;
        }
    }

    public string ModelIcon => Icon ?? Overlays.Find(o => o.Icon != null).Icon;
}
