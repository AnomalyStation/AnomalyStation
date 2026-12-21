// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/pressure_sensitive.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file but check_safe_environment's unit-test branch (PERFORM_ALL_TESTS, FALSE in production, rules 1.7). The var block
// is generated.

/// When attached to a living mob, causes it to take damage over time when pressure is too low or too high as defined by the element's arguments.
// tg: code/datums/elements/pressure_sensitive.dm:3
public partial class datum_element_pressure_sensitive : datum_element
{
    // tg: code/datums/elements/pressure_sensitive.dm:17
    [DmParams("target", "min_pressure", "max_pressure", "low_pressure_damage", "high_pressure_damage", "mapload")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object min_pressure = Dm.arg(__extra, 0);
        object max_pressure = Dm.arg(__extra, 1);
        object low_pressure_damage = Dm.arg(__extra, 2);
        object high_pressure_damage = Dm.arg(__extra, 3);
        object dot = await base.Attach(target, __extra);
        if (!isliving(target))
            return ELEMENT_INCOMPATIBLE;

        if (isnum(min_pressure))
            this.min_pressure = Dm.num(min_pressure);
        if (isnum(max_pressure))
            this.max_pressure = Dm.num(max_pressure);
        if (isnum(low_pressure_damage))
            this.low_pressure_damage = Dm.num(low_pressure_damage);
        if (isnum(high_pressure_damage))
            this.high_pressure_damage = Dm.num(high_pressure_damage);

        RegisterSignal(target, COMSIG_LIVING_LIFE, nameof(on_life));
        return dot;
    }

    // tg: code/datums/elements/pressure_sensitive.dm:35
    public override object Detach(datum source = null, params object[] __extra)
    {
        if (source != null)
            UnregisterSignal(source, COMSIG_LIVING_LIFE);
        return base.Detach(source, __extra);
    }

    // tg: code/datums/elements/pressure_sensitive.dm:40
    [SignalHandler]
    public virtual void on_life(datum source = null, object seconds_per_tick = null)
    {
        mob_living target = (mob_living)source;
        if (HAS_TRAIT(target, TRAIT_STASIS))
            return;

        bool gave_alert = false;
        datum_gas_mixture environment = Waiting.NoSleep(target.loc.return_air()) as datum_gas_mixture;
        float pressure = Dm.num(target.calculate_affecting_pressure(environment.return_pressure()));

        if (pressure < min_pressure && low_pressure_damage > 0 && !HAS_TRAIT(target, TRAIT_RESISTLOWPRESSURE))
        {
            Waiting.NoSleep(target.adjust_brute_loss(low_pressure_damage * Dm.num(seconds_per_tick)));

            if (low_pressure_damage >= 5)
                target.throw_alert(ALERT_PRESSURE, typeof(atom_movable_screen_alert_lowpressure), 2);
            else
                target.throw_alert(ALERT_PRESSURE, typeof(atom_movable_screen_alert_lowpressure), 1);

            gave_alert = true;
        }
        else if (pressure > max_pressure && high_pressure_damage > 0 && !HAS_TRAIT(target, TRAIT_RESISTHIGHPRESSURE))
        {
            Waiting.NoSleep(target.adjust_brute_loss(high_pressure_damage * Dm.num(seconds_per_tick)));

            if (high_pressure_damage >= 5)
                target.throw_alert(ALERT_PRESSURE, typeof(atom_movable_screen_alert_highpressure), 2);
            else
                target.throw_alert(ALERT_PRESSURE, typeof(atom_movable_screen_alert_highpressure), 1);

            gave_alert = true;
        }

        if (!gave_alert)
            target.clear_alert(ALERT_PRESSURE);
    }

    /// Ensures that the given mob is in a safe environment.
    // tg: code/datums/elements/pressure_sensitive.dm:68
    public virtual void check_safe_environment(mob_living target = null)
    {
        Dm.Deferred("code/datums/elements/pressure_sensitive.dm:68", "check_safe_environment: a tg unit test's map check (never called in production, PERFORM_ALL_TESTS)");
    }
}
