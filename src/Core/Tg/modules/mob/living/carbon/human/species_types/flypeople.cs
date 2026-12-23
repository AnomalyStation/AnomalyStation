// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/carbon/human/species_types/flypeople.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_carbon_human_species_types_flypeople;

namespace Anomaly.Core.Tg;

// The whole file (gaps TP1, D333: the teleporter's uncalibrated jump turns a man into one): the flypeople, with the fly organs and
// bodyparts of the DNA infuser's fly set (live since gaps P3b). The var block is generated (D111).

// tg: code/modules/mob/living/carbon/human/species_types/flypeople.dm:1
public partial class datum_species_fly : datum_species
{
    // tg: code/modules/mob/living/carbon/human/species_types/flypeople.dm:29
    public override object get_physical_attributes()
    {
        return I18n.T(Tx.these_hideous_creatures_suffer_from_pest);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/flypeople.dm:32
    public override object get_species_description()
    {
        return I18n.T(Tx.with_no_official_documentation_or_knowle);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/flypeople.dm:38
    public override object get_species_lore()
    {
        return Dm.list(
            I18n.T(Tx.flypeople_are_a_curious_species_with_a),
            I18n.T(Tx.little_is_known_about_the_origins_of),
            I18n.T(Tx.flypeople_are_often_feared_or_avoided_am));
    }

    // tg: code/modules/mob/living/carbon/human/species_types/flypeople.dm:54
    public override object create_pref_unique_perks()
    {
        DmList to_add = Dm.list();

        Dm.append(ref to_add, Dm.list(
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_POSITIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "grin-tongue"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.uncanny_digestive_system)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.flypeople_regurgitate_their_stomach_cont))),
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEGATIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "fist-raised"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.insectoid_biology)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.fly_swatters_will_deal_significantly_hig))),
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEGATIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "sun"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.radial_eyesight)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.flypeople_can_be_flashed_from_all_angles))),
            Dm.list(
                Dm.kv(SPECIES_PERK_TYPE, SPECIES_NEGATIVE_PERK),
                Dm.kv(SPECIES_PERK_ICON, "briefcase-medical"),
                Dm.kv(SPECIES_PERK_NAME, I18n.T(Tx.weird_organs)),
                Dm.kv(SPECIES_PERK_DESC, I18n.T(Tx.flypeople_take_specialized_medical_knowl)))));

        return to_add;
    }
}
