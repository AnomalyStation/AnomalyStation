// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/reroll_targets.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_knowledge_sacrifice_knowledge_reroll_targets;

namespace Anomaly.Core.Tg;

/*!
 * Contains the reroll targets knowledge perk
 */

// tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/reroll_targets.dm:6
public partial class datum_heretic_knowledge_reroll_targets : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/reroll_targets.dm:21
    public override DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        var heretic_datum = GET_HERETIC(user);
        // Check first if they have a Living Heart. If it's missing, we should
        // throw a fail to show the heretic that there's no point in rerolling
        // if you don't have a heart to track the targets in the first place.
        if (!Dm.eq(heretic_datum.has_living_heart(), HERETIC_HAS_LIVING_HEART))
        {
            loc.balloon_alert(user, I18n.T(Tx.ritual_failed_no_living_heart));
            return DmTask<object>.FromResult(FALSE);
        }

        return DmTask<object>.FromResult(TRUE);
    }

    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/reroll_targets.dm:32
    public override DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        var heretic_datum = GET_HERETIC(user);
        foreach (mob_living_carbon_human target in Dm.each_cast<mob_living_carbon_human>(heretic_datum.sac_targets))
            heretic_datum.remove_sacrifice_target(target);

        var target_finder = heretic_datum.get_knowledge(typeof(datum_heretic_knowledge_hunt_and_sacrifice)) as datum_heretic_knowledge_hunt_and_sacrifice;
        if (target_finder == null)
            throw Dm.CRASH("Heretic datum didn't have a hunt_and_sacrifice knowledge learned, what?", "code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/reroll_targets.dm", 39);

        if (!Dm.truthy(target_finder.obtain_targets(user, heretic_datum: heretic_datum)))
        {
            loc.balloon_alert(user, I18n.T(Tx.ritual_failed_no_targets_found));
            return DmTask<object>.FromResult(FALSE);
        }

        return DmTask<object>.FromResult(TRUE);
    }
}
