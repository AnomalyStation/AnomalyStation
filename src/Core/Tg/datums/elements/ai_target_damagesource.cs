// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/ai_target_damagesource.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * Attached to a mob with an AI controller, sets the blackboard current target to the most recent thing to attack this mob.
 * The AI controller is responsible for doing anything with that information.
 */
// tg: code/datums/elements/ai_target_damagesource.dm:5
public partial class datum_element_ai_target_damagesource : datum_element
{
    // tg: code/datums/elements/ai_target_damagesource.dm:7
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);
        if (target is not mob)
            return ELEMENT_INCOMPATIBLE;

        await target.AddElement(typeof(datum_element_relay_attackers));
        RegisterSignal(target, COMSIG_ATOM_WAS_ATTACKED, nameof(on_attacked));
        return dot;
    }

    // tg: code/datums/elements/ai_target_damagesource.dm:14
    public override object Detach(datum source = null, params object[] __extra)
    {
        UnregisterSignal(source, COMSIG_ATOM_WAS_ATTACKED);
        return base.Detach(source, __extra);
    }

    /// Add the most recent target that attacked us to our current target blackboard.
    // tg: code/datums/elements/ai_target_damagesource.dm:19
    [SignalHandler]
    public virtual void on_attacked(mob victim = null, atom attacker = null)
    {
        if (victim.ai_controller is not datum_ai_controller controller)
            return;
        Waiting.NoSleep(controller.cancel_current_plan());
        controller.set_blackboard_key(BB_CURRENT_TARGET, attacker);
    }
}
