// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/sitcomlaughter.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// A laugh track for the wearer's slips and pratfalls (the clown's PDA).
// tg: code/datums/components/sitcomlaughter.dm:2
public partial class datum_component_wearertargeting_sitcomlaughter : datum_component_wearertargeting
{
    // tg: code/datums/components/sitcomlaughter.dm:17
    [DmParams("post_comedy_callback", "laugh_delay")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        object dot = await base.Initialize(__extra);
        if (Dm.truthy(dot)) //If this is set something went wrong and we shouldn't init
            return dot;
        post_comedy_callback = Dm.arg<datum_callback>(__extra, 0);
        float? delay = Dm.arg<float?>(__extra, 1);
        if (delay is float d && d != 0)
            laugh_delay = d;
        return null;
    }

    // tg: code/datums/components/sitcomlaughter.dm:25
    public override object Destroy(float? force = null)
    {
        post_comedy_callback = null;
        return base.Destroy(force);
    }

    /// Play the laugh track if any of the signals related to comedy have been sent.
    // tg: code/datums/components/sitcomlaughter.dm:30
    [SignalHandler]
    public virtual void EngageInComedy(datum source = null)
    {
        if (!(laugh_cooldown <= world.time)) // COOLDOWN_FINISHED
            return;
        _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.playsound), parent, pick(comedysounds), 100, FALSE, SHORT_RANGE_SOUND_EXTRARANGE), laugh_delay, file: "code/datums/components/sitcomlaughter.dm", line: 34);
        if (post_comedy_callback != null)
            Waiting.Detach(post_comedy_callback.Invoke(source));
        laugh_cooldown = world.time + (cooldown_time ?? 0); // COOLDOWN_START
    }
}
