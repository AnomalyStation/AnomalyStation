// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/spy/spy_bounty.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: a spy's bounty and every kind of it: a steal target of the traitors' (objective_items.cs), a department's
// machine, a crewman's ID, PDA, heirloom, limb or organ, and one of the station's named bots. A claimed item is either deleted or
// fenced on the black market as a stolen good (stolen_goods.cs). The var blocks are generated (D111).

/**
 * ## Spy Bounty
 *
 * A datum used to track a single spy bounty.
 * Not a singleton - whenever bounties are re-rolled, the entire list is deleted and new bounty datums are instantiated.
 *
 * When bounties are completed, they are also not deleted, but instead marked as claimed.
 */
// tg: code/modules/antagonists/spy/spy_bounty.dm:9
public partial class datum_spy_bounty : datum
{
    // tg: code/modules/antagonists/spy/spy_bounty.dm:39
    [DmParams("handler")]
    public override async DmTask New(params object[] __extra)
    {
        datum_spy_bounty_handler handler = Dm.arg(__extra, 0) as datum_spy_bounty_handler;
        if (!Dm.truthy(init_bounty(handler)))
            return;

        initalized = TRUE;
        select_reward(handler);
    }

    /// Helper that translates the bounty into UI data for TGUI
    // tg: code/modules/antagonists/spy/spy_bounty.dm:47
    [ShouldCallParent]
    public virtual DmList to_ui_data(mob user = null)
    {
        return Dm.list(
            Dm.kv("name", name),
            Dm.kv("help", help),
            Dm.kv("difficulty", difficulty),
            Dm.kv("reward", reward_item.name),
            Dm.kv("claimed", claimed),
            Dm.kv("can_claim", can_claim(user)));
    }

    /// Check if the passed mob can claim this bounty.
    // tg: code/modules/antagonists/spy/spy_bounty.dm:59
    public virtual object can_claim(mob user = null)
    {
        return TRUE;
    }

    /**
     * Initializes the bounty, setting up targets and etc.
     *
     * * handler - The bounty handler that is creating this bounty.
     *
     * Returning FALSE will cancel initialization and force it to reroll the bounty.
     */
    // tg: code/modules/antagonists/spy/spy_bounty.dm:71
    public virtual object init_bounty(datum_spy_bounty_handler handler = null)
    {
        return FALSE;
    }

    /// Selects what uplink item the bounty will reward on completion.
    // tg: code/modules/antagonists/spy/spy_bounty.dm:75
    public virtual void select_reward(datum_spy_bounty_handler handler = null)
    {
        loot_difficulty = difficulty;

        DmList loot_pool = null;
        // work backwards from the highest difficulty loot pool to find one that has items
        for (float i = Dm.num(handler.possible_uplink_items.len); i >= 1; i += -1)
        {
            object pool_tier = handler.possible_uplink_items[i];
            // we're not looking for this difficult, skip
            if (!Dm.eq(pool_tier, loot_difficulty))
                continue;
            // we found our difficulty's loot pool, if it has items we're done
            loot_pool = handler.possible_uplink_items[pool_tier] as DmList;
            if (Dm.truthy(length(loot_pool)) || i == 1)
                break;
            // if our difficult does not have items, and we're not at the lowest difficulty, step down and try again
            loot_difficulty = handler.possible_uplink_items[i - 1];
        }

        if (!Dm.truthy(length(loot_pool)))
        {
            reward_item = SStraitor.uplink_items_by_type[typeof(datum_uplink_item_bundles_tc_telecrystal)] as datum_uplink_item;
            return; // future todo : add some junk items for when we run out of items
        }

        reward_item = pick(loot_pool) as datum_uplink_item;
        // we remove here, rather than on claim, to reduce the chance of duplicate rewards in a single batch
        // otherwise it would be not only possible, but *likely* to get the same reward simultaneously across bounties
        // (though the reason this is a probability is so there is a rare chance this can happen anyways, for the fun of it)
        if (prob(80))
            Dm.remove(ref loot_pool, reward_item);
    }

    /**
     * Called when the bounty gets cleared after the end of a bounty period
     *
     * * handler - The bounty handler that is handling this bounty.
     */
    // tg: code/modules/antagonists/spy/spy_bounty.dm:109
    public virtual void clear_bounty(datum_spy_bounty_handler handler = null)
    {
        if (!Dm.truthy(initalized))
        {
            stack_trace("Trying to clear an uninitialized bounty!", "code/modules/antagonists/spy/spy_bounty.dm", 110); // ASSERT
            return;
        }

        // another chance to return unclaimed reward items to the bounty pool
        if (!Dm.truthy(claimed) && reward_item != null && prob(40))
            Dm.combine_at(handler.possible_uplink_items, Dm.truthy(loot_difficulty) ? loot_difficulty : difficulty, reward_item);

        qdel(this);
    }

    /**
     * Checks if the passed movable is a valid target for this bounty.
     *
     * * stealing - The movable to check.
     *
     * Returning FALSE simply means that the passed movable is not valid for this bounty.
     */
    // tg: code/modules/antagonists/spy/spy_bounty.dm:126
    public virtual object is_stealable(atom_movable stealing = null)
    {
        return FALSE;
    }

    /**
     * What is this bounty's "dupe protection key"?
     * This is used to determine if a duplicate of this bounty has been rolled before / in the last refresh.
     * You can check if a bounty has been duped by accessing the handler's claimed_bounties_from_last_pool or all_claimed_bounty_types list.
     *
     * * stealing - The item that was stolen.
     * * handler - The handler that is handling the bounty.
     *
     * Return a string key, what this uses for dupe protection.
     */
    // tg: code/modules/antagonists/spy/spy_bounty.dm:141
    public virtual object get_dupe_protection_key(atom_movable stealing = null)
    {
        return stealing.GetType();
    }

    /**
     * Checks if the passed dupe key is a duplicate of an previously claimed bounty.
     *
     * * handler - The handler that is handling the bounty.
     * * dupe_key - The key to check for dupes
     * * dupe_prob - The probability of a dupe being allowed when checking all_claimed_bounty_types.
     * This allows you to have a chance that distant dupes allowed depending on how many times they've been done.
     *
     * Returns TRUE if the bounty is a dupe, FALSE if it is not.
     */
    // tg: code/modules/antagonists/spy/spy_bounty.dm:155
    public virtual object check_dupe(datum_spy_bounty_handler handler = null, object dupe_key = null, float? dupe_prob = null)
    {
        dupe_prob ??= 0;
        if (Dm.truthy(handler.claimed_bounties_from_last_pool[dupe_key]))
            return TRUE;
        if (prob(dupe_prob.Value * Dm.num(handler.all_claimed_bounty_types[dupe_key])))
            return TRUE;
        return FALSE;
    }

    /**
     * Called when the bounty is completed, to handle how the stolen item is "stolen".
     *
     * By default, stolen items are simply deleted.
     *
     * * stealing - The item that was stolen.
     * * spy - The spy that stole the item.
     */
    // tg: code/modules/antagonists/spy/spy_bounty.dm:170
    public virtual async DmTask clean_up_stolen_item(atom_movable stealing = null, mob_living spy = null)
    {
        do_sparks(3, FALSE, stealing);

        if (isitem(stealing) && stealing.loc == spy)
        {
            // get it out of our inventory before we mess with it to prevent any weirdness.
            // bypasses nodrop - if you want, add a bespoke check for that higher up the chain
            await spy.temporarilyRemoveItemFromInventory(stealing as obj_item, force: TRUE);
            // also check for DROPDEL
            if (QDELETED(stealing))
                return;
        }

        // Don't mess with it while it's going away
        float had_attack_hand_interaction = Dm.bitand(stealing.interaction_flags_atom, INTERACT_ATOM_ATTACK_HAND);
        stealing.interaction_flags_atom = Dm.bitand(stealing.interaction_flags_atom, ~INTERACT_ATOM_ATTACK_HAND);
        object was_anchored = stealing.anchored;
        stealing.anchored = TRUE;
        // Add some pizzazz
        animate(stealing, Dm.named("time", 0.5f * SECONDS), Dm.named("transform", Dm.@new<matrix>(stealing.transform).Scale(0.01f)), Dm.named("easing", CUBIC_EASING));

        if (isitem(stealing) && (Dm.truthy(Dm.bitand(stealing.resistance_flags, INDESTRUCTIBLE)) || prob(black_market_prob)))
            _addtimer(Dm.@new<datum_callback>(this, nameof(send_to_black_market), stealing, had_attack_hand_interaction, was_anchored), 0.5f * SECONDS, file: "code/modules/antagonists/spy/spy_bounty.dm", line: 192);
        else
            _addtimer(Dm.@new<datum_callback>(this, nameof(finish_cleanup), stealing), 0.5f * SECONDS, file: "code/modules/antagonists/spy/spy_bounty.dm", line: 194);
    }

    /**
     * Called when cleaning up a stolen atom that was NOT sent to the black market.
     *
     * * stealing - The item that was stolen.
     */
    // tg: code/modules/antagonists/spy/spy_bounty.dm:201
    public virtual async DmTask finish_cleanup(atom_movable stealing = null)
    {
        qdel(stealing);
    }

    /**
     * Handles putting the passed movable up on the black market.
     *
     * By the end of this proc, the item should either be deleted (if failure) or in nullspace (on the black market).
     *
     * * thing - The item to put up on the black market.
     */
    // tg: code/modules/antagonists/spy/spy_bounty.dm:211
    public virtual async DmTask<object> send_to_black_market(atom_movable thing = null, object had_attack_hand_interaction = null, object was_anchored = null)
    {
        if (QDELETED(thing)) // Just in case anything does anything weird
            return FALSE;

        ///reset the appearance and all.
        if (Dm.truthy(had_attack_hand_interaction))
            thing.interaction_flags_atom = Dm.bitor(thing.interaction_flags_atom, INTERACT_ATOM_ATTACK_HAND);
        thing.anchored = Dm.num(was_anchored);
        thing.transform = Dm.@new<matrix>(thing.transform).Scale(100);
        await thing.moveToNullspace();

        float item_price = 0;
        switch (difficulty)
        {
            case SPY_DIFFICULTY_EASY:
                item_price = PAYCHECK_COMMAND * 2.5f;
                break;
            case SPY_DIFFICULTY_MEDIUM:
                item_price = PAYCHECK_COMMAND * 5;
                break;
            case SPY_DIFFICULTY_HARD:
                item_price = PAYCHECK_COMMAND * 10;
                break;
        }

        item_price += rand(0, PAYCHECK_COMMAND * 5);
        if (Dm.truthy(Dm.bitand(thing.resistance_flags, INDESTRUCTIBLE)))
            item_price *= 2;

        datum_market_item_stolen_good new_item = await Dm.new_async<datum_market_item_stolen_good>(thing, item_price);

        return (SSmarket.markets[typeof(datum_market_blackmarket)] as datum_market).add_item(new_item);
    }
}

/// Steal an item
// tg: code/modules/antagonists/spy/spy_bounty.dm:233
public partial class datum_spy_bounty_objective_item : datum_spy_bounty
{
    /// Typecache of objective items that should not be selected.
    // tg: code/modules/antagonists/spy/spy_bounty.dm:237  var/static/list/blacklisted_item_types
    public static ref DmList blacklisted_item_types => ref TgState.Current.datum_spy_bounty_objective_item__blacklisted_item_types;

    // tg: code/modules/antagonists/spy/spy_bounty.dm:242
    public override object can_claim(mob user = null)
    {
        return Dm.@in(user.mind?.assigned_role?.title, desired_item.excludefromjob) ? FALSE : TRUE;
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:245
    public override object get_dupe_protection_key(atom_movable stealing = null)
    {
        return desired_item.targetitem;
    }

    /// Determines if the passed objective item is a reasonable, valid theft target.
    // tg: code/modules/antagonists/spy/spy_bounty.dm:249
    public virtual object is_valid_objective_item(datum_objective_item item = null)
    {
        if (Dm.truthy(length(item.special_equipment)) || item.difficulty <= 0 || item.difficulty >= 6)
            return FALSE;
        // the static typecache, made on first use
        blacklisted_item_types ??= typecacheof(Dm.list(
            typeof(datum_objective_item_steal_functionalai),
            typeof(datum_objective_item_steal_nukedisc))) as DmList;
        if (Dm.truthy(is_type_in_typecache(item, blacklisted_item_types)))
            return FALSE;
        if (!Dm.truthy(item.exists_on_map))
            return TRUE;
        DmList all_valid_existing_things = Dm.list();
        foreach (obj_item existing_thing in Dm.each_cast<obj_item>(GLOB.steal_item_handler.objectives_by_path[item.targetitem]))
        {
            turf thing_turf = get_turf(existing_thing);
            if (thing_turf == null) // nullspaced likely means it was stolen and is in the black market.
                continue;
            if (!Dm.truthy(is_station_level(thing_turf.z)) && !Dm.truthy(is_mining_level(thing_turf.z)))
                continue;
            if (HAS_TRAIT(existing_thing, TRAIT_ITEM_OBJECTIVE_BLOCKED))
                continue;
            Dm.append(ref all_valid_existing_things, existing_thing);
        }

        if (!Dm.truthy(length(all_valid_existing_things)))
            return FALSE;
        return TRUE;
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:271
    public override object init_bounty(datum_spy_bounty_handler handler = null)
    {
        DmList valid_possible_items = Dm.list();
        foreach (datum_objective_item item in Dm.each_cast<datum_objective_item>(GLOB.possible_items))
        {
            if (Dm.truthy(check_dupe(handler, item.targetitem, 33)))
                continue;
            if (!Dm.truthy(is_valid_objective_item(item)))
                continue;
            // Determine difficulty. Has some overlap between the categories, which is OK
            switch (difficulty)
            {
                case SPY_DIFFICULTY_EASY:
                    if (item.difficulty >= 3)
                        continue;
                    break;
                case SPY_DIFFICULTY_MEDIUM:
                    if (item.difficulty <= 2 || item.difficulty >= 5)
                        continue;
                    break;
                case SPY_DIFFICULTY_HARD:
                    if (item.difficulty <= 3)
                        continue;
                    break;
            }

            Dm.append(ref valid_possible_items, item);
        }

        foreach (datum_spy_bounty_objective_item existing_bounty in Dm.each<datum_spy_bounty_objective_item>(handler.get_all_bounties()))
            Dm.remove(ref valid_possible_items, existing_bounty.desired_item);

        if (!Dm.truthy(length(valid_possible_items)))
            return FALSE;

        desired_item = pick(valid_possible_items) as datum_objective_item;
        name = I18n.T("[] []Theft", desired_item.name, difficulty == SPY_DIFFICULTY_HARD ? I18n.T("Grand ") : "");
        help = I18n.T("Steal [][]", desired_item.name, Dm.truthy(desired_item.steal_hint) ? Dm.text(": []", desired_item.steal_hint) : ".");
        return TRUE;
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:303
    public override object is_stealable(atom_movable stealing = null)
    {
        return istype(stealing, desired_item.targetitem)
            && !HAS_TRAIT(stealing, TRAIT_ITEM_OBJECTIVE_BLOCKED)
            && Dm.truthy(desired_item.check_special_completion(stealing as obj_item)) ? TRUE : FALSE;
    }
}

// tg: code/modules/antagonists/spy/spy_bounty.dm:319
public partial class datum_spy_bounty_machine : datum_spy_bounty
{
    // tg: code/modules/antagonists/spy/spy_bounty.dm:331
    public override object Destroy(float? force = null)
    {
        original_options_weakrefs.Cut(); // Just in case
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:335
    public override object get_dupe_protection_key(atom_movable stealing = null)
    {
        return target_type;
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:338
    public override async DmTask<object> send_to_black_market(atom_movable thing = null, object had_attack_hand_interaction = null, object was_anchored = null)
    {
        obj_machinery machine = thing as obj_machinery;
        if (machine.circuit_value is not obj_item_circuitboard) // the board instance: circuit_value (_machinery.cs)
        {
            qdel(machine);
            return FALSE;
        }

        obj_item_circuitboard selling = machine.circuit_value;
        turf machine_turf = get_turf(machine);

        // Sell the circuitboard, take the rest apart
        // This (should) handle any mobs inside as well
        await machine.deconstruct(FALSE);
        if (!Dm.truthy(await base.send_to_black_market(selling)))
            return FALSE;

        // Clean up leftover parts from deconstruction
        foreach (obj_structure_frame leftover in Dm.each<obj_structure_frame>(machine_turf))
        {
            qdel(leftover);
            break;
        }
        foreach (obj_item_stock_parts part in Dm.each<obj_item_stock_parts>(machine_turf))
        {
            if (prob(Dm.num(part.rating) * 20))
                continue;
            qdel(part);
        }

        return TRUE;
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:364
    public override async DmTask finish_cleanup(atom_movable stealing = null)
    {
        await (stealing as obj_machinery).dump_inventory_contents();
        await base.finish_cleanup(stealing);
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:368
    public override object init_bounty(datum_spy_bounty_handler handler = null)
    {
        if (target_type == null)
            return FALSE;

        // Blacklisting maintenance in general, as well as any areas that already have a bounty in them.
        DmList blacklisted_areas = typecacheof(typeof(area_station_maintenance)) as DmList;
        foreach (datum_spy_bounty_machine existing_bounty in Dm.each<datum_spy_bounty_machine>(handler.get_all_bounties()))
            blacklisted_areas[existing_bounty.location_type] = TRUE;

        DmList all_possible = Dm.list();
        foreach (obj_machinery found_machine in Dm.each_cast<obj_machinery>(SSmachines.get_machines_by_type_and_subtypes(target_type)))
        {
            if (!Dm.truthy(is_station_level(found_machine.z)) && !Dm.truthy(is_mining_level(found_machine.z)))
                continue;
            area found_machine_area = get_area(found_machine) as area;
            if (Dm.truthy(is_type_in_typecache(found_machine_area, blacklisted_areas)))
                continue;
            if (location_type != null && !istype(found_machine_area, location_type))
                continue;
            if (!Dm.truthy(Dm.bitand(found_machine_area.area_flags, VALID_TERRITORY))) // only steal from valid station areas
                continue;
            Dm.append(ref all_possible, found_machine);
        }

        if (!Dm.truthy(length(all_possible)))
            return FALSE;

        obj_machinery machine = pick_n_take(all_possible) as obj_machinery;
        area machine_area = get_area(machine) as area;
        // Tracks the picked machine, as well as any other machines in the same area
        // (So they can be removed from the room but still count, for clever Spies)
        Dm.append(ref original_options_weakrefs, WEAKREF(machine));
        foreach (obj_machinery other_machine in Dm.each_cast<obj_machinery>(all_possible))
        {
            if (get_area(other_machine) == machine_area)
                Dm.append(ref original_options_weakrefs, WEAKREF(other_machine));
        }

        location_type = machine_area.GetType();
        if (!Dm.truthy(name)) name = I18n.T("[] Burglary", machine.name);
        if (!Dm.truthy(help)) help = I18n.T("Steal \\a [] found in [].", machine, machine_area);
        return TRUE;
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:407
    public override object is_stealable(atom_movable stealing = null)
    {
        if (!istype(stealing, target_type))
            return FALSE;
        if (Dm.@in(WEAKREF(stealing), original_options_weakrefs))
            return TRUE;
        if (istype(get_area(stealing), location_type))
            return TRUE;
        return FALSE;
    }
}

// tg: code/modules/antagonists/spy/spy_bounty.dm:416
public partial class datum_spy_bounty_machine_random : datum_spy_bounty_machine
{
    // tg: code/modules/antagonists/spy/spy_bounty.dm:420
    public override object init_bounty(datum_spy_bounty_handler handler = null)
    {
        DmList options = random_options.Copy();
        foreach (datum_spy_bounty_machine existing_bounty in Dm.each<datum_spy_bounty_machine>(handler.get_all_bounties()))
            Dm.remove(ref options, existing_bounty.target_type);

        foreach (object remaining_option in Dm.each(options))
        {
            if (Dm.truthy(check_dupe(handler, remaining_option, 33)))
                Dm.remove(ref options, remaining_option);
        }

        if (!Dm.truthy(length(options)))
            return FALSE;

        target_type = pick(options) as Type;
        return base.init_bounty(handler);
    }
}

// tg: code/modules/antagonists/spy/spy_bounty.dm:472
public partial class datum_spy_bounty_machine_engineering_emitter : datum_spy_bounty_machine
{
    // tg: code/modules/antagonists/spy/spy_bounty.dm:477
    public override object can_claim(mob user = null)
    {
        return Dm.truthy(Dm.bitand(user.mind?.assigned_role?.departments_bitflags ?? 0, DEPARTMENT_BITFLAG_ENGINEERING)) ? FALSE : TRUE;
    }
}

// tg: code/modules/antagonists/spy/spy_bounty.dm:480
public partial class datum_spy_bounty_machine_random_hard : datum_spy_bounty_machine_random
{
    // tg: code/modules/antagonists/spy/spy_bounty.dm:488
    public override object can_claim(mob user = null) // These would all be too easy with command level access
    {
        return Dm.truthy(Dm.bitand(user.mind?.assigned_role?.departments_bitflags ?? 0, DEPARTMENT_BITFLAG_COMMAND)) ? FALSE : TRUE;
    }
}

/// Subtype for a bounty that targets a specific crew member
// tg: code/modules/antagonists/spy/spy_bounty.dm:498
public partial class datum_spy_bounty_targets_person : datum_spy_bounty
{
    // tg: code/modules/antagonists/spy/spy_bounty.dm:504
    public override object get_dupe_protection_key(atom_movable stealing = null)
    {
        // Prevents the same player from being selected twice, but if they're straight up gone, whatever
        return REF(target_ref.resolve() ?? stealing);
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:508
    public override object can_claim(mob user = null)
    {
        return IS_WEAKREF_OF(user, target_ref) ? FALSE : TRUE;
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:511
    public override object init_bounty(datum_spy_bounty_handler handler = null)
    {
        DmList possible_targets = Dm.list();
        foreach (datum_mind crew_mind in Dm.each_cast<datum_mind>(get_crewmember_minds()))
        {
            // Ideally we want it to be a player, but we don't care if they DC after being selected
            if (crew_mind.current is not mob_living real_target || !Dm.truthy(GET_CLIENT(real_target)))
                continue;
            if (Dm.truthy(check_dupe(handler, REF(real_target), 50)))
                continue;
            if (!Dm.truthy(is_valid_crewmember(real_target)))
                continue;
            Dm.append(ref possible_targets, real_target);
        }

        foreach (datum_spy_bounty_targets_person existing_bounty in Dm.each<datum_spy_bounty_targets_person>(handler.get_all_bounties()))
            Dm.remove(ref possible_targets, existing_bounty.target_ref.resolve());

        if (!Dm.truthy(length(possible_targets)))
            return FALSE;

        mob picked = pick(possible_targets) as mob;
        if (Dm.truthy(target_found(picked)))
        {
            target_ref = WEAKREF(picked) as datum_weakref;
            return TRUE;
        }

        return FALSE;
    }

    /**
     * Ran on every single member of the crew to determine if they are a valid target.
     *
     * * crewmember - The person to check.
     *
     * Returning FALSE will exclude them from the list of possible targets.
     */
    // tg: code/modules/antagonists/spy/spy_bounty.dm:543
    public virtual object is_valid_crewmember(mob crewmember = null)
    {
        return FALSE;
    }

    /**
     * Ran when a valid target is selected for the bounty.
     *
     * * crewmember - The person that was selected as the target.
     *
     * Returning FALSE will stop the bounty from being finalized, this can be used for last minute checks.
     */
    // tg: code/modules/antagonists/spy/spy_bounty.dm:553
    public virtual object target_found(mob crewmember = null)
    {
        return FALSE;
    }
}

/// Subtype for a bounty that targets a specific crew member and a specific item on them
// tg: code/modules/antagonists/spy/spy_bounty.dm:557
public partial class datum_spy_bounty_targets_person_some_item : datum_spy_bounty_targets_person
{
    // tg: code/modules/antagonists/spy/spy_bounty.dm:564
    public override object is_valid_crewmember(mob crewmember = null)
    {
        return crewmember is mob_living_carbon_human && Dm.truthy(find_desired_thing(crewmember as mob_living_carbon_human)) ? TRUE : FALSE;
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:567
    public override object is_stealable(atom_movable stealing = null)
    {
        if (IS_WEAKREF_OF(stealing, target_original_desired_ref))
            return TRUE;
        if (IS_WEAKREF_OF(stealing, target_ref))
        {
            mob_living_carbon_human target = stealing as mob_living_carbon_human;
            if (!Dm.truthy(INCAPACITATED_IGNORING(target, Dm.bitor(INCAPABLE_RESTRAINTS, INCAPABLE_STASIS))))
                return FALSE;
            if (Dm.truthy(find_desired_thing(target)))
                return TRUE;
        }
        return FALSE;
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:578
    public override async DmTask clean_up_stolen_item(atom_movable stealing = null, mob_living spy = null)
    {
        if (IS_WEAKREF_OF(stealing, target_original_desired_ref))
        {
            await base.clean_up_stolen_item(stealing, spy);
            return;
        }

        if (!ishuman(stealing))
        {
            stack_trace(Dm.text("[] called clean_up_stolen_item with something that isn't a human and isn't the original item.", GetType()), "code/modules/antagonists/spy/spy_bounty.dm", 582); // ASSERT
            return;
        }

        do_sparks(2, FALSE, stealing);
        mob_living_carbon_human stolen_from = stealing as mob_living_carbon_human;
        obj_item real_stolen_item = find_desired_thing(stolen_from) as obj_item;
        await stolen_from.Unconscious(10 * SECONDS);
        to_chat(stolen_from, span_warning(I18n.T("You feel something missing where your [] once was.", real_stolen_item.name)));
        await base.clean_up_stolen_item(real_stolen_item, spy);
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:592
    public override object target_found(mob crewmember = null)
    {
        obj_item desired_thing = find_desired_thing(crewmember as mob_living_carbon_human) as obj_item;
        target_original_desired_ref = WEAKREF(desired_thing) as datum_weakref;
        name = I18n.T("[]'s []", crewmember.real_name, desired_thing.name);
        help = I18n.T("Steal [] from []. You can accomplish this via brute force, or by scanning them with your uplink while they are incapacitated.", desired_thing, crewmember.real_name);
        return TRUE;
    }

    /// Finds the desired item type in the target crewmember.
    // tg: code/modules/antagonists/spy/spy_bounty.dm:601
    public virtual object find_desired_thing(mob_living_carbon_human crewmember = null)
    {
        return Dm.locate_type(desired_type, crewmember.get_all_gear());
    }
}

// Steal someone's ID card
// tg: code/modules/antagonists/spy/spy_bounty.dm:605
public partial class datum_spy_bounty_targets_person_some_item_id : datum_spy_bounty_targets_person_some_item
{
    // tg: code/modules/antagonists/spy/spy_bounty.dm:608
    public override object find_desired_thing(mob_living_carbon_human crewmember = null)
    {
        foreach (obj_item_card_id_advanced id in Dm.each<obj_item_card_id_advanced>(crewmember.get_all_gear()))
        {
            if (Dm.eq(id.registered_account?.account_id, crewmember.account_id))
                return id;
        }

        return null;
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:615
    public override object target_found(mob crewmember = null)
    {
        object dot = base.target_found(crewmember);
        name = I18n.T("[]'s ID Card", crewmember.real_name);
        return dot;
    }
}

// Steal someone's PDA
// tg: code/modules/antagonists/spy/spy_bounty.dm:620
public partial class datum_spy_bounty_targets_person_some_item_pda : datum_spy_bounty_targets_person_some_item
{
    // tg: code/modules/antagonists/spy/spy_bounty.dm:623
    public override object find_desired_thing(mob_living_carbon_human crewmember = null)
    {
        foreach (obj_item_modular_computer_pda pda in Dm.each<obj_item_modular_computer_pda>(crewmember.get_all_gear()))
        {
            if (Dm.eq(pda.saved_identification, crewmember.real_name))
                return pda;
        }

        return null;
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:630
    public override object target_found(mob crewmember = null)
    {
        object dot = base.target_found(crewmember);
        name = I18n.T("[]'s PDA", crewmember.real_name);
        return dot;
    }
}

// Steal someone's heirloom
// tg: code/modules/antagonists/spy/spy_bounty.dm:635
public partial class datum_spy_bounty_targets_person_some_item_heirloom : datum_spy_bounty_targets_person_some_item
{
    // tg: code/modules/antagonists/spy/spy_bounty.dm:639
    public override object find_desired_thing(mob_living_carbon_human crewmember = null)
    {
        datum_quirk_item_quirk_family_heirloom quirk = crewmember.get_quirk(typeof(datum_quirk_item_quirk_family_heirloom)) as datum_quirk_item_quirk_family_heirloom;
        return quirk?.heirloom?.resolve();
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:643
    public override object target_found(mob crewmember = null)
    {
        object dot = base.target_found(crewmember);
        name = I18n.T("[]'s heirloom", crewmember.real_name);
        return dot;
    }
}

// Steal a limb or organ off someone
// tg: code/modules/antagonists/spy/spy_bounty.dm:648
public partial class datum_spy_bounty_targets_person_some_item_limb_or_organ : datum_spy_bounty_targets_person_some_item
{
    // tg: code/modules/antagonists/spy/spy_bounty.dm:651
    public override object init_bounty(datum_spy_bounty_handler handler = null)
    {
        desired_type = pick(
            typeof(obj_item_bodypart_arm_left),
            typeof(obj_item_bodypart_arm_right),
            typeof(obj_item_bodypart_leg_left),
            typeof(obj_item_bodypart_leg_right),
            typeof(obj_item_organ_stomach),
            typeof(obj_item_organ_appendix),
            typeof(obj_item_organ_liver),
            typeof(obj_item_organ_eyes)) as Type;
        return base.init_bounty(handler);
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:664
    public override object find_desired_thing(mob_living_carbon_human crewmember = null)
    {
        if (ispath(desired_type, typeof(obj_item_bodypart)))
            return Dm.locate_type(desired_type, crewmember.get_bodyparts());
        if (ispath(desired_type, typeof(obj_item_organ)))
            return Dm.locate_type(desired_type, crewmember.organs);
        return null;
    }
}

// tg: code/modules/antagonists/spy/spy_bounty.dm:671
public partial class datum_spy_bounty_some_bot : datum_spy_bounty
{
    // tg: code/modules/antagonists/spy/spy_bounty.dm:679
    public override object get_dupe_protection_key(atom_movable stealing = null)
    {
        return bot_type;
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:682
    public override async DmTask finish_cleanup(atom_movable stealing = null)
    {
        mob_living_basic_bot bot = stealing as mob_living_basic_bot;
        if (bot.client != null)
        {
            to_chat(bot, span_deadsay(I18n.T("You've been stolen! You are shipped off to the black market and taken apart for spare parts...")));
            bot.investigate_log("was stolen by a spy (and deleted)", INVESTIGATE_DEATHS);
            bot.ghostize();
        }
        await base.finish_cleanup(stealing);
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:689
    public override object init_bounty(datum_spy_bounty_handler handler = null)
    {
        foreach (datum_spy_bounty_some_bot existing_bounty in Dm.each<datum_spy_bounty_some_bot>(handler.get_all_bounties()))
        {
            Type existing_bot_type = existing_bounty.bot_type;
            // ensures we don't get two similar bounties.
            // may occasionally cast a wider net than we'd desire, but it's not that bad.
            if (ispath(bot_type, existing_bot_type.BaseType))
                return FALSE;
        }

        DmList possible_bots = Dm.list();
        foreach (mob_living bot in Dm.each_cast<mob_living>(GLOB.bots_list))
        {
            if (!Dm.truthy(is_station_level(bot.z)) && !Dm.truthy(is_mining_level(bot.z)))
                continue;
            if (!istype(bot, bot_type))
                continue;
            Dm.append(ref possible_bots, bot);
        }

        if (!Dm.truthy(length(possible_bots)))
            return FALSE;

        mob_living picked = pick(possible_bots) as mob_living;
        target_bot_ref = WEAKREF(picked) as datum_weakref;
        if (!Dm.truthy(name)) name = I18n.T("[] Abduction", picked.name);
        if (!Dm.truthy(help)) help = I18n.T("Abduct the station's robot assistant [].", picked.name);
        return TRUE;
    }

    // tg: code/modules/antagonists/spy/spy_bounty.dm:715
    public override object is_stealable(atom_movable stealing = null)
    {
        return IS_WEAKREF_OF(stealing, target_bot_ref) ? TRUE : FALSE;
    }
}

// tg: code/modules/antagonists/spy/spy_bounty.dm:725
public partial class datum_spy_bounty_some_bot_scrubs : datum_spy_bounty_some_bot
{
    // tg: code/modules/antagonists/spy/spy_bounty.dm:742
    public override object can_claim(mob user = null)
    {
        return Dm.truthy(Dm.bitand(user.mind?.assigned_role?.departments_bitflags ?? 0, DEPARTMENT_BITFLAG_MEDICAL)) ? FALSE : TRUE;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/spy/spy_bounty.dm:237  /datum/spy_bounty/objective_item's var/static/list/blacklisted_item_types
    internal DmList datum_spy_bounty_objective_item__blacklisted_item_types;
}
