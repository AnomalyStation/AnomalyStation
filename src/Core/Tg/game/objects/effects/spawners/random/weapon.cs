// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/effects/spawners/random/weapon.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// PARTIAL: only /obj/effect/spawner/random/weapon/full_gun translated (the file's other spawners are vars only)

// tg: code/game/objects/effects/spawners/random/weapon.dm:5
public partial class obj_effect_spawner_random_weapon_full_gun : obj_effect_spawner_random_weapon
{
    // tg: code/game/objects/effects/spawners/random/weapon.dm:7
    public override async DmTask<object> make_item(object spawn_loc = null, object type_path_to_make = null)
    {
        obj_item_gun spawned_gun = await Dm.new_async((Type)type_path_to_make, spawn_loc) as obj_item_gun;
        await spawned_gun.unlock();
        return spawned_gun;
    }
}
