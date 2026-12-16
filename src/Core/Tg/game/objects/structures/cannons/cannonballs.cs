// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/structures/cannons/cannonballs.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the cannonball stacks (plain, explosive shellballs, malfunction shots, the Biggest Ones and trashballs), each
// turning into its projectile when a cannon fires. The var blocks are generated (D111).

// tg: code/game/objects/structures/cannons/cannonballs.dm:1
public partial class obj_item_stack_cannonball : obj_item_stack
{
    // tg: code/game/objects/structures/cannons/cannonballs.dm:18
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        object dot = await base.update_icon_state(__extra);
        icon_state = Dm.num(amount) == 1 ? Dm.text("[]", base_icon_state) : Dm.text("[]_[]", base_icon_state, Dm.min(Dm.num(amount), 14));
        return dot;
    }
}
