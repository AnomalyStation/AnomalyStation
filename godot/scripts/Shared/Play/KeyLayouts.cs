using System.Linq;
using Anomaly.Client.Shared.Tgui.Interfaces;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// The player's keys for tg's keybinding datums as the server reads them (protocol version 119, <see cref="KeyLayoutMessage"/>): each datum's name
/// from tg's <c>name</c> var, its keys in tg's key form ("Q", "CtrlQ"), as the Controls page has them. A mouse button or a lone modifier is no key
/// tg's text can name, and is left out.
/// </summary>
public static class KeyLayouts
{
    // the datums the client has an action of its own for (the others are TgKeybindings')
    private static readonly (PlayAction Action, string Name)[] Own =
    {
        (PlayAction.DropItem, "drop_item"), (PlayAction.SwapHand, "swap_hands"), (PlayAction.ActivateInHand, "activate_inhand"),
        (PlayAction.QuickEquip, "quick_equip"), (PlayAction.QuickEquipBag, "quick_equip_bag"), (PlayAction.QuickEquipBelt, "quick_equip_belt"),
        (PlayAction.QuickEquipLeftPocket, "quick_equip_lpocket"), (PlayAction.QuickEquipRightPocket, "quick_equip_rpocket"),
        (PlayAction.QuickEquipSuitStorage, "quick_equip_suit_storage"), (PlayAction.ThrowMode, "toggle_throw_mode"), (PlayAction.HoldThrow, "hold_throw_mode"),
        (PlayAction.StopPulling, "stop_pulling"), (PlayAction.Resist, "resist"), (PlayAction.Rest, "rest"),
        (PlayAction.ToggleCombatMode, "toggle_combat_mode"), (PlayAction.ToggleMoveIntent, "toggle_move_intent"), (PlayAction.ViewPetCommands, "view_pet_commands"),
    };

    /// <summary>The message for <paramref name="bindings"/>: every datum with at least one key tg can name, at most <see cref="Limits.MaxKeyLayoutKeys"/> keys each.</summary>
    public static KeyLayoutMessage Of(KeyBindings bindings)
    {
        IEnumerable<(PlayAction Action, string Name)> all = Own.Concat(TgKeybindings.All.Select(kb => (kb.Action, kb.Name)));
        KeyLayoutEntry[] entries = all
            .Select(d => new KeyLayoutEntry(d.Name, bindings.KeysOf(d.Action).Select(Combo).Where(k => k != null).Distinct().Take(Limits.MaxKeyLayoutKeys).ToArray()))
            .Where(e => e.Keys.Length > 0 && KeybindingNames.IsValid(e.Name))
            .Take(Limits.MaxKeyLayoutEntries).ToArray();
        return new KeyLayoutMessage(entries);
    }

    /// <summary>A binding name ("Ctrl_Q", "Kp8") in tg's key form ("CtrlQ", "Numpad8"), or null for one tg has no name for (a mouse button, a modifier alone).</summary>
    public static string Combo(string binding)
    {
        if (string.IsNullOrEmpty(binding))
            return null;
        string[] parts = binding.Split('_');
        return KeyComboModal.Format(parts[^1], parts.Contains("Alt"), parts.Contains("Ctrl"), parts.Contains("Shift"));
    }
}
