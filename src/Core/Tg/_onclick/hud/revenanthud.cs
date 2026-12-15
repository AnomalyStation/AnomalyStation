// Translated from tgstation (snapshot 1d99bd7f): code/_onclick/hud/revenanthud.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the revenant's HUD, the pull button and the essence display (the revenant writes its essence on it,
// _revenant.cs update_health_hud). The var block is generated (D111).

// tg: code/_onclick/hud/revenanthud.dm:1
public partial class datum_hud_revenant : datum_hud
{
    // tg: code/_onclick/hud/revenanthud.dm:4
    public override async DmTask initialize_screen_objects()
    {
        await base.initialize_screen_objects();
        await add_screen_object(typeof(atom_movable_screen_pull), HUD_MOB_PULL, HUD_GROUP_STATIC, ui_style, ui_living_pull);
        await add_screen_object(typeof(atom_movable_screen_healths_revenant), HUD_MOB_HEALTH, HUD_GROUP_INFO);
    }
}
