using System.Net;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AntagInfoVoidwalker;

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
        string tips = Tip(Tx.survive.Text, Tx.you_have_unrivaled_freedom_remain_in_spa.Text)
            + "<br><br>" + Tip(Tx.hunt.Text, Tx.pick_unfair_fights_look_for_inattentive.Text)
            + "<br><br>" + Tip(Tx.abduct.Text, Tx.your_unsettle_ability_stuns_and_drains_y.Text)
            + "<br><br>" + Tip(Tx.reap.Text, Tx.our_students_expell_our_essence_regularl.Text);
        // tg: AntagInfoVoidwalker.tsx:15  <Window width={660} height={660}><Window.Content backgroundColor="#0d0d0d"><Stack fill>
        return c.Window(660, 660, null,
            new UiNode(UiKind.Box) { Key = "content", Fill = true, Background = "#0d0d0d" }.With(
            new UiNode(UiKind.Stack) { Key = "columns", Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "left", Width = "50%" }.With(
                    new UiNode(UiKind.Section) { Key = "intro", Fill = true }.With(
                        new UiNode(UiKind.Stack) { Key = "intro", Vertical = true, Fill = true }.With(
                            new UiNode(UiKind.StackItem) { Key = "title" }.With(
                                new UiNode(UiKind.Box) { Key = "title", FontSize = "25px", Text = Tx.you_are_the_voidwalker.Text }),
                            // tg: AntagInfoVoidwalker.tsx:22  <BlockQuote>
                            new UiNode(UiKind.StackItem) { Key = "quote" }.With(
                                new UiNode(UiKind.Box) { Key = "quote", Wrap = true,
                                    Text = Tx.you_are_a_creature_from_the_void.Text }),
                            new UiNode(UiKind.Divider) { Key = "divider" },
                            new UiNode(UiKind.StackItem) { Key = "tips" }.With(
                                Html("tips", "<span style='color:" + LabelColor + "'>" + tips + "</span>"))))),
                // tg: AntagInfoVoidwalker.tsx:58  <Section fill title="Powers"><LabeledList>
                new UiNode(UiKind.StackItem) { Key = "right", Width = "50%" }.With(
                    new UiNode(UiKind.Section) { Key = "powers", Title = Tx.powers.Text, Fill = true }.With(
                        new UiNode(UiKind.LabeledList) { Key = "powers" }.With(
                            Power("dive", Tx.space_dive.Text, Tx.you_can_move_under_the_station_from.Text),
                            Power("slash", Tx.draining_slash.Text, Tx.you_take_the_breath_right_from_their.Text),
                            Power("physiology", Tx.cosmic_physiology.Text, Tx.your_natural_camouflage_makes_you_invisi.Text),
                            Power("unsettle", Tx.unsettle.Text, Tx.target_a_victim_while_remaining_only_par.Text),
                            Power("dash", Tx.cosmic_dash.Text, Tx.with_a_short_range_and_negligible_damage.Text),
                            Power("expand", Tx.expand.Text, Tx.for_every_lesson_we_teach_we_grow.Text)))))));
    }
}
