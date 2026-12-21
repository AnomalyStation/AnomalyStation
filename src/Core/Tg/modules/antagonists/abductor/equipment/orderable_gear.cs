// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/equipment/orderable_gear.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The abductor console's catalogue: the list of gear types. The gear datums themselves are generated var blocks.

public partial class datum_controller_global_vars
{
    // tg: code/modules/antagonists/abductor/equipment/orderable_gear.dm:1  GLOBAL_LIST_INIT(abductor_gear, subtypesof(/datum/abductor_gear))
    public DmList abductor_gear;

    // tg: code/modules/antagonists/abductor/equipment/orderable_gear.dm:1
    public virtual void InitGlobalabductor_gear()
    {
        abductor_gear = subtypesof(typeof(datum_abductor_gear));
        Dm.append(ref gvars_datum_init_order, "abductor_gear");
    }
}
