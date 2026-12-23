// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/carbon/human/species_types/ethereal.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_carbon_human_species_types_ethereal;

namespace Anomaly.Core.Tg;

// Species package SP2b (D349): the whole file, the ethereal and its subspecies the lustrous. The charge, the crystal core and the glow
// live in their own organs and status effect (stomach_ethereal.cs, heart_ethereal.cs, ethereal_glow.cs). The var blocks are generated (D111).

// tg: code/modules/mob/living/carbon/human/species_types/ethereal.dm:1
public partial class datum_species_ethereal : datum_species
{
    // tg: code/modules/mob/living/carbon/human/species_types/ethereal.dm:40
    public override async DmTask on_species_gain(mob_living_carbon_human new_ethereal = null, datum_species old_species = null, object pref_load = null, float? regenerate_icons = null, float? replace_missing = null)
    {
        await base.on_species_gain(new_ethereal, old_species, pref_load, regenerate_icons, replace_missing);
        if (!ishuman(new_ethereal))
            return;
        obj_item_organ_heart_ethereal ethereal_heart = new_ethereal.get_organ_slot(ORGAN_SLOT_HEART) as obj_item_organ_heart_ethereal;
        await ethereal_heart.set_ethereal_color(new_ethereal.dna.features[FEATURE_MUTANT_COLOR]);
        // Trigger a refresh as lazy attached limbs do not cause those
        datum_status_effect_grouped_bodypart_effect_ethereal_glow glow_status = new_ethereal.has_status_effect(typeof(datum_status_effect_grouped_bodypart_effect_ethereal_glow)) as datum_status_effect_grouped_bodypart_effect_ethereal_glow;
        if (glow_status != null)
            glow_status.refresh_light_color();
    }

    // tg: code/modules/mob/living/carbon/human/species_types/ethereal.dm:51
    public override object randomize_features()
    {
        DmList features = base.randomize_features() as DmList;
        features[FEATURE_MUTANT_COLOR] = GLOB.color_list_ethereal[pick(GLOB.color_list_ethereal)];
        return features;
    }

    // tg: code/modules/mob/living/carbon/human/species_types/ethereal.dm:56
    public override async DmTask prepare_human_for_preview(mob_living_carbon_human human = null)
    {
        human.dna.features[FEATURE_MUTANT_COLOR] = GLOB.color_list_ethereal["Green"];
    }

    // tg: code/modules/mob/living/carbon/human/species_types/ethereal.dm:59
    public override object get_features()
    {
        DmList features = base.get_features() as DmList;
        // tg appends to the cached list on every call; the key is added once here
        if (!Dm.@in("feature_ethcolor", features))
            Dm.append(ref features, "feature_ethcolor");
        return features;
    }

    // tg: code/modules/mob/living/carbon/human/species_types/ethereal.dm:64
    public override object get_physical_attributes()
    {
        return I18n.T(Tx.ethereals_process_electricity_as_their_p);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/ethereal.dm:69
    public override object get_species_description()
    {
        return I18n.T(Tx.coming_from_the_planet_of_sprout_the);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/ethereal.dm:74
    public override object get_species_lore()
    {
        return Dm.list(
            I18n.T(Tx.ethereals_are_a_species_native_to_the));
    }

    // tg: code/modules/mob/living/carbon/human/species_types/ethereal.dm:81
    public override object create_pref_unique_perks()
    {
        DmList to_add = Dm.list();

        Dm.append(ref to_add, Dm.list(
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_POSITIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "bolt"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.shockingly_tasty)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.ethereals_can_feed_on_electricity_from_a))),
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_POSITIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "lightbulb"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.disco_ball)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.ethereals_passively_generate_their_own_l))),
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEUTRAL_PERK),
                Dm.kv(SPECIES_PERK_ICON, "gem"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.crystal_core)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.the_ethereals_heart_will_encase_them_in))),
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEUTRAL_PERK),
                Dm.kv(SPECIES_PERK_ICON, "fist-raised"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.elemental_attacker)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.ethereals_deal_burn_damage_with_their_pu))),
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEGATIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "biohazard"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.starving_artist)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.ethereals_take_toxin_damage_while_starvi)))));

        return to_add;
    }
}

//Ethereal pirates with an inherent bluespace prophet trauma.
// tg: code/modules/mob/living/carbon/human/species_types/ethereal.dm:121
public partial class datum_species_ethereal_lustrous : datum_species_ethereal
{
    // tg: code/modules/mob/living/carbon/human/species_types/ethereal.dm:145
    public override object get_physical_attributes()
    {
        return I18n.T(Tx.lustrous_are_what_remains_of_an_ethereal);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/ethereal.dm:149
    public override object randomize_features()
    {
        DmList features = base.randomize_features() as DmList;
        features[FEATURE_MUTANT_COLOR] = GLOB.color_list_lustrous[pick(GLOB.color_list_lustrous)];
        return features;
    }
}
