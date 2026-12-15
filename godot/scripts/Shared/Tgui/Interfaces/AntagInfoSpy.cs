using System.Net;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoSpy.tsx: the spy's info window, from
// /datum/antagonist/spy's ui_static_data (spy.dm:35): where the spy uplink hides, how to use it, the other spies, the objectives and
// the button that makes one's own plan. The lines that mix a coloured or bold phrase into the text are the chat's HTML text
// (UiKind.Html, which reads inline color and bold); the client draws no italics. Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoSpy
{
    // tg: AntagInfoSpy.tsx:12  greenText, redText
    private const string GreenColor = "#20b142";
    private const string RedColor = "#e03c3c";

    // The chat's HTML text does not size itself to its lines: its words are wrapped here as the window wraps them, about 55
    // characters a line of 13 px text in the 380 px window (a count of characters alone gave a line too many, which pushed the
    // plan button under the window's edge).
    private const int LineCharacters = 55;

    private static UiNode HtmlItem(string key, string html)
    {
        string text = WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(html, "<[^>]*>", ""));
        int lines = 1, width = 0;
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
        return new UiNode(UiKind.StackItem) { Key = key }.With(new UiNode(UiKind.Html) { Key = key, TextValue = html, Height = (lines * 21 + 4) + "px" });
    }

    // tg: AntagInfoSpy.tsx:29
    public static UiNode Render(TguiContext c)
    {
        string antag_name = c.Data.Str("antag_name", null);
        string uplink_location = c.Data.Str("uplink_location", null);
        IReadOnlyList<UiValue> objectives = c.Data.Arr("objectives");
        bool can_change_objective = c.Data.Truthy("can_change_objective");

        string howTo = "<span style='color:" + GreenColor + "'><b>Use it in hand</b> to access your uplink, and <b>right click</b> on bounty targets to steal them.</span>";
        string sameBounty = WebUtility.HtmlEncode("Work together or work against them: The choice is yours, but ")
            + "<span style='color:" + RedColor + "'>the same bounty cannot be claimed twice.</span>";

        // tg: AntagInfoSpy.tsx:34  <Window width={380} height={450} theme="ntos_darkmode">
        // DEVIATION(DV1452): 530 tall, not 450: this client's text lines are taller than tgui's, and at 450 the third and fourth
        // objectives push the plan button under the window's edge.
        c.WindowTheme = "ntos_darkmode";
        return c.Window(380, 530, null,
            new UiNode(UiKind.Section) { Key = "info", Title = "You are the " + (string.IsNullOrEmpty(antag_name) ? "Spy" : antag_name) + "." }.With(
                new UiNode(UiKind.Stack) { Key = "stack", Vertical = true, Fill = true }.With(
                    new UiNode(UiKind.StackItem) { Key = "uplink", FontSize = "14px", Wrap = true,
                        Text = "You have been equipped with a special uplink device disguised as " + (string.IsNullOrEmpty(uplink_location) ? "something" : uplink_location)
                            + " that will allow you to steal from the station." },
                    HtmlItem("how_to", howTo),
                    new UiNode(UiKind.Divider) { Key = "divider1" },
                    new UiNode(UiKind.StackItem) { Key = "not_alone", Wrap = true, Text = "You may not be alone: There may be other spies on the station." },
                    HtmlItem("same_bounty", sameBounty),
                    new UiNode(UiKind.Divider) { Key = "divider2" },
                    new UiNode(UiKind.StackItem) { Key = "objectives" }.With(
                        Objectives.ObjectivePrintout(objectives, titleMessage: "Your mission, should you choose to accept it")),
                    new UiNode(UiKind.Divider) { Key = "divider3" },
                    new UiNode(UiKind.StackItem) { Key = "replace", TextAlign = "center" }.With(
                        Objectives.ReplaceObjectivesButton(c, can_change_objective, "Make Your Own Plan", "green")))));
    }
}
