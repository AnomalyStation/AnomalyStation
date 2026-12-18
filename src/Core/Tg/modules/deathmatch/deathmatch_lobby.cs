// Translated from tgstation (snapshot 1d99bd7f): code/modules/deathmatch/deathmatch_lobby.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The var block is generated.

/// <summary>One deathmatch match: its host, players and observers, the chosen map and modifiers, from the lobby to the end of the game.</summary>
// tg: code/modules/deathmatch/deathmatch_lobby.dm:1
public partial class datum_deathmatch_lobby
{
    private const string DM_FILE = "code/modules/deathmatch/deathmatch_lobby.dm";

    /// <summary>The ckeys of the players and then the observers (tg's <c>players+observers</c>), a new list.</summary>
    public virtual DmList members()
    {
        DmList all = Dm.list();
        foreach (object key in Dm.each(players))
            Dm.append(all, key);
        foreach (object key in Dm.each(observers))
            Dm.append(all, key);
        return all;
    }

    private DmList info(object ckey, DmList which) => which[ckey] as DmList;

    private datum_turf_reservation reservation => (datum_turf_reservation)(object)location;

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:27
    [DmParams("player")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        var player = Dm.arg(__extra, 0) as mob;
        if (player == null)
        {
            stack_trace("Attempted to create a deathmatch lobby without a host.", DM_FILE, 30);
            qdel(this);
            return;
        }
        host = player.ckey;
        map = GLOB.deathmatch_game.maps[pick(GLOB.deathmatch_game.maps)] as datum_lazy_template_deathmatch;
        log_game(Dm.text("[] created a deathmatch lobby.", host));
        if (Dm.truthy(map.allowed_loadouts))
            loadouts = map.allowed_loadouts;
        else
            loadouts = GLOB.deathmatch_game.loadouts;
        add_player(player, loadouts[1], TRUE);
        await ui_interact(player);
        _addtimer(Dm.@new<datum_callback>(this, nameof(lobby_afk_probably)), 5 * MINUTES, file: DM_FILE, line: 40); // being generous here
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:43
    public override object Destroy(float? force = null)
    {
        object dot = base.Destroy(force);
        foreach (object key in Dm.each(members()))
        {
            var ui = SStgui.get_open_ui(get_mob_by_ckey(key) as mob, this) as datum_tgui;
            if (ui != null)
                ui.close();
            remove_ckey_from_play(key);
        }
        if (Dm.truthy(playing) && location != null)
            Waiting.NoSleep(clear_reservation());
        players = null;
        observers = null;
        if (map != null)
            map.template_in_use = FALSE; //just incase
        map = null;
        location = null;
        loadouts = null;
        modifiers = null;
        return dot;
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:58
    public virtual async DmTask<object> start_game()
    {
        if (Dm.truthy(playing))
            return null;
        if (Dm.truthy(map.template_in_use))
        {
            to_chat(get_mob_by_ckey(host), span_warning(I18n.T("This map is currently loading for another lobby. Please wait until that other map finishes loading. It would be a disaster if these two mixed up.")));
            return null;
        }
        playing = DEATHMATCH_PRE_PLAYING;

        map.template_in_use = TRUE;
        RegisterSignal(map, COMSIG_LAZY_TEMPLATE_LOADED, nameof(find_spawns_and_start_delay));
        location = await map.lazy_load() as datum_turf_reservation;
        if (location == null)
        {
            to_chat(get_mob_by_ckey(host), span_warning(I18n.T("Couldn't reserve/load a map location (all locations used?), try again later, or contact a coder.")));
            playing = FALSE;
            map.template_in_use = FALSE;
            UnregisterSignal(map, COMSIG_LAZY_TEMPLATE_LOADED);
            return FALSE;
        }
        return null;
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:78
    [SignalHandler]
    public virtual void find_spawns_and_start_delay(datum_lazy_template source = null, DmList atoms = null, params object[] __extra)
    {
        foreach (obj_effect_landmark_deathmatch_player_spawn spawn_point in Dm.each<obj_effect_landmark_deathmatch_player_spawn>(atoms))
            Dm.append(player_spawns, spawn_point);

        UnregisterSignal(source, COMSIG_LAZY_TEMPLATE_LOADED);
        map.template_in_use = FALSE;
        _addtimer(Dm.@new<datum_callback>(this, nameof(start_game_after_delay)), start_time, file: DM_FILE, line: 84);
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:86
    public virtual async DmTask<object> start_game_after_delay()
    {
        if (Dm.length(player_spawns) == 0 || Dm.length(player_spawns) < Dm.length(players))
        {
            stack_trace(Dm.text("Failed to get spawns when loading deathmatch map [] for lobby [].", map.name, host), DM_FILE, 88);
            await clear_reservation();
            playing = FALSE;
            return FALSE;
        }

        foreach (object modifier_path in Dm.each(modifiers))
            await ((datum_deathmatch_modifier)GLOB.deathmatch_game.modifiers[modifier_path]).on_start_game(this);

        foreach (object key in Dm.each(players))
        {
            var observer = info(key, players)["mob"] as mob_dead_observer;
            if (observer == null || observer.client == null)
            {
                log_game(Dm.text("Removed player [] from deathmatch lobby [], as they couldn't be found.", key, host));
                remove_ckey_from_play(key);
                continue;
            }

            // pick spawn and remove it.
            var picked_spawn = pick_n_take(player_spawns) as atom;
            await spawn_observer_as_player(key, get_turf(picked_spawn));
            qdel(picked_spawn);
        }

        // Remove rest of spawns.
        QDEL_LIST(player_spawns);

        foreach (object observer_key in Dm.each(observers))
        {
            var observer = info(observer_key, observers)["mob"] as mob;
            await observer.forceMove(pick(reservation.reserved_turfs) as turf);
        }

        playing = DEATHMATCH_PLAYING;
        _addtimer(Dm.@new<datum_callback>(this, nameof(game_took_too_long)), Dm.initial(map, (datum_lazy_template_deathmatch p) => p.automatic_gameend_time), file: DM_FILE, line: 128);
        log_game(Dm.text("Deathmatch game [] started.", host));
        announce(span_reallybig(I18n.T("GO!")));
        if (Dm.length(modifiers) != 0)
        {
            DmList modifier_names = Dm.list();
            foreach (object modifier_path in Dm.each(modifiers))
                Dm.append(modifier_names, uppertext(Dm.str(Dm.initial(modifier_path, (datum_deathmatch_modifier p) => p.name))));
            announce(span_boldnicegreen(I18n.T("THIS MATCH MODIFIERS: [].", english_list(modifier_names, and_text: " ,"))));
        }
        return TRUE;
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:138
    public virtual async DmTask spawn_observer_as_player(object ckey = null, object loc = null)
    {
        DmList players_info = info(ckey, players);
        var observer = players_info["mob"] as mob_dead_observer;
        if (observer == null || observer.client == null)
        {
            remove_ckey_from_play(ckey);
            return;
        }

        // equip player
        object loadout = players_info["loadout"];
        if (!Dm.@in(loadout, loadouts))
            loadout = loadouts[1];

        var new_player = Dm.@new<mob_living_carbon_human>(loc);
        observer.client?.prefs.safe_transfer_prefs_to(new_player);
        new_player.dna.update_dna_identity();
        await new_player.updateappearance(icon_update: TRUE, mutcolor_update: TRUE, mutations_overlay_update: TRUE);
        new_player.add_traits(Dm.list(TRAIT_CANNOT_CRYSTALIZE, TRAIT_PERMANENTLY_MORTAL, TRAIT_TEMPORARY_BODY), INNATE_TRAIT);
        if (observer.mind != null)
            await new_player.AddComponent(typeof(datum_component_temporary_body), Dm.named("old_mind", observer.mind));
        await new_player.equipOutfit(loadout); // Loadout
        new_player.PossessByPlayer(ckey);
        players_info["mob"] = new_player;

        foreach (object modifier_path in Dm.each(modifiers))
            await ((datum_deathmatch_modifier)GLOB.deathmatch_game.modifiers[modifier_path]).apply(new_player, this);

        // register death handling.
        register_player_signals(new_player);
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:164
    public virtual void register_player_signals(object new_player = null)
    {
        RegisterSignals((datum)new_player, Dm.list(COMSIG_LIVING_DEATH, COMSIG_QDELETING, COMSIG_MOB_GHOSTIZED), nameof(player_died));
        RegisterSignal((datum)new_player, COMSIG_LIVING_ON_WABBAJACKED, nameof(player_wabbajacked));
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:168
    public virtual void unregister_player_signals(object new_player = null)
    {
        UnregisterSignal((datum)new_player, Dm.list(COMSIG_LIVING_DEATH, COMSIG_QDELETING, COMSIG_MOB_GHOSTIZED, COMSIG_LIVING_ON_WABBAJACKED));
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:171
    public virtual void game_took_too_long()
    {
        if (location == null || QDELING(this))
            return;
        announce(span_reallybig(I18n.T("The players have took too long! Game ending!")));
        Waiting.Detach(end_game());
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:177
    public virtual void lobby_afk_probably()
    {
        if (QDELING(this) || Dm.truthy(playing))
            return;
        announce(span_warning(I18n.T("Lobby ([]) was closed due to not starting after 5 minutes, being potentially AFK. Please be faster next time.", host)));
        GLOB.deathmatch_game.remove_lobby(host);
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:183
    public virtual async DmTask end_game()
    {
        if (location == null)
            throw Dm.CRASH(Dm.text("Reservation of deathmatch game [] deleted during game.", host));
        mob winner = null;
        if (Dm.length(players) != 0)
        {
            DmList winner_info = info(pick(players), players);
            if (winner_info["mob"] != null)
                winner = winner_info["mob"] as mob; //only one should remain anyway but incase of a draw
        }

        announce(span_reallybig(I18n.T("THE GAME HAS ENDED.<BR>THE WINNER IS: [].", winner != null ? winner.real_name : "no one")));

        foreach (object ckey in Dm.each(players))
        {
            var loser = info(ckey, players)["mob"] as mob_living;
            unregister_player_signals(loser);
            info(ckey, players)["mob"] = null;
            loser.ghostize(can_reenter_corpse: FALSE);
            qdel(loser);
        }

        foreach (object modifier_path in Dm.each(modifiers))
            await ((datum_deathmatch_modifier)GLOB.deathmatch_game.modifiers[modifier_path]).on_end_game(this);

        await clear_reservation();
        GLOB.deathmatch_game.remove_lobby(host);
        log_game(Dm.text("Deathmatch game [] ended.", host));
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:208
    [SignalHandler]
    public virtual void player_wabbajacked(mob_living player = null, mob_living new_mob = null, params object[] __extra)
    {
        unregister_player_signals(player);
        info(player.ckey, players)["mob"] = new_mob;
        register_player_signals(new_mob);
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:214
    [SignalHandler]
    public virtual void player_died(mob_living player = null, object gibbed = null, params object[] __extra)
    {
        if (player == null || QDELING(this) || HAS_TRAIT_FROM(player, TRAIT_NO_TRANSFORM, MAGIC_TRAIT)) //this trait check fixes polymorphing
            return;

        object ckey = Dm.truthy(player.ckey) ? player.ckey : player.mind?.key;
        if (!(players[ckey] is DmList)) // potentially the player info could hold a reference to this mob so we can figure the ckey out without worrying about ghosting and suicides n such
        {
            foreach (object potential_ckey in Dm.each(players))
            {
                DmList player_info = info(potential_ckey, players);
                if (player_info["mob"] != null && player_info["mob"] == player)
                {
                    ckey = potential_ckey;
                    break;
                }
            }
        }

        if (!(players[ckey] is DmList)) // if we STILL didnt find a good ckey
            return;

        Dm.remove(players, ckey);

        object ghost_obj = player.client == null ? player.get_ghost() : player.ghostize();
        var ghost = ghost_obj as mob_dead_observer; //this doesnt work on those who used the ghost verb
        if (ghost != null)
            add_observer(ghost, Dm.eq(host, ckey) ? TRUE : FALSE);

        announce(span_reallybig(I18n.T("[] HAS DIED.<br>[] REMAIN.", player.real_name, Dm.length(players))));

        if (!Dm.truthy(gibbed) && !QDELING(player) && !isdead(player))
        {
            if (!HAS_TRAIT(this, TRAIT_DEATHMATCH_EXPLOSIVE_IMPLANTS))
            {
                unregister_player_signals(player);
                Waiting.Detach(player.dust(just_ash: TRUE, drop_items: TRUE, force: TRUE));
            }
        }
        if (Dm.length(players) <= 1)
            Waiting.Detach(end_game());
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:244
    public virtual void add_observer(mob mob = null, object host = null)
    {
        if (Dm.truthy(players[mob.ckey]))
            throw Dm.CRASH(Dm.text("Tried to add [] as an observer while being a player.", mob.ckey));
        observers[mob.ckey] = Dm.list(Dm.kv("mob", mob), Dm.kv("host", host ?? FALSE));
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:249
    public virtual void add_player(mob mob = null, object loadout = null, object host = null)
    {
        if (Dm.truthy(observers[mob.ckey]))
            throw Dm.CRASH(Dm.text("Tried to add [] as a player while being an observer.", mob.ckey));
        players[mob.ckey] = Dm.list(Dm.kv("mob", mob), Dm.kv("host", host ?? FALSE), Dm.kv("ready", FALSE), Dm.kv("loadout", loadout));
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:254
    public virtual void remove_ckey_from_play(object ckey = null)
    {
        bool is_likely_player = Dm.@in(ckey, players);
        DmList main_list = is_likely_player ? players : observers;
        object player_info = main_list[ckey];
        if (is_likely_player && player_info is DmList info_list)
            ready_count = Dm.num(ready_count) - Dm.num(info_list["ready"]);
        Dm.remove(main_list, ckey);
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:261
    public virtual void announce(object message = null)
    {
        foreach (object key in Dm.each(members()))
        {
            var player = get_mob_by_ckey(key) as mob;
            if (player?.client == null)
            {
                remove_ckey_from_play(key);
                continue;
            }
            to_chat(player.client, message);
        }
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:269
    public virtual void leave(object ckey = null)
    {
        if (Dm.eq(host, ckey))
        {
            float total_count = Dm.length(players) + Dm.length(observers);
            if (total_count <= 1) // <= just in case.
            {
                GLOB.deathmatch_game.remove_lobby(host);
                return;
            }
            else
            {
                if (Dm.truthy(players[ckey]) && Dm.length(players) <= 1)
                {
                    foreach (object key in Dm.each(observers))
                    {
                        if (Dm.eq(host, key))
                            continue;
                        host = key;
                        info(key, observers)["host"] = TRUE;
                        break;
                    }
                }
                else
                {
                    foreach (object key in Dm.each(players))
                    {
                        if (Dm.eq(host, key))
                            continue;
                        host = key;
                        info(key, players)["host"] = TRUE;
                        break;
                    }
                }
                GLOB.deathmatch_game.passoff_lobby(ckey, host);
            }
        }

        remove_ckey_from_play(ckey);
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:292
    public virtual async DmTask join(mob player = null)
    {
        if (Dm.truthy(playing) || player == null)
            return;
        if (!Dm.@in(player.ckey, members()))
        {
            if (Dm.length(players) >= map.max_players)
                add_observer(player);
            else
                add_player(player, loadouts[1]);
        }
        await ui_interact(player);
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:301
    public virtual void spectate(mob player = null)
    {
        if (!Dm.truthy(playing) || location == null || player == null)
            return;
        if (!Dm.truthy(observers[player.ckey]))
            add_observer(player);
        Waiting.NoSleep(player.forceMove(pick(reservation.reserved_turfs) as turf));
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:308
    public virtual void change_map(object new_map = null)
    {
        if (!Dm.truthy(new_map) || !Dm.truthy(GLOB.deathmatch_game.maps[new_map]))
            return;
        map = GLOB.deathmatch_game.maps[new_map] as datum_lazy_template_deathmatch;
        float max_players = map.max_players;
        foreach (object possible_unlucky_loser in Dm.each(players))
        {
            max_players--;
            if (max_players < 0)
            {
                object loser_mob = info(possible_unlucky_loser, players)["mob"];
                remove_ckey_from_play(possible_unlucky_loser);
                add_observer(loser_mob as mob);
            }
        }

        loadouts = Dm.truthy(map.allowed_loadouts) ? map.allowed_loadouts : GLOB.deathmatch_game.loadouts;
        foreach (object player_key in Dm.each(players))
        {
            if (Dm.@in(info(player_key, players)["loadout"], loadouts))
                continue;
            info(player_key, players)["loadout"] = loadouts[1];
        }

        foreach (object modifier_path in Dm.each(modifiers))
            ((datum_deathmatch_modifier)GLOB.deathmatch_game.modifiers[modifier_path]).on_map_changed(this);
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:331
    public virtual async DmTask clear_reservation()
    {
        if (location == null || map == null)
            return;
        var reserved = reservation;
        foreach (turf victimized_turf in Dm.each<turf>(reserved.reserved_turfs)) //remove this once clearing turf reservations is actually reliable
            await victimized_turf.empty();
        Dm.remove(map.reservations, reserved);
        qdel(reserved);
    }

    /// <summary>This handles the chat Join button href.</summary>
    // tg: code/modules/deathmatch/deathmatch_lobby.dm:339
    public override async DmTask<object> Topic(object href = null, DmList href_list = null)
    {
        var ghost = usr as mob_dead_observer;
        if (ghost == null)
            return null;
        if (Dm.truthy(href_list["join"]))
            await join(ghost);
        return null;
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:346
    public override object ui_state(mob user = null) => GLOB.observer_state;

    /// <summary>Fills the lobby with fake players for the sake of UI debug, can only be called via VV.</summary>
    // tg: code/modules/deathmatch/deathmatch_lobby.dm:350
    public virtual void fakefill(object count = null)
    {
        for (int i = 1; i <= Dm.num(count); i++)
            players[Dm.text("[]", rand(1, 999))] = Dm.list(Dm.kv("mob", usr), Dm.kv("host", FALSE), Dm.kv("ready", FALSE), Dm.kv("loadout", pick(loadouts)));
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:355
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        ui = await SStgui.try_update_ui(user, this, null) as datum_tgui;
        if (ui == null)
        {
            ui = Dm.@new<datum_tgui>(user, this, "DeathmatchLobby");
            await ui.open();
        }
        return null;
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:360
    public override async DmTask<object> ui_static_data(mob user = null)
    {
        DmList data = Dm.list();
        data["maps"] = Dm.list();
        foreach (object map_key in Dm.each(GLOB.deathmatch_game.maps))
            Dm.append((DmList)data["maps"], map_key);
        return data;
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:366
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = Dm.list();

        bool is_player = players[user.ckey] != null;
        bool is_host = Dm.eq(user.ckey, host);
        object is_admin = check_rights_for(user.client, R_ADMIN);
        bool has_auth = is_host || Dm.truthy(is_admin);

        data["active_mods"] = "No modifiers selected";
        data["admin"] = is_admin;
        data["host"] = is_host ? TRUE : FALSE;
        data["loadouts"] = Dm.list("Randomize");

        foreach (object loadout in Dm.each(loadouts))
            Dm.append((DmList)data["loadouts"], Dm.initial(loadout, (datum_outfit_deathmatch_loadout p) => p.display_name));

        DmList map_data = Dm.list();
        data["map"] = map_data;
        map_data["name"] = map.name;
        map_data["desc"] = map.desc;
        map_data["time"] = map.automatic_gameend_time;
        map_data["min_players"] = map.min_players;
        map_data["max_players"] = map.max_players;

        data["mod_menu_open"] = mod_menu_open;
        data["modifiers"] = has_auth ? get_modifier_list(is_host, mod_menu_open) : Dm.list();
        data["observers"] = get_observer_list();
        data["players"] = get_player_list();
        data["playing"] = playing;
        data["self"] = user.ckey;

        if (Dm.length(modifiers) != 0)
        {
            DmList mod_names = Dm.list();
            foreach (object modifier_path in Dm.each(modifiers))
                Dm.append(mod_names, Dm.initial(modifier_path, (datum_deathmatch_modifier p) => p.name));
            data["active_mods"] = Dm.text("Selected modifiers: []", english_list(mod_names));
        }

        if (is_player && info(user.ckey, players)["loadout"] != null)
            data["loadoutdesc"] = Dm.initial(info(user.ckey, players)["loadout"], (datum_outfit_deathmatch_loadout p) => p.desc);
        else
            data["loadoutdesc"] = "You are an observer! As an observer, you can hear lobby announcements.";

        return data;
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:410
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        mob user = ui.user;
        if (Dm.truthy(dot) || !isobserver(user))
            return null;

        switch (Dm.str(action))
        {
            case "start_game":
                if (!Dm.eq(user.ckey, host))
                    return FALSE;
                if (map.min_players > Dm.length(players))
                {
                    to_chat(user, span_warning(I18n.T("Not enough players to start yet.")));
                    return FALSE;
                }
                await start_game();
                return TRUE;

            case "leave_game":
                if (Dm.truthy(playing))
                    return FALSE;
                leave(user.ckey);
                ui.close();
                await GLOB.deathmatch_game.ui_interact(user);
                return TRUE;

            case "change_loadout":
                {
                    if (Dm.truthy(playing))
                        return FALSE;
                    if (!Dm.eq(@params["player"], user.ckey) && !Dm.eq(host, user.ckey))
                        return FALSE;
                    if (Dm.eq(@params["loadout"], "Randomize"))
                    {
                        info(@params["player"], players)["loadout"] = pick(loadouts);
                        return TRUE;
                    }
                    foreach (object possible_loadout in Dm.each(loadouts))
                    {
                        if (!Dm.eq(@params["loadout"], Dm.initial(possible_loadout, (datum_outfit_deathmatch_loadout p) => p.display_name)))
                            continue;
                        info(@params["player"], players)["loadout"] = possible_loadout;
                        break;
                    }
                    return TRUE;
                }

            case "observe":
                if (Dm.truthy(playing))
                    return FALSE;
                if (Dm.truthy(players[user.ckey]))
                {
                    remove_ckey_from_play(user.ckey);
                    add_observer(user, Dm.eq(host, user.ckey) ? TRUE : FALSE);
                    return TRUE;
                }
                else if (Dm.truthy(observers[user.ckey]) && Dm.length(players) < map.max_players)
                {
                    remove_ckey_from_play(user.ckey);
                    add_player(user, loadouts[1], Dm.eq(host, user.ckey) ? TRUE : FALSE);
                    return TRUE;
                }
                break;

            case "ready":
                {
                    DmList own = info(user.ckey, players);
                    own["ready"] = Dm.truthy(own["ready"]) ? 0 : 1; // Toggle.
                    ready_count = Dm.num(ready_count) + (Dm.num(own["ready"]) * 2) - 1; // scared?
                    if (Dm.num(ready_count) >= Dm.length(players) && Dm.length(players) >= map.min_players)
                        await start_game();
                    return TRUE;
                }

            case "host": // Host functions
                {
                    if (Dm.truthy(playing) || (!Dm.eq(user.ckey, host) && !Dm.truthy(check_rights(R_ADMIN))))
                        return FALSE;
                    object uckey = @params["id"];

                    switch (Dm.str(@params["func"]))
                    {
                        case "Kick":
                            {
                                leave(uckey);
                                var umob = get_mob_by_ckey(uckey) as mob;
                                var uui = SStgui.get_open_ui(umob, this) as datum_tgui;
                                uui?.close();
                                await GLOB.deathmatch_game.ui_interact(umob);
                                return TRUE;
                            }
                        case "Transfer host":
                            if (Dm.eq(host, uckey))
                                return FALSE;
                            GLOB.deathmatch_game.passoff_lobby(host, uckey);
                            host = uckey;
                            return TRUE;
                        case "Toggle observe":
                            {
                                var umob = get_mob_by_ckey(uckey) as mob;
                                if (Dm.truthy(players[uckey]))
                                {
                                    remove_ckey_from_play(uckey);
                                    add_observer(umob, Dm.eq(host, uckey) ? TRUE : FALSE);
                                }
                                else if (Dm.truthy(observers[uckey]) && Dm.length(players) < map.max_players)
                                {
                                    remove_ckey_from_play(uckey);
                                    add_player(umob, loadouts[1], Dm.eq(host, uckey) ? TRUE : FALSE);
                                }
                                return TRUE;
                            }
                        case "change_map":
                            if (!Dm.@in(@params["map"], GLOB.deathmatch_game.maps))
                                return FALSE;
                            change_map(@params["map"]);
                            return TRUE;
                    }
                    break;
                }

            case "open_mod_menu":
                mod_menu_open = TRUE;
                return TRUE;

            case "exit_mod_menu":
                mod_menu_open = FALSE;
                return TRUE;

            case "toggle_modifier":
                {
                    Type modifier_path = text2path(@params["modpath"] as string);
                    if (!ispath(modifier_path))
                        return TRUE;
                    if (!Dm.eq(user.ckey, host) && !Dm.truthy(check_rights(R_ADMIN)))
                        return TRUE;
                    var chosen_modifier = (datum_deathmatch_modifier)GLOB.deathmatch_game.modifiers[modifier_path];
                    if (Dm.@in(modifier_path, modifiers))
                    {
                        unselect_modifier(chosen_modifier);
                        return TRUE;
                    }
                    if (Dm.truthy(chosen_modifier.selectable(this)))
                    {
                        select_modifier(chosen_modifier);
                        return TRUE;
                    }
                    break;
                }

            case "admin": // Admin functions
                if (!Dm.truthy(check_rights(R_ADMIN)))
                {
                    message_admins(Dm.text("[] has attempted to use admin functions in a deathmatch lobby without being an admin!", user.key));
                    log_admin(Dm.text("[] tried to use the deathmatch lobby admin functions without authorization.", key_name(user)));
                    return null;
                }
                switch (Dm.str(@params["func"]))
                {
                    case "Force start":
                        log_admin(Dm.text("[] force started deathmatch lobby [].", key_name(user), host));
                        start_time = 0;
                        await start_game();
                        break;
                }
                break;
        }

        return FALSE;
    }

    /// <summary>Selects the passed modifier.</summary>
    // tg: code/modules/deathmatch/deathmatch_lobby.dm:535
    public virtual void select_modifier(datum_deathmatch_modifier modifier = null)
    {
        modifier.on_select(this);
        Dm.append(modifiers, modifier.GetType());
    }

    /// <summary>Deselects the passed modifier.</summary>
    // tg: code/modules/deathmatch/deathmatch_lobby.dm:540
    public virtual void unselect_modifier(datum_deathmatch_modifier modifier = null)
    {
        modifier.unselect(this);
        Dm.remove(modifiers, modifier.GetType());
    }

    // tg: code/modules/deathmatch/deathmatch_lobby.dm:545
    public override void ui_close(mob user = null)
    {
        base.ui_close(user);
        if (Dm.eq(user.ckey, host))
            mod_menu_open = FALSE;
    }

    /// <summary>Helper proc to get modifier data.</summary>
    // tg: code/modules/deathmatch/deathmatch_lobby.dm:551
    public virtual DmList get_modifier_list(object is_host = null, object mod_menu_open = null)
    {
        DmList modifier_list = Dm.list();

        if (!Dm.truthy(mod_menu_open))
            return modifier_list;

        foreach (object modifier_path in Dm.each(GLOB.deathmatch_game.modifiers))
        {
            var mod = (datum_deathmatch_modifier)GLOB.deathmatch_game.modifiers[modifier_path];

            Dm.append(modifier_list, Dm.list(Dm.list(
                Dm.kv("name", mod.name),
                Dm.kv("desc", mod.description),
                Dm.kv("modpath", Dm.text("[]", modifier_path)),
                Dm.kv("selected", Dm.@in(modifier_path, modifiers) ? TRUE : FALSE),
                Dm.kv("selectable", Dm.truthy(is_host) && Dm.truthy(mod.selectable(this)) ? TRUE : FALSE))));
        }

        return modifier_list;
    }

    /// <summary>Helper proc for getting observer data.</summary>
    // tg: code/modules/deathmatch/deathmatch_lobby.dm:572
    public virtual DmList get_observer_list()
    {
        DmList observer_list = Dm.list();

        foreach (object observer_key in Dm.each(observers))
        {
            DmList observer_info = info(observer_key, observers);
            var observer_mob = observer_info["mob"] as mob;

            if (observer_mob?.client == null)
            {
                leave(observer_key);
                continue;
            }

            DmList observer = observer_info.Copy();
            observer["key"] = observer_key;

            Dm.append(observer_list, Dm.list(observer));
        }

        return observer_list;
    }

    /// <summary>Helper proc for getting player data.</summary>
    // tg: code/modules/deathmatch/deathmatch_lobby.dm:594
    public virtual DmList get_player_list()
    {
        DmList player_list = Dm.list();

        foreach (object player_key in Dm.each(players))
        {
            DmList player_info = info(player_key, players);
            var player_mob = player_info["mob"] as mob;

            if (player_mob?.client == null)
            {
                leave(player_key);
                continue;
            }

            DmList player = player_info.Copy();

            player["loadout"] = Dm.initial(player_info["loadout"], (datum_outfit_deathmatch_loadout p) => p.display_name);
            player["key"] = player_key;

            Dm.append(player_list, Dm.list(player));
        }

        return player_list;
    }
}
