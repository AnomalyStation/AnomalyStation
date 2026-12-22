// Translated from tgstation (snapshot 1d99bd7f): code/modules/mapfluff/ruins/icemoonruin_code/commsagent.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// PARTIAL: only the frozen tape translated (the rest of the file is vars only)

// tg: code/modules/mapfluff/ruins/icemoonruin_code/commsagent.dm:2
public partial class obj_item_tape_frozen : obj_item_tape
{
    // tg: code/modules/mapfluff/ruins/icemoonruin_code/commsagent.dm:45
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        unspool(); // the tape spawns damaged
        return dot;
    }
}
