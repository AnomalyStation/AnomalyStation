// Translated from tgstation (snapshot 1d99bd7f): code/modules/events/wizard/ghost.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_events_wizard_ghost;

namespace Anomaly.Core.Tg;

// tg: code/modules/events/wizard/ghost.dm:11
public partial class datum_round_event_wizard_ghost : datum_round_event_wizard
{
    // tg: code/modules/events/wizard/ghost.dm:11
    public override async DmTask<object> start()
    {
        set_observer_default_invisibility(0, span_warning(I18n.T(Tx.you_suddenly_feel_extremely_obvious)));
        return null;
    }
}

// tg: code/modules/events/wizard/ghost.dm:26
public partial class datum_round_event_wizard_possession : datum_round_event_wizard
{
    // tg: code/modules/events/wizard/ghost.dm:26
    public override async DmTask<object> start()
    {
        foreach (var ghost_player in Dm.each<mob_dead_observer>(GLOB.player_list))
        {
            ghost_player.fun_verbs = TRUE;
            to_chat(ghost_player, span_hypnophrase(I18n.T(Tx.you_suddenly_feel_a_welling_of_new)));
        }
        return null;
    }
}
