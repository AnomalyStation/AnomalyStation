// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/furious_steel.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// Furious Steel: summons orbiting silver blades that block attacks and can be fired at a target one by one. The haunted variants
// (the cult's cursed steel) are data only.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_furious_steel;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/furious_steel.dm:1
public partial class datum_action_cooldown_spell_pointed_projectile_furious_steel : datum_action_cooldown_spell_pointed_projectile
{
    // tg: code/modules/antagonists/heretic/magic/furious_steel.dm:29
    public override async DmTask<object> InterceptClickOn(mob_living clicker = null, object @params = null, atom target = null)
    {
        // Let the caster prioritize using items like guns over blade casts
        if (Dm.truthy(clicker.get_active_held_item()))
            return FALSE;
        // Let the caster prioritize melee attacks like punches and shoves over blade casts
        // DEVIATION(DV2040): nobody punches a floor, and what is over or under a hole is not near for being on the next tile (tg: get_dist(clicker, target) <= 1)
        if (target is not turf_open && Reach.IsNear(clicker, target))
            return FALSE;

        return await base.InterceptClickOn(clicker, @params, target);
    }

    // tg: code/modules/antagonists/heretic/magic/furious_steel.dm:37
    public override async DmTask<object> on_activation(mob on_who = null)
    {
        object dot = await base.on_activation(on_who);
        if (!Dm.truthy(dot))
            return dot;

        if (on_who is not mob_living living_user)
            return dot;
        // Delete existing
        if (blade_effect != null)
        {
            stack_trace(Dm.text("[] had an existing blade effect in on_activation. This might be an exploit, and should be investigated.", type), "code/modules/antagonists/heretic/magic/furious_steel.dm", 52);
            UnregisterSignal(blade_effect, COMSIG_QDELETING);
            UnregisterSignal(blade_effect, COMSIG_BLADE_BARRIER_TRIGGERED);
            QDEL_NULL(ref blade_effect);
        }

        blade_effect = await living_user.apply_status_effect(typeof(datum_status_effect_protective_blades), null, projectile_amount, 25, 0.66f * SECONDS, projectile_effect) as datum_status_effect_protective_blades;
        RegisterSignal(blade_effect, COMSIG_QDELETING, nameof(on_status_effect_deleted));
        RegisterSignal(blade_effect, COMSIG_BLADE_BARRIER_TRIGGERED, nameof(on_status_effect_triggered));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/furious_steel.dm:55
    public override async DmTask<object> on_deactivation(mob on_who = null, float? refund_cooldown = null)
    {
        object dot = await base.on_deactivation(on_who, refund_cooldown);
        if (blade_effect != null)
        {
            UnregisterSignal(blade_effect, COMSIG_QDELETING);
            UnregisterSignal(blade_effect, COMSIG_BLADE_BARRIER_TRIGGERED);
            QDEL_NULL(ref blade_effect);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/furious_steel.dm:62
    public override async DmTask<object> before_cast(atom cast_on = null)
    {
        if (blade_effect == null || !Dm.truthy(current_amount))
        {
            await unset_click_ability(owner, refund_cooldown: FALSE);
            return SPELL_CANCEL_CAST;
        }

        return Dm.bitor(await base.before_cast(cast_on), SPELL_NO_IMMEDIATE_COOLDOWN); // all CD handling will be done by the status effect being deleted
    }

    // tg: code/modules/antagonists/heretic/magic/furious_steel.dm:69
    public override async DmTask<object> fire_projectile(atom target = null)
    {
        object dot = await base.fire_projectile(target);
        qdel(blade_effect.blades[1]);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/furious_steel.dm:73
    public override async DmTask ready_projectile(obj_projectile to_launch = null, atom target = null, mob user = null, object iteration = null)
    {
        await base.ready_projectile(to_launch, target, user, iteration);
        to_launch.def_zone = Dm.str(check_zone(user.zone_selected));
    }

    /// If our blade status effect is deleted, clear our refs and deactivate
    // tg: code/modules/antagonists/heretic/magic/furious_steel.dm:77
    [SignalHandler]
    public virtual void on_status_effect_deleted(datum_status_effect_protective_blades source = null, object force = null)
    {
        blade_effect = null;
        float blades_remaining = Dm.num(current_amount);
        // Which scales the cooldown according to projectiles remaining
        Waiting.NoSleep(unset_click_ability(owner, refund_cooldown: FALSE));
        // Snowflake because it does not handle cooldown if we used every projectile
        if (blades_remaining <= 0)
            StartCooldown();
    }

    /// Reduce our projectile amount when our blade status effect is triggered
    // tg: code/modules/antagonists/heretic/magic/furious_steel.dm:87
    [SignalHandler]
    public virtual void on_status_effect_triggered(datum_status_effect_protective_blades source = null, atom target = null)
    {
        if (blade_effect == source)
            current_amount -= 1;
    }
}

// tg: code/modules/antagonists/heretic/magic/furious_steel.dm:100
public partial class obj_projectile_floating_blade : obj_projectile
{
    // tg: code/modules/antagonists/heretic/magic/furious_steel.dm:113
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        add_filter("dio_knife", 2, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", outline_color), Dm.kv("size", 1)));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/furious_steel.dm:117
    public override async DmTask<object> prehit_pierce(atom hit = null)
    {
        if (isliving(hit) && isliving(firer))
        {
            var caster = (mob_living)firer;
            var victim = (mob_living)hit;
            if (caster == victim)
                return PROJECTILE_PIERCE_PHASE;

            if (caster.mind != null)
            {
                var monster = victim.mind?.has_antag_datum(typeof(datum_antagonist_heretic_monster)) as datum_antagonist_heretic_monster;
                if (monster?.master == caster.mind)
                    return PROJECTILE_PIERCE_PHASE;
            }

            if (Dm.truthy(victim.can_block_magic(MAGIC_RESISTANCE)))
            {
                visible_message(span_warning(I18n.T(Tx.drops_to_the_ground_and_melts_on, this, victim)));
                return PROJECTILE_DELETE_WITHOUT_HITTING;
            }
        }

        return await base.prehit_pierce(hit);
    }
}
