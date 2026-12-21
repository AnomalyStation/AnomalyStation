// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knife_effect.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The floating knife that orbits a blade heretic and the knife that robes of the Shattered Panoply throw. The haunted variant is
// data only.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// "Floating ghost blade" effect for blade heretics
// tg: code/modules/antagonists/heretic/knife_effect.dm:2
public partial class obj_effect_floating_blade : obj_effect
{
    // tg: code/modules/antagonists/heretic/knife_effect.dm:10
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_movetype_handler)));
        ADD_TRAIT(this, TRAIT_MOVE_FLYING, INNATE_TRAIT);
        add_filter("dio_knife", 2, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", glow_color), Dm.kv("size", 1)));
        return dot;
    }
}
