// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/fire_blast.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_fire_blast;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/fire_blast.dm:1
public partial class datum_action_cooldown_spell_charged_beam_fire_blast : datum_action_cooldown_spell_charged_beam
{
    // tg: code/modules/antagonists/heretic/magic/fire_blast.dm:27
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        object dot = await base.Grant(grant_to, __extra);
        RegisterSignal(grant_to, COMSIG_FIRE_STACKS_UPDATED, nameof(update_status_on_signal));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/fire_blast.dm:31
    public override async DmTask Remove(mob remove_from = null)
    {
        await base.Remove(remove_from);
        UnregisterSignal(remove_from, COMSIG_FIRE_STACKS_UPDATED);
    }

    // tg: code/modules/antagonists/heretic/magic/fire_blast.dm:35
    public override void apply_button_overlay(atom_movable_screen_movable_action_button current_button = null, float? force = null)
    {
        base.apply_button_overlay(current_button, force);
        // Put an active border whenever our spell is able to be casted empowered
        if (owner is not mob_living_carbon_human human_owner)
            return;
        if (human_owner.wear_suit is not obj_item_clothing_suit_hooded_cultrobes_eldritch_ash)
            return;
        if (Dm.num(human_owner.fire_stacks) <= 3)
            return;

        current_button.cut_overlay(current_button.button_overlay);
        current_button.button_overlay = mutable_appearance(icon: overlay_icon, icon_state: "bg_spell_border_active_green") as mutable_appearance;
        current_button.add_overlay(current_button.button_overlay);
    }

    // tg: code/modules/antagonists/heretic/magic/fire_blast.dm:50
    public override async DmTask<object> before_cast(atom cast_on = null)
    {
        empowered_cast = FALSE;
        channel_time = Dm.initial(this, (datum_action_cooldown_spell_charged_beam_fire_blast p) => p.channel_time);
        // Wearing Ash heretic armor empowers your spells if you have over 3 fire stacks
        if (owner is not mob_living_carbon_human human_owner)
            return await base.before_cast(cast_on);
        if (Dm.num(human_owner.fire_stacks) <= 3)
            return await base.before_cast(cast_on);
        if (human_owner.wear_suit is not obj_item_clothing_suit_hooded_cultrobes_eldritch_ash)
            return await base.before_cast(cast_on);
        empowered_cast = TRUE;
        channel_time = 0.1f * SECONDS;
        human_owner.extinguish_mob();
        return await base.before_cast(cast_on);
    }

    // tg: code/modules/antagonists/heretic/magic/fire_blast.dm:66
    public override async DmTask<object> cast(atom cast_on = null)
    {
        var caster = get_caster_from_target(cast_on) as mob_living;
        if (caster != null)
        {
            // Caster becomes fireblasted, but in a good way - heals damage over time
            await caster.apply_status_effect(typeof(datum_status_effect_fire_blasted), beam_duration, -2);
        }
        return await base.cast(cast_on);
    }

    // tg: code/modules/antagonists/heretic/magic/fire_blast.dm:73
    public override async DmTask send_beam(atom origin = null, atom to_beam_atom = null, object bounces = null, params object[] __extra)
    {
        var to_beam = (mob_living_carbon)to_beam_atom;
        bounces ??= max_beam_bounces;
        // Send a beam from the origin to the hit mob
        origin.Beam(to_beam, icon_state: "solar_beam", time: beam_duration, beam_type: typeof(obj_effect_ebeam_reacting_fire));

        // If they block the magic, the chain wont necessarily stop,
        // but likely will (due to them not catching on fire)
        if (Dm.truthy(to_beam.can_block_magic(antimagic_flags)))
        {
            to_beam.visible_message(
                span_warning(I18n.T(Tx.absorbs_the_spell_remaining_unharmed, to_beam)),
                span_userdanger(I18n.T(Tx.you_absorb_the_spell_remaining_unharmed)));
            // Apply status effect but with no overlay
            await to_beam.apply_status_effect(typeof(datum_status_effect_fire_blasted));
        }
        // Otherwise, if unblocked apply the damage and set them up
        else
        {
            await to_beam.apply_damage(20, BURN, wound_bonus: 5);
            await to_beam.adjust_fire_stacks(Dm.truthy(empowered_cast) ? 6 : 3);
            to_beam.ignite_mob();
            // Apply the fire blast status effect to show they got blasted
            await to_beam.apply_status_effect(typeof(datum_status_effect_fire_blasted), beam_duration * 0.5f);
        }

        // We can keep bouncing, try to continue the chain
        if (Dm.num(bounces) >= 1)
        {
            playsound(to_beam, sound, 50, TRUE, extrarange: -1);
            // Chain continues shortly after. If they extinguish themselves in this time, the chain will stop anyways.
            _addtimer(Dm.@new<datum_callback>(this, nameof(continue_beam), to_beam, bounces), beam_duration * 0.5f, file: "code/modules/antagonists/heretic/magic/fire_blast.dm", line: 99);
        }
        else
        {
            playsound(to_beam, sound, 50, TRUE, frequency: 12000);
            // We hit the maximum chain length, apply a bonus for managing it
            Dm.@new<obj_effect_temp_visual_fire_blast_bonus>(to_beam.loc);
            foreach (mob_living nearby_living in Dm.each<mob_living>(range(1, to_beam)))
            {
                if (IS_HERETIC_OR_MONSTER(nearby_living) || nearby_living == owner)
                    continue;
                await nearby_living.Knockdown(0.8f * SECONDS);
                await nearby_living.apply_damage(15, BURN, wound_bonus: 5);
                await nearby_living.adjust_fire_stacks(Dm.truthy(empowered_cast) ? 4 : 2);
                nearby_living.ignite_mob();
            }
        }
    }

    /// Timer callback to continue the chain, calling send_fire_bream recursively.
    // tg: code/modules/antagonists/heretic/magic/fire_blast.dm:114
    public virtual async DmTask continue_beam(mob_living_carbon beamed = null, object bounces = null)
    {
        // We will only continue the chain if we exist, are still on fire, and still have the status effect
        if (QDELETED(beamed) || !Dm.truthy(beamed.on_fire) || beamed.has_status_effect(typeof(datum_status_effect_fire_blasted)) == null)
            return;
        // We fulfilled the conditions, get the next target
        var to_beam_next = await get_target(beamed) as mob_living_carbon;
        if (to_beam_next == null) // No target = no chain
            return;

        // Chain again! Recursively
        await send_beam(beamed, to_beam_next, Dm.num(bounces) - 1);
    }

    /// Pick a carbon mob in a radius around us that we can reach.
    /// Mobs on fire will have priority and be targeted over others.
    /// Returns null or a carbon mob.
    // tg: code/modules/antagonists/heretic/magic/fire_blast.dm:129
    public override async DmTask<object> get_target(atom center = null)
    {
        DmList possibles = Dm.list();
        DmList priority_possibles = Dm.list();
        foreach (mob_living_carbon to_check in Dm.each<mob_living_carbon>(view(target_radius, center)))
        {
            if (to_check == center || to_check == owner)
                continue;
            if (to_check.has_status_effect(typeof(datum_status_effect_fire_blasted)) != null) // Already blasted
                continue;
            if (IS_HERETIC_OR_MONSTER(to_check))
                continue;
            if (!Dm.truthy(length(await get_path_to(center as atom_movable, to_check, max_distance: target_radius, simulated_only: FALSE))))
                continue;

            Dm.append(possibles, to_check);
            if (Dm.truthy(to_check.on_fire) && !Dm.eq(to_check.stat, DEAD))
                Dm.append(priority_possibles, to_check);
        }

        if (!Dm.truthy(length(possibles)))
            return null;

        return Dm.truthy(length(priority_possibles)) ? pick(priority_possibles) : pick(possibles);
    }
}

/**
 * Status effect applied when someone's hit by the fire blast.
 *
 * Applies an overlay, then causes a damage over time (or heal over time)
 */
// tg: code/modules/antagonists/heretic/magic/fire_blast.dm:166
public partial class datum_status_effect_fire_blasted : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/magic/fire_blast.dm:166
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        animate_duration = Dm.num(Dm.arg(__extra, 0) ?? -1);
        tick_damage = Dm.num(Dm.arg(__extra, 1) ?? 1);
        return await base.on_creation(new_owner, __extra);
    }

    // tg: code/modules/antagonists/heretic/magic/fire_blast.dm:171
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        if (Dm.truthy(owner.on_fire) && animate_duration > 0 * SECONDS)
        {
            var warning_sign = mutable_appearance(Dm.resource("icons/effects/effects.dmi"), "blessed", BELOW_MOB_LAYER);
            var warning = owner.flick_overlay_view(warning_sign, Dm.initial(typeof(datum_status_effect_fire_blasted), (datum_status_effect_fire_blasted p) => p.duration)) as atom_movable;
            warning.alpha = 50;
            animate(warning, Dm.named("alpha", 255), Dm.named("time", animate_duration));
        }

        await DmTask.CompletedTask;
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/magic/fire_blast.dm:180
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        float seconds = Dm.num(seconds_between_ticks);
        await owner.adjust_fire_loss(tick_damage * seconds);
        await owner.adjust_stamina_loss(2 * tick_damage * seconds);
        return null;
    }
}

// The beam fireblast spits out, causes people to walk through it to be on fire
// tg: code/modules/antagonists/heretic/magic/fire_blast.dm:196
public partial class obj_effect_ebeam_reacting_fire : obj_effect_ebeam_reacting
{
    // tg: code/modules/antagonists/heretic/magic/fire_blast.dm:188
    public override void beam_entered(atom_movable entered = null)
    {
        base.beam_entered(entered);
        if (entered is not mob_living living_entered)
            return;
        if (IS_HERETIC_OR_MONSTER(living_entered) || living_entered.has_status_effect(typeof(datum_status_effect_fire_blasted)) != null)
            return;
        Waiting.NoSleep(living_entered.apply_damage(10, BURN, wound_bonus: 5));
        Waiting.NoSleep(living_entered.adjust_fire_stacks(2));
        living_entered.ignite_mob();
        // Apply the fireblasted effect - no overlay
        Waiting.NoSleep(living_entered.apply_status_effect(typeof(datum_status_effect_fire_blasted)));
    }
}
