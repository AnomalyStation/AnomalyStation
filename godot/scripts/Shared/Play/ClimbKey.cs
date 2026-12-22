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
    /// The client's part of the server's DV422 rule for the up-a-level key (<c>ClientSeam.ChangesLevel</c>): the mob moves through walls (a ghost,
    /// basic incorporeal movement), floats without gravity (wings included), stands on a ladder's tile, or looks through a camera
    /// eye (the AI, a mob steering an eye). The client is not told of tg's FLYING and FLOATING movement types (carp, constructs, the dev fly command, a
    /// leap), of other incorporeal movement (a revenant), of a mob that moves in zero gravity on its own, nor of the blob overmind: for those it answers
    /// false, and only the server's answer to the plain up-a-level key is right.
    /// </summary>
    public static bool ChangesLevel(bool noClip, bool weightless, bool onLadder, bool cameraEye) => noClip || weightless || onLadder || cameraEye;

    /// <summary>
    /// Whether a press of the up-a-level key climbs instead (<see cref="PlayOptions.UpKeyClimbs"/>): with the switch on, where the mob would not change
    /// level, and on a thing the server offers Climb for. Otherwise the key does what it did before: up a level, or nothing.
    /// </summary>
    public static bool UpKeyClimbs(bool option, bool changesLevel, ContextHintsMessage hints) => option && !changesLevel && Offers(hints);

    /// <summary>What a press of the climb key does.</summary>
    public enum Press
    {
        /// <summary>Nothing: no Climb is offered and the key is not the up-a-level key.</summary>
        Nothing,

        /// <summary>The wheel's Climb on the hovered thing.</summary>
        Climb,

        /// <summary>The up-a-level key's press, as the key without its modifiers would be.</summary>
        UpLevel,
    }

    /// <summary>
    /// What the climb key does, where <paramref name="plainKey"/> is the action of the key pressed without its modifiers (Space for Shift+Space). Where
    /// that is the up-a-level key and the mob changes level as far as the client knows (<see cref="ChangesLevel"/>), changing level comes first, as it
    /// did before the climb key took the chord (a press with Shift held fell back to the plain key, <see cref="KeyBindings.MatchPress"/>). Else the
    /// climb where the server offers one. Else the up-a-level press all the same, so a mob the client cannot judge still goes up with Shift held: the
    /// server does nothing with it for a mob that cannot change level (DV1091).
    /// </summary>
    public static Press OnPress(bool changesLevel, ContextHintsMessage hints, PlayAction? plainKey)
    {
        bool upKey = plainKey == PlayAction.MoveUpLevel;
        if (changesLevel && upKey)
            return Press.UpLevel;
        if (Offers(hints))
            return Press.Climb;
        return upKey ? Press.UpLevel : Press.Nothing;
    }
}
