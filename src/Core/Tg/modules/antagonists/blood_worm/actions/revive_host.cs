// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/actions/revive_host.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blood_worm_actions_revive_host;

namespace Anomaly.Core.Tg;

// The whole file: the host action that restarts a dead host's blood circulation (three jolts, then a revive).

// tg: code/modules/antagonists/blood_worm/actions/revive_host.dm:1
public partial class datum_action_cooldown_mob_cooldown_blood_worm_revive : datum_action_cooldown_mob_cooldown_blood_worm
{
    // tg: code/modules/antagonists/blood_worm/actions/revive_host.dm:14
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        object dot = await base.Grant(grant_to, __extra);
        mob_living_basic_blood_worm worm = target as mob_living_basic_blood_worm;
        mob_living_carbon_human host = worm.host;
        RegisterSignals(host, Dm.list(COMSIG_MOB_STATCHANGE, COMSIG_LIVING_HEALTH_UPDATE), nameof(update_status_on_signal));
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/actions/revive_host.dm:22
    public override async DmTask Remove(mob remove_from = null)
    {
        mob_living_basic_blood_worm worm = target as mob_living_basic_blood_worm;
        if (worm?.host != null) // DEVIATION(DV1498): the worm's own QDELETING clears the target before its Destroy removes the actions
            UnregisterSignal(worm.host, Dm.list(COMSIG_MOB_STATCHANGE, COMSIG_LIVING_HEALTH_UPDATE));
        await base.Remove(remove_from);
    }

    // tg: code/modules/antagonists/blood_worm/actions/revive_host.dm:30
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (!ishuman(owner) && !(owner is mob_living_basic_blood_worm))
            return FALSE;
        mob_living_basic_blood_worm worm = target as mob_living_basic_blood_worm;
        mob_living_carbon_human host = worm.host;
        if (!run_checks(worm, host, feedback))
            return FALSE;
        return await base.IsAvailable(feedback);
    }

    // The argument shadows the action's own target, as in tg: the click target of a click-less action is the worm.
    // tg: code/modules/antagonists/blood_worm/actions/revive_host.dm:41
    public override async DmTask<object> Activate(atom target = null)
    {
        mob_living_basic_blood_worm worm = target as mob_living_basic_blood_worm;
        mob_living_carbon_human host = worm.host;

        to_chat(owner, span_notice(I18n.T(Tx.you_begin_restarting_s_blood_circulation, host)));

        for (int i = 1; i <= 3; i++)
        {
            if (!Dm.truthy(await do_after(owner, 2 * SECONDS, host, Dm.bitor(Dm.bitor(IGNORE_INCAPACITATED, IGNORE_USER_LOC_CHANGE), IGNORE_TARGET_LOC_CHANGE), extra_checks: Dm.@new<datum_callback>(this, nameof(run_checks), worm, host))))
                return FALSE;

            REMOVE_TRAIT(worm, TRAIT_DEAF, BLOOD_WORM_HOST_TRAIT);
            playsound(host, Dm.resource("sound/effects/singlebeat.ogg"), 50, TRUE, ignore_walls: FALSE);
            ADD_TRAIT(worm, TRAIT_DEAF, BLOOD_WORM_HOST_TRAIT);

            object original_transform = host.transform;
            animate(host, Dm.named("transform", Dm.@new<matrix>(host.transform).Translate(0, 3)), Dm.named("time", 0.2f * SECONDS), Dm.named("easing", Dm.bitor(CUBIC_EASING, EASE_OUT)), Dm.named("flags", ANIMATION_PARALLEL));
            animate(Dm.named("transform", original_transform), Dm.named("time", 0.2f * SECONDS), Dm.named("easing", Dm.bitor(CUBIC_EASING, EASE_IN)), Dm.named("flags", ANIMATION_PARALLEL));

            host.visible_message(
                message: span_danger(I18n.T(Tx.shake_violently, host, host.p_s())),
                ignored_mobs: owner);
        }

        if (!Dm.truthy(await host.revive()))
        {
            host.balloon_alert(owner, I18n.T(Tx.revival_failed));
            return FALSE;
        }

        host.visible_message(
            message: span_danger(I18n.T(Tx.rise_from_the_dead, host, host.p_s())),
            ignored_mobs: owner);

        to_chat(owner, span_green(I18n.T(Tx.you_successfully_revive, host)));

        return await base.Activate(target);
    }

    // tg: code/modules/antagonists/blood_worm/actions/revive_host.dm:76
    public virtual bool run_checks(mob_living_basic_blood_worm worm = null, mob_living_carbon_human host = null, object feedback = null)
    {
        if (worm.host == null)
            return false;
        if (host.stat != DEAD)
        {
            if (Dm.truthy(feedback))
                host.balloon_alert(owner, I18n.T(Tx.not_dead));
            return false;
        }
        if (HAS_TRAIT(host, TRAIT_HUSK))
        {
            if (Dm.truthy(feedback))
                host.balloon_alert(owner, I18n.T(Tx.husked));
            return false;
        }
        if (!Dm.truthy(host.get_organ_slot(ORGAN_SLOT_BRAIN)))
        {
            if (Dm.truthy(feedback))
                host.balloon_alert(owner, I18n.T(Tx.no_brain));
            return false;
        }
        if (Dm.num(host.get_organ_loss(ORGAN_SLOT_BRAIN)) >= BRAIN_DAMAGE_DEATH && !HAS_TRAIT(host, TRAIT_BRAIN_DAMAGE_NODEATH))
        {
            if (Dm.truthy(feedback))
                host.balloon_alert(owner, I18n.T(Tx.brain_too_damaged));
            return false;
        }
        if (Dm.num(host.health) <= Dm.num(host.dead_threshold))
        {
            if (Dm.truthy(feedback))
                host.balloon_alert(owner, I18n.T(Tx.body_too_damaged));
            return false;
        }
        if (!Dm.truthy(host.can_be_revived())) // Fallback, ideally caught by earlier, more descriptive checks.
        {
            if (Dm.truthy(feedback))
                host.balloon_alert(owner, I18n.T(Tx.unable_to_revive));
            return false;
        }
        return true;
    }
}
