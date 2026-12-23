// Translated from tgstation (snapshot 1d99bd7f): code/modules/deathmatch/deathmatch_controller.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_deathmatch_deathmatch_controller;

namespace Anomaly.Core.Tg;

// The var block is generated.

/// <summary>The deathmatch minigame's controller: the open lobbies, the maps, the loadouts and the modifiers.</summary>
// tg: code/modules/deathmatch/deathmatch_controller.dm:1
public partial class datum_deathmatch_controller
{
    // tg: code/modules/deathmatch/deathmatch_controller.dm:11
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        if (GLOB.deathmatch_game != null)
        {
            qdel(this);
            throw Dm.CRASH("A deathmatch controller already exists.");
        }
        GLOB.deathmatch_game = this;

        foreach (Type template in Dm.each_cast<Type>(subtypesof(typeof(datum_lazy_template_deathmatch))))
        {
            object map_name = Dm.initial(template, (datum_lazy_template_deathmatch p) => p.name);
            maps[map_name] = Dm.@new(template);
        }
        maps = sort_list(maps) as DmList;
        loadouts = subtypesof(typeof(datum_outfit_deathmatch_loadout)) as DmList;
        modifiers = sortTim(await init_subtypes_w_path_keys(typeof(datum_deathmatch_modifier)) as DmList, "/proc/" + nameof(cmp_deathmatch_mods), associative: TRUE) as DmList;
    }

    // tg: code/modules/deathmatch/deathmatch_controller.dm:28
    public virtual async DmTask create_new_lobby(mob host = null)
    {
        lobbies[host.ckey] = Dm.@new(typeof(datum_deathmatch_lobby), host);
        deadchat_broadcast(I18n.T(Tx.has_opened_a_new_deathmatch_lobby_join, REF(lobbies[host.ckey])), Dm.text("<B>[]</B>", host));
    }

    // tg: code/modules/deathmatch/deathmatch_controller.dm:32
    public virtual void remove_lobby(object ckey = null)
    {
        object lobby = lobbies[ckey];
        lobbies[ckey] = null;
        Dm.remove(lobbies, ckey);
        qdel(lobby);
    }

    // tg: code/modules/deathmatch/deathmatch_controller.dm:38
    public virtual void passoff_lobby(object host = null, object new_host = null)
    {
        lobbies[new_host] = lobbies[host];
        lobbies[host] = null;
        Dm.remove(lobbies, host);
    }

    // tg: code/modules/deathmatch/deathmatch_controller.dm:43
    public override object ui_state(mob user = null) => GLOB.observer_state;

    // tg: code/modules/deathmatch/deathmatch_controller.dm:46
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        ui = await SStgui.try_update_ui(user, this, null) as datum_tgui;
        if (ui == null)
        {
            ui = Dm.@new<datum_tgui>(user, this, "DeathmatchPanel");
            await ui.open();
        }
        return null;
    }

    // tg: code/modules/deathmatch/deathmatch_controller.dm:52
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = Dm.list();
        data["lobbies"] = Dm.list();
        data["hosting"] = FALSE;
        data["admin"] = check_rights_for(user.client, R_ADMIN);
        foreach (object ckey in Dm.each(lobbies))
        {
            var lobby = (datum_deathmatch_lobby)lobbies[ckey];
            if (Dm.eq(user.ckey, ckey))
                data["hosting"] = TRUE;
            if (Dm.@in(user.ckey, lobby.members()))
                data["playing"] = ckey;
            Dm.append((DmList)data["lobbies"], Dm.list(Dm.list(
                Dm.kv("name", ckey),
                Dm.kv("players", Dm.length(lobby.players)),
                Dm.kv("max_players", Dm.initial(lobby.map, (datum_lazy_template_deathmatch p) => p.max_players)),
                Dm.kv("map", Dm.initial(lobby.map, (datum_lazy_template_deathmatch p) => p.name)),
                Dm.kv("playing", lobby.playing))));
        }
        return data;
    }

    // tg: code/modules/deathmatch/deathmatch_controller.dm:73
    public virtual datum_deathmatch_lobby find_lobby_by_user(object ckey = null)
    {
        foreach (object lobbykey in Dm.each(lobbies))
        {
            var lobby = (datum_deathmatch_lobby)lobbies[lobbykey];
            if (Dm.@in(ckey, lobby.members()))
                return lobby;
        }
        return null;
    }

    // tg: code/modules/deathmatch/deathmatch_controller.dm:80
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        mob user = ui.user;
        if (Dm.truthy(dot) || !isobserver(user))
            return null;
        switch (Dm.str(action))
        {
            case "host":
                if (!Dm.truthy(Dm.bitand(GLOB.ghost_role_flags, GHOSTROLE_MINIGAME)))
                {
                    await tgui_alert(user, "Deathmatch has been temporarily disabled by admins.");
                    return null;
                }
                if (Dm.truthy(lobbies[user.ckey]))
                    return null;
                if (!Dm.truthy(SSticker.HasRoundStarted()))
                {
                    await tgui_alert(user, "The round hasn't started yet!");
                    return null;
                }
                ui.close();
                await create_new_lobby(user);
                break;
            case "join":
                {
                    if (!Dm.truthy(Dm.bitand(GLOB.ghost_role_flags, GHOSTROLE_MINIGAME)))
                    {
                        await tgui_alert(user, "Deathmatch has been temporarily disabled by admins.");
                        return null;
                    }
                    if (!Dm.truthy(lobbies[@params["id"]]))
                        return null;
                    var playing_lobby = find_lobby_by_user(user.ckey);
                    var chosen_lobby = (datum_deathmatch_lobby)lobbies[@params["id"]];
                    if (playing_lobby != null && playing_lobby != chosen_lobby)
                        playing_lobby.leave(user.ckey);

                    if (playing_lobby == null)
                    {
                        log_game(Dm.text("[] joined deathmatch lobby [] as a player.", user.ckey, @params["id"]));
                        await chosen_lobby.join(user);
                    }

                    await chosen_lobby.ui_interact(user);
                    break;
                }
            case "spectate":
                {
                    var playing_lobby = find_lobby_by_user(user.ckey);
                    if (!Dm.truthy(lobbies[@params["id"]]))
                        return null;
                    var chosen_lobby = (datum_deathmatch_lobby)lobbies[@params["id"]];
                    // if the player is in this lobby
                    if (playing_lobby != null && playing_lobby != chosen_lobby)
                        playing_lobby.leave(user.ckey);
                    else if (playing_lobby == chosen_lobby)
                    {
                        await chosen_lobby.ui_interact(user);
                        return null;
                    }
                    // they werent in the lobby, lets add them
                    if (!Dm.truthy(chosen_lobby.playing))
                    {
                        chosen_lobby.add_observer(user);
                        await chosen_lobby.ui_interact(user);
                    }
                    else
                        chosen_lobby.spectate(user);
                    log_game(Dm.text("[] joined deathmatch lobby [] as an observer.", user.ckey, @params["id"]));
                    break;
                }
            case "admin":
                {
                    if (!Dm.truthy(check_rights(R_ADMIN)))
                    {
                        message_admins(Dm.text("[] has attempted to use admin functions in the deathmatch panel!", user.key));
                        log_admin(Dm.text("[] tried to use the deathmatch panel admin functions without authorization.", key_name(user)));
                        return null;
                    }
                    object lobby = @params["id"];
                    switch (Dm.str(@params["func"]))
                    {
                        case "Close":
                            remove_lobby(lobby);
                            log_admin(Dm.text("[] removed deathmatch lobby [].", key_name(user), lobby));
                            break;
                        case "View":
                            await ((datum_deathmatch_lobby)lobbies[lobby]).ui_interact(user);
                            break;
                    }
                    break;
                }
        }
        return null;
    }
}
