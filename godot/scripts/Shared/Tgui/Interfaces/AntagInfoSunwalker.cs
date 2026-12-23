using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AntagInfoSunwalker;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoSunwalker.tsx: the sunwalker's info window
// (/datum/antagonist/sunwalker's ui_name, no data): the greeting's two quotes beside the four powers. tgui-core's BlockQuote is a
// box. Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoSunwalker
{
    private static UiNode Quote(string key, string text)
        => new UiNode(UiKind.StackItem) { Key = key }.With(new UiNode(UiKind.Box) { Key = key, Wrap = true, Text = text });

    private static UiNode Power(string key, string label, string text)
        => new UiNode(UiKind.LabeledItem) { Key = key, Label = label }.With(new UiNode(UiKind.Box) { Key = key, Wrap = true, Text = text });

    // tg: AntagInfoSunwalker.tsx:13
    public static UiNode Render(TguiContext c)
    {
        // tg: AntagInfoSunwalker.tsx:15  <Window width={660} height={300}><Window.Content backgroundColor="#0d0d0d"><Stack fill>
        return c.Window(660, 300, null,
            new UiNode(UiKind.Box) { Key = "content", Fill = true, Background = "#0d0d0d" }.With(
            new UiNode(UiKind.Stack) { Key = "columns", Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "left", Width = "40%" }.With(
                    new UiNode(UiKind.Section) { Key = "intro", Fill = true }.With(
                        new UiNode(UiKind.Stack) { Key = "intro", Vertical = true, Fill = true }.With(
                            new UiNode(UiKind.StackItem) { Key = "title" }.With(
                                new UiNode(UiKind.Box) { Key = "title", FontSize = "25px", Text = Tx.you_are_the_sunwalker.Text }),
                            // tg: AntagInfoSunwalker.tsx:22  two <BlockQuote>s
                            Quote("quote1", Tx.you_are_an_ancient_voidwalker_having_bee.Text),
                            Quote("quote2", Tx.there_will_be_no_lessons_or_enlightenmen.Text),
                            new UiNode(UiKind.Divider) { Key = "divider" }))),
                // tg: AntagInfoSunwalker.tsx:36  <Section fill title="Powers"><LabeledList>
                new UiNode(UiKind.StackItem) { Key = "right", Width = "60%" }.With(
                    new UiNode(UiKind.Section) { Key = "powers", Title = Tx.powers.Text, Fill = true }.With(
                        new UiNode(UiKind.LabeledList) { Key = "powers" }.With(
                            Power("dive", Tx.space_dive.Text, Tx.you_can_move_under_the_station_from.Text),
                            Power("slash", Tx.burning_slash.Text, Tx.your_attacks_deal_great_burn_damage_and.Text),
                            Power("physiology", Tx.burning_physiology.Text, Tx.your_very_skin_heats_the_air_around.Text),
                            Power("charge", Tx.stellar_charge.Text, Tx.with_an_exploding_burning_speed_charge_f.Text)))))));
    }
}
