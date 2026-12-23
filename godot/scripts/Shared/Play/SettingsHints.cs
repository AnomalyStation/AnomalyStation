using Tx = Anomaly.Client.Texts.client_Shared_Play_SettingsHints;

namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// The key names in the Settings window's explanations and a few tooltips, taken from the player's bindings (<see cref="KeyChips"/>), so they follow
/// the preset and the player's own keys. An action with no key reads "unbound".
/// </summary>
public static class SettingsHints
{
    /// <summary>The label of the first key of <paramref name="action"/>, or "unbound".</summary>
    public static string Key(KeyBindings bindings, PlayAction action) => KeyChips.KeyOf(bindings, action) ?? "unbound";

    /// <summary>The "Use in hand: eat, drink, open" switch's explanation.</summary>
    public static string UseInHand(KeyBindings bindings)
        => Loc.T(Tx.the_use_in_hand_key_on_held, Key(bindings, PlayAction.ActivateInHand), Key(bindings, PlayAction.AltUseInHand));

    /// <summary>The "Interact to sit" switch's explanation.</summary>
    public static string InteractToSit(KeyBindings bindings)
        => Loc.T(Tx.the_interact_key_or_a_click_with, Key(bindings, PlayAction.WorldInteract));

    /// <summary>DV1755: the "Up-a-level key climbs" switch's explanation.</summary>
    public static string UpKeyClimbs(KeyBindings bindings)
        => $"The up-a-level key ({Key(bindings, PlayAction.MoveUpLevel)}) climbs the table, rail or crate you face and can reach, as the climb key ({Key(bindings, PlayAction.Climb)}) does. "
        + "Anywhere else it does what it always does, and when you can go up a level (on a ladder, floating, as a ghost) it still goes up. "
        + "On with SS14 faithful, off otherwise.";

    /// <summary>The "Hold to switch walk and run" switch's explanation.</summary>
    public static string WalkHold(KeyBindings bindings)
        => Loc.T(Tx.on_the_walk_key_switches_walk_and, Key(bindings, PlayAction.ToggleMoveIntent));

    /// <summary>The "Hold for free cursor" switch's explanation.</summary>
    public static string FreeCursor(KeyBindings bindings)
        => Loc.T(Tx.the_cursor_mode_key_frees_the_mouse, Key(bindings, PlayAction.CursorMode));

    /// <summary>The first and last action buttons' keys as one phrase ("Shift+1 to Shift+9"), "unbound" when neither has one.</summary>
    public static string ActionRowKeys(KeyBindings bindings)
    {
        string first = KeyChips.KeyOf(bindings, PlayAction.ActionButton1), last = KeyChips.KeyOf(bindings, PlayAction.ActionButton10);
        return first == null && last == null ? "unbound" : Loc.T(Tx.to, first ?? "unbound", last ?? "unbound");
    }

    /// <summary>The control preset drop-down's explanation: each set in a few words, Classic TG's keys read from its own stock layout.</summary>
    public static string Presets()
    {
        KeyBindings classic = KeyBindings.ClassicTg();
        string K(PlayAction action) => Key(classic, action);
        return Loc.T(Tx.switches_between_key_sets_each_keeping_y, K(PlayAction.MoveUpLevel), K(PlayAction.MoveDownLevel), K(PlayAction.HoldThrow));
    }

    /// <summary>
    /// The chat input's placeholder: the cursor-mode key returns to the game; Shift+Tab (the chat's own) and the cycle key switch the channel.
    /// With <paramref name="channel"/> (the channel button is off) it begins with the channel the line goes to.
    /// </summary>
    public static string ChatPlaceholder(KeyBindings bindings, string channel = null)
    {
        string cycle = KeyChips.KeyOf(bindings, PlayAction.CycleChannel);
        string next = cycle == null ? "Shift+Tab" : Loc.T(Tx.shift_tab_or, cycle);
        return (channel == null ? "" : (Loc.Find(channel) ?? Loc.Word(channel)) + ": ") + Loc.T(Tx.type_here_enter_sends_or_esc_returns, Key(bindings, PlayAction.CursorMode), next);
    }

    /// <summary>The chat window's mic button tooltip.</summary>
    public static string Mic(KeyBindings bindings)
        => Loc.T(Tx.hold_and_speak_your_words_go_into, Key(bindings, PlayAction.PushToTalkTyping));
}
