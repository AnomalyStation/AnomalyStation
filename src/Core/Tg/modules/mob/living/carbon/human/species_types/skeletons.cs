// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/carbon/human/species_types/skeletons.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_carbon_human_species_types_skeletons;

namespace Anomaly.Core.Tg;

// Gaps SP3a (D349): the whole file: the skeleton. Its traits, bone organs, bone limbs and the milk it is healed by are generated or live
// already (the bone organs, the skeleton language holder, the milk reagent); here are the roundstart check and its pref texts.

// tg: code/modules/mob/living/carbon/human/species_types/skeletons.dm:3
public partial class datum_species_skeleton : datum_species
{
    // tg: code/modules/mob/living/carbon/human/species_types/skeletons.dm:48
    public override object check_roundstart_eligible()
    {
        if (Dm.truthy(check_holidays(HALLOWEEN)))
            return TRUE;
        return base.check_roundstart_eligible();
    }

    // tg: code/modules/mob/living/carbon/human/species_types/skeletons.dm:53
    public override object get_physical_attributes()
    {
        return I18n.T(Tx.these_humerus_folk_lack_any_fleshy_biolo);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/skeletons.dm:58
    public override object get_species_description()
    {
        return I18n.T(Tx.a_rattling_skeleton_they_descend_upon_sp);
    }

    // tg: code/modules/mob/living/carbon/human/species_types/skeletons.dm:62
    public override object get_species_lore()
    {
        return Dm.list(
            I18n.T(Tx.skeletons_want_to_be_feared_again_their));
    }
}
