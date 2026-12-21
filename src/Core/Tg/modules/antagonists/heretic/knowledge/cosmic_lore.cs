// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/cosmic_lore.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The Path of Cosmos: the starting knowledge whose grasp star marks a victim, the blade upgrade with its combo and the Creator's Gift
// that hands the heretic a Star Gazer. The column and the knowledge that only grant a spell or the armour are data only and live from
// the generated block (the spells, the robes and the Star Gazer are in their own files).
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// Applies the effect of the mansus grasp when it hits a target.
// tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:60
public partial class datum_heretic_knowledge_limited_amount_starting_base_cosmic : datum_heretic_knowledge_limited_amount_starting
{
    // tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:61
    public override object on_mansus_grasp(mob_living source = null, mob_living target = null)
    {
        object dot = base.on_mansus_grasp(source, target);
        to_chat(target, span_danger(I18n.T("A cosmic ring appeared above your head!")));
        Waiting.NoSleep(target.apply_status_effect(typeof(datum_status_effect_star_mark), source));
        create_cosmic_field(get_turf(source), source);
        return dot;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:129
public partial class datum_heretic_knowledge_blade_upgrade_cosmic : datum_heretic_knowledge_blade_upgrade
{
    // tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:157
    public override object on_ranged_eldritch_blade(mob_living source = null, mob_living target = null, obj_item_melee_sickly_blade blade = null)
    {
        object dot = base.on_ranged_eldritch_blade(source, target, blade);
        if (!isliving(target) || Dm.num(get_dist(source, target)) > Dm.num(max_attack_range) || !Dm.truthy(target.has_status_effect(typeof(datum_status_effect_star_mark))))
            return dot;

        source.changeNext_move(blade.attack_speed);
        return Waiting.NoSleep(blade.attack__proc(target, source));
    }

    // tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:164
    public override async DmTask do_melee_effects(mob_living source = null, mob_living target = null, obj_item_melee_sickly_blade blade = null)
    {
        if (source == target || !isliving(target))
            return;

        await target.apply_status_effect(typeof(datum_status_effect_star_mark), source);
        if (combo_timer != null)
            deltimer(combo_timer);
        combo_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(reset_combo), source), Dm.num(combo_duration), TIMER_STOPPABLE, file: "code/modules/antagonists/heretic/knowledge/cosmic_lore.dm", line: 168);

        var second_target_resolved = second_target?.resolve() as mob_living;
        var third_target_resolved = third_target?.resolve() as mob_living;
        bool need_mob_update = Dm.truthy(await target.adjust_fire_loss(5, updating_health: FALSE));
        if (need_mob_update)
            await target.updatehealth();

        if (target == second_target_resolved || target == third_target_resolved)
        {
            reset_combo(source);
            return;
        }
        if (target.mind != null && !Dm.eq(target.stat, DEAD))
            combo_counter = Dm.num(combo_counter) + 1;

        if (second_target_resolved != null)
        {
            Dm.@new<obj_effect_temp_visual_cosmic_explosion>(get_turf(second_target_resolved));
            playsound(get_turf(second_target_resolved), Dm.resource("sound/effects/magic/cosmic_energy.ogg"), 25, FALSE);
            need_mob_update = Dm.truthy(await second_target_resolved.adjust_fire_loss(14, updating_health: FALSE));
            if (need_mob_update)
                await second_target_resolved.updatehealth();

            if (third_target_resolved != null)
            {
                Dm.@new<obj_effect_temp_visual_cosmic_domain>(get_turf(third_target_resolved));
                playsound(get_turf(third_target_resolved), Dm.resource("sound/effects/magic/cosmic_energy.ogg"), 50, FALSE);
                need_mob_update = Dm.truthy(await third_target_resolved.adjust_fire_loss(28, updating_health: FALSE));
                if (need_mob_update)
                    await third_target_resolved.updatehealth();

                if (Dm.eq(combo_counter, 3))
                {
                    if (target.mind != null && !Dm.eq(target.stat, DEAD))
                    {
                        increase_combo_duration();
                        await source.AddElement(cosmic_trail_based_on_passive(source), typeof(obj_effect_forcefield_cosmic_field_fast));
                    }
                }
            }
            third_target = second_target;
        }
        second_target = WEAKREF(target) as datum_weakref;
    }

    /// Resets the combo.
    // tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:204
    public virtual void reset_combo(mob_living source = null)
    {
        second_target = null;
        third_target = null;
        source.RemoveElement(cosmic_trail_based_on_passive(source), typeof(obj_effect_forcefield_cosmic_field_fast));
        combo_duration = combo_duration_amount;
        combo_counter = 0;
        Dm.@new<obj_effect_temp_visual_cosmic_cloud>(get_turf(source));
        if (combo_timer != null)
            deltimer(combo_timer);
    }

    /// Increases the combo duration.
    // tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:216
    public virtual void increase_combo_duration()
    {
        if (Dm.num(combo_duration) < Dm.num(max_combo_duration))
            combo_duration = Dm.num(combo_duration) + Dm.num(increase_amount);
    }
}

// tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:233
public partial class datum_heretic_knowledge_ultimate_cosmic_final : datum_heretic_knowledge_ultimate
{
    /// A static list of command we can use with our mob.
    // tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:243
    private static DmList star_gazer_commands => TgState.Current.datum_heretic_knowledge_ultimate_cosmic_final__star_gazer_commands ??= Dm.list(
        typeof(datum_pet_command_idle),
        typeof(datum_pet_command_free),
        typeof(datum_pet_command_follow),
        typeof(datum_pet_command_attack_star_gazer));

    /// List of traits given once ascended
    // tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:249
    private static DmList ascended_traits => TgState.Current.datum_heretic_knowledge_ultimate_cosmic_final__ascended_traits ??= Dm.list(
        TRAIT_RESISTLOWPRESSURE, TRAIT_RESISTHIGHPRESSURE, TRAIT_RESISTCOLD, TRAIT_RESISTHEAT, TRAIT_XRAY_VISION);

    /// List of traits given to our cute lil guy
    // tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:251
    private static DmList stargazer_traits => TgState.Current.datum_heretic_knowledge_ultimate_cosmic_final__stargazer_traits ??= Dm.list(
        TRAIT_RESISTLOWPRESSURE, TRAIT_RESISTHIGHPRESSURE, TRAIT_RESISTCOLD, TRAIT_RESISTHEAT, TRAIT_BOMBIMMUNE, TRAIT_XRAY_VISION);

    // tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:253
    public override object is_valid_sacrifice(mob_living_carbon_human sacrifice = null)
    {
        object dot = base.is_valid_sacrifice(sacrifice);
        if (!Dm.truthy(dot))
            return FALSE;

        return Dm.truthy(sacrifice.has_status_effect(typeof(datum_status_effect_star_mark))) ? TRUE : FALSE;
    }

    // tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:257
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.on_finished_recipe(user, selected_atoms, loc);
        user.add_traits(ascended_traits, type);

        if (user is mob_living_carbon_human ascended_human)
        {
            var heretic_eyes = ascended_human.get_organ_slot(ORGAN_SLOT_EYES) as obj_item_organ_eyes;
            if (heretic_eyes != null)
                heretic_eyes.color_cutoffs = Dm.list(30, 30, 30);
            ascended_human.update_sight();
        }

        var star_gazer_mob = Dm.@new<mob_living_basic_heretic_summon_star_gazer>(loc, user);
        star_gazer_mob.maxHealth = INFINITY;
        star_gazer_mob.health = INFINITY;
        await user.AddComponent(typeof(datum_component_death_linked), star_gazer_mob);
        await star_gazer_mob.AddComponent(typeof(datum_component_obeys_commands), star_gazer_commands, Dm.named("radial_menu_offset", Dm.list(30, 0)), Dm.named("radial_menu_lifetime", 15 * SECONDS), Dm.named("radial_relative_to_user", TRUE));
        await star_gazer_mob.befriend(user);
        var commands_action = Dm.@new<datum_action_cooldown_open_mob_commands>();
        await commands_action.Grant(user, star_gazer_mob);
        var star_touch_spell = Dm.locate<datum_action_cooldown_spell_touch_star_touch>(user.actions);
        if (star_touch_spell != null)
        {
            star_touch_spell.set_star_gazer(star_gazer_mob);
            star_touch_spell.ascended = TRUE;
        }
        star_gazer_mob.add_traits(stargazer_traits, type);
        star_gazer_mob.leash_to(star_gazer_mob, user);
        var heretic_datum = user.mind.has_antag_datum(typeof(datum_antagonist_heretic)) as datum_antagonist_heretic;
        var blade_upgrade = heretic_datum.get_knowledge(typeof(datum_heretic_knowledge_blade_upgrade_cosmic)) as datum_heretic_knowledge_blade_upgrade_cosmic;
        blade_upgrade.combo_duration = 10 * SECONDS;
        blade_upgrade.combo_duration_amount = 10 * SECONDS;
        blade_upgrade.max_combo_duration = 30 * SECONDS;
        blade_upgrade.increase_amount = 2 * SECONDS;
        blade_upgrade.max_attack_range = 3;
        var cosmic_expansion_spell = Dm.locate<datum_action_cooldown_spell_conjure_cosmic_expansion>(user.actions);
        if (cosmic_expansion_spell != null)
            cosmic_expansion_spell.ascended = TRUE;
        var replace_gazer = Dm.@new<datum_action_cooldown_mob_cooldown_replace_star_gazer>(this);
        await replace_gazer.Grant(user);
        replace_gazer.bad_dog = WEAKREF(star_gazer_mob) as datum_weakref;
        return dot;
    }
}

/// Replace an annoying griefer you were paired up to with a different but probably no less annoying player.
// tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:303
public partial class datum_action_cooldown_mob_cooldown_replace_star_gazer : datum_action_cooldown_mob_cooldown
{
    // tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:319
    public override async DmTask<object> Activate(atom target = null)
    {
        StartCooldown(5 * MINUTES);
        var to_reset = bad_dog?.resolve() as mob_living;
        to_chat(owner, span_mansus(I18n.T("You prompt [] to shift it's personality...", to_reset)));
        var chosen_one = await SSpolling.poll_ghost_candidates(
            I18n.T("Do you want to play as []'s []?", span_danger(Dm.text("[]", (owner as mob).real_name)), span_notice(Dm.str(to_reset.name))),
            check_jobban: ROLE_PAI, poll_time: 10 * SECONDS, alert_pic: to_reset, jump_target: owner, role_name_text: to_reset.name, amount_to_pick: 1) as mob;
        if (chosen_one == null)
        {
            to_chat(owner, span_mansus(I18n.T("Your request to shift []'s personality appears to have been denied... Looks like you're stuck with it for now.", to_reset)));
            StartCooldown();
            return FALSE;
        }
        to_chat(to_reset, span_mansus(I18n.T("Your summoner reset you, and your body was taken over by a ghost. Looks like they weren't happy with your performance.")));
        to_chat(owner, span_mansus(I18n.T("The mind of [] has twisted itself to suit you better.", to_reset)));
        message_admins(Dm.text("[] has taken control of ([])", key_name_admin(chosen_one), ADMIN_LOOKUPFLW(to_reset)));
        to_reset.ghostize(FALSE);
        to_reset.PossessByPlayer(chosen_one.key);
        StartCooldown();
        return TRUE;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:243
    internal DmList datum_heretic_knowledge_ultimate_cosmic_final__star_gazer_commands;
    // tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:249
    internal DmList datum_heretic_knowledge_ultimate_cosmic_final__ascended_traits;
    // tg: code/modules/antagonists/heretic/knowledge/cosmic_lore.dm:251
    internal DmList datum_heretic_knowledge_ultimate_cosmic_final__stargazer_traits;
}
