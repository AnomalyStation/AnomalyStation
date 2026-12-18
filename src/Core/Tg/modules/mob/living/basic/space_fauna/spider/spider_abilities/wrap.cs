// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/spider/spider_abilities/wrap.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/wrap.dm:1
public partial class datum_action_cooldown_mob_cooldown_wrap : datum_action_cooldown_mob_cooldown
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/wrap.dm:17
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        object dot = await base.Grant(grant_to, __extra);
        if (owner == null)
            return dot;
        RegisterSignals(owner, Dm.list(COMSIG_DO_AFTER_BEGAN, COMSIG_DO_AFTER_ENDED), nameof(update_status_on_signal));
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/wrap.dm:23
    public override async DmTask Remove(mob removed_from = null)
    {
        await base.Remove(removed_from);
        UnregisterSignal(removed_from, Dm.list(COMSIG_DO_AFTER_BEGAN, COMSIG_DO_AFTER_ENDED));
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/wrap.dm:27
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        feedback ??= FALSE;
        object dot = await base.IsAvailable(feedback);
        if (!Dm.truthy(dot) || Dm.truthy(owner.incapacitated))
            return FALSE;
        if (Dm.truthy(DOING_INTERACTION(owner, DOAFTER_SOURCE_SPIDER)))
        {
            if (Dm.truthy(feedback))
                owner.balloon_alert(owner, I18n.T("busy!"));
            return FALSE;
        }
        return TRUE;
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/wrap.dm:37
    public override async DmTask<object> set_click_ability(mob on_who = null)
    {
        object dot = await base.set_click_ability(on_who);
        if (!Dm.truthy(dot))
            return dot;

        on_who.balloon_alert(on_who, I18n.T("prepared to wrap"));
        button_icon_state = "wrap_1";
        await build_all_button_icons();
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/wrap.dm:46
    public override async DmTask<object> unset_click_ability(mob on_who = null, float? refund_cooldown = null)
    {
        refund_cooldown ??= TRUE;
        object dot = await base.unset_click_ability(on_who, refund_cooldown);
        if (!Dm.truthy(dot))
            return dot;

        if (Dm.truthy(refund_cooldown))
            on_who.balloon_alert(on_who, I18n.T("wrap cancelled"));
        button_icon_state = "wrap_0";
        await build_all_button_icons();
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/wrap.dm:56
    public override async DmTask<object> Activate(atom to_wrap = null)
    {
        if (!Dm.truthy(await owner.Adjacent(to_wrap)))
        {
            owner.balloon_alert(owner, I18n.T("must be closer!"));
            return FALSE;
        }

        if (!ismovable(to_wrap) || to_wrap == owner)
            return FALSE;
        if (isliving(to_wrap))
        {
            mob_living living_target = (mob_living)to_wrap;
            if (Dm.truthy(Dm.bitand(living_target.mob_biotypes, MOB_SPECIAL)))
            {
                owner.balloon_alert(owner, I18n.T("can't wrap, too strong!"));
                return FALSE;
            }
            if (Dm.truthy(Dm.bitand(living_target.mob_biotypes, MOB_SPIRIT)))
            {
                owner.balloon_alert(owner, I18n.T("can't wrap ghosts!"));
                return FALSE;
            }
            if (isspider(living_target))
            {
                owner.balloon_alert(owner, I18n.T("can't wrap spiders!"));
                return FALSE;
            }
        }
        atom_movable target_movable = (atom_movable)to_wrap;
        if (Dm.truthy(target_movable.anchored))
            return FALSE;

        StartCooldown(wrap_time);
        Waiting.Detach(cocoon(target_movable)); // INVOKE_ASYNC
        return TRUE;
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/wrap.dm:82
    public virtual async DmTask cocoon(atom_movable to_wrap = null)
    {
        if (isliving(to_wrap))
            to_chat(to_wrap, span_userdanger(I18n.T("[] begins to secrete a sticky substance around you.", owner)));
        owner.visible_message(
            span_notice(I18n.T("[] begins to secrete a sticky substance around [].", owner, to_wrap)),
            span_notice(I18n.T("You begin wrapping [] into a cocoon.", to_wrap)));
        if (Dm.truthy(await do_after(owner, wrap_time, target: to_wrap, interaction_key: DOAFTER_SOURCE_SPIDER)))
            await wrap_target(to_wrap);
        else
            owner.balloon_alert(owner, I18n.T("interrupted!"));
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/wrap.dm:94
    public virtual async DmTask wrap_target(atom_movable to_wrap = null)
    {
        obj_structure_spider_cocoon casing = Dm.@new<obj_structure_spider_cocoon>(to_wrap.loc);
        if (isliving(to_wrap))
        {
            mob_living living_wrapped = (mob_living)to_wrap;
            // You get a point every time you consume a living player, even if they've been consumed before.
            // You only get a point for any individual corpse once, so you can't keep breaking it out and eating it again.
            if (ishuman(living_wrapped) && (living_wrapped.stat != DEAD || !HAS_TRAIT(living_wrapped, TRAIT_SPIDER_CONSUMED)))
            {
                datum_action_cooldown_mob_cooldown_lay_eggs_enriched egg_power = Dm.locate<datum_action_cooldown_mob_cooldown_lay_eggs_enriched>(owner.actions);
                if (egg_power != null)
                {
                    egg_power.charges++;
                    await egg_power.build_all_button_icons();
                    owner.visible_message(
                        span_danger(I18n.T("[] sticks a proboscis into [] and sucks a viscous substance out.", owner, living_wrapped)),
                        span_notice(I18n.T("You suck the nutriment out of [], feeding you enough to lay a cluster of enriched eggs.", living_wrapped)));
                }
                ADD_TRAIT(living_wrapped, TRAIT_SPIDER_CONSUMED, TRAIT_GENERIC);
                living_wrapped.investigate_log("has been killed by being wrapped in a cocoon.", INVESTIGATE_DEATHS);
                await living_wrapped.death(); //you just ate them, they're dead.
                log_combat(owner, living_wrapped, "spider cocooned");
            }
            else
                to_chat(owner, span_warning(I18n.T("[] is not edible!", living_wrapped)));
        }

        await to_wrap.forceMove(casing);
        if (isliving(to_wrap) && Dm.truthy(Dm.bitand(((mob_living)to_wrap).mob_biotypes, MOB_HUMANOID)))
            casing.icon_state = (string)pick("cocoon_large1", "cocoon_large2", "cocoon_large3");
        else
            casing.icon_state = (string)pick("cocoon1", "cocoon2", "cocoon3");
    }
}
