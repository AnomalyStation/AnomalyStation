// Translated from tgstation (snapshot 1d99bd7f): code/modules/manufactorio/machines/debug.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/manufactorio/machines/debug.dm:2
public partial class obj_loop_spawner : obj
{
    // tg: code/modules/manufactorio/machines/debug.dm:12
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        foreach (datum_controller_subsystem_processing subsystem in Dm.each<datum_controller_subsystem_processing>(Master?.subsystems))
        {
            if (istype(subsystem, subsystem_to_process_us))
            {
                START_PROCESSING(subsystem, this);
                break;
            }
        }
        return dot;
    }

    // tg: code/modules/manufactorio/machines/debug.dm:17
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        Waiting.Detach(Dm.new_async(to_spawn, get_step(this, dir)));
        return null;
    }
}
