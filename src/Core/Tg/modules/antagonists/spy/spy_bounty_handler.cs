// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/spy/spy_bounty_handler.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the singleton that rolls the spies' bounties (easy, medium and hard, from every spy bounty kind by weight) and
// their reward pools (the uplink's entries the spy can get, by cost), and rerolls them every refresh. The config entries and the
// var block are generated (D111).

/**
 * ## Spy bounty handler
 *
 * Singleton datum that handles determining active bounties for spies.
 */
// tg: code/modules/antagonists/spy/spy_bounty_handler.dm:53
public partial class datum_spy_bounty_handler : datum
{
    // tg: code/modules/antagonists/spy/spy_bounty_handler.dm:101
    public override async DmTask New(params object[] __extra)
    {
        refresh_time = Dm.num(config.Get(typeof(datum_config_entry_number_spy_bounty_refresh_timer))); // CONFIG_GET(number/spy_bounty_refresh_timer)
        base_bounties_to_give = Dm.list(
            Dm.kv(SPY_DIFFICULTY_EASY, config.Get(typeof(datum_config_entry_number_spy_bounty_max_easy))),
            Dm.kv(SPY_DIFFICULTY_MEDIUM, config.Get(typeof(datum_config_entry_number_spy_bounty_max_medium))),
            Dm.kv(SPY_DIFFICULTY_HARD, config.Get(typeof(datum_config_entry_number_spy_bounty_max_hard))));

        foreach (Type bounty in Dm.each_cast<Type>(subtypesof(typeof(datum_spy_bounty))))
        {
            float weight = Dm.num(Dm.initial(bounty, "weight"));
            object difficulty = Dm.initial(bounty, "difficulty");
            if (weight <= 0 || !islist(bounty_types[difficulty]))
                continue;
            ((DmList)bounty_types[difficulty])[bounty] = weight;
        }

        DmList limited_items = Dm.list();
        DmList show_anyways = Dm.list();
        Dm.append(ref show_anyways, typesof(typeof(datum_uplink_item_spy_unique_shotgun_ammo))); // acquiring a shotgun is not difficult

        foreach (datum_uplink_item item in Dm.each_cast<datum_uplink_item>(SStraitor.uplink_items))
        {
            // limited items is populated as we go
            if (Dm.@in(item, limited_items))
                continue;
            // proc handles checking if the item is valid
            if (!Dm.truthy(try_add_to_loot_pool(item)))
                continue;
            // any child items, such as ammo, are removed from the pool until the parent item is rewarded
            foreach (object child_item_type in Dm.each(Dm.sub(item.relevant_child_items ?? Dm.list(), show_anyways)))
            {
                if (prob(10)) // 10% chance to have it anyways though. teehee
                    continue;
                object child_item = SStraitor.uplink_items_by_type[child_item_type];
                foreach (object difficulty in Dm.each(possible_uplink_items))
                    Dm.remove_at(possible_uplink_items, difficulty, child_item);
                Dm.combine(ref limited_items, child_item);
            }
        }

        await refresh_bounty_list();
    }

    /// Helper to attempt to add the passed uplink item datum to the possible bounty pool(s).
    // tg: code/modules/antagonists/spy/spy_bounty_handler.dm:136
    public virtual object try_add_to_loot_pool(datum_uplink_item item = null)
    {
        if (item?.item == null || item.item == typeof(obj_item_loot_table_maker) /* ABSTRACT_UPLINK_ITEM */ || !Dm.truthy(Dm.bitand(item.purchasable_from, UPLINK_SPY)))
            return FALSE;
        // DEVIATION(DV343): an entry the uplink hides (its item or its own procs not ported yet) is no spy's reward either: it would
        // materialize as a prop
        if (uplink_item_hidden(item))
            return FALSE;

        float easy_threshold = Dm.num(config.Get(typeof(datum_config_entry_number_spy_easy_reward_tc_threshold)));
        float hard_threshold = Dm.num(config.Get(typeof(datum_config_entry_number_spy_hard_reward_tc_threshold)));
        // This will have some overlap, and that's intentional -
        // Adds some variety, rare moments where you can get a hard reward for an easier bounty (or visa versa)
        if (item.cost <= easy_threshold)
            Dm.combine_at(possible_uplink_items, SPY_DIFFICULTY_EASY, item);
        if (item.cost >= easy_threshold && item.cost <= hard_threshold)
            Dm.combine_at(possible_uplink_items, SPY_DIFFICULTY_MEDIUM, item);
        if (item.cost >= hard_threshold)
            Dm.combine_at(possible_uplink_items, SPY_DIFFICULTY_HARD, item);
        return TRUE;
    }

    /// Helper that returns a list of all active bounties in a single list, regardless of difficulty.
    // tg: code/modules/antagonists/spy/spy_bounty_handler.dm:152
    public virtual DmList get_all_bounties()
    {
        DmList all_bounties = Dm.list();
        foreach (object difficulty in Dm.each(bounties))
            Dm.append(ref all_bounties, bounties[difficulty]);

        return all_bounties;
    }

    /// Refreshes all active bounties for each difficulty, no matter if they were complete or not.
    /// Then recursively calls itself via a timer.
    // tg: code/modules/antagonists/spy/spy_bounty_handler.dm:161
    public virtual async DmTask refresh_bounty_list()
    {
        DmList bounties_to_give = base_bounties_to_give.Copy();
        // The game doesnt start giving out hard bounties until some number of refreshes have passed
        float hard_bounties = min(floor(num_refreshes * Dm.num(config.Get(typeof(datum_config_entry_number_spy_bounty_hard_bounties_per_refresh)))), Dm.num(base_bounties_to_give[SPY_DIFFICULTY_HARD]));
        // These hard bounties are given out as medium bounties instead
        float converted_medium_bounties = max(0, Dm.num(base_bounties_to_give[SPY_DIFFICULTY_HARD]) - hard_bounties);

        bounties_to_give[SPY_DIFFICULTY_HARD] = hard_bounties;
        Dm.append_at(bounties_to_give, SPY_DIFFICULTY_MEDIUM, converted_medium_bounties);

        foreach (object difficulty in Dm.each(bounties))
        {
            foreach (datum_spy_bounty bounty in Dm.each_cast<datum_spy_bounty>(bounties[difficulty]))
                bounty.clear_bounty(this);
            ((DmList)bounties[difficulty]).Cut();

            DmList pool = bounty_types[difficulty] as DmList;
            float amount_to_give = Dm.num(bounties_to_give[difficulty]);
            float failed_attempts = Dm.truthy(num_attempts_override) ? num_attempts_override : clamp(amount_to_give * 4, 10, 25); // more potential bounties = more attempts to make one
            while (amount_to_give > 0 && failed_attempts > 0)
            {
                object picked_bounty = pick_weight(pool);
                datum_spy_bounty bounty = await Dm.new_async(picked_bounty as Type, this) as datum_spy_bounty;
                if (Dm.truthy(bounty.initalized))
                {
                    amount_to_give -= 1;
                    Dm.append_at(bounties, difficulty, bounty);
                }

                else
                {
                    failed_attempts -= 1;
                    qdel(bounty);
                }
            }
        }

        claimed_bounties_from_last_pool.Cut();
        num_refreshes += 1;
        refresh_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(refresh_bounty_list)), refresh_time, Dm.bitor(Dm.bitor(TIMER_UNIQUE, TIMER_OVERRIDE), TIMER_STOPPABLE), file: "code/modules/antagonists/spy/spy_bounty_handler.dm", line: 194);
    }

    /// Forces a refresh of the bounty list.
    /// Counts towards [num_refreshes].
    // tg: code/modules/antagonists/spy/spy_bounty_handler.dm:198
    public virtual async DmTask force_refresh()
    {
        if (Dm.truthy(refresh_timer))
            deltimer(refresh_timer);

        await refresh_bounty_list();
    }
}
