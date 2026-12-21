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

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:6
public partial class datum_status_effect_heretic_passive : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/heretic_passive.dm:1-3  #define HERETIC_LEVEL_START, HERETIC_LEVEL_UPGRADE, HERETIC_LEVEL_FINAL
    protected const float HERETIC_LEVEL_START = 1;
    protected const float HERETIC_LEVEL_UPGRADE = 2;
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
        owner.balloon_alert(owner, I18n.T("spells recharged"));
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
