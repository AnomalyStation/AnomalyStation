// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/expand_sight.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Action for Raw Prophets that boosts up or shrinks down their sight range.
// tg: code/modules/antagonists/heretic/magic/expand_sight.dm:3
public partial class datum_action_innate_expand_sight : datum_action_innate
{
    // tg: code/modules/antagonists/heretic/magic/expand_sight.dm:14
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        feedback ??= FALSE;
        return Dm.truthy(await base.IsAvailable(feedback)) && last_toggle <= world.time; // COOLDOWN_FINISHED(src, last_toggle)
    }

    // tg: code/modules/antagonists/heretic/magic/expand_sight.dm:17
    public override async DmTask<object> Activate()
    {
        active = TRUE;
        ViewZoom.SetViewSize(owner as mob, boost_to); // owner.client?.view_size.setTo(boost_to)
        playsound(owner, SFX_HALLUCINATION_I_SEE_YOU, 50, TRUE, ignore_walls: FALSE);
        last_toggle = world.time + 8 * SECONDS; // COOLDOWN_START(src, last_toggle, 8 SECONDS)
        return null;
    }

    // tg: code/modules/antagonists/heretic/magic/expand_sight.dm:23
    public override async DmTask<object> Deactivate()
    {
        active = FALSE;
        ViewZoom.ResetViewSize(owner as mob); // owner.client?.view_size.resetToDefault()
        last_toggle = world.time + 4 * SECONDS; // COOLDOWN_START(src, last_toggle, 4 SECONDS)
        return null;
    }
}
