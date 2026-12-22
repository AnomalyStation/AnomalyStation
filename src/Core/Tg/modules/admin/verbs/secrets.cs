// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/verbs/secrets.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The panel and its buttons; the longer "fun" ones are in secrets.fun.cs. The lists of bombers, signalers, law changes, the manifest,
// DNA and fingerprints are those of the admin tools.

public static partial class GlobalProcs
{
    // ADMIN_VERB(secrets, R_NONE, "Secrets", ...): the verb's body, which the admin console's secrets runs (D275)
    // tg: code/modules/admin/verbs/secrets.dm:3
    public static async DmTask secrets(client user = null)
    {
        datum_secrets_menu tgui = Dm.@new<datum_secrets_menu>(user);
        await tgui.ui_interact(user.mob);
        BLACKBOX_LOG_ADMIN_VERB("Secrets Panel");
    }
}

// tg: code/modules/admin/verbs/secrets.dm:8
public partial class datum_secrets_menu : datum
{
    // tg: code/modules/admin/verbs/secrets.dm:43  #define HIGHLANDER_DELAY_TEXT
    private const string HIGHLANDER_DELAY_TEXT = "40 seconds (crush the hope of a normal shift)";

    // tg: code/modules/admin/verbs/secrets.dm:13
    public override async DmTask New(params object[] __extra)
    {
        object user = Dm.arg(__extra, 0); //user can either be a client or a mob due to byondcode(tm)
        holder = user as client ?? (user as mob)?.client; //if its a client, assign it to holder; if its a mob, assign the mob's client to holder

        is_debugger = Dm.num(check_rights(R_DEBUG));
        is_funmin = Dm.num(check_rights(R_FUN));
        await DmTask.CompletedTask;
    }

    // tg: code/modules/admin/verbs/secrets.dm:24
    public override object ui_state(mob user = null)
    {
        return ADMIN_STATE(R_NONE);
    }

    // tg: code/modules/admin/verbs/secrets.dm:27
    public override void ui_close(mob user = null)
    {
        qdel(this);
    }

    // tg: code/modules/admin/verbs/secrets.dm:30
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        ui = await SStgui.try_update_ui(user, this, ui) as datum_tgui;
        if (!Dm.truthy(ui))
        {
            ui = Dm.@new<datum_tgui>(user, this, "Secrets");
            await ui.open();
        }
        return null;
    }

    // tg: code/modules/admin/verbs/secrets.dm:36
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = Dm.list();
        data["is_debugger"] = is_debugger;
        data["is_funmin"] = is_funmin;
        return data;
    }

    // tg: code/modules/admin/verbs/secrets.dm:44
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        if (Dm.truthy(dot))
            return dot;
        if (!Dm.truthy(check_rights(R_ADMIN))) // tg's (action != "admin_log" || action != "show_admins") is always true
            return dot;
        // DEVIATION(DV1034): the rights of the fun and debug buttons are read at the click, not when the window was opened (an admin who lost
        // R_FUN since keeps a window whose is_funmin was true)
        bool funmin = Dm.truthy(check_rights(R_FUN, FALSE));
        bool debugger = Dm.truthy(check_rights(R_DEBUG, FALSE));
        mob user = usr;
        switch (Dm.str(action))
        {
            //Generic Buttons anyone can use.
            case "admin_log":
            {
                string dat = "";
                foreach (object l in Dm.each(GLOB.admin_activities))
                    dat += Dm.text("<li>[]</li>", l);
                if (!Dm.truthy(length(GLOB.admin_activities)))
                    dat += "No-one has done anything this round!";
                var browser = Dm.@new<datum_browser>(holder, "admin_log", "Admin Logs", 600, 500);
                browser.set_content(dat);
                browser.open();
                break;
            }
            case "show_admins":
            {
                string dat = "";
                if (Dm.truthy(GLOB.admin_datums))
                {
                    foreach (object ckey in Dm.each(GLOB.admin_datums))
                    {
                        var D = GLOB.admin_datums[ckey] as datum_admins;
                        dat += Dm.text("[] - []<br>", ckey, D.rank_names());
                    }
                    var browser = Dm.@new<datum_browser>(holder, "showadmins", "Current admins", 600, 500);
                    browser.set_content(dat);
                    browser.open();
                }
                break;
            }
            //Buttons for debug.
            case "maint_access_engiebrig":
                if (!debugger)
                    return dot;
                foreach (obj_machinery_door_airlock_maintenance doors in Dm.each<obj_machinery_door_airlock_maintenance>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_door_airlock_maintenance))))
                {
                    if (Dm.truthy(Dm.@in(ACCESS_MAINT_TUNNELS, doors.req_access)) || Dm.truthy(Dm.@in(ACCESS_MAINT_TUNNELS, doors.req_one_access)))
                    {
                        doors.req_access = Dm.list();
                        doors.req_one_access = Dm.list(ACCESS_BRIG, ACCESS_ENGINEERING);
                    }
                }
                message_admins(Dm.text("[] made all maint doors engineering and brig access-only.", key_name_admin(holder)));
                break;
            case "maint_access_brig":
                if (!debugger)
                    return dot;
                foreach (obj_machinery_door_airlock_maintenance doors in Dm.each<obj_machinery_door_airlock_maintenance>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_door_airlock_maintenance))))
                {
                    if (Dm.truthy(Dm.@in(ACCESS_MAINT_TUNNELS, doors.req_access)) || Dm.truthy(Dm.@in(ACCESS_MAINT_TUNNELS, doors.req_one_access)))
                    {
                        doors.req_access = Dm.list(ACCESS_BRIG);
                        doors.req_one_access = Dm.list();
                    }
                }
                message_admins(Dm.text("[] made all maint doors brig access-only.", key_name_admin(holder)));
                break;
            case "infinite_sec":
            {
                if (!debugger)
                    return dot;
                var sec_job = SSjob.get_job_type(typeof(datum_job_security_officer)) as datum_job;
                sec_job.total_positions = -1;
                sec_job.spawn_positions = -1;
                message_admins(Dm.text("[] has removed the cap on security officers.", key_name_admin(holder)));
                break;
            }

            //Buttons for helpful stuff. This is where people land in the tgui
            case "clear_virus":
            {
                object choice = await tgui_alert(usr, "Are you sure you want to cure all disease? This will also grant immunity for that disease", "", Dm.list("Yes", "Cancel"));
                if (Dm.eq(choice, "Yes"))
                {
                    message_admins(Dm.text("[] has cured all diseases.", key_name_admin(holder)));
                    foreach (datum_disease D in Dm.each_cast<datum_disease>(SSdisease.active_diseases.Copy()))
                        await D.cure();
                }
                break;
            }

            case "list_bombers":
                await holder.holder.list_bombers(user);
                break;
            case "list_signalers":
                await holder.holder.list_signalers(user);
                break;
            case "list_lawchanges":
            case "showailaws": // tg: secrets.dm:113 lists the law changes for this button too
                await holder.holder.list_law_changes(user);
                break;
            case "manifest":
                await holder.holder.show_manifest(user);
                break;
            case "dna":
                holder.holder.list_dna(user);
                break;
            case "fingerprints":
                holder.holder.list_fingerprints(user);
                break;
            case "ctfbutton":
                await toggle_id_ctf(holder, CTF_GHOST_CTF_GAME_ID);
                break;
            case "ctf_instagib":
            {
                if (!funmin)
                    return dot;
                if (GLOB.ctf_games.Count <= 0)
                {
                    await tgui_alert(usr, "No CTF games are set up.");
                    return dot;
                }
                object selected_game = await tgui_input_list(usr, "Select a CTF game to ruin.", "Instagib Mode", GLOB.ctf_games);
                if (selected_game == null)
                    return dot;
                datum_ctf_controller ctf_controller = GLOB.ctf_games[selected_game] as datum_ctf_controller;
                object choice = await tgui_alert(usr, Dm.text("[] mode?", Dm.truthy(ctf_controller.instagib_mode) ? "Return to standard" : "Enable instagib"), "Instagib Mode", Dm.list("Yes", "No"));
                if (!Dm.eq(choice, "Yes"))
                    return dot;
                ctf_controller.toggle_instagib_mode();
                string mode_text = Dm.truthy(ctf_controller.instagib_mode) ? "enabled" : "disabled";
                message_admins(Dm.text("[] [] instagib mode in CTF game: []", key_name_admin(holder), mode_text, selected_game));
                log_admin(Dm.text("[] [] instagib mode in CTF game: []", key_name_admin(holder), mode_text, selected_game));
                break;
            }
            case "tdomereset":
                await reset_thunderdome();
                break;

            case "set_name":
            {
                object new_name = await tgui_input_text(holder, "Please input a new name for the station.", "What?", "", encode: FALSE);
                if (!Dm.truthy(new_name))
                    return dot;
                set_station_name(new_name);
                log_admin(Dm.text("[] renamed the station to \"[]\".", key_name(holder), new_name));
                message_admins(span_adminnotice(Dm.text("[] renamed the station to: [].", key_name_admin(holder), new_name)));
                priority_announce(Dm.text("[] has renamed the station to \"[]\".", command_name(), new_name));
                break;
            }
            case "reset_name":
            {
                object confirmed = await tgui_alert(usr, "Are you sure you want to reset the station name?", "Confirm", Dm.list("Yes", "No", "Cancel"));
                if (!Dm.eq(confirmed, "Yes"))
                    return dot;
                object new_name = new_station_name();
                set_station_name(new_name);
                log_admin(Dm.text("[] reset the station name.", key_name(holder)));
                message_admins(span_adminnotice(Dm.text("[] reset the station name.", key_name_admin(holder))));
                priority_announce(Dm.text("[] has renamed the station to \"[]\".", command_name(), new_name));
                break;
            }
            case "moveferry":
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Send CentCom Ferry"));
                if (!Dm.truthy(await SSshuttle.toggleShuttle("ferry", "ferry_home", "ferry_away")))
                {
                    message_admins(Dm.text("[] moved the CentCom ferry", key_name_admin(holder)));
                    log_admin(Dm.text("[] moved the CentCom ferry", key_name(holder)));
                }
                break;
            case "togglearrivals":
            {
                var A = SSshuttle.arrivals;
                if (A != null)
                {
                    float new_perma = Dm.truthy(A.perma_docked) ? FALSE : TRUE;
                    A.perma_docked = new_perma;
                    SSblackbox?.record_feedback("nested tally", "admin_toggle", 1, Dm.list("Permadock Arrivals Shuttle", Dm.truthy(new_perma) ? "Enabled" : "Disabled"));
                    message_admins(Dm.text("[] [] the arrivals shuttle", key_name_admin(holder), Dm.truthy(new_perma) ? "stopped" : "started"));
                    log_admin(Dm.text("[] [] the arrivals shuttle", key_name(holder), Dm.truthy(new_perma) ? "stopped" : "started"));
                }
                else
                    to_chat(holder, span_admin("There is no arrivals shuttle."), confidential: TRUE);
                break;
            }
            case "movelaborshuttle":
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Send Labor Shuttle"));
                if (!Dm.truthy(await SSshuttle.toggleShuttle("laborcamp", "laborcamp_home", "laborcamp_away")))
                {
                    message_admins(Dm.text("[] moved labor shuttle", key_name_admin(holder)));
                    log_admin(Dm.text("[] moved the labor shuttle", key_name(holder)));
                }
                break;
            //!fun! buttons.
            case "virus":
            {
                if (!funmin)
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Virus Outbreak"));
                datum_round_event_control @event = null;
                object prompt = await tgui_alert(usr, "What disease system do you want?", "Disease Setup", Dm.list("Advanced", "Simple", "Make Your Own"));
                switch (Dm.str(prompt))
                {
                    case "Make Your Own":
                        await AdminCreateVirus(holder);
                        break;
                    case "Advanced":
                        @event = locate_event(typeof(datum_round_event_control_disease_outbreak_advanced));
                        break;
                    case "Simple":
                        @event = locate_event(typeof(datum_round_event_control_disease_outbreak));
                        break;
                }
                if (@event == null)
                    return dot;
                if (!await @event.prompt_admin_setups())
                    return dot;
                await @event.run_event(admin_forced: TRUE);
                message_admins(Dm.text("[] has triggered an event. ([])", key_name_admin(usr), @event.name));
                log_admin(Dm.text("[] has triggered an event. ([])", key_name(usr), @event.name));
                break;
            }

            case "allspecies":
            {
                if (!funmin)
                    return dot;
                object result = await tgui_input_list(holder, "Please choose a new species", "Species", sortTim(GLOB.species_list, "/proc/" + nameof(GlobalProcs.cmp_text_asc)) as DmList);
                if (Dm.truthy(result))
                {
                    SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Mass Species Change", Dm.text("[]", result)));
                    log_admin(Dm.text("[] turned all humans into []", key_name(holder), result));
                    message_admins(Dm.text("\\blue [] turned all humans into []", key_name_admin(holder), result));
                    object newtype = GLOB.species_list[result];
                    foreach (mob_living_carbon_human human_mob in Dm.each_cast<mob_living_carbon_human>(GLOB.human_list.Copy()))
                        human_mob.set_species(newtype);
                }
                break;
            }
            case "power":
                if (!funmin)
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Power All APCs"));
                log_admin(Dm.text("[] made all areas powered", key_name(holder)));
                message_admins(span_adminnotice(Dm.text("[] made all areas powered", key_name_admin(holder))));
                await power_restore();
                break;
            case "unpower":
                if (!funmin)
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Depower All APCs"));
                log_admin(Dm.text("[] made all areas unpowered", key_name(holder)));
                message_admins(span_adminnotice(Dm.text("[] made all areas unpowered", key_name_admin(holder))));
                await power_failure();
                break;
            case "quickpower":
                if (!funmin)
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Power All SMESs"));
                log_admin(Dm.text("[] made all SMESs powered", key_name(holder)));
                message_admins(span_adminnotice(Dm.text("[] made all SMESs powered", key_name_admin(holder))));
                await power_restore_quick();
                break;
            case "anon_name":
                if (!funmin)
                    return dot;
                await holder.anon_names();
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Anonymous Names"));
                break;
            case "tripleAI":
                if (!funmin)
                    return dot;
                holder.triple_ai();
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Triple AI"));
                break;
            case "onlyone":
                if (!funmin)
                    return dot;
                object response = await tgui_alert(usr, "Delay by 40 seconds?", "There can, in fact, only be one", Dm.list("Instant!", HIGHLANDER_DELAY_TEXT));
                if (Dm.eq(response, "Instant!"))
                    await holder.only_one();
                else if (Dm.eq(response, HIGHLANDER_DELAY_TEXT))
                    holder.only_one_delayed();
                else
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("There Can Be Only One"));
                break;
            case "guns":
                if (!funmin)
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Summon Guns"));
                object answer_guns = await tgui_alert(usr, "Do you want this to create survivors antagonists?", "", Dm.list("No Antags", "Some Antags", "All Antags!"));
                summon_guns(holder.mob, Dm.eq(answer_guns, "Some Antags") ? 25 : Dm.eq(answer_guns, "All Antags!") ? 100 : 0);
                break;
            case "magic":
                if (!funmin)
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Summon Magic"));
                object answer_magic = await tgui_alert(usr, "Do you want this to create magician antagonists?", "", Dm.list("No Antags", "Some Antags", "All Antags!"));
                summon_magic(holder.mob, Dm.eq(answer_magic, "Some Antags") ? 25 : Dm.eq(answer_magic, "All Antags!") ? 100 : 0);
                break;
            case "towerOfBabel":
            case "cureTowerOfBabel":
                if (!funmin)
                    return dot;
                if (Dm.eq(action, "cureTowerOfBabel"))
                    holder.tower_of_babel_undo();
                else if (Dm.eq(await tgui_alert(usr, "Would you like to randomize language for everyone?", "", Dm.list("Yes", "No")), "Yes"))
                {
                    SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Tower of babel"));
                    await holder.tower_of_babel();
                }
                break;
            case "events":
                if (!funmin)
                    return dot;
                if (Dm.truthy(SSevents.wizardmode))
                {
                    object events_choice = await tgui_alert(usr, "What would you like to do?", "", Dm.list("Intensify Summon Events", "Turn Off Summon Events", "Nothing"));
                    if (Dm.eq(events_choice, "Intensify Summon Events"))
                    {
                        summon_events(holder);
                        SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Summon Events", "Intensify"));
                    }
                    else if (Dm.eq(events_choice, "Turn Off Summon Events"))
                    {
                        SSevents.toggleWizardmode();
                        SSevents.resetFrequency();
                        SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Summon Events", "Disable"));
                    }
                }
                else if (Dm.eq(await tgui_alert(usr, "Do you want to toggle summon events on?", "", Dm.list("Yes", "No")), "Yes"))
                {
                    summon_events(holder);
                    SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Summon Events", "Enable"));
                }
                break;

            case "eagles":
            {
                if (!funmin)
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Egalitarian Station"));
                foreach (obj_machinery_door_airlock airlock in Dm.each<obj_machinery_door_airlock>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_door_airlock))))
                {
                    object airlock_area = get_area(airlock);
                    if (
                        Dm.truthy(is_station_level(airlock.z)) &&
                        !istype(airlock_area, typeof(area_station_command)) &&
                        !istype(airlock_area, typeof(area_station_commons)) &&
                        !istype(airlock_area, typeof(area_station_service)) &&
                        !istype(airlock_area, typeof(area_station_command_heads_quarters)) &&
                        !istype(airlock_area, typeof(area_station_security_prison))
                    )
                    {
                        airlock.req_access = Dm.list();
                        airlock.req_one_access = Dm.list();
                    }
                }
                message_admins(Dm.text("[] activated Egalitarian Station mode", key_name_admin(holder)));
                priority_announce("CentCom airlock control override activated. Please take this time to get acquainted with your coworkers.", null, ((datum_centcom_announcer)SSstation.announcer).get_rand_report_sound());
                break;
            }
            case "send_shuttle_back":
            {
                if (!funmin)
                    return dot;
                if (SSshuttle.emergency.mode != SHUTTLE_ESCAPE)
                {
                    to_chat(usr, span_warning("Emergency shuttle not currently in transit!"), confidential: TRUE);
                    return dot;
                }
                object make_announcement = await tgui_alert(usr, "Make a CentCom announcement?", "Emergency shuttle return", Dm.list("Yes", "Custom Text", "No")) ?? "No";
                string announcement_text = Dm.text("Emergency shuttle trajectory overriden, rerouting course back to [].", station_name());
                if (Dm.eq(make_announcement, "Custom Text"))
                {
                    object custom = await tgui_input_text(usr, "Custom CentCom announcement", "Emergency shuttle return", multiline: TRUE);
                    if (Dm.truthy(custom))
                        announcement_text = Dm.str(custom);
                }
                object new_timer = await tgui_input_number(usr, "How long should the shuttle remain in transit?", "When are we droppin' boys?", 180, 600);
                if (new_timer == null || SSshuttle.emergency.mode != SHUTTLE_ESCAPE)
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Send Shuttle Back"));
                message_admins(Dm.text("[] sent the escape shuttle back to the station", key_name_admin(holder)));
                if (!Dm.eq(make_announcement, "No"))
                {
                    priority_announce(
                        text: announcement_text,
                        title: "Shuttle Trajectory Override",
                        sound: "sound/announcer/announcement/announce_dig.ogg",
                        sender_override: "Emergency Shuttle Uplink Alert",
                        color_override: "grey");
                }
                SSshuttle.emergency.timer = INFINITY;
                if (Dm.num(new_timer) > 0)
                    _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.return_escape_shuttle), make_announcement), Dm.num(new_timer) * SECONDS, file: "code/modules/admin/verbs/secrets.dm", line: 355);
                else
                    await return_escape_shuttle(make_announcement);
                break;
            }
            case "ore_vents":
            {
                if (!funmin)
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Tap Ore Vents"));
                int vent_count = 0;
                foreach (obj_structure_ore_vent vent in Dm.each_cast<obj_structure_ore_vent>(SSore_generation.possible_vents.Copy()))
                {
                    if (Dm.truthy(vent.tapped) || !(vent.wave_cooldown <= world.time) || vent.node != null) // skip if already tapped or currently being tapped
                        continue;
                    await vent.initiate_wave_win(forced: TRUE);
                    vent_count++;
                }
                message_admins(Dm.text("[] tapped [] ore vents", key_name_admin(holder), vent_count));
                log_admin(Dm.text("[] tapped [] ore vents", key_name_admin(holder), vent_count));
                break;
            }
            case "blackout":
                if (!funmin)
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Break All Lights"));
                message_admins(Dm.text("[] broke all lights", key_name_admin(holder)));
                foreach (obj_machinery_light L in Dm.each<obj_machinery_light>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_light))))
                {
                    await L.break_light_tube();
                    CHECK_TICK();
                }
                break;
            case "whiteout":
                if (!funmin)
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Fix All Lights"));
                message_admins(Dm.text("[] fixed all lights", key_name_admin(holder)));
                foreach (obj_machinery_light L in Dm.each<obj_machinery_light>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_light))))
                {
                    await L.fix();
                    CHECK_TICK();
                }
                break;
            case "customportal":
                if (!funmin)
                    return dot;
                await custom_portal_storm();
                break;

            case "changebombcap":
            {
                if (!funmin)
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Bomb Cap"));
                object newBombCap = await tgui_input_number(holder, "What would you like the new bomb cap to be. (entered as the light damage range (the 3rd number in common (1,2,3) notation)) Must be above 4)", "New Bomb Cap", GLOB.MAX_EX_LIGHT_RANGE, 1000, 5);
                if (newBombCap == null || !Dm.truthy(await config.Set(typeof(datum_config_entry_number_bombcap), newBombCap)))
                    return dot;

                message_admins(span_boldannounce(Dm.text("[] changed the bomb cap to [], [], []", key_name_admin(holder), GLOB.MAX_EX_DEVESTATION_RANGE, GLOB.MAX_EX_HEAVY_RANGE, GLOB.MAX_EX_LIGHT_RANGE)));
                log_admin(Dm.text("[] changed the bomb cap to [], [], []", key_name(holder), GLOB.MAX_EX_DEVESTATION_RANGE, GLOB.MAX_EX_HEAVY_RANGE, GLOB.MAX_EX_LIGHT_RANGE));
                break;
            }
            case "department_cooldown_override": //Happens when the button is clicked, creates a value for GLOB.department_cd_override in dept_order.dm
            {
                if (!debugger)
                    return dot;
                if (GLOB.department_cd_override == null)
                {
                    object set_override = await tgui_input_number(usr, "How long would you like the console order cooldown to be?", "Cooldown Override", 5);
                    if (set_override == null)
                        return dot; //user clicked cancel
                    GLOB.department_cd_override = set_override;
                }
                else
                {
                    object choice = await tgui_alert(usr, "Override is active. You can change the cooldown or end the override.", "You were trying to override...", Dm.list("Override", "End Override", "Cancel"));
                    if (Dm.eq(choice, "Override"))
                    {
                        object set_override = await tgui_input_number(usr, "How long would you like the console order cooldown to be?", "Title", 5);
                        GLOB.department_cd_override = set_override;
                        return dot;
                    }
                    if (Dm.eq(choice, "End Override"))
                    {
                        GLOB.department_cd_override = null;
                        return dot;
                    }
                    return dot;
                }
                break;
            }
            //buttons that are fun for exactly you and nobody else.
            case "monkey":
                if (!funmin)
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Monkeyize All Humans"));
                message_admins(Dm.text("[] made everyone into monkeys.", key_name_admin(holder)));
                log_admin(Dm.text("[] made everyone into monkeys.", key_name_admin(holder)));
                foreach (mob_living_carbon_human human_mob in Dm.each_cast<mob_living_carbon_human>(GLOB.human_list.Copy()))
                    human_mob.monkeyize();
                break;
            case "antag_all":
                if (!funmin)
                    return dot;
                if (!Dm.truthy(SSticker.HasRoundStarted()))
                {
                    await tgui_alert(usr, "The game hasn't started yet!");
                    return dot;
                }
                if (GLOB.everyone_an_antag != null
                    && !Dm.eq(await tgui_alert(usr, "The everyone is antag secret has already been triggered. Do you want to stack antags?", "DANGER ZONE. Are you sure about this?", Dm.list("Confirm", "Abort")), "Confirm"))
                    return dot;

                object chosen_antag = await tgui_input_list(usr, "Choose antag", "Chose antag", Dm.list(ROLE_TRAITOR, ROLE_CHANGELING, ROLE_HERETIC, ROLE_CULTIST, ROLE_NINJA, ROLE_WIZARD, ROLE_NIGHTMARE));
                if (!Dm.truthy(chosen_antag))
                    return dot;
                object objective = await tgui_input_text(usr, "Enter an objective", "Objective");
                if (!Dm.truthy(objective))
                    return dot;
                if (!Dm.eq(await tgui_alert(usr, Dm.text("Make everyone in to [] with objective: []", chosen_antag, objective), "Are you sure about this?", Dm.list("Confirm", "Abort")), "Confirm"))
                    return dot;
                float keep_generic_objecives = Dm.eq(await tgui_alert(usr, "Generate normal objectives?", "Give default objectives?", Dm.list("Yes", "No")), "Yes") ? TRUE : FALSE;

                GLOB.everyone_an_antag = (datum_everyone_is_an_antag_controller)await Dm.new_async(typeof(datum_everyone_is_an_antag_controller), chosen_antag, objective, keep_generic_objecives);
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list(Dm.text("[] All", chosen_antag), objective));
                foreach (mob_living player in Dm.each<mob_living>(GLOB.player_list.Copy()))
                    await GLOB.everyone_an_antag.make_antag(null, player);
                message_admins(span_adminnotice(Dm.text("[] used everyone is antag secret. Antag is []. Objective is []. Generate default objectives: []", key_name_admin(holder), chosen_antag, objective, keep_generic_objecives)));
                log_admin(Dm.text("[] used everyone is antag secret: [] . Objective is []. Generate default objectives: []. ", key_name(holder), chosen_antag, objective, keep_generic_objecives));
                break;
            case "massbraindamage":
                if (!funmin)
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("Mass Braindamage"));
                foreach (mob_living_carbon_human human_mob in Dm.each<mob_living_carbon_human>(GLOB.player_list.Copy()))
                {
                    to_chat(human_mob, span_bolddanger("You suddenly feel stupid."), confidential: TRUE);
                    await human_mob.adjust_organ_loss(ORGAN_SLOT_BRAIN, 60, 80);
                }
                message_admins(Dm.text("[] made everybody brain damaged", key_name_admin(holder)));
                break;
            case "floorlava":
                SSweather.run_weather(typeof(datum_weather_floor_is_lava));
                break;
            case "anime":
                if (!funmin)
                    return dot;
                await chinese_cartoons();
                break;
            case "masspurrbation":
                if (!funmin)
                    return dot;
                await mass_purrbation();
                message_admins(Dm.text("[] has put everyone on purrbation!", key_name_admin(holder)));
                log_admin(Dm.text("[] has put everyone on purrbation.", key_name(holder)));
                break;
            case "massremovepurrbation":
                if (!funmin)
                    return dot;
                await mass_remove_purrbation();
                message_admins(Dm.text("[] has removed everyone from purrbation.", key_name_admin(holder)));
                log_admin(Dm.text("[] has removed everyone from purrbation.", key_name(holder)));
                break;
            case "massimmerse":
            case "unmassimmerse":
                if (!funmin)
                    return dot;
                if (Dm.eq(action, "massimmerse"))
                {
                    await mass_immerse();
                    message_admins(Dm.text("[] has Fully Immersed everyone!", key_name_admin(holder)));
                    log_admin(Dm.text("[] has Fully Immersed everyone.", key_name(holder)));
                }
                else
                {
                    await mass_immerse(remove: TRUE);
                    message_admins(Dm.text("[] has Un-Fully Immersed everyone!", key_name_admin(holder)));
                    log_admin(Dm.text("[] has Un-Fully Immersed everyone.", key_name(holder)));
                }
                break;
            case "makeNerd":
                await make_nerd();
                break;
            case "mass_heal":
            {
                if (!funmin)
                    return dot;
                object heal_mobs = await tgui_alert(usr, "Heal all mobs and return ghosts to their bodies?", "Mass Healing", Dm.list("Yes", "No"));
                if (!Dm.eq(heal_mobs, "Yes"))
                    return dot;

                foreach (mob_dead_observer ghost in Dm.each<mob_dead_observer>(GLOB.player_list.Copy())) //Return all ghosts if possible
                {
                    if (ghost.mind == null || ghost.mind.current == null) //won't do anything if there is no body
                        continue;
                    ghost.reenter_corpse();
                }

                foreach (mob_living player in Dm.each<mob_living>(GLOB.player_list.Copy()))
                    await player.revive(ADMIN_HEAL_ALL, force_grab_ghost: TRUE);

                sound_to_playing_players("sound/effects/pray_chaplain.ogg");
                message_admins(Dm.text("[] healed everyone.", key_name_admin(holder)));
                log_admin(Dm.text("[] healed everyone.", key_name(holder)));
                break;
            }
            case "cascade":
            {
                if (!funmin)
                    return dot;
                message_admins(Dm.text("[] started a resonance cascade! You're supposed to be a scientist! Use your common sense!", key_name_admin(holder)));
                foreach (obj_machinery_power_supermatter_crystal S in Dm.each<obj_machinery_power_supermatter_crystal>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_power_supermatter_crystal))))
                {
                    if (!Dm.truthy(S.is_main_engine))
                        continue;
                    S.explosion_point = 0;
                    S.set_delam(SM_DELAM_PRIO_IN_GAME, typeof(datum_sm_delam_cascade));
                    S.external_damage_immediate += 200;
                    S.count_down();
                    break;
                }
                return null; // tg returns before the used-secret log
            }
            case "meteormode":
            {
                if (!funmin)
                    return dot;
                if (GLOB.meteor_mode != null)
                {
                    qdel(GLOB.meteor_mode);
                    GLOB.meteor_mode = null;
                    message_admins(Dm.text("[] disabled meteor mode.", key_name_admin(holder)));
                    return TRUE;
                }

                GLOB.meteor_mode = Dm.@new<datum_meteor_mode_controller>();
                object start_when = await tgui_input_number(usr, "Meteors will start in (this many seconds):", "Meteor Mode: Start", (5 * MINUTES) / 10, (24 * HOURS) / 10, 0);
                object ramp_speed = await tgui_input_number(usr, "Meteors will worsen every (this many seconds):", "Meteor Mode: Intensity", (5 * MINUTES) / 10, (24 * HOURS) / 10, (30 * SECONDS) / 10);
                // a cancelled prompt is 0, as in tg: the meteors start now
                if (!Dm.truthy(check_rights(R_FUN, FALSE))) // deadminnied?
                {
                    qdel(GLOB.meteor_mode);
                    GLOB.meteor_mode = null;
                    return TRUE;
                }
                GLOB.meteor_mode.meteordelay = world.time + (Dm.num(start_when) * 10);
                GLOB.meteor_mode.rampupdelta = Dm.num(ramp_speed) / 60;
                GLOB.meteor_mode.start_meteor();
                message_admins(Dm.text("[] enabled meteor mode. Meteors will start [], and will worsen every [].", key_name_admin(holder), Dm.truthy(start_when) ? Dm.text("in []", DisplayTimeText(Dm.num(start_when) * 10)) : "immediately", DisplayTimeText(Dm.num(ramp_speed) * 10)));
                return TRUE;
            }
            case "fix_gravity":
                if (!funmin)
                    return dot;
                SSblackbox?.record_feedback("nested tally", "admin_secrets_fun_used", 1, Dm.list("fix_gravity"));
                message_admins(Dm.text("[] fixed the gravity generator.", key_name_admin(holder)));

                foreach (obj_machinery_gravity_generator_main the_generator in Dm.each<obj_machinery_gravity_generator_main>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_gravity_generator_main))))
                {
                    if (!Dm.truthy(is_station_level(the_generator.z)))
                        continue;
                    await the_generator.kickstart();
                    CHECK_TICK();
                }
                break;
        }

        if (holder != null)
            log_admin(Dm.text("[] used secret: [].", key_name(holder), action));
        return dot;
    }

    // locate(type) in SSevents.control
    private static datum_round_event_control locate_event(Type event_type)
    {
        foreach (datum_round_event_control control in Dm.each_cast<datum_round_event_control>(SSevents.control))
            if (control.GetType() == event_type)
                return control;
        return null;
    }
}

public static partial class GlobalProcs
{
    /// Docks the emergency shuttle back to the station and resets its state
    // tg: code/modules/admin/verbs/secrets.dm:763
    public static async DmTask return_escape_shuttle(object make_announcement = null)
    {
        if (!Dm.eq(await SSshuttle.emergency.initiate_docking(SSshuttle.getDock("emergency_home") as obj_docking_port_stationary, force: TRUE), DOCKING_SUCCESS))
        {
            message_admins("Emergency shuttle was unable to dock back to the station!");
            SSshuttle.emergency.timer = 1; // Prevents softlocks
            return;
        }
        if (!Dm.eq(make_announcement, "No"))
        {
            priority_announce(
                text: Dm.text("[] has returned to the station.", SSshuttle.emergency),
                title: "Emergency Shuttle Override",
                sound: ANNOUNCER_SHUTTLEDOCK,
                sender_override: "Emergency Shuttle Uplink Alert",
                color_override: "grey");
        }
        SSshuttle.emergency.mode = SHUTTLE_IDLE;
        SSshuttle.emergency.timer = 0;
        // Docks the pods back (don't ask about physics)
        foreach (obj_docking_port_mobile_pod pod in Dm.each<obj_docking_port_mobile_pod>(SSshuttle.mobile_docking_ports))
        {
            if (pod.previous != null)
                await pod.initiate_docking(pod.previous, force: TRUE);
        }
    }
}

// tg: code/modules/admin/verbs/secrets.dm:3  ADMIN_VERB(secrets, R_NONE, "Secrets", ...) (D362: the verb datum of the body above)
public partial class datum_admin_verb_secrets : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        await secrets(user);
    }
}
