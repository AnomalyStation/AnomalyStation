// Translated from tgstation (snapshot 1d99bd7f): code/modules/photography/camera/other.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_photography_camera_other;

namespace Anomaly.Core.Tg;

// PARTIAL (gaps J3, D298): the camera obscura; the detective's camera is var-only. The var blocks are generated.

// tg: code/modules/photography/camera/other.dm:2
public partial class obj_item_camera_spooky : obj_item_camera
{
    // tg: code/modules/photography/camera/other.dm:6
    public override async DmTask steal_souls(DmList victims = null)
    {
        foreach (mob_living target in Dm.each<mob_living>(victims))
        {
            if (!Dm.truthy(Dm.bitand(target.mob_biotypes, MOB_SPIRIT)))
                continue;

            // time to steal your soul
            if (target is mob_living_basic_revenant peek_a_boo)
            {
                await peek_a_boo.apply_status_effect(typeof(datum_status_effect_revenant_revealed), 2 * SECONDS); // no hiding
                await peek_a_boo.apply_status_effect(typeof(datum_status_effect_incapacitating_paralyzed_revenant), 2 * SECONDS);
            }

            target.visible_message(
                span_warning(I18n.T(Tx.violently_flinches, target)),
                span_revendanger(I18n.T(Tx.you_feel_your_essence_draining_away_from)));
            await target.apply_damage(rand(10, 15));
        }
    }
}
