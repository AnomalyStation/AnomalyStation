// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/carbon/human/species_types/abductors.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_carbon_human_species_types_abductors;

namespace Anomaly.Core.Tg;

// Gaps SP3b (D349): the whole file: the abductor species (the grey's limbs, brain and tongue). The abductor team, its gear and the
// consoles are the antagonist side and stay out (D333). The var block is generated (D111).

// tg: code/modules/mob/living/carbon/human/species_types/abductors.dm:2
public partial class datum_species_abductor : datum_species
{
    // tg: code/modules/mob/living/carbon/human/species_types/abductors.dm:32
    public override object get_physical_attributes()
    {
        return I18n.T(Tx.abductors_do_not_need_to_breathe_eat);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/abductors.dm:36
    public override object get_species_description()
    {
        return I18n.T(Tx.abductors_colloquially_known_as_greys_or);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/abductors.dm:40
    public override object get_species_lore()
    {
        return Dm.list(
            I18n.T(Tx.little_are_known_about_abductors_while_t));
    }

    // tg: code/modules/mob/living/carbon/human/species_types/abductors.dm:47
    public override object create_pref_traits_perks()
    {
        DmList perks = Dm.list();
        Dm.append(ref perks, Dm.list(Dm.list(
            Dm.kv(SPECIES_PERK_TYPE, SPECIES_POSITIVE_PERK),
            Dm.kv(SPECIES_PERK_ICON, FA_ICON_WIND),
            Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.lungs_optional)),
            Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.abductors_dont_need_to_breathe_though_ex)))));
        Dm.append(ref perks, Dm.list(Dm.list(
            Dm.kv(SPECIES_PERK_TYPE, SPECIES_POSITIVE_PERK),
            Dm.kv(SPECIES_PERK_ICON, FA_ICON_SHIELD),
            Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.resilient_skin)),
            Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.the_grey_or_gray_skin_of_an)))));
        return perks;
    }

    // tg: code/modules/mob/living/carbon/human/species_types/abductors.dm:64
    public override object create_pref_unique_perks()
    {
        DmList perks = Dm.list();
        Dm.append(ref perks, Dm.list(Dm.list(
            Dm.kv(SPECIES_PERK_TYPE, SPECIES_POSITIVE_PERK),
            Dm.kv(SPECIES_PERK_ICON, FA_ICON_SYRINGE),
            Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.disease_immunity)),
            Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.abductors_are_immune_to_all_viral_infect)))));
        Dm.append(ref perks, Dm.list(Dm.list(
            Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEUTRAL_PERK), // It may be a stretch to call nohunger a neutral perk but the Abductor's tongue describes it as much, so.
            Dm.kv(SPECIES_PERK_ICON, FA_ICON_UTENSILS),
            Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.hungry_for_knowledge)),
            Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.abductors_have_a_greater_hunger_for_know)))));
        Dm.append(ref perks, Dm.list(Dm.list(
            Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEUTRAL_PERK),
            Dm.kv(SPECIES_PERK_ICON, FA_ICON_VOLUME_XMARK),
            Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.superlingual_matrix)),
            Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.abductors_cannot_physically_speak_with_t)))));
        Dm.append(ref perks, Dm.list(Dm.list(
            Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEGATIVE_PERK),
            Dm.kv(SPECIES_PERK_ICON, FA_ICON_HANDSHAKE_SLASH),
            Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.tridactyl_hands)),
            Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.abductor_hands_are_not_designed_for_huma)))));
        return perks;
    }
}
