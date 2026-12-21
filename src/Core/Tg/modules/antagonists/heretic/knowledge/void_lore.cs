// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/void_lore.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The Path of Void: its starting knowledge with the mark and the grasp's silence, the Void Prison and Hollow Weave rituals (both need a
// sub-zero floor), the Seeking Blade, the Void Conduit and the ascension with its storm. The column, Void Phase, Void Pull and the
// ritual data are the generated block.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// The sub-zero check the three void rituals share: an open turf at or below freezing.
// tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:60-70 (the same lines are repeated in the armour and the ascension)
public static class VoidRitual
{
    public static bool cold_enough(mob_living user, turf loc)
    {
        if (!isopenturf(loc))
        {
            loc.balloon_alert(user, I18n.T("ritual failed, invalid location!"));
            return false;
        }

        var our_turf = (turf_open)loc;
        if (Dm.num(our_turf.GetTemperature()) > T0C)
        {
            loc.balloon_alert(user, I18n.T("ritual failed, not cold enough!"));
            return false;
        }
        return true;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:49
public partial class datum_heretic_knowledge_limited_amount_starting_base_void : datum_heretic_knowledge_limited_amount_starting
{
    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:69
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        if (!VoidRitual.cold_enough(user, loc))
            return FALSE;
        return await base.recipe_snowflake_check(user, atoms, selected_atoms, loc);
    }

    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:80
    public override object on_mansus_grasp(mob_living source = null, mob_living target = null)
    {
        object dot = base.on_mansus_grasp(source, target);

        if (!iscarbon(target))
            return dot;

        var carbon_target = (mob_living_carbon)target;
        Waiting.NoSleep(carbon_target.adjust_silence(10 * SECONDS));
        Waiting.NoSleep(carbon_target.apply_status_effect(typeof(datum_status_effect_void_chill), 2));
        return dot;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:104
public partial class datum_heretic_knowledge_void_prison : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:128
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.recipe_snowflake_check(user, atoms, selected_atoms, loc);
        foreach (obj_structure_closet closet in Dm.each<obj_structure_closet>(atoms))
        {
            if (Dm.truthy(is_type_in_list(closet, closet_blacklist)))
                Dm.remove(atoms, closet);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:134
    public override async DmTask cleanup_atoms(DmList selected_atoms = null)
    {
        foreach (obj_structure_closet closet in Dm.each<obj_structure_closet>(selected_atoms))
            await closet.dump_contents();

        await base.cleanup_atoms(selected_atoms);
    }
}

// tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:140
public partial class datum_heretic_knowledge_armor_void : datum_heretic_knowledge_armor
{
    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:155
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        if (!VoidRitual.cold_enough(user, loc))
            return FALSE;
        return await base.recipe_snowflake_check(user, atoms, selected_atoms, loc);
    }
}

// tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:186
public partial class datum_heretic_knowledge_blade_upgrade_void : datum_heretic_knowledge_blade_upgrade
{
    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:195
    public override async DmTask do_melee_effects(mob_living source = null, mob_living target = null, obj_item_melee_sickly_blade blade = null)
    {
        if (source == target || !isliving(target))
            return;

        await target.apply_status_effect(typeof(datum_status_effect_void_chill), 2);
    }

    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:201
    public override async DmTask do_ranged_effects(mob_living user = null, atom target = null, obj_item_melee_sickly_blade blade = null)
    {
        if (!isliving(target))
            return;
        var living_target = (mob_living)target;
        if (!Dm.truthy(living_target.has_status_effect(typeof(datum_status_effect_eldritch))))
            return;

        object dir = angle2dir(Dm.num(dir2angle(get_dir(user, target))) + 180);
        await user.forceMove(get_step(target, Dm.num(dir)));

        Waiting.Detach(follow_up_attack(user, living_target, blade)); // INVOKE_ASYNC
    }

    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:212
    public virtual async DmTask follow_up_attack(mob_living user = null, mob_living target = null, obj_item_melee_sickly_blade blade = null)
    {
        await blade.melee_attack_chain(user, target);
    }
}

// tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:215
public partial class datum_heretic_knowledge_void_conduit : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:230
    public override async DmTask on_gain(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_gain(user, our_heretic);
        RegisterSignal(user, COMSIG_HERETIC_BLADE_PREATTACK, nameof(on_blade_preattack));
    }

    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:234
    public override async DmTask on_lose(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_lose(user, our_heretic);
        UnregisterSignal(user, COMSIG_HERETIC_BLADE_PREATTACK);
    }

    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:238
    public virtual bool is_valid_turf(turf_open affected_turf = null)
    {
        // space is the obvious one, snow is for icebox
        if (isspaceturf(affected_turf) || issnowturf(affected_turf))
            return true;
        // works in any vacuum as a backup
        var air = Waiting.NoSleep(affected_turf.return_air()) as datum_gas_mixture;
        if (air != null && Dm.num(air.return_pressure()) <= 0)
            return true;
        return false;
    }

    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:247
    public virtual object is_valid_turf_callback(turf_open affected_turf = null, mob_living source = null, obj_item sword = null)
    {
        if (!Dm.truthy(source.is_holding(sword)))
            return FALSE;
        if (!is_valid_turf(affected_turf))
            return FALSE;
        if (Dm.num(affected_turf.GetTemperature()) > T0C)
            return FALSE;
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:256
    [SignalHandler]
    public virtual object on_blade_preattack(mob_living source = null, atom target = null, obj_item sword = null)
    {
        if (!isopenturf(target))
            return NONE;

        var affected_turf = (turf_open)target;
        if (!is_valid_turf(affected_turf))
            return NONE;

        if (Dm.num(affected_turf.GetTemperature()) <= T0C)
        {
            Waiting.Detach(create_conduit(affected_turf, source, sword)); // INVOKE_ASYNC
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }

        to_chat(source, span_mansus(I18n.T("[] hums with power, but [] is not cold enough to create a conduit!", sword, target)));
        return NONE;
    }

    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:271
    public virtual async DmTask create_conduit(turf_open affected_turf = null, mob_living source = null, obj_item sword = null)
    {
        playsound(source, Dm.resource("sound/effects/cloth_rip.ogg"), 50, TRUE); // funny thing is, can't hear sound in a vacuum
        to_chat(source, span_mansus(I18n.T("You plunge [] deep into [], trying to rip open a conduit to the void!", sword, affected_turf)));
        source.visible_message(
            span_hypnophrase(I18n.T("[] plunges [] [] into [] - [], a dark energy begins to flow from the site!", source, source.p_their(), sword.name, affected_turf,
                isspaceturf(affected_turf) ? I18n.T("but instead of nothing happening") : I18n.T("contrary to what you expected"))),
            ignored_mobs: source);
        var animation = Dm.@new<obj_effect_temp_visual_void_conduit_opening>(affected_turf);
        if (!Dm.truthy(await do_after(source, 5 * SECONDS, affected_turf, extra_checks: Dm.@new<datum_callback>(this, nameof(is_valid_turf_callback), affected_turf, source, sword))))
        {
            animate(animation, Dm.named("alpha", 0), Dm.named("time", 1 * SECONDS));
            _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), animation), 1 * SECONDS, file: "code/modules/antagonists/heretic/knowledge/void_lore.dm", line: 285); // QDEL_IN
            return;
        }
        to_chat(source, span_mansus(I18n.T("The conduit opens, releasing a storm of void energy! [] shatters into a million tiny shards!", sword)));
        source.visible_message(
            span_hypnophrase(I18n.T("A conduit to the void opens, releasing a storm of void energy!")),
            ignored_mobs: source);
        Dm.@new<obj_structure_void_conduit>(affected_turf);
        await source.dropItemToGround(sword);
        qdel(sword);
        playsound(source, SFX_SHATTER, 50, FALSE);
    }
}

// tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:293
public partial class datum_heretic_knowledge_ultimate_void_final : datum_heretic_knowledge_ultimate
{
    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:318
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        if (!VoidRitual.cold_enough(user, loc))
            return FALSE;
        return await base.recipe_snowflake_check(user, atoms, selected_atoms, loc);
    }

    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:329
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.on_finished_recipe(user, selected_atoms, loc);
        user.add_traits(Dm.list(TRAIT_RESISTLOWPRESSURE, TRAIT_NEGATES_GRAVITY, TRAIT_MOVE_FLYING, TRAIT_FREE_HYPERSPACE_MOVEMENT), type);

        // Let's get this show on the road!
        sound_loop = Dm.@new<datum_looping_sound_void_loop>(user, TRUE, TRUE);
        RegisterSignal(user, COMSIG_LIVING_LIFE, nameof(on_life));
        RegisterSignal(user, COMSIG_ATOM_PRE_BULLET_ACT, nameof(hit_by_projectile));
        RegisterSignals(user, Dm.list(COMSIG_LIVING_DEATH, COMSIG_QDELETING), nameof(on_death));
        heavy_storm = Dm.@new<datum_proximity_monitor_advanced_void_storm>(user, 10);
        if (ishuman(user))
        {
            var ascended_human = (mob_living_carbon_human)user;
            var heretic_eyes = ascended_human.get_organ_slot(ORGAN_SLOT_EYES) as obj_item_organ_eyes;
            if (heretic_eyes != null)
                heretic_eyes.color_cutoffs = Dm.list(30, 30, 30);
            ascended_human.update_sight();
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:346
    public override async DmTask on_lose(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        on_death(); // Losing is pretty much dying. I think
        await DmTask.CompletedTask;
    }

    /**
     * Signal proc for [COMSIG_LIVING_LIFE].
     *
     * Any non-heretics nearby the heretic ([source])
     * are constantly silenced and battered by the storm.
     *
     * Also starts storms in any area that doesn't have one.
     */
    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:357
    [SignalHandler]
    public virtual void on_life(mob_living source = null, object seconds_per_tick = null)
    {
        foreach (atom thing_in_range in Dm.each<atom>(range(10, source)))
        {
            if (thing_in_range is mob_living_carbon close_carbon)
            {
                if (Dm.truthy(close_carbon.can_block_magic()))
                    continue;
                if (IS_HERETIC_OR_MONSTER(close_carbon))
                {
                    Waiting.NoSleep(close_carbon.apply_status_effect(typeof(datum_status_effect_void_conduit)));
                    continue;
                }
                Waiting.NoSleep(close_carbon.adjust_silence_up_to(2 * SECONDS, 20 * SECONDS));
                Waiting.NoSleep(close_carbon.apply_status_effect(typeof(datum_status_effect_void_chill), 1));
                Waiting.NoSleep(close_carbon.adjust_eye_blur(rand(0 * SECONDS, 2 * SECONDS)));
                close_carbon.adjust_bodytemperature(-30 * TEMPERATURE_DAMAGE_COEFFICIENT);
            }

            if (thing_in_range is obj_machinery_door || thing_in_range is obj_structure_door_assembly)
                Waiting.NoSleep(((obj)thing_in_range).take_damage(rand(60, 80)));

            if (thing_in_range is obj_structure_window || thing_in_range is obj_structure_grille)
                Waiting.NoSleep(((obj)thing_in_range).take_damage(rand(20, 40)));

            if (thing_in_range is turf affected_turf)
            {
                var environment = Waiting.NoSleep(affected_turf.return_air()) as datum_gas_mixture;
                if (environment != null)
                    environment.temperature = Dm.num(environment.temperature) * 0.9f;
            }
        }

        // Telegraph the storm in every area on the station.
        var station_levels = SSmapping.levels_by_trait(ZTRAIT_STATION);
        if (storm == null)
        {
            storm = Dm.@new<datum_weather_void_storm>(station_levels);
            storm.telegraph();
        }
    }

    /**
     * Signal proc for [COMSIG_LIVING_DEATH].
     *
     * Stop the storm when the heretic passes away.
     */
    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:393
    [SignalHandler]
    public virtual void on_death(datum source = null)
    {
        if (sound_loop != null)
            sound_loop.stop();
        if (storm != null)
        {
            storm.end();
            qdel(storm);
            storm = null;
        }
        if (heavy_storm != null)
        {
            qdel(heavy_storm);
            heavy_storm = null;
        }
        if (source != null)
            UnregisterSignal(source, Dm.list(COMSIG_LIVING_LIFE, COMSIG_ATOM_PRE_BULLET_ACT, COMSIG_LIVING_DEATH, COMSIG_QDELETING));
    }

    /// Few checks to determine if we can deflect bullets
    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:410
    public virtual bool can_deflect(mob_living ascended_heretic = null)
    {
        if (!Dm.truthy(Dm.bitand(ascended_heretic.mobility_flags, MOBILITY_USE)))
            return false;
        if (!isturf(ascended_heretic.loc))
            return false;
        return true;
    }

    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:417
    [SignalHandler]
    public virtual object hit_by_projectile(mob_living ascended_heretic = null, obj_projectile hitting_projectile = null, object def_zone = null)
    {
        if (!can_deflect(ascended_heretic))
            return NONE;

        ascended_heretic.visible_message(
            span_danger(I18n.T("The void storm surrounding [] deflects []!", ascended_heretic, hitting_projectile)),
            span_userdanger(I18n.T("The void storm protects you from []!", hitting_projectile)));
        playsound(ascended_heretic, SFX_VOID_DEFLECT, 75, TRUE);
        hitting_projectile.firer = ascended_heretic;
        if (prob(75))
            hitting_projectile.set_angle(get_angle(hitting_projectile.firer as atom, hitting_projectile.fired_from as atom));
        else
            hitting_projectile.set_angle(rand(0, 360)); //SHING
        return COMPONENT_BULLET_PIERCED;
    }
}
