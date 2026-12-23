using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AntagInfoSeparatist;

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
                new UiNode(UiKind.StackItem) { Key = "you_are", Color = "red", FontSize = "20px", Wrap = true, Text = Loc.T(Tx.you_are_the_separatist_for_a_free, nation) },
                new UiNode(UiKind.StackItem) { Key = "printout", Grow = 1 }.With(
                    Objectives.ObjectivePrintout(objectives, titleMessage: Loc.T(Tx.s_objectives, nation)))));

    // tg: AntagInfoSeparatist.tsx:54
    private static UiNode FrequentlyAskedQuestions(string nation) =>
        new UiNode(UiKind.Section) { Key = "faq", Fill = true }.With(
            new UiNode(UiKind.Stack) { Key = "faq_stack", Vertical = true }.With(
                // tg: <Icon name="info" color="label" /> Frequently Asked Questions: (one inline line, the item's own icon and text)
                new UiNode(UiKind.StackItem) { Key = "faq_title", FontSize = "18px", Bold = true, Icon = "info", Text = Tx.frequently_asked_questions.Text },
                new UiNode(UiKind.StackItem) { Key = "q_what", FontSize = "16px", Wrap = true, Text = Tx.what_even_is_a_separatist.Text },
                new UiNode(UiKind.StackItem)
                {
                    Key = "a_what",
                    Wrap = true,
                    Text = Tx.separatists_are_semi_antagonists_that_ev.Text,
                },
                new UiNode(UiKind.StackItem) { Key = "q_do", FontSize = "16px", Wrap = true, Text = Tx.what_am_i_supposed_to_do.Text },
                new UiNode(UiKind.StackItem)
                {
                    Key = "a_do",
                    Wrap = true,
                    Text = Tx.each_department_nation_has_an_objective.Text,
                },
                new UiNode(UiKind.StackItem) { Key = "q_best", FontSize = "16px", Wrap = true, Text = Loc.T(Tx.is_the_best_nation, nation) },
                new UiNode(UiKind.StackItem) { Key = "a_best", Wrap = true, Text = Tx.yes.Text }));
}
