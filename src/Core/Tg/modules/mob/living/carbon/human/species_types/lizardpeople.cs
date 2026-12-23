// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/carbon/human/species_types/lizardpeople.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_carbon_human_species_types_lizardpeople;

namespace Anomaly.Core.Tg;

// Gaps SP1 (D338): the whole file: the lizardperson, the ash walker and the silver scale. The lizard is drawn on the body as tg draws it
// (its greyscale limbs in its mutant colour, its organs' bodypart overlays; docs/ai/specs/replication.md, the species' parts).

// tg: code/modules/mob/living/carbon/human/species_types/lizardpeople.dm:1
public partial class datum_species_lizard : datum_species
{
    // tg: code/modules/mob/living/carbon/human/species_types/lizardpeople.dm:51
    public override object randomize_features()
    {
        DmList features = base.randomize_features() as DmList;
        features[FEATURE_LIZARD_MARKINGS] = pick(SSaccessories.feature_list[FEATURE_LIZARD_MARKINGS]);
        return features;
    }

    // tg: code/modules/mob/living/carbon/human/species_types/lizardpeople.dm:56
    public override object get_physical_attributes()
    {
        return I18n.T(Tx.lizardpeople_can_withstand_slightly_high);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/lizardpeople.dm:60
    public override object get_species_description()
    {
        return I18n.T(Tx.the_militaristic_lizardpeople_hail_origi);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/lizardpeople.dm:66
    public override object get_species_lore()
    {
        return Dm.list(
            I18n.T(Tx.the_face_of_conspiracy_theory_was_change),

            I18n.T(Tx.hailing_from_the_arid_world_of_tizira),

            I18n.T(Tx.the_history_between_lizards_and_humans_h),

            I18n.T(Tx.lizard_culture_is_inherently_militaristi),

            I18n.T(Tx.on_their_homeworld_lizards_celebrate_the));
    }

    // Override for the default temperature perks, so we can give our specific "cold blooded" perk.
    // tg: code/modules/mob/living/carbon/human/species_types/lizardpeople.dm:86
    public override object create_pref_temperature_perks()
    {
        DmList to_add = Dm.list();

        Dm.append(ref to_add, Dm.list(Dm.list(
            Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEUTRAL_PERK),
            Dm.kv(SPECIES_PERK_ICON, "thermometer-empty"),
            Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.cold_blooded)),
            Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.lizardpeople_have_higher_tolerance_for_h)))));

        return to_add;
    }
}

/*
Lizard subspecies: ASHWALKERS
*/
// tg: code/modules/mob/living/carbon/human/species_types/lizardpeople.dm:104
public partial class datum_species_lizard_ashwalker : datum_species_lizard
{
    // tg: code/modules/mob/living/carbon/human/species_types/lizardpeople.dm:135
    public override object get_physical_attributes()
    {
        return I18n.T(Tx.ash_walkers_are_identical_to_lizardpeopl);
    }
}

/*
Lizard subspecies: SILVER SCALED
*/
// tg: code/modules/mob/living/carbon/human/species_types/lizardpeople.dm:143
public partial class datum_species_lizard_silverscale : datum_species_lizard
{
    // tg: code/modules/mob/living/carbon/human/species_types/lizardpeople.dm:164
    public override object get_physical_attributes()
    {
        return I18n.T(Tx.silver_scales_are_to_lizardpeople_what_a);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/lizardpeople.dm:169
    public override async DmTask on_species_gain(mob_living_carbon_human human_who_gained_species = null, datum_species old_species = null, object pref_load = null, float? regenerate_icons = null, float? replace_missing = null)
    {
        mob_living_carbon_human new_silverscale = human_who_gained_species;
        old_mutcolor = new_silverscale.dna.features[FEATURE_MUTANT_COLOR];
        new_silverscale.dna.features[FEATURE_MUTANT_COLOR] = "#eeeeee";
        await new_silverscale.add_eye_color("#0000a0", EYE_COLOR_SPECIES_PRIORITY);
        await base.on_species_gain(human_who_gained_species, old_species, pref_load, regenerate_icons, replace_missing);
        new_silverscale.add_filter("silver_glint", 2, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", "#ffffff63"), Dm.kv("size", 2)));
        new_silverscale.damage_resistance += 10;
    }

    // tg: code/modules/mob/living/carbon/human/species_types/lizardpeople.dm:177
    public override async DmTask on_species_loss(mob_living_carbon_human human = null, datum_species new_species = null, object pref_load = null, params object[] __extra)
    {
        mob_living_carbon_human was_silverscale = human;
        was_silverscale.dna.features[FEATURE_MUTANT_COLOR] = old_mutcolor;
        await was_silverscale.remove_eye_color(EYE_COLOR_SPECIES_PRIORITY);
        was_silverscale.remove_filter("silver_glint");
        was_silverscale.damage_resistance -= 10;
        await base.on_species_loss(human, new_species, pref_load, __extra);
    }
}
