// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/ash_jaunt.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/ash_jaunt.dm:2
public partial class datum_action_cooldown_spell_jaunt_ethereal_jaunt_ash : datum_action_cooldown_spell_jaunt_ethereal_jaunt
{
    // The ash jaunt makes no steam: its effects are the ash shift flicks.
    // tg: code/modules/antagonists/heretic/magic/ash_jaunt.dm:24
    public override DmTask do_steam_effects(turf loc = null) => DmTask.CompletedTask;
}
