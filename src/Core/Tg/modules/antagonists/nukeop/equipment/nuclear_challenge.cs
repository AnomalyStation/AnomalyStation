using System.Linq;
// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_nukeop_equipment_nuclear_challenge;

namespace Anomaly.Core.Tg;

// The whole file (syndicate N1c, D316: the leader's war declaration; silicons SI3, D326: the station's research bonus, the science
// techweb's points and the research channel's announcement). The var blocks are generated (D111).

public partial class datum_controller_global_vars
{
    // tg: code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm:5  GLOBAL_LIST_EMPTY(jam_on_wardec)
    public DmList jam_on_wardec;

    // tg: code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm:5  (GLOBAL_MANAGED(jam_on_wardec, list()), __DEFINES/__globals.dm:5)
    public virtual void InitGlobaljam_on_wardec()
    {
        jam_on_wardec = Dm.list();
        Dm.append(ref gvars_datum_init_order, "jam_on_wardec");
    }
}

// tg: code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm:7
public partial class obj_item_nuclear_challenge : obj_item
{
    // tg: code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm:1  #define CHALLENGE_TELECRYSTALS 280
    private const int CHALLENGE_TELECRYSTALS = 280;
    // tg: code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm:2  #define CHALLENGE_TIME_LIMIT (5 MINUTES)
    private const float CHALLENGE_TIME_LIMIT = 5 * MINUTES;
    // tg: code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm:3  #define CHALLENGE_SHUTTLE_DELAY (25 MINUTES)
    private const float CHALLENGE_SHUTTLE_DELAY = 25 * MINUTES; // 25 minutes, so the ops have at least 5 minutes before the shuttle is callable.

    // tg: code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm:21
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        var living = user as mob_living;
        if (!Dm.truthy(check_allowed(living)))
            return null;

        declaring_war = TRUE;
        object are_you_sure = await tgui_alert(user, I18n.T(Tx.consult_your_team_carefully_before_you_d,
            station_name(), DisplayTimeText(CHALLENGE_TIME_LIMIT - world.time - Dm.num(SSticker.round_start_time))), I18n.T(Tx.declare_war), Dm.list("Yes", "No"));
        declaring_war = FALSE;

        if (!Dm.truthy(check_allowed(living)))
            return null;

        if (!Dm.eq(are_you_sure, "Yes"))
        {
            to_chat(user, span_notice(I18n.T(Tx.on_second_thought_the_element_of_surpris)));
            return null;
        }

        object war_declaration = I18n.T(Tx.a_syndicate_fringe_group_has_declared_th, station_name());

        declaring_war = TRUE;
        object custom_threat = await tgui_alert(user, I18n.T(Tx.do_you_want_to_customize_your_declaratio), I18n.T(Tx.customize), Dm.list("Yes", "No"));
        declaring_war = FALSE;

        if (!Dm.truthy(check_allowed(living)))
            return null;

        if (Dm.eq(custom_threat, "Yes"))
        {
            declaring_war = TRUE;
            war_declaration = I18n.Verbatim(await tgui_input_text(user, I18n.T(Tx.insert_your_custom_declaration), I18n.T(Tx.declaration), max_length: MAX_MESSAGE_LEN, multiline: TRUE, encode: FALSE) as string);
            declaring_war = FALSE;
        }

        if (!Dm.truthy(check_allowed(living)) || !Dm.truthy(war_declaration))
            return null;

        await war_was_declared(living, memo: war_declaration);
        return null;
    }

    ///Admin only proc to bypass checks and force a war declaration. Button on antag panel.
    // tg: code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm:55
    public virtual async DmTask force_war()
    {
        object are_you_sure = await tgui_alert(usr, I18n.T(Tx.are_you_sure_you_wish_to_force,
            GLOB.player_list.len < CHALLENGE_MIN_PLAYERS ? I18n.T(Tx.note_the_player_count_is_under_the) : ""), I18n.T(Tx.declare_war), Dm.list("Yes", "No"));

        if (!Dm.eq(are_you_sure, "Yes"))
            return;

        object war_declaration = I18n.T(Tx.a_syndicate_fringe_group_has_declared_th, station_name());

        object custom_threat = await tgui_alert(usr, I18n.T(Tx.do_you_want_to_customize_the_declaration), I18n.T(Tx.customize), Dm.list("Yes", "No"));

        if (Dm.eq(custom_threat, "Yes"))
            war_declaration = I18n.Verbatim(await tgui_input_text(usr, I18n.T(Tx.insert_your_custom_declaration), I18n.T(Tx.declaration), max_length: MAX_MESSAGE_LEN, multiline: TRUE, encode: FALSE) as string);

        if (!Dm.truthy(war_declaration))
        {
            await tgui_alert(usr, I18n.T(Tx.invalid_war_declaration), I18n.T(Tx.poor_choice_of_words));
            return;
        }

        foreach (obj_item_circuitboard_computer_syndicate_shuttle board in Dm.each<obj_item_circuitboard_computer_syndicate_shuttle>(GLOB.syndicate_shuttle_boards))
        {
            if (Dm.truthy(board.challenge_start_time))
            {
                await tgui_alert(usr, I18n.T(Tx.war_has_already_been_declared), I18n.T(Tx.war_was_declared));
                return;
            }
        }

        await war_was_declared(memo: war_declaration);
    }

    // tg: code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm:83
    public virtual async DmTask war_was_declared(mob_living user = null, object memo = null)
    {
        priority_announce(
            text: memo,
            title: I18n.T(Tx.declaration_of_war),
            sound: announcement_sound,
            has_important_message: TRUE,
            sender_override: I18n.T(Tx.nuclear_operative_outpost),
            color_override: "red");
        if (user != null)
            to_chat(user, I18n.T(Tx.youve_attracted_the_attention_of_powerfu));

        await distribute_tc();
        // CONFIG_SET(number/shuttle_refuel_delay, max(CONFIG_GET(number/shuttle_refuel_delay), CHALLENGE_SHUTTLE_DELAY))
        await config.Set(typeof(datum_config_entry_number_shuttle_refuel_delay),
            max(Dm.num(config.Get(typeof(datum_config_entry_number_shuttle_refuel_delay))), CHALLENGE_SHUTTLE_DELAY));
        SSblackbox.record_feedback("amount", "nuclear_challenge_mode", 1);

        foreach (obj_item_circuitboard_computer_syndicate_shuttle board in Dm.each<obj_item_circuitboard_computer_syndicate_shuttle>(GLOB.syndicate_shuttle_boards))
            board.challenge_start_time = world.time;

        foreach (obj_machinery_computer_camera_advanced_shuttle_docker dock in Dm.each<obj_machinery_computer_camera_advanced_shuttle_docker>(GLOB.jam_on_wardec))
            dock.jammed = TRUE;

        datum_techweb station_techweb = Dm.each<datum_techweb>(SSresearch?.techwebs).OfType<datum_techweb_science>().FirstOrDefault(); // locate(/datum/techweb/science) in SSresearch.techwebs
        if (station_techweb != null)
        {
            obj_machinery_announcement_system announcement_system = get_announcement_system(null, null, Dm.list(RADIO_CHANNEL_SCIENCE));
            if (announcement_system != null)
                await announcement_system.broadcast("Additional research data received from Nanotrasen R&D Division following the emergency protocol.", Dm.list(RADIO_CHANNEL_SCIENCE), TRUE);
            station_techweb.adjust_points(TECHWEB_POINT_TYPE_GENERIC, TECHWEB_TIER_5_POINTS * 3);
        }

        qdel(this);
    }

    // tg: code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm:110
    public virtual async DmTask distribute_tc()
    {
        DmList orphans = Dm.list();
        DmList uplinks = Dm.list();

        foreach (datum_mind M in Dm.each<datum_mind>(get_antag_minds(typeof(datum_antagonist_nukeop))))
        {
            if (iscyborg(M.current))
                continue;
            var uplink = M.find_syndicate_uplink() as datum_component_uplink;
            if (uplink == null)
            {
                Dm.append(ref orphans, M.current);
                continue;
            }
            Dm.append(ref uplinks, uplink);
        }

        float tc_to_distribute = CHALLENGE_TELECRYSTALS;
        float tc_per_nukie = round(tc_to_distribute / (length(orphans) + length(uplinks)));

        foreach (datum_component_uplink uplink in Dm.each<datum_component_uplink>(uplinks))
        {
            uplink.uplink_handler.add_telecrystals(tc_per_nukie);
            tc_to_distribute -= tc_per_nukie;
        }

        foreach (mob_living L in Dm.each<mob_living>(orphans))
        {
            var TC = Dm.@new<obj_item_stack_telecrystal>(L.drop_location(), tc_per_nukie);
            to_chat(L, span_warning(I18n.T(Tx.your_uplink_could_not_be_found_so,
                Dm.truthy(await L.put_in_hands(TC)) ? "hands" : "feet")));
            tc_to_distribute -= tc_per_nukie;
        }

        if (tc_to_distribute > 0) // What shall we do with the remainder...
        {
            foreach (mob_living_basic_carp_pet_cayenne C in Dm.each<mob_living_basic_carp_pet_cayenne>(GLOB.mob_living_list))
            {
                if (C.stat != DEAD)
                {
                    var TC = Dm.@new<obj_item_stack_telecrystal>(C.drop_location(), tc_to_distribute);
                    Waiting.Detach(TC.throw_at(get_step(C, C.dir) as atom, 3, 3));
                    C.visible_message(span_notice(I18n.T(Tx.coughs_up_a_half_digested_telecrystal, C)), span_notice(I18n.T(Tx.you_cough_up_a_half_digested_telecrystal)));
                    break;
                }
            }
        }
    }

    // tg: code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm:146
    public virtual object check_allowed(mob_living user = null)
    {
        if (Dm.truthy(declaring_war))
        {
            to_chat(user, span_boldwarning(I18n.T(Tx.you_are_already_in_the_process_of)));
            return FALSE;
        }
        if (GLOB.player_list.len < CHALLENGE_MIN_PLAYERS)
        {
            to_chat(user, span_boldwarning(I18n.T(Tx.the_enemy_crew_is_too_small_to)));
            return FALSE;
        }
        if (!Dm.truthy(user.onSyndieBase()))
        {
            to_chat(user, span_boldwarning(I18n.T(Tx.you_have_to_be_at_your_base)));
            return FALSE;
        }
        if (world.time - Dm.num(SSticker.round_start_time) > CHALLENGE_TIME_LIMIT)
        {
            to_chat(user, span_boldwarning(I18n.T(Tx.its_too_late_to_declare_hostilities_your)));
            return FALSE;
        }
        foreach (obj_item_circuitboard_computer_syndicate_shuttle board in Dm.each<obj_item_circuitboard_computer_syndicate_shuttle>(GLOB.syndicate_shuttle_boards))
        {
            if (Dm.truthy(board.moved))
            {
                to_chat(user, span_boldwarning(I18n.T(Tx.the_shuttle_has_already_been_moved_you)));
                return FALSE;
            }
            if (Dm.truthy(board.challenge_start_time))
            {
                to_chat(user, span_boldwarning(I18n.T(Tx.war_has_already_been_declared)));
                return FALSE;
            }
        }
        return TRUE;
    }
}

/// Subtype that does nothing but plays the war op message. Intended for debugging
// tg: code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm:177
public partial class obj_item_nuclear_challenge_literally_just_does_the_message : obj_item_nuclear_challenge
{
    // tg: code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm:183
    public override object check_allowed(mob_living user = null)
    {
        if (Dm.truthy(admin_only) && !Dm.truthy(check_rights_for(user.client, R_SPAWN | R_FUN | R_DEBUG)))
        {
            to_chat(user, span_hypnophrase(I18n.T(Tx.you_shouldnt_have_this)));
            return FALSE;
        }

        return TRUE;
    }

    // tg: code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm:190
    public override async DmTask war_was_declared(mob_living user = null, object memo = null)
    {
        // #ifndef TESTING: production builds ask the admin once more
        object are_you_sure = await tgui_alert(user, I18n.T(Tx.last_second_reminder_that_fake_war_decla),
            I18n.T(Tx.dont_do_it), Dm.list("I'm sure", "You're right"));
        if (!Dm.eq(are_you_sure, "I'm sure"))
            return;

        priority_announce(
            text: memo,
            title: I18n.T(Tx.declaration_of_war),
            sound: announcement_sound,
            has_important_message: TRUE,
            sender_override: I18n.T(Tx.nuclear_operative_outpost),
            color_override: "red");
    }

    // tg: code/modules/antagonists/nukeop/equipment/nuclear_challenge.dm:206
    public override async DmTask distribute_tc()
    {
        return;
    }
}
