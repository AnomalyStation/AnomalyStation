// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/debris_bleeder.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: a hit past a threshold sheds debris (the voidwalker and its victims shed glass). The var block is generated.

/// Drop debris when taking damage
// tg: code/datums/components/debris_bleeder.dm:2
public partial class datum_component_debris_bleeder : datum_component
{
    // tg: code/datums/components/debris_bleeder.dm:13
    [DmParams("debris_to_damage", "damage_type", "sound", "sound_threshold")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        if (!isliving(parent))
            return COMPONENT_INCOMPATIBLE;

        debris_to_damage = Dm.arg(__extra, 0) as DmList;
        damage_type = Dm.arg(__extra, 1) ?? BRUTE;
        sound = Dm.arg(__extra, 2);
        sound_threshold = Dm.arg(__extra, 3) ?? 0;

        RegisterSignal(parent, COMSIG_MOB_APPLY_DAMAGE, nameof(on_apply_damage));
        return null;
    }

    // tg: code/datums/components/debris_bleeder.dm:25
    [SignalHandler]
    public virtual void on_apply_damage(mob_living liver = null, object amount = null, object damage_type = null, params object[] __extra)
    {
        if (!Dm.eq(this.damage_type, damage_type))
            return;

        foreach (object key in Dm.each(debris_to_damage))
        {
            object value = debris_to_damage[key];

            if (Dm.num(value) < Dm.num(amount))
            {
                Dm.@new(key as Type, get_turf(liver));
                if (Dm.truthy(sound) && Dm.num(sound_threshold) < Dm.num(amount))
                    playsound(liver, sound, 60);
            }
        }
    }
}
