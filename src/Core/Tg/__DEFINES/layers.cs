// Translated from tgstation (snapshot 1d99bd7f): code/__DEFINES/layers.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Core.Tg;

// PARTIAL: only TOPDOWN_TO_EMISSIVE_LAYER translated (the emissive helpers, __HELPERS/lighting.dm); the file's plain
// #defines are generated (Defines).

public static partial class GlobalProcs
{
    // Maps a topdown layer to the emissive layer range of the floor, so a floor's emissive draws at a sane layer
    // tg: code/__DEFINES/layers.dm:171  #define TOPDOWN_TO_EMISSIVE_LAYER(layer) LERP(FLOOR_EMISSIVE_START_LAYER, FLOOR_EMISSIVE_END_LAYER, (layer - (TOPDOWN_LAYER + 1)) / TOPDOWN_LAYER_COUNT)
    public static float TOPDOWN_TO_EMISSIVE_LAYER(float layer)
        => LERP(FLOOR_EMISSIVE_START_LAYER, FLOOR_EMISSIVE_END_LAYER, (layer - (TOPDOWN_LAYER + 1)) / TOPDOWN_LAYER_COUNT);
}
