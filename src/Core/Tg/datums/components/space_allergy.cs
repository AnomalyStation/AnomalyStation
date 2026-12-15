// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/space_allergy.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the crushing gravity status on a planet, for the voidwalker and its voided victims. The var block is generated.

/// Slowly kills the affected when they're on a planet.
// tg: code/datums/components/space_allergy.dm:2
public partial class datum_component_planet_allergy : datum_component
{
    // tg: code/datums/components/space_allergy.dm:6
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        if (!isliving(parent))
            return COMPONENT_INCOMPATIBLE;

        RegisterSignal(parent, COMSIG_ENTER_AREA, nameof(entered_area));
        entered_area(parent as mob_living, get_area(parent as atom) as area);
        return null;
    }

    // tg: code/datums/components/space_allergy.dm:13
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref allergy);
        return base.Destroy(force);
    }

    // tg: code/datums/components/space_allergy.dm:17
    [SignalHandler]
    public virtual void entered_area(mob_living parent = null, area new_area = null)
    {
        if (Dm.truthy(is_on_a_planet(parent)) && Dm.truthy(parent.has_gravity()))
        {
            object status_effect = Waiting.NoSleep(parent.apply_status_effect(typeof(datum_status_effect_planet_allergy))); //your gamer body cant stand real gravity < Soul
            if (Dm.truthy(status_effect))
                allergy = status_effect as datum_status_effect_planet_allergy;
        }
        else
            QDEL_NULL(ref allergy);
    }
}
