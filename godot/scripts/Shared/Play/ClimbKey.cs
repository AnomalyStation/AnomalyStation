using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// DEVIATION(DV1755): a key starts tg's climb on the thing the crosshair points at, by sending the wheel's Climb (DV156: tg's drag of oneself onto
/// it, D230), the server's to check: its time, stun and knock-off stay tg's. Only where the server offers Climb for the hovered thing, which it does
/// for a thing in reach whose climbable element's <c>can_climb</c> passes (RadialExtras.CanClimb). tg has no climb key, only the drag.
/// </summary>
public static class ClimbKey
{
    /// <summary>
    /// The label of the server's Climb entry (RadialExtras.cs; I18n.T("Climb")), told apart by this English label as <see cref="InteractToSit.BuckleLabel"/>
    /// tells Buckle: Buckle, Climb, Climb in and Piggyback are all the same drop of oneself onto the thing. If the label is ever translated, the key
    /// climbs nothing (nothing else is sent).
    /// </summary>
    public const string ClimbLabel = "Climb";

    /// <summary>
    /// Whether the server offers Climb for the hovered thing and the drop that climbs it does nothing else: never where it also offers Buckle, since
    /// tg's drag onto a thing that is both would be the thing's to choose, and the key must never sit one down.
    /// </summary>
    public static bool Offers(ContextHintsMessage hints)
        => hints != null && hints.TargetKind == TargetKind.Entity
            && hints.Hints.Exists(h => h.Action == ContextHintAction.DropSelf && h.Label == ClimbLabel)
            && !hints.Hints.Exists(h => h.Action == ContextHintAction.DropSelf && h.Label == InteractToSit.BuckleLabel);

    /// <summary>
    /// Whether a press of the up key climbs (<see cref="PlayOptions.UpKeyClimbs"/>): with the switch on, on a thing the server offers Climb for, and not where the key already
    /// takes the mob up (<paramref name="goesUp"/>: it flies, or is at a ladder).
    /// </summary>
    public static bool UpKeyClimbs(bool option, bool goesUp, ContextHintsMessage hints) => option && !goesUp && Offers(hints);

    /// <summary>What a press of the climb key does.</summary>
    public enum Press
    {
        /// <summary>Nothing: no Climb is offered and the key is not the up key.</summary>
        Nothing,

        /// <summary>The wheel's Climb on the hovered thing.</summary>
        Climb,

        /// <summary>The up key's press, as the key without its modifiers would be.</summary>
        Up,
    }

    /// <summary>
    /// What the climb key does, where <paramref name="plainKey"/> is the action of the key pressed without its modifiers (Space for Shift+Space). Where
    /// that is the up key and it takes the mob up (<paramref name="goesUp"/>: it flies, or is at a ladder), that comes first: Shift held along changes
    /// nothing. Else the climb where the server offers one. Else the up key's press all the same, which does nothing for a mob on its feet.
    /// </summary>
    public static Press OnPress(bool goesUp, ContextHintsMessage hints, PlayAction? plainKey)
    {
        bool upKey = plainKey == PlayAction.MoveUp;
        if (goesUp && upKey)
            return Press.Up;
        if (Offers(hints))
            return Press.Climb;
        return upKey ? Press.Up : Press.Nothing;
    }
}
