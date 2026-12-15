// Translated from tgstation (snapshot 1d99bd7f): code/modules/deathmatch/deathmatch_loadouts.dm (the base loadout's pre_equip)
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The deathmatch loadouts are also the escape shuttle's nuclear operative's outfit (shuttle_events/humans.dm).
// tg: code/modules/deathmatch/deathmatch_loadouts.dm:1
public partial class datum_outfit_deathmatch_loadout
{
    // tg: code/modules/deathmatch/deathmatch_loadouts.dm:15
    public override async DmTask pre_equip(mob_living_carbon_human user = null, float? visuals_only = null)
    {
        visuals_only ??= FALSE;
        await base.pre_equip(user, visuals_only);
        if (isdummy(user))
            return;

        if (species_override != null)
            user.set_species(species_override);
        await ((datum_species)user.dna.species).give_important_for_life(user); //i think its worth it to let plasmemes play DM at the cost of outfits

        foreach (Type act in Dm.each<Type>(spells_to_add))
        {
            var new_ability = (datum_action)Dm.@new(act, user);
            if (new_ability is datum_action_cooldown_spell new_spell)
                new_spell.spell_requirements = NONE;
            await new_ability.Grant(user);
        }

        foreach (object mutation in Dm.each(mutations_to_add))
            await user.dna.add_mutation(mutation, MUTATION_SOURCE_GHOST_ROLE);
    }
}
