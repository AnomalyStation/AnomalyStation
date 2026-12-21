// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/rust_effect.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Small visual effect imparted onto rusted things by rust heretics.
// tg: code/modules/antagonists/heretic/rust_effect.dm:3
public partial class obj_effect_glowing_rune : obj_effect
{
    // tg: code/modules/antagonists/heretic/rust_effect.dm:11
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        pixel_y = rand(-6, 6);
        pixel_x = rand(-6, 6);
        icon_state = Dm.text("small_rune_[]", rand(1, 12));
        update_appearance();
        ADD_TRAIT(this, TRAIT_MOPABLE, INNATE_TRAIT);
        return dot;
    }
}
