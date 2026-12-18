using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoSeparatist.tsx: the separatist's info window,
// from /datum/antagonist/separatist's ui_static_data (separatist.dm:129): the nation's objectives over its department's darkened
// colour, and the questions a new separatist asks. Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoSeparatist
{
    // tg: AntagInfoSeparatist.tsx:13
    public static UiNode Render(TguiContext c)
    {
        string nation = c.Data.Str("nation");
        IReadOnlyList<UiValue> objectives = c.Data.Arr("objectives");
        // tg: AntagInfoSeparatist.tsx:17  <Window width={620} height={450}><Window.Content backgroundColor={nationColor}>
        return c.Window(620, 450, null,
            new UiNode(UiKind.Box) { Key = "content", Background = c.Data.Str("nationColor"), Fill = true }.With(
                new UiNode(UiKind.Stack) { Key = "stack", Vertical = true, Fill = true }.With(
                    new UiNode(UiKind.StackItem) { Key = "intro", Grow = 1 }.With(IntroductionObjectives(nation, objectives)),
                    new UiNode(UiKind.StackItem) { Key = "faq" }.With(FrequentlyAskedQuestions(nation)))));
    }

    // tg: AntagInfoSeparatist.tsx:33
    private static UiNode IntroductionObjectives(string nation, IReadOnlyList<UiValue> objectives) =>
        new UiNode(UiKind.Section) { Key = "intro", Fill = true }.With(
            new UiNode(UiKind.Stack) { Key = "intro_stack", Vertical = true }.With(
                new UiNode(UiKind.StackItem) { Key = "you_are", Color = "red", FontSize = "20px", Wrap = true, Text = "You are the Separatist for a free " + nation + "!" },
                new UiNode(UiKind.StackItem) { Key = "printout", Grow = 1 }.With(
                    Objectives.ObjectivePrintout(objectives, titleMessage: nation + "'s objectives:"))));

    // tg: AntagInfoSeparatist.tsx:54
    private static UiNode FrequentlyAskedQuestions(string nation) =>
        new UiNode(UiKind.Section) { Key = "faq", Fill = true }.With(
            new UiNode(UiKind.Stack) { Key = "faq_stack", Vertical = true }.With(
                // tg: <Icon name="info" color="label" /> Frequently Asked Questions: (one inline line, the item's own icon and text)
                new UiNode(UiKind.StackItem) { Key = "faq_title", FontSize = "18px", Bold = true, Icon = "info", Text = "Frequently Asked Questions:" },
                new UiNode(UiKind.StackItem) { Key = "q_what", FontSize = "16px", Wrap = true, Text = "\"What even IS a Separatist?\"" },
                new UiNode(UiKind.StackItem)
                {
                    Key = "a_what",
                    Wrap = true,
                    Text = "Separatists are semi-antagonists that every department is filled with when the round starts. They do not have the "
                        + "permission to freely go about and kill, but rather defend the soverignity of their department. You may actually "
                        + "recognize them by their historical mode they existed from: Nations!",
                },
                new UiNode(UiKind.StackItem) { Key = "q_do", FontSize = "16px", Wrap = true, Text = "\"What am I supposed to do?\"" },
                new UiNode(UiKind.StackItem)
                {
                    Key = "a_do",
                    Wrap = true,
                    Text = "Each department (nation) has an objective. It's a freeform objective, so try your best to follow it as you would a "
                        + "freeform abductor objective. From experience, eventually nations conflict and devolve into war. As long as both "
                        + "departments know what and why conflict is starting, that's a green light to attack opposing nations.",
                },
                new UiNode(UiKind.StackItem) { Key = "q_best", FontSize = "16px", Wrap = true, Text = "\"Is " + nation + " the best nation?\"" },
                new UiNode(UiKind.StackItem) { Key = "a_best", Wrap = true, Text = "Yes." }));
}
