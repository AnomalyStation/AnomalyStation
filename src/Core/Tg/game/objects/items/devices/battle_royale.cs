// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/items/devices/battle_royale.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System.Collections.Generic;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_objects_items_devices_battle_royale;

namespace Anomaly.Core.Tg;

// tg: code/game/objects/items/devices/battle_royale.dm:2  GLOBAL_LIST_INIT(battle_royale_regions, ...) and :146 GLOBAL_DATUM_INIT(battle_royale_master, ...)
public partial class datum_controller_global_vars
{
    /// Global list of areas which are considered to be inside the same department for our purposes
    public DmList battle_royale_regions;

    // tg: code/game/objects/items/devices/battle_royale.dm:2  (GLOBAL_MANAGED(battle_royale_regions, ...), __DEFINES/__globals.dm:5)
    public virtual void InitGlobalbattle_royale_regions()
    {
        battle_royale_regions = Dm.list(
            Dm.kv("Medical Bay", Dm.list(typeof(area_station_command_heads_quarters_cmo), typeof(area_station_medical), typeof(area_station_security_checkpoint_medical))),
            Dm.kv("Research Division", Dm.list(typeof(area_station_command_heads_quarters_rd), typeof(area_station_security_checkpoint_science), typeof(area_station_science))),
            Dm.kv("Engineering Bay", Dm.list(typeof(area_station_command_heads_quarters_ce), typeof(area_station_engineering), typeof(area_station_maintenance_disposal_incinerator), typeof(area_station_security_checkpoint_engineering))),
            Dm.kv("Cargo Bay", Dm.list(typeof(area_station_cargo), typeof(area_station_command_heads_quarters_qm), typeof(area_station_security_checkpoint_supply))));
        Dm.append(ref gvars_datum_init_order, "battle_royale_regions");
    }

    public datum_battle_royale_master battle_royale_master;

    // tg: code/game/objects/items/devices/battle_royale.dm:146  (GLOBAL_MANAGED(battle_royale_master, new), __DEFINES/__globals.dm:5)
    public virtual void InitGlobalbattle_royale_master()
    {
        battle_royale_master = Dm.@new<datum_battle_royale_master>();
        Dm.append(ref gvars_datum_init_order, "battle_royale_master");
    }
}

/// Quietly implants people with battle royale implants
// tg: code/game/objects/items/devices/battle_royale.dm:28
public partial class obj_item_royale_implanter : obj_item
{
    // tg: code/game/objects/items/devices/battle_royale.dm:38
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (!isliving(interacting_with))
        {
            if (interacting_with is not obj_item_royale_remote remote)
                return NONE;
            remote.link_implanter(this, user);
            return ITEM_INTERACT_SUCCESS;
        }
        if (!Dm.truthy(linked))
        {
            balloon_alert(user, I18n.T(Tx.no_linked_remote));
            return ITEM_INTERACT_BLOCKING;
        }
        if (Dm.truthy(DOING_INTERACTION_WITH_TARGET(user, interacting_with)))
        {
            balloon_alert(user, I18n.T(Tx.busy));
            return ITEM_INTERACT_BLOCKING;
        }
        mob_living potential_winner = (mob_living)interacting_with;
        if (IS_UNCONSCIOUS_OR_CRIT(potential_winner))
        {
            balloon_alert(user, I18n.T(Tx.target_unconscious));
            return ITEM_INTERACT_BLOCKING;
        }
        if (potential_winner.mind == null)
        {
            balloon_alert(user, I18n.T(Tx.target_too_boring));
            return ITEM_INTERACT_BLOCKING;
        }
        log_combat(user, potential_winner, "tried to implant a battle royale implant into");
        if (!Dm.truthy(await do_after(user, 1.5f * SECONDS, potential_winner)))
        {
            balloon_alert(user, I18n.T(Tx.interrupted));
            return ITEM_INTERACT_BLOCKING;
        }

        obj_item_implant_explosive_battle_royale encouragement_implant = Dm.@new<obj_item_implant_explosive_battle_royale>();
        if (!Dm.truthy(await encouragement_implant.implant(potential_winner, user)))
        {
            qdel(encouragement_implant); // no balloon alert - feedback is usually provided by the implant
            return ITEM_INTERACT_BLOCKING;
        }

        potential_winner.balloon_alert(user, I18n.T(Tx.implanted));
        SEND_SIGNAL(COMSIG_ROYALE_IMPLANTED, Dm.list(this, encouragement_implant));
        return ITEM_INTERACT_SUCCESS;
    }
}

/// Activates implants implanted by linked royale implanter
// tg: code/game/objects/items/devices/battle_royale.dm:74
public partial class obj_item_royale_remote : obj_item
{
    // tg: code/game/objects/items/devices/battle_royale.dm:86
    public override object Destroy(float? force = null)
    {
        linked_implanters = null;
        implanted_implants = null;
        return base.Destroy(force);
    }

    // tg: code/game/objects/items/devices/battle_royale.dm:91
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (interacting_with is not obj_item_royale_implanter implanter)
            return NONE;
        link_implanter(implanter);
        await DmTask.CompletedTask;
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/game/objects/items/devices/battle_royale.dm:97
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_self(user, modifiers, __extra);
        if (Dm.truthy(dot))
            return dot;
        float contestant_count = length(implanted_implants);
        if (contestant_count < required_contestants)
        {
            balloon_alert(user, I18n.T(Tx.contestants_needed, required_contestants - contestant_count));
            return null;
        }

        await GLOB.battle_royale_master.start_battle(implanted_implants);

        foreach (obj implanter in Dm.each<obj>(linked_implanters.Copy()))
        {
            do_sparks(3, cardinal_only: FALSE, source: implanter);
            qdel(implanter);
        }
        do_sparks(3, cardinal_only: FALSE, source: this);
        qdel(this);
        return null;
    }

    /// Link to an implanter
    // tg: code/game/objects/items/devices/battle_royale.dm:117
    public virtual void link_implanter(obj_item_royale_implanter implanter = null, mob user = null)
    {
        if (Dm.@in(implanter, linked_implanters))
        {
            if (user != null)
                balloon_alert(user, I18n.T(Tx.already_linked));
            return;
        }

        if (user != null)
            balloon_alert(user, I18n.T(Tx.link_established));

        implanter.linked = TRUE;
        linked_implanters.Add(implanter);
        RegisterSignal(implanter, COMSIG_ROYALE_IMPLANTED, nameof(record_contestant));
        RegisterSignal(implanter, COMSIG_QDELETING, nameof(implanter_destroyed));
    }

    /// Record that someone just got implanted
    // tg: code/game/objects/items/devices/battle_royale.dm:131
    [SignalHandler]
    public virtual void record_contestant(obj_item implanter = null, obj_item implant = null)
    {
        if (!Dm.@in(implant, implanted_implants))
            implanted_implants.Add(implant);
        RegisterSignal(implant, COMSIG_QDELETING, nameof(implant_destroyed));
    }

    /// A linked implanter was destroyed
    // tg: code/game/objects/items/devices/battle_royale.dm:137
    [SignalHandler]
    public virtual void implanter_destroyed(obj_item implanter = null, params object[] __extra)
    {
        linked_implanters.Remove(implanter);
    }

    // tg: code/game/objects/items/devices/battle_royale.dm:141
    [SignalHandler]
    public virtual void implant_destroyed(obj_item implant = null, params object[] __extra)
    {
        implanted_implants.Remove(implant);
    }
}

/// Basically just exists to hold references to datums so that they don't GC
// tg: code/game/objects/items/devices/battle_royale.dm:148
public partial class datum_battle_royale_master : datum
{
    /// Start a new battle royale using a passed list of implants
    // tg: code/game/objects/items/devices/battle_royale.dm:152
    public virtual async DmTask<object> start_battle(DmList competitors = null)
    {
        datum_battle_royale_controller controller = Dm.@new<datum_battle_royale_controller>();
        if (!Dm.truthy(await controller.start(competitors)))
            return FALSE;
        LAZYADD(ref active_battles, controller);
        if (Dm.num(LAZYLEN(active_battles)) == 1)
            start_broadcasting_network(BATTLE_ROYALE_CAMERA_NET);
        RegisterSignal(controller, COMSIG_QDELETING, nameof(battle_ended));
        return TRUE;
    }

    /// Drop reference when it kills itself
    // tg: code/game/objects/items/devices/battle_royale.dm:162
    [SignalHandler]
    public virtual void battle_ended(datum source = null, params object[] __extra)
    {
        LAZYREMOVE(ref active_battles, source);
        if (!Dm.truthy(LAZYLEN(active_battles)))
            stop_broadcasting_network(BATTLE_ROYALE_CAMERA_NET);
    }
}

/// Datum which controls the conflict
// tg: code/game/objects/items/devices/battle_royale.dm:170
public partial class datum_battle_royale_controller : datum
{
    /// Ways to describe that someone has died
    private static readonly DmList euphemisms = Dm.list(
        "cashed their last paycheque.",
        "didn't make it...",
        "didn't make the cut.",
        "had their head blown clean off!",
        "has been killed!",
        "has failed the challenge!",
        "has passed away.",
        "has died.",
        "is in a better place now.",
        "isn't going to be clocking in tomorrow!",
        "just flatlined.",
        "isn't today's winner.",
        "seems to have exploded!",
        "was just murdered on live tv!",
        "won't be making it to retirement.",
        "won't be getting back up after that one.");

    /// Ways to tell people not to salt in deadchat, surely effective
    private static readonly DmList condolences = Dm.list(
        "Better luck next time!",
        "But stay tuned, there's still everything to play for!",
        "Did you catch who did it?",
        "It looked like that one really hurt...",
        "Let's get that one on action replay!",
        "Let's have a moment of silence, please.",
        "Let's hope the next one does better.",
        "Someone please notify their next of kin.",
        "They had a good run.",
        "Too bad!",
        "What a shame!",
        "What an upset!",
        "What's going to happen next?",
        "Who could have seen that coming?",
        "Who will be next?");

    // tg: code/game/objects/items/devices/battle_royale.dm:215
    public override object Destroy(float? force = null)
    {
        contestant_implants = null;
        return base.Destroy(force);
    }

    /// An announcement from the pirate broadcast station
    private static void royale_announce(object text, string title, object sound)
    {
        priority_announce(text: text, title: title, sound: sound, has_important_message: TRUE, sender_override: I18n.T(Tx.rumble_royale_pirate_broadcast_station), color_override: "red");
    }

    /// Start a battle royale with the list of provided implants
    // tg: code/game/objects/items/devices/battle_royale.dm:220
    public virtual async DmTask<object> start(DmList implants = null, float battle_time = 10 * MINUTES)
    {
        List<object> region_names = new();
        foreach (object region in Dm.each(GLOB.battle_royale_regions))
            region_names.Add(region);
        chosen_area = pick(region_names.ToArray());
        foreach (obj_item_implant_explosive_battle_royale contestant_implant in Dm.each<obj_item_implant_explosive_battle_royale>(implants.Copy()))
        {
            await contestant_implant.start_battle(chosen_area, GLOB.battle_royale_regions[chosen_area] as DmList);
            if (QDELETED(contestant_implant))
                continue; // Might have exploded if it was removed from a person
            RegisterSignal(contestant_implant, COMSIG_QDELETING, nameof(implant_destroyed));
            if (!Dm.@in(contestant_implant, contestant_implants))
                contestant_implants.Add(contestant_implant);
        }

        if (length(contestant_implants) <= 1)
            return FALSE; // Well there's not much point is there

        royale_announce(
            Dm.text("Congratulations [], you have been chosen as the next site of the Rumble Royale! \nViewers across the sector will watch our [] lucky contestants battle their way into your [] and fight until only one is left standing! \nIf they don't make it in five minutes, they'll be disqualified. If you see one of our players struggling to get in, do lend them a hand... or don't, if you can live with the consequences!  \nAs a gesture of gratitude, we will be providing our premium broadcast to your entertainment monitors at no cost so that you can watch the excitement. \nBystanders are advised not to intervene... but if you do, make it look good for the camera!", station_name(), convert_integer_to_words(length(contestant_implants)), chosen_area),
            "Rumble Royale Beginning", Dm.resource("sound/announcer/alarm/nuke_alarm.ogg"));

        foreach (obj_item_implant_explosive_battle_royale contestant_implant in Dm.each<obj_item_implant_explosive_battle_royale>(contestant_implants.Copy()))
            await contestant_implant.announce();
        _addtimer(Dm.@new<datum_callback>(this, nameof(limit_area)), battle_time / 2, TIMER_DELETE_ME, file: "code/game/objects/items/devices/battle_royale.dm", line: 252);
        _addtimer(Dm.@new<datum_callback>(this, nameof(finish)), battle_time, TIMER_DELETE_ME, file: "code/game/objects/items/devices/battle_royale.dm", line: 253);
        return TRUE;
    }

    /// An implant was destroyed, hopefully because it exploded. Count how many competitors remain.
    // tg: code/game/objects/items/devices/battle_royale.dm:257
    [SignalHandler]
    public virtual void implant_destroyed(obj_item_implant implant = null, params object[] __extra)
    {
        contestant_implants.Remove(implant);
        if (!Dm.truthy(battle_running))
            return;

        if (length(contestant_implants) <= 1)
            announce_winner(implant);
        else if (Dm.truthy(announce_deaths))
        {
            string message;
            if (implant.imp_in == null)
                message = "Looks like someone removed and destroyed their implant, that's cheating!";
            else
                message = Dm.text("[] [] []", implant.imp_in.real_name, pick(euphemisms), pick(condolences));
            royale_announce(message, "Rumble Royale Casualty Report", Dm.resource("sound/announcer/notice/notice1.ogg"));
        }
    }

    /// There's only one person left, we have a winner!
    // tg: code/game/objects/items/devices/battle_royale.dm:276
    public virtual void announce_winner(obj_item_implant losing_implant = null)
    {
        battle_running = FALSE;
        if (length(contestant_implants) > 1)
            return;

        string message;
        mob_living loser = losing_implant.imp_in;
        obj_item_implant winning_implant = pop(contestant_implants) as obj_item_implant;
        mob_living winner = winning_implant?.imp_in;

        if (winner == null && loser == null)
            message = "Somehow, it seems like there's no winner tonight. What a disappointment!";
        else
        {
            string loser_text = loser == null ? "With the disqualification of the other remaining contestant" : Dm.text("With the death of []", loser.real_name);
            string winner_text = winner == null ? "we must sadly announce that the would-be winner has also been disqualified. Such bad showmanship!" : Dm.text("only [] remains. Congratulations, we have a winner!", winner.real_name);
            message = Dm.text("[], []", loser_text, winner_text);
        }

        if (winner != null)
        {
            Waiting.Detach(podspawn(Dm.list(
                Dm.kv("target", get_turf(winner)),
                Dm.kv("style", typeof(datum_pod_style_syndicate)),
                Dm.kv("spawn", typeof(obj_item_food_roast_dinner)))));
        }

        royale_announce(message, "Rumble Royale Winner", Dm.resource("sound/announcer/notice/notice1.ogg"));

        qdel(winning_implant); // You get to live!
        Waiting.Detach(remove_survivalist(winner));
        qdel(this);
    }

    // winner?.mind?.remove_antag_datum(/datum/antagonist/survivalist/battle_royale)
    private static async DmTask remove_survivalist(mob_living winner)
    {
        if (winner?.mind != null)
            await winner.mind.remove_antag_datum(typeof(datum_antagonist_survivalist_battle_royale));
    }

    /// Called halfway through the battle, if you've not made it to the designated battle zone we kill you
    // tg: code/game/objects/items/devices/battle_royale.dm:315
    public virtual void limit_area()
    {
        royale_announce(
            Dm.text("We're halfway done folks! And bad news to anyone who hasn't made it to the []... you're out!", chosen_area),
            "Rumble Royale Update", Dm.resource("sound/announcer/notice/notice1.ogg"));

        foreach (obj_item_implant_explosive_battle_royale contestant_implant in Dm.each<obj_item_implant_explosive_battle_royale>(contestant_implants.Copy()))
            contestant_implant.limit_areas();
    }

    /// Well you're out of time, bad luck
    // tg: code/game/objects/items/devices/battle_royale.dm:330
    public virtual async DmTask finish()
    {
        battle_running = FALSE;

        royale_announce(
            "Sorry remaining contestants, your time is up. We're sorry to announce that this edition of Royal Rumble has no winner. \nBetter luck next time!",
            "Rumble Royale Concluded", Dm.resource("sound/announcer/notice/notice1.ogg"));

        foreach (obj_item_implant_explosive_battle_royale contestant_implant in Dm.each<obj_item_implant_explosive_battle_royale>(contestant_implants.Copy()))
            await contestant_implant.explode();

        qdel(this);
    }
}
