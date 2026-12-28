// Translated from tgstation (snapshot 1d99bd7f): code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mining_equipment_kinetic_crusher_trophies_megafauna;

namespace Anomaly.Core.Tg;

// The whole file. The var blocks are generated.

/*!
 * Contains crusher trophies you can obtain from megafauna
 */

//blood-drunk hunter
// tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:6
public partial class obj_item_crusher_trophy_miner_eye : obj_item_crusher_trophy
{
    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:13
    public override string effect_desc()
    {
        return I18n.T(Tx.mark_detonation_to_grant_stun_immunity_a);
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:16
    public override async DmTask<object> on_mark_detonation(mob_living target = null, mob_living user = null, obj_item_kinetic_crusher pkc = null)
    {
        object dot = await base.on_mark_detonation(target, user, pkc);
        await user.apply_status_effect(typeof(datum_status_effect_blooddrunk));
        return dot;
    }
}

//ash drake
// tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:21
public partial class obj_item_crusher_trophy_tail_spike : obj_item_crusher_trophy
{
    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:27
    public override string effect_desc()
    {
        return I18n.T(Tx.mark_detonation_to_do_damage_to_nearby, bonus_value);
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:30
    public override async DmTask<object> on_mark_detonation(mob_living target = null, mob_living user = null, obj_item_kinetic_crusher pkc = null)
    {
        object dot = await base.on_mark_detonation(target, user, pkc);
        foreach (mob_living living_target in Dm.each<mob_living>(oview(2, user)))
        {
            if (Dm.truthy(user.faction_check_atom(living_target)) || living_target.stat == DEAD)
                continue;
            playsound(living_target, Dm.resource("sound/effects/magic/fireball.ogg"), 20, TRUE);
            Dm.@new<obj_effect_temp_visual_fire>(living_target.loc);
            _addtimer(Dm.@new<datum_callback>(this, nameof(pushback), living_target, user), 1, file: "code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm", line: 37); //no free backstabs, we push AFTER module stuff is done
            await living_target.adjust_fire_loss(bonus_value, forced: TRUE);
        }
        return dot;
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:40
    public virtual async DmTask pushback(mob_living target = null, mob_living user = null)
    {
        if (!QDELETED(target) && !QDELETED(user) && (!Dm.truthy(target.anchored) || ismegafauna(target)) && target.move_resist < INFINITY //megafauna will always be pushed
            && !LocomotionSeam.PushAway(target, user)) // DEVIATION(DV2013)
            await step(target, get_dir(user, target));
    }
}

//bubblegum
// tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:45
public partial class obj_item_crusher_trophy_demon_claws : obj_item_crusher_trophy
{
    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:53  var/static/list/damage_heal_order
    public static DmList damage_heal_order => TgState.Current.obj_item_crusher_trophy_demon_claws__damage_heal_order ??= Dm.list(BRUTE, BURN, OXY);

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:55
    public override string effect_desc()
    {
        return I18n.T(Tx.melee_hits_to_do_more_damage_and, bonus_value * 0.2f, bonus_value * 0.1f);
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:58
    public override async DmTask<object> add_to(obj_item_kinetic_crusher crusher = null, mob_living user = null)
    {
        object dot = await base.add_to(crusher, user);
        if (!Dm.truthy(dot))
            return dot;
        crusher.force_wielded = Dm.num(crusher.force_wielded) + bonus_value * 0.2f;
        crusher.detonation_damage += bonus_value * 0.8f;
        crusher.update_wielding();
        return dot;
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:66
    public override async DmTask<object> remove_from(obj_item_kinetic_crusher crusher = null, mob_living user = null)
    {
        object dot = await base.remove_from(crusher, user);
        if (!Dm.truthy(dot))
            return dot;
        crusher.force_wielded = Dm.num(crusher.force_wielded) - bonus_value * 0.2f;
        crusher.detonation_damage -= bonus_value * 0.8f;
        crusher.update_wielding();
        return dot;
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:74
    public override async DmTask on_melee_hit(mob_living target = null, mob_living user = null)
    {
        await user.heal_ordered_damage(bonus_value * 0.1f, damage_heal_order);
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:77
    public override async DmTask<object> on_mark_detonation(mob_living target = null, mob_living user = null, obj_item_kinetic_crusher pkc = null)
    {
        object dot = await base.on_mark_detonation(target, user, pkc);
        await user.heal_ordered_damage(bonus_value * 0.4f, damage_heal_order);
        return dot;
    }
}

// Colossus, allows user to fire shots during click CD
// tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:82
public partial class obj_item_crusher_trophy_blaster_tubes : obj_item_crusher_trophy
{
    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:91
    public override string effect_desc()
    {
        return I18n.T(Tx.destabilizer_shots_to_be_fire_able_freel);
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:94
    public override async DmTask<object> add_to(obj_item_kinetic_crusher crusher = null, mob_living user = null)
    {
        object dot = await base.add_to(crusher, user);
        if (!Dm.truthy(dot))
            return dot;
        RegisterSignal(crusher, COMSIG_ITEM_EQUIPPED, nameof(on_crusher_equipped));
        RegisterSignal(crusher, COMSIG_ITEM_DROPPED, nameof(on_crusher_dropped));
        if (Dm.eq(user.get_slot_by_item(crusher), ITEM_SLOT_HANDS))
            RegisterSignal(user, COMSIG_MOB_CLICKON, nameof(try_crusher_fire));
        return dot;
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:103
    public override async DmTask<object> remove_from(obj_item_kinetic_crusher crusher = null, mob_living user = null)
    {
        object dot = await base.remove_from(crusher, user);
        UnregisterSignal(crusher, Dm.list(COMSIG_ITEM_EQUIPPED, COMSIG_ITEM_DROPPED));
        if (ismob(crusher.loc))
            UnregisterSignal(crusher.loc, COMSIG_MOB_CLICKON);
        return dot;
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:109
    [SignalHandler]
    public virtual void on_crusher_equipped(obj_item_kinetic_crusher source = null, mob user = null, object slot = null)
    {
        if (Dm.eq(slot, ITEM_SLOT_HANDS) && isliving(user))
            RegisterSignal(user, COMSIG_MOB_CLICKON, nameof(try_crusher_fire));
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:115
    [SignalHandler]
    public virtual void on_crusher_dropped(obj_item_kinetic_crusher source = null, mob user = null)
    {
        UnregisterSignal(user, COMSIG_MOB_CLICKON);
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:119
    [SignalHandler]
    public virtual void try_crusher_fire(mob_living user = null, atom target = null, DmList modifiers = null)
    {
        // Only trigger on normal RMB when on cooldown
        if (Dm.num(user.next_move) < world.time || !Dm.truthy(LAZYACCESS(modifiers, RIGHT_CLICK)) || Dm.truthy(LAZYACCESS(modifiers, SHIFT_CLICK)) || Dm.truthy(LAZYACCESS(modifiers, CTRL_CLICK)) || Dm.truthy(LAZYACCESS(modifiers, ALT_CLICK)))
            return;

        if (Dm.truthy(INCAPACITATED_IGNORING(user, INCAPABLE_STASIS)) || HAS_TRAIT(user, TRAIT_HANDS_BLOCKED) || Dm.truthy(user.throw_mode) || (!Dm.truthy(LAZYACCESS(modifiers, "catcher")) && Dm.truthy(target.IsObscured())))
            return;

        obj_item_kinetic_crusher crusher = loc as obj_item_kinetic_crusher;
        if (crusher is obj_item_kinetic_crusher && user.get_active_held_item() == crusher) // istype() just in case, crusher handles wielding/CD in its secondary interact on its own
            Waiting.NoSleep(crusher.interact_with_atom_secondary(target, user, modifiers)); // Standard shot recharge delay is 1.5 seconds (swing + shot CDs would be 1.6) so its fine to not have a penalty
    }
}

//hierophant
// tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:133
public partial class obj_item_crusher_trophy_vortex_talisman : obj_item_crusher_trophy
{
    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:140
    public override string effect_desc()
    {
        return I18n.T(Tx.mark_detonation_to_create_a_homing_hiero);
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:143
    public override async DmTask<object> on_mark_detonation(mob_living target = null, mob_living user = null, obj_item_kinetic_crusher pkc = null)
    {
        object dot = await base.on_mark_detonation(target, user, pkc);
        if (isliving(target))
        {
            obj_effect_temp_visual_hierophant_chaser chaser = Dm.@new<obj_effect_temp_visual_hierophant_chaser>(get_turf(user), user, target, 3, TRUE);
            chaser.monster_damage_boost = FALSE; // Weaker cuz no cooldown
            chaser.damage = 20;
            log_combat(user, target, "fired a chaser at", this);
        }
        return dot;
    }
}

// Demonic frost miner
// tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:153
public partial class obj_item_crusher_trophy_ice_block_talisman : obj_item_crusher_trophy
{
    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:160
    public override string effect_desc()
    {
        return I18n.T(Tx.mark_detonation_to_freeze_a_creature_in);
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:163
    public override async DmTask<object> on_mark_detonation(mob_living target = null, mob_living user = null, obj_item_kinetic_crusher pkc = null)
    {
        object dot = await base.on_mark_detonation(target, user, pkc);
        await target.apply_status_effect(typeof(datum_status_effect_ice_block_talisman));
        return dot;
    }
}

// Wendigo
// tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:168
public partial class obj_item_crusher_trophy_wendigo_horn : obj_item_crusher_trophy
{
    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:174
    public override string effect_desc()
    {
        return I18n.T(Tx.melee_hits_to_inflict_twice_as_much);
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:177
    public override async DmTask<object> add_to(obj_item_kinetic_crusher crusher = null, mob_living user = null)
    {
        object dot = await base.add_to(crusher, user);
        if (!Dm.truthy(dot))
            return dot;
        crusher.force_wielded = Dm.num(crusher.force_wielded) + 20;
        crusher.update_wielding();
        return dot;
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:184
    public override async DmTask<object> remove_from(obj_item_kinetic_crusher crusher = null, mob_living user = null)
    {
        object dot = await base.remove_from(crusher, user);
        if (!Dm.truthy(dot))
            return dot;
        crusher.force_wielded = Dm.num(crusher.force_wielded) - 20;
        crusher.update_wielding();
        return dot;
    }
}

// Goliath Broodmother
// tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:192
public partial class obj_item_crusher_trophy_broodmother_tongue : obj_item_crusher_trophy
{
    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:203
    public override string effect_desc()
    {
        return I18n.T(Tx.mark_detonation_to_have_a_chance_to, bonus_value);
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:206
    public override async DmTask<object> on_mark_detonation(mob_living target = null, mob_living user = null, obj_item_kinetic_crusher pkc = null)
    {
        object dot = await base.on_mark_detonation(target, user, pkc);
        if (prob(bonus_value) && target.stat != DEAD)
            Dm.@new<obj_effect_goliath_tentacle_broodmother_patch>(get_turf(target), user);
        return dot;
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:211
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        if (!isliving(user))
            return null;
        mob_living living_user = user as mob_living;
        if (Dm.num(use_time) > world.time)
        {
            to_chat(living_user, I18n.T(Tx.the_tongue_looks_dried_out_youll_need));
            return null;
        }
        else if (HAS_TRAIT(living_user, TRAIT_LAVA_IMMUNE))
        {
            to_chat(living_user, I18n.T(Tx.you_stare_at_the_tongue_you_dont));
            return null;
        }
        ADD_TRAIT(living_user, TRAIT_LAVA_IMMUNE, type);
        to_chat(living_user, I18n.T(Tx.you_squeeze_the_tongue_and_some_translus));
        _addtimer(TRAIT_CALLBACK_REMOVE(user, TRAIT_LAVA_IMMUNE, type), 10 * SECONDS, file: "code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm", line: 224);
        use_time = world.time + 60 * SECONDS;
        await DmTask.CompletedTask;
        return null;
    }
}

// Legionnaire
// tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:227
public partial class obj_item_crusher_trophy_legionnaire_spine : obj_item_crusher_trophy
{
    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:238
    public override string effect_desc()
    {
        return I18n.T(Tx.mark_detonation_to_have_a_chance_to_2, bonus_value);
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:241
    public override async DmTask<object> on_mark_detonation(mob_living target = null, mob_living user = null, obj_item_kinetic_crusher pkc = null)
    {
        object dot = await base.on_mark_detonation(target, user, pkc);
        if (!prob(bonus_value) || target.stat == DEAD)
            return dot;
        mob_living_basic_mining_legion_brood minion = Dm.@new<mob_living_basic_mining_legion_brood>(user.loc);
        minion.assign_creator(user);
        (minion.ai_controller as datum_ai_controller).set_blackboard_key(BB_CURRENT_TARGET, target);
        return dot;
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:249
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        if (!isliving(user))
            return null;
        mob_living LivingUser = user as mob_living;
        if (Dm.num(next_use_time) > world.time)
        {
            LivingUser.visible_message(span_warning(I18n.T(Tx.shakes_the_but_nothing_happens, LivingUser, this)));
            to_chat(LivingUser, I18n.T(Tx.you_need_to_wait_longer_to_use));
            return null;
        }
        LivingUser.visible_message(span_boldwarning(I18n.T(Tx.shakes_the_and_summons_a_legion_skull, LivingUser, this)));

        mob_living_basic_mining_legion_brood minion = Dm.@new<mob_living_basic_mining_legion_brood>(LivingUser.loc);
        minion.assign_creator(LivingUser);
        next_use_time = world.time + 4 * SECONDS;
        await DmTask.CompletedTask;
        return null;
    }
}

//The Thing
// tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:264
public partial class obj_item_crusher_trophy_flesh_glob : obj_item_crusher_trophy
{
    /// the order in which we heal damage
    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:273  var/static/list/damage_heal_order
    public static DmList damage_heal_order => TgState.Current.obj_item_crusher_trophy_flesh_glob__damage_heal_order ??= Dm.list(BRUTE, BURN, OXY, TOX);

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:275
    public override string effect_desc()
    {
        return I18n.T(Tx.melee_hits_heal_you_for_and_for, bonus_value * 0.2f, bonus_value * 0.5f);
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:278
    public override async DmTask on_melee_hit(mob_living target = null, mob_living user = null)
    {
        await user.heal_ordered_damage(bonus_value * 0.2f, damage_heal_order);
    }

    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:281
    public override async DmTask<object> on_mark_detonation(mob_living target = null, mob_living user = null, obj_item_kinetic_crusher pkc = null)
    {
        object dot = await base.on_mark_detonation(target, user, pkc);
        await user.heal_ordered_damage(bonus_value * 0.5f, damage_heal_order);
        return dot;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/mining/equipment/kinetic_crusher/trophies_megafauna.dm:53, :273 (var/static, rules 10.6)
    internal DmList obj_item_crusher_trophy_demon_claws__damage_heal_order;
    internal DmList obj_item_crusher_trophy_flesh_glob__damage_heal_order;
}
