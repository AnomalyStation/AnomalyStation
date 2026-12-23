using System.Net;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AntagInfoNightmare;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoNightmare.tsx: the nightmare's info window
// (/datum/antagonist/nightmare's ui_name, no data): the greeting and three tips beside the powers. The greeting's light eater is in the
// notice colour, so it is the chat's HTML text (UiKind.Html, which reads inline color), as AntagInfoMorph's quote; tgui-core's
// BlockQuote is a box. Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoNightmare
{
    // tg: AntagInfoNightmare.tsx:5
    private const string TipColor = "white";
    private const string NoticeColor = "lightblue";

    private static string Span(string color, string text) => "<span style='color:" + color + "'>" + WebUtility.HtmlEncode(text) + "</span>";

    private static string Plain(string text) => WebUtility.HtmlEncode(text);

    // The chat's HTML text does not size itself to its lines: about 38 characters a line of 13 px text in the left column (46.2% of 620 px).
    private static UiNode Html(string key, string html, int charactersPerLine)
    {
        int characters = WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(html, "<[^>]*>", "")).Length;
        int lines = Math.Max(1, (characters + charactersPerLine - 1) / charactersPerLine);
        return new UiNode(UiKind.Html) { Key = key, TextValue = html, Height = (lines * 21 + 4) + "px" };
    }

    private static UiNode Power(string key, string label, string text)
        => new UiNode(UiKind.LabeledItem) { Key = key, Label = label }.With(new UiNode(UiKind.Box) { Key = key, Wrap = true, Text = text });

    // tg: AntagInfoNightmare.tsx:13
    public static UiNode Render(TguiContext c)
    {
        // tg: AntagInfoNightmare.tsx:21  <BlockQuote>
        string quote = Plain(Tx.you_are_a_creature_from_beyond_the.Text)
            + Span(NoticeColor, Tx.light_eater.Text) + Plain(Tx.to_dim_the_station_making_hunting_easier.Text);
        // tg: AntagInfoNightmare.tsx:33  <Stack.Item textColor="label">: the tips in tgui's label colour (#7e90a7), each "Tip #n:" in white
        string tips = Span(TipColor, Tx.tip_1.Text) + Plain(Tx.move_often_the_station_will_be_hunting.Text)
            + "<br>" + Span(TipColor, Tx.tip_2.Text) + Plain(Tx.pick_unfair_fights_you_are_incredibly_st.Text)
            + "<br>" + Span(TipColor, Tx.tip_3.Text) + Plain(Tx.fully_destroy_apcs_when_possible_instead.Text);
        // tg: AntagInfoNightmare.tsx:15  <Window width={620} height={380}><Window.Content backgroundColor="#0d0d0d"><Stack fill>
        return c.Window(620, 380, null,
            new UiNode(UiKind.Box) { Key = "content", Fill = true, Background = "#0d0d0d" }.With(
            new UiNode(UiKind.Stack) { Key = "columns", Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "left", Width = "46.2%" }.With(
                    new UiNode(UiKind.Section) { Key = "intro", Fill = true }.With(
                        new UiNode(UiKind.Stack) { Key = "intro", Vertical = true, Fill = true }.With(
                            new UiNode(UiKind.StackItem) { Key = "title" }.With(
                                new UiNode(UiKind.Box) { Key = "title", FontSize = "25px", Text = Tx.you_are_a_nightmare.Text }),
                            new UiNode(UiKind.StackItem) { Key = "quote" }.With(Html("quote", quote, 38)),
                            new UiNode(UiKind.Divider) { Key = "divider" },
                            new UiNode(UiKind.StackItem) { Key = "tips" }.With(
                                Html("tips", "<span style='color:#7e90a7'>" + tips + "</span>", 38))))),
                new UiNode(UiKind.StackItem) { Key = "right", Width = "53%" }.With(
                    new UiNode(UiKind.Section) { Key = "powers", Title = Tx.powers.Text, Fill = true }.With(
                        new UiNode(UiKind.LabeledList) { Key = "powers" }.With(
                            Power("dance", Tx.shadow_dance.Text, Tx.whilst_in_the_shadows_you_are_immune.Text),
                            Power("walk", Tx.shadow_walk.Text, Tx.you_are_allowed_unlimited_unrestricted_m.Text),
                            Power("heart", Tx.heart_of_darkness.Text, Tx.your_heart_invites_the_shadows_if_you.Text),
                            Power("eater", Tx.light_eater_2.Text, Tx.your_twisted_appendage_it_will_consume_t.Text)))))));
    }
}
