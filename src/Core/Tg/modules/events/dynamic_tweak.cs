// Translated from tgstation (snapshot 1d99bd7f): code/modules/events/dynamic_tweak.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: a hidden event that gives Dynamic one or two more midrounds or latejoins to spawn. The var blocks are generated.

// Simple hidden event that adds a few more latejoins and midrounds to the round
// Keeps Greenshifts on their toes and prevents metagaming
// tg: code/modules/events/dynamic_tweak.dm:3
public partial class datum_round_event_control_dynamic_tweak : datum_round_event_control
{
    // tg: code/modules/events/dynamic_tweak.dm:13
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        if (max_occurrences > 0)
            max_occurrences += rand(-1, 1);
    }

    // tg: code/modules/events/dynamic_tweak.dm:18
    public override object can_spawn_event(object players_amt = null, float? allow_magic = null)
        => Dm.truthy(base.can_spawn_event(players_amt, allow_magic)) && Dm.truthy(SSdynamic.antag_events_enabled)
            && !datum_controller_subsystem_shuttle.EMERGENCY_PAST_POINT_OF_NO_RETURN() ? TRUE : FALSE;
}

// tg: code/modules/events/dynamic_tweak.dm:22
public partial class datum_round_event_dynamic_tweak : datum_round_event
{
    // tg: code/modules/events/dynamic_tweak.dm:27
    public override async DmTask<object> start()
    {
        var new_lights = rand(0, 1);
        var new_heavies = rand(1 - new_lights, 1); // guarantee a heavy if no new light
        var new_latejoins = rand(1 - new_heavies, 1); // guarantee a latejoin if no new heavy

        Dm.append_at(SSdynamic.rulesets_to_spawn, LIGHT_MIDROUND, new_lights);
        Dm.append_at(SSdynamic.rulesets_to_spawn, HEAVY_MIDROUND, new_heavies);
        Dm.append_at(SSdynamic.rulesets_to_spawn, LATEJOIN, new_latejoins);

        message_admins(Dm.text("Event: Dynamic Tweak added [] latejoin\\s, [] light midround\\s and [] heavy midround\\s.", new_latejoins, new_lights, new_heavies));
        return null;
    }
}
