// Translated from tgstation (snapshot 1d99bd7f): code/modules/basketball/controller.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The basketball controller: the signup lobby and its panel, the stadium map loaded as a lazy template, the players split into a home
// and an away team (the odd one out refereeing), their bodies, the countdown said by the hoops, the winner's announcement (the losers
// are dusted) and the cleanup. The var block is generated.

public static partial class GlobalProcs
{
    ///how many people can play basketball without issues (running out of spawns, procs not expecting more than this amount of people, etc)
    // tg: code/modules/basketball/controller.dm:2
    public const int BASKETBALL_MIN_PLAYER_COUNT = 2;
    // tg: code/modules/basketball/controller.dm:3
    public const int BASKETBALL_MAX_PLAYER_COUNT = 7;

    // tg: code/modules/basketball/controller.dm:5
    public const string BASKETBALL_TEAM_HOME = "home";
    // tg: code/modules/basketball/controller.dm:6
    public const string BASKETBALL_TEAM_AWAY = "away";

    /**
     * Creates the global datum for playing basketball games, destroys the last if that's required and returns the new.
     */
    // tg: code/modules/basketball/controller.dm:403
    public static datum_basketball_controller create_basketball_game()
    {
        if (Dm.truthy(GLOB.basketball_game))
        {
            qdel(GLOB.basketball_game);
            GLOB.basketball_game = null;
        }
        datum_basketball_controller basketball_minigame = Dm.@new<datum_basketball_controller>();
        return basketball_minigame;
    }
}

public partial class datum_controller_global_vars
{
    /// list of ghosts who want to play basketball, every time someone enters the list it checks to see if enough are in
    // tg: code/modules/basketball/controller.dm:9  GLOBAL_LIST_EMPTY(basketball_signup)
    public DmList basketball_signup;

    // tg: code/modules/basketball/controller.dm:9
    public virtual void InitGlobalbasketball_signup()
    {
        basketball_signup = Dm.list();
        Dm.append(ref gvars_datum_init_order, "basketball_signup");
    }

    /// list of ghosts who want to play basketball that have since disconnected. They are kept in the lobby, but not counted for starting a game.
    // tg: code/modules/basketball/controller.dm:11  GLOBAL_LIST_EMPTY(basketball_bad_signup)
    public DmList basketball_bad_signup;

    // tg: code/modules/basketball/controller.dm:11
    public virtual void InitGlobalbasketball_bad_signup()
    {
        basketball_bad_signup = Dm.list();
        Dm.append(ref gvars_datum_init_order, "basketball_bad_signup");
    }

    /// the current global basketball game running.
    // tg: code/modules/basketball/controller.dm:13  GLOBAL_VAR(basketball_game)
    public object basketball_game;

    // tg: code/modules/basketball/controller.dm:13  (GLOBAL_UNMANAGED(basketball_game), __DEFINES/__globals.dm:11)
    public virtual void InitGlobalbasketball_game()
    {
        return;
    }
}

/**
 * The basketball controller handles the basketball minigame in progress.
 * It is first created when the first ghost signs up to play.
 */
// tg: code/modules/basketball/controller.dm:20
public partial class datum_basketball_controller : datum
{
    // tg: code/modules/basketball/controller.dm:51
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        if (Dm.truthy(GLOB.basketball_game))
        {
            qdel(this);
            throw CRASH("A basketball controller already exists.", "code/modules/basketball/controller.dm", 54);
        }
        GLOB.basketball_game = this;
    }

    // tg: code/modules/basketball/controller.dm:57
    public override object Destroy(float? force = null)
    {
        object dot = base.Destroy(force);
        GLOB.basketball_game = null;
        // DEVIATION: tg nulls current_map and location before end_game, whose reservation cleanup then dereferences the nulled location and
        // never runs; here end_game runs first and clears them itself
        Waiting.Detach(end_game());
        return dot;
    }

    /**
     * Triggers at beginning of the game when there is a confirmed list of valid, ready players.
     * Creates a 100% ready game that has NOT started (no players in bodies)
     * Followed by start game
     *
     * Does the following:
     * * Picks map, and loads it
     * * Grabs landmarks if it is the first time it's loading
     * * Puts players in each team randomly
     * Arguments:
     * * ready_players: list of filtered, sane players (so not playing or disconnected) for the game to put into roles
     */
    // tg: code/modules/basketball/controller.dm:78
    public virtual async DmTask prepare_game(DmList ready_players = null)
    {
        DmList possible_maps = subtypesof(typeof(datum_lazy_template_basketball)) as DmList;

        Type map_type = pick(possible_maps) as Type;
        current_map = Dm.@new(map_type) as datum_lazy_template_basketball;
        location = await current_map.lazy_load() as datum_turf_reservation;
        if (location == null)
            throw CRASH("Loading basketball map failed!", "code/modules/basketball/controller.dm", 85);

        turf home_hoop_turf = get_turf(Dm.locate<obj_effect_landmark_basketball_team_spawn_home_hoop>(GLOB.landmarks_list)) as turf;
        if (home_hoop_turf == null)
            throw CRASH("No home landmark for basketball hoop detected!", "code/modules/basketball/controller.dm", 89);
        home_hoop = Dm.locate<obj_structure_hoop_minigame>(home_hoop_turf.contents);
        if (home_hoop == null)
            throw CRASH("No minigame basketball hoop detected for home team!", "code/modules/basketball/controller.dm", 92);

        if (length(home_team_landmarks) == 0)
        {
            foreach (obj_effect_landmark_basketball_team_spawn_home possible_spawn in Dm.each<obj_effect_landmark_basketball_team_spawn_home>(GLOB.landmarks_list))
                Dm.append(ref home_team_landmarks, possible_spawn);
        }

        turf away_hoop_turf = get_turf(Dm.locate<obj_effect_landmark_basketball_team_spawn_away_hoop>(GLOB.landmarks_list)) as turf;
        if (away_hoop_turf == null)
            throw CRASH("No away landmark for basketball hoop detected!", "code/modules/basketball/controller.dm", 100);
        away_hoop = Dm.locate<obj_structure_hoop_minigame>(away_hoop_turf.contents);
        if (away_hoop == null)
            throw CRASH("No minigame basketball hoop detected for away team!", "code/modules/basketball/controller.dm", 103);

        if (length(away_team_landmarks) == 0)
        {
            foreach (obj_effect_landmark_basketball_team_spawn_away possible_spawn in Dm.each<obj_effect_landmark_basketball_team_spawn_away>(GLOB.landmarks_list))
                Dm.append(ref away_team_landmarks, possible_spawn);
        }

        foreach (obj_effect_landmark_basketball_team_spawn_referee possible_spawn in Dm.each<obj_effect_landmark_basketball_team_spawn_referee>(GLOB.landmarks_list))
            Dm.append(ref referee_landmark, possible_spawn);

        await start_game(ready_players);
    }

    /**
     * The game by this point is now all set up, and so we can put people in their bodies.
     */
    // tg: code/modules/basketball/controller.dm:117
    public virtual async DmTask start_game(DmList ready_players = null)
    {
        message_admins("The players have spoken! Voting has enabled the basketball minigame!");
        notify_ghosts(
            "Basketball minigame is about to start!",
            source: home_hoop,
            header: "Basketball Minigame",
            ghost_sound: Dm.resource("sound/effects/ghost2.ogg"),
            notify_volume: 75);

        await create_bodies(ready_players);
        _addtimer(Dm.@new<datum_callback>(this, nameof(victory)), game_duration, file: "code/modules/basketball/controller.dm", line: 129);
        for (int i = 1; i <= 10; i++)
        {
            _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.playsound), home_hoop, Dm.resource("sound/items/timer.ogg"), 75, FALSE), game_duration - (i * SECONDS), file: "code/modules/basketball/controller.dm", line: 131);
            _addtimer(Dm.@new<datum_callback>(home_hoop, nameof(atom_movable.say), Dm.text("[] seconds left", i)), game_duration - (i * SECONDS), file: "code/modules/basketball/controller.dm", line: 132);

            _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.playsound), away_hoop, Dm.resource("sound/items/timer.ogg"), 75, FALSE), game_duration - (i * SECONDS), file: "code/modules/basketball/controller.dm", line: 134);
            _addtimer(Dm.@new<datum_callback>(away_hoop, nameof(atom_movable.say), Dm.text("[] seconds left", i)), game_duration - (i * SECONDS), file: "code/modules/basketball/controller.dm", line: 135);
        }
    }

    /**
     * Called when the game is setting up, AFTER map is loaded but BEFORE the game start. Creates and places each body and gives the correct player key
     */
    // tg: code/modules/basketball/controller.dm:140
    public virtual async DmTask create_bodies(DmList ready_players = null)
    {
        DmList possible_away_teams = Dm.sub(subtypesof(typeof(datum_lazy_template_basketball)), current_map.GetType()) as DmList;
        datum_lazy_template_basketball away_map = Dm.@new(pick(possible_away_teams) as Type) as datum_lazy_template_basketball;

        DmList home_spawnpoints = home_team_landmarks.Copy();
        DmList away_spawnpoints = away_team_landmarks.Copy();
        DmList referee_spawnpoint = referee_landmark.Copy();
        obj_effect_landmark_basketball_team_spawn spawn_landmark;

        Type team_uniform;
        object team_name = null;

        // rename the hoops to their appropriate teams names
        home_hoop.name = Dm.str(current_map.team_name);
        away_hoop.name = Dm.str(away_map.team_name);

        float player_count = 0;
        // if total players is odd number then the odd man out is a referee
        float minigame_has_referee = Dm.mod(length(ready_players), 2);

        foreach (object player_key in Dm.each(ready_players))
        {
            player_count++;
            Dm.combine(ref minigame_players_ckeys, player_key);

            bool is_player_referee = player_count == length(ready_players) && Dm.truthy(minigame_has_referee);

            if (is_player_referee)
            {
                spawn_landmark = pick_n_take(referee_spawnpoint) as obj_effect_landmark_basketball_team_spawn;
                team_uniform = typeof(datum_outfit_basketball_referee);
            }
            else if (Dm.truthy(Dm.mod(player_count, 2))) // odd is home team
            {
                spawn_landmark = pick_n_take(home_spawnpoints) as obj_effect_landmark_basketball_team_spawn;
                Dm.combine(ref home_team_ckeys, player_key);
                Dm.combine(ref away_hoop.team_ckeys, player_key); // to restrict scoring on opponents hoop rapidly
                team_uniform = current_map.home_team_uniform;
                team_name = current_map.team_name;
            }
            else // even is away team
            {
                spawn_landmark = pick_n_take(away_spawnpoints) as obj_effect_landmark_basketball_team_spawn;
                Dm.combine(ref away_team_ckeys, player_key);
                Dm.combine(ref home_hoop.team_ckeys, player_key); // to restrict scoring on opponents hoop rapidly
                team_uniform = away_map.home_team_uniform;
                team_name = away_map.team_name;
            }

            mob_living_carbon_human baller = Dm.@new<mob_living_carbon_human>(get_turf(spawn_landmark));

            if (Dm.truthy(Dm.bitand(baller.bodyshape, BODYSHAPE_CERULEAN)))
                await baller.put_in_wheelchair(); //they don't get this in other minigames, but for basketball its just plain cool
            await ((datum_species)baller.dna.species).give_important_for_life(baller);

            ADD_TRAIT(baller, TRAIT_NOFIRE, BASKETBALL_MINIGAME_TRAIT);
            ADD_TRAIT(baller, TRAIT_NOBREATH, BASKETBALL_MINIGAME_TRAIT);
            ADD_TRAIT(baller, TRAIT_CANNOT_CRYSTALIZE, BASKETBALL_MINIGAME_TRAIT);
            // this is basketball, not a boxing match
            ADD_TRAIT(baller, TRAIT_PACIFISM, BASKETBALL_MINIGAME_TRAIT);

            await baller.equipOutfit(team_uniform);

            client player_client = GLOB.directory[player_key] as client;
            if (player_client != null)
                player_client.prefs.safe_transfer_prefs_to(baller, is_antag: TRUE);
            if (player_client?.mob?.mind != null)
            {
                await baller.AddComponent(
                    typeof(datum_component_temporary_body),
                    Dm.named("old_mind", player_client.mob.mind));
            }
            baller.PossessByPlayer(player_key);
            Dm.combine(ref minigame_basketball_mobs, baller);

            Dm.output_to(baller, sound(Dm.resource("sound/items/whistle/whistle.ogg"), volume: 30)); // SEND_SOUND
            if (is_player_referee)
            {
                to_chat(baller, span_notice(I18n.T("You are a referee. Make sure the teams play fair and use your whistle to call fouls appropriately.")));
            }
            else
            {
                to_chat(baller, span_notice(I18n.T("You are a basketball player for the []. Score as much as you can before time runs out.", team_name)));
                to_chat(baller, span_info(I18n.T("LMB to pass the ball while on help intent (zero stamina cost/) - accuracy penalty when scoring)")));
                to_chat(baller, span_info(I18n.T("RMB to shoot the ball ([] stamina cost) - this goes over players heads", STAMINA_COST_SHOOTING)));
                to_chat(baller, span_info(I18n.T("Click directly on hoop while adjacent to dunk ([] stamina cost)", STAMINA_COST_DUNKING)));
                to_chat(baller, span_info(I18n.T("Spinning decreases other players disarm chance against you but reduces shooting accuracy ([] stamina cost)", STAMINA_COST_SPINNING)));
            }
        }
    }

    /**
     * Called after the game is finished. Sends end game notifications to teams and dusts the losers.
     */
    // tg: code/modules/basketball/controller.dm:213
    public virtual async DmTask victory()
    {
        bool is_game_draw = false;
        DmList winner_team_ckeys = Dm.list();
        DmList loser_team_ckeys = Dm.list();
        object winner_team_name = null;

        if (home_hoop.total_score == away_hoop.total_score)
        {
            is_game_draw = true;
            Dm.combine(ref winner_team_ckeys, home_team_ckeys);
            Dm.combine(ref winner_team_ckeys, away_team_ckeys);
        }
        else if (home_hoop.total_score > away_hoop.total_score)
        {
            winner_team_ckeys = away_team_ckeys;
            winner_team_name = away_hoop.name;
            loser_team_ckeys = home_team_ckeys;
        }
        else if (home_hoop.total_score < away_hoop.total_score)
        {
            winner_team_ckeys = home_team_ckeys;
            winner_team_name = home_hoop.name;
            loser_team_ckeys = away_team_ckeys;
        }

        if (is_game_draw)
        {
            foreach (object ckey in Dm.each(winner_team_ckeys))
            {
                mob_living competitor = get_mob_by_ckey(ckey) as mob_living;
                if (Dm.@in(competitor, minigame_basketball_mobs))
                    to_chat(competitor, span_hypnophrase(I18n.T("The game resulted in a draw!")));
            }
        }
        else
        {
            foreach (object ckey in Dm.each(winner_team_ckeys))
            {
                mob_living competitor = get_mob_by_ckey(ckey) as mob_living;
                if (Dm.@in(competitor, minigame_basketball_mobs))
                    to_chat(competitor, span_hypnophrase(I18n.T("[] team wins!", winner_team_name)));
            }

            foreach (object ckey in Dm.each(loser_team_ckeys))
            {
                mob_living competitor = get_mob_by_ckey(ckey) as mob_living;
                if (Dm.@in(competitor, minigame_basketball_mobs))
                {
                    to_chat(competitor, span_hypnophrase(I18n.T("[] team wins!", winner_team_name)));
                    await competitor.dust();
                }
            }
        }

        _addtimer(Dm.@new<datum_callback>(this, nameof(end_game)), 20 * SECONDS, file: "code/modules/basketball/controller.dm", line: 249); // give winners time for a victory lap
    }

    /**
     * Cleans up the game, resetting variables back to the beginning and removing the map with the generator.
     */
    // tg: code/modules/basketball/controller.dm:252
    public virtual async DmTask end_game()
    {
        foreach (mob_living living in Dm.each<mob_living>(minigame_basketball_mobs))
            living.ghostize(can_reenter_corpse: FALSE); // avoids runtimes when a cliented mob is qdel'd
        QDEL_LIST(minigame_basketball_mobs);
        QDEL_LIST(home_team_landmarks);
        QDEL_LIST(away_team_landmarks);
        QDEL_LIST(referee_landmark);
        foreach (obj_effect_landmark_basketball_team_spawn hoop in Dm.each<obj_effect_landmark_basketball_team_spawn>(GLOB.landmarks_list))
            qdel(hoop);

        if (location != null)
        {
            foreach (turf victimized_turf in Dm.each<turf>(location.reserved_turfs)) //remove this once clearing turf reservations is actually reliable
                await victimized_turf.empty();
            current_map?.reservations?.Remove(location);
            QDEL_NULL(ref location);
        }
        current_map = null;
    }

    /**
     * Called when enough players have signed up to fill a setup. DOESN'T NECESSARILY MEAN THE GAME WILL START.
     *
     * Checks for a custom setup, if so gets the required players from that and if not it sets the player requirement to BASKETBALL_MAX_PLAYER_COUNT and generates one IF basic setup starts a game.
     * Checks if everyone signed up is an observer, and is still connected. If people aren't, they're removed from the list.
     * If there aren't enough players post sanity, it aborts. otherwise, it selects enough people for the game and starts preparing the game for real.
     */
    // tg: code/modules/basketball/controller.dm:274
    public virtual async DmTask basic_setup()
    {
        //final list for all the players who will be in this game
        DmList filtered_keys = Dm.list();
        //cuts invalid players from signups (disconnected/not a ghost)
        DmList possible_keys = Dm.list();
        foreach (object key in Dm.each(GLOB.basketball_signup))
        {
            if (Dm.truthy(GLOB.directory[key]))
            {
                client C = GLOB.directory[key] as client;
                if (isobserver(C.mob))
                {
                    Dm.append(ref possible_keys, key);
                    continue;
                }
            }
            Dm.remove(ref GLOB.basketball_signup, key); //not valid to play when we checked so remove them from signups
        }

        //if there were not enough players, don't start. we already trimmed the list to now hold only valid signups
        if (length(possible_keys) < BASKETBALL_MIN_PLAYER_COUNT)
            return;

        float req_players = length(possible_keys) >= BASKETBALL_MAX_PLAYER_COUNT ? BASKETBALL_MAX_PLAYER_COUNT : length(possible_keys);

        //if there were too many players, still start but only make filtered keys as big as it needs to be (cut excess)
        //also removes people who do get into final player list from the signup so they have to sign up again when game ends
        for (int i = 1; i <= req_players; i++)
        {
            object chosen_key = pick_n_take(possible_keys);
            Dm.append(ref filtered_keys, chosen_key);
            Dm.remove(ref GLOB.basketball_signup, chosen_key);
        }

        //small message about not getting into this game for clarity on why they didn't get in
        foreach (object unpicked in Dm.each(possible_keys))
        {
            client unpicked_client = GLOB.directory[unpicked] as client;
            to_chat(unpicked_client, span_danger(I18n.T("Sorry, the starting basketball game has too many players and you were not picked.")));
            to_chat(unpicked_client, span_warning(I18n.T("You're still signed up, getting messages from the current round, and have another chance to join when the one starting now finishes.")));
        }

        await prepare_game(filtered_keys);
    }

    /**
     * Filters inactive player into a different list until they reconnect, and removes players who are no longer ghosts.
     */
    // tg: code/modules/basketball/controller.dm:316
    public virtual void check_signups()
    {
        foreach (object bad_key in Dm.each(GLOB.basketball_bad_signup))
        {
            if (Dm.truthy(GLOB.directory[bad_key])) //they have reconnected if we can search their key and get a client
            {
                Dm.remove(ref GLOB.basketball_bad_signup, bad_key);
                GLOB.basketball_signup[bad_key] = TRUE;
            }
        }
        foreach (object key in Dm.each(GLOB.basketball_signup))
        {
            client signup_client = GLOB.directory[key] as client;
            if (signup_client == null) //vice versa but in a variable we use later
            {
                Dm.remove(ref GLOB.basketball_signup, key);
                GLOB.basketball_bad_signup[key] = TRUE;
                continue;
            }
            if (!isobserver(signup_client.mob))
            {
                //they are back to playing the game, remove them from the signups
                Dm.remove(ref GLOB.basketball_signup, key);
            }
        }
    }

    /**
     * Called when someone signs up, and sees if there are enough people in the signup list to begin.
     *
     * Only checks if everyone is actually valid to start (still connected and an observer) if there are enough players (basic_setup)
     */
    // tg: code/modules/basketball/controller.dm:339
    public virtual async DmTask try_autostart()
    {
        if (!Dm.truthy(Dm.bitand(GLOB.ghost_role_flags, GHOSTROLE_MINIGAME)))
            return;
        if (length(GLOB.basketball_signup) >= BASKETBALL_MIN_PLAYER_COUNT) //enough people to try and make something (or debug mode)
            await basic_setup();
    }

    // tg: code/modules/basketball/controller.dm:345
    public override object ui_state(mob user = null) => GLOB.always_state;

    // tg: code/modules/basketball/controller.dm:348
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        check_signups();
        ui = await SStgui.try_update_ui(user, this, ui) as datum_tgui;
        if (ui == null)
        {
            ui = Dm.@new<datum_tgui>(user, this, "BasketballPanel");
            ui.set_autoupdate(FALSE);
            await ui.open();
        }
        return null;
    }

    // tg: code/modules/basketball/controller.dm:355
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = await base.ui_data(user) as DmList ?? Dm.list();

        data["total_votes"] = length(GLOB.basketball_signup);
        data["players_min"] = BASKETBALL_MIN_PLAYER_COUNT;
        data["players_max"] = BASKETBALL_MAX_PLAYER_COUNT;

        DmList lobby_data = Dm.list();
        foreach (object key in Dm.each(Dm.add(GLOB.basketball_signup, GLOB.basketball_bad_signup)))
        {
            DmList lobby_member = Dm.list();
            lobby_member["ckey"] = key;
            lobby_member["status"] = Dm.@in(key, GLOB.basketball_bad_signup) ? "Disconnected" : "Ready";
            Dm.append(lobby_data, Dm.list(lobby_member));
        }
        data["lobbydata"] = lobby_data;
        return data;
    }

    // tg: code/modules/basketball/controller.dm:370
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        if (Dm.truthy(dot))
            return dot;

        mob_dead_observer user = ui.user as mob_dead_observer;
        if (user == null) // only ghosts
            return null;

        client ghost_client = user.client;
        if (!Dm.truthy(SSticker.HasRoundStarted()))
        {
            to_chat(ghost_client, span_warning(I18n.T("Wait for the round to start.")));
            return null;
        }

        switch (Dm.str(action))
        {
            case "basketball_signup":
                if (Dm.truthy(GLOB.basketball_signup[ghost_client.ckey]) || Dm.truthy(GLOB.basketball_bad_signup[ghost_client.ckey]))
                {
                    Dm.remove(ref GLOB.basketball_signup, ghost_client.ckey);
                    Dm.remove(ref GLOB.basketball_bad_signup, ghost_client.ckey);
                    to_chat(ghost_client, span_notice(I18n.T("You unregister from basketball.")));
                }
                else
                {
                    GLOB.basketball_signup[ghost_client.ckey] = TRUE;
                    to_chat(ghost_client, span_notice(I18n.T("You sign up for basketball.")));
                }

                check_signups();
                return TRUE;
            case "basketball_start":
                if (!Dm.truthy(GLOB.basketball_signup[ghost_client.ckey]))
                {
                    to_chat(ghost_client, span_notice(I18n.T("You must sign up to start the game.")));
                    return null;
                }
                if (current_map != null)
                {
                    to_chat(ghost_client, span_notice(I18n.T("Wait for current basketball game to finish.")));
                    return null;
                }
                await try_autostart();
                return TRUE;
        }
        return null;
    }
}
