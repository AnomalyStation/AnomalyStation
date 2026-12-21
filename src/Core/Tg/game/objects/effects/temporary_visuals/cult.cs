// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/effects/temporary_visuals/cult.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/game/objects/effects/temporary_visuals/cult.dm:61 (visuals for runes being magically created)
public partial class obj_effect_temp_visual_cult_rune_spawn : obj_effect_temp_visual_cult
{
    // tg: code/game/objects/effects/temporary_visuals/cult.dm:67
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object set_duration = __extra.Length > 0 ? __extra[0] : null;
        object set_color = __extra.Length > 1 ? __extra[1] : null;
        if (set_duration is float or int or double)
            duration = Dm.num(set_duration);
        if (Dm.truthy(set_color))
            Waiting.NoSleep(add_atom_colour(set_color, FIXED_COLOUR_PRIORITY));
        object dot = base.Initialize(mapload, __extra);
        object oldtransform = transform;
        transform = Dm.mul(Dm.matrix(), 2);
        matrix M = transform as matrix;
        M.Turn(turnedness);
        transform = M;
        animate(this, Dm.named("alpha", 255), Dm.named("time", duration), Dm.named("easing", BOUNCE_EASING), Dm.named("flags", ANIMATION_PARALLEL));
        animate(this, Dm.named("transform", oldtransform), Dm.named("time", duration), Dm.named("flags", ANIMATION_PARALLEL));
        return dot;
    }
}
