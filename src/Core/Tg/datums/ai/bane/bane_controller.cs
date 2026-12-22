// Translated from tgstation (snapshot 1d99bd7f): code/datums/ai/bane/bane_controller.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/datums/ai/bane/bane_controller.dm:6  (nothing in tg gives this controller to a mob)
public partial class datum_ai_controller_bane : datum_ai_controller
{
    // tg: code/datums/ai/bane/bane_controller.dm:10
    public override async DmTask<object> TryPossessPawn(atom new_pawn = null)
    {
        if (!isliving(new_pawn))
            return AI_CONTROLLER_INCOMPATIBLE;
        return await base.TryPossessPawn(new_pawn);
    }

    // tg: code/datums/ai/bane/bane_controller.dm:15
    public override void on_stat_changed(mob_living source = null, object new_stat = null)
    {
        base.on_stat_changed(source, new_stat);
        update_able_to_run();
    }

    // tg: code/datums/ai/bane/bane_controller.dm:19
    public override void setup_able_to_run()
    {
        base.setup_able_to_run();
        RegisterSignal(pawn, COMSIG_MOB_INCAPACITATE_CHANGED, nameof(update_able_to_run));
    }

    // tg: code/datums/ai/bane/bane_controller.dm:23
    public override void clear_able_to_run()
    {
        UnregisterSignal(pawn, Dm.list(COMSIG_MOB_INCAPACITATE_CHANGED, COMSIG_MOB_STATCHANGE));
        base.clear_able_to_run();
    }

    // tg: code/datums/ai/bane/bane_controller.dm:27
    public override object get_able_to_run()
    {
        if (Dm.truthy(((mob_living)pawn).incapacitated))
            return AI_UNABLE_TO_RUN;
        return base.get_able_to_run();
    }
}
