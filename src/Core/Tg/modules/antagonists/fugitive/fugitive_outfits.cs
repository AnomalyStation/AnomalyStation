// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/fugitive/fugitive_outfits.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the fugitives' outfits. The escapee is renamed with a CentCom prisoner number; Waldo gets his name, his face and
// his cursed clothes (they will not come off) and the knock spell; the synth gets glowing robotic eyes; the invisible man gets the
// camouflage implant and three invisibility pens. The cultist of Yalp Elor has no procs. The var blocks are generated.

// tg: code/modules/antagonists/fugitive/fugitive_outfits.dm:1
public partial class datum_outfit_prisoner : datum_outfit
{
    // tg: code/modules/antagonists/fugitive/fugitive_outfits.dm:7
    [DmParams("prisoner", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human prisoner = null, float? visuals_only = null)
    {
        // This outfit is used by the assets SS, which is ran before the atoms SS
        if (SSatoms.initialized == INITIALIZATION_INSSATOMS)
        {
            if (prisoner.w_uniform != null)
                await prisoner.w_uniform.update_greyscale();
            await prisoner.update_worn_undersuit();
        }
        if (Dm.truthy(visuals_only))
            return;
        //same as the lavaland prisoner transport, but this time they are from CC, or CentCom
        await prisoner.fully_replace_character_name(null, Dm.text("NTP #CC-0[]", rand(111, 999)));
    }
}

// tg: code/modules/antagonists/fugitive/fugitive_outfits.dm:24
public partial class datum_outfit_waldo : datum_outfit
{
    // tg: code/modules/antagonists/fugitive/fugitive_outfits.dm:33
    [DmParams("equipped_on", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human equipped_on = null, float? visuals_only = null)
    {
        if (equipped_on.w_uniform != null)
            await equipped_on.w_uniform.update_greyscale();
        await equipped_on.update_worn_undersuit();
        if (Dm.truthy(visuals_only))
            return;
        await equipped_on.fully_replace_character_name(null, "Waldo");
        await equipped_on.set_eye_color(COLOR_BLACK);
        equipped_on.gender = MALE;
        equipped_on.skin_tone = "caucasian3";
        equipped_on.hairstyle = "Business Hair 3";
        equipped_on.facial_hairstyle = "Shaved";
        equipped_on.hair_color = COLOR_BLACK;
        equipped_on.facial_hair_color = COLOR_BLACK;
        await equipped_on.update_body(TRUE); // update_body(is_creating = TRUE)

        DmList no_drops = Dm.list();
        Dm.append(no_drops, equipped_on.get_item_by_slot(ITEM_SLOT_FEET));
        Dm.append(no_drops, equipped_on.get_item_by_slot(ITEM_SLOT_ICLOTHING));
        Dm.append(no_drops, equipped_on.get_item_by_slot(ITEM_SLOT_OCLOTHING));
        Dm.append(no_drops, equipped_on.get_item_by_slot(ITEM_SLOT_HEAD));
        Dm.append(no_drops, equipped_on.get_item_by_slot(ITEM_SLOT_EYES));
        foreach (obj_item trait_needed in Dm.each<obj_item>(no_drops))
            ADD_TRAIT(trait_needed, TRAIT_NODROP, CURSED_ITEM_TRAIT(trait_needed.type));

        var waldos_key = await Dm.new_async<datum_action_cooldown_spell_aoe_knock>((object)equipped_on.mind ?? equipped_on);
        await waldos_key.Grant(equipped_on);
    }
}

// tg: code/modules/antagonists/fugitive/fugitive_outfits.dm:60
public partial class datum_outfit_synthetic : datum_outfit
{
    // tg: code/modules/antagonists/fugitive/fugitive_outfits.dm:65
    [DmParams("H", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        if (Dm.truthy(visuals_only))
            return;
        var eyes = await Dm.new_async<obj_item_organ_eyes_robotic_glow>();
        await eyes.Insert(H, movement_flags: DELETE_IF_REPLACED);
    }
}

// tg: code/modules/antagonists/fugitive/fugitive_outfits.dm:71
public partial class datum_outfit_invisible_man : datum_outfit
{
    // tg: code/modules/antagonists/fugitive/fugitive_outfits.dm:84
    [DmParams("equipee", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human equipee = null, float? visuals_only = null)
    {
        await base.post_equip(equipee, visuals_only);

        var invisibility_implant = await Dm.new_async<obj_item_implant_camouflage>(equipee);
        await invisibility_implant.implant(equipee);
    }
}
