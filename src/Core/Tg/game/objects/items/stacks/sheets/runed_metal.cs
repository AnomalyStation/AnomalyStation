// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/items/stacks/sheets/runed_metal.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

public partial class datum_controller_global_vars
{
    // tg: code/game/objects/items/stacks/sheets/runed_metal.dm:3  GLOBAL_LIST_INIT(runed_metal_recipes, list(...))
    public DmList runed_metal_recipes;

    public virtual void InitGlobalruned_metal_recipes()
    {
        // The order is deliberate: it is the order the radial shows.
        runed_metal_recipes = Dm.list(
            Dm.@new<datum_stack_recipe_radial>(
                Dm.named("title", "pylon"), Dm.named("result_type", typeof(obj_structure_destructible_cult_pylon)), Dm.named("req_amount", 4), Dm.named("time", 4 * SECONDS),
                Dm.named("crafting_flags", CRAFT_ONE_PER_TURF | CRAFT_ON_SOLID_GROUND | CRAFT_MUST_BE_LEARNED),
                Dm.named("desc", span_cult_bold(I18n.T("Pylon: Heals and regenerates the blood of nearby blood cultists and constructs, and also converts nearby floor tiles into engraved flooring, which allows blood cultists to scribe runes faster."))),
                Dm.named("required_noun", "runed metal sheet"), Dm.named("category", CAT_CULT)),
            Dm.@new<datum_stack_recipe_radial>(
                Dm.named("title", "altar"), Dm.named("result_type", typeof(obj_structure_destructible_cult_item_dispenser_altar)), Dm.named("req_amount", 3), Dm.named("time", 4 * SECONDS),
                Dm.named("crafting_flags", CRAFT_ONE_PER_TURF | CRAFT_ON_SOLID_GROUND | CRAFT_MUST_BE_LEARNED),
                Dm.named("desc", span_cult_bold(I18n.T("Altar: Can make Eldritch Whetstones, Construct Shells, and Flasks of Unholy Water."))),
                Dm.named("required_noun", "runed metal sheet"), Dm.named("category", CAT_CULT)),
            Dm.@new<datum_stack_recipe_radial>(
                Dm.named("title", "archives"), Dm.named("result_type", typeof(obj_structure_destructible_cult_item_dispenser_archives)), Dm.named("req_amount", 3), Dm.named("time", 4 * SECONDS),
                Dm.named("crafting_flags", CRAFT_ONE_PER_TURF | CRAFT_ON_SOLID_GROUND | CRAFT_MUST_BE_LEARNED),
                Dm.named("desc", span_cult_bold(I18n.T("Archives: Can make Zealot's Blindfolds, Shuttle Curse Orbs, and Veil Walker equipment. Emits Light."))),
                Dm.named("required_noun", "runed metal sheet"), Dm.named("category", CAT_CULT)),
            Dm.@new<datum_stack_recipe_radial>(
                Dm.named("title", "daemon forge"), Dm.named("result_type", typeof(obj_structure_destructible_cult_item_dispenser_forge)), Dm.named("req_amount", 3), Dm.named("time", 4 * SECONDS),
                Dm.named("crafting_flags", CRAFT_ONE_PER_TURF | CRAFT_ON_SOLID_GROUND | CRAFT_MUST_BE_LEARNED),
                Dm.named("desc", span_cult_bold(I18n.T("Daemon Forge: Can make Nar'Sien Hardened Armor and Eldritch Longswords. Emits Light."))),
                Dm.named("required_noun", "runed metal sheet"), Dm.named("category", CAT_CULT)),
            Dm.@new<datum_stack_recipe_radial>(
                Dm.named("title", "runed door"), Dm.named("result_type", typeof(obj_machinery_door_airlock_cult)), Dm.named("time", 5 * SECONDS),
                Dm.named("crafting_flags", CRAFT_ONE_PER_TURF | CRAFT_ON_SOLID_GROUND | CRAFT_MUST_BE_LEARNED),
                Dm.named("desc", span_cult_bold(I18n.T("Runed Door: A weak door which stuns non-blood cultists who touch it."))),
                Dm.named("required_noun", "runed metal sheet"), Dm.named("category", CAT_CULT)),
            Dm.@new<datum_stack_recipe_radial>(
                Dm.named("title", "runed girder"), Dm.named("result_type", typeof(obj_structure_girder_cult)), Dm.named("time", 5 * SECONDS),
                Dm.named("crafting_flags", CRAFT_ONE_PER_TURF | CRAFT_ON_SOLID_GROUND | CRAFT_MUST_BE_LEARNED),
                Dm.named("desc", span_cult_bold(I18n.T("Runed Girder: A weak girder that can be instantly destroyed by ritual daggers. Not a recommended usage of runed metal."))),
                Dm.named("required_noun", "runed metal sheet"), Dm.named("category", CAT_CULT)),
            Dm.@new<datum_stack_recipe>("runed stone platform", typeof(obj_structure_platform_cult), 2, Dm.named("time", 3 * SECONDS), Dm.named("crafting_flags", CRAFT_CHECK_DENSITY | CRAFT_ONE_PER_TURF | CRAFT_ON_SOLID_GROUND), Dm.named("trait_booster", TRAIT_QUICK_BUILD), Dm.named("trait_modifier", 0.75f), Dm.named("category", CAT_STRUCTURE)),
            Dm.@new<datum_stack_recipe>("directional runed window", typeof(obj_structure_window_cult_unanchored), Dm.named("time", 0), Dm.named("crafting_flags", CRAFT_CHECK_DENSITY | CRAFT_ON_SOLID_GROUND | CRAFT_CHECK_DIRECTION), Dm.named("category", CAT_WINDOWS)),
            Dm.@new<datum_stack_recipe>("fulltile runed window", typeof(obj_structure_window_cult_fulltile_unanchored), 2, Dm.named("time", 0), Dm.named("crafting_flags", CRAFT_CHECK_DENSITY | CRAFT_ON_SOLID_GROUND | CRAFT_IS_FULLTILE), Dm.named("category", CAT_WINDOWS)));
    }
}

// tg: code/game/objects/items/stacks/sheets/runed_metal.dm:72
public partial class obj_item_stack_sheet_runed_metal : obj_item_stack_sheet
{
    // tg: code/game/objects/items/stacks/sheets/runed_metal.dm:86
    public override async DmTask<object> grind_results()
    {
        await DmTask.CompletedTask;
        return Dm.list(Dm.kv(typeof(datum_reagent_iron), 5), Dm.kv(typeof(datum_reagent_blood), 15));
    }

    // tg: code/game/objects/items/stacks/sheets/runed_metal.dm:89
    public override async DmTask<object> interact(mob user = null, params object[] __extra)
    {
        if (!Dm.truthy(IS_CULTIST(user)))
        {
            to_chat(user, span_warning(I18n.T("Only one with forbidden knowledge could hope to work this metal...")));
            return FALSE;
        }

        turf user_turf = get_turf(user);
        area user_area = (area)get_area(user);

        bool is_valid_turf = user_turf != null && (Dm.truthy(is_station_level(user_turf.z)) || Dm.truthy(is_mining_level(user_turf.z)));
        bool is_valid_area = user_area != null && ((int)user_area.area_flags & CULT_PERMITTED) != 0;

        if (!is_valid_turf || !is_valid_area)
        {
            to_chat(user, span_warning(I18n.T("The veil is not weak enough here.")));
            return FALSE;
        }

        return await base.interact(user, __extra);
    }

    // tg: code/game/objects/items/stacks/sheets/runed_metal.dm:106
    public override object radial_check(mob builder = null) => Dm.truthy(base.radial_check(builder)) && Dm.truthy(IS_CULTIST(builder)) ? TRUE : FALSE;

    // tg: code/game/objects/items/stacks/sheets/runed_metal.dm:109
    public override object get_main_recipes()
    {
        DmList dot = base.get_main_recipes() as DmList;
        Dm.append(ref dot, GLOB.runed_metal_recipes);
        return dot;
    }
}
