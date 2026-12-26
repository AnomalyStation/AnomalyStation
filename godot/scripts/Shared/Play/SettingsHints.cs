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
        => $"The use-in-hand key ({Key(bindings, PlayAction.ActivateInHand)}) on held food or a drink (a glass, a bottle, a can) eats or drinks, bite after bite, as clicking yourself with it does; "
        + "a beaker or another chemistry container keeps its own use in hand, the transfer amount (drink from one by clicking yourself with it); on a held medkit, toolbox, backpack or box it opens it. "
        + $"Items whose own use in hand does something (a bag empties, an empty box folds) keep it. The alt use-in-hand key ({Key(bindings, PlayAction.AltUseInHand)}) puts a held cigarette, cigar, pipe or vape in your mouth. "
        + "On with SS14-style and SS14 faithful, off with Classic TG.";

    /// <summary>The "Interact to sit" switch's explanation.</summary>
    public static string InteractToSit(KeyBindings bindings)
        => $"The interact key ({Key(bindings, PlayAction.WorldInteract)}), or a click with your hand empty, on a free chair, stool or bed sits you in it, as Buckle in the right-click menu does "
        + "(a click in combat mode does not); the same key or a click on the seat you sit in gets you up. Things with their own empty-hand use keep it. On with SS14-style and SS14 faithful, off with Classic TG.";

    /// <summary>DV1755: the "Up-a-level key climbs" switch's explanation.</summary>
    public static string UpKeyClimbs(KeyBindings bindings)
        => $"The up-a-level key ({Key(bindings, PlayAction.MoveUpLevel)}) climbs the table, rail or crate you face and can reach, as the climb key ({Key(bindings, PlayAction.Climb)}) does. "
        + "Anywhere else it does what it always does, and when you can go up a level (on a ladder, floating, as a ghost) it still goes up. "
        + "On with SS14 faithful, off otherwise.";

    /// <summary>The "Hold to switch walk and run" switch's explanation.</summary>
    public static string WalkHold(KeyBindings bindings)
        => $"On: the walk key ({Key(bindings, PlayAction.ToggleMoveIntent)}) switches walk and run while you hold it and back when you let go (/tg/'s 'Hold to toggle move intent'). "
        + "Off: each press switches once. On with Classic TG and SS14 faithful, off with SS14-style, until you change it.";

    /// <summary>The "Hold for free cursor" switch's explanation.</summary>
    public static string FreeCursor(KeyBindings bindings)
        => $"The cursor-mode key ({Key(bindings, PlayAction.CursorMode)}) frees the mouse only while you hold it, instead of switching on and off. Works with every preset.";

    /// <summary>The first and last action buttons' keys as one phrase ("Shift+1 to Shift+9"), "unbound" when neither has one.</summary>
    public static string ActionRowKeys(KeyBindings bindings)
    {
        string first = KeyChips.KeyOf(bindings, PlayAction.ActionButton1), last = KeyChips.KeyOf(bindings, PlayAction.ActionButton10);
        return first == null && last == null ? "unbound" : $"{first ?? "unbound"} to {last ?? "unbound"}";
    }

    /// <summary>The control preset drop-down's explanation: each set in a few words, Classic TG's keys read from its own stock layout.</summary>
    public static string Presets()
    {
        KeyBindings classic = KeyBindings.ClassicTg();
        string K(PlayAction action) => Key(classic, action);
        return "Switches between key sets, each keeping your own changes: Defaults is the game's keys, tg's own where the game has the action, "
            + $"Classic TG is tg's keys throughout ({K(PlayAction.MoveUpLevel)} and {K(PlayAction.MoveDownLevel)} change level, {K(PlayAction.HoldThrow)} held throws, "
            + "the keypad aims at body zones; the F keys are the same in every set). "
            + "SS14 faithful uses WASD only for movement, Shift+F, Shift+G and Shift+H for the pockets and suit storage, and 1 to 9 for the visible abilities. "
            + "Num 1 to Num 6 select equipment slots. Use the arrows to change ability pages. "
            + "'Default keys' puts back the stock keys of the set in use only. The switches below follow the set unless you change them yourself.";
    }

    /// <summary>
    /// The chat input's placeholder: the cursor-mode key returns to the game; Shift+Tab (the chat's own) and the cycle key switch the channel.
    /// With <paramref name="channel"/> (the channel button is off) it begins with the channel the line goes to.
    /// </summary>
    public static string ChatPlaceholder(KeyBindings bindings, string channel = null)
    {
        string cycle = KeyChips.KeyOf(bindings, PlayAction.CycleChannel);
        return $"{(channel == null ? "" : channel + ": ")}Type here; Enter sends, {Key(bindings, PlayAction.CursorMode)} or Esc returns to the game, Shift+Tab{(cycle == null ? "" : " or " + cycle)}: channel";
    }

    /// <summary>The chat window's mic button tooltip.</summary>
    public static string Mic(KeyBindings bindings)
        => $"Hold and speak: your words go into the input (speech to text; {Key(bindings, PlayAction.PushToTalkTyping)} does it too while typing)";
}
