// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/temporary_glass_shatter.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_components_temporary_glass_shatter;

namespace Anomaly.Core.Tg;

// The whole file: the void eater's touch that shatters a window or a grille for a few seconds (not a shocked one).

/// Component to make an item temporarily break glass
// tg: code/datums/components/temporary_glass_shatter.dm:1
public partial class datum_component_temporary_glass_shatterer : datum_component
{
    // tg: code/datums/components/temporary_glass_shatter.dm:2
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        object dot = await base.Initialize(__extra);

        if (!isitem(parent))
            return COMPONENT_INCOMPATIBLE;

        RegisterSignal(parent, COMSIG_ITEM_INTERACTING_WITH_ATOM, nameof(on_tap));
        return dot;
    }

    // tg: code/datums/components/temporary_glass_shatter.dm:10
    [SignalHandler]
    public virtual object on_tap(obj_item parent = null, mob tapper = null, atom target = null, params object[] __extra)
    {
        if (istype(target, typeof(obj_structure_window)))
        {
            var grille = Dm.locate_type(typeof(obj_structure_grille), get_turf(target)) as obj_structure_grille;
            if (grille != null && Dm.truthy(grille.is_shocked()))
            {
                target.balloon_alert(tapper, I18n.T(Tx.is_shocked));
                return COMPONENT_CANCEL_ATTACK_CHAIN;
            }

            var window = (obj_structure_window)target;
            window.temporary_shatter();
        }
        else if (istype(target, typeof(obj_structure_grille)))
        {
            var grille = (obj_structure_grille)target;
            if (Dm.truthy(grille.is_shocked()))
            {
                target.balloon_alert(tapper, I18n.T(Tx.is_shocked));
                return COMPONENT_CANCEL_ATTACK_CHAIN;
            }

            grille.temporary_shatter();
        }
        else
            return null;
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }
}
