using System.Net;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoVoidwalker.tsx: the voidwalker's info window
// (/datum/antagonist/voidwalker's ui_name, no data): the greeting and four tips beside the six powers. The tips' labels are white
// in tgui's label colour, so the tips are the chat's HTML text (UiKind.Html, which reads inline color), as AntagInfoNightmare's;
// tgui-core's BlockQuote is a box. Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoVoidwalker
{
    // tg: AntagInfoVoidwalker.tsx:5
    private const string TipColor = "white";
    private const string LabelColor = "#7e90a7";

    // The chat's HTML text does not size itself to its lines: its words are wrapped here as the window wraps them, about 42
    // characters a line of 13 px text in the left column (50% of 660 px).
    private const int LineCharacters = 42;

    private static string Tip(string label, string text)
        => "<span style='color:" + TipColor + "'>" + WebUtility.HtmlEncode(label) + " </span>" + WebUtility.HtmlEncode(text);

    private static UiNode Html(string key, string html)
    {
        int lines = 0;
        foreach (string paragraph in html.Split("<br>"))
        {
            string text = WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(paragraph, "<[^>]*>", ""));
            int width = 0;
            lines++;
            foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                int needed = width == 0 ? word.Length : width + 1 + word.Length;
                if (needed > LineCharacters && width > 0)
                {
                    lines++;
                    width = word.Length;
                }
                else
                    width = needed;
            }
        }
        return new UiNode(UiKind.Html) { Key = key, TextValue = html, Height = (lines * 21 + 4) + "px" };
    }

    private static UiNode Power(string key, string label, string text)
        => new UiNode(UiKind.LabeledItem) { Key = key, Label = label }.With(new UiNode(UiKind.Box) { Key = key, Wrap = true, Text = text });

    // tg: AntagInfoVoidwalker.tsx:13
    public static UiNode Render(TguiContext c)
    {
        // tg: AntagInfoVoidwalker.tsx:28  <Stack.Item textColor="label">: four tips, each label in white, a blank line between them
        string tips = Tip("Survive:", "You have unrivaled freedom. Remain in space and no one can stop you. You can move through windows, so stay near them to always have a way out.")
            + "<br><br>" + Tip("Hunt:", "Pick unfair fights. Look for inattentive targets and strike at them when they don't expect you.")
            + "<br><br>" + Tip("Abduct:", "Your Unsettle ability stuns and drains your targets. Knock them out with your draining slash, take them to space (or nebula vomit) and enlighten them.")
            + "<br><br>" + Tip("Reap:", "Our students expell our essence regularly. We can use this to go where we could otherwise not, but we reabsorb this when we use it to leave. (You can dive in space vomit.)");
        // tg: AntagInfoVoidwalker.tsx:15  <Window width={660} height={660}><Window.Content backgroundColor="#0d0d0d"><Stack fill>
        return c.Window(660, 660, null,
            new UiNode(UiKind.Box) { Key = "content", Fill = true, Background = "#0d0d0d" }.With(
            new UiNode(UiKind.Stack) { Key = "columns", Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "left", Width = "50%" }.With(
                    new UiNode(UiKind.Section) { Key = "intro", Fill = true }.With(
                        new UiNode(UiKind.Stack) { Key = "intro", Vertical = true, Fill = true }.With(
                            new UiNode(UiKind.StackItem) { Key = "title" }.With(
                                new UiNode(UiKind.Box) { Key = "title", FontSize = "25px", Text = "You are the Voidwalker" }),
                            // tg: AntagInfoVoidwalker.tsx:22  <BlockQuote>
                            new UiNode(UiKind.StackItem) { Key = "quote" }.With(
                                new UiNode(UiKind.Box) { Key = "quote", Wrap = true,
                                    Text = "You are a creature from the void between stars. You were attracted to the radio signals being broadcasted by this station." }),
                            new UiNode(UiKind.Divider) { Key = "divider" },
                            new UiNode(UiKind.StackItem) { Key = "tips" }.With(
                                Html("tips", "<span style='color:" + LabelColor + "'>" + tips + "</span>"))))),
                // tg: AntagInfoVoidwalker.tsx:58  <Section fill title="Powers"><LabeledList>
                new UiNode(UiKind.StackItem) { Key = "right", Width = "50%" }.With(
                    new UiNode(UiKind.Section) { Key = "powers", Title = "Powers", Fill = true }.With(
                        new UiNode(UiKind.LabeledList) { Key = "powers" }.With(
                            Power("dive", "Space Dive", "You can move under the station from space, use this to hunt and get to isolated sections of space."),
                            Power("slash", "Draining Slash", "You take the breath right from their lungs and quickly take down even the strongest opponents. Should they resist, right-click allows you to do some raw damage. Your arms are otherwise not very sophisticated, and are not good for much more than just grabbing things."),
                            Power("physiology", "Cosmic Physiology", "Your natural camouflage makes you invisible in space, as well as mending any wounds your body might have sustained. You can move through glass freely, but are slowed in gravity."),
                            Power("unsettle", "Unsettle", "Target a victim while remaining only partially in their view to stun and weaken them, but also announce them your presence."),
                            Power("dash", "Cosmic Dash", "With a short range and negligible damage, it makes for a poor offensive tool, but great for quick escapes and repositions."),
                            Power("expand", "Expand", "For every lesson we teach, we grow in power. We can convert walls into glass to allow us to reach even further.")))))));
    }
}
