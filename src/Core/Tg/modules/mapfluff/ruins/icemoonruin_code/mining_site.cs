// Translated from tgstation (snapshot 1d99bd7f): code/modules/mapfluff/ruins/icemoonruin_code/mining_site.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The outfits of the file are vars only.

// Gives the minesite corpses the gutted effect so that the boss ignores them
// tg: code/modules/mapfluff/ruins/icemoonruin_code/mining_site.dm:25
public partial class obj_effect_mob_spawn_corpse_human_minesite : obj_effect_mob_spawn_corpse_human
{
    // tg: code/modules/mapfluff/ruins/icemoonruin_code/mining_site.dm:30
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        Waiting.NoSleep(spawned_mob.apply_status_effect(typeof(datum_status_effect_gutted)));
    }
}
