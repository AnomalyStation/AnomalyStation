// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/actions/inject_blood.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blood_worm_actions_inject_blood;

namespace Anomaly.Core.Tg;

// The whole file: the host action that pays the worm's health for a twenty-second healing effect on its host (damage, wounds, organs and
// traumas), the effect itself, and its alert. The var blocks and the three sizes are generated.

// tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:3
public partial class datum_action_cooldown_mob_cooldown_blood_worm_inject : datum_action_cooldown_mob_cooldown_blood_worm
{
    // tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:21
    [DmParams("Target", "original")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        RegisterSignal(target, COMSIG_LIVING_HEALTH_UPDATE, nameof(update_status_on_signal));
    }

    // tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:25
    public override object Destroy(float? force = null)
    {
        UnregisterSignal(target, COMSIG_LIVING_HEALTH_UPDATE);
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:29
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (!ishuman(owner) && !(owner is mob_living_basic_blood_worm))
            return FALSE;

        mob_living_basic_blood_worm worm = target as mob_living_basic_blood_worm;

        if (worm.get_worm_health() - health_cost < minimum_health)
        {
            if (Dm.truthy(feedback))
                owner.balloon_alert(owner, I18n.T(Tx.out_of_blood));
            return FALSE;
        }

        return await base.IsAvailable(feedback);
    }

    // The argument shadows the action's own target, as in tg: a click-less action is activated with the worm as its target.
    // tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:42
    public override async DmTask<object> Activate(atom target = null)
    {
        mob_living_basic_blood_worm worm = this.target as mob_living_basic_blood_worm;
        mob_living_carbon_human host = worm.host;

        await host.apply_status_effect(status_effect_type, worm);

        host.visible_message(
            message: span_danger(I18n.T(Tx.s_wounds_start_healing_unnaturally_quick, host)),
            ignored_mobs: owner);

        to_chat(owner, span_notice(I18n.T(Tx.you_inject_blood_into_the_damaged_tissue)));

        worm.adjust_worm_health(-health_cost);

        return await base.Activate(target);
    }
}

// tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:60
public partial class datum_status_effect_blood_worm_transfuse : datum_status_effect
{
    // tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:82
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        mob_living_basic_blood_worm new_worm = Dm.arg(__extra, 0) as mob_living_basic_blood_worm;
        object dot = await base.on_creation(new_owner, __extra);
        if (!Dm.truthy(dot))
            return dot;

        attach_to_worm(new_worm);
        last_tick_time = world.time;
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:90
    public override object Destroy(float? force = null)
    {
        detach_from_worm();
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:94
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        bool need_mob_update = false;

        need_mob_update |= await heal_damage(seconds_between_ticks);
        need_mob_update |= await heal_wounds(seconds_between_ticks);
        need_mob_update |= await heal_organs(seconds_between_ticks);
        heal_traumas(seconds_between_ticks);

        if (need_mob_update)
            await owner.updatehealth();

        last_tick_time = world.time;
        return null;
    }

    // tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:106
    public override void update_shown_duration()
    {
        base.update_shown_duration();

        if (worm_alert != null && linked_alert != null)
            worm_alert.maptext = linked_alert.maptext;
    }

    // tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:113
    public virtual async DmTask<bool> heal_damage(object seconds_between_ticks = null)
    {
        bool dot = false;
        float healing_left = damage_regen_rate * Dm.num(seconds_between_ticks);

        if (Dm.num(owner.get_brute_loss()) > 0 && healing_left > 0)
        {
            float amount_healed = Math.Max(0, Dm.num(await owner.adjust_brute_loss(-healing_left, updating_health: 0)));
            healing_left -= amount_healed;
            dot |= amount_healed != 0;
        }

        if (Dm.num(owner.get_fire_loss()) > 0 && healing_left > 0)
        {
            float amount_healed = Math.Max(0, Dm.num(await owner.adjust_fire_loss(-healing_left, updating_health: 0)));
            healing_left -= amount_healed;
            dot |= amount_healed != 0;
        }

        if (Dm.num(owner.get_tox_loss()) > 0 && healing_left > 0)
        {
            float amount_healed = Math.Max(0, Dm.num(await owner.adjust_tox_loss(-healing_left, forced: 1, updating_health: 0)));
            healing_left -= amount_healed;
            dot |= amount_healed != 0;
        }
        return dot;
    }

    // I tried to set this up reasonably with SPT_PROB(), but it was too inconsistent, especially for wounds with high severity.
    // So I switched to an accumulation system instead. This way, the blood worm gets a consistent return on their health investment.
    // tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:134
    public virtual async DmTask<bool> heal_wounds(object seconds_between_ticks = null)
    {
        mob_living_carbon_human host = owner as mob_living_carbon_human;
        bool dot = false;

        if (Dm.num(length(host.all_wounds)) > 0)
            wound_regen_accumulation += wound_regen_rate * Dm.num(seconds_between_ticks);
        else
        {
            wound_regen_accumulation = 0;
            return dot;
        }

        while (wound_regen_accumulation >= 1 && Dm.num(length(host.all_wounds)) > 0)
        {
            DmList candidates = Dm.list();

            foreach (datum_wound wound in Dm.each_cast<datum_wound>(host.all_wounds))
            {
                if (wound_regen_accumulation >= REQUIRED_ACCUMULATION(wound))
                    Dm.append(candidates, wound);
            }

            if (Dm.num(length(candidates)) == 0)
                return dot;

            datum_wound wound_to_heal = _pick_list(candidates) as datum_wound;
            wound_regen_accumulation = Math.Max(0, wound_regen_accumulation - REQUIRED_ACCUMULATION(wound_to_heal));
            await wound_to_heal.remove_wound();
            dot = true;
        }
        return dot;
    }

    /// <summary>tg's REQUIRED_ACCUMULATION(wound): how much accumulated healing a wound of this severity costs.</summary>
    private static float REQUIRED_ACCUMULATION(datum_wound wound) => 1 + (Dm.num(wound.severity) - 1) * 0.3f;

    // tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:158
    public virtual async DmTask<bool> heal_organs(object seconds_between_ticks = null)
    {
        mob_living_carbon_human host = owner as mob_living_carbon_human;
        bool dot = false;

        foreach (obj_item_organ organ in Dm.each_cast<obj_item_organ>(host.organs))
        {
            // I thought about making this require ORGAN_ORGANIC, but changelings can heal robotic organs, so why not blood worms?
            // In addition, none of the other blood worm code gives a shit about targets being organic, so this is more consistent.
            dot |= Dm.truthy(await organ.apply_organ_damage(-organ_regen_rate * Dm.num(seconds_between_ticks)));
        }
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:166
    public virtual void heal_traumas(object seconds_between_ticks = null)
    {
        mob_living_carbon_human host = owner as mob_living_carbon_human;

        if (Dm.truthy(host.has_trauma_type(resilience: TRAUMA_RESILIENCE_SURGERY)))
            trauma_regen_accumulation += trauma_regen_rate * Dm.num(seconds_between_ticks);
        else
        {
            trauma_regen_accumulation = 0;
            return;
        }

        while (trauma_regen_accumulation >= 1 && Dm.truthy(host.has_trauma_type(resilience: TRAUMA_RESILIENCE_SURGERY)))
        {
            host.cure_trauma_type(resilience: TRAUMA_RESILIENCE_SURGERY);
            trauma_regen_accumulation = Math.Max(0, trauma_regen_accumulation - 1);
        }
    }

    // tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:179
    public virtual void attach_to_worm(mob_living_basic_blood_worm new_worm = null)
    {
        worm = new_worm;

        if (worm == null || alert_type == null)
            return;

        RegisterSignal(worm, COMSIG_QDELETING, nameof(detach_from_worm));

        worm_alert = worm.throw_alert(id, alert_type) as atom_movable_screen_alert_status_effect;
        worm_alert.attached_effect = this;
        update_shown_duration();
    }

    // tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:190
    [SignalHandler]
    public virtual void detach_from_worm(datum source = null, object force = null)
    {
        UnregisterSignal(worm, COMSIG_QDELETING);

        worm_alert = null;
        worm.clear_alert(id);

        worm = null;
    }
}

// tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:202
public partial class atom_movable_screen_alert_status_effect_blood_worm_transfuse : atom_movable_screen_alert_status_effect
{
    // tg: code/modules/antagonists/blood_worm/actions/inject_blood.dm:208
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Dm.append(underlays, mutable_appearance(Dm.resource("icons/mob/actions/backgrounds.dmi"), "bg_demon", layer: layer, offset_spokesman: this, plane: plane));
        return dot;
    }
}
