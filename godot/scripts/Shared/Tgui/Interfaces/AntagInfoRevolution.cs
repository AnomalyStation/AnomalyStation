using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_AntagInfoRevolution;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/AntagInfoRevolution.tsx (gaps V1, D327): the
// revolutionary's and the head revolutionary's info window, from /datum/antagonist/rev's ui_static_data (revolution.dm:85, :92): the
// leader's or the comrade's guidance, the heads of staff to kill or exile, and for a leader the heads' code words and the conversion
// guideline field (set_conversion_objective). The placeholder's example guideline is picked at random as tg's is; tgui's italic items
// are plain boxes. Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class AntagInfoRevolution
{
    // tg: AntagInfoRevolution.tsx:26  formatCodes: takes [a, b, c] and returns "a, b, and c"
    private static string FormatCodes(IReadOnlyList<UiValue> text)
    {
        var codes = text.Select(t => t.AsStr()).ToList();
        if (codes.Count == 0)
            return "";
        if (codes.Count == 1)
            return codes[0];
        if (codes.Count == 2)
            return Loc.T(Tx.and, codes[0], codes[1]);
        return Loc.T(Tx.and_2, string.Join(", ", codes.Take(codes.Count - 1)), codes[^1]);
    }

    // tg: AntagInfoRevolution.tsx:35  these are just placeholders they don't actually get passed to the player
    private static readonly string[] JokeObjectives =
    {
        Tx.annoy_the_heads_of_staff_as_much.Text,
        Tx.disguise_as_the_heads_of_staff_and.Text,
        Tx.make_revolutionary_artwork_and_vandalize.Text,
        Tx.mass_produce_picket_signs_and_wave_them.Text,
        Tx.start_a_cult_worshipping_the_proletariat.Text,
    };

    private static readonly string[] PlaceholderObjectives =
    {
        Tx.sabotage_the_stations_power_grid.Text,
        Tx.steal_the_head_of_personnels_pet_dog.Text,
        Tx.turn_the_head_of_securitys_team_against.Text,
        Tx.waste_the_stations_funds_and_resources.Text,
        Tx.blow_up_the_research_director_with_a.Text,
        Tx.bribe_the_quartermaster_to_self_exile.Text,
        Tx.capture_anyone_with_a_mindshield_and_hav.Text,
        Tx.create_an_army_of_mechs_to_march.Text,
        Tx.cut_off_the_air_supply_to_the.Text,
        Tx.equip_your_leaders_with_the_best_gear.Text,
        Tx.find_the_remaining_heads_of_staff_and.Text,
        Tx.follow_your_leaders_as_closely_as_possib.Text,
        Tx.gather_weapons_and_armor.Text,
        Tx.go_out_in_a_blaze_of_glory.Text,
        Tx.lie_low_until_we_have_enough_numbers.Text,
        Tx.occupy_the_bridge_and_hold_it_until.Text,
        Tx.protect_your_leaders_at_all_costs_even.Text,
        Tx.protest_in_front_of_the_bridge.Text,
        Tx.rescue_other_revolutionaries_from_the_br.Text,
        Tx.rush_the_captain_and_take_his_hat.Text,
        Tx.subvert_the_ai_to_betray_the_heads.Text,
        Tx.take_the_chief_medical_officer_hostage.Text,
        Tx.throw_the_chief_engineer_into_the_superm.Text,
        Tx.trick_the_heads_of_staff_into_exiling.Text,
        Tx.wait_for_the_emergency_shuttle_then_stri.Text,
    };

    // tg: AntagInfoRevolution.tsx:35  randomObjectivePlaceholderText (tg rerolls it every 30 seconds for a leader)
    private static string RandomObjectivePlaceholderText()
    {
        if (Random.Shared.NextDouble() <= 0.01)
            return JokeObjectives[Random.Shared.Next(JokeObjectives.Length)];
        return PlaceholderObjectives[Random.Shared.Next(PlaceholderObjectives.Length)];
    }

    // the placeholder of the open window: tg keeps it in the component's state, rerolled every 30 seconds
    private static string s_placeholder = RandomObjectivePlaceholderText();
    private static DateTime s_placeholderAt = DateTime.UtcNow;

    // tg: AntagInfoRevolution.tsx:79
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        bool leader = data.Truthy("leader");
        IReadOnlyList<UiValue> code_phrases = data.Arr("code_phrases");
        IReadOnlyList<UiValue> code_responses = data.Arr("code_responses");
        IReadOnlyList<UiValue> heads = data.Arr("heads");
        bool lone_wolf = data.Truthy("lone_wolf");
        string conversion_objective = data.Str("conversion_objective");
        int max_length = (int)data.Num("conversion_objective_max_length");

        if (leader && (DateTime.UtcNow - s_placeholderAt).TotalSeconds >= 30)
        {
            s_placeholder = RandomObjectivePlaceholderText();
            s_placeholderAt = DateTime.UtcNow;
        }

        var stack = new UiNode(UiKind.Stack) { Key = "stack", Vertical = true };
        // tg: AntagInfoRevolution.tsx:107  Viva la Revolution!
        stack.With(new UiNode(UiKind.StackItem) { Key = "title" }.With(
            new UiNode(UiKind.Box) { Key = "title", Color = "red", FontSize = "24px", TextAlign = "center", Text = Tx.viva_la_revolution.Text }));

        var guide = new UiNode(UiKind.Stack) { Key = "guide", Vertical = true };
        if (leader)
        {
            guide.With(Line("wolf", lone_wolf
                ? Tx.you_are_a_lone_leader_of_the.Text
                : Tx.there_are_multiple_leaders_of_the_revolu.Text),
                Line("flash", Tx.convert_the_crew_to_your_cause_with.Text),
                Line("mindshield", Tx.mindshields_will_prevent_conversion_you.Text),
                Line("lost", Tx.the_revolution_is_lost_if_you_and.Text));
        }
        else
        {
            guide.With(Line("help", Tx.help_your_cause_do_not_harm_your.Text),
                Line("icons", Tx.you_can_identify_your_comrades_by_the.Text),
                Line("lost", Tx.the_revolution_is_lost_if_all_of.Text));
        }
        stack.With(new UiNode(UiKind.StackItem) { Key = "guide" }.With(guide));

        // tg: AntagInfoRevolution.tsx:155  the heads of staff
        if (heads.Count > 0)
        {
            stack.With(new UiNode(UiKind.Divider) { Key = "div_heads" });
            var list = new UiNode(UiKind.Stack) { Key = "heads", Vertical = true };
            list.With(new UiNode(UiKind.StackItem) { Key = "heads_title" }.With(
                new UiNode(UiKind.Box) { Key = "heads_title", FontSize = "16px", TextAlign = "center", Text = Tx.you_must_kill_or_exile_the_heads.Text }));
            for (int i = 0; i < heads.Count; i++)
                list.With(Line("head-" + i, Loc.T(Tx.the, heads[i].Str("name"), heads[i].Str("role"))));
            stack.With(new UiNode(UiKind.StackItem) { Key = "heads" }.With(list));
        }

        if (leader)
        {
            // tg: AntagInfoRevolution.tsx:173  the code words
            if (code_phrases.Count > 0 && code_responses.Count > 0)
            {
                stack.With(new UiNode(UiKind.Divider) { Key = "div_codes" });
                stack.With(new UiNode(UiKind.StackItem) { Key = "codes" }.With(new UiNode(UiKind.Stack) { Key = "codes", Vertical = true }.With(
                    Line("codes_intro", Tx.to_identify_your_fellow_leaders_use_the.Text),
                    new UiNode(UiKind.StackItem) { Key = "phrases" }.With(new UiNode(UiKind.Box) { Key = "phrases", Color = "blue", Text = Loc.T(Tx.phrases, FormatCodes(code_phrases)), Wrap = true }),
                    new UiNode(UiKind.StackItem) { Key = "responses" }.With(new UiNode(UiKind.Box) { Key = "responses", Color = "red", Text = Loc.T(Tx.responses, FormatCodes(code_responses)), Wrap = true }))));
                stack.With(new UiNode(UiKind.Divider) { Key = "div_codes2" });
            }
            // tg: AntagInfoRevolution.tsx:195  the conversion guideline
            stack.With(new UiNode(UiKind.Divider) { Key = "div_guideline" });
            stack.With(new UiNode(UiKind.StackItem) { Key = "guideline" }.With(new UiNode(UiKind.Stack) { Key = "guideline", Vertical = true }.With(
                Line("guideline_intro", Tx.set_a_conversion_guideline_this_text_is.Text),
                new UiNode(UiKind.StackItem) { Key = "guideline_input" }.With(new UiNode(UiKind.Input)
                {
                    Key = "guideline", Fluid = true, Tooltip = Loc.T(Tx.ex, s_placeholder), MaxLength = max_length, TextValue = conversion_objective ?? "",
                    OnCommit = value => c.Act("set_conversion_objective", ("conversion_objective", value)),
                }))));
        }

        // tg: AntagInfoRevolution.tsx:104  <Window width={400} height={leader ? 500 : 400}><Section scrollable fill>
        return c.Window(400, leader ? 500 : 400, null,
            new UiNode(UiKind.Section) { Key = "info", Scrollable = true, Fill = true }.With(stack));
    }

    private static UiNode Line(string key, string text) =>
        new UiNode(UiKind.StackItem) { Key = key }.With(new UiNode(UiKind.Box) { Key = key, Text = text, Wrap = true });
}
