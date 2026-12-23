using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AntagInfoBloodWorm;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoBloodWorm.tsx: the blood worm's info window
// (/datum/antagonist/blood_worm's ui_name, fed the objectives and the team's blood and reproduction totals by ui_static_data,
// blood_worm_antag.dm:94). Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoBloodWorm
{
    private static readonly (string Label, string Text)[] Powers =
    {
        (Tx.breathless.Text, Tx.you_dont_need_to_breathe_this_extends.Text),
        (Tx.blood_consumption.Text, Tx.you_can_grow_by_using_leech_blood.Text),
        (Tx.growth_stages.Text, Tx.you_can_track_your_growth_in_your.Text),
        (Tx.ventcrawling.Text, Tx.hatchlings_can_ventcrawl_once_you_grow_u.Text),
        (Tx.doorcrawling.Text, Tx.hatchlings_and_juveniles_can_slide_under.Text),
        (Tx.reproduction.Text, Tx.once_you_enter_your_final_stage_of.Text),
        (Tx.parasitism.Text, Tx.you_have_the_supernatural_ability_to_tur.Text),
        (Tx.regeneration.Text, Tx.you_slowly_heal_over_time_taking_roughly.Text),
        (Tx.life_support.Text, Tx.while_inside_of_a_host_your_host.Text),
        (Tx.alien_mind.Text, Tx.your_mind_is_not_that_of_a.Text),
    };

    private static readonly (string Label, string Text)[] Weaknesses =
    {
        (Tx.extreme_cold.Text, Tx.your_species_is_highly_pressure_and_cold.Text),
        (Tx.high_heat.Text, Tx.your_species_is_averse_to_heat_and.Text),
        (Tx.bleeding.Text, Tx.while_in_a_host_you_are_transformed.Text),
        (Tx.inferior_biology.Text, Tx.your_hosts_lack_your_advanced_senses_lea.Text),
        (Tx.testing.Text, Tx.the_deforest_corporation_has_engineered.Text),
    };

    private static readonly (string Label, string Text)[] Tips =
    {
        (Tx.stealthy_healing.Text, Tx.using_medbay_to_heal_your_host_instead.Text),
        (Tx.surprise_worms.Text, Tx.you_can_leave_your_host_to_surprise.Text),
        (Tx.door_stalking.Text, Tx.as_a_hatchling_or_a_juvenile_you.Text),
        (Tx.meatshields.Text, Tx.hosts_are_practically_meatshields_for_yo.Text),
        (Tx.life_insurance.Text, Tx.because_you_cant_control_corpses_while_y.Text),
        (Tx.medbay_buffet.Text, Tx.medbays_blood_freezers_can_be_a_decent.Text),
        (Tx.fast_food.Text, Tx.you_can_enter_corpses_to_consume_all.Text),
        (Tx.nomadic.Text, Tx.you_have_night_vision_and_no_territory.Text),
        (Tx.team_up.Text, Tx.your_kin_often_share_your_goals_and.Text),
        (Tx.jail_time.Text, Tx.sec_got_you_you_can_break_any.Text),
        (Tx.jumpstart.Text, Tx.as_an_adult_you_can_gather_corpses.Text),
    };

    private static UiNode Titled(string key, string title, (string Label, string Text)[] items)
    {
        UiNode list = new UiNode(UiKind.LabeledList) { Key = key };
        foreach ((string label, string text) in items)
            list.With(new UiNode(UiKind.LabeledItem) { Key = label, Label = label }.With(new UiNode(UiKind.Box) { Key = label, Wrap = true, Text = text }));
        return new UiNode(UiKind.StackItem) { Key = key }.With(new UiNode(UiKind.Section) { Key = key, Title = title, Fill = true }.With(list));
    }

    // tg: AntagInfoBloodWorm.tsx:18
    public static UiNode Render(TguiContext c)
    {
        IReadOnlyList<UiValue> objectives = c.Data.Arr("objectives");
        UiValue team = c.Data.Get("team");
        // tg: AntagInfoBloodWorm.tsx:21  <Window width={800} height={500}><Section scrollable fill><Stack vertical>
        return c.Window(800, 500, null,
            new UiNode(UiKind.Section) { Key = "info", Scrollable = true, Fill = true }.With(
                new UiNode(UiKind.Stack) { Key = "stack", Vertical = true }.With(
                    // tg: AntagInfoBloodWorm.tsx:24  <Stack.Item textColor="red" fontSize="20px">
                    new UiNode(UiKind.StackItem) { Key = "you_are" }.With(
                        new UiNode(UiKind.Box) { Color = "red", FontSize = "20px", Text = Tx.you_are_a_blood_worm.Text }),
                    // tg: AntagInfoBloodWorm.tsx:27  <ObjectivePrintout objectives={objectives} />
                    new UiNode(UiKind.StackItem) { Key = "printout" }.With(Objectives.ObjectivePrintout(objectives)),
                    // tg: AntagInfoBloodWorm.tsx:30  "Your team status:" and the two totals
                    new UiNode(UiKind.StackItem) { Key = "team" }.With(
                        new UiNode(UiKind.Stack) { Key = "team_stack", Vertical = true }.With(
                            new UiNode(UiKind.StackItem) { Key = "team_title" }.With(new UiNode(UiKind.Box) { Bold = true, Text = Tx.your_team_status.Text }),
                            new UiNode(UiKind.StackItem) { Key = "team_totals" }.With(
                                new UiNode(UiKind.Box) { Key = "consumed", Text = Loc.T(Tx.total_blood_consumed_units, (long)team.Num("blood_consumed_total")) },
                                new UiNode(UiKind.Box) { Key = "reproduced", Text = Loc.T(Tx.total_times_reproduced_times, (long)team.Num("times_reproduced_total")) }))),
                    Titled("powers", Tx.powers.Text, Powers),
                    Titled("weaknesses", Tx.weaknesses.Text, Weaknesses),
                    Titled("tips", Tx.tips.Text, Tips))));
    }
}
