// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/effects/effects.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// SKELETON: holds the [DmPath] of a type that the wave-4 var blocks and signatures name (rules 2.3: the earliest .dme file that declares it), written by the W4.0 contracts; only the type is declared, and the file is translated with its module.
// attackby (:13): an item used on an effect sends the item's COMSIG_ITEM_ATTACK_EFFECT, then the plain obj hit, which an effect's
// NONE obj_flags ends. M4b slice 1 (the air that moves): /obj/effect/experience_pressure_difference (:36), so the space wind leaves effects
// where they are. M4b slice 3 (fire): /obj/effect/fire_act (:24), so fire leaves effects alone. M5x slice 1 (explosions):
// /obj/effect/ex_act (:39), so a blast leaves effects alone. The MetaStation leftovers: attack_hulk (:33), a hulk does not punch effects.
// take_damage (:21), so a thrown thing or a shot that hits an effect leaves it alone.

// tg: code/game/objects/effects/effects.dm:4
[DmPath("/obj/effect")]
public partial class obj_effect : obj
{
    // tg: code/game/objects/effects/effects.dm:13
    public override async DmTask<object> attackby(obj_item attacking_item = null, mob user = null, DmList modifiers = null, DmList attack_modifiers = null)
    {
        if (Dm.truthy(Dm.bitand(!Dm.truthy(attacking_item._listen_lookup?[COMSIG_ITEM_ATTACK_EFFECT]) ? (object)NONE : attacking_item._SendSignal(COMSIG_ITEM_ATTACK_EFFECT, Dm.list(attacking_item, this, user, modifiers, attack_modifiers)), COMPONENT_NO_AFTERATTACK)))
            return TRUE;
        return await base.attackby(attacking_item, user, modifiers, attack_modifiers);
    }

    // tg: code/game/objects/effects/effects.dm:21
    public override async DmTask<object> take_damage(object damage_amount = null, string damage_type = null, object damage_flag = null, float? sound_effect = null, object attack_dir = null, float? armour_penetration = null)
    {
        return null;
    }

    // tg: code/game/objects/effects/effects.dm:30
    [DmParams("B")]
    public override async DmTask<object> blob_act(obj_structure_blob attacking_blob = null)
    {
        return null;
    }

    // tg: code/game/objects/effects/effects.dm:24
    public override async DmTask<object> fire_act(object exposed_temperature = null, object exposed_volume = null)
    {
        return null;
    }

    // tg: code/game/objects/effects/effects.dm:27
    public override async DmTask<object> acid_act(object acidpwr = null, object acid_volume = null, params object[] __extra)
    {
        return FALSE;
    }

    // tg: code/game/objects/effects/effects.dm:33
    public override async DmTask<object> attack_hulk(mob_living_carbon_human user = null, params object[] __extra)
    {
        return FALSE;
    }

    // tg: code/game/objects/effects/effects.dm:39
    public override object ex_act(object severity = null, object target = null, params object[] __extra)
    {
        return FALSE;
    }

    // tg: code/game/objects/effects/effects.dm:36
    public override void experience_pressure_difference(object pressure_difference = null, object direction = null, float? pressure_resistance_prob_delta = null)
    {
        return;
    }
}

// tg: code/game/objects/effects/effects.dm:46
[DmPath("/obj/effect/abstract")]
public partial class obj_effect_abstract : obj_effect
{
}

// tg: code/game/objects/effects/effects.dm:42 (interleaved types, rules 1.9; M5x slice 5)
public partial class obj_effect : obj
{
    // tg: code/game/objects/effects/effects.dm:42
    public override async DmTask<object> singularity_act()
    {
        qdel(this);
        return null;
    }
}

// tg: code/game/objects/effects/effects.dm:49 (M5x slice 5)
public partial class obj_effect_abstract : obj_effect
{
    // tg: code/game/objects/effects/effects.dm:49
    public override async DmTask<object> singularity_pull(atom singularity = null, object current_size = null)
    {
        return null;
    }

    // tg: code/game/objects/effects/effects.dm:52
    public override async DmTask<object> singularity_act()
    {
        return null;
    }
}

// tg: code/game/objects/effects/effects.dm:18
public partial class obj_effect : obj
{
    // tg: code/game/objects/effects/effects.dm:18
    public override async DmTask<object> attack_generic(mob user = null, float? damage_amount = null, string damage_type = null, object damage_flag = null, float? sound_effect = null, float? armor_penetration = null)
    {
        return null;
    }
}

// tg: code/game/objects/effects/effects.dm:55
public partial class obj_effect_abstract : obj_effect
{
    // tg: code/game/objects/effects/effects.dm:55
    public override object has_gravity(turf gravity_turf = null) => FALSE;
}
