using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AntagInfoWizard;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoWizard.tsx: the Space Wizard's info window,
// from /datum/antagonist/wizard's ui_static_data and ui_data (wizard.dm): the objectives, the Grand Ritual's progress, the spellbook
// and gear notes. Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoWizard
{
    // tg: AntagInfoWizard.tsx:12-46  the page and ritual styles
    private const string TeleportColor = "yellow";
    private const string RobeColor = "lightblue";
    private const string DestructionColor = "red";
    private const string DefenseColor = "orange";
    private const string TransportColor = "yellow";
    private const string SummonColor = "cyan";
    private const string RitualColor = "violet";
    private const string GrandRitualColor = "#bd54e0";

    // tg: AntagInfoWizard.tsx:59
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        c.WindowTheme = "wizard";
        return c.Window(620, 630, null,
            new UiNode(UiKind.Stack) { Key = "wizard", Vertical = true, Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "info", Grow = 1 }.With(
                    new UiNode(UiKind.Section) { Key = "info", Scrollable = true, Fill = true }.With(
                        new UiNode(UiKind.Stack) { Key = "info", Vertical = true }.With(
                            new UiNode(UiKind.StackItem) { Key = "you_are" }.With(
                                new UiNode(UiKind.Box) { Color = "red", FontSize = "20px", Text = Tx.you_are_the_space_wizard.Text }),
                            new UiNode(UiKind.StackItem) { Key = "objectives" }.With(Objectives.ObjectivePrintout(data.Arr("objectives"),
                                titleMessage: Tx.the_space_wizard_federation_has_given_yo.Text,
                                objectiveFollowup: Objectives.ReplaceObjectivesButton(c, data.Truthy("can_change_objective"), Tx.declare_personal_quest.Text, "violet"))),
                            new UiNode(UiKind.StackItem) { Key = "ritual" }.With(RitualPrintout(data.Get("ritual")))))),
                new UiNode(UiKind.StackItem) { Key = "spellbook" }.With(
                    new UiNode(UiKind.Section) { Key = "spellbook", Title = Tx.spellbook.Text, Fill = true }.With(
                        new UiNode(UiKind.Stack) { Key = "spellbook", Vertical = true, Fill = true }.With(
                            new UiNode(UiKind.StackItem) { Key = "pages" }.With(
                                new UiNode(UiKind.Box) { Wrap = true, Text = Tx.you_have_a_spellbook_which_is_bound.Text },
                                new UiNode(UiKind.Box) { Wrap = true, Color = DestructionColor, Text = Tx.the_deadly_page_has_the_offensive_spells.Text },
                                new UiNode(UiKind.Box) { Wrap = true, Color = DefenseColor, Text = Tx.the_defensive_page_has_defensive_spells.Text },
                                new UiNode(UiKind.Box) { Wrap = true, Color = TransportColor, Text = Tx.the_transport_page_has_mobility_spells_v.Text },
                                new UiNode(UiKind.Box) { Wrap = true, Color = SummonColor, Text = Tx.the_summoning_page_has_summoning_and_oth.Text },
                                new UiNode(UiKind.Box) { Wrap = true, Color = RitualColor, Text = Tx.the_rituals_page_has_powerful_global_eff.Text }),
                            new UiNode(UiKind.StackItem) { Key = "loadouts" }.With(new UiNode(UiKind.Box)
                            {
                                Wrap = true, Color = "lightgreen",
                                Text = Tx.if_you_are_unsure_what_to_get.Text,
                            })))),
                new UiNode(UiKind.StackItem) { Key = "gear" }.With(
                    new UiNode(UiKind.Section) { Key = "gear", Title = Tx.misc_gear.Text }.With(
                        new UiNode(UiKind.Box) { Wrap = true, Color = TeleportColor, Text = Tx.teleport_scroll.Text },
                        new UiNode(UiKind.Box) { Wrap = true, Text = Tx.n4_uses_to_teleport_wherever_you_want.Text },
                        new UiNode(UiKind.Box) { Wrap = true, Color = RobeColor, Text = Tx.wizard_robes.Text },
                        new UiNode(UiKind.Box) { Wrap = true, Text = Tx.used_to_cast_most_spells_your_spellbook.Text })),
                new UiNode(UiKind.StackItem) { Key = "remember" }.With(
                    new UiNode(UiKind.Section) { Key = "remember" }.With(
                        new UiNode(UiKind.Box) { Color = "red", FontSize = "20px", Text = Tx.remember_do_not_forget_to_prepare_your.Text }))));
    }

    // tg: AntagInfoWizard.tsx:166  RitualPrintout: nothing until the ritual has a next area
    private static UiNode RitualPrintout(UiValue ritual)
    {
        if (ritual == null || string.IsNullOrEmpty(ritual.Str("next_area")))
            return null;
        return new UiNode(UiKind.Box) { Key = "ritual" }.With(
            new UiNode(UiKind.Box) { Wrap = true, Text = Tx.alternately_complete_the_grand_ritual_by.Text },
            new UiNode(UiKind.Box) { Wrap = true, Color = GrandRitualColor, Bold = true, Text = Loc.T(Tx.you_must_complete_the_ritual_more_times, ritual.Num("remaining")) },
            new UiNode(UiKind.Box) { Wrap = true, Color = GrandRitualColor, Bold = true, Text = Loc.T(Tx.your_next_ritual_location_is_the, ritual.Str("next_area")) });
    }
}
