// Translated from tgstation (snapshot 1d99bd7f): code/game/turfs/open/floor/plating/misc_plating.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The abductors' alien floor (Lavaland's crashed UFO). The var blocks are generated.

// tg: code/game/turfs/open/floor/plating/misc_plating.dm:18
public partial class turf_open_floor_plating_abductor : turf_open_floor_plating
{
    // tg: code/game/turfs/open/floor/plating/misc_plating.dm:24
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        icon_state = Dm.text("alienpod[]", Dm.rand(1, 9));
        return dot;
    }

    // tg: code/game/turfs/open/floor/plating/misc_plating.dm:28
    public override object break_tile() => FALSE;
}

// tg: code/game/turfs/open/floor/plating/misc_plating.dm:31
public partial class turf_open_floor_plating_abductor2 : turf_open_floor_plating
{
    // tg: code/game/turfs/open/floor/plating/misc_plating.dm:39
    public override object break_tile() => null; //unbreakable

    // tg: code/game/turfs/open/floor/plating/misc_plating.dm:42
    public override object burn_tile() => null; //unburnable

    // tg: code/game/turfs/open/floor/plating/misc_plating.dm:45
    public override async DmTask<object> try_replace_tile(obj_item_stack_tile T = null, mob user = null, DmList modifiers = null)
    {
        await DmTask.CompletedTask;
        return null;
    }
}
