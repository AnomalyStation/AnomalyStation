// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/carbon/human/species_types/podpeople.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_carbon_human_species_types_podpeople;

namespace Anomaly.Core.Tg;

// Species package SP2b (D349): the whole file, the podperson. Its light-fed healing is the photosynthesis its limbs add
// (bodypart_effect.cs). The var block is generated (D111).

// A mutation caused by a human being ressurected in a revival pod. These regain health in light, and begin to wither in darkness.
// tg: code/modules/mob/living/carbon/human/species_types/podpeople.dm:1
public partial class datum_species_pod : datum_species
{
    // tg: code/modules/mob/living/carbon/human/species_types/podpeople.dm:43
    public override async DmTask prepare_human_for_preview(mob_living_carbon_human human = null)
    {
        human.dna.features[FEATURE_MUTANT_COLOR] = "#886600";
        human.dna.features[FEATURE_POD_HAIR] = "Rose";
        await human.update_body(TRUE); // update_body(is_creating = TRUE)
    }

    // tg: code/modules/mob/living/carbon/human/species_types/podpeople.dm:48
    public override object get_physical_attributes()
    {
        return I18n.T(Tx.podpeople_are_in_many_ways_the_inverse);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/podpeople.dm:52
    public override object get_species_description()
    {
        return I18n.T(Tx.podpeople_are_largely_peaceful_plant_bas);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/podpeople.dm:55
    public override object get_species_lore()
    {
        return Dm.list(
            I18n.T(Tx.not_much_is_known_about_the_origins));
    }

    // tg: code/modules/mob/living/carbon/human/species_types/podpeople.dm:63
    public override object create_pref_unique_perks()
    {
        DmList to_add = Dm.list();

        Dm.append(ref to_add, Dm.list(Dm.list(
            Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEUTRAL_PERK),
            Dm.kv(SPECIES_PERK_ICON, "lightbulb"),
            Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.photosynthetic)),
            Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.as_long_as_you_are_conscious_and)))));

        Dm.append(ref to_add, Dm.list(Dm.list(
            Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEGATIVE_PERK),
            Dm.kv(SPECIES_PERK_ICON, "biohazard"),
            Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.weedkiller_susceptability)),
            Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.being_a_floral_life_form_you_are)))));

        Dm.append(ref to_add, Dm.list(Dm.list(
            Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEGATIVE_PERK),
            Dm.kv(SPECIES_PERK_ICON, "briefcase-medical"),
            Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.semi_complex_biology)),
            Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.your_biology_is_extremely_complex_making)))));

        return to_add;
    }
}
