namespace Anomaly.Protocol;

// Protocol version 123 (docs/ai/specs/protocol.md section 127; the codec: Codec.V123.cs): where a dragged item fits.
// - InventoryFitsAsk (client to server, Control): a drag in the Tab inventory began on this item of the own inventory.
// - InventoryFits (server to client, State): the answer, read once from tg's own checks without side effects (the checks tg's slot hover
//   highlight makes): the own empty worn slots and hands, the own storages and the empty slots of the strip window open, that take the item.

/// <summary>Version 123: a drag in the Tab inventory began on <see cref="Item"/> (an entity id, above 0).</summary>
public sealed record InventoryFitsAskMessage(long Item);

/// <summary>Version 123: the places <see cref="Item"/> fits in now, as tg's checks say.</summary>
public sealed class InventoryFitsMessage
{
    /// <summary>Nothing fits anywhere: what a client starts from.</summary>
    public static readonly InventoryFitsMessage None = new();

    /// <summary>The item asked about.</summary>
    public long Item { get; init; }

    /// <summary>The own empty worn slots that take it: tg's slot bits, within <see cref="InventorySlots.Worn"/>.</summary>
    public int Slots { get; init; }

    /// <summary>The own empty hands that take it: bit (held index - 1), held indexes 1 to <see cref="Limits.MaxStorageHands"/>.</summary>
    public int Hands { get; init; }

    /// <summary>The own carried storages (and the other container) that take it, by entity, at most <see cref="Limits.MaxStorageEntries"/>.</summary>
    public long[] Storages { get; init; } = System.Array.Empty<long>();

    /// <summary>The strip window open to the player (tg's <c>"tgui-window-N"</c>: N), 0 for none.</summary>
    public int StripWindow { get; init; }

    /// <summary>That window's empty slots that take it: tg's strippable item keys, at most <see cref="Limits.MaxFitsStripKeys"/>.</summary>
    public string[] StripKeys { get; init; } = System.Array.Empty<string>();

    /// <summary>The held index <paramref name="hand"/> takes the item.</summary>
    public bool FitsHand(int hand) => hand >= 1 && hand <= Limits.MaxStorageHands && (Hands & (1 << (hand - 1))) != 0;

    public override string ToString()
        => $"Fits({Item}: slots {Slots:X}, hands {Hands:X}, storages [{string.Join(",", Storages)}], strip {StripWindow} [{string.Join(",", StripKeys)}])";
}
