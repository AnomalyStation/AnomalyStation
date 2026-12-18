// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/space_dragon/carp_rift.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the space dragon's Summon Rift and Locate Rift actions, and the carp rift itself: its charge, its colours by state
// (purple while a carp spawn is ready, blue when none is, yellow once charged), the announcements, the ghosts' carp spawns and the
// AI carp of a charged rift. The var blocks are generated.

// tg: code/modules/antagonists/space_dragon/carp_rift.dm:8
public partial class datum_action_innate_summon_rift : datum_action_innate
{
    // tg: code/modules/antagonists/space_dragon/carp_rift.dm:16
    public override async DmTask<object> Activate()
    {
        datum_antagonist_space_dragon dragon = owner.mind?.has_antag_datum(typeof(datum_antagonist_space_dragon)) as datum_antagonist_space_dragon;
        if (dragon == null)
            return null;
        area rift_location = get_area(owner) as area;
        foreach (obj_structure_carp_rift rift in Dm.each<obj_structure_carp_rift>(dragon.rift_list))
        {
            area used_location = get_area(rift) as area;
            if (used_location == rift_location)
            {
                owner.balloon_alert(owner, I18n.T("already summoned a rift here!"));
                return null;
            }
        }

        if (!Dm.@in(rift_location, dragon.chosen_rift_areas))
        {
            owner.balloon_alert(owner, I18n.T("can't summon a rift here! check your objectives!"));
            return null;
        }

        turf rift_spawn_turf = get_turf(dragon); // tg asks the antagonist datum, not its mob: no turf, so this check never stops a rift
        if (isopenspaceturf(rift_spawn_turf))
        {
            owner.balloon_alert(dragon.owner.current, I18n.T("needs stable ground!"));
            return null;
        }
        owner.balloon_alert(owner, I18n.T("opening rift..."));
        if (!Dm.truthy(await do_after(owner, 10 * SECONDS, target: owner)))
            return null;
        if (Dm.locate<obj_structure_carp_rift>(owner.loc) != null)
            return null;
        obj_structure_carp_rift new_rift = Dm.@new<obj_structure_carp_rift>(get_turf(owner));
        playsound(owner.loc, Dm.resource("sound/vehicles/rocketlaunch.ogg"), 100, TRUE);
        dragon.riftTimer = -1;
        new_rift.dragon = dragon;
        Dm.append(ref dragon.rift_list, new_rift);
        to_chat(owner, span_boldwarning(I18n.T("The rift has been summoned. Prevent the crew from destroying it at all costs!")));
        notify_ghosts(
            I18n.T("The Space Dragon has opened a rift!"),
            source: new_rift,
            header: I18n.T("Carp Rift Opened"),
            notify_flags: NOTIFY_CATEGORY_NOFLASH);
        // ASSERT(dragon.rift_ability == src) (__DEFINES/assert.dm:4, expanded inline): Badmin protection.
        if (dragon.rift_ability != this)
            throw Dm.CRASH("assertion failed: dragon.rift_ability == src", "code/modules/antagonists/space_dragon/carp_rift.dm", 52);
        QDEL_NULL(ref dragon.rift_ability); // Deletes this action when used successfully, we re-gain a new one on success later.
        return null;
    }
}

/// Points towards a chosen location in which a rift can be placed
// tg: code/modules/antagonists/space_dragon/carp_rift.dm:56
public partial class datum_action_innate_locate_rift : datum_action_innate
{
    // tg: code/modules/antagonists/space_dragon/carp_rift.dm:64
    public override async DmTask<object> Activate()
    {
        datum_antagonist_space_dragon dragon_datum = owner.mind?.has_antag_datum(typeof(datum_antagonist_space_dragon)) as datum_antagonist_space_dragon;
        mob_living dragon_mob = dragon_datum?.owner.current as mob_living;
        if (dragon_mob == null)
            return null;
        if (!Dm.truthy(is_station_level(dragon_mob.z)))
        {
            dragon_mob.balloon_alert(dragon_mob, I18n.T("too far offstation!"));
            return null;
        }

        area chosen_area = await tgui_input_list(owner, I18n.T("Select the area you'd like to be pointed towards."), I18n.T("Locate Rift"), dragon_datum.chosen_rift_areas) as area;
        if (chosen_area == null)
            return null;
        if (chosen_area == get_area(dragon_mob))
        {
            dragon_mob.balloon_alert(dragon_mob, I18n.T("already here!"));
            return null;
        }

        turf chosen_turf = pick(get_area_turfs(chosen_area) as DmList) as turf;

        string message = "";
        if (chosen_turf.z != dragon_mob.z)
            message = I18n.T("[] you, ", chosen_turf.z > dragon_mob.z ? I18n.T("above") : I18n.T("below"));
        else
        {
            float dist = get_dist(dragon_mob, chosen_turf); // Exact same numbers as the heretic heart tracker
            if (dist >= 0 && dist <= 15)
                message = I18n.T("very near, ");
            else if (dist >= 16 && dist <= 31)
                message = I18n.T("near, ");
            else if (dist >= 32 && dist <= 127)
                message = I18n.T("far, ");
            else
                message = I18n.T("very far, ");
        }

        message += Dm.str(dir2text(get_dir(dragon_mob, chosen_turf)));
        message += "!";

        dragon_mob.balloon_alert(dragon_mob, message);
        return null;
    }
}

/**
 * # Carp Rift
 *
 * The portals Space Dragon summons to bring carp onto the station.
 *
 * The portals Space Dragon summons to bring carp onto the station.  His main objective is to summon 3 of them and protect them from being destroyed.
 * The portals can summon sentient space carp in limited amounts.  The portal also changes color based on whether or not a carp spawn is available.
 * Once it is fully charged, it becomes indestructible, and intermitently spawns non-sentient carp.  It is still destroyed if Space Dragon dies.
 */
// tg: code/modules/antagonists/space_dragon/carp_rift.dm:110
public partial class obj_structure_carp_rift : obj_structure
{
    /// The carp rift is currently charging.
    public const float CHARGE_ONGOING = 0;
    /// The carp rift is currently charging and has output a final warning.
    public const float CHARGE_FINALWARNING = 1;
    /// The carp rift is now fully charged.
    public const float CHARGE_COMPLETED = 2;

    // tg: code/modules/antagonists/space_dragon/carp_rift.dm:148
    public override object hulk_damage()
    {
        return 30;
    }

    // tg: code/modules/antagonists/space_dragon/carp_rift.dm:151
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        Waiting.NoSleep(AddComponent(
            typeof(datum_component_aura_healing),
            Dm.named("range", 1),
            Dm.named("simple_heal", 5),
            Dm.named("limit_to_trait", TRAIT_HEALS_FROM_CARP_RIFTS),
            Dm.named("healing_color", COLOR_BLUE)));

        Waiting.NoSleep(AddComponent(typeof(datum_component_fishing_spot), typeof(datum_fish_source_carp_rift)));

        gravity_aura = Dm.@new<datum_proximity_monitor_advanced_gravity_warns_on_entrance>(
            /* host = */ this,
            /* range = */ 15,
            /* ignore_if_not_on_turf = */ TRUE,
            /* gravity = */ 1);

        START_PROCESSING(SSobj, this);
        return dot;
    }

    // tg: code/modules/antagonists/space_dragon/carp_rift.dm:196 and :173. tg defines Destroy twice on this type: the later
    // definition runs first and its ..() calls the earlier one, which deletes the gravity aura before the parent's Destroy.
    public override object Destroy(float? force = null)
    {
        STOP_PROCESSING(SSobj, this);
        if (charge_state != CHARGE_COMPLETED)
        {
            if (dragon != null)
            {
                to_chat(dragon.owner.current, span_boldwarning(I18n.T("A rift has been destroyed! You have failed, and find yourself weakened.")));
                Waiting.NoSleep(dragon.destroy_rifts());
            }
        }
        dragon = null;
        QDEL_NULL(ref gravity_aura);
        return base.Destroy(force);
    }

    // Carp rifts always take heavy explosion damage. Discourages the use of maxcaps
    // and favours more weaker explosives to destroy the portal
    // as they have the same effect on the portal.
    // tg: code/modules/antagonists/space_dragon/carp_rift.dm:180
    public override object ex_act(object severity = null, object target = null, params object[] __extra)
    {
        return base.ex_act(Math.Min(EXPLODE_HEAVY, Dm.num(severity)), target, __extra);
    }

    // tg: code/modules/antagonists/space_dragon/carp_rift.dm:183
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        DmList dot = await base.examine(user, __extra) as DmList;
        if (time_charged < max_charge)
            Dm.append(ref dot, span_notice(I18n.T("It seems to be []% charged.", (time_charged / max_charge) * 100)));
        else
            Dm.append(ref dot, span_warning(I18n.T("This one is fully charged. In this state, it is poised to transport a much larger amount of carp than normal.")));

        if (isobserver(user))
            Dm.append(ref dot, span_notice(I18n.T("It has [] carp available to spawn as.", carp_stored)));
        return dot;
    }

    // tg: code/modules/antagonists/space_dragon/carp_rift.dm:193
    public override object play_attack_sound(object damage_amount = null, string damage_type = null, object damage_flag = null, params object[] __extra)
    {
        playsound(this, Dm.resource("sound/effects/magic/lightningshock.ogg"), 50, TRUE);
        return null;
    }

    // tg: code/modules/antagonists/space_dragon/carp_rift.dm:205
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        // If we're fully charged, just start mass spawning carp and move around.
        if (charge_state == CHARGE_COMPLETED)
        {
            if (SPT_PROB(1.25f, seconds_per_tick) && dragon != null)
            {
                mob_living newcarp = Dm.@new(dragon.ai_to_spawn, loc) as mob_living;
                newcarp.set_faction(dragon.owner.current.get_faction());
            }
            if (SPT_PROB(1.5f, seconds_per_tick))
            {
                object rand_dir = pick(GLOB.cardinals);
                GLOB.move_manager.move_to(this, get_step(this, Dm.num(rand_dir)), 1);
            }
            return null;
        }

        // Increase time trackers and check for any updated states.
        time_charged = Math.Min(time_charged + Dm.num(seconds_per_tick), max_charge);
        last_carp_inc += Dm.num(seconds_per_tick);
        Waiting.NoSleep(update_check());
        return null;
    }

    // tg: code/modules/antagonists/space_dragon/carp_rift.dm:221
    public override async DmTask<object> attack_ghost(mob_dead_observer user = null)
    {
        object dot = await base.attack_ghost(user);
        if (Dm.truthy(dot))
            return dot;
        await summon_carp(user);
        return dot;
    }

    /**
     * Does a series of checks based on the portal's status.
     *
     * Performs a number of checks based on the current charge of the portal, and triggers various effects accordingly.
     * If the current charge is a multiple of carp_interval, add an extra carp spawn.
     * If we're halfway charged, announce to the crew our location in a CENTCOM announcement.
     * If we're fully charged, tell the crew we are, change our color to yellow, become invulnerable, and give Space Dragon the ability to make another rift, if he hasn't summoned 3 total.
     */
    // tg: code/modules/antagonists/space_dragon/carp_rift.dm:235
    public virtual async DmTask update_check()
    {
        // If the rift is fully charged, there's nothing to do here anymore.
        if (charge_state == CHARGE_COMPLETED)
            return;

        // Can we increase the carp spawn pool size?
        if (last_carp_inc >= carp_interval)
        {
            carp_stored++;
            icon_state = "carp_rift_carpspawn";
            if (!Dm.eq(light_color, LIGHT_COLOR_PURPLE))
            {
                set_light_color(LIGHT_COLOR_PURPLE);
                update_light();
            }
            notify_ghosts(
                I18n.T("The carp rift can summon an additional carp!"),
                source: this,
                header: I18n.T("Carp Spawn Available"),
                notify_flags: NOTIFY_CATEGORY_NOFLASH);
            last_carp_inc -= carp_interval;
        }

        // Is the rift now fully charged?
        if (time_charged >= max_charge)
        {
            charge_state = CHARGE_COMPLETED;
            area location = get_area(this) as area;
            priority_announce(I18n.T("Spatial object has reached peak energy charge in [], please stand-by.", Dm.initial(location, (area a) => a.name)), I18n.T("[] Wildlife Observations", command_name()), has_important_message: TRUE);
            atom_integrity = INFINITY;
            icon_state = "carp_rift_charged";
            set_light_color(LIGHT_COLOR_DIM_YELLOW);
            update_light();
            set_armor(typeof(datum_armor_immune));
            resistance_flags = INDESTRUCTIBLE;
            dragon.rifts_charged += 1;
            Dm.remove(dragon.chosen_rift_areas, location);
            if (dragon.rifts_charged != 3 && !Dm.truthy(dragon.objective_complete))
            {
                dragon.rift_ability = Dm.@new<datum_action_innate_summon_rift>();
                await dragon.rift_ability.Grant(dragon.owner.current);
                dragon.riftTimer = 0;
                await dragon.rift_empower();
                return;
            }

            await dragon.locate_rift_ability.Remove(dragon.owner.current);
            QDEL_NULL(ref dragon.locate_rift_ability);
            // Early return, nothing to do after this point.
            return;
        }

        // Do we need to give a final warning to the station at the halfway mark?
        if (charge_state < CHARGE_FINALWARNING && time_charged >= (max_charge * 0.5f))
        {
            charge_state = CHARGE_FINALWARNING;
            area A = get_area(this) as area;
            priority_announce(I18n.T("A rift is causing an unnaturally large energy flux in []. Stop it at all costs!", Dm.initial(A, (area a) => a.name)), I18n.T("[] Wildlife Observations", command_name()), ANNOUNCER_SPANOMALIES);
        }
    }

    /**
     * Used to create carp controlled by ghosts when the option is available.
     *
     * Creates a carp for the ghost to control if we have a carp spawn available.
     * Gives them prompt to control a carp, and if our circumstances still allow if when they hit yes, spawn them in as a carp.
     * Also add them to the list of carps in Space Dragon's antgonist datum, so they'll be displayed as having assisted him on round end.
     * Arguments:
     * * mob/user - The ghost which will take control of the carp.
     */
    // tg: code/modules/antagonists/space_dragon/carp_rift.dm:295
    public virtual async DmTask<object> summon_carp(mob user = null)
    {
        if (carp_stored <= 0) //Not enough carp points
            return FALSE;
        bool is_listed = false;
        if (Dm.@in(user.ckey, ckey_list))
        {
            if (carp_stored == 1)
            {
                to_chat(user, span_warning(I18n.T("You've already become a carp using this rift! Either wait for a backlog of carp spawns or until the next rift!")));
                return FALSE;
            }
            is_listed = true;
        }
        object carp_ask = await tgui_alert(user, I18n.T("Become a carp?"), I18n.T("Carp Rift"), Dm.list(I18n.T("Yes"), I18n.T("No")));
        if (!Dm.eq(carp_ask, I18n.T("Yes")) || QDELETED(this) || QDELETED(user))
            return FALSE;
        if (carp_stored <= 0)
        {
            to_chat(user, span_warning(I18n.T("The rift already summoned enough carp!")));
            return FALSE;
        }

        if (dragon == null)
            return null;
        mob_living newcarp = Dm.@new(dragon.minion_to_spawn, loc) as mob_living;
        // SET_FACTION_AND_ALLIES_FROM(newcarp, dragon.owner.current) (__DEFINES/mobfactions.dm:119)
        newcarp.set_faction(dragon.owner.current.get_faction());
        newcarp.set_allies(LAZYLISTDUPLICATE(dragon.owner.current.allies));
        await newcarp.AddElement(typeof(datum_element_nerfed_pulling), GLOB.typecache_general_bad_things_to_easily_move);
        await newcarp.AddElement(typeof(datum_element_prevent_attacking_of_types), GLOB.typecache_general_bad_hostile_attack_targets, I18n.T("this tastes awful!"));
        dragon.wavespeak?.link_mob(newcarp);

        if (!is_listed)
            Dm.append(ref ckey_list, user.ckey);
        newcarp.PossessByPlayer(user.key);
        newcarp.set_name();
        datum_antagonist_space_carp carp_antag = await Dm.new_async<datum_antagonist_space_carp>(this);
        await newcarp.mind.add_antag_datum(carp_antag);
        Dm.append(ref dragon.carp, newcarp.mind);
        to_chat(newcarp, span_boldwarning(I18n.T("You have arrived in order to assist the space dragon with securing the rifts. Do not jeopardize the mission, and protect the rifts at all costs!")));
        carp_stored--;
        if (carp_stored <= 0 && charge_state < CHARGE_COMPLETED)
        {
            icon_state = "carp_rift";
            set_light_color(LIGHT_COLOR_BLUE);
            update_light();
        }
        return TRUE;
    }

    // tg: code/modules/antagonists/space_dragon/carp_rift.dm:334
    public override async DmTask<object> attackby(obj_item attacking_item = null, mob user = null, DmList modifiers = null, DmList attack_modifiers = null)
    {
        if (HAS_TRAIT(attacking_item, TRAIT_TELEKINESIS_CONTROLLED))
        {
            if (user != null)
                to_chat(user, span_warning(I18n.T("The gravitational field of [] interferes with the telekenetic control of [], nullifying the hit!", this, user)));
            return FALSE;
        }
        return await base.attackby(attacking_item, user, modifiers, attack_modifiers);
    }

    // tg: code/modules/antagonists/space_dragon/carp_rift.dm:341
    public override async DmTask<object> hitby(atom_movable hitting_atom = null, object skipcatch = null, object hitpush = null, object blocked = null, datum_thrownthing throwingdatum = null)
    {
        atom_movable hit_by = hitting_atom;
        if (HAS_TRAIT(hit_by, TRAIT_TELEKINESIS_CONTROLLED))
        {
            mob thrower = throwingdatum.thrower?.resolve() as mob;
            if (thrower != null && ismob(thrower))
                to_chat(thrower, span_warning(I18n.T("The gravitational field of [] interferes with the telekenetic control of [], nullifying the hit!", this, hit_by)));
            return null;
        }
        return await base.hitby(hitting_atom, skipcatch, hitpush, blocked, throwingdatum);
    }
}
