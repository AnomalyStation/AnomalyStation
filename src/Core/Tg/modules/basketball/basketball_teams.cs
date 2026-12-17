// Translated from tgstation (snapshot 1d99bd7f): code/modules/basketball/basketball_teams.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The team uniforms: every outfit's equipment is var data (generated); the generic team's post_equip locks the clothing and the held
// items onto the player and may stretch them, and the Lusty Xenomorphs name their ID "Alien (n)".

// GENERIC TEAM
// tg: code/modules/basketball/basketball_teams.dm:2
public partial class datum_outfit_basketball : datum_outfit
{
    // tg: code/modules/basketball/basketball_teams.dm:19
    [DmParams("human_to_equip", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human human_to_equip = null, float? visuals_only = null)
    {
        if (Dm.truthy(visuals_only))
            return;
        DmList no_drops = Dm.list();

        if (Dm.truthy(has_card))
        {
            obj_item_card_id idcard = human_to_equip.wear_id as obj_item_card_id;
            Dm.append(no_drops, idcard);
            idcard.registered_name = human_to_equip.real_name;
            idcard.update_label();
            await idcard.update_icon();
        }

        // Make clothing in the specified slots NODROP
        foreach (object slot in Dm.each(nodrop_slots))
            Dm.append(no_drops, human_to_equip.get_item_by_slot(slot));
        // Make items in the hands NODROP
        foreach (obj_item held_item in Dm.each<obj_item>(human_to_equip.held_items))
            Dm.append(no_drops, held_item);
        list_clear_nulls(no_drops); // For any slots we didn't have filled
        // Apply TRAIT_NODROP to everything
        foreach (obj_item item_to_nodrop in Dm.each<obj_item>(no_drops))
            ADD_TRAIT(item_to_nodrop, TRAIT_NODROP, BASKETBALL_MINIGAME_TRAIT);

        ((datum_species)human_to_equip.dna.species).stunmod = 0;

        DmList taller_list = Dm.list(HUMAN_HEIGHT_TALL, HUMAN_HEIGHT_TALLER, HUMAN_HEIGHT_TALLEST);
        int tall_index = 0;
        for (int i = 1; i <= 3; i++)
        {
            if (!prob(taller_chance))
                break;
            tall_index++;
        }

        if (tall_index != 0)
            await human_to_equip.set_mob_height(Dm.num(taller_list[tall_index]));
    }
}

// tg: code/modules/basketball/basketball_teams.dm:95
public partial class datum_outfit_basketball_lusty_xenomorphs : datum_outfit_basketball
{
    // tg: code/modules/basketball/basketball_teams.dm:101
    [DmParams("human_to_equip", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human human_to_equip = null, float? visuals_only = null)
    {
        await base.post_equip(human_to_equip, visuals_only);

        obj_item_card_id idcard = human_to_equip.wear_id as obj_item_card_id;
        float hive_num = rand(1, 1000);
        idcard.registered_name = Dm.text("Alien ([])", hive_num);
        idcard.update_label();
        await idcard.update_icon();
    }
}
