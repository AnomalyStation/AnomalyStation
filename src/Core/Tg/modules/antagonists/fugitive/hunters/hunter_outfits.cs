// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/fugitive/hunters/hunter_outfits.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_fugitive_hunters_hunter_outfits;

namespace Anomaly.Core.Tg;

// The whole file: the fugitive hunters' outfits. Each registers its wearer's name on the ID; the space cops' card is black; the
// Russians roll their uniform, armour and hat and turn their suit sensors off; the psykers are psykerized and take their trim's
// honorific; the MI13 agents roll three backpack items. The ids, the trims and the ERT variants have no procs. The var blocks are
// generated.

// tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:1
public partial class datum_outfit_spacepol : datum_outfit
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:17
    [DmParams("H", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        if (Dm.truthy(visuals_only))
            return;
        var W = H.wear_id as obj_item_card_id;
        W.registered_name = H.real_name;
        W.icon_state = "card_black"; //Less flamey, more modest, still unique enough to convey that they're fugitive hunters.
        W.update_label();
        await W.update_icon();
    }
}

// tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:34
public partial class datum_outfit_russian_hunter : datum_outfit
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:49
    [DmParams("equip_to", "visuals_only")]
    public override async DmTask pre_equip(mob_living_carbon_human equip_to = null, float? visuals_only = null)
    {
        // Let's give the Russians a bit of randomization for style.
        DmList alt_uniforms = Dm.list(
            typeof(obj_item_clothing_under_syndicate_soviet),
            typeof(obj_item_clothing_under_syndicate_combat),
            typeof(obj_item_clothing_under_syndicate_rus_army),
            typeof(obj_item_clothing_under_syndicate_camo));
        DmList alt_suits = Dm.list(
            typeof(obj_item_clothing_suit_armor_vest_russian),
            typeof(obj_item_clothing_suit_armor_vest_russian_coat));
        DmList alt_helmets = Dm.list(
            typeof(obj_item_clothing_head_costume_bearpelt),
            typeof(obj_item_clothing_head_costume_ushanka),
            typeof(obj_item_clothing_head_helmet_rus_helmet));

        if (prob(80))
            uniform = pick(alt_uniforms) as Type;
        if (prob(50))
            suit = pick(alt_suits) as Type;
        if (prob(50))
            head = pick(alt_helmets) as Type;
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:75
    [DmParams("equip_to", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human equip_to = null, float? visuals_only = null)
    {
        if (Dm.truthy(visuals_only))
            return;

        if (equip_to.wear_id is obj_item_card_id equipped_card)
        {
            equipped_card.assignment = I18n.T(Tx.russian_bounty_hunter);
            equipped_card.registered_name = equip_to.real_name;
            equipped_card.update_label();
            await equipped_card.update_icon();
        }

        if (equip_to.w_uniform is obj_item_clothing_under uniform)
        {
            uniform.set_sensor_mode(SENSOR_OFF);
            uniform.set_has_sensor(NO_SENSORS);
        }
    }
}

// tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:91
public partial class datum_outfit_russian_hunter_leader : datum_outfit_russian_hunter
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:96
    [DmParams("equip_to", "visuals_only")]
    public override async DmTask pre_equip(mob_living_carbon_human equip_to = null, float? visuals_only = null)
    {
        return; // None of the RNG russian equipment stuff.
    }
}

// tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:99
public partial class datum_outfit_bountyarmor : datum_outfit
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:121
    [DmParams("H", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        if (Dm.truthy(visuals_only))
            return;
        var W = H.wear_id as obj_item_card_id;
        W.registered_name = H.real_name;
        W.update_label();
        await W.update_icon();
    }
}

// tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:129
public partial class datum_outfit_bountyhook : datum_outfit
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:146
    [DmParams("H", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human H = null, float? visuals_only = null)
    {
        if (Dm.truthy(visuals_only))
            return;
        var W = H.wear_id as obj_item_card_id;
        W.registered_name = H.real_name;
        W.update_label();
        await W.update_icon();
    }
}

// tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:191
public partial class datum_outfit_psyker : datum_outfit
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:207
    [DmParams("equipped", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human equipped = null, float? visuals_only = null)
    {
        await base.post_equip(equipped, visuals_only);
        await equipped.psykerize();
        await take_honorific(equipped);
    }

    /// Registers the wearer's name and its trim's first honorific on the ID (hunter_outfits.dm:210-214, also the seer's :232-236).
    internal static async DmTask take_honorific(mob_living_carbon_human equipped)
    {
        var wearing = equipped.wear_id as obj_item_card_id;
        var trim = wearing.trim as datum_id_trim;
        wearing.registered_name = equipped.real_name;
        wearing.chosen_honorific = LAZYACCESS(trim.honorifics, 1);
        wearing.honorific_position = Dm.bitand(trim.honorific_positions, HONORIFIC_POSITION_FIRST_FULL);
        wearing.update_label();
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:216
public partial class datum_outfit_psyker_seer : datum_outfit
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:230
    [DmParams("equipped", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human equipped = null, float? visuals_only = null)
    {
        await base.post_equip(equipped, visuals_only);
        await datum_outfit_psyker.take_honorific(equipped);
    }
}

// tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:238
public partial class datum_outfit_mi13_hunter : datum_outfit
{
    // tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:253
    [DmParams("agent", "visuals_only")]
    public override async DmTask pre_equip(mob_living_carbon_human agent = null, float? visuals_only = null)
    {
        backpack_contents = Dm.list();
        Dm.append(backpack_contents, pick_weight(Dm.list(
            Dm.kv(typeof(obj_item_ammo_box_magazine_m9mm), 80),
            Dm.kv(typeof(obj_item_ammo_box_magazine_m9mm_hp), 10),
            Dm.kv(typeof(obj_item_ammo_box_magazine_m9mm_ap), 5),
            Dm.kv(typeof(obj_item_ammo_box_magazine_m9mm_fire), 5))));
        Dm.append(backpack_contents, pick_weight(Dm.list(
            Dm.kv(typeof(obj_item_pen_edagger), 40),
            Dm.kv(typeof(obj_item_knife_combat), 30),
            Dm.kv(typeof(obj_item_assembly_flash), 30))));
        Dm.append(backpack_contents, pick_weight(Dm.list(
            Dm.kv(typeof(obj_item_grenade_c4), 20),
            Dm.kv(typeof(obj_item_implanter_freedom), 20),
            Dm.kv(typeof(obj_item_clothing_mask_chameleon), 20),
            Dm.kv(typeof(obj_item_language_manual_codespeak_manual_unlimited), 10),
            Dm.kv(typeof(obj_item_storage_mail_counterfeit_device), 10),
            Dm.kv(typeof(obj_item_clothing_glasses_thermal), 10),
            Dm.kv(typeof(obj_item_gun_ballistic_automatic_pistol_clandestine_fisher), 10))));
    }

    // tg: code/modules/antagonists/fugitive/hunters/hunter_outfits.dm:275
    [DmParams("agent", "visuals_only")]
    public override async DmTask post_equip(mob_living_carbon_human agent = null, float? visuals_only = null)
    {
        if (Dm.truthy(visuals_only))
            return;
        var wearing = agent.wear_id as obj_item_card_id;
        wearing.registered_name = agent.real_name;
        wearing.update_label();
    }
}
