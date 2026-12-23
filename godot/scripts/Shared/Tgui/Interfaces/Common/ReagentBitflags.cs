using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_Common_ReagentBitflags;

namespace Anomaly.Client.Shared.Tgui.Interfaces.Common;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/Reagents/types.ts (gaps package P5): bitflagInfo, the
// reaction tags' icons, tooltips, categories and toggle acts that the Reagents and ChemDispenser windows show. Original copyright and
// license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class ReagentBitflags
{
    public sealed record Info(string Flag, string Icon, string Tooltip, string Category, string Toggle);

    // tg: Reagents/types.ts:100  export const bitflagInfo
    public static readonly IReadOnlyList<Info> BitflagInfo = new Info[]
    {
        new(Tx.brute.Text, "gavel", Tx.produces_a_reagent_that_heals_or_deals.Text, Tx.affects.Text, "toggle_tag_brute"),
        new(Tx.burn.Text, "burn", Tx.produces_a_reagent_that_heals_or_deals_2.Text, Tx.affects.Text, "toggle_tag_burn"),
        new(Tx.toxin.Text, "biohazard", Tx.produces_a_reagent_that_heals_or_deals_3.Text, Tx.affects.Text, "toggle_tag_toxin"),
        new(Tx.oxy.Text, "wind", Tx.produces_a_reagent_that_heals_or_deals_4.Text, Tx.affects.Text, "toggle_tag_oxy"),
        new(Tx.healing.Text, "medkit", Tx.produces_a_healing_reagent.Text, Tx.type.Text, "toggle_tag_healing"),
        new(Tx.damaging.Text, "skull-crossbones", Tx.produces_a_damaging_reagent.Text, Tx.type.Text, "toggle_tag_damaging"),
        new(Tx.explosive.Text, "bomb", Tx.produces_a_reagent_that_explodes_or_expl.Text, Tx.type.Text, "toggle_tag_explosive"),
        new(Tx.other.Text, "question", Tx.produces_a_reagent_with_some_other_side.Text, Tx.affects.Text, "toggle_tag_other"),
        new(Tx.dangerous.Text, "exclamation-triangle", Tx.reaction_may_have_a_dangerous_immediate.Text, Tx.difficulty.Text, "toggle_tag_dangerous"),
        new(Tx.easy.Text, "chess-pawn", Tx.easy_to_perform_reaction.Text, Tx.difficulty.Text, "toggle_tag_easy"),
        new(Tx.moderate.Text, "chess-knight", Tx.moderate_difficulty_reaction.Text, Tx.difficulty.Text, "toggle_tag_moderate"),
        new(Tx.hard.Text, "chess-queen", Tx.hard_to_perform_reaction.Text, Tx.difficulty.Text, "toggle_tag_hard"),
        new(Tx.organ.Text, "brain", Tx.produces_a_reagent_that_heals_or_deals_5.Text, Tx.affects.Text, "toggle_tag_organ"),
        new(Tx.drink.Text, "cocktail", Tx.produces_a_drinkable_reagent_usually_per.Text, Tx.type.Text, "toggle_tag_drink"),
        new(Tx.food.Text, "drumstick-bite", Tx.produces_a_food_usually_performed_in_the.Text, Tx.type.Text, "toggle_tag_food"),
        new(Tx.slime.Text, "microscope", Tx.a_reaction_related_to_xenobiology.Text, Tx.type.Text, "toggle_tag_slime"),
        new(Tx.drug.Text, "pills", Tx.produces_an_addictive_reagent_with_posit.Text, Tx.type.Text, "toggle_tag_drug"),
        new(Tx.unique.Text, "puzzle-piece", Tx.a_unique_or_special_reaction.Text, Tx.type.Text, "toggle_tag_unique"),
        new(Tx.chemical.Text, "flask", Tx.produces_a_reagent_which_alters_other_re.Text, Tx.affects.Text, "toggle_tag_chemical"),
        new(Tx.plant.Text, "seedling", Tx.produces_a_reagent_that_can_help_or.Text, Tx.affects.Text, "toggle_tag_plant"),
        new(Tx.competitive.Text, "recycle", Tx.a_reaction_that_competes_with_other_reac.Text, Tx.difficulty.Text, "toggle_tag_competitive"),
        new(Tx.component.Text, "question", Tx.produces_a_reagent_commonly_used_in_othe.Text, Tx.type.Text, "toggle_tag_component"),
        new(Tx.active.Text, "question", Tx.reaction_has_an_active_immediate_effect.Text, Tx.type.Text, "toggle_tag_active"),
    };
}
