// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/rust_lore.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The Path of Rust: its starting knowledge with the grasp on machines and the secondary grasp, the blade upgrade and the ascension that
// spreads rust over the station. The column, Rust Charge, Rust Construction, Aggressive Spread, Entropic Plume and the Salvaged
// Remains are data only and live from the generated block (their spells are in magic/).
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_knowledge_rust_lore;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:49
public partial class datum_heretic_knowledge_limited_amount_starting_base_rust : datum_heretic_knowledge_limited_amount_starting
{
    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:68
    public override async DmTask on_gain(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_gain(user, our_heretic);
        RegisterSignal(user, COMSIG_HERETIC_MANSUS_GRASP_ATTACK_SECONDARY, nameof(on_secondary_mansus_grasp));
        user.RemoveElement(typeof(datum_element_rust_healing), FALSE, 1.5f, 5);
    }

    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:73
    public override async DmTask on_lose(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_lose(user, our_heretic);
        UnregisterSignal(user, COMSIG_HERETIC_MANSUS_GRASP_ATTACK_SECONDARY);
        await user.AddElement(typeof(datum_element_rust_healing), FALSE, 1.5f, 5);
    }

    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:78
    public override object on_mansus_grasp(mob_living source = null, mob_living target = null)
    {
        object dot = base.on_mansus_grasp(source, target);

        if (target is mob_living_carbon carbon_target)
        {
            foreach (obj_item_bodypart robotic_limb in Dm.each_cast<obj_item_bodypart>(carbon_target.get_bodyparts()))
            {
                if (Dm.truthy(IS_ROBOTIC_LIMB(robotic_limb)))
                    Waiting.NoSleep(robotic_limb.receive_damage(500));
            }
        }

        if (!issilicon(target) && !Dm.truthy(Dm.bitand(target.mob_biotypes, MOB_ROBOTIC)))
            return dot;

        Waiting.NoSleep(source.do_rust_heretic_act(target));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:92
    [SignalHandler]
    public virtual object on_secondary_mansus_grasp(mob_living source = null, atom target = null)
    {
        // Rusting an airlock causes it to lose power, mostly to prevent the airlock from shocking you.
        // This is a bit of a hack, but fixing this would require the entire wire cut/pulse system to be reworked.
        if (target is obj_machinery_door_airlock airlock)
            airlock.loseMainPower();

        Waiting.NoSleep(source.do_rust_heretic_act(target));
        return COMPONENT_USE_HAND;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:171
public partial class datum_heretic_knowledge_blade_upgrade_rust : datum_heretic_knowledge_blade_upgrade
{
    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:180
    public override async DmTask do_melee_effects(mob_living source = null, mob_living target = null, obj_item_melee_sickly_blade blade = null)
    {
        if (source == target || !isliving(target))
            return;
        target.adjust_disgust(50);
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:195
public partial class datum_heretic_knowledge_ultimate_rust_final : datum_heretic_knowledge_ultimate
{
    /// A static list of traits we give to the heretic when on rust.
    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:213
    private static DmList conditional_immunities() => Dm.list(
        TRAIT_BOMBIMMUNE,
        TRAIT_IGNORESLOWDOWN,
        TRAIT_NO_SLIP_ALL,
        TRAIT_NOBREATH,
        TRAIT_PIERCEIMMUNE,
        TRAIT_PUSHIMMUNE,
        TRAIT_RADIMMUNE,
        TRAIT_RESISTCOLD,
        TRAIT_RESISTHEAT,
        TRAIT_RESISTHIGHPRESSURE,
        TRAIT_RESISTLOWPRESSURE,
        TRAIT_SHOCKIMMUNE,
        TRAIT_SLEEPIMMUNE,
        TRAIT_STUNIMMUNE);

    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:231
    public override async DmTask on_research(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_research(user, our_heretic);
        // This map doesn't have a Bridge, for some reason??
        // Let them complete the ritual anywhere
        if (!Dm.truthy(GLOB.areas_by_type[ritual_location]))
            ritual_location = null;
    }

    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:237
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        if (ritual_location != null)
        {
            var our_area = get_area(loc);
            if (!istype(our_area, ritual_location))
            {
                loc.balloon_alert(user, I18n.T(Tx.ritual_failed_must_be_in, Dm.initial(ritual_location, (area a) => a.name))); // "must be in bridge"
                return FALSE;
            }
        }

        return await base.recipe_snowflake_check(user, atoms, selected_atoms, loc);
    }

    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:246
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.on_finished_recipe(user, selected_atoms, loc);
        trigger(loc);
        RegisterSignal(user, COMSIG_MOVABLE_MOVED, nameof(on_move));
        RegisterSignal(user, COMSIG_LIVING_LIFE, nameof(on_life));
        user.client?.give_award(typeof(datum_award_achievement_misc_rust_ascension), user);
        var rust_spread_spell = Dm.locate<datum_action_cooldown_spell_aoe_rust_conversion>(user.actions);
        if (rust_spread_spell != null)
            rust_spread_spell.cooldown_time /= 2;
        return dot;
    }

    // I sure hope this doesn't have performance implications
    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:257
    public virtual void trigger(turf center = null)
    {
        float greatest_dist = 0;
        var turfs_to_transform = Dm.list();
        foreach (turf transform_turf in Dm.each<turf>(GLOB.station_turfs))
        {
            if (Dm.truthy(Dm.bitand(transform_turf.turf_flags, NO_RUST)))
                continue;
            float dist = Dm.num(get_dist(center, transform_turf));
            if (dist > greatest_dist)
                greatest_dist = dist;
            string key = Dm.text("[]", dist);
            if (!Dm.truthy(turfs_to_transform[key]))
                turfs_to_transform[key] = Dm.list();
            Dm.append((DmList)turfs_to_transform[key], transform_turf);
        }

        for (int iterator = 1; iterator <= greatest_dist; iterator++)
        {
            string key = Dm.text("[]", iterator);
            if (!Dm.truthy(turfs_to_transform[key]))
                continue;
            _addtimer(Dm.@new<datum_callback>(this, nameof(transform_area), turfs_to_transform[key]), (2 * SECONDS) * iterator, file: "code/modules/antagonists/heretic/knowledge/rust_lore.dm", line: 273);
        }
    }

    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:275
    public virtual void transform_area(DmList turfs = null)
    {
        turfs = (DmList)shuffle(turfs);
        int numturfs = turfs.Count;
        var first_third = turfs.Copy(1, round(numturfs * 0.33f));
        var second_third = turfs.Copy(round(numturfs * 0.33f), round(numturfs * 0.66f));
        var third_third = turfs.Copy(round(numturfs * 0.66f), numturfs);
        _addtimer(Dm.@new<datum_callback>(this, nameof(delay_transform_turfs), first_third), 5 * SECONDS, file: "code/modules/antagonists/heretic/knowledge/rust_lore.dm", line: 281);
        _addtimer(Dm.@new<datum_callback>(this, nameof(delay_transform_turfs), second_third), 5 * SECONDS * 0.33f, file: "code/modules/antagonists/heretic/knowledge/rust_lore.dm", line: 282);
        _addtimer(Dm.@new<datum_callback>(this, nameof(delay_transform_turfs), third_third), 5 * SECONDS * 0.66f, file: "code/modules/antagonists/heretic/knowledge/rust_lore.dm", line: 283);
    }

    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:285
    public virtual async DmTask delay_transform_turfs(DmList turfs = null)
    {
        foreach (turf turf in Dm.each<turf>(turfs))
            await turf.rust_heretic_act(RUST_RESISTANCE_ORGANIC); // tg: CHECK_TICK
    }

    /**
     * Signal proc for [COMSIG_MOVABLE_MOVED].
     *
     * Gives our heretic ([source]) buffs if they stand on rust.
     */
    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:296
    [SignalHandler]
    public virtual void on_move(mob_living source = null, atom old_loc = null, object dir = null, object forced = null, DmList old_locs = null)
    {
        if (Dm.truthy(source.is_touching_rust()))
        {
            if (Dm.num(immunities_active) == 0)
            {
                source.add_traits(conditional_immunities(), type);
                source.add_movespeed_mod_immunities(type, typeof(datum_movespeed_modifier_damage_slowdown));
                immunities_active = TRUE;
            }
        }
        else // If we're not on a rust turf, and we have given out our traits, nerf our guy
        {
            if (Dm.num(immunities_active) != 0)
            {
                source.remove_traits(conditional_immunities(), type);
                source.remove_movespeed_mod_immunities(type, typeof(datum_movespeed_modifier_damage_slowdown));
                immunities_active = FALSE;
            }
        }
    }

    /**
     * Signal proc for [COMSIG_LIVING_LIFE].
     *
     * Gradually heals the heretic ([source]) on rust.
     */
    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:312
    [SignalHandler]
    public virtual void on_life(mob_living source = null, object seconds_per_tick = null)
    {
        if (!Dm.truthy(source.is_touching_rust()))
            return;
        Waiting.NoSleep(heal_on_rust(source));
    }

    // The body of on_life: the damage procs are async
    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:317
    private async DmTask heal_on_rust(mob_living source)
    {
        bool need_mob_update = false;
        float base_heal_amt = 1 * DELTA_WORLD_TIME(SSmobs);
        need_mob_update |= Dm.truthy(await source.adjust_brute_loss(-base_heal_amt, updating_health: FALSE));
        need_mob_update |= Dm.truthy(await source.adjust_fire_loss(-base_heal_amt, updating_health: FALSE));
        need_mob_update |= Dm.truthy(await source.adjust_tox_loss(-base_heal_amt, updating_health: FALSE, forced: TRUE));
        need_mob_update |= Dm.truthy(await source.adjust_oxy_loss(-base_heal_amt, updating_health: FALSE));
        need_mob_update |= Dm.truthy(await source.adjust_stamina_loss(-base_heal_amt * 4, updating_stamina: FALSE));

        source.adjust_blood_volume(base_heal_amt, maximum: BLOOD_VOLUME_NORMAL);

        if (need_mob_update)
            await source.updatehealth();
    }
}

// tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:145
public partial class datum_heretic_knowledge_spell_area_conversion : datum_heretic_knowledge_spell
{
    // tg: code/modules/antagonists/heretic/knowledge/rust_lore.dm:174
    public override async DmTask on_gain(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_gain(user, our_heretic);
    }
}
