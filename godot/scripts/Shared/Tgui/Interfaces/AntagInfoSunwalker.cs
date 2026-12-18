using Anomaly.Protocol;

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
                                new UiNode(UiKind.Box) { Key = "title", FontSize = "25px", Text = "You are the Sunwalker" }),
                            // tg: AntagInfoSunwalker.tsx:22  two <BlockQuote>s
                            Quote("quote1", "You are an ancient voidwalker, having been caught in a supernova. You are altered, and hateful."),
                            Quote("quote2", "There will be no lessons or enlightenment, they wont survive to learn from it."),
                            new UiNode(UiKind.Divider) { Key = "divider" }))),
                // tg: AntagInfoSunwalker.tsx:36  <Section fill title="Powers"><LabeledList>
                new UiNode(UiKind.StackItem) { Key = "right", Width = "60%" }.With(
                    new UiNode(UiKind.Section) { Key = "powers", Title = "Powers", Fill = true }.With(
                        new UiNode(UiKind.LabeledList) { Key = "powers" }.With(
                            Power("dive", "Space Dive", "You can move under the station from space, use this to hunt and get to isolated sections of space."),
                            Power("slash", "Burning Slash", "Your attacks deal great burn damage and ignite those hit."),
                            Power("physiology", "Burning Physiology", "Your very skin heats the air around you, while the vacuum of space mends any wounds your body might have sustained. You can move through glass freely, but are slowed in gravity."),
                            Power("charge", "Stellar Charge", "With an exploding burning speed, charge forwards, dealing damage and burning the surroundings.")))))));
    }
}
