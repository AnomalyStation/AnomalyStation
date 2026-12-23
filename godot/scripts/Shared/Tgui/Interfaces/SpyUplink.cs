using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_SpyUplink;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/SpyUplink.tsx: the spy uplink's window, from
// /datum/component/spy_uplink's ui_data (spy_uplink.dm:189): every active bounty (its name in its difficulty's colour, its help and
// its reward), dimmed with a note when it is claimed or the spy may not claim it, and the time to the next refresh. tgui-core's
// BlockQuote is a box; the client draws no italics. Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class SpyUplink
{
    // tg: SpyUplink.tsx:29  difficulty_to_color
    private static string DifficultyColor(string difficulty) => difficulty.ToLowerInvariant() switch
    {
        "easy" => "good",
        "medium" => "average",
        "hard" => "bad",
        _ => null,
    };

    // tg: SpyUplink.tsx:35  BountyDimmer
    private static UiNode BountyDimmer(string key, string text, string color) =>
        new UiNode(UiKind.Stack) { Key = key }.With(
            new UiNode(UiKind.StackItem) { Key = key + ":icon" }.With(new UiNode(UiKind.Icon) { Key = key + ":icon", Icon = "user-secret", Size = 2, Color = color }),
            new UiNode(UiKind.StackItem) { Key = key + ":text", Align = "center", Text = text });

    // The first letter of each word upper case (the name's textTransform: capitalize).
    private static string Capitalize(string text) =>
        string.Join(" ", text.Split(' ').Select(word => word.Length > 0 ? char.ToUpperInvariant(word[0]) + word[1..] : word));

    // tg: SpyUplink.tsx:50  BountyDisplay
    private static UiNode BountyDisplay(UiValue bounty, int index)
    {
        string key = "bounty:" + index;
        bool claimed = bounty.Truthy("claimed");
        bool can_claim = bounty.Truthy("can_claim");
        UiNode body = new UiNode(UiKind.Stack) { Key = key + ":body", Vertical = true }.With(
            new UiNode(UiKind.StackItem) { Key = key + ":name" }.With(
                new UiNode(UiKind.Box) { Key = key + ":name", Color = DifficultyColor(bounty.Str("difficulty")), Wrap = true, Text = Capitalize(bounty.Str("name")) }),
            new UiNode(UiKind.StackItem) { Key = key + ":help" }.With(
                new UiNode(UiKind.Box) { Key = key + ":help", Color = "label", Wrap = true, Text = bounty.Str("help") }),
            new UiNode(UiKind.StackItem) { Key = key + ":reward", Wrap = true, Text = Loc.T(Tx.reward, bounty.Str("reward")) });

        UiNode section = new UiNode(UiKind.Section) { Key = key };
        if (claimed)
            section.With(new UiNode(UiKind.Dimmer) { Key = key + ":dimmer" }.With(body, BountyDimmer(key + ":claimed", Tx.claimed.Text, "bad")));
        else if (!can_claim)
            section.With(new UiNode(UiKind.Dimmer) { Key = key + ":dimmer" }.With(body,
                BountyDimmer(key + ":unfit", Tx.your_benefactors_see_you_unfit_to_comple.Text, "average")));
        else
            section.With(body);
        return section;
    }

    // tg: SpyUplink.tsx:83  Formats a number of deciseconds into a string minutes:seconds
    public static string FormatDeciseconds(double deciseconds)
    {
        long seconds = (long)Math.Floor(deciseconds / 10);
        long minutes = (long)Math.Floor(seconds / 60.0);

        long seconds_left = seconds % 60;
        long minutes_left = minutes % 60;

        return minutes_left.ToString("00", System.Globalization.CultureInfo.InvariantCulture) + ":"
            + seconds_left.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
    }

    // tg: SpyUplink.tsx:97
    public static UiNode Render(TguiContext c)
    {
        IReadOnlyList<UiValue> bounties = c.Data.Arr("bounties");
        double time_left = c.Data.Num("time_left");

        // tg: SpyUplink.tsx:102  <Window width={450} height={615} theme="ntos_darkmode">
        c.WindowTheme = "ntos_darkmode";
        return c.Window(450, 615, null,
            new UiNode(UiKind.Section)
            {
                Key = "bounties",
                Fill = true,
                Title = Tx.spy_bounties.Text,
                Scrollable = true,
                Buttons = new UiNode(UiKind.Box) { Key = "time_left", Text = Loc.T(Tx.time_until_refresh, FormatDeciseconds(time_left)) },
            }.With(
                new UiNode(UiKind.Stack) { Key = "list", Vertical = true, Fill = true }.With(
                    bounties.Select((bounty, i) => new UiNode(UiKind.StackItem) { Key = "item:" + i, Candystripe = true }.With(BountyDisplay(bounty, i))))));
    }
}
