// Translated from tgstation (snapshot 1d99bd7f): code/modules/mapfluff/ruins/icemoonruin_code/library.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// PARTIAL: only the library's keycard door translated (the rest of the file is vars only)

// tg: code/modules/mapfluff/ruins/icemoonruin_code/library.dm:2
public partial class obj_machinery_door_puzzle_keycard_library : obj_machinery_door_puzzle_keycard
{
    // tg: code/modules/mapfluff/ruins/icemoonruin_code/library.dm:8
    public override object animation_length(object animation = null)
    {
        return Dm.eq(animation, DOOR_OPENING_ANIMATION) ? 1.2f * SECONDS : null;
    }

    // tg: code/modules/mapfluff/ruins/icemoonruin_code/library.dm:13
    public override object animation_segment_delay(object animation = null)
    {
        if (Dm.eq(animation, DOOR_OPENING_PASSABLE))
            return 1.0f * SECONDS;
        if (Dm.eq(animation, DOOR_OPENING_FINISHED))
            return 1.2f * SECONDS;
        return null;
    }
}
