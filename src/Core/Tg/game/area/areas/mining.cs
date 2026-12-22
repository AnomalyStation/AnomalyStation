// Translated from tgstation (snapshot 1d99bd7f): code/game/area/areas/mining.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/game/area/areas/mining.dm:212
public partial class area_icemoon_surface_outdoors : area_icemoon_surface // parent that defines if something is on the exterior of the station.
{
    // tg: code/game/area/areas/mining.dm:215
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        if (HAS_TRAIT(SSstation, STATION_TRAIT_BRIGHT_DAY))
            base_lighting_alpha = 145;
        return base.Initialize(mapload, __extra);
    }
}

// tg: code/game/area/areas/mining.dm:224
public partial class area_icemoon_surface_outdoors_less_spawns : area_icemoon_surface_outdoors
{
    // tg: code/game/area/areas/mining.dm:226
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        // this area SOMETIMES does map generation. Often it doesn't at all
        // so it SHOULD NOT be used with the genturf turf type, as it is not always replaced
        if (HAS_TRAIT(SSstation, STATION_TRAIT_FORESTED))
        {
            map_generator = typeof(datum_map_generator_cave_generator_icemoon_surface_forested);
            // flip this on, the generator has already disabled dangerous fauna
            area_flags_mapping = Dm.num(Dm.bitor(MOB_SPAWN_ALLOWED, FLORA_ALLOWED));
        }
    }
}

// tg: code/game/area/areas/mining.dm:262
public partial class area_icemoon_surface_outdoors_unexplored_rivers : area_icemoon_surface_outdoors_unexplored // rivers spawn here
{
    // tg: code/game/area/areas/mining.dm:265
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        if (HAS_TRAIT(SSstation, STATION_TRAIT_FORESTED))
        {
            map_generator = typeof(datum_map_generator_cave_generator_icemoon_surface_forested);
            area_flags_mapping = Dm.num(Dm.bitor(area_flags_mapping, MOB_SPAWN_ALLOWED)); //flip this on, the generator has already disabled dangerous fauna
        }
    }
}
