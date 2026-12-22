// Translated from tgstation (snapshot 1d99bd7f): code/modules/shuttle/mobile_port/variants/elevator.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/shuttle/mobile_port/variants/elevator.dm:2
public partial class obj_docking_port_mobile_elevator : obj_docking_port_mobile
{
    // tg: code/modules/shuttle/mobile_port/variants/elevator.dm:6
    public override object request(obj_docking_port_stationary S = null, area signal_origin = null, object reason = null, object red_alert = null, object set_coefficient = null) //No transit, no ignition, just a simple up/down platform
    {
        Waiting.NoSleep(initiate_docking(S, force: TRUE));
        return null;
    }
}
