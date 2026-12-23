// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/carbon/human/species_types/plasmamen.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_carbon_human_species_types_plasmamen;

namespace Anomaly.Core.Tg;

// Gaps SP2a (D349): the whole file: the plasmaman, who spawns in his job's envirosuit (or, with no job outfit, the species' life-saving
// outfit); the burning without it is the plasma_based bodypart effect. The var block is generated (D111).

// tg: code/modules/mob/living/carbon/human/species_types/plasmamen.dm:2
public partial class datum_species_plasmaman : datum_species
{
    // tg: code/modules/mob/living/carbon/human/species_types/plasmamen.dm:72
    public override async DmTask pre_equip_species_outfit(datum_job job = null, mob_living_carbon_human equipping = null, float? visuals_only = null)
    {
        visuals_only ??= FALSE;
        if (job?.plasmaman_outfit != null)
            await equipping.equipOutfit(job.plasmaman_outfit, visuals_only);
        else
            await give_important_for_life(equipping);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/plasmamen.dm:78
    public override object get_physical_attributes()
    {
        return I18n.T(Tx.plasmamen_literally_breathe_and_live_pla);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/plasmamen.dm:82
    public override object get_species_description()
    {
        return I18n.T(Tx.found_on_the_icemoon_of_freyja_plasmamen);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/plasmamen.dm:87
    public override object get_species_lore()
    {
        return Dm.list(
            I18n.T(Tx.a_confusing_species_plasmamen_are_truly),
            I18n.T(Tx.originally_discovered_by_nt_when_a_resea),
            I18n.T(Tx.new_to_the_galactic_stage_plasmamen_are),
            I18n.T(Tx.the_colonids_that_make_up_plasmamen_requ));
    }

    // tg: code/modules/mob/living/carbon/human/species_types/plasmamen.dm:106
    public override object create_pref_unique_perks()
    {
        DmList to_add = Dm.list();

        Dm.append(ref to_add, Dm.list(
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_POSITIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "user-shield"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.@protected)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.plasmamen_are_immune_to_radiation_poison))),
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_POSITIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "bone"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.wound_resistance)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.plasmamen_have_higher_tolerance_for_dama))),
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_POSITIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "wind"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.plasma_healing)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.plasmamen_can_heal_wounds_by_consuming_p))),
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_POSITIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "hard-hat"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.protective_helmet)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.plasmamens_helmets_provide_them_shieldin))),
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEGATIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "fire"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.living_torch)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.plasmamen_instantly_ignite_when_their_bo))),
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEGATIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "briefcase-medical"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.complex_biology)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.plasmamen_take_specialized_medical_knowl)))));

        return to_add;
    }
}
