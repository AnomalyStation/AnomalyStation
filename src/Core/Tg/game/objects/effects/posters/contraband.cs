// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/effects/posters/contraband.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_objects_effects_posters_contraband;

namespace Anomaly.Core.Tg;

// PARTIAL: the random contraband poster's Initialize, the pinup poster's pick (a loadout item), the browse-more blurbs of the Blood
// Geometer, DONK CO., EisT, Mothic ration chart and Tea Over Tizira posters, and the fake bombable wall poster of the away missions; the
// other contraband posters are data (their var blocks are generated).

// These icon_states may be overridden, but are for mapper's convinence
// tg: code/game/objects/effects/posters/contraband.dm:2
public partial class obj_item_poster_random_contraband : obj_item_poster
{
    // tg: code/game/objects/effects/posters/contraband.dm:7
    [DmParams("mapload", "new_poster_structure")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_CONTRABAND, INNATE_TRAIT);
        return dot;
    }
}

/// Creates a random poster designed for a certain audience
// tg: code/game/objects/effects/posters/contraband.dm:11
public partial class obj_item_poster_random_contraband_pinup : obj_item_poster_random_contraband
{
    /// List of posters which make you feel a certain type of way
    // tg: code/game/objects/effects/posters/contraband.dm:15 (static)
    internal static DmList pinup_posters => TgState.Current.obj_item_poster_random_contraband_pinup__pinup_posters ??= Dm.list(
        typeof(obj_structure_sign_poster_contraband_lizard),
        typeof(obj_structure_sign_poster_contraband_lusty_xenomorph),
        typeof(obj_structure_sign_poster_contraband_double_rainbow),
        typeof(obj_structure_sign_poster_contraband_double_gunshow),
        typeof(obj_structure_sign_poster_contraband_rabbit_hole),
        typeof(obj_structure_sign_poster_contraband_bridge_bunny),
        typeof(obj_structure_sign_poster_contraband_rabbit_swole));

    // tg: code/game/objects/effects/posters/contraband.dm:25
    [DmParams("mapload", "new_poster_structure")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        poster_type = pick(pinup_posters) as Type;
        return base.Initialize(mapload, __extra);
    }
}

public sealed partial class TgState
{
    // tg: code/game/objects/effects/posters/contraband.dm:15  the pinup poster's static pinup_posters
    internal DmList obj_item_poster_random_contraband_pinup__pinup_posters;
}

// tg: code/game/objects/effects/posters/contraband.dm:629 (Poster sprite art by MetalClone, original art by SpessMenArt.)
public partial class obj_structure_sign_poster_contraband_blood_geometer : obj_structure_sign_poster_contraband
{
    // tg: code/game/objects/effects/posters/contraband.dm:634
    public override async DmTask<object> examine_more(mob user = null)
    {
        DmList dot = await base.examine_more(user) as DmList ?? Dm.list();
        Dm.append(ref dot, span_notice(I18n.T(Tx.you_browse_some_of_the_posters_informati)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.the_blood_geometer_this_name_strikes_fea)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.in_this_purely_fictional_film_follow_ace)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.starring_mason_williams_as_ace_ironlungs)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.thrilling_scary_and_genuinely_worrying_t)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.rated_m_for_mature_a_pangalactic_studios)));
        return dot;
    }
}

// tg: code/game/objects/effects/posters/contraband.dm:390
public partial class obj_structure_sign_poster_contraband_donk_co : obj_structure_sign_poster_contraband
{
    // tg: code/game/objects/effects/posters/contraband.dm:395
    public override async DmTask<object> examine_more(mob user = null)
    {
        DmList dot = await base.examine_more(user) as DmList ?? Dm.list();
        Dm.append(ref dot, span_notice(I18n.T(Tx.you_browse_some_of_the_posters_informati)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.donk_co_brand_donk_pockets_irresistably)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.available_in_over_200_donktastic_flavour)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.available_from_all_good_retailers_and_ma)));
        return dot;
    }
}

// tg: code/game/objects/effects/posters/contraband.dm:527
public partial class obj_structure_sign_poster_contraband_mothic_rations : obj_structure_sign_poster_contraband
{
    // tg: code/game/objects/effects/posters/contraband.dm:532
    public override async DmTask<object> examine_more(mob user = null)
    {
        DmList dot = await base.examine_more(user) as DmList ?? Dm.list();
        Dm.append(ref dot, span_notice(I18n.T(Tx.you_browse_some_of_the_posters_informati)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.va_l_mla_commissary_menu_spring_335)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.sparkweed_cigarettes_half_pack_6_1_ticke)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.t_chta_se_schnapps_bottle_4_measures)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.activin_gum_pack_4_1_ticket)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.a18_sustenance_bar_breakfast_bar_4_1)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.pizza_margherita_standard_slice_1_ticket)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.keratin_wax_medicated_tin_20_measures_2)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.setae_soap_herb_scent_bottle_20_measures)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.additional_bedding_floral_print_sheet_5)));
        return dot;
    }
}

// tg: code/game/objects/effects/posters/contraband.dm:599
public partial class obj_structure_sign_poster_contraband_tea_over_tizira : obj_structure_sign_poster_contraband
{
    // tg: code/game/objects/effects/posters/contraband.dm:604
    public override async DmTask<object> examine_more(mob user = null)
    {
        DmList dot = await base.examine_more(user) as DmList ?? Dm.list();
        Dm.append(ref dot, span_notice(I18n.T(Tx.you_browse_some_of_the_posters_informati)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.at_the_climax_of_the_human_lizard)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.is_victory_worth_losing_our_humanity)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.starring_dara_reilly_anton_dubois_jennif)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.heartbreaking_and_thought_provoking_tea)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.rated_pg13_a_pangalactic_studios_picture)));
        return dot;
    }
}

// tg: code/game/objects/effects/posters/contraband.dm:474
public partial class obj_structure_sign_poster_contraband_eistee : obj_structure_sign_poster_contraband
{
    // tg: code/game/objects/effects/posters/contraband.dm:479
    public override async DmTask<object> examine_more(mob user = null)
    {
        DmList dot = await base.examine_more(user) as DmList ?? Dm.list();
        Dm.append(ref dot, span_notice(I18n.T(Tx.you_browse_some_of_the_posters_informati)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.get_a_taste_of_the_tropics_with)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.with_pink_grapefruit_yuzu_and_yerba_mate)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.get_eist_energy_today_at_your_nearest)));
        return dot;
    }
}

///a special poster meant to fool people into thinking this is a bombable wall at a glance.
// tg: code/game/objects/effects/posters/contraband.dm:660
public partial class obj_structure_sign_poster_contraband_fake_bombable : obj_structure_sign_poster_contraband
{
    // tg: code/game/objects/effects/posters/contraband.dm:666
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        turf our_wall = get_turf_pixel(this) as turf;
        name = our_wall.name;
        return dot;
    }

    // tg: code/game/objects/effects/posters/contraband.dm:671
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        turf our_wall = get_turf_pixel(this) as turf;
        DmList dot = await our_wall.examine(user) as DmList ?? Dm.list();
        Dm.append(ref dot, span_notice(I18n.T(Tx.it_seems_to_be_slightly_cracked)));
        return dot;
    }

    // tg: code/game/objects/effects/posters/contraband.dm:676
    public override object ex_act(object severity = null, object target = null, params object[] __extra)
    {
        _addtimer(Dm.@new<datum_callback>(this, nameof(fall_off_wall)), 2.5f * SECONDS, file: "code/game/objects/effects/posters/contraband.dm", line: 677);
        return FALSE;
    }

    // tg: code/game/objects/effects/posters/contraband.dm:680
    public virtual async DmTask fall_off_wall()
    {
        if (QDELETED(this) || !isturf(loc))
            return;
        turf our_wall = get_turf_pixel(this) as turf;
        our_wall.balloon_alert_to_viewers(I18n.T(Tx.it_was_a_ruse));
        await roll_and_drop(loc);
        playsound(loc, Dm.resource("sound/items/handling/paper_drop.ogg"), 50, TRUE);
    }
}

// tg: code/game/objects/effects/posters/contraband.dm:494
public partial class obj_structure_sign_poster_contraband_little_fruits : obj_structure_sign_poster_contraband
{
    public override async DmTask<object> examine_more(mob user = null)
    {
        DmList dot = await base.examine_more(user) as DmList ?? Dm.list();
        Dm.append(ref dot, span_notice(I18n.T(Tx.you_browse_some_of_the_posters_informati)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.oh_no_theres_been_a_terrible_accident)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.wait_hang_on_thats_what_weve_always)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.get_yourself_a_bag_of_our_classic)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.little_fruits_size_matters)));
        return dot;
    }
}

// tg: code/game/objects/effects/posters/contraband.dm:580
public partial class obj_structure_sign_poster_contraband_rush_propaganda : obj_structure_sign_poster_contraband
{
    public override async DmTask<object> examine_more(mob user = null)
    {
        DmList dot = await base.examine_more(user) as DmList ?? Dm.list();
        Dm.append(ref dot, span_notice(I18n.T(Tx.you_browse_some_of_the_posters_informati)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.terragov_needs_you)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.a_new_life_in_the_colonies_awaits)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.you_could_join_the_legacy_of_hardworking)));
        Dm.append(ref dot, "\t" + span_info(I18n.T(Tx.to_apply_inquire_at_your_nearest_colonia)));
        return dot;
    }
}
