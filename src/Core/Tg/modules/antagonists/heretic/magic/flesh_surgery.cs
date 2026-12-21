// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/flesh_surgery.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// Knit Flesh: a touch spell that harvests organs from a victim without surgery, inserts a held organ into a victim, and heals organs and
// the heretic's summons and ghouls.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:2
public partial class datum_action_cooldown_spell_touch_flesh_surgery : datum_action_cooldown_spell_touch
{
    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:34
    public override DmTask<object> is_valid_target(atom cast_on = null)
        => DmTask<object>.FromResult(isliving(cast_on) || cast_on is obj_item_organ ? TRUE : FALSE);

    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:37
    public override async DmTask remove_hand(mob_living hand_owner = null, float? reset_cooldown_after = null)
    {
        var the_organ = held_organ;
        if (the_organ != null)
        {
            unregister_held_organ(the_organ);
            await the_organ.forceMove(hand_owner.drop_location() as atom);
        }

        await base.remove_hand(hand_owner, reset_cooldown_after);
    }

    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:44
    public override async DmTask<object> cast_on_hand_hit(obj_item_melee_touch_attack hand = null, atom victim = null, mob_living_carbon caster = null)
    {
        if (victim is obj_item_organ organ_victim)
        {
            await grab_organ(hand, organ_victim, caster);
            return FALSE;
        }

        if (victim is mob_living living_victim)
        {
            if (held_organ != null)
                return await insert_organ_into_mob(held_organ, hand, living_victim, caster);
            return await steal_organ_from_mob(hand, living_victim, caster);
        }

        return FALSE;
    }

    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:56
    public override async DmTask<object> cast_on_secondary_hand_hit(obj_item_melee_touch_attack hand = null, atom victim = null, mob_living_carbon caster = null)
    {
        if (victim is obj_item_organ organ_victim)
            return await heal_organ(hand, organ_victim, caster);

        if (victim is mob_living mob_victim)
        {
            if (mob_victim.stat == DEAD || !HAS_TRAIT(mob_victim, TRAIT_HERETIC_SUMMON))
                return SECONDARY_ATTACK_CALL_NORMAL;

            if (Dm.truthy(await heal_heretic_monster(hand, mob_victim, caster)))
                return SECONDARY_ATTACK_CONTINUE_CHAIN;
        }

        return SECONDARY_ATTACK_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:70
    public override void register_hand_signals()
    {
        base.register_hand_signals();
        RegisterSignal(attached_hand, COMSIG_ITEM_REQUESTING_CONTEXT_FOR_TARGET, nameof(add_item_context));
        RegisterSignal(attached_hand, COMSIG_ATOM_ITEM_INTERACTION, nameof(hand_interacted_with));
        attached_hand.item_flags = (float)Dm.bitor(attached_hand.item_flags, ITEM_HAS_CONTEXTUAL_SCREENTIPS);
    }

    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:76
    public override void unregister_hand_signals()
    {
        base.unregister_hand_signals();
        UnregisterSignal(attached_hand, Dm.list(COMSIG_ITEM_REQUESTING_CONTEXT_FOR_TARGET, COMSIG_ATOM_ITEM_INTERACTION));
    }

    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:80
    [SignalHandler]
    public virtual object hand_interacted_with(obj_item_melee_touch_attack source = null, mob_living user = null, obj_item tool = null)
    {
        if (tool is obj_item_organ organ_tool)
            return Waiting.NoSleep(grab_organ(source, organ_tool, user as mob_living_carbon));
        return null;
    }

    /// Signal proc for [COMSIG_ITEM_REQUESTING_CONTEXT_FOR_TARGET] to add some context to the hand.
    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:86
    [SignalHandler]
    public virtual object add_item_context(obj_item_melee_touch_attack source = null, DmList context = null, atom victim = null, mob_living user = null)
    {
        object dot = NONE;

        if (victim is mob_living mob_victim)
        {
            if (iscarbon(mob_victim))
            {
                context[SCREENTIP_CONTEXT_LMB] = held_organ != null ? I18n.T("Insert organ") : I18n.T("Extract organ");
                dot = CONTEXTUAL_SCREENTIP_SET;
            }

            if (HAS_TRAIT(mob_victim, TRAIT_HERETIC_SUMMON))
            {
                context[SCREENTIP_CONTEXT_RMB] = ishuman(mob_victim) ? I18n.T("Heal minion") : I18n.T("Heal summon");
                dot = CONTEXTUAL_SCREENTIP_SET;
            }
        }
        else if (victim is obj_item_organ)
        {
            context[SCREENTIP_CONTEXT_LMB] = I18n.T("Pick up organ");
            context[SCREENTIP_CONTEXT_RMB] = I18n.T("Heal organ");
            dot = CONTEXTUAL_SCREENTIP_SET;
        }

        return dot;
    }

    /// If cast on an organ with left-click, we'll try to grab it.
    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:112
    public virtual async DmTask<object> grab_organ(obj_item_melee_touch_attack hand = null, obj_item_organ to_grab = null, mob_living_carbon caster = null)
    {
        if (held_organ != null)
        {
            hand.balloon_alert(caster, I18n.T("already holding organ!"));
            return ITEM_INTERACT_FAILURE;
        }
        if (Dm.truthy(Dm.bitand(to_grab.organ_flags, ORGAN_ROBOTIC)) && !Dm.truthy(allow_cyber_organs))
        {
            hand.balloon_alert(caster, I18n.T("cybernetic organs not allowed!"));
            return ITEM_INTERACT_FAILURE;
        }
        if (!Dm.truthy(await caster.transferItemToLoc(to_grab, hand)))
        {
            hand.balloon_alert(caster, I18n.T("couldn't grab organ!"));
            return ITEM_INTERACT_FAILURE;
        }
        register_held_organ(to_grab, hand);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:126
    public virtual void register_held_organ(obj_item_organ new_held_organ = null, obj_item_melee_touch_attack hand = null)
    {
        Dm.append(hand.vis_contents, new_held_organ);
        held_organ = new_held_organ;
        ADD_TRAIT(new_held_organ, TRAIT_SKIP_BASIC_REACH_CHECK, REF(this));
        new_held_organ.vis_flags = Dm.bitor(new_held_organ.vis_flags, VIS_INHERIT_PLANE);
        RegisterSignal(new_held_organ, COMSIG_MOVABLE_MOVED, nameof(unregister_held_organ));
        RegisterSignal(new_held_organ, COMSIG_QDELETING, nameof(unregister_held_organ));
        // We gotta offset ourselves via pixel_w/z, so we don't end up z fighting with the touch attack
        new_held_organ.pixel_w = new_held_organ.pixel_x;
        new_held_organ.pixel_z = new_held_organ.pixel_y;
        new_held_organ.pixel_x = 0;
        new_held_organ.pixel_y = 0;
    }

    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:138
    [SignalHandler]
    public virtual void unregister_held_organ(obj_item_organ removed_organ = null, params object[] __extra)
    {
        if (attached_hand != null)
            Dm.remove(attached_hand.vis_contents, removed_organ);
        held_organ = null;
        REMOVE_TRAIT(removed_organ, TRAIT_SKIP_BASIC_REACH_CHECK, REF(this));
        removed_organ.vis_flags = Dm.bitand(removed_organ.vis_flags, ~(int)VIS_INHERIT_PLANE);
        UnregisterSignal(removed_organ, Dm.list(COMSIG_MOVABLE_MOVED, COMSIG_QDELETING));
        // Reset item offsets
        removed_organ.pixel_x = removed_organ.pixel_w;
        removed_organ.pixel_y = removed_organ.pixel_z;
        removed_organ.pixel_w = 0;
        removed_organ.pixel_z = 0;
    }

    /// If cast on an organ with right-click, we'll restore its health and even un-fail it.
    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:150
    public virtual async DmTask<object> heal_organ(obj_item_melee_touch_attack hand = null, obj_item_organ to_heal = null, mob_living_carbon caster = null)
    {
        if (held_organ != null)
        {
            hand.balloon_alert(caster, I18n.T("drop held organ first!"));
            return FALSE;
        }
        if (Dm.num(to_heal.damage) == 0)
        {
            to_heal.balloon_alert(caster, I18n.T("already in good condition!"));
            return FALSE;
        }
        to_heal.balloon_alert(caster, I18n.T("healing organ..."));
        if (!Dm.truthy(await do_after(caster, 1 * SECONDS, to_heal, extra_checks: Dm.@new<datum_callback>(this, nameof(heal_checks), hand, to_heal, caster))))
        {
            to_heal.balloon_alert(caster, I18n.T("interrupted!"));
            return FALSE;
        }

        float organ_hp_to_heal = Dm.num(to_heal.maxHealth) * Dm.num(organ_percent_healing);
        await to_heal.set_organ_damage(max(0, Dm.num(to_heal.damage) - organ_hp_to_heal));
        to_heal.balloon_alert(caster, I18n.T("organ healed"));
        playsound(to_heal, Dm.resource("sound/effects/magic/staff_healing.ogg"), 30);
        Dm.@new<obj_effect_temp_visual_cult_sparks>(get_turf(to_heal));
        string condition = Dm.num(to_heal.damage) > 0 ? "better" : "perfect";
        caster.visible_message(
            span_warning(I18n.T("[]'s hand glows a brilliant red as [] restore[] \the [] to [] condition!", caster, caster.p_they(), caster.p_s(), to_heal, condition)),
            span_notice(I18n.T("Your hand glows a brilliant red as you restore \the [] to [] condition!", to_heal, condition)));

        return TRUE;
    }

    /// If cast on a heretic monster who's not dead we'll heal it a bit.
    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:174
    public virtual async DmTask<object> heal_heretic_monster(obj_item_melee_touch_attack hand = null, mob_living to_heal = null, mob_living_carbon caster = null)
    {
        string what_are_we = ishuman(to_heal) ? "minion" : "summon";
        to_heal.balloon_alert(caster, I18n.T("healing []...", what_are_we));
        if (!Dm.truthy(await do_after(caster, 1 * SECONDS, to_heal, extra_checks: Dm.@new<datum_callback>(this, nameof(heal_checks), hand, to_heal, caster))))
        {
            to_heal.balloon_alert(caster, I18n.T("interrupted!"));
            return FALSE;
        }

        // Keep in mind that, for simplemobs(summons), this will just flat heal the combined value of both brute and burn healing,
        // while for human minions(ghouls), this will heal brute and burn like normal. So be careful adjusting to bigger numbers
        to_heal.balloon_alert(caster, I18n.T("[] healed", what_are_we));
        await to_heal.heal_overall_damage(monster_brute_healing, monster_burn_healing);
        playsound(to_heal, Dm.resource("sound/effects/magic/staff_healing.ogg"), 30);
        Dm.@new<obj_effect_temp_visual_cult_sparks>(get_turf(to_heal));
        caster.visible_message(
            span_warning(I18n.T("[]'s hand glows a brilliant red as [] restore[] [] to good condition!", caster, caster.p_they(), caster.p_s(), to_heal)),
            span_notice(I18n.T("Your hand glows a brilliant red as you restore [] to good condition!", to_heal)));
        return TRUE;
    }

    /// If cast on a carbon, we'll try to steal one of their organs directly from their person.
    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:194
    public virtual async DmTask<object> steal_organ_from_mob(obj_item_melee_touch_attack hand = null, mob_living victim = null, mob_living_carbon caster = null)
    {
        var carbon_victim = victim as mob_living_carbon;
        if (carbon_victim == null || carbon_victim.organs == null || carbon_victim.organs.Count == 0)
        {
            victim.balloon_alert(caster, I18n.T("no organs!"));
            return FALSE;
        }

        // Round up to the nearest generic zone (body, chest, arm)
        var zone_to_check = check_zone(caster.zone_selected);
        var parsed_zone = victim.parse_zone_with_bodypart(zone_to_check);

        var organs_we_can_remove = Dm.list();
        foreach (obj_item_organ organ in Dm.each<obj_item_organ>(carbon_victim.organs))
        {
            // Only show organs which are in our generic zone
            if (!Dm.eq(deprecise_zone(organ.zone), zone_to_check))
                continue;
            // Also, some organs to exclude. Don't remove vital (brains), don't remove synthetics, and don't remove unremovable
            if (Dm.truthy(Dm.bitand(organ.organ_flags, Dm.bitor(Dm.bitor(ORGAN_ROBOTIC, ORGAN_VITAL), ORGAN_UNREMOVABLE))))
                continue;

            organs_we_can_remove[organ.name] = organ;
        }

        if (organs_we_can_remove.Count == 0)
        {
            victim.balloon_alert(caster, I18n.T("no organs there!"));
            return FALSE;
        }

        object chosen_organ = await tgui_input_list(caster, I18n.T("Which organ do you want to extract?"), name, sort_list(organs_we_can_remove) as DmList);
        if (chosen_organ == null)
            return FALSE;
        var picked_organ = organs_we_can_remove[chosen_organ] as obj_item_organ;
        if (picked_organ == null || !Dm.truthy(extraction_checks(picked_organ, hand, victim, caster)))
            return FALSE;

        // Don't let people stam crit into steal heart true combo
        float time_it_takes = carbon_victim.stat == DEAD ? 3 * SECONDS : 15 * SECONDS;

        // Sure you can remove your own organs, fun party trick
        if (carbon_victim == caster)
        {
            object are_you_sure = await tgui_alert(caster, I18n.T("Are you sure you want to remove your own []?", chosen_organ), I18n.T("Are you sure?"), Dm.list("Yes", "No"));
            if (!Dm.eq(are_you_sure, "Yes") || !Dm.truthy(extraction_checks(picked_organ, hand, victim, caster)))
                return FALSE;

            time_it_takes = 6 * SECONDS;
            caster.visible_message(
                span_danger(I18n.T("[]'s hand glows a brilliant red as [] reach[] directly into [] own []!", caster, caster.p_they(), caster.p_es(), caster.p_their(), parsed_zone)),
                span_userdanger(I18n.T("Your hand glows a brilliant red as you reach directly into your own []!", parsed_zone)));
        }
        else
        {
            carbon_victim.visible_message(
                span_danger(I18n.T("[]'s hand glows a brilliant red as [] reach[] directly into []'s []!", caster, caster.p_they(), caster.p_es(), carbon_victim, parsed_zone)),
                span_userdanger(I18n.T("[]'s hand glows a brilliant red as [] reach[] directly into your []!", caster, caster.p_they(), caster.p_es(), parsed_zone)));
        }

        carbon_victim.balloon_alert(caster, I18n.T("extracting []...", chosen_organ));
        playsound(victim, Dm.resource("sound/items/weapons/slice.ogg"), 50, TRUE);
        await carbon_victim.add_atom_colour(COLOR_DARK_RED, TEMPORARY_COLOUR_PRIORITY);
        if (!Dm.truthy(await do_after(caster, time_it_takes, carbon_victim, extra_checks: Dm.@new<datum_callback>(this, nameof(extraction_checks), picked_organ, hand, victim, caster))))
        {
            carbon_victim.balloon_alert(caster, I18n.T("interrupted!"));
            await carbon_victim.remove_atom_colour(TEMPORARY_COLOUR_PRIORITY, COLOR_DARK_RED);
            return FALSE;
        }

        // Visible message done before Remove()
        // Mainly so it gets across if you're taking the eyes of someone who's conscious
        if (carbon_victim == caster)
        {
            caster.visible_message(
                span_bolddanger(I18n.T("[] pulls [] own [] out of [] []!!", caster, caster.p_their(), chosen_organ, caster.p_their(), parsed_zone)),
                span_userdanger(I18n.T("You pull your own [] out of your []!!", chosen_organ, parsed_zone)));
        }
        else
        {
            carbon_victim.visible_message(
                span_bolddanger(I18n.T("[] pulls []'s [] out of [] []!!", caster, carbon_victim, chosen_organ, carbon_victim.p_their(), parsed_zone)),
                span_userdanger(I18n.T("[] pulls your [] out of your []!!", caster, chosen_organ, parsed_zone)));
        }

        await picked_organ.Remove(carbon_victim);
        carbon_victim.balloon_alert(caster, I18n.T("[] removed", chosen_organ));
        await carbon_victim.remove_atom_colour(TEMPORARY_COLOUR_PRIORITY, COLOR_DARK_RED);
        playsound(victim, Dm.resource("sound/effects/dismember.ogg"), 50, TRUE);
        if (!IS_UNCONSCIOUS_OR_CRIT(carbon_victim))
        {
            await carbon_victim.adjust_timed_status_effect(15 * SECONDS, typeof(datum_status_effect_speech_slurring_heretic));
            await carbon_victim.emote("scream");
        }

        // We need to wait for the spell to actually finish casting to put the organ in their hands, hence, 1 ms timer.
        _addtimer(Dm.@new<datum_callback>(caster, nameof(mob.put_in_hands), picked_organ), 0.1f * SECONDS, file: "code/modules/antagonists/heretic/magic/flesh_surgery.dm", line: 275);
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:278
    public virtual async DmTask<object> insert_organ_into_mob(obj_item_organ inserted_organ = null, obj_item_melee_touch_attack hand = null, mob_living victim = null, mob_living_carbon caster = null)
    {
        if (victim is not mob_living_carbon carbon_victim)
        {
            hand.balloon_alert(caster, I18n.T("no organs!"));
            return FALSE;
        }

        var zone_organ_goes_in = inserted_organ.zone;
        if (carbon_victim.get_bodypart(deprecise_zone(zone_organ_goes_in) as string) == null)
        {
            hand.balloon_alert(caster, I18n.T("nowhere for organ to go!"));
            return FALSE;
        }

        var slot_organ_goes_in = inserted_organ.slot;
        var organ_victim_already_has = carbon_victim.get_organ_slot(slot_organ_goes_in) as obj_item_organ;
        // tg writes `flags & ORGAN_VITAL|ORGAN_UNREMOVABLE`, which is true for every organ; the intent is either flag
        if (organ_victim_already_has != null && Dm.truthy(Dm.bitand(organ_victim_already_has.organ_flags, Dm.bitor(ORGAN_VITAL, ORGAN_UNREMOVABLE))))
        {
            hand.balloon_alert(caster, I18n.T("can't replace organ!"));
            return FALSE;
        }

        float time_it_takes;
        bool using_on_self = carbon_victim == caster;
        bool replacing_with_failing = !(organ_victim_already_has != null && Dm.truthy(Dm.bitand(organ_victim_already_has.organ_flags, ORGAN_FAILING)))
            && Dm.truthy(Dm.bitand(inserted_organ.organ_flags, ORGAN_FAILING));
        if (using_on_self)
            time_it_takes = Dm.num(inserted_organ.w_class) * 2 * SECONDS;
        else if (carbon_victim.stat == DEAD)
            time_it_takes = Dm.num(inserted_organ.w_class) * 1 * SECONDS;
        else if (replacing_with_failing)
            time_it_takes = 15 * SECONDS;
        else
            time_it_takes = Dm.num(inserted_organ.w_class) * 3 * SECONDS;

        if (using_on_self && replacing_with_failing)
        {
            object are_you_sure = await tgui_alert(caster,
                I18n.T("Are you sure you want to replace your [] with a non-functional []?", organ_victim_already_has?.name, inserted_organ.name),
                I18n.T("Are you sure?"),
                Dm.list("Yes", "No"));
            if (!Dm.truthy(are_you_sure))
                return FALSE;
        }

        if (!Dm.truthy(insertion_checks(inserted_organ, hand, carbon_victim, caster)))
            return FALSE;

        if (using_on_self)
        {
            caster.visible_message(
                span_danger(I18n.T("[]'s hand glows a brilliant red as [] begin[] forcing [] into [] []!!", caster, caster.p_they(), caster.p_s(), inserted_organ, caster.p_their(), zone_organ_goes_in)),
                span_userdanger(I18n.T("You begin forcing [] into your []!", inserted_organ, zone_organ_goes_in)));
        }
        else
        {
            caster.visible_message(
                span_danger(I18n.T("[]'s hand glows a brilliant red as [] begin[] forcing [] into []'s []!!", caster, caster.p_they(), caster.p_s(), inserted_organ, carbon_victim, zone_organ_goes_in)),
                span_notice(I18n.T("You begin forcing [] into []'s [].", inserted_organ, carbon_victim, zone_organ_goes_in)));
        }

        carbon_victim.balloon_alert(caster, I18n.T("inserting []...", inserted_organ));
        playsound(carbon_victim, Dm.resource("sound/items/weapons/slice.ogg"), 50, TRUE);
        await carbon_victim.add_atom_colour(COLOR_DARK_RED, TEMPORARY_COLOUR_PRIORITY);
        if (!Dm.truthy(await do_after(caster, time_it_takes, carbon_victim, extra_checks: Dm.@new<datum_callback>(this, nameof(insertion_checks), inserted_organ, hand, carbon_victim, caster))))
        {
            carbon_victim.balloon_alert(caster, I18n.T("interrupted!"));
            await carbon_victim.remove_atom_colour(TEMPORARY_COLOUR_PRIORITY, COLOR_DARK_RED);
            return FALSE;
        }

        organ_victim_already_has = carbon_victim.get_organ_slot(slot_organ_goes_in) as obj_item_organ; // This COULD have changed over the course of the do_after

        if (using_on_self)
        {
            caster.visible_message(
                span_danger(I18n.T("[] crams [] into [] own []!", caster, inserted_organ, caster.p_their(), zone_organ_goes_in) + (organ_victim_already_has != null ? I18n.T(", forcing out [] []", caster.p_their(), organ_victim_already_has.name) : "")),
                span_userdanger(I18n.T("You finish inserting [] into your []", inserted_organ, zone_organ_goes_in) + (organ_victim_already_has != null ? I18n.T(", forcing out your []", organ_victim_already_has) : "") + "!"));
        }
        else
        {
            caster.visible_message(
                span_danger(I18n.T("[] crams [] into []'s []", caster, inserted_organ, carbon_victim, zone_organ_goes_in) + (organ_victim_already_has != null ? I18n.T(", forcing out [] []", carbon_victim.p_their(), organ_victim_already_has.name) : "") + "!"),
                span_notice(I18n.T("You finish inserting [] into []'s []", inserted_organ, carbon_victim, zone_organ_goes_in) + (organ_victim_already_has != null ? I18n.T(", forcing out [] []", carbon_victim.p_their(), organ_victim_already_has.name) : "") + "."));
        }

        unregister_held_organ(inserted_organ);
        await inserted_organ.Insert(carbon_victim);
        carbon_victim.balloon_alert(caster, I18n.T("[] inserted", inserted_organ));
        await carbon_victim.remove_atom_colour(TEMPORARY_COLOUR_PRIORITY, COLOR_DARK_RED);
        playsound(carbon_victim, Dm.resource("sound/effects/dismember.ogg"), 50, TRUE);
        if (!IS_UNCONSCIOUS_OR_CRIT(carbon_victim))
        {
            await carbon_victim.emote("scream");
            if (!using_on_self)
                await carbon_victim.adjust_timed_status_effect(15 * SECONDS, typeof(datum_status_effect_speech_slurring_heretic));
        }

        return TRUE;
    }

    /// Extra checks ran while we're extracting an organ to make sure we can continue to do.
    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:372
    public virtual object extraction_checks(obj_item_organ picked_organ = null, obj_item_melee_touch_attack hand = null, mob_living victim = null, mob_living_carbon caster = null)
    {
        if (QDELETED(this) || QDELETED(hand) || QDELETED(picked_organ) || QDELETED(victim) || held_organ != null || !Dm.truthy(Waiting.NoSleep(IsAvailable())))
            return FALSE;

        return TRUE;
    }

    /// Extra checks ran while we're healing something (organ, mob).
    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:379
    public virtual object heal_checks(obj_item_melee_touch_attack hand = null, atom healing = null, mob_living_carbon caster = null)
    {
        if (QDELETED(this) || QDELETED(hand) || QDELETED(healing) || held_organ != null || !Dm.truthy(Waiting.NoSleep(IsAvailable())))
            return FALSE;

        return TRUE;
    }

    /// Extra checks ran while we're inserting an organ.
    // tg: code/modules/antagonists/heretic/magic/flesh_surgery.dm:386
    public virtual object insertion_checks(obj_item_organ inserted_organ = null, obj_item_melee_touch_attack hand = null, mob_living_carbon victim = null, mob_living_carbon caster = null)
    {
        if (QDELETED(this) || QDELETED(hand) || QDELETED(victim) || QDELETED(inserted_organ) || held_organ != inserted_organ || !Dm.truthy(Waiting.NoSleep(IsAvailable())))
            return FALSE;
        var organ_victim_already_has = victim.get_organ_slot(inserted_organ.slot) as obj_item_organ;
        if (organ_victim_already_has != null && Dm.truthy(Dm.bitand(organ_victim_already_has.organ_flags, Dm.bitor(ORGAN_VITAL, ORGAN_UNREMOVABLE))))
            return FALSE;

        return TRUE;
    }
}
