// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/effects/spawners/bombspawner.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * Spawns a TTV.
 */
// tg: code/game/objects/effects/spawners/bombspawner.dm:6
public partial class obj_effect_spawner_newbomb : obj_effect_spawner
{
    // tg: code/game/objects/effects/spawners/bombspawner.dm:21  (mapload, assembly)
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        object assembly = Dm.arg<object>(__extra, 1);
        obj_item_transfer_valve ttv = Dm.@new<obj_item_transfer_valve>(loc);
        ttv.tank_one = Dm.@new<obj_item_tank_internals_plasma>(ttv);
        ttv.tank_two = Dm.@new<obj_item_tank_internals_oxygen>(ttv);
        first_gasmix = Waiting.NoSleep(ttv.tank_one.return_air()) as datum_gas_mixture;
        second_gasmix = Waiting.NoSleep(ttv.tank_two.return_air()) as datum_gas_mixture;
        first_gasmix.remove_ratio(1);
        second_gasmix.remove_ratio(1);
        if (ispath(assembly, typeof(obj_item_assembly)))
        {
            obj_item_assembly newassembly = Dm.@new((Type)assembly, ttv) as obj_item_assembly;
            ttv.attached_device = newassembly;
            Waiting.NoSleep(newassembly.on_attach());
            newassembly.holder = ttv;
        }
        ttv.update_appearance();
        return dot;
    }

    // tg: code/game/objects/effects/spawners/bombspawner.dm:37
    public virtual float calculate_pressure(datum_gas_mixture gasmix = null, object pressure = null)
    {
        return Dm.num(Dm.num(pressure) * gasmix.volume / (R_IDEAL_GAS_EQUATION * gasmix.temperature));
    }
}

// tg: code/game/objects/effects/spawners/bombspawner.dm:42
public partial class obj_effect_spawner_newbomb_plasma : obj_effect_spawner_newbomb
{
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (first_gasmix == null || second_gasmix == null)
            return dot;

        first_gasmix.set_temperature(1413);
        second_gasmix.set_temperature(141.3f);

        first_gasmix.set_gas(typeof(datum_gas_plasma), calculate_pressure(first_gasmix, TANK_LEAK_PRESSURE - 1));
        second_gasmix.set_gas(typeof(datum_gas_oxygen), calculate_pressure(second_gasmix, TANK_LEAK_PRESSURE - 1));
        return dot;
    }
}

// tg: code/game/objects/effects/spawners/bombspawner.dm:55
public partial class obj_effect_spawner_newbomb_tritium : obj_effect_spawner_newbomb
{
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (first_gasmix == null || second_gasmix == null)
            return dot;

        first_gasmix.set_temperature(8000);
        second_gasmix.set_temperature(43);

        first_gasmix.set_gas(typeof(datum_gas_plasma), calculate_pressure(first_gasmix, TANK_LEAK_PRESSURE - 1));

        second_gasmix.set_gas(typeof(datum_gas_oxygen), 0.67f * calculate_pressure(second_gasmix, TANK_LEAK_PRESSURE - 1));
        second_gasmix.set_gas(typeof(datum_gas_tritium), 0.33f * calculate_pressure(second_gasmix, TANK_LEAK_PRESSURE - 1));
        return dot;
    }
}

// tg: code/game/objects/effects/spawners/bombspawner.dm:70
public partial class obj_effect_spawner_newbomb_isolated_tritium : obj_effect_spawner_newbomb
{
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (first_gasmix == null || second_gasmix == null)
            return dot;

        first_gasmix.set_temperature(FIRE_MINIMUM_TEMPERATURE_TO_EXIST + 1);
        second_gasmix.set_temperature(FIRE_MINIMUM_TEMPERATURE_TO_EXIST + 1);

        first_gasmix.set_gas(typeof(datum_gas_hypernoblium), REACTION_OPPRESSION_THRESHOLD - 0.01f);
        first_gasmix.set_gas(typeof(datum_gas_tritium), 0.5f * calculate_pressure(first_gasmix, TANK_LEAK_PRESSURE - 1));

        second_gasmix.set_gas(typeof(datum_gas_oxygen), calculate_pressure(second_gasmix, TANK_LEAK_PRESSURE - 1));
        return dot;
    }
}

// tg: code/game/objects/effects/spawners/bombspawner.dm:85
public partial class obj_effect_spawner_newbomb_noblium : obj_effect_spawner_newbomb
{
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (first_gasmix == null || second_gasmix == null)
            return dot;

        first_gasmix.set_temperature(2.7f);
        second_gasmix.set_temperature(2.7f);

        first_gasmix.set_gas(typeof(datum_gas_nitrogen), calculate_pressure(first_gasmix, TANK_LEAK_PRESSURE - 1));
        second_gasmix.set_gas(typeof(datum_gas_tritium), calculate_pressure(second_gasmix, TANK_LEAK_PRESSURE - 1));
        return dot;
    }
}

// tg: code/game/objects/effects/spawners/bombspawner.dm:98
public partial class obj_effect_spawner_newbomb_pressure : obj_effect_spawner_newbomb
{
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (first_gasmix == null || second_gasmix == null)
            return dot;

        first_gasmix.set_temperature(20000);
        second_gasmix.set_temperature(2.7f);

        first_gasmix.set_gas(typeof(datum_gas_hypernoblium), calculate_pressure(first_gasmix, TANK_LEAK_PRESSURE - 1));
        second_gasmix.set_gas(typeof(datum_gas_tritium), calculate_pressure(second_gasmix, TANK_LEAK_PRESSURE - 1));
        return dot;
    }
}
