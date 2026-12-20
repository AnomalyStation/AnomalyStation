using System.Linq;

namespace Anomaly.Client.Shared;

/// <summary>The pages of the first-run setup, in order (D467).</summary>
public enum FirstSetupPage
{
    Welcome,
    Controls,
    Interface,
    Translation,
    TextToSpeech,
    SpeechToText,
    Done,
}

/// <summary>
/// D467: the first-run setup the lobby shows over everything until its last page is finished: one setting a page, each already on its current
/// value, with Back, Next and Skip (straight to the last page). Only the last page's Finish marks it done (<see cref="PlayOptions.FirstSetupDone"/>),
/// so a player who quits before it, or resets the settings, sees it again.
/// </summary>
public sealed class FirstSetup
{
    public static readonly int Count = Enum.GetValues<FirstSetupPage>().Length;

    public FirstSetupPage Page { get; private set; }

    /// <summary>The page's number from 1, for "2 / 7".</summary>
    public int Number => (int)Page + 1;

    public bool CanGoBack => Page > FirstSetupPage.Welcome;

    public bool Last => Page == FirstSetupPage.Done;

    public void Next()
    {
        if (!Last)
            Page++;
    }

    public void Back()
    {
        if (CanGoBack)
            Page--;
    }

    public void Skip() => Page = FirstSetupPage.Done;

    /// <summary>The last page's Finish: the setup does not open again.</summary>
    public static void Finish(PlayOptions options) => options.FirstSetupDone = true;

    /// <summary>Whether the lobby opens it: not yet finished, and not a scripted run, unless <c>--first-setup</c> asked for it.</summary>
    public static bool Opens(PlayOptions options, bool scripted, bool forced) => forced || (!scripted && !options.FirstSetupDone);

    public static string TitleOf(FirstSetupPage page) => page switch
    {
        FirstSetupPage.Welcome => "Welcome to Anomaly Station",
        FirstSetupPage.Controls => "Controls",
        FirstSetupPage.Interface => "Interface",
        FirstSetupPage.Translation => "Chat translation",
        FirstSetupPage.TextToSpeech => "Text to speech",
        FirstSetupPage.SpeechToText => "Speech to text",
        _ => "All set",
    };

    /// <summary>What the page's setting does, in a few lines; the keys it names follow <paramref name="bindings"/>.</summary>
    public static string TextOf(FirstSetupPage page, KeyBindings bindings) => page switch
    {
        FirstSetupPage.Welcome => "Space Station 13 in first person. Before your first round, a few settings worth a look: one a page, each with a short "
            + "word on what it does and a way to try it. Pick what suits you, or keep the default and press Next. Skip goes straight to the end.",
        FirstSetupPage.Controls => "A control preset is the whole set of keys. Defaults are tg's keys where the game has the action, Classic TG is tg's keys "
            + "throughout, SS14 faithful is Space Station 14's. The table shows the main keys of the one you pick.",
        FirstSetupPage.Interface => "The look of the windows and menus, how the HUD is laid out, and how big the whole interface is: the HUD, the chat and "
            + "every window with its text. The theme shows on this window at once, the size once the pointer leaves its slider; the layout shows in the round.",
        FirstSetupPage.Translation => "Translates other players' chat lines into your language, with the original under the translation. It runs on your "
            + "computer; turning it on downloads its model (a few hundred megabytes).",
        FirstSetupPage.TextToSpeech => "Characters' lines are voiced, each character with its own voice (picked in Character Setup). Runs on your computer; "
            + "turning it on downloads its model.",
        FirstSetupPage.SpeechToText => $"Hold {Key(bindings, PlayAction.PushToTalk)} and speak: your words are typed into the chat ({Key(bindings, PlayAction.PushToTalkTyping)} "
            + "while typing). Runs on your computer; turning it on downloads its model.",
        _ => $"You can change all of these settings at any time in Settings ({Key(bindings, PlayAction.Options)}, or the Esc menu, or Settings in the lobby).\n\n"
            + "In Graphics, a higher quality preset gives a better picture. If the game runs slowly, lower the preset, the render scale or the "
            + "fullscreen resolution there.\n\nSettings also holds every key binding, the HUD and its sizes, audio, chat and accessibility options, and much more.",
    };

    /// <summary>The main actions the Controls page lists with their keys, each under a short name that fits the page's table.</summary>
    public static readonly (PlayAction Action, string Name)[] KeyActions =
    {
        (PlayAction.ToggleMoveIntent, "Walk / run"), (PlayAction.Rest, "Rest"), (PlayAction.ToggleCombatMode, "Combat mode"),
        (PlayAction.CursorMode, "Cursor mode"), (PlayAction.QuickEquip, "Quick equip"), (PlayAction.DropItem, "Put down"),
        (PlayAction.ThrowMode, "Throw"), (PlayAction.SwapHand, "Swap hands"), (PlayAction.SwapHeldItems, "Swap held items"),
        (PlayAction.ActivateInHand, "Use in hand"), (PlayAction.Say, "Say"), (PlayAction.Radio, "Radio"), (PlayAction.Ooc, "OOC"),
        (PlayAction.MoveUpLevel, "Up a level"), (PlayAction.MoveDownLevel, "Down a level"), (PlayAction.Options, "Settings"),
    };

    /// <summary>The Controls page's table: each main action's short name and its keys ("unbound" for none).</summary>
    public static IEnumerable<(string Action, string Keys)> KeyRows(KeyBindings bindings)
        => KeyActions.Select(a => (a.Name, Keys(bindings, a.Action)));

    private static string Keys(KeyBindings bindings, PlayAction action)
    {
        IReadOnlyList<string> keys = bindings.KeysOf(action);
        return keys.Count == 0 ? "unbound" : string.Join(", ", keys.Select(KeyChips.Label));
    }

    private static string Key(KeyBindings bindings, PlayAction action) => KeyChips.KeyOf(bindings, action) ?? "its key (unbound now)";
}
