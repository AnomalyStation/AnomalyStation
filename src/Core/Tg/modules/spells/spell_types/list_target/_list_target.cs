// Translated from tgstation (snapshot 1d99bd7f): code/modules/spells/spell_types/list_target/_list_target.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_spells_spell_types_list_target__list_target;

namespace Anomaly.Core.Tg;

// The whole file. The var block is generated (D111).

/// A spell that asks its caster to pick a target from a list of nearby living mobs, then casts on the chosen one.
// tg: code/modules/spells/spell_types/list_target/_list_target.dm:10
public partial class datum_action_cooldown_spell_list_target : datum_action_cooldown_spell
{
    // tg: code/modules/spells/spell_types/list_target/_list_target.dm:16
    public override async DmTask<object> PreActivate(atom caster = null)
    {
        DmList list_targets = get_list_targets(caster, target_radius);
        if (Dm.length(list_targets) == 0)
        {
            caster.balloon_alert(caster as mob, I18n.T(Tx.no_targets_nearby));
            return FALSE;
        }

        atom chosen = await tgui_input_list(caster, choose_target_message, name, sort_names(list_targets) as DmList) as atom;
        if (QDELETED(this) || QDELETED(caster) || QDELETED(chosen) || !Dm.truthy(await can_cast_spell()))
            return FALSE;

        if (get_dist(chosen, caster) > target_radius)
        {
            caster.balloon_alert(caster as mob, I18n.T(Tx.theyre_too_far));
            return FALSE;
        }

        return await Activate(chosen);
    }

    /// Get a list of living targets in radius of the center to put in the target list.
    // tg: code/modules/spells/spell_types/list_target/_list_target.dm:35
    public virtual DmList get_list_targets(atom center = null, float target_radius = 7)
    {
        DmList things = Dm.list();
        foreach (mob_living nearby_living in Dm.each<mob_living>(view(target_radius, center)))
        {
            if (nearby_living == owner || nearby_living == center)
                continue;

            Dm.append(ref things, nearby_living);
        }

        return things;
    }
}
