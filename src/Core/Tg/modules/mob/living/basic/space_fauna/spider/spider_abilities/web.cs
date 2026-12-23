// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_space_fauna_spider_spider_abilities_web;

namespace Anomaly.Core.Tg;

// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:2
public partial class datum_action_cooldown_mob_cooldown_lay_web : datum_action_cooldown_mob_cooldown
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:16
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        object dot = await base.Grant(grant_to, __extra);
        if (owner == null)
            return dot;
        ADD_TRAIT(owner, TRAIT_WEB_WEAVER, REF(this));
        RegisterSignals(owner, Dm.list(COMSIG_MOVABLE_MOVED, COMSIG_DO_AFTER_BEGAN, COMSIG_DO_AFTER_ENDED), nameof(update_status_on_signal));
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:23
    public override async DmTask Remove(mob removed_from = null)
    {
        await base.Remove(removed_from);
        REMOVE_TRAIT(removed_from, TRAIT_WEB_WEAVER, REF(this));
        UnregisterSignal(removed_from, Dm.list(COMSIG_MOVABLE_MOVED, COMSIG_DO_AFTER_BEGAN, COMSIG_DO_AFTER_ENDED));
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:28
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        feedback ??= FALSE;
        object dot = await base.IsAvailable(feedback);
        if (!Dm.truthy(dot))
            return FALSE;
        if (Dm.truthy(DOING_INTERACTION(owner, DOAFTER_SOURCE_SPIDER)))
        {
            if (Dm.truthy(feedback))
                owner.balloon_alert(owner, I18n.T(Tx.busy));
            return FALSE;
        }
        if (!isturf(owner.loc))
        {
            if (Dm.truthy(feedback))
                owner.balloon_alert(owner, I18n.T(Tx.invalid_location));
            return FALSE;
        }
        if (HAS_TRAIT(owner.loc, TRAIT_SPINNING_WEB_TURF))
        {
            if (Dm.truthy(feedback))
                owner.balloon_alert(owner, I18n.T(Tx.already_being_webbed));
            return FALSE;
        }
        if (Dm.truthy(obstructed_by_other_web()))
        {
            if (Dm.truthy(feedback))
                owner.balloon_alert(owner, I18n.T(Tx.already_webbed));
            return FALSE;
        }
        return TRUE;
    }

    /// Returns true if there's a web we can't put stuff on in our turf
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:51
    public virtual object obstructed_by_other_web()
    {
        return Dm.locate_type(typeof(obj_structure_spider_stickyweb), get_turf(owner)) != null ? TRUE : FALSE;
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:54
    public override async DmTask<object> Activate(atom target = null)
    {
        object dot = await base.Activate(target);
        turf spider_turf = get_turf(owner);
        obj_structure_spider_stickyweb web = Dm.locate_type(typeof(obj_structure_spider_stickyweb), spider_turf) as obj_structure_spider_stickyweb;
        if (web != null)
            owner.balloon_alert_to_viewers(I18n.T(Tx.sealing_web));
        else
            owner.balloon_alert_to_viewers(I18n.T(Tx.spinning_web));
        ADD_TRAIT(spider_turf, TRAIT_SPINNING_WEB_TURF, REF(this));
        if (Dm.truthy(await do_after(owner, webbing_time, target: spider_turf, interaction_key: DOAFTER_SOURCE_SPIDER)) && owner.loc == spider_turf)
            plant_web(spider_turf, web);
        else
            owner?.balloon_alert(owner, I18n.T(Tx.interrupted)); // Null check because we might have been interrupted via being disintegrated
        REMOVE_TRAIT(spider_turf, TRAIT_SPINNING_WEB_TURF, REF(this));
        await build_all_button_icons();
        return dot;
    }

    /// Creates a web in the current turf
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:71
    public virtual void plant_web(turf target_turf = null, obj_structure_spider_stickyweb existing_web = null)
    {
        Dm.@new<obj_structure_spider_stickyweb>(target_turf);
    }
}

/// Variant for genetics, created webs only allow the creator passage
// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:75
public partial class datum_action_cooldown_mob_cooldown_lay_web_genetic : datum_action_cooldown_mob_cooldown_lay_web
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:79
    public override void plant_web(turf target_turf = null, obj_structure_spider_stickyweb existing_web = null)
    {
        Dm.@new<obj_structure_spider_stickyweb_genetic>(target_turf, owner);
    }
}

/// Variant which allows webs to be stacked into walls
// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:83
public partial class datum_action_cooldown_mob_cooldown_lay_web_sealer : datum_action_cooldown_mob_cooldown_lay_web
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:86
    public override void plant_web(turf target_turf = null, obj_structure_spider_stickyweb existing_web = null)
    {
        if (existing_web != null)
        {
            qdel(existing_web);
            Dm.@new<obj_structure_spider_stickyweb_sealed>(target_turf);
            return;
        }
        Dm.@new<obj_structure_spider_stickyweb>(target_turf);
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:93
    public override object obstructed_by_other_web()
    {
        return Dm.locate<obj_structure_spider_stickyweb_sealed>(get_turf(owner)) != null ? TRUE : FALSE;
    }
}

// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:96
public partial class datum_action_cooldown_mob_cooldown_lay_web_solid_web : datum_action_cooldown_mob_cooldown_lay_web
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:103
    public override object obstructed_by_other_web() => Dm.locate<obj_structure_spider_stickyweb_sealed_tough>(get_turf(owner)) != null ? TRUE : FALSE;

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:106
    public override void plant_web(turf target_turf = null, obj_structure_spider_stickyweb existing_web = null)
    {
        Dm.@new<obj_structure_spider_stickyweb_sealed_tough>(target_turf);
    }
}

// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:109
public partial class datum_action_cooldown_mob_cooldown_lay_web_web_passage : datum_action_cooldown_mob_cooldown_lay_web
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:116
    public override object obstructed_by_other_web() => Dm.locate<obj_structure_spider_passage>(get_turf(owner)) != null ? TRUE : FALSE;

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:119
    public override void plant_web(turf target_turf = null, obj_structure_spider_stickyweb existing_web = null)
    {
        Dm.@new<obj_structure_spider_passage>(target_turf);
    }
}

// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:123
public partial class datum_action_cooldown_mob_cooldown_lay_web_sticky_web : datum_action_cooldown_mob_cooldown_lay_web
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:129
    public override object obstructed_by_other_web() => Dm.locate<obj_structure_spider_stickyweb_very_sticky>(get_turf(owner)) != null ? TRUE : FALSE;

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:132
    public override void plant_web(turf target_turf = null, obj_structure_spider_stickyweb existing_web = null)
    {
        Dm.@new<obj_structure_spider_stickyweb_very_sticky>(target_turf);
    }
}

// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:136
public partial class datum_action_cooldown_mob_cooldown_lay_web_web_spikes : datum_action_cooldown_mob_cooldown_lay_web
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:142
    public override object obstructed_by_other_web() => Dm.locate<obj_structure_spider_spikes>(get_turf(owner)) != null ? TRUE : FALSE;

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:145
    public override void plant_web(turf target_turf = null, obj_structure_spider_stickyweb existing_web = null)
    {
        Dm.@new<obj_structure_spider_spikes>(target_turf);
    }
}

/// Makes a solid statue which you can use as cover
// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:149
public partial class datum_action_cooldown_mob_cooldown_web_effigy : datum_action_cooldown_mob_cooldown
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:162
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        feedback ??= FALSE;
        object dot = await base.IsAvailable(feedback);
        if (!Dm.truthy(dot))
            return FALSE;
        if (!isturf(owner.loc))
        {
            if (Dm.truthy(feedback))
                owner.balloon_alert(owner, I18n.T(Tx.invalid_location));
            return FALSE;
        }
        return TRUE;
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:172
    public override async DmTask<object> Activate(atom target = null)
    {
        Dm.@new<obj_structure_spider_effigy>(get_turf(owner));
        return await base.Activate(target);
    }
}

// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:176
public partial class datum_action_cooldown_mob_cooldown_lay_web_web_reflector : datum_action_cooldown_mob_cooldown_lay_web
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:183
    public override object obstructed_by_other_web() => Dm.locate<obj_structure_spider_stickyweb_sealed_reflector>(get_turf(owner)) != null ? TRUE : FALSE;

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/web.dm:186
    public override void plant_web(turf target_turf = null, obj_structure_spider_stickyweb existing_web = null)
    {
        Dm.@new<obj_structure_spider_stickyweb_sealed_reflector>(target_turf);
    }
}
