// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/effects/spawners/random/biome_mobs.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/game/objects/effects/spawners/random/biome_mobs.dm:2
public partial class obj_effect_spawner_random_biome_mob : obj_effect_spawner_random
{
    // tg: code/game/objects/effects/spawners/random/biome_mobs.dm:10
    public override async DmTask<object> make_item(object spawn_loc = null, object type_path_to_make = null)
    {
        object mob_to_spawn = await base.make_item(spawn_loc, type_path_to_make);

        // special behavior for mobs that spawn on the escape shuttle so they don't kill each other
        if (mob_to_spawn is mob_living living && get_area(spawn_loc as atom) is area_shuttle_escape)
        {
            living.add_faction(FACTION_SHUTTLE);
            REMOVE_TRAIT(living, TRAIT_MOVE_FLYING, ELEMENT_TRAIT(typeof(datum_element_simple_flying))); // no flying out of biome containment pens
            await ((datum_ai_controller)living.ai_controller).set_ai_status(AI_STATUS_OFF); // when shuttle moves z-level they will automatically wake up
        }

        return mob_to_spawn;
    }

    // tg: code/game/objects/effects/spawners/random/biome_mobs.dm:21
    public override async DmTask<object> get_spawn_locations(object radius = null, float? ignore_groundless = null)
    {
        // escape shuttle mob spawners need to be able to spawn in water/lava for unique shuttles
        return await base.get_spawn_locations(radius, ignore_groundless: get_area(this) is area_shuttle_escape ? TRUE : FALSE);
    }
}

// tg: code/game/objects/effects/spawners/random/biome_mobs.dm:200
public partial class obj_effect_spawner_random_biome_mob_grass_shuttle_only : obj_effect_spawner_random_biome_mob_grass
{
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        loot = GLOB.mob_spawner_biome_grass ??= (DmList)loot; // the first one spawned lends its list to the rest
        return base.Initialize(mapload, __extra);
    }
}

// tg: code/game/objects/effects/spawners/random/biome_mobs.dm:205
public partial class obj_effect_spawner_random_biome_mob_fairy_shuttle_only : obj_effect_spawner_random_biome_mob_fairy
{
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        loot = GLOB.mob_spawner_biome_fairy ??= (DmList)loot; // the first one spawned lends its list to the rest
        return base.Initialize(mapload, __extra);
    }
}

// tg: code/game/objects/effects/spawners/random/biome_mobs.dm:210
public partial class obj_effect_spawner_random_biome_mob_jungle_shuttle_only : obj_effect_spawner_random_biome_mob_jungle
{
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        loot = GLOB.mob_spawner_biome_jungle ??= (DmList)loot; // the first one spawned lends its list to the rest
        return base.Initialize(mapload, __extra);
    }
}

// tg: code/game/objects/effects/spawners/random/biome_mobs.dm:215
public partial class obj_effect_spawner_random_biome_mob_snow_shuttle_only : obj_effect_spawner_random_biome_mob_snow
{
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        loot = GLOB.mob_spawner_biome_snow ??= (DmList)loot; // the first one spawned lends its list to the rest
        return base.Initialize(mapload, __extra);
    }
}

// tg: code/game/objects/effects/spawners/random/biome_mobs.dm:220
public partial class obj_effect_spawner_random_biome_mob_lavaland_shuttle_only : obj_effect_spawner_random_biome_mob_lavaland
{
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        loot = GLOB.mob_spawner_biome_lavaland ??= (DmList)loot; // the first one spawned lends its list to the rest
        return base.Initialize(mapload, __extra);
    }
}

// tg: code/game/objects/effects/spawners/random/biome_mobs.dm:225
public partial class obj_effect_spawner_random_biome_mob_beach_shuttle_only : obj_effect_spawner_random_biome_mob_beach
{
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        loot = GLOB.mob_spawner_biome_beach ??= (DmList)loot; // the first one spawned lends its list to the rest
        return base.Initialize(mapload, __extra);
    }
}

// tg: code/game/objects/effects/spawners/random/biome_mobs.dm:230
public partial class obj_effect_spawner_random_biome_mob_maint_shuttle_only : obj_effect_spawner_random_biome_mob_maint
{
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        loot = GLOB.mob_spawner_biome_maint ??= (DmList)loot; // the first one spawned lends its list to the rest
        return base.Initialize(mapload, __extra);
    }
}

// tg: code/game/objects/effects/spawners/random/biome_mobs.dm:235
public partial class obj_effect_spawner_random_biome_mob_hostile_shuttle_only : obj_effect_spawner_random_biome_mob_hostile
{
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        loot = GLOB.mob_spawner_biome_hostile ??= (DmList)loot; // the first one spawned lends its list to the rest
        return base.Initialize(mapload, __extra);
    }
}

// we need to make special escape shuttle subtypes that use global lists to avoid duplicates (the lists are filled by the
// first spawner of the kind: initial() reads no list var here)
public partial class datum_controller_global_vars
{
    // tg: code/game/objects/effects/spawners/random/biome_mobs.dm  GLOBAL_LIST_INIT(mob_spawner_biome_grass, /obj/effect/spawner/random/biome_mob/grass::loot.Copy())
    public DmList mob_spawner_biome_grass;

    // tg: code/game/objects/effects/spawners/random/biome_mobs.dm  GLOBAL_LIST_INIT(mob_spawner_biome_fairy, /obj/effect/spawner/random/biome_mob/fairy::loot.Copy())
    public DmList mob_spawner_biome_fairy;

    // tg: code/game/objects/effects/spawners/random/biome_mobs.dm  GLOBAL_LIST_INIT(mob_spawner_biome_jungle, /obj/effect/spawner/random/biome_mob/jungle::loot.Copy())
    public DmList mob_spawner_biome_jungle;

    // tg: code/game/objects/effects/spawners/random/biome_mobs.dm  GLOBAL_LIST_INIT(mob_spawner_biome_snow, /obj/effect/spawner/random/biome_mob/snow::loot.Copy())
    public DmList mob_spawner_biome_snow;

    // tg: code/game/objects/effects/spawners/random/biome_mobs.dm  GLOBAL_LIST_INIT(mob_spawner_biome_lavaland, /obj/effect/spawner/random/biome_mob/lavaland::loot.Copy())
    public DmList mob_spawner_biome_lavaland;

    // tg: code/game/objects/effects/spawners/random/biome_mobs.dm  GLOBAL_LIST_INIT(mob_spawner_biome_beach, /obj/effect/spawner/random/biome_mob/beach::loot.Copy())
    public DmList mob_spawner_biome_beach;

    // tg: code/game/objects/effects/spawners/random/biome_mobs.dm  GLOBAL_LIST_INIT(mob_spawner_biome_maint, /obj/effect/spawner/random/biome_mob/maint::loot.Copy())
    public DmList mob_spawner_biome_maint;

    // tg: code/game/objects/effects/spawners/random/biome_mobs.dm  GLOBAL_LIST_INIT(mob_spawner_biome_hostile, /obj/effect/spawner/random/biome_mob/hostile::loot.Copy())
    public DmList mob_spawner_biome_hostile;
}
