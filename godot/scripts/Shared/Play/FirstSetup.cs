using System.Linq;
using Tx = Anomaly.Client.Texts.client_Shared_Play_FirstSetup;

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
        FirstSetupPage.Welcome => Tx.welcome_to_anomaly_station.Text,
        FirstSetupPage.Controls => Tx.controls.Text,
        FirstSetupPage.Interface => Tx.@interface.Text,
        FirstSetupPage.Translation => Tx.chat_translation.Text,
        FirstSetupPage.TextToSpeech => Tx.text_to_speech.Text,
        FirstSetupPage.SpeechToText => Tx.speech_to_text.Text,
        _ => Tx.all_set.Text,
    };

    /// <summary>What the page's setting does, in a few lines; the keys it names follow <paramref name="bindings"/>.</summary>
    public static string TextOf(FirstSetupPage page, KeyBindings bindings) => page switch
    {
        FirstSetupPage.Welcome => Tx.space_station_13_in_first_person_before.Text,
        FirstSetupPage.Controls => Tx.a_control_preset_is_the_whole_set.Text,
        FirstSetupPage.Interface => Tx.the_look_of_the_windows_and_menus.Text,
        FirstSetupPage.Translation => Tx.translates_other_players_chat_lines_into.Text,
        FirstSetupPage.TextToSpeech => Tx.characters_lines_are_voiced_each_charact.Text,
        FirstSetupPage.SpeechToText => Loc.T(Tx.hold_and_speak_your_words_are_typed, Key(bindings, PlayAction.PushToTalk), Key(bindings, PlayAction.PushToTalkTyping)),
        _ => Loc.T(Tx.you_can_change_all_of_these_settings, Key(bindings, PlayAction.Options)),
    };

    /// <summary>The main actions the Controls page lists with their keys, each under a short name that fits the page's table.</summary>
    public static readonly (PlayAction Action, string Name)[] KeyActions =
    {
        (PlayAction.ToggleMoveIntent, Tx.walk_run.Text), (PlayAction.Rest, Tx.rest.Text), (PlayAction.ToggleCombatMode, Tx.combat_mode.Text),
        (PlayAction.CursorMode, Tx.cursor_mode.Text), (PlayAction.QuickEquip, Tx.quick_equip.Text), (PlayAction.DropItem, Tx.put_down.Text),
        (PlayAction.ThrowMode, Tx.@throw.Text), (PlayAction.SwapHand, Tx.swap_hands.Text), (PlayAction.SwapHeldItems, Tx.swap_held_items.Text),
        (PlayAction.ActivateInHand, Tx.use_in_hand.Text), (PlayAction.Say, Tx.say.Text), (PlayAction.Radio, Tx.radio.Text), (PlayAction.Ooc, Tx.ooc.Text),
        (PlayAction.MoveUpLevel, Tx.up_a_level.Text), (PlayAction.MoveDownLevel, Tx.down_a_level.Text), (PlayAction.Options, Tx.settings.Text),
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
