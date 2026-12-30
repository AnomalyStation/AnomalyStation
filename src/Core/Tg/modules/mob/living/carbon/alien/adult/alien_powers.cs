// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/carbon/alien/adult/alien_powers.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_carbon_alien_adult_alien_powers;

namespace Anomaly.Core.Tg;

// The whole file: the carbon's plasma vessel helpers (gaps P6, D298: the implantable thrusters read them, :381-395) and (gaps X5,
// D333) the xenomorphs' powers: weeds, whisper, plasma transfer, the corrosive acid, the neurotoxin spit, the resin shapes, the
// sentinel's sneak and the regurgitation. The var blocks are generated (D111).

/*NOTES:
These are general powers. Specific powers are stored under the appropriate alien creature type.
*/

/*Alien spit now works like a taser shot. It won't home in on the target but will act the same once it does hit.
Doesn't work on other aliens/AI.*/

// tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:9
public partial class datum_action_cooldown_alien : datum_action_cooldown
{
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:20
    [DmParams("Target")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        //not free
        if (plasma_cost != 0)
            name = I18n.Kept(Tx.p, Dm.initial(this, (datum_action p) => p.name), plasma_cost);
    }

    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:26
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        feedback ??= FALSE;
        object dot = await base.IsAvailable(feedback);
        if (!Dm.truthy(dot))
            return FALSE;
        if (!iscarbon(owner))
            return FALSE;
        mob_living_carbon carbon_owner = owner as mob_living_carbon;
        if (Dm.num(carbon_owner.getPlasma()) < plasma_cost)
            return FALSE;

        return TRUE;
    }

    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:38
    public override async DmTask<object> PreActivate(atom target = null)
    {
        // Parent calls Activate(), so if parent returns TRUE,
        // it means the activation happened successfuly by this point
        object dot = await base.PreActivate(target);
        if (!Dm.truthy(dot))
            return FALSE;
        // Xeno actions like "evolve" may result in our action (or our alien) being deleted
        // In that case, we can just exit now as a "success"
        if (QDELETED(this) || QDELETED(owner))
            return TRUE;

        mob_living_carbon carbon_owner = owner as mob_living_carbon;
        await carbon_owner.adjustPlasma(-plasma_cost);
        // It'd be really annoying if click-to-fire actions stayed active,
        // even if our plasma amount went under the required amount.
        if (Dm.truthy(click_to_activate) && Dm.num(carbon_owner.getPlasma()) < plasma_cost)
            await unset_click_ability(owner, refund_cooldown: FALSE);

        return TRUE;
    }
}

// tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:58
public partial class datum_action_cooldown_alien_make_structure : datum_action_cooldown_alien
{
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:62
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        feedback ??= FALSE;
        object dot = await base.IsAvailable(feedback);
        if (!Dm.truthy(dot))
            return FALSE;
        if (!isturf(owner.loc) || isspaceturf(owner.loc))
            return FALSE;

        return TRUE;
    }

    /// <summary>
    /// DEVIATION(DV1714): where the structure is made. tg makes it on the alien's own turf; in first person it is made where the alien aims, as a
    /// stack's recipe is built (<c>obj_item_stack.build_location</c>, DV65: the aimed turf or the open one next to the alien toward it), weeds
    /// under the alien too when it looks down. Space stays out, as tg keeps the alien standing in space from building. The queen, 3 m tall
    /// (DV1713), reaches the level above too where only open space is over her: the floor up there over her or next to that, and the open space
    /// over a resin structure she aims at, so she stacks a wall on a wall (anchored, it does not fall: tg's <c>can_z_move</c>).
    /// </summary>
    public turf build_turf()
    {
        if (UpperReach() is turf up)
            return up;
        turf aimed = get_turf(obj_item_stack.build_location(owner));
        return aimed == null || isspaceturf(aimed) ? owner.loc as turf : aimed;
    }

    // the queen's aimed floor on the level above: open space over her (no low roof), the aimed turf (or the open space over an aimed resin
    // structure) a floor at most a tile off the turf over her
    private turf UpperReach()
    {
        if (owner is not mob_living_carbon_alien_adult_royal_queen || owner.loc is not turf here || owner.client?.dm_aim_turf is not turf aimed
            || aimed.gc_destroyed != null || LocomotionSeam.IsCovered(World.Current, (int)here.x, (int)here.y, (int)here.z) || GET_TURF_ABOVE(here) is not turf over)
            return null;
        // a resin structure aimed at on her own level: the open space over it, to stack on it
        if (aimed.z == here.z && Dm.locate_type(typeof(obj_structure_alien_resin), aimed) != null && GET_TURF_ABOVE(aimed) is turf_open_openspace stack)
            aimed = stack;
        else if (aimed.z != over.z || aimed is turf_open_openspace)
            return null;
        if (Math.Abs(Dm.num(aimed.x) - Dm.num(over.x)) > 1 || Math.Abs(Dm.num(aimed.y) - Dm.num(over.y)) > 1)
            return null;
        return aimed is turf_open && !isspaceturf(aimed) ? aimed : null;
    }

    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:71
    public override async DmTask<object> PreActivate(atom target = null)
    {
        if (!Dm.truthy(check_for_duplicate()))
            return FALSE;

        if (!Dm.truthy(await check_for_vents()))
            return FALSE;

        return await base.PreActivate(target);
    }

    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:80
    public override async DmTask<object> Activate(atom target = null)
    {
        Dm.@new(made_structure_type, build_turf());
        return TRUE;
    }

    /// Checks if there's a duplicate structure in the owner's turf
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:85
    public virtual object check_for_duplicate()
    {
        obj_structure existing_thing = Dm.locate_type(made_structure_type, build_turf()) as obj_structure;
        if (existing_thing != null)
        {
            to_chat(owner, span_warning(I18n.T(Tx.there_is_already_here, existing_thing)));
            return FALSE;
        }

        return TRUE;
    }

    /// Checks if there's an atmos machine (vent) in the owner's turf
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:94
    public virtual async DmTask<object> check_for_vents()
    {
        obj_machinery_atmospherics_components_unary atmos_thing = Dm.locate<obj_machinery_atmospherics_components_unary>(build_turf());
        if (atmos_thing != null)
        {
            object are_you_sure = await tgui_alert(owner, I18n.T(Tx.laying_eggs_and_shaping_resin_here_would, atmos_thing), I18n.T(Tx.blocking_atmospheric_component), Dm.list("Yes", "No"));
            if (!Dm.eq(are_you_sure, "Yes"))
                return FALSE;
            if (QDELETED(this) || QDELETED(owner) || !Dm.truthy(check_for_duplicate()))
                return FALSE;
        }

        return TRUE;
    }
}

// tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:105
public partial class datum_action_cooldown_alien_make_structure_plant_weeds : datum_action_cooldown_alien_make_structure
{
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:112
    public override async DmTask<object> Activate(atom target = null)
    {
        owner.visible_message(span_alertalien(I18n.T(Tx.plants_some_alien_weeds, owner)));
        return await base.Activate(target);
    }
}

// tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:116
public partial class datum_action_cooldown_alien_whisper : datum_action_cooldown_alien
{
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:122
    public override async DmTask<object> Activate(atom target = null)
    {
        DmList possible_recipients = Dm.list();
        foreach (mob_living recipient in Dm.each<mob_living>(oview(owner)))
            Dm.append(possible_recipients, recipient);

        if (!Dm.truthy(Dm.length(possible_recipients)))
        {
            to_chat(owner, span_noticealien(I18n.T(Tx.theres_no_one_around_to_whisper_to)));
            return FALSE;
        }

        mob_living chosen_recipient = await tgui_input_list(owner, I18n.T(Tx.select_whisper_recipient), I18n.T(Tx.whisper), sort_names(possible_recipients) as DmList) as mob_living;
        if (chosen_recipient == null)
            return FALSE;

        object to_whisper = await tgui_input_text(owner, title: I18n.T(Tx.alien_whisper), max_length: MAX_MESSAGE_LEN);
        if (QDELETED(chosen_recipient) || QDELETED(this) || QDELETED(owner) || !Dm.truthy(await IsAvailable(feedback: TRUE)) || !Dm.truthy(to_whisper))
            return FALSE;
        if (Dm.truthy(chosen_recipient.can_block_magic(MAGIC_RESISTANCE_MIND, charge_cost: 0)))
        {
            to_chat(owner, span_warning(I18n.T(Tx.as_you_reach_into_s_mind_you, chosen_recipient)));
            return FALSE;
        }

        log_directed_talk(owner, chosen_recipient, to_whisper, LOG_SAY, tag: "alien whisper");
        to_chat(chosen_recipient, Dm.text("[][]", span_noticealien(I18n.T(Tx.you_hear_a_strange_alien_voice_in)), to_whisper));
        to_chat(owner, span_noticealien(I18n.T(Tx.you_said_to, to_whisper, chosen_recipient)));
        foreach (mob dead_mob in Dm.each(GLOB.dead_mob_list))
        {
            if (!isobserver(dead_mob))
                continue;
            string follow_link_user = FOLLOW_LINK(dead_mob, owner);
            string follow_link_whispee = FOLLOW_LINK(dead_mob, chosen_recipient);
            to_chat(dead_mob, Dm.text("[] [] [] [] [] []", follow_link_user, span_name(Dm.text("[]", owner)), span_alertalien(I18n.T(Tx.alien_whisper_2)), follow_link_whispee, span_name(Dm.text("[]", chosen_recipient)), span_noticealien(Dm.text("[]", to_whisper))));
        }

        return TRUE;
    }
}

// tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:154
public partial class datum_action_cooldown_alien_transfer : datum_action_cooldown_alien
{
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:160
    public override async DmTask<object> Activate(atom target = null)
    {
        mob_living_carbon carbon_owner = owner as mob_living_carbon;
        DmList aliens_around = Dm.list();
        foreach (mob_living_carbon alien in Dm.each<mob_living_carbon>(view(owner)))
        {
            if (Dm.eq(alien.getPlasma(), -1) || alien == owner)
                continue;
            Dm.append(aliens_around, alien);
        }

        if (!Dm.truthy(Dm.length(aliens_around)))
        {
            to_chat(owner, span_noticealien(I18n.T(Tx.there_are_no_other_aliens_around)));
            return FALSE;
        }

        mob_living_carbon donation_target = await tgui_input_list(owner, I18n.T(Tx.target_to_transfer_to), I18n.T(Tx.plasma_donation), sort_names(aliens_around) as DmList) as mob_living_carbon;
        if (donation_target == null)
            return FALSE;

        object amount = await tgui_input_number(owner, I18n.T(Tx.amount), I18n.T(Tx.transfer_plasma_to, donation_target), max_value: Dm.num(carbon_owner.getPlasma()));
        if (QDELETED(donation_target) || QDELETED(this) || QDELETED(owner) || !Dm.truthy(await IsAvailable(feedback: TRUE)) || amount == null || Dm.num(amount) <= 0)
            return FALSE;

        if (!in_range(owner, donation_target))
        {
            to_chat(owner, span_noticealien(I18n.T(Tx.you_need_to_be_closer)));
            return FALSE;
        }

        await donation_target.adjustPlasma(amount);
        await carbon_owner.adjustPlasma(-Dm.num(amount));

        to_chat(donation_target, span_noticealien(I18n.T(Tx.has_transferred_plasma_to_you, owner, amount)));
        to_chat(owner, span_noticealien(I18n.T(Tx.you_transfer_plasma_to, amount, donation_target)));
        return TRUE;
    }
}

// tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:195
public partial class datum_action_cooldown_alien_acid_corrosion : datum_action_cooldown_alien_acid
{
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:205
    public override async DmTask<object> set_click_ability(mob on_who = null)
    {
        object dot = await base.set_click_ability(on_who);
        if (!Dm.truthy(dot))
            return dot;

        to_chat(on_who, span_noticealien(I18n.T(Tx.you_prepare_to_vomit_acid_click_a)));
        await on_who.update_icons();
        return dot;
    }

    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:213
    public override async DmTask<object> unset_click_ability(mob on_who = null, float? refund_cooldown = null)
    {
        refund_cooldown ??= TRUE;
        object dot = await base.unset_click_ability(on_who, refund_cooldown);
        if (!Dm.truthy(dot))
            return dot;

        if (Dm.truthy(refund_cooldown))
            to_chat(on_who, span_noticealien(I18n.T(Tx.you_empty_your_corrosive_acid_glands)));
        await on_who.update_icons();
        return dot;
    }

    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:222
    public override async DmTask<object> PreActivate(atom target = null)
    {
        if (!in_range(owner, target))
            return FALSE;
        if (ismob(target)) //If it could corrode mobs, it would one-shot them.
        {
            owner.balloon_alert(owner, I18n.T(Tx.doesnt_work_on_creatures));
            return FALSE;
        }

        return await base.PreActivate(target);
    }

    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:231
    public override async DmTask<object> Activate(atom target = null)
    {
        if (isturf(target))
            await target.AddComponent(typeof(datum_component_acid), corrosion_acid_power, corrosion_acid_volume, GLOB.acid_overlay, typeof(particles_acid), Dm.named("turf_acid_ignores_mobs", TRUE));
        else if (!Dm.truthy(await target.acid_act(corrosion_acid_power, corrosion_acid_volume)))
        {
            to_chat(owner, span_noticealien(I18n.T(Tx.you_cannot_dissolve_this_object)));
            return FALSE;
        }

        owner.visible_message(
            span_alertalien(I18n.T(Tx.vomits_globs_of_vile_stuff_all_over, owner, target)),
            span_noticealien(I18n.T(Tx.you_vomit_globs_of_acid_over_it, target)));
        return TRUE;
    }
}

// tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:244
public partial class datum_action_cooldown_alien_acid_neurotoxin : datum_action_cooldown_alien_acid
{
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:250
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        feedback ??= FALSE;
        mob_living_carbon as_carbon = owner as mob_living_carbon;
        if (as_carbon is mob_living_carbon && Dm.truthy(as_carbon.is_mouth_covered(ITEM_SLOT_MASK)))
            return FALSE;
        if (!isturf(owner.loc))
            return FALSE;
        return await base.IsAvailable(feedback);
    }

    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:258
    public override async DmTask<object> set_click_ability(mob on_who = null)
    {
        object dot = await base.set_click_ability(on_who);
        if (!Dm.truthy(dot))
            return dot;

        to_chat(on_who, span_notice(I18n.T(Tx.you_prepare_your_neurotoxin_gland_left_c)));

        button_icon_state = "alien_neurotoxin_1";
        await build_all_button_icons();
        await on_who.update_icons();
        return dot;
    }

    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:269
    public override async DmTask<object> unset_click_ability(mob on_who = null, float? refund_cooldown = null)
    {
        refund_cooldown ??= TRUE;
        object dot = await base.unset_click_ability(on_who, refund_cooldown);
        if (!Dm.truthy(dot))
            return dot;

        if (Dm.truthy(refund_cooldown))
            to_chat(on_who, span_notice(I18n.T(Tx.you_empty_your_neurotoxin_gland)));

        button_icon_state = "alien_neurotoxin_0";
        await build_all_button_icons();
        await on_who.update_icons();
        return dot;
    }

    // We do this in InterceptClickOn() instead of Activate()
    // because we use the click parameters for aiming the projectile
    // (or something like that)
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:284
    public override async DmTask<object> InterceptClickOn(mob_living clicker = null, object @params = null, atom target = null)
    {
        object dot = await base.InterceptClickOn(clicker, @params, target);
        if (!Dm.truthy(dot))
        {
            await unset_click_ability(clicker, refund_cooldown: FALSE);
            return FALSE;
        }

        DmList modifiers = params2list(@params);
        clicker.visible_message(
            span_danger(I18n.T(Tx.spits_neurotoxin, clicker)),
            span_alertalien(I18n.T(Tx.you_spit_neurotoxin)));
        obj_projectile_neurotoxin neurotoxin = Dm.@new<obj_projectile_neurotoxin>(clicker.loc);
        await neurotoxin.aim_projectile(target, clicker, modifiers);
        neurotoxin.firer = clicker;
        await neurotoxin.fire();
        LocomotionSeam.Thrust recoil = LocomotionSeam.RecoilOf(clicker, target, modifiers);
        await clicker.newtonian_move(recoil.Angle, dm_rise: recoil.Rise);
        return TRUE;
    }

    // Has to return TRUE, otherwise is skipped.
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:303
    public override async DmTask<object> Activate(atom target = null)
    {
        return TRUE;
    }
}

// tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:306
public partial class datum_action_cooldown_alien_make_structure_resin : datum_action_cooldown_alien_make_structure
{
    /// A list of all structures we can make.
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:312  var/static/list/structures
    public static ref DmList structures => ref TgState.Current.datum_action_cooldown_alien_make_structure_resin__structures;

    // Snowflake to check for multiple types of alien resin structures
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:319
    public override object check_for_duplicate()
    {
        foreach (object blocker_name in Dm.each(structures))
        {
            Type blocker_type = structures[blocker_name] as Type;
            if (Dm.locate_type(blocker_type, build_turf()) != null)
            {
                to_chat(owner, span_warning(I18n.T(Tx.there_is_already_a_resin_structure_there)));
                return FALSE;
            }
        }

        return TRUE;
    }

    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:328
    public override async DmTask<object> Activate(atom target = null)
    {
        object choice = await tgui_input_list(owner, I18n.T(Tx.select_a_shape_to_build), I18n.T(Tx.resin_building), structures);
        if (choice == null || QDELETED(this) || QDELETED(owner) || !Dm.truthy(check_for_duplicate()) || !Dm.truthy(await IsAvailable(feedback: TRUE)))
            return FALSE;

        Type choice_path = structures[choice] as Type;
        if (!ispath(choice_path))
            return FALSE;

        owner.visible_message(
            span_notice(I18n.T(Tx.vomits_up_a_thick_purple_substance_and, owner)),
            span_notice(I18n.T(Tx.you_shape_a_out_of_resin, choice)));

        Dm.@new(choice_path, build_turf());
        return TRUE;
    }
}

// tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:354
public partial class datum_action_cooldown_alien_regurgitate : datum_action_cooldown_alien
{
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:362
    public override async DmTask<object> Activate(atom target = null)
    {
        if (!iscarbon(owner))
            return null;
        mob_living_carbon_alien_adult alieninated_owner = owner as mob_living_carbon_alien_adult;
        obj_item_organ_stomach_alien melting_pot = alieninated_owner.get_organ_slot(ORGAN_SLOT_STOMACH) as obj_item_organ_stomach_alien;
        if (melting_pot == null)
        {
            owner.visible_message(span_clown(I18n.T(Tx.gags_and_spits_up_a_bit_of, this)),
                span_alien(I18n.T(Tx.you_feel_a_pain_in_your_chest)));
            return null;
        }

        if (!Dm.truthy(Dm.length(melting_pot.stomach_contents)))
        {
            to_chat(owner, span_alien(I18n.T(Tx.theres_nothing_in_your_stomach_what_exac)));
            return null;
        }
        owner.visible_message(span_danger(I18n.T(Tx.hurls_out_the_contents_of_their_stomach, owner)));
        float dir_angle = Dm.num(dir2angle(owner.dir));

        playsound(owner, Dm.resource("sound/mobs/non-humanoids/alien/alien_york.ogg"), 100);
        await melting_pot.eject_stomach(slice_off_turfs(owner, border_diamond_range_turfs(owner, 9), dir_angle - angle_delta, dir_angle + angle_delta), 4, mob_speed, spit_speed);
        return null;
    }
}

// tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:381 (interleaved types, rules 1.9)
public partial class mob_living_carbon : mob_living
{
    /// Gets the plasma level of this carbon's plasma vessel, or -1 if they don't have one
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:382
    public virtual object getPlasma()
    {
        obj_item_organ_alien_plasmavessel vessel = get_organ_by_type(typeof(obj_item_organ_alien_plasmavessel)) as obj_item_organ_alien_plasmavessel;
        if (vessel == null)
            return -1;
        return vessel.stored_plasma;
    }

    /// Adjusts the plasma level of the carbon's plasma vessel if they have one
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:389
    public virtual async DmTask<object> adjustPlasma(object amount = null)
    {
        obj_item_organ_alien_plasmavessel vessel = get_organ_by_type(typeof(obj_item_organ_alien_plasmavessel)) as obj_item_organ_alien_plasmavessel;
        if (vessel == null)
            return FALSE;
        vessel.adjust_plasma(amount);
        foreach (datum_action_cooldown_alien ability in Dm.each<datum_action_cooldown_alien>(actions))
            await ability.build_all_button_icons();
        return TRUE;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/mob/living/carbon/alien/adult/alien_powers.dm:312
    internal DmList datum_action_cooldown_alien_make_structure_resin__structures = Dm.list(
        Dm.kv("resin wall", typeof(obj_structure_alien_resin_wall)),
        Dm.kv("resin membrane", typeof(obj_structure_alien_resin_membrane)),
        Dm.kv("resin nest", typeof(obj_structure_bed_nest)));
}
