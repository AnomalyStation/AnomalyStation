// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// Tier 3 knowledge: summons. The four summon knowledges (Rusted Ritual, Maid in the Mirror, Ashen Ritual, Scorching Shark) are
// data only and live from the generated block (their mobs come with their paths); this file holds the ones with procs.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:184
public partial class datum_heretic_knowledge_mad_mask : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:203
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.recipe_snowflake_check(user, atoms, selected_atoms, loc);
        foreach (obj_item_flashlight_flare_candle candle in Dm.each<obj_item_flashlight_flare_candle>(atoms))
        {
            if (!Dm.truthy(candle.light_on))
                Dm.remove(atoms, candle);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_three.dm:209
    public override async DmTask prepare_atom_for_ritual_test(atom what = null)
    {
        await base.prepare_atom_for_ritual_test(what);
        if (what is obj_item_flashlight_flare_candle)
            await what.set_light_on(TRUE);
    }
}
