// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// Tier 3 knowledge: summons. The four summon knowledges (Rusted Ritual, Maid in the Mirror, Ashen Ritual, Scorching Shark) are
// data only and live from the generated block (their mobs come with their paths); this file holds the ones with procs: the
// Shattered Ritual, the Mask of Madness and the Keys to the Backdoor with the Mansus it opens.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_knowledge_side_knowledge_tier_three;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:184
public partial class datum_heretic_knowledge_mad_mask : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:203
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.recipe_snowflake_check(user, atoms, selected_atoms, loc);
        foreach (obj_item_flashlight_flare_candle candle in Dm.each<obj_item_flashlight_flare_candle>(atoms))
        {
            if (!Dm.truthy(candle.light_on))
                Dm.remove(atoms, candle);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:209
    public override async DmTask prepare_atom_for_ritual_test(atom what = null)
    {
        await base.prepare_atom_for_ritual_test(what);
        if (what is obj_item_flashlight_flare_candle)
            await what.set_light_on(TRUE);
    }
}

// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:63
public partial class datum_heretic_knowledge_limited_amount_risen_corpse : datum_heretic_knowledge_limited_amount
{
    /// The max health given to Shattered Risen
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:61  #define RISEN_MAX_HEALTH 125
    public const int RISEN_MAX_HEALTH = 125;

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:83
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.recipe_snowflake_check(user, atoms, selected_atoms, loc);
        if (!Dm.truthy(dot))
            return FALSE;

        foreach (mob_living_carbon_human body in Dm.each<mob_living_carbon_human>(atoms))
        {
            if (body.stat != DEAD)
                continue;
            if (!IS_VALID_GHOUL_MOB(body) || HAS_TRAIT(body, TRAIT_HUSK))
            {
                to_chat(user, span_hierophant_warning(I18n.T(Tx.is_not_in_a_valid_state_to, body)));
                continue;
            }
            if (body.mind == null)
            {
                to_chat(user, span_hierophant_warning(I18n.T(Tx.is_mindless_and_cannot_be_made_into, body)));
                continue;
            }
            if (body.client == null && !Dm.truthy(body.mind.get_ghost(ghosts_with_clients: TRUE)))
            {
                to_chat(user, span_hierophant_warning(I18n.T(Tx.is_soulless_and_cannot_be_made_into, body)));
                continue;
            }

            // We will only accept valid bodies with a mind, or with a ghost connected that used to control the body
            Dm.append(selected_atoms, body);
            return TRUE;
        }

        loc.balloon_alert(user, I18n.T(Tx.ritual_failed_no_valid_body));
        return FALSE;
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:108
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        var soon_to_be_ghoul = Dm.locate_type(typeof(mob_living_carbon_human), selected_atoms) as mob_living_carbon_human;
        if (QDELETED(soon_to_be_ghoul)) // No body? No ritual
        {
            stack_trace(Dm.text("[] reached on_finished_recipe without a human in selected_atoms to make a ghoul out of.", type), "code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm", 111);
            loc.balloon_alert(user, I18n.T(Tx.ritual_failed_no_valid_body));
            return FALSE;
        }

        soon_to_be_ghoul.grab_ghost();
        if (soon_to_be_ghoul.mind == null || soon_to_be_ghoul.client == null)
        {
            stack_trace(Dm.text("[] reached on_finished_recipe without a minded / cliented human in selected_atoms to make a ghoul out of.", type), "code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm", 117);
            loc.balloon_alert(user, I18n.T(Tx.ritual_failed_no_valid_body));
            return FALSE;
        }

        Dm.remove(selected_atoms, soon_to_be_ghoul);
        await make_risen(user, soon_to_be_ghoul);
        return TRUE;
    }

    /// Make [victim] into a shattered risen ghoul.
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:126
    public virtual async DmTask make_risen(mob_living user = null, mob_living_carbon_human victim = null)
    {
        user.log_message(Dm.text("created a shattered risen out of [].", key_name(victim)), LOG_GAME);
        victim.log_message(Dm.text("became a shattered risen of []'s.", key_name(user)), LOG_VICTIM, log_globally: FALSE);
        message_admins(Dm.text("[] created a shattered risen, [].", ADMIN_LOOKUPFLW(user), ADMIN_LOOKUPFLW(victim)));

        await victim.apply_status_effect(
            typeof(datum_status_effect_ghoul),
            RISEN_MAX_HEALTH,
            user.mind,
            Dm.@new<datum_callback>(this, nameof(apply_to_risen)),
            Dm.@new<datum_callback>(this, nameof(remove_from_risen)));
    }

    /// Callback for the ghoul status effect - what effects are applied to the ghoul.
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:140
    public virtual async DmTask apply_to_risen(mob_living risen = null)
    {
        created_items ??= Dm.list();
        Dm.append(created_items, WEAKREF(risen)); // LAZYADD
        await risen.AddComponent(typeof(datum_component_mutant_hands), Dm.named("mutant_hand_path", typeof(obj_item_mutant_hand_shattered_risen)));
    }

    /// Callback for the ghoul status effect - cleaning up effects after the ghoul status is removed.
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:145
    public virtual void remove_from_risen(mob_living risen = null)
    {
        LAZYREMOVE(ref created_items, WEAKREF(risen));
        qdel(risen.GetComponent(typeof(datum_component_mutant_hands)));
    }
}

// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:214
public partial class datum_heretic_knowledge_mansus_gate : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:236
    public override object can_be_invoked(datum_antagonist_heretic invoker = null) => !Dm.truthy(used) ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:239
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        var locker = Dm.locate_type(typeof(obj_structure_closet), selected_atoms) as obj_structure_closet;
        if (locker == null)
        {
            stack_trace("Locker not found in selected atoms for mansus gate recipe!", "code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm", 242);
            return FALSE;
        }

        used = TRUE;
        Waiting.Detach(setup_link(locker)); // INVOKE_ASYNC
        await DmTask.CompletedTask;
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:249
    public override DmTask cleanup_atoms(DmList selected_atoms = null)
    {
        foreach (obj_structure_closet locker in Dm.each<obj_structure_closet>(selected_atoms))
            Dm.remove(selected_atoms, locker);
        return base.cleanup_atoms(selected_atoms);
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:254
    public virtual async DmTask setup_link(obj_structure_closet locker = null)
    {
        var backdoor = Dm.@new<datum_map_template_masus_backdoor>();
        var reservation = await SSmapping.request_turf_block_reservation(
            width: backdoor.width,
            height: backdoor.height,
            reservation_type: typeof(datum_turf_reservation_indestructible_plating)) as datum_turf_reservation;
        turf bottom_left = reservation.bottom_left_turfs[1] as turf;
        await backdoor.load(bottom_left);
        var new_link = Dm.locate_type(typeof(obj_structure_closet), backdoor.created_atoms) as obj_structure_closet;
        new_link.resistance_flags = Dm.bitor(new_link.resistance_flags, INDESTRUCTIBLE);
        await new_link.set_anchored(TRUE);
        new_link.anchorable = FALSE;
        new_link.divable = FALSE;
        new_link.contents_pressure_protection = 1;
        new_link.contents_thermal_insulation = 1;
        locker.resistance_flags = Dm.bitor(locker.resistance_flags, INDESTRUCTIBLE);
        locker.divable = FALSE;
        locker.contents_pressure_protection = 1;
        locker.contents_thermal_insulation = 1;
        GLOB.closet_teleport_controller.create_new_link(Dm.list(locker, new_link), subtle: TRUE);
        RegisterSignal(new_link, COMSIG_CLOSET_TELEPORTER_PRE_SENDING, nameof(closet_teleport_logic));
        RegisterSignal(locker, COMSIG_CLOSET_TELEPORTER_PRE_SENDING, nameof(closet_teleport_logic));
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:278
    [SignalHandler]
    public virtual object closet_teleport_logic(obj_structure_closet locker = null, atom_movable sending_through = null)
    {
        if (!Dm.truthy(is_station_level(locker.z)))
            return CLOSET_TELEPORT_FORCED;

        if (isliving(sending_through) && !consents_to_entry((mob_living)sending_through))
        {
            locker.balloon_alert(sending_through as mob, I18n.T(Tx.the_door_refuses_you));
            return CLOSET_TELEPORT_BLOCKED;
        }

        foreach (mob_living entering in Dm.each<mob_living>(sending_through.get_all_contents()))
        {
            if (!consents_to_entry(entering))
            {
                if (isliving(sending_through))
                    locker.balloon_alert(sending_through as mob, I18n.T(Tx.the_door_refuses_you));
                return CLOSET_TELEPORT_BLOCKED;
            }
        }

        return CLOSET_TELEPORT_FORCED;
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:296
    public virtual bool consents_to_entry(mob_living entering = null)
    {
        if (IS_HERETIC_OR_MONSTER(entering))
            return true;
        if (!Dm.truthy(INCAPACITATED_IGNORING(entering, Dm.bitor(INCAPABLE_GRAB, INCAPABLE_STASIS))))
            return true;
        return false;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:310
public partial class area_centcom_heretic_backdoor : area_centcom
{
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:322
    public override async DmTask<object> Entered(atom_movable arrived = null, atom old_area = null, DmList old_locs = null)
    {
        object dot = await base.Entered(arrived, old_area, old_locs);
        if (isliving(arrived))
        {
            var arrived_mob = (mob_living)arrived;
            await arrived_mob.add_movespeed_modifier(typeof(datum_movespeed_modifier_heretic_backdoor_slowdown));
            await arrived_mob.adjust_temp_blindness(1 * SECONDS);
            await arrived_mob.adjust_eye_blur(2 * SECONDS);
            _addtimer(Dm.@new<datum_callback>(this, nameof(greet_message), arrived_mob), 2 * SECONDS, Dm.bitor(TIMER_UNIQUE, TIMER_OVERRIDE),
                file: "code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm", line: 329);
            if (!IS_HERETIC_OR_MONSTER(arrived_mob))
                await arrived_mob.apply_status_effect(typeof(datum_status_effect_necropolis_curse), CURSE_BLINDING);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:333
    public override async DmTask<object> Exited(atom_movable gone = null, object direction = null)
    {
        object dot = await base.Exited(gone, direction);
        if (isliving(gone))
        {
            var gone_mob = (mob_living)gone;
            gone_mob.remove_movespeed_modifier(typeof(datum_movespeed_modifier_heretic_backdoor_slowdown));
            gone_mob.remove_status_effect(typeof(datum_status_effect_necropolis_curse));
            await gone_mob.adjust_temp_blindness(1 * SECONDS);
            await gone_mob.adjust_eye_blur(2 * SECONDS);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:342
    public virtual void greet_message(mob_living arrived_mob = null)
    {
        if (QDELETED(arrived_mob) || get_area(arrived_mob) != this)
            return;
        to_chat(arrived_mob, span_mansus(I18n.T(Tx.a_hollow_sun_shines_down_from_above)));
    }
}
