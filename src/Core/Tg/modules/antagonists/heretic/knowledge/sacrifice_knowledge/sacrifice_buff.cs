// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_buff.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_knowledge_sacrifice_knowledge_sacrifice_buff;

namespace Anomaly.Core.Tg;

// A buff given to people sacrificed to help them survive.

/// The buff given to people within the shadow realm to assist them in surviving.
// tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_buff.dm:11
public partial class datum_status_effect_unholy_determination : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_buff.dm:19
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        object set_duration = __extra.Length > 0 ? __extra[0] : null;
        if (isnum(set_duration))
            duration = Dm.num(set_duration);
        return await base.on_creation(new_owner, __extra);
    }

    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_buff.dm:24
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        owner.add_traits(Dm.list(TRAIT_COAGULATING, TRAIT_NOCRITDAMAGE, TRAIT_NOSOFTCRIT), TRAIT_STATUS_EFFECT(id));
        if (Dm.num(owner.get_blood_volume()) < BLOOD_VOLUME_OKAY)
            owner.set_blood_volume(BLOOD_VOLUME_OKAY);
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_buff.dm:30
    public override DmTask<object> on_remove()
    {
        owner.remove_traits(Dm.list(TRAIT_COAGULATING, TRAIT_NOCRITDAMAGE, TRAIT_NOSOFTCRIT), TRAIT_STATUS_EFFECT(id));
        return DmTask<object>.FromResult(null);
    }

    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_buff.dm:33
    public override async DmTask<object> tick(object __seconds_between_ticks = null)
    {
        float seconds_between_ticks = Dm.num(__seconds_between_ticks);
        // The amount we heal of each damage type per tick. If we're missing legs we heal better because we can't dodge.
        float healing_amount = (heal_per_second * seconds_between_ticks) + (heal_per_second * (2 - owner.usable_legs));

        // In softcrit you're, strong enough to stay up.
        if (owner.health <= owner.crit_threshold && owner.health >= owner.hardcrit_threshold)
        {
            if (prob(5))
                to_chat(owner, span_hypnophrase(I18n.T(Tx.your_body_feels_like_giving_up_but)));
            healing_amount *= 2;
        }
        // ...But reach hardcrit and you're done. You now die faster.
        if (owner.health < owner.hardcrit_threshold)
        {
            if (prob(5))
                to_chat(owner, span_big(span_hypnophrase(I18n.T(Tx.you_cant_hold_on_for_much_longer))));
            healing_amount *= -0.5f;
        }

        if (owner.health > owner.crit_threshold && prob(4))
        {
            await owner.set_jitter_if_lower(20 * SECONDS);
            await owner.set_dizzy_if_lower(10 * SECONDS);
            await owner.adjust_hallucinations_up_to(6 * SECONDS, 48 * SECONDS);
        }

        if (prob(2))
            playsound(owner, pick(GLOB.creepy_ambience), 50, TRUE);

        await adjust_all_damages(healing_amount, seconds_between_ticks);
        adjust_temperature(seconds_between_ticks);
        await adjust_bleed_wounds(seconds_between_ticks);
        return null;
    }

    /*
     * Heals up all the owner a bit, fire stacks and losebreath included.
     */
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_buff.dm:63
    public virtual async DmTask adjust_all_damages(float amount, float seconds_between_ticks)
    {
        await owner.adjust_fire_stacks(-1);
        owner.losebreath = max(owner.losebreath - (0.5f * seconds_between_ticks), 0);

        float damage_healed = 0;
        damage_healed += Dm.num(await owner.adjust_tox_loss(-amount, updating_health: FALSE, forced: TRUE));
        damage_healed += Dm.num(await owner.adjust_oxy_loss(-amount, updating_health: FALSE));
        damage_healed += Dm.num(await owner.adjust_brute_loss(-amount, updating_health: FALSE));
        damage_healed += Dm.num(await owner.adjust_fire_loss(-amount, updating_health: FALSE));
        if (damage_healed > 0)
            await owner.updatehealth();
    }

    /*
     * Adjust the owner's temperature up or down to standard body temperatures.
     */
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_buff.dm:79
    public virtual void adjust_temperature(float seconds_between_ticks)
    {
        float target_temp = Dm.num(owner.get_body_temp_normal(apply_change: FALSE));
        if (owner.bodytemperature > target_temp)
            owner.adjust_bodytemperature(-50 * TEMPERATURE_DAMAGE_COEFFICIENT * seconds_between_ticks, target_temp);
        else if (owner.bodytemperature < (target_temp + 1))
            owner.adjust_bodytemperature(50 * TEMPERATURE_DAMAGE_COEFFICIENT * seconds_between_ticks, target_temp);

        if (ishuman(owner))
        {
            var human_owner = owner as mob_living_carbon_human;
            if (human_owner.coretemperature > target_temp)
                human_owner.adjust_coretemperature(-50 * TEMPERATURE_DAMAGE_COEFFICIENT * seconds_between_ticks, target_temp);
            else if (human_owner.coretemperature < (target_temp + 1))
                human_owner.adjust_coretemperature(50 * TEMPERATURE_DAMAGE_COEFFICIENT * seconds_between_ticks, 0, target_temp);
        }
    }

    /*
     * Slow and stop any blood loss the owner's experiencing.
     */
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_buff.dm:96
    public virtual async DmTask adjust_bleed_wounds(float seconds_between_ticks)
    {
        owner.adjust_blood_volume(2 * seconds_between_ticks, maximum: BLOOD_VOLUME_NORMAL);
        await owner.coagulant_effect(0.5f * seconds_between_ticks);
    }
}

public static partial class GlobalProcs
{
    /// Torment the target with a frightening hand
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_buff.dm:101
    public static async DmTask fire_curse_hand(mob_living_carbon victim = null, turf forced_turf = null, float? range = null, Type projectile_type = null)
    {
        range ??= 8;
        projectile_type ??= typeof(obj_projectile_curse_hand_hel);
        object grab_dir = turn(victim.dir, Dm.num(pick(-90, 90, 180, 180))); // Not in front, favour behind
        turf spawn_turf = get_ranged_target_turf(victim, grab_dir, range) as turf;
        spawn_turf = forced_turf != null ? forced_turf : spawn_turf;
        if (spawn_turf == null)
            return;
        Dm.@new<obj_effect_temp_visual_dir_setting_curse_grasp_portal>(spawn_turf, victim.dir);
        playsound(spawn_turf, Dm.resource("sound/effects/curse/curse2.ogg"), 80, TRUE, -1);
        obj_projectile hand = Dm.@new(projectile_type, spawn_turf) as obj_projectile;
        await hand.aim_projectile(victim, spawn_turf);
        if (QDELETED(hand)) // safety check if above fails - above has a stack trace if it does fail
            return;
        await hand.fire();
    }
}
