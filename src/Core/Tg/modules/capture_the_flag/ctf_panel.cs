// Translated from tgstation (snapshot 1d99bd7f): code/modules/capture_the_flag/ctf_panel.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_capture_the_flag_ctf_panel;

namespace Anomaly.Core.Tg;

// The whole file. The window sends the team's one spawner ref as "refs" (tg sends a list holding it).

// tg: code/modules/capture_the_flag/ctf_panel.dm:1  GLOBAL_DATUM_INIT(ctf_panel, /datum/ctf_panel, new())
public partial class datum_controller_global_vars : datum_controller
{
    // tg: code/modules/capture_the_flag/ctf_panel.dm:1
    public datum_ctf_panel ctf_panel;

    // tg: code/modules/capture_the_flag/ctf_panel.dm:1  (GLOBAL_MANAGED(ctf_panel, new /datum/ctf_panel), __DEFINES/__globals.dm:5)
    public virtual void InitGlobalctf_panel()
    {
        ctf_panel = Dm.@new<datum_ctf_panel>();
        Dm.append(ref gvars_datum_init_order, "ctf_panel");
    }
}

// tg: code/modules/capture_the_flag/ctf_panel.dm:3
public partial class datum_ctf_panel : datum
{
    // tg: code/modules/capture_the_flag/ctf_panel.dm:5
    public override object ui_state(mob user = null) => GLOB.observer_state;

    // tg: code/modules/capture_the_flag/ctf_panel.dm:8
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        ui = await SStgui.try_update_ui(user, this, ui) as datum_tgui;
        if (ui == null)
        {
            ui = Dm.@new<datum_tgui>(user, this, "CTFPanel");
            await ui.open();
        }
        return null;
    }

    // tg: code/modules/capture_the_flag/ctf_panel.dm:14
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = Dm.list();
        DmList teams = Dm.list();

        foreach (object game_reference in Dm.each(GLOB.ctf_games))
        {
            datum_ctf_controller ctf_controller = GLOB.ctf_games[game_reference] as datum_ctf_controller;
            foreach (object team_reference in Dm.each(ctf_controller.teams))
            {
                if (!Dm.truthy(ctf_controller.ctf_enabled))
                    continue;
                datum_ctf_team team = ctf_controller.teams[team_reference] as datum_ctf_team;

                DmList @this = Dm.list();
                @this["name"] = Dm.text("[] team", team.team_color);
                @this["color"] = team.team_color;
                @this["score"] = team.points;
                @this["team_size"] = team.team_members.Count;
                @this["refs"] = REF(team.spawner);
                Dm.append(ref teams, Dm.list(@this)); // teams += list(this) (a list inside a list)
            }
        }

        if (teams.Count == 0)
        {
            // No CTF map has been spawned in yet
            datum_ctf_voting_controller ctf_voting_controller = get_ctf_voting_controller(CTF_GHOST_CTF_GAME_ID);

            data["voters"] = ctf_voting_controller.volunteers.Count;
            data["voters_required"] = CTF_REQUIRED_PLAYERS;
            data["voted"] = Dm.@in(user.ckey, ctf_voting_controller.volunteers) ? TRUE : FALSE;
        }
        else
            data["teams"] = teams;

        await DmTask.CompletedTask;
        return data;
    }

    // tg: code/modules/capture_the_flag/ctf_panel.dm:47
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        if (Dm.truthy(dot))
            return dot;
        mob user = ui.user;

        switch (Dm.str(action))
        {
            case "jump":
            {
                obj_machinery_ctf_spawner ctf_spawner = Dm.locate_ref(@params["refs"]) as obj_machinery_ctf_spawner;
                if (ctf_spawner != null)
                {
                    await user.forceMove(get_turf(ctf_spawner));
                    return TRUE;
                }
                break;
            }
            case "join":
            {
                obj_machinery_ctf_spawner ctf_spawner = Dm.locate_ref(@params["refs"]) as obj_machinery_ctf_spawner;
                if (ctf_spawner != null)
                {
                    if (ctf_enabled())
                        await user.forceMove(get_turf(ctf_spawner));
                    await ctf_spawner.attack_ghost(user as mob_dead_observer);
                    return TRUE;
                }
                break;
            }
            case "vote":
            {
                if (ctf_enabled())
                {
                    to_chat(user, span_warning(I18n.T(Tx.ctf_is_already_enabled)));
                    return TRUE;
                }
                await get_ctf_voting_controller(CTF_GHOST_CTF_GAME_ID).vote(user);
                return TRUE;
            }
            case "unvote":
            {
                if (ctf_enabled())
                {
                    to_chat(user, span_warning(I18n.T(Tx.ctf_is_already_enabled)));
                    return TRUE;
                }
                get_ctf_voting_controller(CTF_GHOST_CTF_GAME_ID).unvote(user);
                return TRUE;
            }
        }
        return dot;
    }

    // tg: code/modules/capture_the_flag/ctf_panel.dm:83
    public virtual bool ctf_enabled()
    {
        // tg reads the game without a check; the "centcom" game is absent until a CTF map is loaded
        datum_ctf_controller ctf_enabled_check = GLOB.ctf_games[CTF_GHOST_CTF_GAME_ID] as datum_ctf_controller;
        return ctf_enabled_check != null && Dm.truthy(ctf_enabled_check.ctf_enabled);
    }
}
