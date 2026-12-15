using System.Linq;
using System.Net;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoDemon.tsx: the slaughter and laughter
// demons' and the imp's info window (slaughter_antag.dm:38, imp_antag.dm:25): the fluff in red, the objectives, and for the demons
// the powers. The powers' names are coloured spans inside the text, so each is the chat's HTML text (UiKind.Html), as
// AntagInfoNightmare's quote. tg's rune columns ("YUKTOPUS" down each side) scroll down in a CSS loop (HellishRunes.scss); they are
// drawn standing still here. Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoDemon
{
    // tg: AntagInfoDemon.tsx:8
    private const string JauntColor = "lightblue";
    // tg: AntagInfoDemon.tsx:12
    private const string InjureColor = "yellow";

    private const double HostChrome = 1 + 16 + 8;
    private const double TallerText = 20;

    private static string Span(string color, string text) => "<span style='color:" + color + "'>" + WebUtility.HtmlEncode(text) + "</span>";

    // The chat's HTML text does not size itself to its lines: about 70 characters a line of 13 px text in the middle column.
    private static UiNode Html(string key, string html)
    {
        int characters = WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(html, "<[^>]*>", "")).Length;
        int lines = Math.Max(1, (characters + 69) / 70);
        return new UiNode(UiKind.Html) { Key = key, TextValue = html, Height = (lines * 21 + 4) + "px" };
    }

    // tg: AntagInfoDemon.tsx:96  DemonRunes: "YUKTOPUS" four times down a 20 px column (HellishRunes__demonrune). tg's column is
    // far taller than the window and its section cuts it (overflow hidden) while it scrolls by. A Godot container is never smaller
    // than its content, so a column of all 32 letters stretched the window's content to about three times its height (the powers
    // went below the fold and the vertical scrollbar pushed the 544 px middle into a sideways one): the still column holds only the
    // letters that fit the window, one text of lines.
    private const int RuneLetters = 9;

    private static UiNode DemonRunes(string key)
    {
        const string word = "YUKTOPUS";
        string letters = string.Join("\n", Enumerable.Range(0, RuneLetters).Select(i => word[i % word.Length]));
        return new UiNode(UiKind.Section) { Key = key, Fill = true }.With(
            new UiNode(UiKind.Box) { Key = key, FontSize = "20px", TextAlign = "center", Text = letters });
    }

    // tg: AntagInfoDemon.tsx:22
    public static UiNode Render(TguiContext c)
    {
        string fluff = c.Data.Str("fluff");
        IReadOnlyList<UiValue> objectives = c.Data.Arr("objectives");
        bool explain_attack = c.Data.Truthy("explain_attack");

        // tg: AntagInfoDemon.tsx:33  <Stack vertical width="544px" fill>: 544 px is the room the 620 px window leaves between the rune
        // columns, and tgui clips the few pixels it may overrun. Here the grown middle item gives the column that room itself: a fixed
        // 544 px overran the window's margins by a few pixels and scrolled it sideways.
        // tg: AntagInfoDemon.tsx:36  <Section fill scrollable={objectives.length > 2}>: the section takes the height the powers leave.
        // The HUD's text runs taller than tgui's, so it always scrolls here: a scrolled section has no minimum height and gives way,
        // and the powers stay whole in view (it shows no bar while its content fits).
        var middle = new UiNode(UiKind.Stack) { Key = "middle", Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "main", Grow = 1 }.With(
                new UiNode(UiKind.Section) { Key = "main", Fill = true, Scrollable = true }.With(
                    new UiNode(UiKind.Stack) { Key = "main", Vertical = true }.With(
                        new UiNode(UiKind.StackItem) { Key = "fluff" }.With(
                            new UiNode(UiKind.Box) { Key = "fluff", TextAlign = "center", Color = "red", FontSize = "20px", Wrap = true, Text = fluff }),
                        new UiNode(UiKind.StackItem) { Key = "objectives" }.With(
                            Objectives.ObjectivePrintout(objectives, objectiveTextSize: "20px",
                                titleMessage: "It is in your nature to accomplish these goals"))))));
        // tg: AntagInfoDemon.tsx:55  {!!explain_attack && <Section fill title="Demonic Powers">}
        if (explain_attack)
            middle.With(new UiNode(UiKind.StackItem) { Key = "powers" }.With(
                new UiNode(UiKind.Section) { Key = "powers", Title = "Demonic Powers", Fill = true }.With(
                    new UiNode(UiKind.Stack) { Key = "powers", Vertical = true }.With(
                        new UiNode(UiKind.StackItem) { Key = "jaunt" }.With(Html("jaunt",
                            Span(JauntColor, "Blood Jaunt:") + WebUtility.HtmlEncode(" You can dive in and out of blood to travel anywhere you need to be. "
                                + "You will gain a speed boost upon leaving the jaunt for surprise attacks. You can drag victims you have disabled "
                                + "through the blood, consuming them and restoring health."))),
                        new UiNode(UiKind.Divider) { Key = "divider" },
                        new UiNode(UiKind.StackItem) { Key = "strike" }.With(Html("strike",
                            Span(InjureColor, "Monstrous strike:") + WebUtility.HtmlEncode(" You can launch a devastating slam attack by right-clicking, "
                                + "capable of smashing bones in one strike. Great for preventing the escape of your victims, as their wounds will slow them.")))))));

        // tg: AntagInfoDemon.tsx:26  <Window width={620} height={356} theme="syndicate"><Window.Content style={{ backgroundImage: 'none' }}>
        // The host's title bar, resize row and border take 25 px of tgui's height (StripMenu's HostChrome, DV158): given back here,
        // with 20 px more for the HUD's taller lines (the powers' text wraps to one line more than tgui's), so the objectives show whole.
        c.WindowTheme = "syndicate";
        return c.Window(620, 356 + HostChrome + TallerText, null,
            new UiNode(UiKind.Stack) { Key = "columns", Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "runes_left" }.With(DemonRunes("runes_left")),
                new UiNode(UiKind.StackItem) { Key = "middle", Grow = 1 }.With(middle),
                new UiNode(UiKind.StackItem) { Key = "runes_right" }.With(DemonRunes("runes_right"))));
    }
}
