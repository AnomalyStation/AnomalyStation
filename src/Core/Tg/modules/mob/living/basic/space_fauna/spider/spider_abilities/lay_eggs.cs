// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/spider/spider_abilities/lay_eggs.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_space_fauna_spider_spider_abilities_lay_eggs;

namespace Anomaly.Core.Tg;

// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/lay_eggs.dm:1
public partial class datum_action_cooldown_mob_cooldown_lay_eggs : datum_action_cooldown_mob_cooldown
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/lay_eggs.dm:17
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        object dot = await base.Grant(grant_to, __extra);
        if (owner == null)
            return dot;
        RegisterSignals(owner, Dm.list(COMSIG_MOVABLE_MOVED, COMSIG_DO_AFTER_BEGAN, COMSIG_DO_AFTER_ENDED), nameof(update_status_on_signal));
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/lay_eggs.dm:23
    public override async DmTask Remove(mob removed_from = null)
    {
        await base.Remove(removed_from);
        UnregisterSignal(removed_from, Dm.list(COMSIG_MOVABLE_MOVED, COMSIG_DO_AFTER_BEGAN, COMSIG_DO_AFTER_ENDED));
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/lay_eggs.dm:27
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
        obj_structure_spider_eggcluster eggs = Dm.locate<obj_structure_spider_eggcluster>(get_turf(owner));
        if (eggs != null)
        {
            if (Dm.truthy(feedback))
                owner.balloon_alert(owner, I18n.T(Tx.already_eggs_here));
            return FALSE;
        }
        return TRUE;
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/lay_eggs.dm:42
    public override async DmTask<object> Activate(atom target = null)
    {
        owner.balloon_alert_to_viewers(I18n.T(Tx.laying_eggs));
        StartCooldown(360 * SECONDS, 360 * SECONDS);
        if (!Dm.truthy(await do_after(owner, egg_lay_time, target: get_turf(owner), interaction_key: DOAFTER_SOURCE_SPIDER)))
        {
            owner.balloon_alert(owner, I18n.T(Tx.interrupted));
            StartCooldown(0 * SECONDS);
            return null;
        }
        obj_structure_spider_eggcluster eggs = Dm.locate<obj_structure_spider_eggcluster>(get_turf(owner));
        if (eggs != null)
            owner.balloon_alert(owner, I18n.T(Tx.already_eggs_here));
        else
            lay_egg();
        StartCooldown();
        return null;
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/lay_eggs.dm:56
    public virtual object lay_egg()
    {
        obj_effect_mob_spawn_ghost_role_spider new_eggs = Dm.@new(egg_type, get_turf(owner)) as obj_effect_mob_spawn_ghost_role_spider;
        // SET_FACTION_AND_ALLIES_FROM(new_eggs, owner) (__DEFINES/mobfactions.dm:119), inline
        new_eggs.set_faction(owner.get_faction());
        new_eggs.set_allies(LAZYLISTDUPLICATE(owner.allies));
        datum_action_cooldown_mob_cooldown_set_spider_directive spider_directive = Dm.locate<datum_action_cooldown_mob_cooldown_set_spider_directive>(owner.actions);
        if (spider_directive != null)
            new_eggs.directive = spider_directive.current_directive;
        return null;
    }
}

// tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/lay_eggs.dm:70
public partial class datum_action_cooldown_mob_cooldown_lay_eggs_enriched : datum_action_cooldown_mob_cooldown_lay_eggs
{
    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/lay_eggs.dm:79
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        feedback ??= FALSE;
        object dot = await base.IsAvailable(feedback);
        if (!Dm.truthy(dot))
            return FALSE;
        if (charges <= 0)
        {
            if (Dm.truthy(feedback))
                owner.balloon_alert(owner, I18n.T(Tx.must_feed_first));
            return FALSE;
        }
        return TRUE;
    }

    // tg: code/modules/mob/living/basic/space_fauna/spider/spider_abilities/lay_eggs.dm:89
    public override object lay_egg()
    {
        charges--;
        return base.lay_egg();
    }
}
