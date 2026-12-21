// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/_heretic_paths.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using Anomaly.Core.Kernel;
using Anomaly.Core.DmShim;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.GlobalProcs;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Core.Tg;

public partial class datum_controller_global_vars
{
    /// Assoc list of heretic_route.path string -> list of knowledges in that path, see generate_heretic_path() in code/modules/antagonists/heretic/knowledge/_heretic_paths.dm
    // tg: code/modules/antagonists/heretic/knowledge/_heretic_paths.dm:2  GLOBAL_LIST(heretic_path_knowledges)
    public DmList heretic_path_knowledges;

    // tg: code/modules/antagonists/heretic/knowledge/_heretic_paths.dm:2
    public virtual void InitGlobalheretic_path_knowledges()
    {
        Dm.append(ref gvars_datum_init_order, "heretic_path_knowledges");
    }

    // tg: code/modules/antagonists/heretic/knowledge/_heretic_paths.dm:3  GLOBAL_LIST_INIT(heretic_path_datums, init_heretic_path_datums())
    public DmList heretic_path_datums;

    // tg: code/modules/antagonists/heretic/knowledge/_heretic_paths.dm:3
    public virtual void InitGlobalheretic_path_datums()
    {
        heretic_path_datums = init_heretic_path_datums() as DmList;
        Dm.append(ref gvars_datum_init_order, "heretic_path_datums");
    }
}

public static partial class GlobalProcs
{
    // The heretic paths whose knowledge, spells, items and ascension are ported. A path outside this set stays out of
    // the knowledge tree and the paths tab: the heretic is ported path by path, and a path offered before its parts
    // land would hand out inert spells and items. DEVIATION(DV1455), until every path is in.
    private static readonly FrozenSet<Type> ported_heretic_paths = new HashSet<Type>
    {
        typeof(datum_heretic_knowledge_tree_column_ash),
        typeof(datum_heretic_knowledge_tree_column_void),
        typeof(datum_heretic_knowledge_tree_column_rust),
        typeof(datum_heretic_knowledge_tree_column_flesh),
        typeof(datum_heretic_knowledge_tree_column_blade),
        typeof(datum_heretic_knowledge_tree_column_cosmic),
        typeof(datum_heretic_knowledge_tree_column_lock),
    }.ToFrozenSet();

    /// TRUE when the heretic path column is offered to heretics (DV1455).
    public static bool heretic_path_is_ported(Type column_path) => ported_heretic_paths.Contains(column_path);

    // tg: code/modules/antagonists/heretic/knowledge/_heretic_paths.dm:5
    public static object init_heretic_path_datums()
    {
        DmList paths = Dm.list();
        foreach (Type column_path in Dm.each<Type>(valid_subtypesof(typeof(datum_heretic_knowledge_tree_column))))
        {
            if (!heretic_path_is_ported(column_path)) // DEVIATION(DV1455)
                continue;
            var heretic_route = Dm.@new(column_path) as datum_heretic_knowledge_tree_column;
            Dm.append_at(paths, heretic_route.route, heretic_route);
        }
        return paths;
    }

    /**
     * Modifies the 2 lists provided in the arguments and sets it up so the heretic can actually start researching stuff.
     * Specifically generates the tier 1-4 knowledges + start ones for each path as well for the preview (should probably be moved to use the actual list of per-path researches)
     * Importantly, this adds HKT_NEXT's for the starting knowledges so the heretic's next researches are considered valid
    **/
    // tg: code/modules/antagonists/heretic/knowledge/_heretic_paths.dm:106
    public static void generate_heretic_starting_knowledge(DmList starting_knowledges = null)
    {
        starting_knowledges ??= Dm.list();
        foreach (Type knowledge in Dm.each<Type>(GLOB.heretic_start_knowledge))
            starting_knowledges[knowledge] = make_knowledge_entry(knowledge, null, HERETIC_KNOWLEDGE_START);

        DmList start_knowledges = Dm.list();
        DmList start_knowledge_ids = Dm.list();
        foreach (object route in Dm.each<object>(GLOB.heretic_path_datums))
        {
            var column_path = GLOB.heretic_path_datums[route] as datum_heretic_knowledge_tree_column;
            Type start_knowledge = column_path.start;
            // why aren't the tiered knowledges in a list?!?!? (initial() probably)
            Type t1_knowledge = column_path.knowledge_tier1;
            Type t2_knowledge = column_path.knowledge_tier2;
            Type t3_knowledge = column_path.knowledge_tier3;
            Type t4_knowledge = column_path.knowledge_tier4;
            starting_knowledges[start_knowledge] = make_knowledge_entry(start_knowledge, column_path, HERETIC_KNOWLEDGE_START, HKT_DEPTH_START);
            starting_knowledges[t1_knowledge] = make_knowledge_entry(t1_knowledge, column_path, HERETIC_KNOWLEDGE_START, HKT_DEPTH_TIER_1);
            starting_knowledges[t2_knowledge] = make_knowledge_entry(t2_knowledge, column_path, HERETIC_KNOWLEDGE_START, HKT_DEPTH_TIER_2);
            starting_knowledges[t3_knowledge] = make_knowledge_entry(t3_knowledge, column_path, HERETIC_KNOWLEDGE_START, HKT_DEPTH_TIER_3);
            starting_knowledges[t4_knowledge] = make_knowledge_entry(t4_knowledge, column_path, HERETIC_KNOWLEDGE_START, HKT_DEPTH_TIER_4);
            // start the HKT_NEXT chain here
            var start_entry = starting_knowledges[start_knowledge] as DmList;
            Dm.append((starting_knowledges[typeof(datum_heretic_knowledge_spell_basic)] as DmList)[HKT_NEXT] as DmList, start_entry[HKT_ID]);
            // notably, the heretic's tree isn't yet generated so we have to generate the ID here instead of fetching it, hopefully this doesn't break
            Dm.append(start_entry[HKT_NEXT] as DmList, make_knowledge_id(t1_knowledge, HERETIC_KNOWLEDGE_TREE));
            Dm.append(start_knowledges, start_knowledge);
            Dm.append(start_knowledge_ids, start_entry[HKT_ID]);
        }

        // make sure to prevent starting on other paths
        foreach (Type knowledge_path in Dm.each<Type>(start_knowledges))
        {
            var target_knowledge = starting_knowledges[knowledge_path] as DmList;
            Dm.append(target_knowledge[HKT_BAN] as DmList, Dm.sub(start_knowledge_ids, target_knowledge[HKT_ID]));
        }
    }

    // tg: code/modules/antagonists/heretic/knowledge/_heretic_paths.dm:150
    public static object generate_global_heretic_tree()
    {
        DmList heretic_research_tree = Dm.list();
        foreach (object path in Dm.each<object>(GLOB.heretic_path_datums))
        {
            var heretic_route = GLOB.heretic_path_datums[path] as datum_heretic_knowledge_tree_column;
            heretic_research_tree[path] = generate_heretic_path(heretic_route);
        }
        if (heretic_research_tree.len == 0)
            throw Dm.CRASH("Somehow generated an empty heretic research tree, this should never happen.", "code/modules/antagonists/heretic/knowledge/_heretic_paths.dm", 156);
        return heretic_research_tree;
    }

    // tg: code/modules/antagonists/heretic/knowledge/_heretic_paths.dm:159
    public static object make_knowledge_entry(Type knowledge = null, datum_heretic_knowledge_tree_column path = null, string category = null, float? depth = null, float? cost = null)
    {
        category ??= HERETIC_KNOWLEDGE_TREE;
        float entry_cost = cost ?? -1;
        return Dm.list(
            Dm.kv(HKT_NEXT, Dm.list()),
            Dm.kv(HKT_BAN, Dm.list()),
            Dm.kv(HKT_DEPTH, depth ?? 1),
            Dm.kv(HKT_PURCHASED_DEPTH, 0),
            Dm.kv(HKT_UI_BGR, path != null ? path.ui_bgr : BGR_SIDE),
            Dm.kv(HKT_COST, entry_cost != -1 ? entry_cost : Dm.initial(knowledge, (datum_heretic_knowledge p) => p.cost)),
            Dm.kv(HKT_ROUTE, path?.route),
            Dm.kv(HKT_CATEGORY, category),
            Dm.kv(HKT_ID, make_knowledge_id(knowledge, category)));
    }

    /// ID's are not unique, the same knowledge with the same type in the same shop will always have the same ID.
    // tg: code/modules/antagonists/heretic/knowledge/_heretic_paths.dm:173
    public static object make_knowledge_id(Type knowledge = null, string shop_category = null)
    {
        shop_category ??= HERETIC_KNOWLEDGE_TREE;
        object type_string = replacetext(Dm.text("[]", knowledge), "/", "", 1, 2);
        object our_type = replacetext(type_string, "/", "_");
        return Dm.text("[]/[]", shop_category, our_type);
    }

    // tg: code/modules/antagonists/heretic/knowledge/_heretic_paths.dm:178
    public static object generate_heretic_path(datum_heretic_knowledge_tree_column heretic_path = null)
    {
        DmList heretic_research_tree = Dm.list();
        //Initialize the data structure
        DmList tree_paths = Dm.list();

        Dm.append(tree_paths, Dm.list(
            heretic_path.knowledge_tier1,
            heretic_path.knowledge_tier2,
            heretic_path.knowledge_tier3,
            heretic_path.knowledge_tier4,
            heretic_path.robes,
            heretic_path.blade,
            heretic_path.ascension));

        foreach (Type type in Dm.each<Type>(tree_paths))
            heretic_research_tree[type] = make_knowledge_entry(type, heretic_path, depth: 1);

        DmList entry(Type knowledge) => heretic_research_tree[knowledge] as DmList;
        Type knowledge_tier1 = heretic_path.knowledge_tier1;
        Type knowledge_tier2 = heretic_path.knowledge_tier2;
        Type knowledge_tier3 = heretic_path.knowledge_tier3;
        Type knowledge_tier4 = heretic_path.knowledge_tier4;

        //horizontal (two way)
        entry(knowledge_tier1)[HKT_DEPTH] = HKT_DEPTH_TIER_1;
        Dm.append(entry(knowledge_tier1)[HKT_NEXT] as DmList, entry(knowledge_tier2)[HKT_ID]);

        entry(knowledge_tier2)[HKT_DEPTH] = HKT_DEPTH_TIER_2;
        Dm.append(entry(knowledge_tier2)[HKT_NEXT] as DmList, entry(heretic_path.robes)[HKT_ID]);

        entry(knowledge_tier3)[HKT_DEPTH] = HKT_DEPTH_TIER_3;
        Dm.append(entry(knowledge_tier3)[HKT_NEXT] as DmList, entry(heretic_path.blade)[HKT_ID]);
        Dm.append(entry(heretic_path.robes)[HKT_NEXT] as DmList, entry(knowledge_tier3)[HKT_ID]);

        entry(knowledge_tier4)[HKT_DEPTH] = HKT_DEPTH_TIER_4;
        Dm.append(entry(heretic_path.blade)[HKT_NEXT] as DmList, entry(knowledge_tier4)[HKT_ID]);
        Dm.append(entry(knowledge_tier4)[HKT_NEXT] as DmList, entry(heretic_path.ascension)[HKT_ID]);

        //depth stuff
        entry(heretic_path.robes)[HKT_DEPTH] = HKT_DEPTH_ROBES;
        entry(heretic_path.blade)[HKT_DEPTH] = HKT_DEPTH_ARMOR;
        entry(heretic_path.ascension)[HKT_DEPTH] = HKT_DEPTH_ASCENSION;
        //and we're done
        return heretic_research_tree;
    }

    /**
     * Each heretic has a few drafted knowledges within their heretic knowledge tree.
     * This is not during the knowledge tree creation because we want to know what path our heretic picks so we filter out dupe knowledges.
     * Also generates shop knowledges as their validation is shared.
     * Modifies shop_list and final_draft that are provided in the arguments.
     */
    // tg: code/modules/antagonists/heretic/knowledge/_heretic_paths.dm:229
    public static void determine_drafted_knowledge(object route = null, DmList tree = null, DmList shop = null, DmList final_draft = null)
    {
        if (!Dm.truthy(route))
        {
            stack_trace("somehow called determine_drafted_knowledge with a falsey current_path", "code/modules/antagonists/heretic/knowledge/_heretic_paths.dm", 231);
            return;
        }
        DmList heretic_research_tree = tree ?? Dm.list();
        shop ??= Dm.list();
        final_draft ??= Dm.list();
        var heretic_path = GLOB.heretic_path_datums[route] as datum_heretic_knowledge_tree_column;

        /// costs by index mapped to depth
        DmList shop_costs = Dm.list(1, 2, 2, 2, 3);
        float discount = heretic_path.shop_cost_discount;
        if (discount != 0)
        {
            for (int i = 1; i <= shop_costs.len; i++)
                shop_costs[i] = max(1, Dm.num(shop_costs[i]) - discount);
        }

        // Relevant variables that we pull from the path
        Type knowledge_tier1 = heretic_path.knowledge_tier1;
        Type knowledge_tier2 = heretic_path.knowledge_tier2;
        Type knowledge_tier3 = heretic_path.knowledge_tier3;
        Type knowledge_tier4 = heretic_path.knowledge_tier4;

        DmList path_knowledges = Dm.list(knowledge_tier1, knowledge_tier2, knowledge_tier3, knowledge_tier4);

        // Every path can have a guaranteed option that will show up in the first 3 drafts (Otherwise we just run as normal)
        Type guaranteed_draft_t1 = heretic_path.guaranteed_side_tier1;
        Type guaranteed_draft_t2 = heretic_path.guaranteed_side_tier2;
        Type guaranteed_draft_t3 = heretic_path.guaranteed_side_tier3;

        DmList guaranteed_drafts = Dm.list(guaranteed_draft_t1, guaranteed_draft_t2, guaranteed_draft_t3);

        DmList shop_unlock_order = Dm.list(knowledge_tier1, knowledge_tier2, heretic_path.robes, knowledge_tier3, knowledge_tier4);

        DmList draft_ineligible = path_knowledges.Copy();
        Dm.append(draft_ineligible, guaranteed_drafts);

        DmList elligible_knowledge = Dm.list();
        DmList shop_knowledge = Dm.list();
        for (int tier = 1; tier <= HERETIC_DRAFT_TIER_MAX; tier++)
        {
            Dm.append(elligible_knowledge, Dm.list(Dm.list()));
            Dm.append(shop_knowledge, Dm.list(Dm.list()));
        }

        foreach (Type potential_type in Dm.each<Type>(subtypesof(typeof(datum_heretic_knowledge))))
        {
            float drafting_tier = Dm.initial(potential_type, (datum_heretic_knowledge p) => p.drafting_tier);
            if (drafting_tier == 0)
                continue;
            // Don't add the knowledge if it's obtainable later in the path
            if (Dm.truthy(is_path_in_list(potential_type, draft_ineligible)))
                continue;
            if (!Dm.truthy(Dm.initial(potential_type, (datum_heretic_knowledge p) => p.is_shop_only)))
                Dm.append(elligible_knowledge[drafting_tier] as DmList, potential_type);
            Dm.append(shop_knowledge[drafting_tier] as DmList, potential_type);
        }

        DmList drafts = Dm.list(
            Dm.list(
                Dm.kv("parent_knowledge", knowledge_tier1),
                Dm.kv("guaranteed_knowledge", guaranteed_draft_t1),
                Dm.kv("supplementary_knowledge", Dm.list(typeof(datum_heretic_knowledge_spell_cloak_of_shadows))),
                Dm.kv("probabilities", Dm.list(Dm.kv("1", 50), Dm.kv("2", 50), Dm.kv("3", 0), Dm.kv("4", 0), Dm.kv("5", 0))),
                Dm.kv(HKT_DEPTH, HKT_DEPTH_DRAFT_1)),
            Dm.list(
                Dm.kv("parent_knowledge", knowledge_tier2),
                Dm.kv("guaranteed_knowledge", guaranteed_draft_t2),
                Dm.kv("probabilities", Dm.list(Dm.kv("1", 50), Dm.kv("2", 25), Dm.kv("3", 25), Dm.kv("4", 0), Dm.kv("5", 0))),
                Dm.kv(HKT_DEPTH, HKT_DEPTH_DRAFT_2)),
            Dm.list(
                Dm.kv("parent_knowledge", knowledge_tier3),
                Dm.kv("guaranteed_knowledge", guaranteed_draft_t3),
                Dm.kv("probabilities", Dm.list(Dm.kv("1", 20), Dm.kv("2", 20), Dm.kv("3", 20), Dm.kv("4", 20), Dm.kv("5", 20))),
                Dm.kv(HKT_DEPTH, HKT_DEPTH_DRAFT_3)),
            Dm.list(
                Dm.kv("parent_knowledge", knowledge_tier4),
                Dm.kv("probabilities", Dm.list(Dm.kv("1", 0), Dm.kv("2", 0), Dm.kv("3", 0), Dm.kv("4", 0), Dm.kv("5", 100))),
                Dm.kv(HKT_DEPTH, HKT_DEPTH_DRAFT_4)));
        /// generate 3 drafts for each draft tier, while banning you from picking multiple drafts
        foreach (DmList draft in Dm.each<DmList>(drafts))
        {
            object parent_knowledge_path = draft["parent_knowledge"];
            var guaranteed_draft = draft["guaranteed_knowledge"] as Type;
            var probabilities = draft["probabilities"] as DmList;
            object depth = draft[HKT_DEPTH];
            DmList draft_blacklist = Dm.list();
            var parent_next = (heretic_research_tree[parent_knowledge_path] as DmList)[HKT_NEXT] as DmList;

            foreach (Type supplementary in Dm.each<Type>(draft["supplementary_knowledge"]))
            {
                var supplementary_entry = make_knowledge_entry(supplementary, null, HERETIC_KNOWLEDGE_DRAFT, Dm.num(depth), 0) as DmList;
                final_draft[supplementary] = supplementary_entry;
                supplementary_entry[HKT_PURCHASED_DEPTH] = Dm.initial(supplementary, (datum_heretic_knowledge p) => p.drafting_tier);
                object supplementary_id = supplementary_entry[HKT_ID];
                draft_blacklist[supplementary] = supplementary_id;
                Dm.combine(parent_next, supplementary_id);
            }

            for (int cycle = 1; cycle <= 3; cycle++)
            {
                Type selected_knowledge;
                if (guaranteed_draft != null && cycle == 1)
                {
                    selected_knowledge = guaranteed_draft;
                    var shop_tier = shop_knowledge[Dm.initial(guaranteed_draft, (datum_heretic_knowledge p) => p.drafting_tier)] as DmList;
                    if (shop_tier != null && !Dm.@in(guaranteed_draft, shop_tier))
                        Dm.append(shop_tier, guaranteed_draft);
                }
                else
                {
                    // rng kinda not correct but like, whatever
                    int chosen_tier = (int)Dm.num(min(text2num(pick_weight(probabilities)), elligible_knowledge.len));
                    var picked_tier = elligible_knowledge[chosen_tier] as DmList;
                    selected_knowledge = pick_n_take(picked_tier) as Type;

                    if (Dm.length(picked_tier) == 0)
                        elligible_knowledge.Cut(chosen_tier, chosen_tier + 1);
                }

                if (selected_knowledge == null)
                {
                    stack_trace(Dm.text("Failed to select a knowledge for heretic path [] at depth []. This should never happen.", heretic_path, depth), "code/modules/antagonists/heretic/knowledge/_heretic_paths.dm", 345);
                    continue;
                }

                var selected_entry = make_knowledge_entry(selected_knowledge, null, HERETIC_KNOWLEDGE_DRAFT, Dm.num(depth), 0) as DmList;
                final_draft[selected_knowledge] = selected_entry;
                selected_entry[HKT_PURCHASED_DEPTH] = Dm.initial(selected_knowledge, (datum_heretic_knowledge p) => p.drafting_tier);
                object draft_id = selected_entry[HKT_ID];
                draft_blacklist[selected_knowledge] = draft_id;
                Dm.combine(parent_next, draft_id);
            }

            var blacklist_ids = assoc_to_values(draft_blacklist) as DmList;
            foreach (object blacklist_path in Dm.each<object>(draft_blacklist))
            {
                object id = draft_blacklist[blacklist_path];
                Dm.append((final_draft[blacklist_path] as DmList)[HKT_BAN] as DmList, Dm.sub(blacklist_ids, id));
            }
        }

        // all possible drafts are added to the shop, this time with costs
        for (int drafting_tier = 1; drafting_tier <= shop_knowledge.len; drafting_tier++)
        {
            object unlocked_by = shop_unlock_order[drafting_tier];
            var eligible_tier = shop_knowledge[drafting_tier] as DmList;
            foreach (Type knowledge_type in Dm.each<Type>(eligible_tier))
            {
                var shop_entry = make_knowledge_entry(knowledge_type, null, HERETIC_KNOWLEDGE_SHOP, drafting_tier, Dm.num(shop_costs[drafting_tier])) as DmList;
                shop[knowledge_type] = shop_entry;
                object shop_id = shop_entry[HKT_ID];
                Dm.combine((heretic_research_tree[unlocked_by] as DmList)[HKT_NEXT] as DmList, shop_id);
                // ban the corresponding same knowledge from the final draft to prevent duplicates
                if (final_draft[knowledge_type] is not DmList found)
                    continue;
                Dm.combine(found[HKT_BAN] as DmList, shop_id);
            }
        }

        Type gun_path = typeof(datum_heretic_knowledge_rifle);
        Type ammo_path = typeof(datum_heretic_knowledge_rifle_ammo);
        shop[ammo_path] = make_knowledge_entry(ammo_path, null, HERETIC_KNOWLEDGE_SHOP, 2);
        object ammo_id = (shop[ammo_path] as DmList)[HKT_ID];
        Dm.combine((shop[gun_path] as DmList)[HKT_NEXT] as DmList, ammo_id);

        if (final_draft[gun_path] is DmList already_in)
            Dm.combine(already_in[HKT_NEXT] as DmList, ammo_id);
    }
}

// tg: code/modules/antagonists/heretic/knowledge/_heretic_paths.dm:12
public partial class datum_heretic_knowledge_tree_column : datum
{
    // tg: code/modules/antagonists/heretic/knowledge/_heretic_paths.dm:69
    public virtual async DmTask<object> get_ui_data(datum_antagonist_heretic our_heretic = null, object category = null)
    {
        var power_info = our_heretic.heretic_shops[category] as DmList;
        DmList data = Dm.list(
            Dm.kv("route", route),
            Dm.kv("icon", icon.Copy()),
            Dm.kv("complexity", complexity),
            Dm.kv("complexity_color", complexity_color),
            Dm.kv("description", description.Copy()),
            Dm.kv("pros", pros.Copy()),
            Dm.kv("cons", cons.Copy()),
            Dm.kv("tips", tips.Copy()),
            Dm.kv("starting_knowledge", our_heretic.get_knowledge_data(start, power_info)));

        data["preview_abilities"] = Dm.list(
            our_heretic.get_knowledge_data(knowledge_tier1, power_info, category: category as string),
            our_heretic.get_knowledge_data(knowledge_tier2, power_info, category: category as string),
            our_heretic.get_knowledge_data(knowledge_tier3, power_info, category: category as string),
            our_heretic.get_knowledge_data(knowledge_tier4, power_info, category: category as string));

        Type passive_type = Dm.initial(start, (datum_heretic_knowledge_limited_amount_starting p) => p.eldritch_passive);
        var passive = await Dm.new_async(passive_type) as datum_status_effect_heretic_passive;
        data["passive"] = Dm.list(
            Dm.kv("name", Dm.initial(passive, (datum_status_effect_heretic_passive p) => p.name)),
            Dm.kv("recharge", Dm.initial(passive, (datum_status_effect_heretic_passive p) => p.recharge_description)),
            Dm.kv("description", passive.passive_descriptions.Copy()));
        qdel(passive);

        return data;
    }
}

public partial class datum_antagonist_heretic : datum_antagonist
{
    //TODO: use this to generate the globallist
    // tg: code/modules/antagonists/heretic/knowledge/_heretic_paths.dm:138
    public virtual void generate_heretic_research_tree()
    {
        if (heretic_path == null)
        {
            stack_trace("somehow called generate_heretic_research_tree with a falsey heretic_path", "code/modules/antagonists/heretic/knowledge/_heretic_paths.dm", 140);
            return;
        }
        if (Dm.length(GLOB.heretic_path_knowledges) == 0)
            GLOB.heretic_path_knowledges = generate_global_heretic_tree() as DmList;
        if (GLOB.heretic_path_knowledges[heretic_path.route] is not DmList selected_route)
        {
            stack_trace("called generate_heretic_research_tree with a invalid heretic_path.route", "code/modules/antagonists/heretic/knowledge/_heretic_paths.dm", 146);
            return;
        }
        heretic_shops[HERETIC_KNOWLEDGE_TREE] = deep_copy_list_alt(selected_route);
    }
}
