// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/actions/bloodworm_info.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the alert that shows a blood worm its health and the blood it has consumed when hovered. The var block is generated.

// tg: code/modules/antagonists/blood_worm/actions/bloodworm_info.dm:2
public partial class atom_movable_screen_alert_bloodworm_info : atom_movable_screen_alert
{
    // tg: code/modules/antagonists/blood_worm/actions/bloodworm_info.dm:15
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Dm.append(underlays, mutable_appearance(Dm.resource("icons/mob/actions/backgrounds.dmi"), "bg_demon", layer: layer, offset_spokesman: this, plane: plane));
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/actions/bloodworm_info.dm:19
    public override object Destroy(float? force = null)
    {
        worm_owner = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/blood_worm/actions/bloodworm_info.dm:23
    public override async DmTask MouseEntered(object location = null, object control = null, object @params = null)
    {
        name = Dm.text("[]", worm_owner.get_info_title());
        desc = Dm.text("[]", worm_owner.get_info_desc());
        await base.MouseEntered(location, control, @params);
    }
}
