// Translated from tgstation (snapshot 1d99bd7f): code/modules/events/wizard/madness.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/events/wizard/madness.dm:14
public partial class datum_round_event_wizard_madness : datum_round_event_wizard
{
    // tg: code/modules/events/wizard/madness.dm:13
    public override async DmTask<object> start()
    {
        if (!Dm.truthy(horrifying_truth))
            horrifying_truth = pick(strings(REDPILL_FILE, "redpill_questions"));
        await Dm.Call(null, "/proc/curse_of_madness", null, horrifying_truth);
        return null;
    }
}

// tg: code/modules/events/wizard/madness.dm:19
public partial class datum_event_admin_setup_text_input_madness : datum_event_admin_setup_text_input
{
    // tg: code/modules/events/wizard/madness.dm:22
    public override object get_text_suggestion()
    {
        return pick(strings(REDPILL_FILE, "redpill_questions"));
    }

    // tg: code/modules/events/wizard/madness.dm:25
    public override object apply_to_event(datum_round_event @event = null)
    {
        ((datum_round_event_wizard_madness)@event).horrifying_truth = chosen;
        return null;
    }
}
