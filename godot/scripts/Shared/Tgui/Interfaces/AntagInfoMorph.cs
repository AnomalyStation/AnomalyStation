using System.Net;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AntagInfoMorph;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoMorph.tsx: the morph's info window
// (/datum/antagonist/morph's ui_name, no data). The quote mixes coloured words into the text, so it is the chat's HTML text (UiKind.Html,
// which reads inline color), as AntagInfoBlob's lines. Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoMorph
{
    // tg: AntagInfoMorph.tsx:5
    private const string GoodColor = "lightgreen";
    private const string BadColor = "red";
    private const string NoticeColor = "lightblue";

    private static string Span(string color, string text) => "<span style='color:" + color + "'>" + WebUtility.HtmlEncode(text) + "</span>";

    private static string Plain(string text) => WebUtility.HtmlEncode(text);

    // tg: AntagInfoMorph.tsx:17
    public static UiNode Render(TguiContext c)
    {
        // tg: AntagInfoMorph.tsx:24  <BlockQuote>...</BlockQuote>
        string quote = Plain(Tx.a_shapeshifting_abomination_that_can_eat.Text)
            + Span(NoticeColor, Tx.using_your_assume_form_ability_on_it.Text) + " "
            + Span(BadColor, Tx.this_process_will_alert_any_nearby_obser.Text) + " "
            + Plain(Tx.while_morphed_you_move_faster_but_are.Text)
            + Span(BadColor, Tx.anyone_within_three_tiles_will_note_an.Text) + " "
            + Plain(Tx.you_can_attack_any_item_or_dead.Text)
            + Span(GoodColor, Tx.corpses_will_restore_your_health.Text) + " "
            + Plain(Tx.finally_you_can_restore_yourself_to_your.Text)
            + Span(NoticeColor, Tx.using_the_assume_form_ability_on_yoursel.Text);
        // The chat's HTML text does not size itself to its lines: about 85 characters a line of 13 px text in the 620 px window.
        int characters = WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(quote, "<[^>]*>", "")).Length;
        int lines = Math.Max(1, (characters + 84) / 85);
        // tg: AntagInfoMorph.tsx:19  <Window width={620} height={170} theme="abductor"><Window.Content><Stack vertical fill>
        c.WindowTheme = "abductor";
        return c.Window(620, 170, null,
            new UiNode(UiKind.Section) { Key = "content", Fill = true, Scrollable = true }.With(
                new UiNode(UiKind.Stack) { Key = "stack", Vertical = true, Fill = true }.With(
                    new UiNode(UiKind.StackItem) { Key = "title" }.With(
                        new UiNode(UiKind.Box) { Key = "title", FontSize = "25px", Text = Tx.you_are_a_morph.Text }),
                    new UiNode(UiKind.StackItem) { Key = "quote" }.With(
                        new UiNode(UiKind.Html) { Key = "quote", TextValue = quote, Height = (lines * 21 + 4) + "px" }))));
    }
}
