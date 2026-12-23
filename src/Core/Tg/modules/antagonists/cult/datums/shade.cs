// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/cult/datums/shade.dm and constructs.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_cult_datums_shade;

namespace Anomaly.Core.Tg;

// The whole files: the cult's shade and the cult's construct. The var blocks are generated.

// tg: code/modules/antagonists/cult/datums/shade.dm:1
public partial class datum_antagonist_cult_shade : datum_antagonist_cult
{
    // tg: code/modules/antagonists/cult/datums/shade.dm:12
    public override object check_invoke_validity()
    {
        if (release_time == null)
        {
            to_chat(owner.current, span_alert(I18n.T(Tx.you_cannot_invoke_runes_from_inside_of)));
            return FALSE;
        }

        if (Dm.num(release_time) + Dm.num(invoke_delay) > world.time)
        {
            to_chat(owner.current, span_alert(I18n.T(Tx.you_havent_gathered_enough_power_to_invo)));
            return FALSE;
        }
        return TRUE;
    }
}

// tg: code/modules/antagonists/cult/datums/constructs.dm:1
public partial class datum_antagonist_cult_construct : datum_antagonist_cult
{
}
