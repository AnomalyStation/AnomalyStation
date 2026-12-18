using System.Net;
using Anomaly.Protocol;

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
        string quote = Plain("You are a creature from beyond the stars that has incredibly strong powers in the darkness, becoming nigh unbeatable. "
                + "Unfortunately, you wither and burn away in the light. You must use your")
            + Span(NoticeColor, " light eater") + Plain(" to dim the station, making hunting easier.");
        // tg: AntagInfoNightmare.tsx:33  <Stack.Item textColor="label">: the tips in tgui's label colour (#7e90a7), each "Tip #n:" in white
        string tips = Span(TipColor, "Tip #1: ") + Plain("Move often. The station will be hunting you after you are discovered, so don't stay in one area for long.")
            + "<br>" + Span(TipColor, "Tip #2: ") + Plain("Pick unfair fights. You are incredibly strong in one versus one situations, use it. The more you fight, the harder it will be to keep it dark.")
            + "<br>" + Span(TipColor, "Tip #3: ") + Plain("Fully destroy APCs when possible. Instead of hunting lights that can be fixed, hunt the APCs which are harder to repair.");
        // tg: AntagInfoNightmare.tsx:15  <Window width={620} height={380}><Window.Content backgroundColor="#0d0d0d"><Stack fill>
        return c.Window(620, 380, null,
            new UiNode(UiKind.Box) { Key = "content", Fill = true, Background = "#0d0d0d" }.With(
            new UiNode(UiKind.Stack) { Key = "columns", Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "left", Width = "46.2%" }.With(
                    new UiNode(UiKind.Section) { Key = "intro", Fill = true }.With(
                        new UiNode(UiKind.Stack) { Key = "intro", Vertical = true, Fill = true }.With(
                            new UiNode(UiKind.StackItem) { Key = "title" }.With(
                                new UiNode(UiKind.Box) { Key = "title", FontSize = "25px", Text = "You are a Nightmare." }),
                            new UiNode(UiKind.StackItem) { Key = "quote" }.With(Html("quote", quote, 38)),
                            new UiNode(UiKind.Divider) { Key = "divider" },
                            new UiNode(UiKind.StackItem) { Key = "tips" }.With(
                                Html("tips", "<span style='color:#7e90a7'>" + tips + "</span>", 38))))),
                new UiNode(UiKind.StackItem) { Key = "right", Width = "53%" }.With(
                    new UiNode(UiKind.Section) { Key = "powers", Title = "Powers", Fill = true }.With(
                        new UiNode(UiKind.LabeledList) { Key = "powers" }.With(
                            Power("dance", "Shadow Dance", "Whilst in the shadows, you are immune to all ranged attacks, whilst also rapidly regenerating health."),
                            Power("walk", "Shadow Walk", "You are allowed unlimited, unrestricted movement in the dark. Light will pull you out of this."),
                            Power("heart", "Heart of Darkness", "Your heart invites the shadows. If you die in the darkness, you will eventually revive if left alone."),
                            Power("eater", "Light Eater", "Your twisted appendage. It will consume the light of what it touches, be it victim or object. After 7 seconds of being in jaunt, stabbing a foe will stun them or do extra damage.")))))));
    }
}
