// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/death_gases.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * ## death gases element!
 *
 * Bespoke element that spawns one type of gas when a mob is killed
 */
// tg: code/datums/elements/death_gases.dm:7
public partial class datum_element_death_gases : datum_element
{
    // tg: code/datums/elements/death_gases.dm:15
    [DmParams("target", "gas_type", "amount_of_gas")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);
        var gas = Dm.arg(__extra, 0) as Type;
        var amount = Dm.arg(__extra, 1) ?? 10;
        if (!isliving(target))
            return ELEMENT_INCOMPATIBLE;
        if (gas == null)
            stack_trace(Dm.text("[] added to [] with NO GAS TYPE.", type, target), "code/datums/elements/death_gases.dm", 20);
        gas_type = gas;
        amount_of_gas = amount;
        RegisterSignal(target, COMSIG_LIVING_DEATH, nameof(on_death));
        return dot;
    }

    // tg: code/datums/elements/death_gases.dm:26
    public override object Detach(datum source = null, params object[] __extra)
    {
        object dot = base.Detach(source, __extra);
        UnregisterSignal(source, COMSIG_LIVING_DEATH);
        return dot;
    }

    ///signal called by the stat of the target changing
    // tg: code/datums/elements/death_gases.dm:31
    [SignalHandler]
    public virtual void on_death(mob_living target = null, object gibbed = null)
    {
        var mix_to_spawn = Dm.@new<datum_gas_mixture>();
        mix_to_spawn.add_gas(gas_type);
        mix_to_spawn.set_gas(gas_type, amount_of_gas);
        mix_to_spawn.set_temperature(T20C);
        if (get_turf(target) is turf_open our_turf)
            Waiting.NoSleep(our_turf.assume_air(mix_to_spawn));
    }
}
