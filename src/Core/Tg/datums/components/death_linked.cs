// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/death_linked.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * ## Death link component
 *
 * When the owner of this component dies it also gibs a linked mob
 */
// tg: code/datums/components/death_linked.dm:6
public partial class datum_component_death_linked : datum_component
{
    // tg: code/datums/components/death_linked.dm:11
    [DmParams("target_mob")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        mob_living target_mob = Dm.arg<mob_living>(__extra, 0);
        await base.Initialize(__extra);
        if (!isliving(parent))
            return COMPONENT_INCOMPATIBLE;
        if (target_mob == null)
            stack_trace(Dm.text("[] added to [] with no linked mob.", type, parent), "code/datums/components/death_linked.dm", 15);
        linked_mob = WEAKREF(target_mob) as datum_weakref;
        return null;
    }

    // tg: code/datums/components/death_linked.dm:19
    public override async DmTask RegisterWithParent()
    {
        await base.RegisterWithParent();
        RegisterSignal(parent, COMSIG_LIVING_DEATH, nameof(on_death));
    }

    // tg: code/datums/components/death_linked.dm:23
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        await base.UnregisterFromParent(__extra);
        UnregisterSignal(parent, COMSIG_LIVING_DEATH);
    }

    ///signal called by the stat of the target changing
    // tg: code/datums/components/death_linked.dm:28
    [SignalHandler]
    public virtual void on_death(mob_living target = null, object gibbed = null)
    {
        var linked_mob_resolved = linked_mob?.resolve() as mob_living;
        if (linked_mob_resolved != null)
            Waiting.NoSleep(linked_mob_resolved.gib(DROP_ALL_REMAINS));
    }
}
