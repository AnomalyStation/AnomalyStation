// Translated from tgstation (snapshot 1d99bd7f): code/modules/capture_the_flag/ctf_game.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_capture_the_flag_ctf_game;

namespace Anomaly.Core.Tg;

// The whole file. The var blocks are generated. The team names (WHITE_TEAM and the others) are the text values the generated defaults
// carry; FLAG_RETURN_TIME is a macro tg never reads.

///Base CTF machines, if spawned in creates a CTF game with the provided game_id unless one already exists. If one exists associates itself with it.
// tg: code/modules/capture_the_flag/ctf_game.dm:9
public partial class obj_machinery_ctf : obj_machinery
{
    // tg: code/modules/capture_the_flag/ctf_game.dm:20
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ctf_game = create_ctf_game(game_id);
        return dot;
    }
}

///A spawn point for CTF, ghosts can interact with this to vote for CTF or spawn in if a game is running.
// tg: code/modules/capture_the_flag/ctf_game.dm:25
public partial class obj_machinery_ctf_spawner : obj_machinery_ctf
{
    // tg: code/modules/capture_the_flag/ctf_game.dm:41
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ctf_game.add_team(this);
        Waiting.NoSleep(SSpoints_of_interest.make_point_of_interest(this));
        default_gear = ctf_gear;
        return dot;
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:47
    public override object Destroy(float? force = null)
    {
        ctf_game.remove_team(team);
        return base.Destroy(force);
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:83
    public override async DmTask<object> attack_ghost(mob_dead_observer user = null)
    {
        if (!Dm.truthy(ctf_game.ctf_enabled))
        {
            if (user.client != null && user.client.holder != null)
            {
                object response = await tgui_alert(user, I18n.T(Tx.enable_this_ctf_game), I18n.T(Tx.ctf), Dm.list("Yes", "No"));
                if (Dm.eq(response, "Yes"))
                    await toggle_id_ctf(user, game_id);
                return null;
            }

            if (!Dm.truthy(Dm.bitand(GLOB.ghost_role_flags, GHOSTROLE_MINIGAME)))
            {
                to_chat(user, span_warning(I18n.T(Tx.ctf_has_been_temporarily_disabled_by_adm)));
                return null;
            }
            await get_ctf_voting_controller(game_id).vote(user);
            return null;
        }
        if (!Dm.truthy(SSticker.HasRoundStarted()))
        {
            to_chat(user, span_warning(I18n.T(Tx.please_wait_until_the_round_has_started)));
            return null;
        }
        if (Dm.@in(user.ckey, ctf_game.get_players(team)))
        {
            datum_component_ctf_player ctf_player_component = ctf_game.get_player_component(team, user.ckey) as datum_component_ctf_player;
            client new_team_member = user.client;
            if (ctf_player_component == null)
                await spawn_team_member(new_team_member); //Player managed to lose their player component despite being on a team
            else
            {
                if (Dm.truthy(ctf_player_component.can_respawn))
                    await spawn_team_member(new_team_member, ctf_player_component);
                else
                    to_chat(user, span_warning(I18n.T(Tx.you_cannot_respawn_yet)));
            }
            return null;
        }
        if (ctf_game.team_valid_to_join(team, user))
        {
            to_chat(user, span_userdanger(I18n.T(Tx.you_are_now_a_member_of_get, team)));
            ctf_game.add_player(team, user.ckey);
            client new_team_member = user.client;
            await spawn_team_member(new_team_member);
        }
        return null;
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:119
    public override async DmTask<object> Topic(object href = null, DmList href_list = null)
    {
        if (Dm.truthy(href_list["join"]))
        {
            mob_dead_observer ghost = usr as mob_dead_observer;
            if (ghost != null)
                await attack_ghost(ghost);
        }
        return null;
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:125
    public virtual async DmTask<mob_living_carbon_human> spawn_team_member(client new_team_member = null, datum_component_ctf_player ctf_player_component = null)
    {
        object chosen_class = null;

        if (ctf_gear.Count == 1) //no choices to make
        {
            foreach (object key in Dm.each(ctf_gear))
                chosen_class = ctf_gear[key];
        }

        else //There's a choice to make, present a radial menu
        {
            DmList display_classes = Dm.list();

            foreach (object key in Dm.each(ctf_gear))
            {
                Type @class = ctf_gear[key] as Type;
                datum_radial_menu_choice option = Dm.@new<datum_radial_menu_choice>();
                option.image = image(icon: Dm.initial(@class, (datum_outfit_ctf p) => p.icon), icon_state: Dm.initial(@class, (datum_outfit_ctf p) => p.icon_state));
                option.info = span_boldnotice(Dm.initial(@class, (datum_outfit_ctf p) => p.class_description));
                display_classes[key] = option;
            }

            sort_list(display_classes);
            object choice = await show_radial_menu(new_team_member.mob, this, display_classes, radius: 38);
            if (!Dm.truthy(choice) || !Dm.truthy(Dm.bitand(GLOB.ghost_role_flags, GHOSTROLE_MINIGAME)) || !isobserver(new_team_member.mob) || !Dm.truthy(ctf_game.ctf_enabled) || !Dm.@in(new_team_member.ckey, ctf_game.get_players(team)))
                return null; //picked nothing, admin disabled it, cheating to respawn faster, cheating to respawn... while in game?,
                             //there isn't a game going on any more, you are no longer a member of this team (perhaps a new match already started?)

            chosen_class = ctf_gear[choice];
        }

        turf spawn_point = pick(get_adjacent_open_turfs(get_turf(this))) as turf;
        mob_living_carbon_human player_mob = Dm.@new<mob_living_carbon_human>(spawn_point);
        new_team_member.prefs.safe_transfer_prefs_to(player_mob, is_antag: TRUE);
        if (Dm.truthy(((datum_species)player_mob.dna.species).outfit_important_for_life))
            player_mob.set_species(typeof(datum_species_human));

        datum_mind new_member_mind = new_team_member.mob.mind as datum_mind;
        if (new_member_mind != null)
            await player_mob.AddComponent(typeof(datum_component_temporary_body), new_member_mind);

        player_mob.ckey = new_team_member.ckey;
        if (ctf_player_component == null)
        {
            datum_component_ctf_player player_component = await player_mob.mind.AddComponent(typeof(datum_component_ctf_player), team, ctf_game, ammo_type) as datum_component_ctf_player;
            ctf_game.add_player(team, player_mob.ckey, player_component);
        }
        else
            await player_mob.mind.TakeComponent(ctf_player_component);
        player_mob.add_faction(team);
        await player_mob.equipOutfit(chosen_class);
        player_mob.add_traits(player_traits, CAPTURE_THE_FLAG_TRAIT);
        return player_mob; //used in medisim_game.dm
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:171
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        await DmTask.CompletedTask;
        if (!(tool is obj_item_ctf_flag))
            return NONE;

        obj_item_ctf_flag flag = tool as obj_item_ctf_flag;
        if (Dm.eq(flag.team, team))
            return ITEM_INTERACT_BLOCKING;

        ctf_game.capture_flag(team, user, team_span, flag);
        flag.reset_flag(capture: TRUE); //This might be buggy, confirm and fix if it is.
        return ITEM_INTERACT_SUCCESS;
    }
}

///A flag used for the CTF minigame.
// tg: code/modules/capture_the_flag/ctf_game.dm:183
public partial class obj_item_ctf_flag : obj_item
{
    // tg: code/modules/capture_the_flag/ctf_game.dm:214
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (reset == null)
        {
            reset = Dm.@new<obj_effect_ctf_flag_reset>(get_turf(this));
            reset.flag = this;
            reset.icon_state = icon_state;
            reset.name = Dm.str(Dm.text("[] landmark", name));
            reset.desc = Dm.str(Dm.text("This is where the [] will respawn in a game of CTF", name));
        }
        return INITIALIZE_HINT_LATELOAD;
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:224
    public override void LateInitialize(params object[] __extra)
    {
        ctf_game = GLOB.ctf_games[game_id] as datum_ctf_controller; //Flags don't create ctf games by themselves since you can get ctf flags from christmas trees.
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:227
    public override object Destroy(float? force = null)
    {
        obj_effect_ctf_flag_reset old_reset = reset;
        reset = null;
        qdel(old_reset);
        return base.Destroy(force);
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:231
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (is_ctf_target(loc)) //pickup code calls temporary drops to test things out, we need to make sure the flag doesn't reset from
            return PROCESS_KILL;
        if (world.time > reset_cooldown)
            reset_flag();
        return null;
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:237
    public virtual object reset_flag(object capture = null)
    {
        STOP_PROCESSING(SSobj, this);

        turf our_turf = get_turf(reset);
        if (our_turf == null)
            return TRUE;
        Waiting.NoSleep(forceMove(our_turf));
        if (!Dm.truthy(capture) && ctf_game != null)
            ctf_game.message_all_teams(Dm.text("[] has been returned to the base!", this));
        return null;
    }

    //working with attack hand feels like taking my brain and putting it through an industrial pill press so i'm gonna be a bit liberal with the comments //Mood
    // tg: code/modules/capture_the_flag/ctf_game.dm:248
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        //pre normal check item stuff, this is for our special flag checks
        if (!is_ctf_target(user) && !Dm.truthy(anyonecanpickup))
        {
            to_chat(user, span_warning(I18n.T(Tx.non_players_shouldnt_be_moving_the_flag)));
            return null;
        }
        if (Dm.truthy(user.has_faction(team)))
        {
            to_chat(user, span_warning(I18n.T(Tx.you_cant_move_your_own_flag)));
            return null;
        }
        if (loc == user)
        {
            if (!Dm.truthy(await user.dropItemToGround(this)))
                return null;
        }
        if (ctf_game != null)
            ctf_game.message_all_teams(span_userdanger(Dm.text("The [] has been taken!", Dm.initial(GetType(), (obj_item_ctf_flag p) => p.name))));
        STOP_PROCESSING(SSobj, this);
        anchored = FALSE; // Hacky usage that bypasses set_anchored(), because normal checks need this to be FALSE to pass
        object dot = await base.attack_hand(user, modifiers); //this is the actual normal item checks
        if (Dm.truthy(dot)) //only apply these flag passives
        {
            anchored = TRUE; // Avoid directly assigning to anchored and prefer to use set_anchored() on normal circumstances.
            return dot;
        }
        //passing means the user picked up the flag so we can now apply this
        to_chat(user, span_userdanger(I18n.T(Tx.take_the_to_your_teams_controller, Dm.initial(GetType(), (obj_item_ctf_flag p) => p.name))));
        await user.set_anchored(TRUE);
        user.status_flags = Dm.bitand(user.status_flags, ~CANPUSH);
        return dot;
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:276
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        await DmTask.CompletedTask;
        if (!(tool is obj_item_ctf_flag))
            return NONE;

        obj_item_ctf_flag flag = tool as obj_item_ctf_flag;
        if (Dm.eq(flag.team, team))
            return ITEM_INTERACT_BLOCKING;

        to_chat(user, span_userdanger(I18n.T(Tx.take_the_to_your_teams_controller, Dm.initial(flag.GetType(), (obj_item_ctf_flag p) => p.name))));
        user.playsound_local(get_turf(user), "sound/machines/buzz/buzz-sigh.ogg", 100, vary: FALSE, use_reverb: FALSE);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:289
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        user.anchored = FALSE; // Hacky usage that bypasses set_anchored()
        user.status_flags = Dm.bitor(user.status_flags, CANPUSH);
        reset_cooldown = world.time + 20 * SECONDS;
        START_PROCESSING(SSobj, this);
        if (ctf_game != null)
            ctf_game.message_all_teams(span_userdanger(Dm.text("The [] has been dropped!", Dm.initial(GetType(), (obj_item_ctf_flag p) => p.name))));
        anchored = TRUE; // Avoid directly assigning to anchored and prefer to use set_anchored() on normal circumstances.
        return dot;
    }
}

// tg: code/modules/capture_the_flag/ctf_game.dm:331
public partial class obj_effect_ctf_flag_reset : obj_effect_ctf
{
    // tg: code/modules/capture_the_flag/ctf_game.dm:339
    public override object Destroy(float? force = null)
    {
        if (flag != null)
        {
            flag.reset = null;
            flag = null;
        }
        return base.Destroy(force);
    }
}

///Control point used for CTF for king of the hill or control point game modes. Teams need to maintain control of the point for a set time to win.
// tg: code/modules/capture_the_flag/ctf_game.dm:346
public partial class obj_machinery_ctf_control_point : obj_machinery_ctf
{
    // tg: code/modules/capture_the_flag/ctf_game.dm:355
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ctf_game.control_points.Add(this);
        return dot;
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:359
    public override object Destroy(float? force = null)
    {
        ctf_game.control_points.Remove(this);
        return base.Destroy(force);
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:363
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (Dm.truthy(controlling_team))
            ctf_game.control_point_scoring(controlling_team, point_rate * Dm.num(seconds_per_tick));

        object scores = null;

        if (Dm.truthy(ctf_game.ctf_enabled))
        {
            foreach (object team in Dm.each(ctf_game.teams))
            {
                datum_ctf_team ctf_team = ctf_game.teams[team] as datum_ctf_team;
                scores = Dm.add(scores, Dm.text("<span style='color: []'>[] - []/[]</span>\n", ctf_team.team_color, ctf_team.team_color, ctf_team.points, ctf_game.points_to_win));
            }
            balloon_alert_to_viewers(scores);
        }
        return null;
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:378
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        await capture(user);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:382
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_hand(user, modifiers);
        if (Dm.truthy(dot))
            return dot;
        await capture(user);
        return null;
    }

    ///Proc called when a player interacts with the control point to handle capturing it. Performs a do after and then verifies what team ther capturer belongs to.
    // tg: code/modules/capture_the_flag/ctf_game.dm:389
    public virtual async DmTask capture(mob user = null)
    {
        if (Dm.truthy(await do_after(user, 3 * SECONDS, target: this)))
        {
            datum_component_ctf_player ctf_player = user.mind.GetComponent(typeof(datum_component_ctf_player)) as datum_component_ctf_player;
            if (ctf_player == null)
            {
                to_chat(user, span_warning(I18n.T(Tx.non_players_shouldnt_be_capturing_contro)));
                return;
            }
            controlling_team = ctf_player.team;
            icon_state = Dm.str(Dm.text("dominator-[]", controlling_team));
            ctf_game.message_all_teams(Dm.text("<span class='userdanger []'>[] has captured the [], claiming it for []! Go take it back!</span>", (ctf_game.teams[controlling_team] as datum_ctf_team).team_span, user.real_name, this, controlling_team));
        }
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:398
    public virtual void clear_point()
    {
        controlling_team = null;
        icon_state = "dominator";
    }
}

///A trap that when stepped on kills anyone who is not part of the associated CTF team.
// tg: code/modules/capture_the_flag/ctf_game.dm:404
public partial class obj_structure_trap_ctf : obj_structure_trap
{
    // tg: code/modules/capture_the_flag/ctf_game.dm:414
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        await DmTask.CompletedTask;
        return Dm.list();
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:417
    public override async DmTask trap_effect(mob_living living = null)
    {
        if (!is_ctf_target(living))
            return;
        if (!Dm.truthy(living.has_faction(team)))
        {
            to_chat(living, span_bolddanger(I18n.T(Tx.stay_out_of_the_enemy_spawn)));
            living.investigate_log("has died from entering the enemy spawn in CTF.", INVESTIGATE_DEATHS);
            await living.apply_damage(200); //Damage instead of instant death so we trigger the damage signal.
        }
    }
}

///A type of barricade that can be destroyed by CTF weapons and respawns at the end of CTF matches.
// tg: code/modules/capture_the_flag/ctf_game.dm:444
public partial class obj_structure_barricade_security_ctf : obj_structure_barricade_security
{
    // tg: code/modules/capture_the_flag/ctf_game.dm:448
    public override void make_debris()
    {
        Dm.@new<obj_effect_ctf_dead_barricade>(get_turf(this));
    }
}

// tg: code/modules/capture_the_flag/ctf_game.dm:451
public partial class obj_effect_ctf_dead_barricade : obj_effect_ctf
{
    // tg: code/modules/capture_the_flag/ctf_game.dm:458
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ctf_game = GLOB.ctf_games[game_id] as datum_ctf_controller;
        ctf_game?.barricades.Add(this);
        return dot;
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:463
    public override object Destroy(float? force = null)
    {
        ctf_game?.barricades.Remove(this);
        return base.Destroy(force);
    }

    // tg: code/modules/capture_the_flag/ctf_game.dm:467
    public virtual void respawn()
    {
        if (!QDELETED(this))
        {
            Dm.@new<obj_structure_barricade_security_ctf>(get_turf(this));
            qdel(this);
        }
    }
}

// tg: code/modules/capture_the_flag/ctf_game.dm:473
public partial class obj_structure_table_reinforced_ctf : obj_structure_table_reinforced
{
    // tg: code/modules/capture_the_flag/ctf_game.dm:476
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_tool_blocker), TOOL_SCREWDRIVER, TOOL_ACT_SECONDARY));
        Waiting.NoSleep(AddElement(typeof(datum_element_tool_blocker), TOOL_WRENCH, TOOL_ACT_SECONDARY));
        return dot;
    }
}

public static partial class GlobalProcs
{
    const int CTF_LOADING_UNLOADED = 0;
    const int CTF_LOADING_LOADING = 1;
    const int CTF_LOADING_LOADED = 2;

    ///Proc that handles toggling and unloading CTF.
    // tg: code/modules/capture_the_flag/ctf_game.dm:487
    public static async DmTask<object> toggle_id_ctf(object user = null, object activated_id = null, object automated = null, object unload = null, object ctf_area = null)
    {
        ctf_area ??= typeof(area_centcom_ctf);
        float loading = TgState.Current.toggle_id_ctf__loading; // var/static/loading
        datum_ctf_controller ctf_controller = create_ctf_game(activated_id);
        if (Dm.truthy(unload))
        {
            log_admin(Dm.text("[] is attempting to unload CTF.", key_name_admin(user)));
            message_admins(Dm.text("[] is attempting to unload CTF.", key_name_admin(user)));
            if (loading == CTF_LOADING_UNLOADED)
            {
                to_chat(user, span_warning(I18n.T(Tx.ctf_cannot_be_unloaded_if_it_was)));
                return null;
            }
            to_chat(user, span_warning(I18n.T(Tx.ctf_is_being_unloaded)));
            ctf_controller.unload_ctf();
            log_admin(Dm.text("[] has unloaded CTF.", key_name_admin(user)));
            message_admins(Dm.text("[] has unloaded CTF.", key_name_admin(user)));
            TgState.Current.toggle_id_ctf__loading = CTF_LOADING_UNLOADED;
            return null;
        }
        if (loading == CTF_LOADING_UNLOADED)
        {
            if (GLOB.ctf_spawner == null)
            {
                to_chat(user, span_boldwarning(I18n.T(Tx.couldnt_find_a_ctf_spawner_call_a)));
                return null;
            }

            to_chat(user, span_notice(I18n.T(Tx.loading_ctf)));

            TgState.Current.toggle_id_ctf__loading = CTF_LOADING_LOADING;
            if (Dm.eq(activated_id, CTF_GHOST_CTF_GAME_ID)) //Only ghost CTF supports map loading, if CTF is started by an admin elsewhere the map loader should not be used.
            {
                if (!Dm.truthy(await GLOB.ctf_spawner.load_map(user as mob)))
                {
                    to_chat(user, span_warning(I18n.T(Tx.ctf_loading_was_cancelled)));
                    TgState.Current.toggle_id_ctf__loading = CTF_LOADING_UNLOADED;
                    return null;
                }
            }
            TgState.Current.toggle_id_ctf__loading = CTF_LOADING_LOADED;
        }
        else if (loading == CTF_LOADING_LOADING)
        {
            to_chat(user, span_warning(I18n.T(Tx.ctf_is_loading)));

            return null;
        }

        bool ctf_enabled = Dm.truthy(ctf_controller.toggle_ctf());
        foreach (turf ctf_turf in Dm.each<turf>(get_area_turfs(ctf_area)))
        {
            foreach (obj_machinery_power_emitter emitter in Dm.each<obj_machinery_power_emitter>(ctf_turf.contents))
                emitter.active = ctf_enabled ? TRUE : FALSE;
        }
        object area_name = Dm.initial(ctf_area as Type, (area p) => p.name);
        if (Dm.truthy(user))
            message_admins(Dm.text("[] has [] CTF!", key_name_admin(user), ctf_enabled ? "enabled" : "disabled"));
        else if (Dm.truthy(automated))
        {
            message_admins("CTF has finished a round and automatically restarted.");
            notify_ghosts(
                I18n.T(Tx.ctf_has_automatically_restarted_after_a, area_name),
                ghost_sound: "sound/effects/ghost2.ogg",
                header: I18n.T(Tx.ctf_restarted));
        }
        else
            message_admins("The players have spoken! Voting has enabled CTF!");
        if (!Dm.truthy(automated))
        {
            notify_ghosts(
                I18n.T(Tx.ctf_has_been_in, ctf_enabled ? "enabled" : "disabled", area_name),
                ghost_sound: "sound/effects/ghost2.ogg",
                header: I18n.T(Tx.ctf_2, ctf_enabled ? "Enabled" : "Disabled"));
        }
        return null;
    }

    ///Proc that identifies if something is a valid target for CTF related checks, checks if an object is a ctf barrier or has ctf component if they are a player.
    // tg: code/modules/capture_the_flag/ctf_game.dm:555
    public static bool is_ctf_target(object target = null)
    {
        if (target is obj_structure_barricade_security_ctf)
            return true;
        if (ishuman(target))
        {
            mob_living_carbon_human human = target as mob_living_carbon_human;
            if (human.mind?.GetComponent(typeof(datum_component_ctf_player)) != null)
                return true;
        }
        return false;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/capture_the_flag/ctf_game.dm:488  var/static/loading = CTF_LOADING_UNLOADED
    internal float toggle_id_ctf__loading;
}
