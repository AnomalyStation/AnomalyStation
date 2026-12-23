// Translated from tgstation (snapshot 1d99bd7f): code/controllers/subsystem/dbcore.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.controllers_subsystem_dbcore;

namespace Anomaly.Core.Tg;

// PARTIAL: an inert subsystem (lead decision W3 G2) that keeps tg's [DmPath], name, init_stage and dependencies, so that
// Master/New creates it and the dependency graph of the subsystems that name it resolves (controllers/master.dm:361-363), but
// neither initializes nor fires; SQL is not translated (rules 13). M10 slice I: the round row (InitializeRound, SetRoundStart,
// SetRoundEnd) and Shutdown's end state through the host's database (RoundDatabaseSeam). DEVIATION(DV1638): Connect keeps tg's checks and
// reports no rust-g connection, so tg's raw NewQuery callers stay on their no-database paths (the translated callers ask the host's
// seams instead); IsConnected and stat_entry report the host's database, which gave the round its id. reset_tracking for SStime_track.

// tg: code/controllers/subsystem/dbcore.dm:2 SUBSYSTEM_DEF(dbcore)
[DmPath("/datum/controller/subsystem/dbcore")]
public partial class datum_controller_subsystem_dbcore : datum_controller_subsystem
{
    // tg: code/controllers/subsystem/dbcore.dm:90
    public override object stat_entry(object msg = null)
    {
        // DEVIATION(DV1638): the host's database answers every translated query at once, so the pool's counts stay 0; its state is added
        msg = Dm.text("\n  P:[]|Active:[]|Standby:[]|[]", length(all_queries), length(queries_active), length(queries_standby),
            Dm.truthy(IsConnected()) ? "Connected" : "No database");
        return base.stat_entry(msg);
    }

    // tg: code/controllers/subsystem/dbcore.dm:95
    public virtual void reset_tracking()
    {
        all_queries_num = 0;
        queries_active_num = 0;
        queries_standby_num = 0;
    }

    // tg: code/controllers/subsystem/dbcore.dm:3
    public datum_controller_subsystem_dbcore()
    {
        name = "Database";
        init_stage = INITSTAGE_FIRST;
        // STUB(M10): SS_NO_INIT | SS_NO_FIRE instead of tg's flags (SS_TICKER, wait 10, runlevels LOBBY|DEFAULT) until the stub is translated.
        ss_flags = Dm.bitor(SS_NO_INIT, SS_NO_FIRE);
    }

    // The New() that SUBSYSTEM_DEF(dbcore) defines (__DEFINES/MC.dm), with NEW_SS_GLOBAL(SSdbcore) (__DEFINES/MC.dm:29)
    // expanded inline (it reads src).
    // tg: code/controllers/subsystem/dbcore.dm:2
    public override async DmTask New(params object[] __extra)
    {
        if (SSdbcore != this)
        {
            if (SSdbcore is datum_controller_subsystem_dbcore)
            {
                Recover();
                qdel(SSdbcore);
            }
            SSdbcore = this;
        }
        PreInit();
    }

    // tg: code/controllers/subsystem/dbcore.dm:250
    // The checks before the connection are tg's; the connection itself (start_db_daemon and rust-g's SQL pool, :266-301) is not
    // translated (rules 13): the port has no tg database (the host's own data is D76's), so with SQL_ENABLED off, as the port's
    // config ships, the callers take tg's own no-database paths (the library's archive, the random books).
    public virtual object Connect()
    {
        if (Dm.truthy(rustg_connected())) // IsConnected(): only rust-g's pool, never the host's database (DV1638)
            return TRUE;

        if (Dm.truthy(connection))
        {
            Disconnect(); //clear the current connection handle so isconnected() calls stop invoking rustg
            connection = null; //make sure its cleared even if runtimes happened
        }

        if (failed_connection_timeout <= world.time) //it's been long enough since we failed to connect, reset the counter
        {
            failed_connections = 0;
            failed_connection_timeout = 0;
        }

        if (failed_connection_timeout > 0)
            return FALSE;

        if (!Dm.truthy(config.Get(typeof(datum_config_entry_flag_sql_enabled)))) // CONFIG_GET(flag/sql_enabled)
            return FALSE;

        Dm.NotTranslated("code/controllers/subsystem/dbcore.dm:266", "Connect: the SQL connection pool (start_db_daemon, rustg_sql_connect_pool; rules 13)");
        return FALSE;
    }

    // tg: code/controllers/subsystem/dbcore.dm:360
    public virtual void Disconnect()
    {
        failed_connections = 0;
        if (Dm.truthy(connection))
            Dm.NotTranslated("code/controllers/subsystem/dbcore.dm:363", "Disconnect: rustg_sql_disconnect_pool (rules 13)");
        connection = null;
    }

    // tg: code/controllers/subsystem/dbcore.dm:366
    // DEVIATION(DV1638): connected when the host's database gave the round its id (a replay's recorded id too, so a replay asks the same).
    public virtual object IsConnected()
    {
        if (RoundDatabaseSeam.Current != null && GLOB.round_id != null)
            return TRUE;
        return rustg_connected();
    }

    // tg's IsConnected body: the SQL pool's own state
    private object rustg_connected()
    {
        if (!Dm.truthy(config.Get(typeof(datum_config_entry_flag_sql_enabled)))) // CONFIG_GET(flag/sql_enabled)
            return FALSE;
        if (!Dm.truthy(connection))
            return FALSE;
        Dm.NotTranslated("code/controllers/subsystem/dbcore.dm:371", "IsConnected: rustg_sql_connected (rules 13)");
        return FALSE;
    }

    // tg: code/controllers/subsystem/dbcore.dm:183
    public override async DmTask Shutdown()
    {
        shutting_down = TRUE;
        string initial_msg = I18n.T(Tx.clearing_db_queries_standby_active_all, length(queries_standby), length(queries_active), length(all_queries));
        to_chat(world, span_boldannounce(initial_msg));
        log_world(initial_msg);
        float start_time = REALTIMEOFDAY();
        // tg: :189-205  rust-g's waiting queries: the host's database answers each query at once, so none are left
        //log shutdown to the db
        if (RoundDatabaseSeam.Current is IRoundDatabase database && GLOB.round_id != null)
            database.SetRoundShutdown(Dm.text("[]", GLOB.round_id), SSticker?.end_state);

        string completed_message = I18n.T(Tx.done_clearing_db_queries_in_standby_acti, DisplayTimeText(REALTIMEOFDAY() - start_time),
            length(queries_standby), length(queries_active), length(all_queries));
        to_chat(world, span_boldannounce(completed_message));
        log_world(completed_message);
        if (Dm.truthy(IsConnected()))
            Disconnect();
        // tg: stop_db_daemon(), the database daemon rust-g started (not translated, rules 13)
    }

    // tg: code/controllers/subsystem/dbcore.dm:325  (world/ConfigLoaded calls it, game/world.dm:157)
    // M10 slice I: the round row through the host's database (RoundDatabaseSeam); tg's CheckSchemaVersion and the SQL query
    // are the host's (rules 13). Without a database tg returns early, as here.
    public virtual async DmTask InitializeRound()
    {
        IRoundDatabase database = RoundDatabaseSeam.Current;
        if (database == null)
            return;
        GLOB.round_id = database.InitializeRound();
        if (GLOB.round_id == null)
            return;

        log_world(Dm.text("Round ID: []", GLOB.round_id));
    }

    // tg: code/controllers/subsystem/dbcore.dm:340
    public virtual async DmTask SetRoundStart()
    {
        if (RoundDatabaseSeam.Current is not IRoundDatabase database || GLOB.round_id == null)
            return;
        database.SetRoundStart(Dm.text("[]", GLOB.round_id));
    }

    // tg: code/controllers/subsystem/dbcore.dm:350
    public virtual async DmTask SetRoundEnd()
    {
        if (RoundDatabaseSeam.Current is not IRoundDatabase database || GLOB.round_id == null)
            return;
        database.SetRoundEnd(Dm.text("[]", GLOB.round_id), Dm.text("[]", SSticker.mode_result), Dm.text("[]", station_name()));
    }
}

public sealed partial class TgState
{
    // tg: code/controllers/subsystem/dbcore.dm:2  SUBSYSTEM_DEF(dbcore): GLOBAL_REAL(SSdbcore, /datum/controller/subsystem/dbcore)
    internal datum_controller_subsystem_dbcore SSdbcore;
}

public static partial class GlobalProcs
{
    public static ref datum_controller_subsystem_dbcore SSdbcore => ref TgState.Current.SSdbcore;
}

public partial class datum_controller_subsystem_dbcore
{
    // tg: code/controllers/subsystem/dbcore.dm:237
    public override async DmTask<object> vv_edit_var(object var_name = null, object var_value = null)
    {
        if (Dm.eq(var_name, "connection"))
            return FALSE;
        if (Dm.eq(var_name, "all_queries"))
            return FALSE;
        if (Dm.eq(var_name, "queries_active"))
            return FALSE;
        if (Dm.eq(var_name, "queries_standby"))
            return FALSE;
        if (Dm.eq(var_name, "processing_queries"))
            return FALSE;
        return await base.vv_edit_var(var_name, var_value);
    }
}
