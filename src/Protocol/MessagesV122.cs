namespace Anomaly.Protocol;

// Protocol version 122 (docs/ai/specs/protocol.md section 126). The private block ends with [byte guess limits] (OwnGuessLimits):
// what the own mob's empty-handed click does not do the way a human's does, so the client guesses no pick-up or no door opened
// by that click. The server decides it from the mob (tg's checks), so the client copies none of tg's rules about who can hold what.

/// <summary>Version 122: the own mob's clicks the client must not guess.</summary>
[System.Flags]
public enum OwnGuessLimits : byte
{
    None = 0,

    /// <summary>A click on an item does not put it in the active hand: no usable active hand, or the hand refuses items
    /// (a xenomorph's claws, tg's itempicky component).</summary>
    NoPickup = 1,

    /// <summary>A click on a closed door does not open it as a hand does (tg's attack_hand): a xenomorph pries it, an animal attacks it.</summary>
    NoDoorByHand = 2,

    All = NoPickup | NoDoorByHand,
}

public sealed partial class OwnBlock
{
    /// <summary>Version 122: the own mob's clicks the client must not guess.</summary>
    public OwnGuessLimits GuessLimits { get; set; }
}
