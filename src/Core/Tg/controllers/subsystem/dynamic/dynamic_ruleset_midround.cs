// Translated from tgstation (snapshot 1d99bd7f): code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// PARTIAL (syndicate package A3, D316): the midround base, the from-ghosts and from-living bases, the midround traitor and mass traitors;
// syndicate N1c: the from-ghosts base's poll of the ghosts (SSpolling, since X2) and the nuclear operatives; N3: the clown operatives;
// gaps K1: the space changelings and the mass space changelings; gaps X5: the xenomorphs' alien infestation; the blob, with its infection (a crewman who pops into the overmind);
// the wizard (weight 0: a host executes it, DV1016); the morph and the slaughter demon (weight 0 as tg ships them); the nightmare,
// the paradox clone, the revenant, the space dragon, the spiders, the voidwalker, the space ninja and the fugitives (their hunters' ship ten minutes
// later); the pirates, light and heavy (a ransom threat at the communications consoles, the gang's ship two minutes later unless
// paid). the abductors; inert (DV346, never picked): the blood worms, the space ninja and the blob infection. The obsessed: any
// paid). the abductors; the blood worms; the blob infection; inert (DV346, never picked): the space ninja. The obsessed: any
// paid). the abductors; the blood worms; inert (DV346, never picked): the space ninja and the blob infection. The obsessed: any
// paid). the abductors; the blood worms; the blob infection; the space ninja. The obsessed: any
// living crewman with a brain, an antagonist
// too, gets the obsession brain trauma.

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1
public partial class datum_dynamic_ruleset_midround : datum_dynamic_ruleset
{
    /**
     * Collect candidates handles getting the broad pool of players we want to pick from
     *
     * You can sleep in this - say, if you wanted to poll players.
     */
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:14
    public virtual async DmTask<object> collect_candidates()
    {
        return Dm.list();
    }

    /**
     * Called when the ruleset is selected for false alarm
     */
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:20
    public virtual async DmTask false_alarm()
    {
        return;
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:23
public partial class datum_dynamic_ruleset_midround_spiders : datum_dynamic_ruleset_midround
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:40
    public override object can_be_selected()
    {
        return Dm.truthy(base.can_be_selected()) && Dm.truthy(Dm.bitand(GLOB.ghost_role_flags, GHOSTROLE_MIDROUND_EVENT)) && find_maintenance_spawn(atmos_sensitive: TRUE, require_darkness: TRUE) != null ? TRUE : FALSE;
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:43
    public override async DmTask execute()
    {
        float num_egg = Dm.num(get_antag_cap(length(GLOB.alive_player_list), egg_count));
        while (num_egg > 0)
        {
            turf spawn_loc = find_maintenance_spawn(atmos_sensitive: TRUE, require_darkness: TRUE) as turf;
            if (spawn_loc == null)
                break;
            obj_effect_mob_spawn_ghost_role_spider_midwife new_eggs = Dm.@new<obj_effect_mob_spawn_ghost_role_spider_midwife>(spawn_loc);
            new_eggs.amount_grown = 98;
            num_egg--;
        }

        _addtimer(Dm.@new<datum_callback>(this, nameof(announce_spiders)), rand(375, 600) * SECONDS, file: "code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm", line: 53);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:55
    public virtual async DmTask announce_spiders()
    {
        priority_announce(I18n.T("Unidentified lifesigns detected coming aboard []. Secure any exterior access, including ducting and ventilation.", station_name()), I18n.T("Lifesign Alert"), ANNOUNCER_ALIENS);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:58
    public override async DmTask false_alarm()
    {
        await announce_spiders();
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:62
public partial class datum_dynamic_ruleset_midround_pirates : datum_dynamic_ruleset_midround
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:74
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        pirate_pool = default_pirate_pool();
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:78
    public override object can_be_selected()
    {
        return Dm.num(Dm.truthy(base.can_be_selected()) && !Dm.truthy(SSmapping.is_planetary()) && Dm.truthy(Dm.bitand(GLOB.ghost_role_flags, GHOSTROLE_MIDROUND_EVENT)) && Dm.length(default_pirate_pool()) > 0);
    }

    // An abornmal ruleset that selects no players, but just spawns a pirate ship
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:82
    public override async DmTask execute()
    {
        await send_pirate_threat(pirate_pool);
    }

    /// Returns what pool of pirates to drawn from
    /// Returned list is mutated by the ruleset
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:87
    public virtual DmList default_pirate_pool()
    {
        return GLOB.light_pirate_gangs;
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:103  #define RANDOM_PIRATE_POOL "Random" (#undef at :120)
    private const string RANDOM_PIRATE_POOL = "Random";

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:105
    public override async DmTask<object> configure_ruleset(mob admin = null)
    {
        DmList admin_pool = Dm.list(Dm.kv(RULESET_CONFIG_CANCEL, TRUE), Dm.kv(RANDOM_PIRATE_POOL, TRUE));
        foreach (datum_pirate_gang gang in Dm.each<datum_pirate_gang>(default_pirate_pool()))
            admin_pool[gang.name] = gang;
        object picked = await tgui_input_list(admin, I18n.T("Select a pirate gang"), I18n.T("Pirate Gang Selection"), admin_pool);
        if (!Dm.truthy(picked) || Dm.eq(picked, RULESET_CONFIG_CANCEL))
            return RULESET_CONFIG_CANCEL;
        if (Dm.eq(picked, RANDOM_PIRATE_POOL))
            return null;

        pirate_pool = Dm.list(admin_pool[picked]);
        return null;
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:122  #define NO_ANSWER 0 (and :123-124; #undef at :217-219)
    private const int NEGATIVE_ANSWER = 2;

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:124
    public virtual async DmTask send_pirate_threat(DmList pirate_selection = null)
    {
        var chosen_gang = pick_n_take(pirate_selection) as datum_pirate_gang;
        //If there was nothing to pull from our requested list, stop here.
        if (chosen_gang == null)
        {
            message_admins("Error attempting to run the space pirate event, as the given pirate gangs list was empty.");
            return;
        }
        //set payoff
        float payoff = 0;
        datum_bank_account account = SSeconomy.get_dep_account(ACCOUNT_CAR);
        if (account != null)
            payoff = Math.Max(PAYOFF_MIN, FLOOR(Dm.num(account.account_balance) * 0.80f, 1000));
        var threat = await chosen_gang.generate_message(payoff) as datum_comm_message;
        //send message
        priority_announce(I18n.T("Incoming subspace communication. Secure channel opened at all communication consoles."), I18n.T("Incoming Message"), ((datum_centcom_announcer)SSstation.announcer).get_rand_report_sound());
        threat.answer_callback = Dm.@new<datum_callback>(this, nameof(pirates_answered), threat, chosen_gang, payoff, Dm.world.time);
        _addtimer(Dm.@new<datum_callback>(this, nameof(spawn_pirates), threat, chosen_gang), RESPONSE_MAX_TIME, file: "code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm", line: 139);
        GLOB.communications_controller.send_message(threat, unique: TRUE);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:142
    public virtual async DmTask pirates_answered(datum_comm_message threat = null, datum_pirate_gang chosen_gang = null, object payoff = null, object initial_send_time = null)
    {
        if (Dm.world.time > Dm.num(initial_send_time) + RESPONSE_MAX_TIME)
        {
            priority_announce(I18n.T(chosen_gang.response_too_late), sender_override: chosen_gang.ship_name, color_override: chosen_gang.announcement_color);
            return;
        }
        if (!Dm.truthy(threat?.answered))
            return;
        if (Dm.num(threat.answered) == NEGATIVE_ANSWER)
        {
            priority_announce(I18n.T(chosen_gang.response_rejected), sender_override: chosen_gang.ship_name, color_override: chosen_gang.announcement_color);
            return;
        }

        datum_bank_account plundered_account = SSeconomy.get_dep_account(ACCOUNT_CAR);
        if (plundered_account != null)
        {
            if (Dm.truthy(plundered_account.adjust_money(-Dm.num(payoff))))
            {
                chosen_gang.paid_off = TRUE;
                priority_announce(I18n.T(chosen_gang.response_received), sender_override: chosen_gang.ship_name, color_override: chosen_gang.announcement_color);
            }
            else
                priority_announce(I18n.T(chosen_gang.response_not_enough), sender_override: chosen_gang.ship_name, color_override: chosen_gang.announcement_color);
        }
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:160
    public virtual async DmTask spawn_pirates(datum_comm_message threat = null, datum_pirate_gang chosen_gang = null)
    {
        if (Dm.truthy(chosen_gang.paid_off))
            return;

        DmList candidates = await SSpolling.poll_ghost_candidates(I18n.T("Do you wish to be considered for a []", span_notice(I18n.T("pirate crew of []?", chosen_gang.name))), check_jobban: ROLE_TRAITOR, alert_pic: typeof(obj_item_claymore_cutlass), role_name_text: I18n.T("pirate crew")) as DmList ?? Dm.list();
        shuffle_inplace(candidates);

        string template_key = Dm.text("pirate_[]", chosen_gang.ship_template_id);
        var ship = SSmapping.shuttle_templates[template_key] as datum_map_template_shuttle_pirate;
        float x = rand(TRANSITIONEDGE, world.maxx - TRANSITIONEDGE - ship.width);
        float y = rand(TRANSITIONEDGE, world.maxy - TRANSITIONEDGE - ship.height);
        float z = SSmapping.empty_space.z_value;
        var T = locate(x, y, z) as turf;
        if (T == null)
            throw Dm.CRASH("Pirate event found no turf to load in", "code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm", 174);

        if (!Dm.truthy(await ship.load(T)))
            throw Dm.CRASH("Loading pirate ship failed!", "code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm", 177);

        //if the pirate has a "leader" type, fill that first
        DmList spawners = Dm.list();
        foreach (turf area_turf in Dm.each<turf>(ship.get_affected_turfs(T) as DmList))
        {
            foreach (obj_effect_mob_spawn_ghost_role_human_pirate spawner in Dm.each<obj_effect_mob_spawn_ghost_role_human_pirate>(area_turf.contents))
            {
                if (Dm.truthy(spawner.is_leader))
                    spawners.Insert(1, spawner);
                else
                    Dm.append(spawners, spawner);
            }
        }

        foreach (obj_effect_mob_spawn_ghost_role_human_pirate spawner in Dm.each<obj_effect_mob_spawn_ghost_role_human_pirate>(spawners))
        {
            if (Dm.length(candidates) > 0)
            {
                mob our_candidate = candidates[1] as mob;
                mob spawned_mob = spawner.create_from_ghost(our_candidate as mob_dead_observer) as mob;
                candidates.Remove(our_candidate);
                notify_ghosts(
                    I18n.T("The [] has an object of interest: []!", chosen_gang.ship_name, spawned_mob),
                    source: spawned_mob,
                    header: I18n.T("Pirates!"));
            }
            else
            {
                notify_ghosts(
                    I18n.T("The [] has an object of interest: []!", chosen_gang.ship_name, spawner),
                    source: spawner,
                    header: I18n.T("Pirate Spawn Here!"));
            }
        }

        priority_announce(I18n.T(chosen_gang.arrival_announcement), sender_override: chosen_gang.ship_name);
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:90
public partial class datum_dynamic_ruleset_midround_pirates_heavy : datum_dynamic_ruleset_midround_pirates
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:100
    public override DmList default_pirate_pool()
    {
        return GLOB.heavy_pirate_gangs;
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:224
public partial class datum_dynamic_ruleset_midround_from_ghosts : datum_dynamic_ruleset_midround
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:228
    public override object can_be_selected()
    {
        // SHOULD_CALL_PARENT(TRUE)
        return Dm.num(Dm.truthy(base.can_be_selected()) && Dm.truthy(Dm.bitand(GLOB.ghost_role_flags, GHOSTROLE_MIDROUND_EVENT)));
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:232
    public override object get_candidate_mind(mob candidate = null)
    {
        // Ghost roles will always get a fresh mind
        return Dm.@new<datum_mind>(candidate.key);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:236
    public override async DmTask prepare_for_role(datum_mind candidate = null)
    {
        mob body = create_ruleset_body() as mob; // tg types it /mob/living, but DM does not check: the blob's body is its overmind, a /mob/eye
        if (body == null)
            return;
        await candidate.transfer_to(body, force_key_move: TRUE); // yoinks the candidate's client
        if (ishuman(body) && Dm.truthy(await apply_prefs_to_body(body as mob_living_carbon_human)))
            on_prefs_applied(body as mob_living_carbon_human);
    }

    /**
     * Handles making the body for the candidate
     *
     * Handling loc is not necessary here - you can do it in assign_role
     *
     * Returning null will skip body creation entirely, though you will be expected to do it yourself in assign_role
     */
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:251
    public virtual object create_ruleset_body()
    {
        return Dm.@new<mob_living_carbon_human>();
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:254
    public override async DmTask<object> collect_candidates()
    {
        object readable_poll_role = Dm.truthy(candidate_role) ? candidate_role : pref_flag;
        if (readable_poll_role == null)
        {
            stack_trace(Dm.text("[]: No candidate role or pref_flag set, give it a human readable candidate roll at the bare minimum.", config_tag), "code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm", 257);
            readable_poll_role = "Some Midround Antagonist Without A Role Set (Yell At Coders)";
        }

        return await SSpolling.poll_candidates(
            group: await trim_candidates(Dm.bitor(GLOB.dead_player_list, GLOB.current_observers_list) as DmList) as DmList,
            question: Dm.text("Looking for volunteers to become [] for []", span_notice(Dm.str(readable_poll_role)), span_danger(Dm.str(name))),
            // check_jobban = list(ROLE_SYNDICATE, jobban_flag || pref_flag), // Not necessary, handled in trim_candidates()
            // role = pref_flag, // Not necessary, handled in trim_candidates()
            poll_time: 30 * SECONDS,
            alert_pic: signup_atom_appearance,
            role_name_text: readable_poll_role);
    }

    /**
     * Handles prepping the body with the candidate's prefs
     *
     * Applies prefs to a given body. Usually that's what you want, but sometimes you don't, in which case you can override this proc.
     * Returns TRUE if prefs were applied
     */
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:276
    public virtual async DmTask<object> apply_prefs_to_body(mob_living_carbon_human body = null)
    {
        body.client?.prefs.safe_transfer_prefs_to(body);
        await body.dna.remove_all_mutations();
        body.dna.update_dna_identity();
        return TRUE;
    }

    /**
     * Handles anything extra you want to happen after applying prefs
     */
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:285
    public virtual void on_prefs_applied(mob_living_carbon_human body = null)
    {
        return;
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:288
public partial class datum_dynamic_ruleset_midround_from_ghosts_wizard : datum_dynamic_ruleset_midround_from_ghosts
{
    // DEVIATION(DV1016): the midround wizard, as the roundstart one, runs only when a host executes it from the Dynamic panel.
    public override object get_weight(float? population_size = null, float? tier = null) => 0;

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:308
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        await candidate.add_antag_datum(typeof(datum_antagonist_wizard)); // moves to lair for us
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:311
public partial class datum_dynamic_ruleset_midround_from_ghosts_nukies : datum_dynamic_ruleset_midround_from_ghosts
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:332
    public override async DmTask<object> create_execute_args()
    {
        return Dm.list(
            Dm.@new<datum_team_nuclear>(),
            get_most_experienced(selected_minds, pref_flag));
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:338
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        var nuke_team = Dm.arg<datum_team>(__extra, 0);
        object most_experienced = Dm.arg(__extra, 1);
        if (most_experienced == candidate)
            await candidate.add_antag_datum(typeof(datum_antagonist_nukeop_leader), nuke_team); // moves to nuke base for us
        else
            await candidate.add_antag_datum(typeof(datum_antagonist_nukeop), nuke_team); // moves to nuke base for us
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:344
    public override object round_result()
    {
        var nukie = (selected_minds[1] as datum_mind).has_antag_datum(typeof(datum_antagonist_nukeop)) as datum_antagonist_nukeop;
        var nuke_team = nukie.get_team() as datum_team_nuclear;
        object result = nuke_team.get_result();
        switch (Dm.num(result))
        {
            case NUKE_RESULT_FLUKE:
                SSticker.mode_result = "loss - syndicate nuked - disk secured";
                SSticker.news_report = NUKE_SYNDICATE_BASE;
                break;
            case NUKE_RESULT_NUKE_WIN:
                SSticker.mode_result = "win - syndicate nuke";
                SSticker.news_report = STATION_DESTROYED_NUKE;
                break;
            case NUKE_RESULT_NOSURVIVORS:
                SSticker.mode_result = "halfwin - syndicate nuke - did not evacuate in time";
                SSticker.news_report = STATION_DESTROYED_NUKE;
                break;
            case NUKE_RESULT_WRONG_STATION:
                SSticker.mode_result = "halfwin - blew wrong station";
                SSticker.news_report = NUKE_MISS;
                break;
            case NUKE_RESULT_WRONG_STATION_DEAD:
                SSticker.mode_result = "halfwin - blew wrong station - did not evacuate in time";
                SSticker.news_report = NUKE_MISS;
                break;
            case NUKE_RESULT_CREW_WIN_SYNDIES_DEAD:
                SSticker.mode_result = "loss - evacuation - disk secured - syndi team dead";
                SSticker.news_report = OPERATIVES_KILLED;
                break;
            case NUKE_RESULT_CREW_WIN:
                SSticker.mode_result = "loss - evacuation - disk secured";
                SSticker.news_report = OPERATIVES_KILLED;
                break;
            case NUKE_RESULT_DISK_LOST:
                SSticker.mode_result = "halfwin - evacuation - disk not secured";
                SSticker.news_report = OPERATIVE_SKIRMISH;
                break;
            case NUKE_RESULT_DISK_STOLEN:
                SSticker.mode_result = "halfwin - detonation averted";
                SSticker.news_report = OPERATIVE_SKIRMISH;
                break;
            default:
                SSticker.mode_result = "halfwin - interrupted";
                SSticker.news_report = OPERATIVE_SKIRMISH;
                break;
        }
        return null;
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1112
public partial class datum_dynamic_ruleset_midround_from_living : datum_dynamic_ruleset_midround
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1116
    public override async DmTask<object> collect_candidates()
    {
        return GLOB.alive_player_list;
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1119
    public override async DmTask<object> is_valid_candidate(mob candidate = null, client candidate_client = null)
    {
        if (Dm.eq(candidate.stat, DEAD) || candidate.mind == null)
            return FALSE;
        // only pick members of the crew
        if (!Dm.truthy(job_check(candidate)))
            return FALSE;
        if (!Dm.truthy(antag_check(candidate)))
            return FALSE;
        // checks for stuff like bitrunner avatars and ghost mafia
        if (HAS_TRAIT(candidate, TRAIT_MIND_TEMPORARILY_GONE) || HAS_TRAIT(candidate, TRAIT_TEMPORARY_BODY))
            return FALSE;
        // SEND_SIGNAL(candidate, COMSIG_MOB_MIND_BEFORE_MIDROUND_ROLL, src, pref_flag) & CANCEL_ROLL (rules 11.1 (e), a value)
        if (Dm.truthy(Dm.bitand(!Dm.truthy(candidate._listen_lookup?[COMSIG_MOB_MIND_BEFORE_MIDROUND_ROLL]) ? (object)NONE : candidate._SendSignal(COMSIG_MOB_MIND_BEFORE_MIDROUND_ROLL, Dm.list(candidate, this, pref_flag)), CANCEL_ROLL)))
            return FALSE;
        return await base.is_valid_candidate(candidate, candidate_client);
    }

    /// Checks if the candidate is a valid job for this ruleset - by default you probably only want crew members. (Return FALSE to mark the candidate invalid)
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1135
    public virtual object job_check(mob candidate = null)
    {
        if (!Dm.truthy(Dm.bitand(candidate.mind.assigned_role.job_flags, JOB_CREW_MEMBER)))
            return FALSE;
        if (Dm.@in(candidate.mind.assigned_role.title, get_blacklisted_roles()))
            return FALSE;
        return TRUE;
    }

    /// Checks if the candidate is an antag - most of the time you don't want to double dip. (Return FALSE to mark the candidate invalid)
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1143
    public virtual object antag_check(mob candidate = null)
    {
        return Dm.num(!Dm.truthy(candidate.is_antag()));
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1147
public partial class datum_dynamic_ruleset_midround_from_living_traitor : datum_dynamic_ruleset_midround_from_living
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1161
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        await candidate.add_antag_datum(typeof(datum_antagonist_traitor));
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1164
    public override async DmTask false_alarm()
    {
        priority_announce(
            "Attention crew, it appears that someone on your station has hijacked your telecommunications and broadcasted an unknown signal.",
            Dm.text("[] High-Priority Update", command_name())
        );
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:380
public partial class datum_dynamic_ruleset_midround_from_ghosts_nukies_clown : datum_dynamic_ruleset_midround_from_ghosts_nukies
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:390
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        var nuke_team = Dm.arg<datum_team>(__extra, 0);
        object most_experienced = Dm.arg(__extra, 1);
        if (most_experienced == candidate)
            await candidate.add_antag_datum(typeof(datum_antagonist_nukeop_leader_clownop), nuke_team); // moves to nuke base for us
        else
            await candidate.add_antag_datum(typeof(datum_antagonist_nukeop_clownop), nuke_team); // moves to nuke base for us
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1186 (silicons SI8, D326)
public partial class datum_dynamic_ruleset_midround_from_living_malf_ai : datum_dynamic_ruleset_midround_from_living
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1202
    public override object get_always_blacklisted_roles() => Dm.list();

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1205
    public override object job_check(mob candidate = null) => candidate.mind.assigned_role is datum_job_ai ? TRUE : FALSE;

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1208
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        await candidate.add_antag_datum(typeof(datum_antagonist_malf_ai));
        if (!prob(33) || !isAI(candidate.current))
            return;
        priority_announce("Ion storm detected near the station. Please check all AI-controlled equipment for errors.", "Anomaly Alert", ANNOUNCER_IONSTORM);
        mob_living_silicon new_malf_ai = (mob_living_silicon)candidate.current;
        obj_machinery_ai_law_rack_base rack = new_malf_ai.get_law_rack() as obj_machinery_ai_law_rack_base;
        if (rack != null)
            await rack.scramble_ai_rack(
                base_ion_prob: 100,
                sub_ion_prob: 10,
                ion_limit: 1);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1222
    public override object can_be_selected() => Dm.truthy(base.can_be_selected()) && !HAS_TRAIT(SSstation, STATION_TRAIT_HUMAN_AI) ? TRUE : FALSE;
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:703 (gaps K1)
public partial class datum_dynamic_ruleset_midround_from_ghosts_space_changeling : datum_dynamic_ruleset_midround_from_ghosts
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:717
    public override object create_ruleset_body()
    {
        return null; // handled by generate_changeling_meteor() entirely
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:720
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        await generate_changeling_meteor(candidate);
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1225
public partial class datum_dynamic_ruleset_midround_from_living_blob : datum_dynamic_ruleset_midround_from_living
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1241
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        await candidate.add_antag_datum(typeof(datum_antagonist_blob_infection));
        notify_ghosts(
            I18n.T("[] has become a blob host!", candidate.current.real_name),
            source: candidate.current,
            header: I18n.T("So Bulbous..."));
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:396  (the blob B3)
public partial class datum_dynamic_ruleset_midround_from_ghosts_blob : datum_dynamic_ruleset_midround_from_ghosts
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:417
    public override object create_ruleset_body()
    {
        return Dm.@new<mob_eye_blob>(get_blobspawn(), starting_points);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:420
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        return; // everything is handled by blob new()
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:423
    public virtual object get_blobspawn()
    {
        if (!Dm.truthy(length(GLOB.blobstart)))
        {
            obj_effect_landmark_observer_start @default = Dm.locate<obj_effect_landmark_observer_start>(GLOB.landmarks_list);
            return get_turf(@default);
        }

        return pick(GLOB.blobstart);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:430
    public override async DmTask false_alarm()
    {
        priority_announce(I18n.T("Confirmed outbreak of level 5 biohazard aboard []. All personnel must contain the outbreak.", station_name()), I18n.T("Biohazard Alert"), ANNOUNCER_OUTBREAK5);

        // Set status displays to biohazard alert even for false alarm
        send_status_display_biohazard_alert();
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:436  (gaps X5, D333: the alien infestation, larvae from a vent)
public partial class datum_dynamic_ruleset_midround_from_ghosts_xenomorph : datum_dynamic_ruleset_midround_from_ghosts
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:456
    [DmParams("dynamic_config")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        max_antag_cap = Dm.num(max_antag_cap) + Dm.num(prob(50)); // 50% chance to get a second xeno, free!
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:460
    public override object can_be_selected()
    {
        return Dm.num(Dm.truthy(base.can_be_selected()) && Dm.length(find_vent_spawns()) > 0);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:463
    public override async DmTask execute()
    {
        await base.execute();
        _addtimer(Dm.@new<datum_callback>(this, nameof(announce_xenos)), rand(375, 600) * SECONDS, file: "code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm", line: 465);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:467
    public virtual async DmTask announce_xenos()
    {
        priority_announce(I18n.T("Unidentified lifesigns detected coming aboard []. Secure any exterior access, including ducting and ventilation.", station_name()), I18n.T("Lifesign Alert"), ANNOUNCER_ALIENS);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:470
    public override async DmTask false_alarm()
    {
        await announce_xenos();
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:473
    public override object create_ruleset_body()
    {
        return Dm.@new<mob_living_carbon_alien_larva>();
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:476
    public override async DmTask<object> create_execute_args()
    {
        return Dm.list(find_vent_spawns());
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:479
    [DmParams("candidate", "vent_list")]
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        DmList vent_list = Dm.arg<DmList>(__extra, 0);
        // xeno login gives antag datums
        obj vent = (Dm.length(vent_list) >= 2 ? pick_n_take(vent_list) : vent_list[1]) as obj;
        await ((mob_living)candidate.current).move_into_vent(vent as obj_machinery_atmospherics_components);
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:485
public partial class datum_dynamic_ruleset_midround_from_ghosts_blood_worms : datum_dynamic_ruleset_midround_from_ghosts
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:503
    public override object can_be_selected()
    {
        return Dm.num(Dm.truthy(base.can_be_selected()) && Dm.length(find_vent_spawns()) > 0);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:506
    public override async DmTask execute()
    {
        await base.execute();
        _addtimer(Dm.@new<datum_callback>(this, nameof(announce_worms)), rand(450, 750) * SECONDS, file: "code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm", line: 507);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:510
    public override object create_ruleset_body()
    {
        // DEVIATION(DV1498): born on a vent's turf; tg's nullspace hatchling logs a runtime (basic.dm:117)
        DmList vents = find_vent_spawns() as DmList;
        return Dm.@new<mob_living_basic_blood_worm_hatchling>(Dm.length(vents) > 0 ? get_turf(vents[1] as atom) : null);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:513
    public override async DmTask<object> create_execute_args()
    {
        return Dm.list(find_vent_spawns());
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:516
    [DmParams("candidate", "vent_list")]
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        DmList vent_list = Dm.arg<DmList>(__extra, 0);
        await candidate.add_antag_datum(typeof(datum_antagonist_blood_worm));
        obj vent = (Dm.length(vent_list) >= 2 ? pick_n_take(vent_list) : vent_list[1]) as obj;
        await ((mob_living)candidate.current).move_into_vent(vent as obj_machinery_atmospherics_components);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:521
    public virtual async DmTask announce_worms()
    {
        priority_announce(I18n.T("Unidentified lifesigns detected coming aboard []. Secure any exterior access, including ducting and ventilation.", station_name()), I18n.T("Lifesign Alert"), ANNOUNCER_ALIENS);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:524
    public override async DmTask false_alarm()
    {
        await announce_worms();
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:526
public partial class datum_dynamic_ruleset_midround_from_ghosts_nightmare : datum_dynamic_ruleset_midround_from_ghosts
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:538
    public override async DmTask<object> apply_prefs_to_body(mob_living_carbon_human body = null)
    {
        await DmTask.CompletedTask;
        return FALSE;
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:541
    public override object can_be_selected()
        => Dm.truthy(base.can_be_selected()) && find_maintenance_spawn(atmos_sensitive: TRUE, require_darkness: TRUE) != null ? TRUE : FALSE;

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:544
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        await candidate.add_antag_datum(typeof(datum_antagonist_nightmare));
        ((mob_living_carbon_human)candidate.current).set_species(typeof(datum_species_shadow_nightmare));
        await candidate.current.forceMove(find_maintenance_spawn(atmos_sensitive: TRUE, require_darkness: TRUE) as atom);
        playsound(candidate.current, Dm.resource("sound/effects/magic/ethereal_exit.ogg"), 50, TRUE, -1);
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:591
public partial class datum_dynamic_ruleset_midround_from_ghosts_abductors : datum_dynamic_ruleset_midround_from_ghosts
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:601
    public override object can_be_selected()
    {
        if (!Dm.truthy(base.can_be_selected()))
            return FALSE;
        float num_abductors = 0;
        foreach (datum_team_abductor_team team in Dm.each<datum_team_abductor_team>(GLOB.antagonist_teams))
            num_abductors++;
        return num_abductors < 4 ? TRUE : FALSE;
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:610
    public override async DmTask<object> create_execute_args()
    {
        return Dm.list(await Dm.new_async<datum_team_abductor_team>());
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:613
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        var team = Dm.arg<datum_team_abductor_team>(__extra, 0);
        if (candidate == selected_minds[1])
            await candidate.add_antag_datum(typeof(datum_antagonist_abductor_scientist), team); // sets species and moves to spawn point
        else
            await candidate.add_antag_datum(typeof(datum_antagonist_abductor_agent), team); // sets species and moves to spawn point
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:550
public partial class datum_dynamic_ruleset_midround_from_ghosts_space_dragon : datum_dynamic_ruleset_midround_from_ghosts
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:569
    public override object can_be_selected()
        => Dm.truthy(base.can_be_selected()) && find_space_spawn() != null ? TRUE : FALSE;

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:572
    public override object create_ruleset_body()
    {
        // DEVIATION(DV1478): tg makes the dragon in nullspace, which its basic mob Initialize reports as a runtime
        // (basic.dm:118) before assign_role moves it to a space spawn; it is made at that spawn instead.
        return Dm.@new<mob_living_basic_space_dragon>(find_space_spawn());
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:575
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        await candidate.add_antag_datum(typeof(datum_antagonist_space_dragon));
        await candidate.current.forceMove(find_space_spawn() as atom);
        playsound(candidate.current, Dm.resource("sound/effects/magic/ethereal_exit.ogg"), 50, TRUE, -1);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:580
    public override async DmTask execute()
    {
        await base.execute();
        _addtimer(Dm.@new<datum_callback>(this, nameof(announce_space_dragon)), rand(5, 10) * SECONDS, file: "code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm", line: 582);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:584
    public virtual async DmTask announce_space_dragon()
    {
        priority_announce(I18n.T("A large organic energy flux has been recorded near of [], please stand-by.", station_name()), I18n.T("Lifesign Alert"));
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:587
    public override async DmTask false_alarm()
    {
        await announce_space_dragon();
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:738
public partial class datum_dynamic_ruleset_midround_from_ghosts_paradox_clone : datum_dynamic_ruleset_midround_from_ghosts
{
    private const string RANDOM_CLONE_TARGET = "Random";

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:754
    [DmParams("dynamic_config")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        max_antag_cap = Dm.num(max_antag_cap) + Dm.num(prob(bonus_clone_chance));
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:758
    public override object can_be_selected()
    {
        if (clone_target_ref != null && clone_target_ref.resolve() == null) // our chosen original was deleted while we were polling, bail
            return FALSE;
        return Dm.truthy(base.can_be_selected()) && find_clone() != null && find_maintenance_spawn(atmos_sensitive: TRUE, require_darkness: FALSE) != null ? TRUE : FALSE;
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:765
    public override async DmTask<object> configure_ruleset(mob admin = null)
    {
        DmList admin_pool = Dm.list(Dm.kv(RULESET_CONFIG_CANCEL, TRUE), Dm.kv(RANDOM_CLONE_TARGET, TRUE));
        foreach (mob_living_carbon_human target in Dm.each_cast<mob_living_carbon_human>(find_clone_candidates()))
            admin_pool[Dm.text("[], the []", target.real_name, target.mind.assigned_role.title)] = target;
        object picked = await tgui_input_list(admin, I18n.T("Select a crewmember to clone"), I18n.T("Clone Target"), admin_pool);
        if (!Dm.truthy(picked) || Dm.eq(picked, RULESET_CONFIG_CANCEL))
            return RULESET_CONFIG_CANCEL;
        if (!Dm.eq(picked, RANDOM_CLONE_TARGET))
            clone_target_ref = WEAKREF(admin_pool[picked] as datum) as datum_weakref;
        return null;
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:778
    public override async DmTask<object> collect_candidates()
    {
        mob_living_carbon_human original = (clone_target_ref?.resolve() ?? find_clone()) as mob_living_carbon_human;
        if (original == null)
            return Dm.list();
        clone_target_ref = WEAKREF(original) as datum_weakref;
        candidate_role = I18n.T("clone of [] ([])", original.real_name, original.mind.assigned_role.title);
        return await base.collect_candidates();
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:786
    public override async DmTask<object> create_execute_args()
    {
        await DmTask.CompletedTask;
        return Dm.list(clone_target_ref.resolve());
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:789
    public override object create_ruleset_body()
    {
        return null; // handled by assign_role() entirely
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:792
    [DmParams("candidate", "good_version")]
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        mob_living_carbon_human good_version = Dm.arg<mob_living_carbon_human>(__extra, 0);
        mob_living_carbon_human bad_version = await good_version.make_full_human_copy(find_maintenance_spawn(atmos_sensitive: TRUE, require_darkness: FALSE) as turf) as mob_living_carbon_human;
        await candidate.transfer_to(bad_version, force_key_move: TRUE);

        datum_antagonist_paradox_clone antag = await candidate.add_antag_datum(typeof(datum_antagonist_paradox_clone)) as datum_antagonist_paradox_clone;
        await antag.setup_clone(good_version.mind);

        playsound(bad_version, Dm.resource("sound/items/weapons/zapbang.ogg"), 30, TRUE);
        await bad_version.put_in_hands(Dm.@new<obj_item_storage_toolbox_mechanical>()); //so they dont get stuck in maints
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:802
    public virtual object find_clone()
    {
        DmList possible_targets = find_clone_candidates();
        if (Dm.length(possible_targets) > 0)
            return pick(possible_targets);
        return null;
    }

    /// Returns every crewmember currently valid to be cloned
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:809
    public virtual DmList find_clone_candidates()
    {
        DmList possible_targets = Dm.list();

        foreach (mob_living_carbon_human player in Dm.each<mob_living_carbon_human>(GLOB.player_list))
        {
            if (player.client == null || player.mind == null || IS_UNCONSCIOUS_OR_CRIT(player))
                continue;
            if (!Dm.truthy(Dm.bitand(player.mind.assigned_role.job_flags, JOB_CREW_MEMBER)))
                continue;
            possible_targets.Add(player);
        }

        return possible_targets;
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:847
public partial class datum_dynamic_ruleset_midround_from_ghosts_fugitives : datum_dynamic_ruleset_midround_from_ghosts
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:865
    public override object can_be_selected()
    {
        return Dm.num(Dm.truthy(base.can_be_selected()) && !Dm.truthy(SSmapping.is_planetary()) && find_maintenance_spawn(atmos_sensitive: TRUE, require_darkness: FALSE) != null);
    }

    // If less than a certain number of candidates accept the poll, it varies how many antags are spawned
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:869
    public override async DmTask<object> collect_candidates()
    {
        object dot = await base.collect_candidates();
        if (Dm.length(dot) <= 1 || prob(30 - (Dm.length(dot) * 2)))
        {
            min_antag_cap = 1;
            max_antag_cap = 1;
        }
        return dot;
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:875
    public override async DmTask<object> create_execute_args()
    {
        return Dm.list(
            await Dm.new_async<datum_team_fugitive>(),
            find_maintenance_spawn(atmos_sensitive: TRUE, require_darkness: FALSE));
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:881  #define RANDOM_BACKSTORY "Random" (#undef at :917)
    private const string RANDOM_BACKSTORY = "Random";

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:883
    public override async DmTask<object> configure_ruleset(mob admin = null)
    {
        DmList fugitive_backstories = Dm.list(
            FUGITIVE_BACKSTORY_CULTIST,
            FUGITIVE_BACKSTORY_INVISIBLE,
            FUGITIVE_BACKSTORY_PRISONER,
            FUGITIVE_BACKSTORY_SYNTH,
            FUGITIVE_BACKSTORY_WALDO,
            RANDOM_BACKSTORY,
            RULESET_CONFIG_CANCEL);
        DmList hunter_backstories = Dm.list(
            HUNTER_PACK_BOUNTY,
            HUNTER_PACK_COPS,
            HUNTER_PACK_MI13,
            HUNTER_PACK_PSYKER,
            HUNTER_PACK_RUSSIAN,
            RANDOM_BACKSTORY,
            RULESET_CONFIG_CANCEL);

        object picked_fugitive_backstory = await tgui_input_list(admin, I18n.T("Select a fugitive backstory"), I18n.T("Fugitive Backstory"), fugitive_backstories);
        if (!Dm.truthy(picked_fugitive_backstory) || Dm.eq(picked_fugitive_backstory, RULESET_CONFIG_CANCEL))
            return RULESET_CONFIG_CANCEL;
        if (!Dm.eq(picked_fugitive_backstory, RANDOM_BACKSTORY))
            fugitive_backstory = picked_fugitive_backstory;

        object picked_hunter_backstory = await tgui_input_list(admin, I18n.T("Select a hunter backstory"), I18n.T("Hunter Backstory"), hunter_backstories);
        if (!Dm.truthy(picked_hunter_backstory) || Dm.eq(picked_hunter_backstory, RULESET_CONFIG_CANCEL))
            return RULESET_CONFIG_CANCEL;
        if (!Dm.eq(picked_hunter_backstory, RANDOM_BACKSTORY))
            hunter_backstory = picked_hunter_backstory;

        return null;
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:919
    public override async DmTask execute()
    {
        if (Dm.length(selected_minds) == 1)
            fugitive_backstory ??= pick(
                FUGITIVE_BACKSTORY_INVISIBLE,
                FUGITIVE_BACKSTORY_WALDO);
        else
            fugitive_backstory ??= pick(
                FUGITIVE_BACKSTORY_CULTIST,
                FUGITIVE_BACKSTORY_PRISONER,
                FUGITIVE_BACKSTORY_SYNTH);

        hunter_backstory ??= pick(
            HUNTER_PACK_COPS,
            HUNTER_PACK_RUSSIAN,
            HUNTER_PACK_BOUNTY,
            HUNTER_PACK_PSYKER,
            HUNTER_PACK_MI13);
        await base.execute();
        _addtimer(Dm.@new<datum_callback>(this, nameof(check_spawn_hunters), 10 * MINUTES), 1 * MINUTES, file: "code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm", line: 940);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:942
    [DmParams("candidate", "team", "team_spawn")]
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        var team = Dm.arg<datum_team_fugitive>(__extra, 0);
        var team_spawn = Dm.arg<turf>(__extra, 1);
        await candidate.current.forceMove(team_spawn);
        await equip_fugitive(candidate.current as mob_living_carbon_human, team);
        if (candidate == selected_minds[1])
            await equip_fugitive_leader(candidate.current as mob_living_carbon_human);
        playsound(candidate.current, Dm.resource("sound/items/weapons/emitter.ogg"), 50, TRUE);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:949
    public virtual async DmTask equip_fugitive(mob_living_carbon_human fugitive = null, datum_team_fugitive team = null)
    {
        fugitive.set_species(typeof(datum_species_human));
        await randomize_human_normie(fugitive);

        var antag = await Dm.new_async<datum_antagonist_fugitive>();
        antag.backstory = Dm.str(fugitive_backstory);
        await fugitive.mind.add_antag_datum(antag, team);
        // Should really datumize this at some point
        switch (Dm.str(fugitive_backstory))
        {
            case FUGITIVE_BACKSTORY_PRISONER:
                await fugitive.equipOutfit(typeof(datum_outfit_prisoner));
                break;
            case FUGITIVE_BACKSTORY_CULTIST:
                await fugitive.equipOutfit(typeof(datum_outfit_yalp_cultist));
                break;
            case FUGITIVE_BACKSTORY_WALDO:
                await fugitive.equipOutfit(typeof(datum_outfit_waldo));
                break;
            case FUGITIVE_BACKSTORY_SYNTH:
                await fugitive.equipOutfit(typeof(datum_outfit_synthetic));
                break;
            case FUGITIVE_BACKSTORY_INVISIBLE:
                await fugitive.equipOutfit(typeof(datum_outfit_invisible_man));
                break;
        }
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:969
    public virtual async DmTask equip_fugitive_leader(mob_living_carbon_human fugitive = null)
    {
        turf leader_turf = get_turf(fugitive);
        var toolbox = await Dm.new_async<obj_item_storage_toolbox_mechanical>(leader_turf);
        await fugitive.put_in_hands(toolbox);

        switch (Dm.str(fugitive_backstory))
        {
            case FUGITIVE_BACKSTORY_SYNTH:
                await Dm.new_async<obj_item_choice_beacon_augments>(leader_turf);
                await Dm.new_async<obj_item_autosurgeon>(leader_turf);
                break;
        }
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:979
    public virtual async DmTask check_spawn_hunters(object remaining_time = null)
    {
        //if the emergency shuttle has been called, spawn hunters now to give them a chance
        if (Dm.num(remaining_time) == 0 || !datum_controller_subsystem_shuttle.EMERGENCY_IDLE_OR_RECALLED())
        {
            await spawn_hunters();
            return;
        }
        _addtimer(Dm.@new<datum_callback>(this, nameof(check_spawn_hunters), Dm.num(remaining_time) - 1 * MINUTES), 1 * MINUTES, file: "code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm", line: 984);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:986
    public virtual async DmTask spawn_hunters()
    {
        DmList candidates = await SSpolling.poll_ghost_candidates(I18n.T("Do you wish to be considered for a group of []?", span_notice(Dm.str(hunter_backstory))), check_jobban: Dm.list(ROLE_FUGITIVE_HUNTER, ROLE_SYNDICATE), alert_pic: typeof(obj_machinery_sleeper), role_name_text: hunter_backstory) as DmList ?? Dm.list();
        shuffle_inplace(candidates);

        datum_map_template_shuttle_hunter ship = null;
        switch (Dm.str(hunter_backstory))
        {
            case HUNTER_PACK_COPS:
                ship = await Dm.new_async<datum_map_template_shuttle_hunter_space_cop>();
                break;
            case HUNTER_PACK_RUSSIAN:
                ship = await Dm.new_async<datum_map_template_shuttle_hunter_russian>();
                break;
            case HUNTER_PACK_BOUNTY:
                ship = await Dm.new_async<datum_map_template_shuttle_hunter_bounty>();
                break;
            case HUNTER_PACK_PSYKER:
                ship = await Dm.new_async<datum_map_template_shuttle_hunter_psyker>();
                break;
            case HUNTER_PACK_MI13:
                ship = await Dm.new_async<datum_map_template_shuttle_hunter_mi13_foodtruck>();
                break;
        }

        float x = rand(TRANSITIONEDGE, world.maxx - TRANSITIONEDGE - ship.width);
        float y = rand(TRANSITIONEDGE, world.maxy - TRANSITIONEDGE - ship.height);
        float z = SSmapping.empty_space.z_value;
        var placement_turf = locate(x, y, z) as turf;
        if (placement_turf == null)
            throw Dm.CRASH("Fugitive Hunters (Created from fugitive event) found no turf to load in", "code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm", 1008);
        if (!Dm.truthy(await ship.load(placement_turf)))
            throw Dm.CRASH(Dm.text("Loading [] ship failed!", hunter_backstory), "code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm", 1010);

        foreach (turf shuttle_turf in Dm.each<turf>(ship.get_affected_turfs(placement_turf) as DmList))
        {
            foreach (obj_effect_mob_spawn_ghost_role_human_fugitive spawner in Dm.each<obj_effect_mob_spawn_ghost_role_human_fugitive>(shuttle_turf.contents))
            {
                if (Dm.length(candidates) > 0)
                {
                    mob our_candidate = candidates[1] as mob;
                    mob spawned_mob = spawner.create_from_ghost(our_candidate as mob_dead_observer) as mob;
                    candidates.Remove(our_candidate);
                    notify_ghosts(
                        I18n.T("[] has awoken: []!", spawner.prompt_name, spawned_mob),
                        source: spawned_mob,
                        header: I18n.T("Come look!"));
                }
                else
                {
                    notify_ghosts(
                        I18n.T("[] spawner has been created!", spawner.prompt_name),
                        source: spawner,
                        header: I18n.T("Spawn Here!"));
                }
            }
        }

        DmList announcement_text_list = Dm.list();
        string announcement_title = "";
        switch (Dm.str(hunter_backstory))
        {
            case HUNTER_PACK_COPS:
                Dm.append(announcement_text_list, I18n.T("Attention Crew of [], this is the Police. A wanted criminal has been reported taking refuge on your station.", station_name()));
                Dm.append(announcement_text_list, I18n.T("We have a warrant from the SSC authorities to take them into custody. Officers have been dispatched to your location."));
                Dm.append(announcement_text_list, I18n.T("We demand your cooperation in bringing this criminal to justice."));
                announcement_title += I18n.T("Spacepol Command");
                break;
            case HUNTER_PACK_RUSSIAN:
                Dm.append(announcement_text_list, I18n.T("Zdraviya zhelaju, [] crew. We are coming to your station.", station_name()));
                Dm.append(announcement_text_list, I18n.T("There is a criminal aboard. We will arrest them and return them to the gulag. That's good, yes?"));
                announcement_title += I18n.T("Russian Freighter");
                break;
            case HUNTER_PACK_BOUNTY:
                Dm.append(announcement_text_list, I18n.T("[]. One of our bounty marks has ended up on your station. We will be arriving to collect shortly.", station_name()));
                Dm.append(announcement_text_list, I18n.T("Let's make this quick. If you don't want trouble, stay the hell out of our way."));
                announcement_title += I18n.T("Unregistered Signal");
                break;
            case HUNTER_PACK_PSYKER:
                Dm.append(announcement_text_list, I18n.T("HEY, CAN YOU HEAR US? We're coming to your station. There's a bad guy down there, really bad guy. We need to arrest them."));
                Dm.append(announcement_text_list, I18n.T("We're also offering fortune telling services out of the front door if you have paying customers."));
                announcement_title += I18n.T("Fortune-Telling Entertainment Shuttle");
                break;
            case HUNTER_PACK_MI13:
                Dm.append(announcement_text_list, I18n.T("Illegal intrusion detected in the crew monitoring network. Central Command has been informed."));
                Dm.append(announcement_text_list, I18n.T("Please report any suspicious individuals or behaviour to your local security team."));
                announcement_title += I18n.T("Nanotrasen Intrusion Countermeasures Electronics");
                break;
        }

        if (Dm.length(announcement_text_list) == 0)
        {
            Dm.append(announcement_text_list, I18n.T("Unidentified ship detected near the station."));
            stack_trace(Dm.text("Fugitive hunter announcement was unable to generate an announcement text based on backstory: []", hunter_backstory), "code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm", 1057);
        }

        if (announcement_title.Length == 0)
        {
            announcement_title += I18n.T("Unknown Signal");
            stack_trace(Dm.text("Fugitive hunter announcement was unable to generate an announcement title based on backstory: []", hunter_backstory), "code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm", 1061);
        }

        priority_announce(jointext(announcement_text_list, " "), announcement_title);
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1065  (the morph: weight 0 as tg ships it, so it runs when a host
// executes it from the Dynamic panel or the config weighs it)
public partial class datum_dynamic_ruleset_midround_from_ghosts_morph : datum_dynamic_ruleset_midround_from_ghosts
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1077
    public override object can_be_selected()
        => Dm.truthy(base.can_be_selected()) && find_maintenance_spawn(atmos_sensitive: TRUE, require_darkness: FALSE) != null ? TRUE : FALSE;

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1080
    public override object create_ruleset_body()
    {
        return Dm.@new<mob_living_basic_morph>(find_maintenance_spawn(atmos_sensitive: TRUE, require_darkness: FALSE));
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1083
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        candidate.set_assigned_role(SSjob.get_job_type(typeof(datum_job_morph)) as datum_job);
        await candidate.add_antag_datum(typeof(datum_antagonist_morph));
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:822
public partial class datum_dynamic_ruleset_midround_from_ghosts_voidwalker : datum_dynamic_ruleset_midround_from_ghosts
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:836
    public override object can_be_selected()
        => Dm.truthy(base.can_be_selected()) && !Dm.truthy(SSmapping.is_planetary()) && find_space_spawn() != null ? TRUE : FALSE;

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:839
    public override object create_ruleset_body()
    {
        // DEVIATION(DV1478): tg makes the voidwalker in nullspace, which its basic mob Initialize reports as a runtime
        // (basic.dm:118) before assign_role moves it to a space spawn; it is made at that spawn instead, as the space dragon is.
        return Dm.@new<mob_living_basic_voidwalker>(find_space_spawn());
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:842
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        await candidate.add_antag_datum(typeof(datum_antagonist_voidwalker));
        await candidate.current.forceMove(find_space_spawn() as atom);
        playsound(candidate.current, Dm.resource("sound/effects/magic/ethereal_exit.ogg"), 50, TRUE, -1);
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:621
public partial class datum_dynamic_ruleset_midround_from_ghosts_space_ninja : datum_dynamic_ruleset_midround_from_ghosts
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:640
    public override object can_be_selected()
        => Dm.truthy(base.can_be_selected()) && find_space_spawn() != null ? TRUE : FALSE;

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:643
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        var new_ninja = candidate.current as mob_living_carbon_human;
        await new_ninja.forceMove(find_space_spawn() as atom); // ninja antag datum needs the mob to be in place first
        await randomize_human_normie(new_ninja);
        string new_name = Dm.text("[] []", pick(GLOB.ninja_titles), pick(GLOB.ninja_names));
        new_ninja.name = new_name;
        new_ninja.real_name = new_name;
        new_ninja.dna.update_dna_identity(); // ninja antag datum needs dna to be set first
        await candidate.add_antag_datum(typeof(datum_antagonist_ninja));
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:653
public partial class datum_dynamic_ruleset_midround_from_ghosts_revenant : datum_dynamic_ruleset_midround_from_ghosts
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:669
    public override object can_be_selected()
    {
        if (!Dm.truthy(base.can_be_selected()))
            return FALSE;
        int num_station_corpses = 0;
        foreach (mob deceased in Dm.each<mob>(GLOB.dead_mob_list))
        {
            turf deceased_turf = get_turf(deceased) as turf;
            if (Dm.truthy(is_station_level(deceased_turf?.z)))
                num_station_corpses++;
        }

        return Dm.num(num_station_corpses > required_station_corpses);
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:680
    public override object create_ruleset_body()
    {
        return Dm.@new<mob_living_basic_revenant>(pick(get_revenant_spawns()));
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:683
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        return; // revenant new() handles everything
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:686
    public virtual DmList get_revenant_spawns()
    {
        DmList spawn_locs = Dm.list();
        foreach (mob deceased in Dm.each<mob>(GLOB.dead_mob_list))
        {
            turf deceased_turf = get_turf(deceased) as turf;
            if (Dm.truthy(is_station_level(deceased_turf?.z)))
                Dm.append(spawn_locs, deceased_turf);
        }
        if (!Dm.truthy(length(spawn_locs)) || length(spawn_locs) < 12) // get a comfortably large pool of spawnpoints
        {
            foreach (obj_structure_bodycontainer corpse_container in Dm.each<obj_structure_bodycontainer>(GLOB.bodycontainers))
            {
                turf container_turf = get_turf(corpse_container) as turf;
                if (Dm.truthy(is_station_level(container_turf?.z)))
                    Dm.append(spawn_locs, container_turf);
            }
        }
        if (!Dm.truthy(length(spawn_locs)) || length(spawn_locs) < 4) // get a comfortably large pool of spawnpoints
        {
            foreach (obj_effect_landmark_carpspawn carpspawn in Dm.each<obj_effect_landmark_carpspawn>(GLOB.landmarks_list))
                Dm.append(spawn_locs, carpspawn.loc);
        }

        return spawn_locs;
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1087  (the slaughter demon: weight 0 as tg ships it, so it runs
// when a host executes it from the Dynamic panel or the config weighs it)
public partial class datum_dynamic_ruleset_midround_from_ghosts_slaughter_demon : datum_dynamic_ruleset_midround_from_ghosts
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1100
    public override object can_be_selected()
        => Dm.truthy(base.can_be_selected()) && find_space_spawn() != null ? TRUE : FALSE;

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1103
    public override object create_ruleset_body()
    {
        var spawnloc = find_space_spawn() as turf;
        var demon = Dm.@new<mob_living_basic_demon_slaughter>(spawnloc);
        Dm.@new<obj_effect_dummy_phased_mob_blood>(spawnloc, demon);
        return demon;
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1108
    public override DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        return DmTask.CompletedTask; // handled by new() entirely
    }
}

// tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1250
public partial class datum_dynamic_ruleset_midround_from_living_obsesed : datum_dynamic_ruleset_midround_from_living
{
    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1264
    public override async DmTask<object> is_valid_candidate(mob candidate = null, client candidate_client = null)
        => Dm.truthy(await base.is_valid_candidate(candidate, candidate_client)) && candidate.get_organ_by_type(typeof(obj_item_organ_brain)) != null ? TRUE : FALSE;

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1267
    public override object antag_check(mob candidate = null)
    {
        // Obsessed is a special case, it can select other antag players
        return Dm.num(!Dm.truthy(candidate.mind.has_antag_datum(typeof(datum_antagonist_obsessed))));
    }

    // tg: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm:1271
    public override async DmTask assign_role(datum_mind candidate = null, params object[] __extra)
    {
        var brain = (obj_item_organ_brain)candidate.current.get_organ_by_type(typeof(obj_item_organ_brain));
        await brain.brain_gain_trauma(typeof(datum_brain_trauma_special_obsessed));
        notify_ghosts(
            I18n.T("[] has developed an obsession with someone!", candidate.current.real_name),
            source: candidate.current,
            header: I18n.T("Love Can Bloom"));
    }
}
