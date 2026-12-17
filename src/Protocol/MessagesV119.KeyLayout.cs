namespace Anomaly.Protocol;

// Version 119 (docs/ai/specs/protocol.md section 123): the player's key layout.
// - KeyLayoutMessage (client to server, Control): the keys bound to each of tg's keybinding datums, in tg's key form ("Q", "CtrlQ", "Numpad8"),
//   so the server's tutorial names the key the player really has (tg reads them from the key_bindings preference).

/// <summary>Version 119: one keybinding datum (<see cref="KeybindingNames"/>) and its keys (<see cref="KeybindingNames.IsValidKeyCombo"/>, at most <see cref="Limits.MaxKeyLayoutKeys"/>).</summary>
public readonly record struct KeyLayoutEntry(string Name, string[] Keys);

/// <summary>Version 119: the player's keys for tg's keybinding datums: at most <see cref="Limits.MaxKeyLayoutEntries"/> datums, each with its keys; a datum not listed has none.</summary>
public sealed record KeyLayoutMessage(KeyLayoutEntry[] Entries);
