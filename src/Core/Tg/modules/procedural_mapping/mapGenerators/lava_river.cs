// Translated from tgstation (snapshot 1d99bd7f): code/modules/procedural_mapping/mapGenerators/lava_river.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/procedural_mapping/mapGenerators/lava_river.dm:3
public partial class datum_map_generator_lavaland : datum_map_generator
{
    // tg: code/modules/procedural_mapping/mapGenerators/lava_river.dm:11
    public override object defineRegion(turf Start = null, turf End = null, object replace = null)
    {
        start_z = Start.z;
        min_x = MathF.Min(Start.x, End.x);
        min_y = MathF.Min(Start.y, End.y);
        max_x = MathF.Max(Start.x, End.x);
        max_y = MathF.Max(Start.y, End.y);
        base.defineRegion(Start, End, replace ?? 0);
        return null;
    }
}

// tg: code/modules/procedural_mapping/mapGenerators/lava_river.dm:20
public partial class datum_map_generator_module_river : datum_map_generator_module
{
    // tg: code/modules/procedural_mapping/mapGenerators/lava_river.dm:23
    public override async DmTask generate()
    {
        if (mother is not datum_map_generator_lavaland L)
            return;
        await spawn_rivers(L.start_z, river_nodes, river_type, typeof(area_lavaland_surface_outdoors_unexplored), min_x: L.min_x, min_y: L.min_y, max_x: L.max_x, max_y: L.max_y);
    }
}
