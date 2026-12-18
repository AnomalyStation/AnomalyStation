// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/items/tools/medical/reflex_hammer.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/game/objects/items/tools/medical/reflex_hammer.dm:1
public partial class obj_item_reflexhammer : obj_item
{
    // tg: code/game/objects/items/tools/medical/reflex_hammer.dm:15
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_kneejerk)));
        return dot;
    }

    // tg: code/game/objects/items/tools/medical/reflex_hammer.dm:19
    public override async DmTask<object> suicide_act(mob_living user = null)
    {
        user.visible_message(span_suicide(I18n.T("[] is beating []self to death with []! Unfortunately, it's not a real hammer! It looks like [] trying to commit suicide!", user, user.p_them(), this, user.p_theyre())));
        playsound(loc, Dm.resource("sound/items/gavel.ogg"), 50, TRUE, -1);
        return Dm.bitor(STAMINALOSS, SHAME);
    }
}
