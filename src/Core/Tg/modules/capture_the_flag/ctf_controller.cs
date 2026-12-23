// Translated from tgstation (snapshot 1d99bd7f): code/modules/capture_the_flag/ctf_controller.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_capture_the_flag_ctf_controller;

namespace Anomaly.Core.Tg;

// The whole file. The var blocks are generated.

///The CTF controller acts as a manager for an individual CTF game, each CTF game should have its own, the controller should handle all game-wide functionality.
// tg: code/modules/capture_the_flag/ctf_controller.dm:4
public partial class datum_ctf_controller : datum
{
    const float CTF_DEFAULT_RESPAWN = 15 * SECONDS;
    const float CTF_INSTAGIB_RESPAWN = 5 * SECONDS;

    // tg: code/modules/capture_the_flag/ctf_controller.dm:28
    [DmParams("game_id")]
    public override async DmTask New(params object[] __extra)
    {
        await DmTask.CompletedTask;
        game_id = Dm.str(Dm.arg(__extra, 0));
        GLOB.ctf_games[game_id] = this;
    }

    // tg: code/modules/capture_the_flag/ctf_controller.dm:33
    public override object Destroy(float? force = null)
    {
        GLOB.ctf_games[game_id] = null;
        return base.Destroy(force);
    }

    // tg: code/modules/capture_the_flag/ctf_controller.dm:37
    public virtual object toggle_ctf()
    {
        if (!Dm.truthy(ctf_enabled))
        {
            start_ctf();
            return TRUE;
        }
        else
        {
            stop_ctf();
            return FALSE;
        }
    }

    // tg: code/modules/capture_the_flag/ctf_controller.dm:45
    public virtual void start_ctf()
    {
        if (Dm.truthy(ctf_enabled))
            return; //CTF is already running, don't notify ghosts again
        ctf_enabled = TRUE;
        foreach (object team in Dm.each(teams))
        {
            obj_machinery_ctf_spawner spawner = (teams[team] as datum_ctf_team).spawner;
            notify_ghosts(
                I18n.T(Tx.has_been_activated, spawner.name),
                source: spawner,
                header: I18n.T(Tx.ctf_has_been_activated));
        }
    }

    // tg: code/modules/capture_the_flag/ctf_controller.dm:57
    public virtual void stop_ctf()
    {
        ctf_enabled = FALSE;
        clear_control_points();
        respawn_barricades();
        foreach (object team in Dm.each(teams))
            (teams[team] as datum_ctf_team).reset_team();
    }

    ///Unloading CTF removes the map entirely and allows for a new map to be loaded in its place.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:65
    public virtual void unload_ctf()
    {
        if (!Dm.eq(game_id, CTF_GHOST_CTF_GAME_ID))
            return; //At present we only support unloading standard centcom ctf, if we intend to support ctf unloading elsewhere then this proc will need to be amended.
        stop_ctf();
        Dm.@new<obj_effect_landmark_ctf>(get_turf(GLOB.ctf_spawner));
    }

    ///Some CTF maps may require alternate rulesets, this proc is called by the medisim spawners and CTF maploading.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:72
    public virtual void setup_rules(object points_to_win = null, object victory_rejoin_text = null, object auto_restart = null)
    {
        this.points_to_win = Dm.num(points_to_win ?? 3);
        this.victory_rejoin_text = Dm.str(victory_rejoin_text ?? "Teams have been cleared. Click on the machines to vote to begin another round.");
        this.auto_restart = Dm.num(auto_restart ?? FALSE);
    }

    ///Add an additional team to the current CTF game.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:81
    public virtual void add_team(obj_machinery_ctf_spawner spawner = null)
    {
        if (teams[spawner.team] != null)
            return; //CTF currently only supports one spawn point per team, if you want to add a map that uses more you'll need to modify add_team/remove_team and turn the spawner var on the team itself into a list
        teams[spawner.team] = Dm.@new<datum_ctf_team>(spawner);
    }

    ///Called when a spawner is deleted, removes the team from this datum.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:87
    public virtual void remove_team(object team_color = null)
    {
        if (teams[team_color] == null)
            return; //Cannot delete a team that doesn't exist
        datum team = teams[team_color] as datum;
        teams[team_color] = null;
        qdel(team);
        teams.Remove(team_color);
    }

    ///Adds a player and a reference to their player component to the corresponding team.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:93
    public virtual void add_player(object team_color = null, object ckey = null, datum_component_ctf_player new_team_member = null)
    {
        (teams[team_color] as datum_ctf_team).team_members[ckey] = new_team_member;
    }

    ///Returns a reference to a players component (if it exists) when provided with a player's ckey
    // tg: code/modules/capture_the_flag/ctf_controller.dm:97
    public virtual object get_player_component(object team_color = null, object ckey = null)
    {
        return (teams[team_color] as datum_ctf_team).team_members[ckey];
    }

    ///Returns a list of all players in the provided team.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:101
    public virtual DmList get_players(object team_color = null)
    {
        return (teams[team_color] as datum_ctf_team).team_members;
    }

    ///Returns a list of all players in all teams.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:105
    public virtual DmList get_all_players()
    {
        DmList players = Dm.list();
        foreach (object team in Dm.each(teams))
            Dm.append(players, get_players(team));
        return players;
    }

    ///Identifies if the provided team is a valid team to join for the provided player.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:112
    public virtual bool team_valid_to_join(object team_color = null, mob user = null)
    {
        DmList friendly_team_members = get_players(team_color);
        foreach (object team in Dm.each(teams))
        {
            if (Dm.eq(team, team_color))
                continue;
            DmList enemy_team_members = get_players(team);
            if (Dm.@in(user.ckey, enemy_team_members))
            {
                to_chat(user, span_warning(I18n.T(Tx.no_switching_teams_while_the_round_is)));
                return false;
            }
            else if (friendly_team_members.Count > enemy_team_members.Count)
            {
                to_chat(user, span_warning(I18n.T(Tx.has_more_team_members_than_try_joining, team_color, team, team)));
                return false;
            }
        }
        return true;
    }

    ///Called when a flag is captured by the provided team. Messages players telling them who scored a point and if points are high enough declares victory.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:128
    public virtual void capture_flag(object team_color = null, mob_living user = null, object team_span = null, obj_item_ctf_flag flag = null)
    {
        (teams[team_color] as datum_ctf_team).score_points(flag.flag_value);
        message_all_teams(Dm.text("<span class='userdanger []'>[] has captured the [], scoring a point for [] team! They now have []/[] points!</span>", team_span, user.real_name, flag, team_color, get_points(team_color), points_to_win));
        if (Dm.num(get_points(team_color)) >= points_to_win)
            victory(team_color);
    }

    ///Called when points are scored at a control point. Messages players telling them when a team is half way to winning and if points are high enough declares victory.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:135
    public virtual void control_point_scoring(object team_color = null, object points = null)
    {
        datum_ctf_team team = teams[team_color] as datum_ctf_team;
        team.score_points(points);
        if (Dm.eq(get_points(team_color), points_to_win / 2))
            message_all_teams(Dm.text("<span class='userdanger []'>[] is half way to winning! they only need [] more points to win!</span>", team.team_span, team_color, points_to_win / 2));
        if (Dm.num(get_points(team_color)) >= points_to_win)
            victory(team_color);
    }

    ///Returns the current amount of points the provided team has.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:143
    public virtual object get_points(object team_color = null)
    {
        return (teams[team_color] as datum_ctf_team).points;
    }

    ///Ends the current CTF game and informs all players which team won. Restarts CTF if auto_restart is enabled.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:147
    public virtual void victory(object winning_team = null)
    {
        ctf_enabled = FALSE;
        clear_control_points();
        respawn_barricades();
        datum_ctf_team winning_ctf_team = teams[winning_team] as datum_ctf_team;
        foreach (object team in Dm.each(teams))
        {
            datum_ctf_team ctf_team = teams[team] as datum_ctf_team;
            ctf_team.message_team(Dm.text("<span class='narsie []'>[] team wins!</span>", winning_ctf_team.team_span, winning_team));
            ctf_team.message_team(span_userdanger(victory_rejoin_text));
            ctf_team.reset_team();
        }
        if (Dm.truthy(auto_restart))
            Waiting.NoSleep(toggle_id_ctf(null, game_id, TRUE));
    }

    ///Marks all control points as neutral, called when a CTF match ends.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:162
    public virtual void clear_control_points()
    {
        foreach (obj_machinery_ctf_control_point control_point in Dm.each<obj_machinery_ctf_control_point>(control_points))
            control_point.clear_point();
    }

    ///Respawns all barricades destroyed during the current CTF game, called when the match ends.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:167
    public virtual void respawn_barricades()
    {
        foreach (obj_effect_ctf_dead_barricade barricade in Dm.each<obj_effect_ctf_dead_barricade>(barricades))
            barricade.respawn();
        barricades = Dm.list();
    }

    ///Sends a message to all players in all CTF teams in this game.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:173
    public virtual void message_all_teams(object message = null)
    {
        foreach (object team in Dm.each(teams))
            (teams[team] as datum_ctf_team).message_team(message);
    }

    ///Enables and disables instagib mode in this game. During instagib mode respawns are faster, players are faster and people die faster (instant).
    // tg: code/modules/capture_the_flag/ctf_controller.dm:178
    public virtual void toggle_instagib_mode()
    {
        if (!Dm.truthy(instagib_mode)) // Normal > Instagib
        {
            foreach (object team in Dm.each(teams))
            {
                datum_ctf_team ctf_team = teams[team] as datum_ctf_team;
                ctf_team.spawner.ctf_gear = ctf_team.spawner.instagib_gear;
                respawn_cooldown = CTF_INSTAGIB_RESPAWN;
            }
        }
        else //Instagib > Normal
        {
            foreach (object team in Dm.each(teams))
            {
                datum_ctf_team ctf_team = teams[team] as datum_ctf_team;
                ctf_team.spawner.ctf_gear = ctf_team.spawner.default_gear;
                respawn_cooldown = CTF_DEFAULT_RESPAWN;
            }
        }
        instagib_mode = Dm.truthy(instagib_mode) ? FALSE : TRUE;
    }
}

///A datum that holds details about individual CTF teams, any team specific CTF functionality should be implemented here.
// tg: code/modules/capture_the_flag/ctf_controller.dm:192
public partial class datum_ctf_team : datum
{
    // tg: code/modules/capture_the_flag/ctf_controller.dm:206
    [DmParams("spawner")]
    public override async DmTask New(params object[] __extra)
    {
        await DmTask.CompletedTask;
        obj_machinery_ctf_spawner spawner = Dm.arg(__extra, 0) as obj_machinery_ctf_spawner;
        this.spawner = spawner;
        team_color = spawner.team;
        team_span = spawner.team_span;
    }

    ///If the team is destroyed all players in that team need their component removed.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:213
    public override object Destroy(float? force = null)
    {
        foreach (object player in Dm.each(team_members))
            (team_members[player] as datum_component_ctf_player).end_game();
        return base.Destroy(force);
    }

    ///Increases this teams number of points by the provided amount.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:220
    public virtual void score_points(object points_scored = null)
    {
        points += Dm.num(points_scored);
    }

    ///Resets this teams score and clears its member list. All members will be dusted and have their player component removed.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:225
    public virtual void reset_team()
    {
        points = 0;
        foreach (object player in Dm.each(team_members))
            (team_members[player] as datum_component_ctf_player).end_game();
        team_members = Dm.list();
    }

    ///Sends a message to all players in this team.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:233
    public virtual void message_team(object message = null)
    {
        foreach (object player in Dm.each(team_members))
            (team_members[player] as datum_component_ctf_player).send_message(message);
    }
}

public static partial class GlobalProcs
{
    ///Creates a CTF game with the provided team ID then returns a reference to the new controller. If a controller already exists provides a reference to it.
    // tg: code/modules/capture_the_flag/ctf_controller.dm:240
    public static datum_ctf_controller create_ctf_game(object game_id = null)
    {
        return (GLOB.ctf_games[game_id] as datum_ctf_controller) ?? Dm.@new<datum_ctf_controller>(game_id);
    }
}
