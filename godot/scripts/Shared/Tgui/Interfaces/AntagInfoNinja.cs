using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AntagInfoNinja;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoNinja.tsx: the space ninja's info window, from
// the antagonist base's ui_static_data (the objectives and whether they can be replaced); the motto is not italic, the nodes have no italic. Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoNinja
{
    // tg: AntagInfoNinja.tsx:14
    public static UiNode Render(TguiContext c)
    {
        // tg: AntagInfoNinja.tsx:18  <Window width={550} height={450} theme="hackerman">
        c.WindowTheme = "hackerman";
        return c.Window(550, 450, null,
            new UiNode(UiKind.Box) { Key = "content", Fill = true }.With(
                // tg: AntagInfoNinja.tsx:20  <Icon size={30} name="spider" color="#003300" position="absolute" top="10%" left="10%" />
                new UiNode(UiKind.Icon) { Key = "spider", Icon = "spider", Color = "#003300", Size = 30, Backdrop = true, AnchorX = 0.1, AnchorY = 0.1 },
                new UiNode(UiKind.Section) { Key = "section", Fill = true, Scrollable = true }.With(
                    new UiNode(UiKind.Stack) { Key = "stack", Vertical = true, Color = "green" }.With(
                        new UiNode(UiKind.StackItem) { Key = "title", TextAlign = "center", FontSize = "20px" }.With(
                            new UiNode(UiKind.Box) { Key = "line1", Text = Tx.i_am_an_elite_mercenary_of_the.Text },
                            new UiNode(UiKind.Box) { Key = "line2", Text = Tx.a_space_ninja.Text }),
                        new UiNode(UiKind.StackItem) { Key = "motto", TextAlign = "center",
                            Text = Tx.surprise_is_my_weapon_shadows_are_my.Text },
                        new UiNode(UiKind.StackItem) { Key = "suit" }.With(
                            new UiNode(UiKind.Section) { Key = "suit", Fill = true }.With(
                                new UiNode(UiKind.Box) { Key = "a", Wrap = true, Text = Tx.your_advanced_ninja_suit_contains_many_p.Text },
                                new UiNode(UiKind.Box) { Key = "b", Wrap = true, Text = Tx.it_can_be_recharged_by_right_clicking.Text },
                                new UiNode(UiKind.Box) { Key = "c", Wrap = true, Text = Tx.right_clicking_on_some_kinds_of_machines.Text })),
                        // tg: AntagInfoNinja.tsx:41  <ObjectivePrintout objectives={objectives} objectiveFollowup={<ReplaceObjectivesButton .../>}>
                        new UiNode(UiKind.StackItem) { Key = "printout" }.With(
                            Objectives.ObjectivePrintout(c.Data.Arr("objectives"),
                                objectiveFollowup: Objectives.ReplaceObjectivesButton(c, c.Data.Truthy("can_change_objective"), Tx.adapt_mission_parameters.Text, "green")))))));
    }
}
