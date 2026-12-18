// Translated from tgstation (snapshot 1d99bd7f): code/datums/status_effects/debuffs/terrified.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the terror a nightmare's Terrorize puts on its victim (a fearful component whose darkness source builds terror three
// times as fast, and which another cast stacks on), with its alert. The var blocks are generated.

// tg: code/datums/status_effects/debuffs/terrified.dm:6
public partial class datum_status_effect_terrified : datum_status_effect
{
    /// How much terror is applied upon first cast of Terrify
    private const float TERROR_INITIAL_AMOUNT = 100;
    /// Amount of terror caused by subsequent casting of the Terrify spell.
    private const float STACK_TERROR_AMOUNT = 135;

    // tg: code/datums/status_effects/debuffs/terrified.dm:12
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        to_chat(owner, span_alert(I18n.T("The darkness closes in around you, shadows dance around the corners of your vision... It feels like something is watching you!")));
        await owner.emote("scream");
        await owner.AddComponentFrom("terrified", typeof(datum_component_fearful), Dm.list(typeof(datum_terror_handler_simple_source_nyctophobia_terrified)), TERROR_INITIAL_AMOUNT);
        return TRUE;
    }

    // tg: code/datums/status_effects/debuffs/terrified.dm:18
    public override async DmTask<object> on_remove()
    {
        await DmTask.CompletedTask;
        owner.RemoveComponentSource("terrified", typeof(datum_component_fearful));
        return null;
    }

    // tg: code/datums/status_effects/debuffs/terrified.dm:21
    public override async DmTask refresh(object effect = null, params object[] __extra)
    {
        // Jank way of adding terror to the existing component
        await owner.AddComponentFrom("terrified", typeof(datum_component_fearful), null, STACK_TERROR_AMOUNT);
    }
}
