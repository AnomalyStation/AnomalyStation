// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/pirate/pirate_outfits.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the pirate gangs' outfits. Every pirate joins the pirate faction, has its headset locked to the syndicate
// channel, its ID card named and its suit sensors removed; the other gangs' outfits only change the clothes (the var blocks). The
// Siren Shimai's outfit rolls a cap and a glowstick, then flips the cap, rolls the jumpskirt down, paints black lipstick and dries
// the body. The fake energy cutlass has no procs. The var blocks are generated.

// tg: code/modules/antagonists/pirate/pirate_outfits.dm:1
public partial class datum_outfit_pirate : datum_outfit
{
    // tg: code/modules/antagonists/pirate/pirate_outfits.dm:13
    [DmParams("equipped", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human equipped = null, float? visuals_only = null)
    {
        equipped.add_faction(FACTION_PIRATE);

        var outfit_radio = equipped.ears as obj_item_radio;
        if (outfit_radio != null)
        {
            outfit_radio.set_frequency(FREQ_SYNDICATE);
            outfit_radio.freqlock = RADIO_FREQENCY_LOCKED;
        }

        var outfit_id = equipped.wear_id as obj_item_card_id;
        if (outfit_id != null)
        {
            outfit_id.registered_name = equipped.real_name;
            outfit_id.update_label();
            await outfit_id.update_icon();
        }

        if (equipped.w_uniform is obj_item_clothing_under pirate_uniform)
        {
            pirate_uniform.set_has_sensor(NO_SENSORS);
            pirate_uniform.set_sensor_mode(SENSOR_OFF);
        }
    }
}

// tg: code/modules/antagonists/pirate/pirate_outfits.dm:211
public partial class datum_outfit_pirate_siren : datum_outfit_pirate
{
    // tg: code/modules/antagonists/pirate/pirate_outfits.dm:226
    [DmParams("pre_equipped", "visuals_only")]
    public override async DmTask pre_equip(mob_living_carbon_human pre_equipped = null, float? visuals_only = null)
    {
        await base.pre_equip(pre_equipped, visuals_only);
        if (rand(0, 5) == 1)
            head = typeof(obj_item_clothing_head_soft_black);
        belt = pick(subtypesof(typeof(obj_item_flashlight_glowstick))) as Type;
    }

    // tg: code/modules/antagonists/pirate/pirate_outfits.dm:232
    [DmParams("equipped", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human equipped = null, float? visuals_only = null)
    {
        await base.post_equip(equipped, visuals_only);
        var cap = equipped.get_item_by_slot(ITEM_SLOT_HEAD) as obj_item_clothing_head_soft;
        if (cap != null && rand(0, 1) == 1)
            await cap.flip(equipped);
        var uniform = equipped.get_item_by_slot(ITEM_SLOT_ICLOTHING) as obj_item_clothing_under;
        if (uniform != null && uniform is not obj_item_clothing_under_color_jumpskirt_rainbow)//kek...
            uniform.rolldown();
        await equipped.update_lips("lipstick_lower", COLOR_BLACK);
        await equipped.adjust_wet_stacks(-3);
    }
}
