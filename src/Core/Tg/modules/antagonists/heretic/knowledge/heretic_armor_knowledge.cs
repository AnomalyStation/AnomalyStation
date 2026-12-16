// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/heretic_armor_knowledge.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The Armorer's Ritual, the abstract root of each path's armour knowledge: its ritual makes the robes, fires the passive's
// first upgrade and grants the knowledge ritual.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/knowledge/heretic_armor_knowledge.dm:1
public partial class datum_heretic_knowledge_armor : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/heretic_armor_knowledge.dm:21
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.on_finished_recipe(user, selected_atoms, loc);
        var heretic_datum = GET_HERETIC(user);
        if (heretic_datum == null)
            return dot;
        heretic_datum.SEND_SIGNAL(COMSIG_HERETIC_PASSIVE_UPGRADE_FIRST, Dm.list(heretic_datum));
        await heretic_datum.gain_knowledge(typeof(datum_heretic_knowledge_knowledge_ritual));
        return dot;
    }
}
