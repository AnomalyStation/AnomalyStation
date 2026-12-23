// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/status_effects/heretic_passive.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The base passive every path's starting knowledge grants, and the Path of Ash's Vow of Destruction. The passives of the other
// paths come with their paths.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_status_effects_heretic_passive;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:6
public partial class datum_status_effect_heretic_passive : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:1-3  #define HERETIC_LEVEL_START, HERETIC_LEVEL_UPGRADE, HERETIC_LEVEL_FINAL
    public const float HERETIC_LEVEL_START = 1;
    public const float HERETIC_LEVEL_UPGRADE = 2;
    protected const float HERETIC_LEVEL_FINAL = 3;

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:26
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        heretic_datum = GET_HERETIC(owner);
        if (heretic_datum == null)
            return FALSE;
        RegisterSignal(heretic_datum, COMSIG_HERETIC_PASSIVE_UPGRADE_FIRST, nameof(heretic_level_upgrade));
        RegisterSignal(heretic_datum, COMSIG_HERETIC_PASSIVE_UPGRADE_FINAL, nameof(heretic_level_final));

        // Just in case of shenanigans, assume the antag datum is correct about our level
        if (Dm.num(heretic_datum.passive_level) == 3)
        {
            heretic_level_final();
            return dot;
        }
        if (Dm.num(heretic_datum.passive_level) == 2)
        {
            heretic_level_upgrade();
            return dot;
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:42
    public override async DmTask<object> on_remove()
    {
        if (heretic_datum != null)
            UnregisterSignal(heretic_datum, Dm.list(COMSIG_HERETIC_PASSIVE_UPGRADE_FIRST, COMSIG_HERETIC_PASSIVE_UPGRADE_FINAL));
        heretic_datum = null;
        return await base.on_remove();
    }

    /// Gives our first upgrade
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:51
    [SignalHandler]
    public virtual void heretic_level_upgrade(datum source = null)
    {
        passive_level = HERETIC_LEVEL_UPGRADE;
        heretic_datum.passive_level = HERETIC_LEVEL_UPGRADE;
        Waiting.NoSleep(heretic_datum.update_data_for_all_viewers());
        if (!Dm.truthy(heretic_datum.unlimited_blades))
            Waiting.NoSleep(heretic_datum.disable_blade_breaking());
    }

    /// Gives our final upgrade
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:61
    [SignalHandler]
    public virtual void heretic_level_final(datum source = null)
    {
        if (passive_level == HERETIC_LEVEL_START)
            heretic_level_upgrade();
        passive_level = HERETIC_LEVEL_FINAL;
        heretic_datum.passive_level = HERETIC_LEVEL_FINAL;
        Waiting.NoSleep(heretic_datum.update_data_for_all_viewers());
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:70
    public virtual void recharge_spells()
    {
        owner.balloon_alert(owner, I18n.T(Tx.spells_recharged));
        DmList main_path_knowledge = Dm.list();
        DmList side_path_knowledge = Dm.list();
        foreach (object k in Dm.each<object>(heretic_datum.get_researched_knowledge_by_category(HERETIC_KNOWLEDGE_TREE)))
            Dm.append(main_path_knowledge, k);
        foreach (object k in Dm.each<object>(heretic_datum.get_researched_knowledge_by_category(HERETIC_KNOWLEDGE_START)))
            Dm.append(main_path_knowledge, k);
        foreach (object k in Dm.each<object>(heretic_datum.get_researched_knowledge_by_category(HERETIC_KNOWLEDGE_DRAFT)))
            Dm.append(side_path_knowledge, k);
        foreach (object k in Dm.each<object>(heretic_datum.get_researched_knowledge_by_category(HERETIC_KNOWLEDGE_SHOP)))
            Dm.append(side_path_knowledge, k);

        foreach (datum_heretic_knowledge_spell spell in Dm.each<datum_heretic_knowledge_spell>(main_path_knowledge))
            Waiting.NoSleep(spell.add_charges(ceil(spell.max_charges * spell.path_recharge_amount), spell.path_recharge_can_surpass_cap));
        foreach (datum_heretic_knowledge_spell spell in Dm.each<datum_heretic_knowledge_spell>(side_path_knowledge))
            Waiting.NoSleep(spell.add_charges(ceil(spell.max_charges * spell.path_recharge_amount * 0.5f)));
    }
}

//---- Ash Passage
// Level 1 grants heat and ash storm immunity
// Level 2 grants lava immunity
// Level 3 grants resistance to high pressure
// tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:87
public partial class datum_status_effect_heretic_passive_ash : datum_status_effect_heretic_passive
{
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:97
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        owner.add_traits(Dm.list(TRAIT_RESISTHEAT, TRAIT_ASHSTORM_IMMUNE), REF(this));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:101
    public override void heretic_level_upgrade(datum source = null)
    {
        base.heretic_level_upgrade(source);
        ADD_TRAIT(owner, TRAIT_LAVA_IMMUNE, REF(this));
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:105
    public override void heretic_level_final(datum source = null)
    {
        base.heretic_level_final(source);
        owner.add_traits(Dm.list(TRAIT_RESISTHIGHPRESSURE, TRAIT_RESISTLOWPRESSURE), REF(this));
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:109
    public override async DmTask<object> on_remove()
    {
        owner.remove_traits(Dm.list(TRAIT_RESISTHEAT, TRAIT_ASHSTORM_IMMUNE, TRAIT_LAVA_IMMUNE, TRAIT_RESISTHIGHPRESSURE, TRAIT_RESISTLOWPRESSURE), REF(this));
        return await base.on_remove();
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:113
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        object dot = await base.tick(seconds_between_ticks);
        float seconds = Dm.num(seconds_between_ticks);
        float seconds_gained = 0;
        foreach (mob_living nearby_guy in Dm.each<mob_living>(oview(3, owner)))
        {
            if (Dm.eq(nearby_guy.stat, DEAD) || !Dm.truthy(nearby_guy.on_fire))
                continue;
            if (ismonkey(nearby_guy) && nearby_guy.mind == null)
                continue;

            seconds_gained += seconds;
            if (seconds_gained >= 6)
                break;
        }

        seconds_of_fire += seconds_gained;
        if (seconds_of_fire < 30)
            return dot;

        seconds_of_fire = 0;
        recharge_spells();
        return dot;
    }
}

//---- Void Passive
// Level 1 Cold and Low pressure resist
// Level 2 No breathe
// Level 3 No slip on water/ice
// tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:689
public partial class datum_status_effect_heretic_passive_void : datum_status_effect_heretic_passive
{
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:701
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        owner.add_traits(Dm.list(TRAIT_RESISTCOLD, TRAIT_RESISTLOWPRESSURE), REF(this));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:705
    public override void heretic_level_upgrade(datum source = null)
    {
        base.heretic_level_upgrade(source);
        ADD_TRAIT(owner, TRAIT_NOBREATH, REF(this));
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:709
    public override void heretic_level_final(datum source = null)
    {
        base.heretic_level_final(source);
        owner.add_traits(Dm.list(TRAIT_NO_SLIP_WATER, TRAIT_NO_SLIP_ICE, TRAIT_NO_SLIP_SLIDE), REF(this));
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:713
    public override async DmTask<object> on_remove()
    {
        owner.remove_traits(Dm.list(TRAIT_RESISTCOLD, TRAIT_RESISTLOWPRESSURE, TRAIT_NOBREATH, TRAIT_NO_SLIP_WATER, TRAIT_NO_SLIP_ICE, TRAIT_NO_SLIP_SLIDE), REF(this));
        return await base.on_remove();
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:717
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        object dot = await base.tick(seconds_between_ticks);
        float seconds = Dm.num(seconds_between_ticks);
        float seconds_gained = 0;
        foreach (mob_living nearby_guy in Dm.each<mob_living>(oview(4, owner)))
        {
            // -75c required - easily achievable with void chill but can also be achieved via spacing (even on icebox)
            if (Dm.eq(nearby_guy.stat, DEAD) || Dm.num(nearby_guy.bodytemperature) > T0C - 75)
                continue;
            if (ismonkey(nearby_guy) && nearby_guy.mind == null)
                continue;

            seconds_gained += seconds;
            if (seconds_gained >= 6)
                break;
        }

        seconds_of_cold += seconds_gained;
        if (seconds_of_cold < 30)
            return dot;

        seconds_of_cold = 0;
        recharge_spells();
        return dot;
    }
}

//---- Rust Passive
// Level 2 and 3 will increase our rust strength
// Level 1 provides healing and baton resist when standing on rust
// Level 2 will heal wounds when standing on rust
// Level 3 will restore lost limbs when standing on rust
// tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:577
public partial class datum_status_effect_heretic_passive_rust : datum_status_effect_heretic_passive
{
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:592
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        RegisterSignal(owner, COMSIG_MOVABLE_MOVED, nameof(on_move));
        RegisterSignal(owner, COMSIG_LIVING_LIFE, nameof(on_life));
        RegisterSignal(owner, COMSIG_MOB_RUST_HERETIC_ACT, nameof(on_rust_tile_rusted));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:598
    public override async DmTask<object> on_remove()
    {
        UnregisterSignal(owner, Dm.list(COMSIG_MOVABLE_MOVED, COMSIG_LIVING_LIFE, COMSIG_MOB_RUST_HERETIC_ACT));
        return await base.on_remove();
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:602
    public override void heretic_level_upgrade(datum source = null)
    {
        base.heretic_level_upgrade(source);
        if (heretic_datum.rust_strength < 2)
            heretic_datum.increase_rust_strength(); // Bring us up to 2
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:607
    public override void heretic_level_final(datum source = null)
    {
        base.heretic_level_final(source);
        if (heretic_datum.rust_strength < 3)
            heretic_datum.increase_rust_strength(); // Bring us up to 3
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:612
    [SignalHandler]
    public virtual void on_rust_tile_rusted(mob_living heretic = null, atom rusted_target = null, object result = null)
    {
        if (!isturf(rusted_target) || !HAS_TRAIT(rusted_target, TRAIT_RUSTY) || !Dm.truthy(result))
            return;

        rust_counter += 1;
        rust_counter_required -= 1;
        if (rust_counter_required <= 0)
        {
            rust_counter_required = Dm.initial(this, (datum_status_effect_heretic_passive_rust p) => p.rust_counter_required);
            recharge_spells();
        }
    }

    /*
     * Signal proc for [COMSIG_MOVABLE_MOVED].
     *
     * Checks if we should have baton resistance on the new turf.
     */
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:629
    [SignalHandler]
    public virtual void on_move(mob source = null, atom old_loc = null, object dir = null, object forced = null, DmList old_locs = null)
    {
        if (Dm.truthy(source.is_touching_rust()))
            ADD_TRAIT(source, TRAIT_BATON_RESISTANCE, REF(this));
        else
            REMOVE_TRAIT(source, TRAIT_BATON_RESISTANCE, REF(this));
    }

    /**
     * Signal proc for [COMSIG_LIVING_LIFE].
     *
     * Gradually heals the heretic ([source]) on rust,
     * including baton knockdown and stamina damage.
     */
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:643
    [SignalHandler]
    public virtual void on_life(mob_living source = null, object seconds_per_tick = null)
    {
        if (!Dm.truthy(source.is_touching_rust()))
            return;
        Waiting.NoSleep(heal_on_rust(source, Dm.num(seconds_per_tick)));
    }

    // The body of on_life: the damage procs are async
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:647
    private async DmTask heal_on_rust(mob_living source, float seconds_per_tick)
    {
        // Heals all damage + Stamina
        bool need_mob_update = false;
        float delta_time = DELTA_WORLD_TIME(SSmobs) * 0.5f; // SSmobs.wait is 2 secs, so this should be halved.
        float main_healing = 1 + 1 * Dm.num(passive_level) * delta_time;
        float stam_healing = 5 + 5 * Dm.num(passive_level) * delta_time;
        need_mob_update |= Dm.truthy(await source.heal_overall_damage(-main_healing, -main_healing, updating_health: FALSE));
        need_mob_update |= Dm.truthy(await source.adjust_stamina_loss(-stam_healing, updating_stamina: FALSE));
        need_mob_update |= Dm.truthy(await source.adjust_tox_loss(-main_healing, updating_health: FALSE, forced: TRUE)); // Slimes are people too
        need_mob_update |= Dm.truthy(await source.adjust_oxy_loss(-main_healing, updating_health: FALSE));
        if (need_mob_update)
        {
            await source.updatehealth();
            Dm.@new<obj_effect_temp_visual_heal>(get_turf(owner), COLOR_BROWN);
        }
        // Reduces duration of stuns/etc
        float stun_reduction = 0.5f * Dm.num(passive_level) * delta_time;
        await source.AdjustAllImmobility(-stun_reduction);
        // Heals blood loss
        source.adjust_blood_volume(2.5f * delta_time, maximum: BLOOD_VOLUME_NORMAL);
        if (source.reagents is datum_reagents holder)
        {
            foreach (datum_reagent reagent in Dm.each<datum_reagent>(holder.reagent_list))
                reagent.volume -= 1 * Dm.num(reagent.purge_multiplier) * seconds_per_tick;
            await holder.update_total();
        }

        if (source is not mob_living_carbon carbon_owner)
            return;
        if (Dm.num(passive_level) < HERETIC_LEVEL_UPGRADE)
            return;
        foreach (obj_item_bodypart wounded_limb in Dm.each_cast<obj_item_bodypart>(carbon_owner.get_bodyparts()))
        {
            foreach (datum_wound to_cure in Dm.each<datum_wound>(wounded_limb.wounds))
                await to_cure.remove_wound();
        }
        foreach (obj_item_organ organ in Dm.each<obj_item_organ>(carbon_owner.organs))
            await organ.apply_organ_damage(round(-2 * seconds_per_tick));
        if (Dm.num(passive_level) < HERETIC_LEVEL_FINAL)
            return;
        if ((carbon_owner.get_missing_limbs() as DmList)?.Count > 0)
            await carbon_owner.regenerate_limbs();
    }
}

// Makes you never get disgust, virus immune and immune to damage from space ants
// Level 2, organs and raw meat heals you. You also become a voracious glutton who likes all food. No slowdown from being fat
// Level 3, being fat gives damage resistance
// tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:359
public partial class datum_status_effect_heretic_passive_flesh : datum_status_effect_heretic_passive
{
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:369
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        owner.add_traits(Dm.list(TRAIT_VIRUSIMMUNE, TRAIT_SPACE_ANT_IMMUNITY), REF(this));
        RegisterSignal(owner, COMSIG_HERETIC_SUMMONED_MOB, nameof(on_summon));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:374
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        object dot = await base.tick(seconds_between_ticks);
        owner.set_disgust(0);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:378
    public override void heretic_level_upgrade(datum source = null)
    {
        base.heretic_level_upgrade(source);
        RegisterSignal(owner, COMSIG_LIVING_EAT_FOOD, nameof(on_eat));
        owner.add_traits(Dm.list(TRAIT_FAT_IGNORE_SLOWDOWN, TRAIT_VORACIOUS, TRAIT_GLUTTON), REF(this));
        if (owner is not mob_living_carbon_human fat_human)
            return;
        fat_human.on_fat(null); // Make sure to update the movespeed modifier in case we gain the trait while already fat
        var tongue = fat_human.get_organ_slot(ORGAN_SLOT_TONGUE) as obj_item_organ_tongue;
        tongue.liked_foodtypes = ALL;
        tongue.disliked_foodtypes = NONE;
        tongue.toxic_foodtypes = NONE;
    }

    /// Any time you take a bite of something, if it's meat or gory (probably an organ) you will heal some damage
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:392
    [SignalHandler]
    public virtual void on_eat(mob eater = null, atom food = null, object foodtypes = null)
    {
        if (Dm.truthy(Dm.bitand(foodtypes, Dm.bitor(MEAT, GORE)))) // All edible organs are gory, but not all of them are meat
            Waiting.NoSleep(heal_glutton());
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:397
    public virtual async DmTask heal_glutton()
    {
        float healed_amount = Dm.num(await owner.heal_overall_damage(2, 2, updating_health: FALSE));
        healed_amount += Dm.num(await owner.adjust_oxy_loss(-2, FALSE));
        healed_amount += Dm.num(await owner.adjust_tox_loss(-2, FALSE, TRUE));
        owner.adjust_blood_volume(2.5f);
        if (owner is not mob_living_carbon carbon_eater)
            return;
        foreach (obj_item_bodypart wounded_limb in Dm.each<obj_item_bodypart>(carbon_eater.get_bodyparts()))
        {
            foreach (datum_wound to_cure in Dm.each<datum_wound>(wounded_limb.wounds))
            {
                await to_cure.remove_wound();
                break;
            }
        }
        if (healed_amount > 0)
        {
            await owner.updatehealth();
            Dm.@new<obj_effect_temp_visual_heal>(get_turf(owner), COLOR_RED);
        }
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:413
    public override void heretic_level_final(datum source = null)
    {
        base.heretic_level_final(source);
        if (owner is not mob_living_carbon_human fat_human)
            return;
        RegisterSignals(fat_human, Dm.list(SIGNAL_ADDTRAIT(TRAIT_FAT), SIGNAL_REMOVETRAIT(TRAIT_FAT)), nameof(on_fat));
        on_fat(null);
    }

    /// Gives/Removes damage resistance when we become/lose fatness
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:422
    [SignalHandler]
    public virtual void on_fat(datum source = null)
    {
        if (HAS_TRAIT(owner, TRAIT_FAT))
        {
            owner.damage_resistance += 25;
            ADD_TRAIT(owner, TRAIT_BATON_RESISTANCE, REF(this));
        }
        else
        {
            owner.damage_resistance -= 25;
            REMOVE_TRAIT(owner, TRAIT_BATON_RESISTANCE, REF(this));
        }
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:431
    [SignalHandler]
    public virtual void on_summon(datum source = null, mob_living summoned = null)
    {
        recharge_spells();
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:435
    public override async DmTask<object> on_remove()
    {
        object dot = await base.on_remove();
        owner.remove_traits(Dm.list(TRAIT_VIRUSIMMUNE, TRAIT_SPACE_ANT_IMMUNITY, TRAIT_FAT_IGNORE_SLOWDOWN, TRAIT_VORACIOUS, TRAIT_GLUTTON, TRAIT_BATON_RESISTANCE), REF(this));
        UnregisterSignal(owner, Dm.list(COMSIG_LIVING_EAT_FOOD, SIGNAL_ADDTRAIT(TRAIT_FAT), SIGNAL_REMOVETRAIT(TRAIT_FAT), COMSIG_HERETIC_SUMMONED_MOB));
        if (HAS_TRAIT(owner, TRAIT_FAT))
            owner.damage_resistance -= 25;
        return dot;
    }
}

//---- Blade Passive
// Gives you riposte while wielding a heretic blade
// Cooldown starts at 20 and goes down 5 seconds per level
// Level 1 has a 20 second cooldown + counts as block
// Level 2 Makes you immune to fall damage/stun from falling
// Level 3 only has the cooldown reduction (nothing else added)
// tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:139
public partial class datum_status_effect_heretic_passive_blade : datum_status_effect_heretic_passive
{
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:161
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        RegisterSignal(owner, COMSIG_LIVING_CHECK_BLOCK, nameof(on_shield_reaction));
        RegisterSignal(owner, COMSIG_USER_PRE_ITEM_ATTACK, nameof(hit_someone));
        return dot;
    }

    // DEVIATION(DV1462): the signal sends the weapon before the target, which tg's handler takes the other way round, so its
    // "recently attacked" lists never filled; the arguments are taken in the order they are sent.
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:166
    [SignalHandler]
    public virtual void hit_someone(mob_living source = null, obj_item used_weapon = null, atom target = null)
    {
        if (target is not mob_living living_target || target == source)
            return;

        // place the attacked mob in the "recently attacked" list so we can mark honorable foes
        string target_key = Dm.str(REF(target));
        recently_attacked_refs ??= Dm.list();
        LAZYOR(ref recently_attacked_refs, target_key);
        _addtimer(Dm.@new<datum_callback>(this, nameof(remove_attacked_ref), target_key), 30 * SECONDS, Dm.bitor(Dm.bitor(TIMER_DELETE_ME, TIMER_UNIQUE), TIMER_OVERRIDE), file: "code/modules/antagonists/heretic/status_effects/heretic_passive.dm", line: 175);

        if (Dm.eq(living_target.stat, STABLE) && LAZYFIND(recently_attacked_us_refs, target_key) != null)
            _addtimer(Dm.@new<datum_callback>(this, nameof(check_crit), living_target), 0.2f * SECONDS, Dm.bitor(TIMER_DELETE_ME, TIMER_UNIQUE), file: "code/modules/antagonists/heretic/status_effects/heretic_passive.dm", line: 178);
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:180
    public virtual void check_crit(mob_living target = null)
    {
        if (QDELETED(target) || Dm.eq(target.stat, STABLE))
            return;
        recharge_spells();
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:185
    public override void heretic_level_upgrade(datum source = null)
    {
        base.heretic_level_upgrade(source);
        RegisterSignal(owner, COMSIG_LIVING_Z_IMPACT, nameof(z_impact_react));
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:189
    public override async DmTask<object> on_remove()
    {
        object dot = await base.on_remove();
        UnregisterSignal(owner, Dm.list(COMSIG_LIVING_CHECK_BLOCK, COMSIG_LIVING_Z_IMPACT, COMSIG_USER_PRE_ITEM_ATTACK));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:193
    public virtual void remove_attacked_ref(object attacked_key = null)
    {
        LAZYREMOVE(ref recently_attacked_refs, attacked_key);
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:196
    public virtual void remove_attacker_ref(object attacker_key = null)
    {
        LAZYREMOVE(ref recently_attacked_us_refs, attacker_key);
    }

    /// Blocks the effects from falling
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:200
    [SignalHandler]
    public virtual object z_impact_react(datum source = null, object levels = null, turf fell_on = null)
    {
        Dm.@new<obj_effect_temp_visual_mook_dust>(fell_on);
        owner.visible_message(span_notice(I18n.T(Tx.lands_on_safely_and_quite_stylishly_on, owner, fell_on)));
        owner.SpinAnimation(0.5f * SECONDS, 0);
        Waiting.Detach(owner.emote("flip"));
        return Dm.bitor(Dm.bitor(ZIMPACT_CANCEL_DAMAGE, ZIMPACT_NO_MESSAGE), ZIMPACT_NO_SPIN);
    }

    /// Checks if we can counter-attack
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:209
    [SignalHandler]
    public virtual object on_shield_reaction(mob_living_carbon_human source = null, atom_movable hitby = null, object damage = null, object attack_text = null, object attack_type = null, object armour_penetration = null, object damage_type = null)
    {
        attack_text ??= "the attack";
        attack_type ??= MELEE_ATTACK;
        if (hitby?.loc is not mob_living attacker)
            return null;

        // place the attacker in the list of "recently attacked us" if we did not attack them first
        string attacker_key = Dm.str(REF(attacker));
        if (LAZYFIND(recently_attacked_refs, attacker_key) == null)
        {
            recently_attacked_us_refs ??= Dm.list();
            LAZYADD(ref recently_attacked_us_refs, attacker_key);
            _addtimer(Dm.@new<datum_callback>(this, nameof(remove_attacker_ref), attacker_key), 2 * MINUTES, Dm.bitor(Dm.bitor(TIMER_DELETE_ME, TIMER_UNIQUE), TIMER_OVERRIDE), file: "code/modules/antagonists/heretic/status_effects/heretic_passive.dm", line: 227);
        }

        if (!Dm.eq(attack_type, MELEE_ATTACK))
            return null;

        if (!Dm.truthy(riposte_ready))
            return null;

        if (Dm.truthy(INCAPACITATED_IGNORING(source, INCAPABLE_GRAB)))
            return null;

        if (!Dm.truthy(Waiting.NoSleep(source.Adjacent(attacker))))
            return null;

        // Let's check their held items to see if we can do a riposte
        var main_hand = source.get_active_held_item() as obj_item;
        var off_hand = source.get_inactive_held_item() as obj_item;
        // This is the item that ends up doing the "blocking" (flavor)
        obj_item_melee_sickly_blade striking_with = null;

        // First we'll check if the offhand is valid
        if (!QDELETED(off_hand) && off_hand is obj_item_melee_sickly_blade off_blade)
            striking_with = off_blade;

        // Then we'll check the mainhand
        // We do mainhand second, because we want to prioritize it over the offhand
        if (!QDELETED(main_hand) && main_hand is obj_item_melee_sickly_blade main_blade)
            striking_with = main_blade;

        // No valid item in either slot? No riposte
        if (striking_with == null)
            return null;

        // If we made it here, deliver the strike
        Waiting.NoSleep(counter_attack(source, attacker, striking_with, attack_text));

        // And reset after a bit
        riposte_ready = FALSE;
        _addtimer(Dm.@new<datum_callback>(this, nameof(reset_riposte), source), base_cooldown - cooldown_reduction * (Dm.num(passive_level) - 1), file: "code/modules/antagonists/heretic/status_effects/heretic_passive.dm", line: 268);

        if (Dm.num(passive_level) > Dm.num(HERETIC_LEVEL_START))
            return SUCCESSFUL_BLOCK;
        return null;
    }

    /// Does the actual counter-attack
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:272
    public virtual async DmTask counter_attack(mob_living_carbon_human source = null, mob_living target = null, obj_item_melee_sickly_blade weapon = null, object attack_text = null)
    {
        playsound(get_turf(source), "sound/items/weapons/parry.ogg", 100, TRUE);
        source.balloon_alert(source, I18n.T(Tx.riposte_used));
        source.visible_message(
            span_warning(I18n.T(Tx.leans_into_and_delivers_a_sudden_riposte, source, attack_text, target)),
            span_warning(I18n.T(Tx.you_lean_into_and_deliver_a_sudden, attack_text, target)),
            span_hear(I18n.T(Tx.you_hear_a_clink_followed_by_a)));
        await weapon.melee_attack_chain(source, target);
    }

    /// Gives feedback to the user
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:283
    public virtual void reset_riposte(mob_living_carbon_human source = null)
    {
        riposte_ready = TRUE;
        source.balloon_alert(source, I18n.T(Tx.riposte_ready));
    }
}

//---- Cosmic Passive
// Level 1 Cosmic fields will speed up the caster and provide stamina regen
// Level 2 Cosmic fields will disable any nearby bombs/TTVs/Syndicate Bombs
// Level 3 Cosmic fields will temporarily slow down bullets that pass through them
// tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:297
public partial class datum_status_effect_heretic_passive_cosmic : datum_status_effect_heretic_passive
{
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:307
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        object dot = await base.tick(seconds_between_ticks);
        if (Dm.locate<obj_effect_forcefield_cosmic_field>(get_turf(owner)?.contents) != null)
        {
            float delta_time = DELTA_WORLD_TIME(SSmobs) * 0.5f; // SSmobs.wait is 2 secs, so this should be halved.
            await owner.adjust_stamina_loss(-15 * delta_time, updating_stamina: FALSE);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:313
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        RegisterSignal(owner, COMSIG_USER_PRE_ITEM_ATTACK, nameof(hit_someone));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:317
    public override async DmTask<object> on_remove()
    {
        object dot = await base.on_remove();
        UnregisterSignal(owner, COMSIG_USER_PRE_ITEM_ATTACK);
        return dot;
    }

    // DEVIATION(DV1462): the signal sends the weapon before the target (see the blade passive).
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:321
    [SignalHandler]
    public virtual void hit_someone(mob_living source = null, obj_item used_weapon = null, atom target = null)
    {
        if (target is not mob_living living_target || target == source || Dm.num(living_target.stat) <= HARD_CRIT)
            return;

        if (Dm.locate<obj_effect_forcefield_cosmic_field>(range(1, target)) != null)
            _addtimer(Dm.@new<datum_callback>(this, nameof(check_crit), living_target), 0.2f * SECONDS, Dm.bitor(TIMER_DELETE_ME, TIMER_UNIQUE), file: "code/modules/antagonists/heretic/status_effects/heretic_passive.dm", line: 327);
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:330
    public virtual void check_crit(mob_living target = null)
    {
        if (QDELETED(target) || Dm.eq(target.stat, STABLE))
            return;
        recharge_spells();
    }
}

public static partial class GlobalProcs
{
    /**
     * Creates a cosmic field at a given loc
     *
     * * Args:
     * * `loc`: Where the cosmic field is created
     * * Optional `creator`: Checks if the passed mob has a cosmic passive. Upgrades the cosmic field based on their passive level
     * * Optional `type`: Makes a specific type of cosmic field if we don't want the default
     */
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:337
    public static void create_cosmic_field(object loc = null, mob_living creator = null, Type type = null)
    {
        type ??= typeof(obj_effect_forcefield_cosmic_field);
        var new_field = Dm.@new(type, loc) as obj_effect_forcefield_cosmic_field;

        if (creator == null || !ismob(creator))
            return;
        if (isstargazer(creator))
        {
            new_field.slows_projectiles__proc();
            new_field.prevents_explosions();
            return;
        }
        var cosmic_passive = creator.has_status_effect(typeof(datum_status_effect_heretic_passive_cosmic)) as datum_status_effect_heretic_passive_cosmic;
        if (cosmic_passive == null)
            return;
        if (Dm.num(cosmic_passive.passive_level) > datum_status_effect_heretic_passive.HERETIC_LEVEL_START)
            new_field.prevents_explosions();
        if (Dm.num(cosmic_passive.passive_level) > datum_status_effect_heretic_passive.HERETIC_LEVEL_UPGRADE)
            new_field.slows_projectiles__proc();
    }
}

//---- Lock Passive
// On gain you can understand and speak every language
// Level 1 Shock immunity + Side knowledge is cheaper
// Level 2 Gains X-ray Vision
// Level 3 your grasp no longer goes on cooldown when opening things
// tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:442
public partial class datum_status_effect_heretic_passive_lock : datum_status_effect_heretic_passive
{
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:459
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        if (heretic_datum == null)
            return dot;
        ADD_TRAIT(owner, TRAIT_SHOCKIMMUNE, REF(this));
        RegisterSignal(heretic_datum, COMSIG_HERETIC_SHOP_SETUP, nameof(on_shop_setup)); // Just in case we are applying this after the shop was set up
        RegisterSignal(heretic_datum, COMSIG_HERETIC_RESEARCHED_KNOWLEDGE, nameof(on_research)); // Recharge spells whenever we research something
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:465
    public override void heretic_level_upgrade(datum source = null)
    {
        base.heretic_level_upgrade(source);
        ADD_TRAIT(owner, TRAIT_XRAY_VISION, REF(this));
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:469
    public override void heretic_level_final(datum source = null)
    {
        base.heretic_level_final(source);
        ADD_TRAIT(owner, TRAIT_LOCK_GRASP_UPGRADED, REF(this));
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:473
    public override async DmTask<object> on_remove()
    {
        if (heretic_datum != null)
        {
            UnregisterSignal(heretic_datum, COMSIG_HERETIC_SHOP_SETUP);
            UnregisterSignal(heretic_datum, COMSIG_HERETIC_RESEARCHED_KNOWLEDGE);
        }
        owner.remove_traits(Dm.list(TRAIT_SHOCKIMMUNE, TRAIT_XRAY_VISION, TRAIT_LOCK_GRASP_UPGRADED), REF(this));
        return await base.on_remove();
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:479
    [SignalHandler]
    public virtual void on_shop_setup(datum_antagonist_heretic heretic_datum = null)
    {
        var shop = heretic_datum.heretic_shops[HERETIC_KNOWLEDGE_SHOP] as DmList;
        foreach (object knowledge_type in Dm.each<object>(shop))
        {
            if (shop[knowledge_type] is DmList heretic_info)
                heretic_info[HKT_COST] = max(1, Dm.num(heretic_info[HKT_COST]) - 1); // Reduce cost by 1, minimum of 1
        }
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:487
    [SignalHandler]
    public virtual void on_research(datum source = null, datum_heretic_knowledge researched_knowledge = null)
    {
        points_to_recharge -= Dm.num(researched_knowledge.cost);
        if (points_to_recharge <= 0)
        {
            recharge_spells();
            points_to_recharge = 2;
        }
    }
}

//---- Moon Passive
// Heals 5 brain damage per level
// Prevents brain trauma
// Level 2 grants sleep immunity
// Level 3, Mind gate + Ringleader's rise will channel the moon amulet effects
// tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:500
public partial class datum_status_effect_heretic_passive_moon : datum_status_effect_heretic_passive
{
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:518
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        object dot = await base.on_apply(__extra);
        RegisterSignal(owner, COMSIG_MOB_APPLIED_MOONLIGHT_AMULET, nameof(on_amulet));
        var our_brain = owner.get_organ_slot(ORGAN_SLOT_BRAIN) as obj_item_organ_brain;
        if (our_brain == null)
            return dot;
        ADD_TRAIT(our_brain, TRAIT_BRAIN_TRAUMA_IMMUNITY, REF(this));
        await owner.AddElement(typeof(datum_element_relay_attackers));
        RegisterSignal(owner, COMSIG_ATOM_WAS_ATTACKED, nameof(on_attacked));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:528
    [SignalHandler]
    public virtual void on_amulet(datum source = null, params object[] __extra)
    {
        recharge_spells();
    }

    /// Saves world.time when we are attacked by anything
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:533
    [SignalHandler]
    public virtual void on_attacked(mob victim = null, atom attacker = null)
    {
        last_attack = world.time;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:537
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        object dot = await base.tick(seconds_between_ticks);
        float seconds = Dm.num(seconds_between_ticks);
        float healing_amount = (world.time > last_attack + combat_lockout) ? -1 * passive_level * seconds : -2 * passive_level * seconds;
        if (Dm.truthy(heretic_datum.ascended))
            healing_amount = -15 * seconds;
        if (!Dm.truthy(amulet_equipped))
            healing_amount *= 0.5f; // Half healing if you dont have the moon amulet
        await owner.adjust_organ_loss(ORGAN_SLOT_BRAIN, healing_amount);

        var our_brain = owner.get_organ_slot(ORGAN_SLOT_BRAIN) as obj_item_organ_brain;
        if (our_brain == null)
            return dot;
        foreach (datum_brain_trauma trauma in Dm.each_cast<datum_brain_trauma>(our_brain.traumas))
        {
            if (trauma is datum_brain_trauma_mild || trauma is datum_brain_trauma_severe)
                our_brain.cure_trauma_type(trauma.GetType(), trauma.resilience);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:553
    public override void heretic_level_upgrade(datum source = null)
    {
        base.heretic_level_upgrade(source);
        ADD_TRAIT(owner, TRAIT_SLEEPIMMUNE, REF(this));
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:557
    public override void heretic_level_final(datum source = null)
    {
        base.heretic_level_final(source);
        amulet = Dm.@new<obj_item_clothing_neck_moon_amulet>();
    }

    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:561
    public override async DmTask<object> on_remove()
    {
        UnregisterSignal(owner, COMSIG_MOB_APPLIED_MOONLIGHT_AMULET);
        var our_brain = owner.get_organ_slot(ORGAN_SLOT_BRAIN) as obj_item_organ_brain;
        if (our_brain == null)
            return await base.on_remove();
        REMOVE_TRAIT(our_brain, TRAIT_BRAIN_TRAUMA_IMMUNITY, REF(this));
        REMOVE_TRAIT(owner, TRAIT_SLEEPIMMUNE, REF(this));
        UnregisterSignal(owner, COMSIG_ATOM_WAS_ATTACKED);
        qdel(amulet);
        amulet = null;
        return await base.on_remove();
    }
}
