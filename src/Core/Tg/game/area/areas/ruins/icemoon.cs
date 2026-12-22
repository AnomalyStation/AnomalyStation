// Translated from tgstation (snapshot 1d99bd7f): code/game/area/areas/ruins/icemoon.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// PARTIAL: only /area/ruin/comms_agent translated (the file's other areas are vars only)

// tg: code/game/area/areas/ruins/icemoon.dm:27
public partial class area_ruin_comms_agent : area_ruin
{
    // tg: code/game/area/areas/ruins/icemoon.dm:30
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_block_area_power_fail)));
        return dot;
    }
}
