// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/blood_worm_host_handling.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blood_worm_blood_worm_host_handling;

namespace Anomaly.Core.Tg;

// The whole file: a worm taking a host, living in it, possessing it and leaving it. Like tg's, the procs are synchronous (they are
// called from signal handlers); the awaitable moves and mind transfers inside them never wait, so they run through Waiting.NoSleep.

// tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:2
public partial class mob_living_basic_blood_worm : mob_living_basic
{
    // tg: code/modules/antagonists/blood_worm/blood_worm_host_handling.dm:4
    public virtual void enter_host(mob_living_carbon_human new_host = null, bool silent = false, bool gain_progress = true)
    {
        if (!silent)
        {
            playsound(this, Dm.resource("sound/effects/magic/enter_blood.ogg"), 60, TRUE, ignore_walls: FALSE);

            visible_message(
                message: span_bolddanger(I18n.T(Tx.enter, this, p_s(), new_host)),
                self_message: span_notice(I18n.T(Tx.you_enter, new_host)),
                blind_message: span_hear(I18n.T(Tx.you_hear_a_squelch)));

            Dm.@new<obj_effect_temp_visual_blood_worm_invade_host>(get_turf(new_host), effect_name);
        }

        host = new_host;

        RegisterSignal(host, COMSIG_QDELETING, nameof(on_host_qdel));
        RegisterSignal(host, COMSIG_MOB_STATCHANGE, nameof(on_host_stat_changed));
        RegisterSignal(host, COMSIG_HUMAN_ON_HANDLE_BLOOD, nameof(on_host_handle_blood));
        RegisterSignal(host, COMSIG_LIVING_LIFE, nameof(on_host_life));
        RegisterSignal(host, COMSIG_LIVING_ADJUST_OXY_DAMAGE, nameof(on_host_adjust_oxy_damage));
        RegisterSignal(host, COMSIG_LIVING_PRE_UPDATE_BLOOD_STATUS, nameof(on_host_pre_update_blood_status));
        client?.set_stat_panel();
        RegisterSignal(host, COMSIG_MOB_EXAMINING, nameof(on_host_examining));

        atom_movable_screen_alert_bloodworm_info info_alert = host.throw_alert(ALERT_BLOODWORM_INFO, typeof(atom_movable_screen_alert_bloodworm_info)) as atom_movable_screen_alert_bloodworm_info;
        info_alert.worm_owner = this;

        START_PROCESSING(SSfastprocess, this);

        add_traits(Dm.list(TRAIT_INCAPACITATED, TRAIT_IMMOBILIZED, TRAIT_MUTE, TRAIT_EMOTEMUTE), BLOOD_WORM_HOST_TRAIT);

        host.add_traits(Dm.list(
            TRAIT_NOBREATH, // Makes blood worms carry at least one of their atmos immunities to a host. Also allows them to take off masks to be able to spit, without risking suffocation.
            TRAIT_STABLEHEART, // Allows blood worms to take fucked up hosts. Especially useful if you accidentally gut your future host yourself. (very possible as an adult)
            TRAIT_STABLELIVER, // Ditto.
            TRAIT_NOCRITDAMAGE, // Prevents blood worms from noob trapping themselves by reviving a host "too early", since that shouldn't be a thing.
            TRAIT_NOHUNGER, // Every single long-deceased corpse is starved. Many people also just ignore hunger the whole shift. Starving with every new host gets old fast.
            TRAIT_NO_WITHDRAWALS, // Prevents OOC quirk choices from impacting blood worms as much. Stops withdrawals instead of addictions since the latter can be metagamed.
            TRAIT_NO_SPLIT_PERSONALITY, // How about no?
            TRAIT_BLOOD_HUD, // Self-explanatory, allows blood worms to seek prey even while in a host.
            TRAIT_BLOOD_WORM_HOST), // Used in code for recognizing blood worm hosts with a simple trait check.
            BLOOD_WORM_HOST_TRAIT);

        if (client != null)
            ADD_TRAIT(host, TRAIT_MIND_TEMPORARILY_GONE, BLOOD_WORM_HOST_TRAIT);

        MODIFY_PHYSIOLOGY(host, PHYS_COEFF_BLEED, BLOOD_WORM_BLEED_MOD);

        Waiting.NoSleep(host.AddElement(typeof(datum_element_hand_organ_insertion)));

        remove_actions(this, innate_actions);
        grant_actions(this, host_actions);

        float cached_blood_volume = Dm.num(host.get_blood_volume());

        if (gain_progress)
            // Apply the host's blood volume to our growth.
            consume_blood(cached_blood_volume, Dm.num(host.get_blood_synth_content()), should_heal: false);

        // Combine our health with the blood of our host.
        host.set_blood_volume(cached_blood_volume + health * BLOOD_WORM_HEALTH_TO_BLOOD);

        // Modify host blood such that it's BLOOD_VOLUME_NORMAL when we're at max health.
        host.set_blood_volume_modifier(REF(this), BLOOD_VOLUME_NORMAL / (maxHealth * BLOOD_WORM_HEALTH_TO_BLOOD));

        // Caps host blood volume to our custom maximum and syncs our bruteloss with host health.
        sync_health();

        if (host.hud_used != null)
            create_host_hud(host);
        else
            RegisterSignal(host, COMSIG_MOB_HUD_CREATED, nameof(create_host_hud));

        Waiting.NoSleep(forceMove(host));

        log_blood_worm(Dm.text("[] entered their new host []", key_name(this), key_name(host)));

        if (host.stat != DEAD)
            possess_host();
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_host_handling.dm:83
    public virtual void leave_host()
    {
        if (host == null)
            return;

        visible_message(
            message: span_bolddanger(I18n.T(Tx.emerge_from, this, p_s(), host)),
            blind_message: span_hear(I18n.T(Tx.you_hear_a_squelch)),
            ignored_mobs: Dm.list(host, this));

        to_chat_self(span_notice(I18n.T(Tx.you_emerge_from, host)));

        log_blood_worm(Dm.text("[] left their host []", key_name(this), key_name(host)));

        Waiting.NoSleep(forceMove(host.drop_location() as atom)); // This will call unregister_host() via Moved()

        playsound(this, Dm.resource("sound/effects/magic/exit_blood.ogg"), 60, TRUE, ignore_walls: FALSE);

        Waiting.NoSleep(Immobilize(leave_host_duration, TRUE));
        Waiting.NoSleep(incapacitate(leave_host_duration, TRUE));

        // Uses the icon file of the current mob. This means the animation is 32x48 for the adults.
        flick(Dm.text("leave-[]", effect_name), this);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_host_handling.dm:107
    public virtual void unregister_host()
    {
        if (host == null)
            return;

        possess_worm();

        UnregisterSignal(host, Dm.list(
            COMSIG_QDELETING,
            COMSIG_MOB_STATCHANGE,
            COMSIG_HUMAN_ON_HANDLE_BLOOD,
            COMSIG_LIVING_LIFE,
            COMSIG_LIVING_ADJUST_OXY_DAMAGE,
            COMSIG_LIVING_PRE_UPDATE_BLOOD_STATUS,
            COMSIG_MOB_GET_STATUS_TAB_ITEMS,
            COMSIG_MOB_EXAMINING,
            COMSIG_MOB_HUD_CREATED));
        client?.set_stat_panel();

        STOP_PROCESSING(SSfastprocess, this);

        REMOVE_TRAITS_IN(this, BLOOD_WORM_HOST_TRAIT);
        REMOVE_TRAITS_IN(host, BLOOD_WORM_HOST_TRAIT);
        MODIFY_PHYSIOLOGY(host, PHYS_COEFF_BLEED, 1 / BLOOD_WORM_BLEED_MOD);
        host.RemoveElement(typeof(datum_element_hand_organ_insertion));

        remove_actions(this, host_actions);
        grant_actions(this, innate_actions);

        host.remove_blood_volume_modifier(REF(this));
        sync_health(already_ejecting: true);

        if (host.hud_used != null)
            Waiting.NoSleep(host.hud_used.remove_screen_object(HUD_MOB_BLOOD_LEVEL));
        host.clear_alert(ALERT_BLOODWORM_INFO);

        host.set_blood_volume(0);

        if (host.stat != DEAD)
            Waiting.NoSleep(host.death()); // I don't care if you have TRAIT_NODEATH, can't die from bloodloss normally, or whatever else. I just need you to die.

        log_blood_worm(Dm.text("[] unregistered their host []", key_name(this), key_name(host)));

        host = null;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_host_handling.dm:151
    public virtual void possess_host()
    {
        if (host == null || Dm.truthy(is_possessing_host))
            return;

        is_possessing_host = TRUE;

        if (host.mind != null)
        {
            backseat = Dm.@new<mob_living_blood_worm_host>(host);
            Waiting.NoSleep(backseat.death(TRUE)); // Same thing that the corpse mob spawners do to stop deathgasps and such.

            // If the host is a changeling, then we forcibly move their client to the backseat so they can use Expel Worm if they wish to.
            Waiting.NoSleep(host.mind.transfer_to(backseat, Dm.truthy(host.mind.has_antag_datum(typeof(datum_antagonist_changeling))) ? TRUE : FALSE));
        }

        if (mind != null)
            Waiting.NoSleep(mind.transfer_to(host));

        remove_actions(this, host_actions);
        grant_actions(host, host_actions);

        host.grant_language(typeof(datum_language_wormspeak), UNDERSTOOD_LANGUAGE, LANGUAGE_BLOOD_WORM);

        log_blood_worm(Dm.text("[] possessed their host []", key_name(this), key_name(host)));
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_host_handling.dm:173
    public virtual void possess_worm()
    {
        if (host == null || !Dm.truthy(is_possessing_host))
            return;

        is_possessing_host = FALSE;

        if (host.mind != null)
            Waiting.NoSleep(host.mind.transfer_to(this));

        if (backseat != null)
        {
            if (backseat.mind != null)
                Waiting.NoSleep(backseat.mind.transfer_to(host));
            QDEL_NULL(ref backseat);
        }

        remove_actions(host, host_actions);
        grant_actions(this, host_actions);

        host.remove_language(typeof(datum_language_wormspeak), UNDERSTOOD_LANGUAGE, LANGUAGE_BLOOD_WORM);

        log_blood_worm(Dm.text("[] unpossessed their host []", key_name(this), key_name(host)));
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_host_handling.dm:192
    [SignalHandler]
    public virtual void on_host_qdel(datum source = null, object force = null)
    {
        qdel(this);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_host_handling.dm:196
    [SignalHandler]
    public virtual void on_host_stat_changed(datum source = null, object new_stat = null, object old_stat = null)
    {
        if (Dm.eq(old_stat, DEAD) && !Dm.eq(new_stat, DEAD))
            possess_host();
        else if (!Dm.eq(old_stat, DEAD) && Dm.eq(new_stat, DEAD))
            possess_worm();
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_host_handling.dm:203
    [SignalHandler]
    public virtual object on_host_handle_blood(datum source = null, object seconds_per_tick = null, object times_fired = null)
    {
        return Dm.bitor(HANDLE_BLOOD_NO_OXYLOSS, HANDLE_BLOOD_NO_NUTRITION_DRAIN);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_host_handling.dm:207
    [SignalHandler]
    public virtual void on_host_life(datum source = null, object seconds_per_tick = null, object times_fired = null)
    {
        // Moved to worm life when not in a host.
        adjust_worm_health(regen_rate * Dm.num(seconds_per_tick));

        // Required for now, because TRAIT_NOBREATH does not actually prevent oxygen damage.
        // This is really weird because it also sets oxygen damage to 0 when added to a mob.
        Waiting.NoSleep(host.set_oxy_loss(0, forced: TRUE));

        if (!HAS_TRAIT(host, TRAIT_STASIS))
        {
            handle_host_blood(seconds_per_tick, times_fired);
            handle_host_temperature(seconds_per_tick, times_fired);
        }
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_host_handling.dm:219
    public virtual void handle_host_blood(object seconds_per_tick = null, object times_fired = null)
    {
        if (host.stat == DEAD)
            Waiting.NoSleep(host.handle_blood(seconds_per_tick));

        // Ignored while possessing a host, as [carbon/proc/bleed_warn] handles it instead.
        if (!Dm.truthy(is_possessing_host) && host_bleed_alert_cooldown <= world.time && Dm.num(host.get_bleed_rate()) > 0)
        {
            to_chat_self(span_userdanger(I18n.T(Tx.your_host_is_bleeding)));
            host_bleed_alert_cooldown = world.time + 15 * SECONDS;
        }
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_host_handling.dm:228
    public virtual void handle_host_temperature(object seconds_per_tick = null, object times_fired = null)
    {
        if (host.coretemperature <= maximum_survivable_temperature)
            return;

        adjust_worm_health(-(unsuitable_heat_damage ?? 0) * Dm.num(GET_PHYSIOLOGY(this, BURN)) * Dm.num(seconds_per_tick));

        if (host_heat_alert_cooldown <= world.time)
        {
            to_chat_self(span_userdanger(I18n.T(Tx.your_blood_is_burning_up)));
            host_heat_alert_cooldown = world.time + 15 * SECONDS;
        }
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_host_handling.dm:238
    [SignalHandler]
    public virtual object on_host_adjust_oxy_damage(datum source = null, object type = null, object amount = null, object forced = null)
    {
        return COMPONENT_IGNORE_CHANGE; // Functionally, this unimplements oxy damage from hosts altogether. Which is exactly what we want.
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_host_handling.dm:242
    [SignalHandler]
    public virtual void on_host_pre_update_blood_status(datum source = null, object had_blood = null, object has_blood = null, object old_blood_volume = null)
    {
        if (!Dm.truthy(has_blood))
            leave_host();
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_host_handling.dm:247
    [SignalHandler]
    public virtual void create_host_hud(datum source = null)
    {
        UnregisterSignal(host, COMSIG_MOB_HUD_CREATED);

        datum_hud hud = host.hud_used;
        var blood_display = hud.screen_objects[HUD_MOB_BLOOD_LEVEL] as atom_movable_screen_blood_level;
        if (blood_display != null)
            return;

        Waiting.NoSleep(hud.add_screen_object(typeof(atom_movable_screen_blood_level), HUD_MOB_BLOOD_LEVEL, HUD_GROUP_INFO, update_screen: TRUE));
    }
}
