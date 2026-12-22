// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/crafting/furniture.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the desk lamp takes only a plain flashlight; the other furniture recipes are vars alone, which are generated.

// tg: code/datums/components/crafting/furniture.dm:97
public partial class datum_crafting_recipe_lamp : datum_crafting_recipe
{
    // tg: code/datums/components/crafting/furniture.dm:97
    [DmParams()]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        LAZYADD(ref blacklist, subtypesof(typeof(obj_item_flashlight)));
    }
}
