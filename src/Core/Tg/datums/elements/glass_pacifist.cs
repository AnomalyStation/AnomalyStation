// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/glass_pacifist.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_elements_glass_pacifist;

namespace Anomaly.Core.Tg;

// The whole file: a voidwalker nuzzles windows instead of hitting them.

/// Prevents the living from attacking windows
// tg: code/datums/elements/glass_pacifist.dm:2
public partial class datum_element_glass_pacifist : datum_element
{
    // tg: code/datums/elements/glass_pacifist.dm:4
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);

        if (!isliving(target))
            return ELEMENT_INCOMPATIBLE;

        RegisterSignals(target, Dm.list(COMSIG_LIVING_ATTACK_ATOM, COMSIG_LIVING_UNARMED_ATTACK), nameof(check_if_glass));
        return dot;
    }

    // tg: code/datums/elements/glass_pacifist.dm:12
    [SignalHandler]
    public virtual object check_if_glass(mob_living owner = null, atom hit = null, params object[] __extra)
    {
        if (istype(hit, typeof(obj_structure_window)))
        {
            owner.visible_message(span_notice(I18n.T(Tx.nuzzles, owner, hit)));
            Dm.@new<obj_effect_temp_visual_heart>(hit.loc);
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }
        return null;
    }
}
