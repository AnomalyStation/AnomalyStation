// Translated from tgstation (snapshot 1d99bd7f): code/modules/clothing/outfits/standard.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/clothing/outfits/standard.dm:290
[DmPath("/datum/outfit/wizard")]
public partial class datum_outfit_wizard : datum_outfit
{
    // tg: code/modules/clothing/outfits/standard.dm:306
    public override DmTask post_equip(mob_living_carbon_human user = null, float? visuals_only = null)
    {
        if (!Dm.truthy(visuals_only) && Dm.locate<obj_item_spellbook>(user.back) is { } new_spellbook)
            new_spellbook.owner = user.mind;
        return DmTask.CompletedTask;
    }
}

// The ID's name and label are set to the wearer's, as tg repeats in each of these outfits.
file static class OutfitIds
{
    public static void register_to(mob_living_carbon_human H)
    {
        var W = H.wear_id as obj_item_card_id;
        W.registered_name = H.real_name;
        W.update_label();
        Waiting.NoSleep(W.update_icon());
    }
}

// tg: code/modules/clothing/outfits/standard.dm:1
public partial class datum_outfit_centcom_spec_ops : datum_outfit_centcom
{
    // tg: code/modules/clothing/outfits/standard.dm:18
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        if (Dm.truthy(visuals_only))
            return;

        OutfitIds.register_to(H);

        var R = H.ears as obj_item_radio_headset;
        R.set_frequency(FREQ_CENTCOM);
        R.freqlock = RADIO_FREQENCY_LOCKED;
        await base.post_equip(H, visuals_only);
    }
}

// tg: code/modules/clothing/outfits/standard.dm:69
public partial class datum_outfit_tournament_janitor : datum_outfit_tournament
{
    // tg: code/modules/clothing/outfits/standard.dm:84
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        if (Dm.truthy(visuals_only))
            return;

        var bucket = H.get_item_for_held_index(1) as obj_item_reagent_containers_cup_bucket;
        await (bucket.reagents as datum_reagents).add_reagent(typeof(datum_reagent_water), 70);
    }
}

// tg: code/modules/clothing/outfits/standard.dm:147
public partial class datum_outfit_tunnel_clown : datum_outfit
{
    // tg: code/modules/clothing/outfits/standard.dm:163
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        if (Dm.truthy(visuals_only))
            return;

        OutfitIds.register_to(H);
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/clothing/outfits/standard.dm:172
public partial class datum_outfit_psycho : datum_outfit
{
    // tg: code/modules/clothing/outfits/standard.dm:187
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        foreach (obj_item carried_item in Dm.each<obj_item>(H.get_equipped_items(INCLUDE_POCKETS | INCLUDE_ACCESSORIES)))
            await carried_item.add_mob_blood(H); //Oh yes, there will be blood...
        foreach (obj_item I in Dm.each<obj_item>(H.held_items))
            await I.add_mob_blood(H);
        await H.regenerate_icons();
    }
}

// tg: code/modules/clothing/outfits/standard.dm:194
public partial class datum_outfit_assassin : datum_outfit
{
    // tg: code/modules/clothing/outfits/standard.dm:209
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        var U = H.w_uniform as obj_item_clothing_under;
        await U.attach_accessory(Dm.@new<obj_item_clothing_accessory_waistcoat>(H));

        if (Dm.truthy(visuals_only))
            return;

        //Could use a type
        var sec_briefcase = H.get_item_for_held_index(1) as obj_item_storage_briefcase_secure;
        foreach (obj_item briefcase_item in Dm.each<obj_item>(sec_briefcase.contents))
            qdel(briefcase_item);
        for (float i = 3; i >= 0; i--)
            Dm.append(sec_briefcase.contents, Dm.@new<obj_item_stack_spacecash_c1000>());
        Dm.append(sec_briefcase.contents, Dm.@new<obj_item_gun_energy_recharge_ebow>());
        Dm.append(sec_briefcase.contents, Dm.@new<obj_item_gun_ballistic_revolver_mateba>());
        Dm.append(sec_briefcase.contents, Dm.@new<obj_item_ammo_box_speedloader_c357>());
        Dm.append(sec_briefcase.contents, Dm.@new<obj_item_grenade_c4_x4>());

        var pda = H.belt as obj_item_modular_computer_pda_crew_heads;
        pda.imprint_id(H.real_name, "Reaper");

        OutfitIds.register_to(H);
    }
}

// tg: code/modules/clothing/outfits/standard.dm:235
public partial class datum_outfit_centcom_commander : datum_outfit_centcom
{
    // tg: code/modules/clothing/outfits/standard.dm:253
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        if (Dm.truthy(visuals_only))
            return;

        OutfitIds.register_to(H);
        await base.post_equip(H, visuals_only);
    }
}

// tg: code/modules/clothing/outfits/standard.dm:314
public partial class datum_outfit_wizard_bookless : datum_outfit_wizard
{
    // tg: code/modules/clothing/outfits/standard.dm:318
    public override DmTask post_equip(mob_living_carbon_human wizard = null, float? visuals_only = null)
    {
        return DmTask.CompletedTask;
    }
}

// tg: code/modules/clothing/outfits/standard.dm:350
public partial class datum_outfit_centcom_soviet : datum_outfit_centcom
{
    // tg: code/modules/clothing/outfits/standard.dm:365
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        if (Dm.truthy(visuals_only))
            return;

        OutfitIds.register_to(H);
        await base.post_equip(H, visuals_only);
    }
}

// tg: code/modules/clothing/outfits/standard.dm:376
public partial class datum_outfit_mobster : datum_outfit
{
    // tg: code/modules/clothing/outfits/standard.dm:390
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        if (Dm.truthy(visuals_only))
            return;

        OutfitIds.register_to(H);
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/clothing/outfits/standard.dm:399
public partial class datum_outfit_chrono_agent : datum_outfit
{
    // tg: code/modules/clothing/outfits/standard.dm:407
    public override async DmTask post_equip(mob_living_carbon_human agent = null, float? visuals_only = null)
    {
        await base.post_equip(agent, visuals_only);
        if (agent.back is not obj_item_mod_control mod)
            return;
        var @lock = Dm.locate<obj_item_mod_module_eradication_lock>(mod.modules);
        @lock.true_owner_ckey = agent.ckey;
    }
}

// Debug objs plus MODsuit
// tg: code/modules/clothing/outfits/standard.dm:415
public partial class datum_outfit_debug : datum_outfit
{
    // tg: code/modules/clothing/outfits/standard.dm:440
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        OutfitIds.register_to(H);
        await DmTask.CompletedTask;
    }
}

// for admeem shenanigans and testing things that arent related to equipment, not a subtype of debug just in case debug changes things
// tg: code/modules/clothing/outfits/standard.dm:446
public partial class datum_outfit_admin : datum_outfit
{
    // tg: code/modules/clothing/outfits/standard.dm:472
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        OutfitIds.register_to(H);
        await DmTask.CompletedTask;
    }
}
