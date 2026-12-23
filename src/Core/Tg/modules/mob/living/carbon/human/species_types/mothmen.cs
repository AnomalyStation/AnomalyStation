// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/carbon/human/species_types/mothmen.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_carbon_human_species_types_mothmen;

namespace Anomaly.Core.Tg;

// Gaps SP2a (D349): the whole file: the mothman. His wings, antennae, markings and organs are live parts (organs/external/wings, the
// moth bodyparts); the var block is generated (D111).

// tg: code/modules/mob/living/carbon/human/species_types/mothmen.dm:2
public partial class datum_species_moth : datum_species
{
    // tg: code/modules/mob/living/carbon/human/species_types/mothmen.dm:35
    public override object randomize_features()
    {
        DmList features = base.randomize_features() as DmList;
        features[FEATURE_MOTH_MARKINGS] = pick(SSaccessories.feature_list[FEATURE_MOTH_MARKINGS]);
        return features;
    }

    // tg: code/modules/mob/living/carbon/human/species_types/mothmen.dm:40
    public override object get_physical_attributes()
    {
        return I18n.T(Tx.moths_have_large_and_fluffy_wings_which);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/mothmen.dm:44
    public override object get_species_description()
    {
        return I18n.T(Tx.hailing_from_a_planet_that_was_lost);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/mothmen.dm:48
    public override object get_species_lore()
    {
        return Dm.list(
            I18n.T(Tx.their_homeworld_lost_to_the_ages_the),
            I18n.T(Tx.nomadic_life_produces_a_tight_knit_cultu),
            I18n.T(Tx.surprisingly_living_together_in_a_giant));
    }

    // tg: code/modules/mob/living/carbon/human/species_types/mothmen.dm:64
    public override object create_pref_unique_perks()
    {
        DmList to_add = Dm.list();

        Dm.append(ref to_add, Dm.list(
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_POSITIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "feather-alt"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.precious_wings)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.moths_can_fly_in_pressurized_zero_g))),
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_POSITIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "tshirt"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.meal_plan)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.moths_can_eat_clothes_for_temporary_nour))),
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEGATIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "fire"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.ablazed_wings)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.moth_wings_are_fragile_and_can_be))),
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEGATIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "sun"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.bright_lights)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.moths_need_an_extra_layer_of_flash)))));

        return to_add;
    }
}
