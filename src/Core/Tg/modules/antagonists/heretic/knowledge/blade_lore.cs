// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/blade_lore.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The Path of Blades: the starting knowledge whose grasp stabs from behind and locks a marked victim in its area, the Stance of the
// Torn Champion, the blade upgrade that strikes with both hands, Furious Steel's and Wolves Among Sheep's knowledge and the Maelstrom
// of Silver. The column and the armour knowledge are data only and live from the generated block (the spells, the blades and the
// arena are in their own files).
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_knowledge_blade_lore;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:50
public partial class datum_heretic_knowledge_limited_amount_starting_base_blade : datum_heretic_knowledge_limited_amount_starting
{
    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:70
    public override object on_mansus_grasp(mob_living source = null, mob_living target = null)
    {
        object dot = base.on_mansus_grasp(source, target);

        if (!Dm.truthy(check_behind(source, target)))
            return dot;

        // We're officially behind them, apply effects
        Waiting.NoSleep(backstab(source, target));
        return dot;
    }

    /// The blow from behind that the grasp and an infused blade both deliver.
    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:76 (the body of on_mansus_grasp, shared with the infused blade)
    public virtual async DmTask backstab(mob_living source = null, mob_living target = null)
    {
        await target.AdjustParalyzed(1.5f * SECONDS);
        await target.apply_damage(10, BRUTE, wound_bonus: CANT_WOUND);
        target.balloon_alert(source, I18n.T(Tx.backstab));
        playsound(target, "sound/items/weapons/guillotine.ogg", 100, TRUE);
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:84
    public override async DmTask<object> create_mark(mob_living source = null, mob_living target = null)
    {
        var blade_mark = await base.create_mark(source, target) as datum_status_effect_eldritch_blade;
        if (blade_mark != null)
        {
            var to_lock_to = get_area(target) as area;
            blade_mark.locked_to = to_lock_to;
            to_chat(target, span_hypnophrase(I18n.T(Tx.an_otherworldly_force_is_compelling_you, get_area_name(to_lock_to))));
        }
        return blade_mark;
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:94
    public override async DmTask<object> trigger_mark(mob_living source = null, mob_living target = null)
    {
        object dot = await base.trigger_mark(source, target);
        if (!Dm.truthy(dot))
            return dot;
        await source.apply_status_effect(typeof(datum_status_effect_protective_blades), 60 * SECONDS, 1, 20, 0 * SECONDS);
        return dot;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:122
public partial class datum_heretic_knowledge_duel_stance : datum_heretic_knowledge
{
    /// The amount of blood flow reduced per level of severity of gained bleeding wounds for Stance of the Torn Champion.
    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:109  #define BLOOD_FLOW_PER_SEVEIRTY -1
    public const int BLOOD_FLOW_PER_SEVEIRTY = -1;

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:127
    public override async DmTask on_gain(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        ADD_TRAIT(user, TRAIT_NODISMEMBER, type);
        RegisterSignal(user, COMSIG_ATOM_EXAMINE, nameof(on_examine));
        RegisterSignal(user, COMSIG_CARBON_GAIN_WOUND, nameof(on_wound_gain));
        RegisterSignal(user, COMSIG_LIVING_HEALTH_UPDATE, nameof(on_health_update));

        on_health_update(user as mob_living); // Run this once, so if the knowledge is learned while hurt it activates properly
        await DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:134
    public override async DmTask on_lose(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        REMOVE_TRAIT(user, TRAIT_NODISMEMBER, type);
        if (Dm.truthy(in_duelist_stance))
        {
            user.remove_traits(Dm.list(TRAIT_HARDLY_WOUNDED), type);
            if (user is mob_living living_mob)
                living_mob.remove_movespeed_mod_immunities(type, typeof(datum_movespeed_modifier_damage_slowdown), TRUE);
        }

        UnregisterSignal(user, Dm.list(COMSIG_ATOM_EXAMINE, COMSIG_CARBON_GAIN_WOUND, COMSIG_LIVING_HEALTH_UPDATE));
        await DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:145
    [SignalHandler]
    public virtual void on_examine(mob_living source = null, mob user = null, DmList examine_list = null)
    {
        var held_item = source.get_active_held_item() as obj_item;
        if (Dm.truthy(in_duelist_stance))
            Dm.append(examine_list, span_warning(I18n.T(Tx.looks_unnaturally_poised, source, held_item != null && held_item.force >= 15 ? I18n.T(Tx.and_ready_to_strike_out) : "")));
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:152
    [SignalHandler]
    public virtual void on_wound_gain(mob_living source = null, datum_wound gained_wound = null, obj_item_bodypart limb = null)
    {
        if (Dm.num(gained_wound.blood_flow) <= 0)
            return;

        Waiting.NoSleep(gained_wound.adjust_blood_flow(Dm.num(gained_wound.severity) * BLOOD_FLOW_PER_SEVEIRTY));
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:159
    [SignalHandler]
    public virtual void on_health_update(mob_living source = null)
    {
        if (Dm.truthy(in_duelist_stance) && source.health > source.maxHealth * 0.5f)
        {
            source.balloon_alert(source, I18n.T(Tx.exited_duelist_stance));
            in_duelist_stance = FALSE;
            source.remove_traits(Dm.list(TRAIT_HARDLY_WOUNDED), type);
            source.remove_movespeed_mod_immunities(type, typeof(datum_movespeed_modifier_damage_slowdown), TRUE);
            return;
        }

        if (!Dm.truthy(in_duelist_stance) && source.health <= source.maxHealth * 0.5f)
        {
            source.balloon_alert(source, I18n.T(Tx.entered_duelist_stance));
            in_duelist_stance = TRUE;
            ADD_TRAIT(source, TRAIT_HARDLY_WOUNDED, type);
            source.add_movespeed_mod_immunities(type, typeof(datum_movespeed_modifier_damage_slowdown), TRUE);
        }
    }
}

// tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:189
public partial class datum_heretic_knowledge_spell_wolves_among_sheep : datum_heretic_knowledge_spell
{
    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:209
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        charges = 1; // start with one, can go up to four
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:213
    public override async DmTask on_gain(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_gain(user, our_heretic);
        RegisterSignal(our_heretic, COMSIG_HERETIC_SACRIFICE, nameof(on_sacrifice));
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:218
    public override async DmTask on_lose(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_lose(user, our_heretic);
        UnregisterSignal(our_heretic, COMSIG_HERETIC_SACRIFICE);
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:223
    [SignalHandler]
    public virtual void on_sacrifice(datum source = null, mob_living sacrifice = null, object high_value = null)
    {
        Waiting.NoSleep(add_charges(1));
    }
}

// tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:229
public partial class datum_heretic_knowledge_blade_upgrade_blade : datum_heretic_knowledge_blade_upgrade
{
    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:244
    public override async DmTask on_gain(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_gain(user, our_heretic);
        RegisterSignal(user, COMSIG_TOUCH_HANDLESS_CAST, nameof(on_grasp_cast));
        RegisterSignal(user, COMSIG_MOB_EQUIPPED_ITEM, nameof(on_blade_equipped));
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:250
    public override async DmTask on_lose(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_lose(user, our_heretic);
        UnregisterSignal(user, Dm.list(COMSIG_TOUCH_HANDLESS_CAST, COMSIG_MOB_EQUIPPED_ITEM));
    }

    ///Tries to infuse our held blade with our mansus grasp
    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:255
    [SignalHandler]
    public virtual object on_grasp_cast(mob_living_carbon cast_on = null, datum_action_cooldown_spell_touch touch_spell = null)
    {
        if (cast_on.get_active_held_item() is not obj_item_melee_sickly_blade_dark held_blade)
            return NONE;
        if (Dm.truthy(held_blade.infused))
            return NONE;
        held_blade.infused = TRUE;
        held_blade.update_appearance(UPDATE_ICON);

        //Infuse our off-hand blade just so it's nicer visually
        if (cast_on.get_inactive_held_item() is obj_item_melee_sickly_blade_dark off_hand_blade)
        {
            off_hand_blade.infused = TRUE;
            off_hand_blade.update_appearance(UPDATE_ICON);
        }
        Waiting.NoSleep(cast_on.update_held_items());

        return COMPONENT_CAST_HANDLESS;
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:277
    public override DmTask do_melee_effects(mob_living source = null, mob_living target = null, obj_item_melee_sickly_blade blade = null)
    {
        if (target == source)
            return DmTask.CompletedTask;

        if (source.get_inactive_held_item() is not obj_item_melee_sickly_blade off_hand || QDELETED(off_hand))
            return DmTask.CompletedTask;
        // If our off-hand is the blade that's attacking,
        // quit out now to avoid an infinite stab combo
        if (off_hand == blade)
            return DmTask.CompletedTask;

        // Give it a short delay (for style, also lets people dodge it I guess)
        _addtimer(Dm.@new<datum_callback>(this, nameof(follow_up_attack), source, target, off_hand), 0.25f * SECONDS, file: "code/modules/antagonists/heretic/knowledge/blade_lore.dm", line: 290);
        return DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:293
    public virtual async DmTask follow_up_attack(mob_living source = null, atom target = null, obj_item_melee_sickly_blade blade = null)
    {
        if (QDELETED(source) || QDELETED(target) || QDELETED(blade))
            return;
        // Sanity to ensure that the blade we're delivering an offhand attack with is ACTUALLY our offhand
        if (blade != source.get_inactive_held_item())
            return;
        // And we easily could've moved away
        if (!Dm.truthy(Waiting.NoSleep(source.Adjacent(target))))
            return;

        // Check if we need to recaclulate our offhand force
        // This is just so we don't run this block every attack, that's wasteful
        if (last_weapon_force != blade.force)
        {
            offand_force_decrement = 0;
            // We want to make sure that the offhand blade increases their hits to crit by one, just about
            // So, let's do some quick math. Yes this'll be inaccurate if their mainhand blade is modified (whetstone), no I don't care
            // Find how much force we need to detract from the second blade
            float hits_to_crit_on_average = ROUND_UP(100 / (blade.force * 2));
            while (hits_to_crit_on_average <= 3) // 3 hits and beyond is a bit too absurd
            {
                if (offand_force_decrement + 2 > blade.force * 0.5f) // But also cutting the force beyond half is absurd
                    break;

                offand_force_decrement += 2;
                hits_to_crit_on_average = ROUND_UP(100 / (blade.force * 2 - offand_force_decrement));
            }
        }

        // Perform the offhand attack
        await blade.melee_attack_chain(source, target, null, Dm.list(Dm.kv(FORCE_MODIFIER, -offand_force_decrement)));
    }

    ///Modifies our blade demolition modifier so we can take down doors with it
    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:325
    [SignalHandler]
    public virtual void on_blade_equipped(mob user = null, obj_item equipped = null, object slot = null)
    {
        if (equipped is obj_item_melee_sickly_blade_dark)
            equipped.demolition_mod = 2.5f;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:331
public partial class datum_heretic_knowledge_spell_furious_steel : datum_heretic_knowledge_spell
{
    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:344
    public override async DmTask on_gain(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_gain(user, our_heretic);
        RegisterSignal(user, COMSIG_MOB_BLADE_BARRIER_TRIGGERED, nameof(blade_barrier_triggered));
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:349
    public override async DmTask on_lose(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_lose(user, our_heretic);
        UnregisterSignal(user, COMSIG_MOB_BLADE_BARRIER_TRIGGERED);
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:354
    [SignalHandler]
    public virtual void blade_barrier_triggered(mob_living target = null, datum_status_effect barrier = null)
    {
        var spell = created_action_ref as datum_action_cooldown_spell_pointed_projectile_furious_steel;
        if (spell?.blade_effect == barrier)
            Waiting.NoSleep(remove_charges(1));
    }
}

// tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:362
public partial class datum_heretic_knowledge_ultimate_blade_final : datum_heretic_knowledge_ultimate
{
    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:380
    public override object is_valid_sacrifice(mob_living_carbon_human sacrifice = null)
    {
        object dot = base.is_valid_sacrifice(sacrifice);
        if (!Dm.truthy(dot))
            return FALSE;

        return sacrifice.get_bodypart(BODY_ZONE_HEAD) == null || HAS_TRAIT(sacrifice, TRAIT_HAS_CRANIAL_FISSURE);
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:387
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.on_finished_recipe(user, selected_atoms, loc);
        ADD_TRAIT(user, TRAIT_NEVER_WOUNDED, type);
        RegisterSignal(user, COMSIG_HERETIC_BLADE_ATTACK, nameof(on_eldritch_blade));
        await user.apply_status_effect(typeof(datum_status_effect_protective_blades_recharging), STATUS_EFFECT_PERMANENT, 8, 30, 0.25f * SECONDS, typeof(obj_effect_floating_blade), 60 * SECONDS);
        await user.add_stun_absorption(
            source: name,
            message: span_warning(I18n.T(Tx.effect_owner_throws_off_the_stun)),
            self_message: span_warning(I18n.T(Tx.you_throw_off_the_stun)),
            examine_message: span_hypnophrase(I18n.T(Tx.effect_owner_theyre_standing_stalwartly)),
            // flashbangs are like 5-10 seoncds,
            // a banana peel is ~5 seconds, depending on botany
            // body throws and tackles are less than 5 seconds,
            // stun baton / stamcrit detracts no time,
            // and worst case: beepsky / tasers are 10 seconds.
            max_seconds_of_stuns_blocked: 45 * SECONDS,
            delete_after_passing_max: FALSE,
            recharge_time: 2 * MINUTES);
        var steel_spell = Dm.locate<datum_action_cooldown_spell_pointed_projectile_furious_steel>(user.actions);
        if (steel_spell != null)
            steel_spell.cooldown_time /= 2;

        MODIFY_PHYSIOLOGY(user, PHYS_COEFF_KNOCKDOWN, 0.75f);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/knowledge/blade_lore.dm:415
    [SignalHandler]
    public virtual void on_eldritch_blade(mob_living source = null, mob_living target = null, obj_item_melee_sickly_blade blade = null)
    {
        if (target == source)
            return;

        // Turns your heretic blades into eswords, pretty much.
        float bonus_damage = clamp(30 - blade.force, 0, 12);

        Waiting.NoSleep(target.apply_damage(
            damage: bonus_damage,
            damagetype: BRUTE,
            spread_damage: TRUE,
            wound_bonus: 5,
            sharpness: SHARP_EDGED,
            attack_direction: get_dir(source, target)));

        if (!Dm.eq(target.stat, DEAD))
        {
            // And! Get some free healing for a portion of the bonus damage dealt.
            Waiting.NoSleep(source.heal_overall_damage(bonus_damage / 2, bonus_damage / 2));
        }
    }
}
