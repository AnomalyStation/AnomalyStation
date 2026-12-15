// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob_spawn/corpses/species_corpses.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The var blocks are generated.

//corpses that only differentiate themselves by representing a species

// tg: code/modules/mob_spawn/corpses/species_corpses.dm:9
public partial class obj_effect_mob_spawn_corpse_human_skeleton_cerulean : obj_effect_mob_spawn_corpse_human_skeleton
{
    // tg: code/modules/mob_spawn/corpses/species_corpses.dm:12
    [DmParams("spawned", "mob_possessor", "apply_prefs")]
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        var spawned = (mob_living_carbon_human)spawned_mob;
        var species = (datum_species)spawned.dna.species;
        foreach (object zone in Dm.each(GLOB.leg_zones))
            species.bodypart_overrides.Remove(zone);
        spawned.dna.features[FEATURE_TAIL_FISH_COLOR] = "#fee5ca";
        spawned.dna.features[FEATURE_FRILLS] = Dm.initial(typeof(datum_sprite_accessory_frills_aquatic), (datum_sprite_accessory p) => p.name);
        species.mutant_organs[typeof(obj_item_organ_tail_fish_cerulean_skeletal)] = Dm.initial(typeof(datum_sprite_accessory_tails_fish_cerulean_skeleton), (datum_sprite_accessory p) => p.name);
        species.mutant_organs[typeof(obj_item_organ_frills)] = Dm.initial(typeof(datum_sprite_accessory_frills_aquatic), (datum_sprite_accessory p) => p.name);
        Waiting.NoSleep(species.regenerate_organs(spawned, excluded_zones: GLOB.arm_zones));
    }
}

// tg: code/modules/mob_spawn/corpses/species_corpses.dm:22
public partial class obj_effect_mob_spawn_corpse_human_cerulean : obj_effect_mob_spawn_corpse_human
{
    // tg: code/modules/mob_spawn/corpses/species_corpses.dm:25
    [DmParams("spawned", "mob_possessor", "apply_prefs")]
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        var spawned = (mob_living_carbon_human)spawned_mob;
        var species = (datum_species)spawned.dna.species;
        spawned.dna.features[FEATURE_FRILLS] = Dm.initial(typeof(datum_sprite_accessory_frills_aquatic), (datum_sprite_accessory p) => p.name);
        species.mutant_organs[typeof(obj_item_organ_frills)] = Dm.initial(typeof(datum_sprite_accessory_frills_aquatic), (datum_sprite_accessory p) => p.name);
        var fish = Dm.@new<obj_item_organ_lungs_fish>();
        Waiting.NoSleep(fish.Insert(spawned, special: TRUE, movement_flags: DELETE_IF_REPLACED));
        Waiting.NoSleep(species.regenerate_organs(spawned, excluded_zones: GLOB.arm_zones));
    }
}
