// Translated from tgstation (snapshot 1d99bd7f): code/controllers/subsystem/init_profiler.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: with AUTO_PROFILE, the boot's profile (each subsystem's init, from the host's profiler, DV1631) in the round's
// log folder as init_profiler.json. The var block is generated.

///Subsystem exists so we can separately log init time costs from the costs of general operation
///Hopefully this makes sorting out what causes problems when easier
// tg: code/controllers/subsystem/init_profiler.dm:5  SUBSYSTEM_DEF(init_profiler)
public partial class datum_controller_subsystem_init_profiler : datum_controller_subsystem
{
    // tg: code/controllers/subsystem/init_profiler.dm:1
    public const string INIT_PROFILE_NAME = "init_profiler.json";

    // The New() that SUBSYSTEM_DEF(init_profiler) defines (__DEFINES/MC.dm), with NEW_SS_GLOBAL(SSinit_profiler)
    // (__DEFINES/MC.dm:29) expanded inline.
    // tg: code/controllers/subsystem/init_profiler.dm:5
    public override async DmTask New(params object[] __extra)
    {
        if (SSinit_profiler != this)
        {
            if (SSinit_profiler is datum_controller_subsystem_init_profiler)
            {
                Recover();
                qdel(SSinit_profiler);
            }
            SSinit_profiler = this;
        }
        PreInit();
    }

    // tg: code/controllers/subsystem/init_profiler.dm:10
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        if (Dm.truthy(config.Get(typeof(datum_config_entry_flag_auto_profile))))
            write_init_profile();
        return SS_INIT_SUCCESS;
    }

    // tg: code/controllers/subsystem/init_profiler.dm:15
    public virtual void write_init_profile()
    {
        object current_profile_data = world.Profile(PROFILE_REFRESH, format: "json");
        CHECK_TICK();

        if (!Dm.truthy(length(current_profile_data))) //Would be nice to have explicit proc to check this
            stack_trace("Warning, profiling stopped manually before dump.", "code/controllers/subsystem/init_profiler.dm", 20);
        DmFileRef prof_file = file(Dm.text("[]/[]", GLOB.log_directory, INIT_PROFILE_NAME));
        if (Dm.truthy(fexists(prof_file)))
            fdel(prof_file);
        Dm.output_to(prof_file, current_profile_data); // WRITE_FILE (rules 12)
        world.Profile(PROFILE_CLEAR); //Now that we're written this data out, dump it. We don't want it getting mixed up with our current round data
    }
}

public sealed partial class TgState
{
    // tg: code/controllers/subsystem/init_profiler.dm:5  SUBSYSTEM_DEF(init_profiler): GLOBAL_REAL(SSinit_profiler, /datum/controller/subsystem/init_profiler)
    internal datum_controller_subsystem_init_profiler SSinit_profiler;
}

public static partial class GlobalProcs
{
    public static ref datum_controller_subsystem_init_profiler SSinit_profiler => ref TgState.Current.SSinit_profiler;
}
