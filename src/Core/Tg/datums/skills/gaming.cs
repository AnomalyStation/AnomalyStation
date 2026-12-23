// Translated from tgstation (snapshot 1d99bd7f): code/datums/skills/gaming.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_skills_gaming;

namespace Anomaly.Core.Tg;

// Gaps SL1 (D333): the whole file. The var block is generated (D111).

// tg: code/datums/skills/gaming.dm:1
public partial class datum_skill_gaming : datum_skill
{
    // tg: code/datums/skills/gaming.dm:9
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        levelUpMessages[1] = span_nicegreen(I18n.T(Tx.im_starting_to_get_a_hang_of));
        levelUpMessages[4] = span_nicegreen(I18n.T(Tx.im_starting_to_pick_up_the_meta));
        levelUpMessages[6] = span_nicegreen(I18n.T(Tx.through_incredible_determination_and_eff, name));
    }
}
