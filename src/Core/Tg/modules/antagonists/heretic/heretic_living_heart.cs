// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/heretic_living_heart.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * # Living Heart Component
 *
 * Applied to a heart to turn it into a heretic's 'living heart'.
 * The living heart is what they use to track people they need to sacrifice.
 *
 * This component handles the action associated with it -
 * if the organ is removed, the action should be deleted
 */
// tg: code/modules/antagonists/heretic/heretic_living_heart.dm:10
public partial class datum_component_living_heart : datum_component
{
    /// The action we create and give to our heart.
    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:12
    public datum_action_cooldown_track_target action;

    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:14
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        if (!isorgan(parent))
            return COMPONENT_INCOMPATIBLE;

        var organ_parent = parent as obj_item_organ;
        action = await Dm.new_async<datum_action_cooldown_track_target>(this);
        await action.Grant(organ_parent.owner);
        return null;
    }

    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:22
    public override object Destroy(float? force = null)
    {
        qdel(action);
        action = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:26
    public override DmTask RegisterWithParent()
    {
        ADD_TRAIT(parent, TRAIT_LIVING_HEART, REF(this));
        RegisterSignal(parent, COMSIG_ORGAN_REMOVED, nameof(on_organ_removed));
        RegisterSignal(parent, COMSIG_ORGAN_BEING_REPLACED, nameof(on_organ_replaced));
        return DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:31
    public override DmTask UnregisterFromParent(params object[] __extra)
    {
        REMOVE_TRAIT(parent, TRAIT_LIVING_HEART, REF(this));
        UnregisterSignal(parent, Dm.list(COMSIG_ORGAN_REMOVED, COMSIG_ORGAN_BEING_REPLACED));
        return DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:35
    public override DmTask<object> PostTransfer(datum new_parent = null)
    {
        if (!isorgan(new_parent))
            return DmTask<object>.FromResult(COMPONENT_INCOMPATIBLE);
        return DmTask<object>.FromResult(null);
    }

    /**
     * Signal proc for [COMSIG_ORGAN_REMOVED].
     *
     * If the organ is removed, the component will remove itself.
     */
    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:44
    public virtual void on_organ_removed(obj_item_organ source = null, mob_living_carbon old_owner = null)
    {
        to_chat(old_owner, span_userdanger(I18n.T("As your living [] leaves your body, you feel less connected to the Mansus!", source.name)));
        qdel(this);
    }

    /**
     * Signal proc for [COMSIG_ORGAN_BEING_REPLACED].
     *
     * If the organ is replaced, before it's done transfer the component over
     */
    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:55
    public virtual void on_organ_replaced(obj_item_organ source = null, obj_item_organ replacement = null)
    {
        if (Dm.truthy(IS_ROBOTIC_ORGAN(replacement)))
        {
            qdel(this);
            return;
        }

        Waiting.NoSleep(replacement.TakeComponent(this));
    }
}

/**
 * The action associated with the living heart.
 * Allows a heretic to track sacrifice targets.
 */
// tg: code/modules/antagonists/heretic/heretic_living_heart.dm:68
public partial class datum_action_cooldown_track_target : datum_action_cooldown
{
    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:86
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        if (!IS_HERETIC(grant_to))
            return null;

        return await base.Grant(grant_to, __extra);
    }

    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:92
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        object result = await base.IsAvailable(feedback);
        if (!Dm.truthy(result))
            return result;

        if (!IS_HERETIC(owner))
            return FALSE;
        if (Dm.truthy(radial_open))
            return FALSE;

        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:104
    public override async DmTask<object> Trigger(mob clicker = null, object trigger_flags = null, params object[] __extra)
    {
        right_clicked = Dm.truthy(Dm.bitand(trigger_flags, TRIGGER_SECONDARY_ACTION)) ? TRUE : FALSE;
        return await base.Trigger(clicker, trigger_flags, __extra);
    }

    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:108
    public override async DmTask<object> Activate(atom target = null)
    {
        var heretic_datum = GET_HERETIC(owner);
        var sac_knowledge = heretic_datum.get_knowledge(typeof(datum_heretic_knowledge_hunt_and_sacrifice)) as datum_heretic_knowledge;

        if (LAZYLEN(heretic_datum.sac_targets) == 0)
        {
            owner.balloon_alert(owner, I18n.T("no targets, visit a rune!"));
            StartCooldown(1 * SECONDS);
            return TRUE;
        }

        // Holds a list of `name = image` used to display the radial menu when you left click the living heart
        DmList choosable_targets = Dm.list();
        // Holds a list of 'name = atom/thing` used to check if our thing still exists after we've made our selection
        DmList possible_tracked_atoms = Dm.list();
        // Tracks names to how many times they show up, so we can append a number to them if multiple of the same name exist
        DmList existing_name_counts = Dm.list();

        // Checks if our heretic has a blade research, and then checks if they have made blades
        // adds them to our list of target when pulsing the living heart so that you can locate them
        datum_heretic_knowledge_limited_amount_starting blade_knowledge = null;
        foreach (Type potential_knowledge in Dm.each<Type>(subtypesof(typeof(datum_heretic_knowledge_limited_amount_starting))))
        {
            blade_knowledge = heretic_datum.get_knowledge(potential_knowledge) as datum_heretic_knowledge_limited_amount_starting;
            if (blade_knowledge != null)
                break;
        }
        foreach (datum_weakref item_ref in Dm.each<datum_weakref>(heretic_datum.tracked_items?.Copy()))
        {
            var item = item_ref?.resolve() as obj_item;
            if (QDELETED(item))
            {
                heretic_datum.tracked_items.Remove(item_ref); // LAZYREMOVE
                if (heretic_datum.tracked_items.len == 0)
                    heretic_datum.tracked_items = null;
                continue;
            }
            if (get(item, typeof(mob_living)) == owner)
                continue;
            // Means our blade is somewhere, but not on our person, so let's make it trackable
            string item_name = item.name;
            if (Dm.truthy(existing_name_counts[item_name]))
            {
                existing_name_counts[item_name] = Dm.num(existing_name_counts[item_name]) + 1;
                item_name += Dm.text(" ([])", existing_name_counts[item_name]);
            }

            choosable_targets[item_name] = image(item.type);
            possible_tracked_atoms[item_name] = item;
            existing_name_counts[item_name] = 1;
        }

        foreach (mob_living_carbon_human sac_target in Dm.each<mob_living_carbon_human>(heretic_datum.sac_targets))
        {
            string target_name = Dm.str(sac_target.real_name);
            if (Dm.truthy(existing_name_counts[target_name]))
            {
                existing_name_counts[target_name] = Dm.num(existing_name_counts[target_name]) + 1;
                target_name += Dm.text(" ([])", existing_name_counts[target_name]);
            }

            choosable_targets[target_name] = heretic_datum.sac_targets[sac_target];
            possible_tracked_atoms[target_name] = sac_target;
            existing_name_counts[target_name] = 1;
        }

        // If we don't have a last tracked name, open a radial to set one.
        // If we DO have a last tracked name, we skip the radial if they right click the action.
        if (last_tracked_name == null || !Dm.truthy(right_clicked))
        {
            radial_open = TRUE;
            last_tracked_name = await show_radial_menu(
                owner,
                owner,
                choosable_targets,
                custom_check: Dm.@new<datum_callback>(this, nameof(check_menu)),
                radius: 40,
                require_near: TRUE,
                tooltips: TRUE);
            radial_open = FALSE;
        }

        // If our last tracked name is still null, skip the trigger
        if (last_tracked_name == null)
            return FALSE;

        var tracked_thing = possible_tracked_atoms[last_tracked_name] as atom;
        if (QDELETED(tracked_thing))
        {
            last_tracked_name = null;
            return FALSE;
        }

        playsound(owner, Dm.resource("sound/effects/singlebeat.ogg"), 50, TRUE, SILENCED_SOUND_EXTRARANGE);
        owner.balloon_alert(owner, await get_balloon_message(tracked_thing));

        // Let them know how to sacrifice people if they're able to be sac'd
        if (tracked_thing is mob tracked_mob && Dm.eq(tracked_mob.stat, DEAD))
            to_chat(owner, span_mansus(I18n.T("[] is dead. Bring them to a transmutation rune and invoke \"[]\" to sacrifice them!", tracked_mob, sac_knowledge?.name)));

        StartCooldown();
        return TRUE;
    }

    /// Callback for the radial to ensure it's closed when not allowed.
    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:194
    public virtual object check_menu()
    {
        if (QDELETED(this))
            return FALSE;
        if (!IS_HERETIC(owner))
            return FALSE;
        return TRUE;
    }

    /// Gets the balloon message for who we're tracking.
    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:202
    public virtual async DmTask<object> get_balloon_message(atom tracked_thing = null)
    {
        string balloon_message = "error text!";
        turf their_turf = get_turf(tracked_thing);
        turf our_turf = get_turf(owner);
        float their_z = their_turf?.z ?? 0;
        float our_z = our_turf?.z ?? 0;

        // One of us is in somewhere we shouldn't be
        if (our_z == 0 || their_z == 0)
        {
            // "Hell if I know"
            balloon_message = I18n.T("on another plane!");
        }
        // They're not on the same z-level as us
        else if (our_z != their_z)
        {
            // They're on the station
            if (Dm.truthy(is_station_level(their_z)))
            {
                // We're on a multi-z station
                if (Dm.truthy(is_station_level(our_z)))
                {
                    if (our_z > their_z)
                        balloon_message = I18n.T("below you!");
                    else
                        balloon_message = I18n.T("above you!");
                }
                // We're off station, they're not
                else
                    balloon_message = I18n.T("on station!");
            }
            // Mining
            else if (Dm.truthy(is_mining_level(their_z)))
                balloon_message = I18n.T("on lavaland!");
            // In the gateway
            else if (Dm.truthy(is_away_level(their_z)) || Dm.truthy(is_secret_level(their_z)))
                balloon_message = I18n.T("beyond the gateway!");
            // They're somewhere we probably can't get too - sacrifice z-level, centcom, etc
            else
                balloon_message = I18n.T("on another plane!");
        }
        // They're on the same z-level as us!
        else
        {
            float dist = get_dist(our_turf, their_turf);
            object dir = get_dir(our_turf, their_turf);

            string arrow_color;

            if (dist <= 15)
            {
                balloon_message = I18n.T("very near, []!", dir2text(dir));
                arrow_color = COLOR_GREEN;
            }
            else if (dist <= 31)
            {
                balloon_message = I18n.T("near, []!", dir2text(dir));
                arrow_color = COLOR_YELLOW;
            }
            else if (dist <= 127)
            {
                balloon_message = I18n.T("far, []!", dir2text(dir));
                arrow_color = COLOR_ORANGE;
            }
            else
            {
                balloon_message = I18n.T("very far!");
                arrow_color = COLOR_RED;
            }

            if (owner.hud_used != null)
            {
                var arrow = await owner.hud_used.add_screen_object(typeof(atom_movable_screen_navigate_arrow), HUD_HERETIC_ARROW, HUD_GROUP_INFO, update_screen: TRUE) as atom_movable_screen_navigate_arrow;
                arrow.start_effect(their_turf, arrow_color);
            }
        }

        if (tracked_thing is mob tracked_mob && Dm.eq(tracked_mob.stat, DEAD))
            balloon_message = I18n.T("they're dead, ") + balloon_message;

        return balloon_message;
    }
}

// tg: code/modules/antagonists/heretic/heretic_living_heart.dm:275
public partial class atom_movable_screen_navigate_arrow : atom_movable_screen
{
    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:284
    public virtual void start_effect(turf tracked_turf = null, object arrow_color = null)
    {
        var owner = get_mob() as mob;
        if (owner != null)
            animate(this, Dm.named("transform", Dm.matrix(Dm.num(get_angle(owner, tracked_turf)), MATRIX_ROTATE)), Dm.named("time", 0.2f * SECONDS));
        color = arrow_color;
        _addtimer(Dm.@new<datum_callback>(this, nameof(end_effect)), 1.6f * SECONDS, file: "code/modules/antagonists/heretic/heretic_living_heart.dm", line: 289);
    }

    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:291
    public override object Destroy(float? force = null)
    {
        datum_hud our_hud = hud;
        object dot = base.Destroy(force);
        if (!QDELETED(our_hud))
            Waiting.Detach(our_hud.show_hud(our_hud.hud_version));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/heretic_living_heart.dm:297
    public virtual void end_effect()
    {
        icon_state = "navigate_arrow_disappear";
        _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), this), 0.4f * SECONDS, file: "code/modules/antagonists/heretic/heretic_living_heart.dm", line: 299); // QDEL_IN
    }
}
