// Translated from tgstation (snapshot 1d99bd7f): code/controllers/subsystem/profiler.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: with AUTO_PROFILE, the round's profile every PROFILER_INTERVAL in its log folder's profiler/. world.Profile is the
// host's profiler (DV1631): each subsystem's fire and init and the tick's pieces, not BYOND's procs. Its fetch and write costs
// read 0, as tick usage is virtual (DV3). The var block is generated.

// tg: code/controllers/subsystem/profiler.dm:1  SUBSYSTEM_DEF(profiler)
public partial class datum_controller_subsystem_profiler : datum_controller_subsystem
{
    // The New() that SUBSYSTEM_DEF(profiler) defines (__DEFINES/MC.dm), with NEW_SS_GLOBAL(SSprofiler) (__DEFINES/MC.dm:29)
    // expanded inline.
    // tg: code/controllers/subsystem/profiler.dm:1
    public override async DmTask New(params object[] __extra)
    {
        if (SSprofiler != this)
        {
            if (SSprofiler is datum_controller_subsystem_profiler)
            {
                Recover();
                qdel(SSprofiler);
            }
            SSprofiler = this;
        }
        PreInit();
    }

    // tg: code/controllers/subsystem/profiler.dm:9
    public override object stat_entry(object msg = null)
    {
        msg = Dm.add(msg, Dm.text("F:[]ms", round(fetch_cost, 1)));
        msg = Dm.add(msg, Dm.text("|W:[]ms", round(write_cost, 1)));
        return msg;
    }

    // tg: code/controllers/subsystem/profiler.dm:14
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        if (Dm.truthy(config.Get(typeof(datum_config_entry_flag_auto_profile))))
            StartProfiling();
        else
            StopProfiling(); //Stop the early start profiler
        wait = Dm.num(config.Get(typeof(datum_config_entry_number_profiler_interval)));
        return SS_INIT_SUCCESS;
    }

    // tg: code/controllers/subsystem/profiler.dm:22
    public override async DmTask OnConfigLoad()
    {
        if (Dm.truthy(config.Get(typeof(datum_config_entry_flag_auto_profile))))
        {
            StartProfiling();
            can_fire = TRUE;
        }
        else
        {
            StopProfiling();
            can_fire = FALSE;
        }
    }

    // tg: code/controllers/subsystem/profiler.dm:30
    public override async DmTask fire(float? resumed = null, params object[] __extra)
    {
        DumpFile();
    }

    // tg: code/controllers/subsystem/profiler.dm:33
    public override async DmTask Shutdown()
    {
        if (Dm.truthy(config.Get(typeof(datum_config_entry_flag_auto_profile))))
        {
            DumpFile(allow_yield: FALSE);
            world.Profile(PROFILE_CLEAR, type: "sendmaps");
        }
        await base.Shutdown();
    }

    // tg: code/controllers/subsystem/profiler.dm:39
    public virtual void StartProfiling()
    {
        world.Profile(PROFILE_START);
        world.Profile(PROFILE_START, type: "sendmaps");
    }

    // tg: code/controllers/subsystem/profiler.dm:43
    public virtual void StopProfiling()
    {
        world.Profile(PROFILE_STOP);
        world.Profile(PROFILE_STOP, type: "sendmaps");
    }

    // tg: code/controllers/subsystem/profiler.dm:47
    public virtual void DumpFile(float? allow_yield = null)
    {
        allow_yield ??= TRUE;
        float timer = TICK_USAGE_REAL();
        object current_profile_data = world.Profile(PROFILE_REFRESH, format: "json");
        object current_sendmaps_data = world.Profile(PROFILE_REFRESH, type: "sendmaps", format: "json");
        fetch_cost = MC_AVERAGE(fetch_cost, TICK_DELTA_TO_MS(TICK_USAGE_REAL() - timer));
        if (Dm.truthy(allow_yield))
            CHECK_TICK();

        if (!Dm.truthy(length(current_profile_data))) //Would be nice to have explicit proc to check this
            stack_trace("Warning, profiling stopped manually before dump.", "code/controllers/subsystem/profiler.dm", 56);
        DmFileRef prof_file = file(Dm.text("[]/profiler/profiler-[].json", GLOB.log_directory, round(world.time * 0.1f, 10)));
        if (Dm.truthy(fexists(prof_file)))
            fdel(prof_file);
        if (!Dm.truthy(length(current_sendmaps_data))) //Would be nice to have explicit proc to check this
            stack_trace("Warning, sendmaps profiling stopped manually before dump.", "code/controllers/subsystem/profiler.dm", 61);
        DmFileRef sendmaps_file = file(Dm.text("[]/profiler/sendmaps-[].json", GLOB.log_directory, round(world.time * 0.1f, 10)));
        if (Dm.truthy(fexists(sendmaps_file)))
            fdel(sendmaps_file);

        timer = TICK_USAGE_REAL();
        Dm.output_to(prof_file, current_profile_data); // WRITE_FILE (rules 12)
        Dm.output_to(sendmaps_file, current_sendmaps_data); // WRITE_FILE (rules 12)
        write_cost = MC_AVERAGE(write_cost, TICK_DELTA_TO_MS(TICK_USAGE_REAL() - timer));
    }
}

public sealed partial class TgState
{
    // tg: code/controllers/subsystem/profiler.dm:1  SUBSYSTEM_DEF(profiler): GLOBAL_REAL(SSprofiler, /datum/controller/subsystem/profiler)
    internal datum_controller_subsystem_profiler SSprofiler;
}

public static partial class GlobalProcs
{
    public static ref datum_controller_subsystem_profiler SSprofiler => ref TgState.Current.SSprofiler;
}
