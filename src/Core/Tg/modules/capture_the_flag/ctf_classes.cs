// Translated from tgstation (snapshot 1d99bd7f): code/modules/capture_the_flag/ctf_classes.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the base class outfit's post_equip. The team classes only change vars, so they stay generated. The var blocks are generated.

// tg: code/modules/capture_the_flag/ctf_classes.dm:3
public partial class datum_outfit_ctf : datum_outfit
{
    // tg: code/modules/capture_the_flag/ctf_classes.dm:31
    [DmParams("human_to_equip", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human human_to_equip = null, float? visuals_only = null)
    {
        if (Dm.truthy(visuals_only))
            return;
        DmList no_drops = Dm.list();

        if (Dm.truthy(has_card))
        {
            obj_item_card_id idcard = human_to_equip.wear_id as obj_item_card_id;
            Dm.append(ref no_drops, idcard);
            idcard.registered_name = human_to_equip.real_name;
            idcard.update_label();
            await idcard.update_icon();
        }

        // Make clothing in the specified slots NODROP
        foreach (object slot in Dm.each(nodrop_slots))
            Dm.append(ref no_drops, human_to_equip.get_item_by_slot(Dm.num(slot)));
        // Make items in the hands NODROP
        foreach (object held in Dm.each(human_to_equip.held_items))
        {
            if (held is obj_item)
                Dm.append(ref no_drops, held);
        }
        list_clear_nulls(no_drops); // For any slots we didn't have filled
        // Apply TRAIT_NODROP to everything
        foreach (object item_to_nodrop in Dm.each(no_drops))
            ADD_TRAIT(item_to_nodrop, TRAIT_NODROP, CAPTURE_THE_FLAG_TRAIT);

        if (Dm.truthy(has_radio))
        {
            obj_item_radio headset = human_to_equip.ears as obj_item_radio;
            headset.set_frequency(team_radio_freq);
            headset.freqlock = RADIO_FREQENCY_LOCKED;
            headset.special_channels = Dm.bitor(headset.special_channels, RADIO_SPECIAL_CENTCOM);
        }
        ((datum_species)human_to_equip.dna.species).stunmod = 0;
    }
}
