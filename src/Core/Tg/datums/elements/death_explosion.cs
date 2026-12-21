// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/death_explosion.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * ## death explosion element!
 *
 * Bespoke element that generates an explosion when a mob is killed.
 */
// tg: code/datums/elements/death_explosion.dm:7
public partial class datum_element_death_explosion : datum_element
{
    // tg: code/datums/elements/death_explosion.dm:16
    [DmParams("target", "devastation", "heavy_impact", "light_impact")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object devastation = Dm.arg(__extra, 0) ?? -1;
        object heavy_impact = Dm.arg(__extra, 1) ?? -1;
        object light_impact = Dm.arg(__extra, 2) ?? -1;
        object dot = await base.Attach(target, __extra);
        if (!isliving(target))
            return ELEMENT_INCOMPATIBLE;
        this.devastation = devastation;
        this.heavy_impact = heavy_impact;
        this.light_impact = light_impact;
        RegisterSignal(target, COMSIG_LIVING_DEATH, nameof(on_death));
        return dot;
    }

    // tg: code/datums/elements/death_explosion.dm:25
    public override object Detach(datum source = null, params object[] __extra)
    {
        UnregisterSignal(source, COMSIG_LIVING_DEATH);
        return base.Detach(source, __extra);
    }

    /// Triggered when target dies, make an explosion.
    // tg: code/datums/elements/death_explosion.dm:30
    [SignalHandler]
    public virtual void on_death(mob_living target = null, object gibbed = null)
    {
        Waiting.NoSleep(explosion(
            get_turf(target),
            devastation_range: Dm.num(devastation),
            heavy_impact_range: Dm.num(heavy_impact),
            light_impact_range: Dm.num(light_impact),
            explosion_cause: target));
    }
}
