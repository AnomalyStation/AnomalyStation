// Translated from tgstation (snapshot 1d99bd7f): code/game/turfs/open/snow.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/game/turfs/open/snow.dm:2
public partial class turf_open_misc_snow : turf_open_misc
{
    // tg: code/game/turfs/open/snow.dm:18
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_diggable), typeof(obj_item_stack_sheet_mineral_snow), 2));
        return dot;
    }

    // tg: code/game/turfs/open/snow.dm:22
    public override object broken_states() => Dm.list("snow_dug");

    // tg: code/game/turfs/open/snow.dm:25
    public override void add_footprint(mob_living_carbon_human walker = null, object movement_direction = null)
    {
        if (HAS_TRAIT(walker, TRAIT_NO_SNOWPRINTS))
            return;
        // skip the special logic if the level doesn't naturally have snowstorms
        if (!Dm.truthy(SSmapping.level_trait(z, ZTRAIT_SNOWSTORM)))
        {
            base.add_footprint(walker, movement_direction);
            return;
        }

        // if an active snow storm affecting this turf is currently in its main or wind down stage, skip footprint creation
        foreach (datum_weather_snow_storm active_weather in Dm.each<datum_weather_snow_storm>(SSweather.processing))
        {
            if (!Dm.eq(active_weather.stage, MAIN_STAGE) && !Dm.eq(active_weather.stage, WIND_DOWN_STAGE))
                continue;
            if (!Dm.@in(loc, active_weather.impacted_areas))
                continue;
            return;
        }

        base.add_footprint(walker, movement_direction);
        // when a snow storm enters its main stage, clear all of our footprints
        foreach (Type snow_type in Dm.each<Type>(typesof(typeof(datum_weather_snow_storm))))
            RegisterSignal(SSdcs, COMSIG_WEATHER_START(snow_type), nameof(snow_clear_footprints), @override: TRUE);
    }

    // tg: code/game/turfs/open/snow.dm:44
    [SignalHandler]
    public virtual void snow_clear_footprints(datum source = null, datum_weather storm = null)
    {
        if (!Dm.@in(loc, storm.impacted_areas))
            return;

        clear_footprints();
        foreach (Type snow_type in Dm.each<Type>(typesof(typeof(datum_weather_snow_storm))))
            UnregisterSignal(SSdcs, COMSIG_WEATHER_START(snow_type));
    }
}
