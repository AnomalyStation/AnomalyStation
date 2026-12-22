// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/effects/decals/turfdecal/tilecoloring.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// PARTIAL: only the date-specific tiles' Initialize translated (the rest of the file is vars only)

/// Date-specific tiles
// tg: code/game/objects/effects/decals/turfdecal/tilecoloring.dm:142
public partial class obj_effect_turf_decal_tile_holiday : obj_effect_turf_decal_tile
{
    // tg: code/game/objects/effects/decals/turfdecal/tilecoloring.dm:145
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        color = request_decoration_colors(this, pattern, skip_station_trait: TRUE);
        alpha = DECAL_ALPHA;
        return base.Initialize(mapload, __extra);
    }
}
