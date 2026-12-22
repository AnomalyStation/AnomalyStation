// Translated from tgstation (snapshot 1d99bd7f): code/game/turfs/open/basalt.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/game/turfs/open/basalt.dm:2
public partial class turf_open_misc_basalt : turf_open_misc
{
    // tg: code/game/turfs/open/basalt.dm:9
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_diggable), typeof(obj_item_stack_ore_glass_basalt), 2));
        if (prob(15))
        {
            icon_state = Dm.text("basalt[]", rand(0, 12));
            switch (Dm.str(icon_state))
            {
                case "basalt1" or "basalt2" or "basalt3":
                    Waiting.NoSleep(set_light(BASALT_LIGHT_RANGE_BRIGHT, BASALT_LIGHT_POWER, LIGHT_COLOR_LAVA));
                    break;
                case "basalt5" or "basalt9":
                    Waiting.NoSleep(set_light(BASALT_LIGHT_RANGE_DIM, BASALT_LIGHT_POWER, LIGHT_COLOR_LAVA));
                    break;
            }
        }
        return dot;
    }
}
