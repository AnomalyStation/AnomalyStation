// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/heretic_knowledge.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * # Heretic Knowledge
 *
 * The datums that allow heretics to progress and learn new spells and rituals.
 *
 * Heretic Knowledge datums are not singletons - they are instantiated as they
 * are given to heretics, and deleted if the heretic antagonist is removed.
 *
 */
// tg: code/modules/antagonists/heretic/heretic_knowledge.dm:10
[DmPath("/datum/heretic_knowledge")]
public partial class datum_heretic_knowledge : datum
{
    /// The priority of the knowledge. Higher priority knowledge appear higher in the ritual list.
    /// Number itself is completely arbitrary. Does not need to be set for non-ritual knowledge.
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:36
    public float priority = 0;

    /**
     * Called before the knowledge is researched,
     * use this for any checks that should happen before the knowledge is researched.
     * Returns TRUE if the knowledge can be researched, FALSE otherwise.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:59
    public virtual async DmTask<object> pre_research(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        // consider moving this check to a type instead
        if (Dm.truthy(is_final_knowledge) && !Dm.truthy(our_heretic.unlimited_blades))
        {
            object choice = await tgui_alert(user, I18n.T("THIS WILL DISABLE BLADE BREAKING, Are you ready to research this? The blade cap will also be removed."), I18n.T("Get Final Spell?"), Dm.list(I18n.T("Yes"), I18n.T("No")));
            if (!Dm.eq(choice, I18n.T("Yes")))
                return FALSE;
        }
        return TRUE;
    }

    /** Called when the knowledge is first researched.
     * This is only ever called once per heretic.
     *
     * Arguments
     * * user - The heretic who researched something
     * * our_heretic - The antag datum of who researched us. This should never be null.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:74
    public virtual async DmTask on_research(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        if (Dm.truthy(gain_text))
            to_chat(user, span_warning(Dm.text("[]", gain_text)));
        await on_gain(user, our_heretic);
        if (Dm.truthy(is_final_knowledge) && !Dm.truthy(our_heretic.unlimited_blades))
            await our_heretic.disable_blade_breaking();
        our_heretic.SEND_SIGNAL(COMSIG_HERETIC_RESEARCHED_KNOWLEDGE, Dm.list(our_heretic, this));
    }

    /**
     * Called when the knowledge is applied to a mob.
     * This can be called multiple times per heretic,
     * in the case of bodyswap shenanigans.
     *
     * Arguments
     * * user - the heretic which we're applying things to
     * * our_heretic - The antag datum of who gained us. This should never be null.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:93
    public virtual DmTask on_gain(mob user = null, datum_antagonist_heretic our_heretic = null) => DmTask.CompletedTask;

    /**
     * Called when the knowledge is removed from a mob,
     * either due to a heretic being de-heretic'd or bodyswap memery.
     *
     * Arguments
     * * user - the heretic which we're removing things from
     * * our_heretic - The antag datum of who is losing us. This should never be null.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:104
    public virtual DmTask on_lose(mob user = null, datum_antagonist_heretic our_heretic = null) => DmTask.CompletedTask;

    /**
     * Determines if a heretic can actually attempt to invoke the knowledge as a ritual.
     * By default, we can only invoke knowledge with rituals associated.
     *
     * Return TRUE to have the ritual show up in the rituals list, FALSE otherwise.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:113
    public virtual object can_be_invoked(datum_antagonist_heretic invoker = null) => LAZYLEN(required_atoms) > 0 ? TRUE : FALSE;

    /**
     * Special check for rituals.
     * Called before any of the required atoms are checked.
     *
     * If you are adding a more complex summoning,
     * or something that requires a special check
     * that parses through all the atoms,
     * you should override this.
     *
     * Arguments
     * * user - the mob doing the ritual
     * * atoms - a list of all atoms being checked in the ritual.
     * * selected_atoms - an empty list(!) instance passed in by the ritual. You can add atoms to it in this proc.
     * * loc - the turf the ritual's occuring on
     *
     * Returns: TRUE, if the ritual will continue, or FALSE, if the ritual is skipped / cancelled
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:133
    public virtual DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
        => DmTask<object>.FromResult(TRUE);

    /// Used in unit testing to prepare the components for the test
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:137
    public virtual DmTask prepare_atom_for_ritual_test(atom what = null)
    {
        if (what is obj_item item)
            item.item_flags = Dm.num(Dm.bitand(item.item_flags, ~ABSTRACT));
        return DmTask.CompletedTask;
    }

    /**
     * Parses specific items into a more readble form.
     * Can be overriden by knoweldge subtypes.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:146
    public virtual object parse_required_item(object item_path = null, object number_of_things = null)
    {
        // If we need a human, there is a high likelihood we actually need a (dead) body
        float count = Dm.num(number_of_things);
        if (Dm.ispath(item_path, typeof(mob_living_carbon_human)))
            return Dm.text("[] bod[]", number_of_things, count > 1 ? "ies" : "y");
        if (Dm.ispath(item_path, typeof(mob_living)))
            return Dm.text("[] carcass[] of any kind", number_of_things, count > 1 ? "es" : "");
        return Dm.text("[] []\\s", number_of_things, Dm.initial(item_path, (atom p) => p.name));
    }

    /**
     * Used in addition to parse_required_items in parsing requirements into a readable form.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:157
    public virtual object get_extra_requirements() => null;

    /**
     * Called whenever the knowledge's associated ritual is completed successfully.
     *
     * Creates atoms from types in result_atoms.
     * Override this if you want something else to happen.
     * This CAN sleep, such as for summoning rituals which poll for ghosts.
     *
     * Arguments
     * * user - the mob who did the ritual
     * * selected_atoms - an list of atoms chosen as a part of this ritual.
     * * loc - the turf the ritual's occuring on
     *
     * Returns: TRUE, if the ritual should cleanup afterwards, or FALSE, to avoid calling cleanup after.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:174
    public virtual async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        if (Dm.length(result_atoms) == 0)
            return FALSE;

        foreach (Type result in Dm.each<Type>(result_atoms))
        {
            var result_item = await Dm.new_async(result, loc) as atom;
            if (isitem(result_item))
                ADD_TRAIT(result_item, TRAIT_CONTRABAND, INNATE_TRAIT);
        }
        return TRUE;
    }

    /**
     * Called after on_finished_recipe returns TRUE
     * and a ritual was successfully completed.
     *
     * Goes through and cleans up (deletes)
     * all atoms in the selected_atoms list.
     *
     * Remove atoms from the selected_atoms
     * (either in this proc or in on_finished_recipe)
     * to NOT have certain atoms deleted on cleanup.
     *
     * Arguments
     * * selected_atoms - a list of all atoms we intend on destroying.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:198
    public virtual DmTask cleanup_atoms(DmList selected_atoms = null)
    {
        foreach (atom sacrificed in Dm.each<atom>(selected_atoms))
        {
            if (isliving(sacrificed))
                continue;

            Dm.remove(selected_atoms, sacrificed);
            qdel(sacrificed);
        }
        return DmTask.CompletedTask;
    }

    /**
     * Creates the ritual mob and grabs a ghost for it
     *
     * * user - the mob doing the summoning
     * * loc - where the summon is happening
     * * mob_to_summon - either a mob instance or a mob typepath
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:617
    public virtual async DmTask<object> summon_ritual_mob(mob_living user = null, turf loc = null, object mob_to_summon = null)
    {
        mob_living summoned;
        if (isliving(mob_to_summon))
            summoned = mob_to_summon as mob_living;
        else
            summoned = await Dm.new_async(mob_to_summon as Type, loc) as mob_living;
        if (summoned.ai_controller != null)
            await (summoned.ai_controller as datum_ai_controller).force_ai_off();
        // Fade in the summon while the ghost poll is ongoing.
        // Also don't let them mess with the summon while waiting
        summoned.alpha = 0;
        ADD_TRAIT(summoned, TRAIT_NO_TRANSFORM, REF(this));
        summoned.move_resist = MOVE_FORCE_OVERPOWERING;
        animate(summoned, Dm.named("time", 10 * SECONDS), Dm.named("alpha", 155));

        message_admins(Dm.text("A [] is being summoned by [] in [].", summoned.name, ADMIN_LOOKUPFLW(user), ADMIN_COORDJMP(summoned)));
        var chosen_one = await SSpolling.poll_ghosts_for_target(check_jobban: ROLE_HERETIC, poll_time: 10 * SECONDS, checked_target: summoned, ignore_category: poll_ignore_define, alert_pic: summoned, role_name_text: summoned.name) as mob;
        if (chosen_one == null)
        {
            loc.balloon_alert(user, I18n.T("ritual failed, no ghosts!"));
            animate(summoned, Dm.named("time", 0.5f * SECONDS), Dm.named("alpha", 0));
            _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), summoned), 0.6f * SECONDS, file: "code/modules/antagonists/heretic/heretic_knowledge.dm", line: 640); // QDEL_IN
            return FALSE;
        }

        // Ok let's make them an interactable mob now, since we got a ghost
        summoned.alpha = 255;
        REMOVE_TRAIT(summoned, TRAIT_NO_TRANSFORM, REF(this));
        summoned.move_resist = Dm.initial(summoned, (atom_movable p) => p.move_resist);

        summoned.ghostize(FALSE);
        summoned.PossessByPlayer(chosen_one.key);
        if (summoned.ai_controller != null)
            await (summoned.ai_controller as datum_ai_controller).clear_forced_off(); //the client keeps the AI off from here; if they disconnect the AI may take back over

        user.log_message(Dm.text("created a [], controlled by [].", summoned.name, key_name(chosen_one)), LOG_GAME);
        message_admins(Dm.text("[] created a [], [].", ADMIN_LOOKUPFLW(user), summoned.name, ADMIN_LOOKUPFLW(summoned)));

        user.SEND_SIGNAL(COMSIG_HERETIC_SUMMONED_MOB, Dm.list(user, summoned));

        var heretic_monster = await summoned.mind.add_antag_datum(typeof(datum_antagonist_heretic_monster)) as datum_antagonist_heretic_monster;
        await heretic_monster.set_owner(user.mind);

        var summon_objective = Dm.locate_type(typeof(datum_objective_heretic_summon), user.mind.get_all_objectives()) as datum_objective_heretic_summon;
        if (summon_objective != null)
            summon_objective.num_summoned++;

        return TRUE;
    }
}

/**
 * A knowledge subtype that grants the heretic a certain spell.
 */
// tg: code/modules/antagonists/heretic/heretic_knowledge.dm:212
public partial class datum_heretic_knowledge_spell : datum_heretic_knowledge
{
    /// The mob ability of a knowledge whose action is not a spell (Rust Charge), which created_action_ref cannot hold.
    private datum_action_cooldown plain_action;

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:234
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        charges = max_charges;
        if (max_charges != INFINITY)
            desc += Dm.text("<br>Has [] charge\\s[].", max_charges, Dm.truthy(transmute_text) ? ", after which you must recharge the spell" : "");
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:240
    public override object Destroy(float? force = null)
    {
        qdel(created_action_ref);
        created_action_ref = null;
        qdel(plain_action);
        plain_action = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:244
    public override async DmTask on_gain(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        // Added spells are tracked on the body, and not the mind,
        // because we handle heretic mind transfers
        // via the antag datum (on_gain and on_lose).
        // Rust Charge hands out a mob ability, not a spell: it has no charges or spell signals to follow, so it is only granted.
        if (created_action_ref == null && !typeof(datum_action_cooldown_spell).IsAssignableFrom(action_to_add))
        {
            plain_action = await Dm.new_async(action_to_add, this) as datum_action_cooldown;
            await plain_action.Grant(user);
            return;
        }
        created_action_ref ??= await Dm.new_async(action_to_add, this) as datum_action_cooldown_spell;
        await created_action_ref.Grant(user);

        // The spell outlives a body change (the knowledge is lost and gained again), so its own signals are registered again over the old ones.
        RegisterSignal(created_action_ref, COMSIG_ACTION_STATUS_UPDATE, nameof(action_update), TRUE);
        RegisterSignal(created_action_ref, COMSIG_QDELETING, nameof(action_delete), TRUE);
        RegisterSignal(created_action_ref, COMSIG_SPELL_CAN_CAST_CHECK, nameof(spell_check), TRUE);

        RegisterSignals(user, Dm.list(COMSIG_MOB_BEFORE_SPELL_CAST, COMSIG_MOB_SPELL_ACTIVATED), nameof(check_charges));
        if (created_action_ref is datum_action_cooldown_spell_pointed_projectile)
            RegisterSignal(user, COMSIG_MOB_SPELL_PROJECTILE, nameof(deduct_charge));
        else if (created_action_ref is datum_action_cooldown_spell_touch)
            RegisterSignal(user, COMSIG_SPELL_TOUCH_SPELL_ACTUALLY_CAST, nameof(deduct_charge));
        else
            RegisterSignal(user, COMSIG_MOB_AFTER_SPELL_CAST, nameof(deduct_charge));

        await update_charge_counter();
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:265
    public override async DmTask on_lose(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        if (plain_action != null)
        {
            qdel(plain_action);
            plain_action = null;
            return;
        }
        if (created_action_ref?.owner == user)
            await created_action_ref.Remove(user);

        UnregisterSignal(user, Dm.list(
            COMSIG_SPELL_CAN_CAST_CHECK,
            COMSIG_MOB_SPELL_ACTIVATED,
            COMSIG_MOB_AFTER_SPELL_CAST,
            COMSIG_MOB_BEFORE_SPELL_CAST,
            COMSIG_MOB_SPELL_PROJECTILE,
            COMSIG_SPELL_TOUCH_SPELL_ACTUALLY_CAST));
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:278
    public override object can_be_invoked(datum_antagonist_heretic invoker = null)
    {
        if (LAZYLEN(required_atoms) == 0)
            return FALSE;
        if (created_action_ref?.owner != invoker.owner?.current)
            return FALSE;
        if (charges >= max_charges)
            return FALSE;
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:287
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        await add_charges(ceil(max_charges * recharge_amount));
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:291
    public virtual void action_update(datum_action source = null, atom_movable_screen_movable_action_button button = null, params object[] __extra)
    {
        if (charge_maptext != null)
            button.cut_overlay(charge_maptext);

        if (charges >= 100)
            return;
        if (source.owner != null)
        {
            if (Dm.truthy(GET_HERETIC(source.owner)?.ascended))
                return;
        }

        charge_maptext ??= Dm.@new<mutable_appearance>();
        charge_maptext.maptext_x = 4;
        charge_maptext.maptext_y = 20;
        charge_maptext.maptext = MAPTEXT(Dm.text("[]", charges));
        button.add_overlay(charge_maptext);
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:310
    public virtual void action_delete(datum_action source = null)
    {
        created_action_ref = null; // shouldn't happen...
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:314
    public virtual object spell_check(datum_action the_spell = null, object feedback = null)
    {
        if (the_spell != created_action_ref || the_spell.owner == null)
            return NONE;
        if (Dm.truthy(has_charges(the_spell.owner as mob_living)))
            return NONE;
        if (Dm.truthy(GET_HERETIC(the_spell.owner)?.ascended))
            return NONE;

        if (Dm.truthy(feedback))
            to_chat(the_spell.owner, span_mansus(I18n.T("You don't have enough charges to cast this spell!")));
        return SPELL_CANCEL_CAST;
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:329
    public virtual object check_charges(mob_living source = null, datum_action_cooldown the_spell = null)
    {
        if (the_spell != created_action_ref)
            return NONE;
        if (Dm.truthy(has_charges(source)))
            return NONE;
        if (Dm.truthy(GET_HERETIC(source)?.ascended))
            return NONE;

        to_chat(source, span_mansus(I18n.T("You don't have enough charges to cast this spell! []", transmute_text)));
        return SPELL_CANCEL_CAST;
    }

    /// Checks if we have enough charges to cast the spell
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:344
    public virtual object has_charges(mob_living user = null) => charges > 0 ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:347
    public virtual void deduct_charge(mob_living source = null, datum_action_cooldown the_spell = null)
    {
        if (the_spell != created_action_ref)
            return;
        if (!Dm.truthy(should_deduct_charge(source)))
            return;
        if (Dm.truthy(GET_HERETIC(source)?.ascended))
            return;

        Waiting.NoSleep(remove_charges(1));
    }

    /// Checks if casting the spell should deduct a charge
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:361
    public virtual object should_deduct_charge(mob_living user = null) => TRUE;

    /// Add a number of charges, optionally bypassing the cap
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:365
    public virtual async DmTask<object> add_charges(object num = null, float? uncapped = null)
    {
        float amount = Dm.num(num);
        if (amount <= 0)
            return FALSE;

        float pre_charge_value = charges;
        if (Dm.truthy(uncapped ?? FALSE))
            charges += amount;
        else
            charges = min(charges + amount, max_charges);
        await update_charge_counter();
        return charges != pre_charge_value ? TRUE : FALSE;
    }

    /// Remove a number of charges (down to 0)
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:378
    public virtual async DmTask<object> remove_charges(object num = null)
    {
        float amount = Dm.num(num);
        if (amount <= 0)
            return FALSE;

        float pre_charge_value = charges;
        charges = max(charges - amount, 0);
        await update_charge_counter();
        if (charges <= 0 && created_action_ref.owner?.click_intercept == created_action_ref)
            await created_action_ref.unset_click_ability(created_action_ref.owner, refund_cooldown: FALSE);
        return charges != pre_charge_value ? TRUE : FALSE;
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:389
    public virtual async DmTask update_charge_counter()
    {
        if (created_action_ref != null)
            await created_action_ref.build_all_button_icons(UPDATE_BUTTON_STATUS);
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:392
    public override async DmTask<object> vv_edit_var(object var_name = null, object var_value = null)
    {
        object result = await base.vv_edit_var(var_name, var_value);
        if (Dm.eq(var_name, nameof(charges)) || Dm.eq(var_name, nameof(max_charges)))
            await update_charge_counter();
        return result;
    }
}

/**
 * A knowledge subtype for knowledge that can only
 * have a limited amount of its resulting atoms
 * created at once.
 */
// tg: code/modules/antagonists/heretic/heretic_knowledge.dm:403
public partial class datum_heretic_knowledge_limited_amount : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:411
    public override object Destroy(float? force = null)
    {
        created_items?.Cut(); // LAZYCLEARLIST
        created_items = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:415
    public override DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        var our_heretic = GET_HERETIC(user);
        if (our_heretic != null && Dm.truthy(our_heretic.unlimited_blades))
        {
            if (Dm.length(Dm.bitand(result_atoms, typesof(typeof(obj_item_melee_sickly_blade)))) > 0)
                return DmTask<object>.FromResult(TRUE);
        }

        foreach (datum_weakref @ref in Dm.each<datum_weakref>(created_items))
        {
            object real_thing = @ref.resolve();
            if (QDELETED(real_thing))
            {
                created_items.Remove(@ref); // LAZYREMOVE
                if (created_items.len == 0)
                    created_items = null;
            }
        }

        if (LAZYLEN(created_items) >= limit)
        {
            loc.balloon_alert(user, I18n.T("ritual failed, at limit!"));
            return DmTask<object>.FromResult(FALSE);
        }

        return DmTask<object>.FromResult(TRUE);
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:432
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        var our_heretic = GET_HERETIC(user);
        foreach (Type result in Dm.each<Type>(result_atoms))
        {
            var created_thing = await Dm.new_async(result, loc) as datum;
            created_items ??= Dm.list();
            Dm.append(created_items, WEAKREF(created_thing));
            if (Dm.truthy(trackable_items) && our_heretic != null)
            {
                our_heretic.tracked_items ??= Dm.list();
                Dm.append(our_heretic.tracked_items, WEAKREF(created_thing));
            }
        }

        return TRUE;
    }
}

/**
 * A knowledge subtype for limited_amount knowledge
 * used for base knowledge (the ones that make blades)
 * Grants your path-relevant grasp upgrade, passive and grasp mark
 *
 * A heretic can only learn one /starting type knowledge,
 * and their ascension depends on whichever they chose.
 */
// tg: code/modules/antagonists/heretic/heretic_knowledge.dm:451
public partial class datum_heretic_knowledge_limited_amount_starting : datum_heretic_knowledge_limited_amount
{
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:461
    public override async DmTask on_research(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_research(user, our_heretic);
        foreach (Type column_path in Dm.each<Type>(subtypesof(typeof(datum_heretic_knowledge_tree_column))))
        {
            if (!Dm.eq(Dm.initial(column_path, (datum_heretic_knowledge_tree_column p) => p.route), ((DmList)our_heretic.researched_knowledge[type])[HKT_ROUTE]))
                continue;
            our_heretic.heretic_path = await Dm.new_async(column_path) as datum_heretic_knowledge_tree_column;
        }
        if (our_heretic.heretic_path == null)
        {
            // If we don't have a path, we can't continue.
            to_chat(user, span_warning(I18n.T("Oh shit, something broke, no path found!")));
            stack_trace(Dm.text("failed to find valid path [] from researching []", ((our_heretic.heretic_shops[HERETIC_KNOWLEDGE_TREE] as DmList)?[type] as DmList)?[HKT_ROUTE], this), "code/modules/antagonists/heretic/heretic_knowledge.dm", 469);
            return;
        }
        SSblackbox.record_feedback("tally", "heretic_path_taken", 1, our_heretic.heretic_path.route);
        our_heretic.update_heretic_aura();
        our_heretic.generate_heretic_research_tree();
        determine_drafted_knowledge(
            our_heretic.heretic_path.route,
            our_heretic.heretic_shops[HERETIC_KNOWLEDGE_TREE] as DmList,
            our_heretic.heretic_shops[HERETIC_KNOWLEDGE_SHOP] as DmList,
            our_heretic.heretic_shops[HERETIC_KNOWLEDGE_DRAFT] as DmList);
        SEND_SIGNAL(COMSIG_HERETIC_SHOP_SETUP, Dm.list(this));
        if (Dm.truthy(our_heretic.give_objectives))
        {
            our_heretic.forge_primary_objectives();
            await our_heretic.owner.announce_objectives();
        }
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:486
    public override async DmTask on_gain(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        RegisterSignals(user, Dm.list(COMSIG_HERETIC_MANSUS_GRASP_ATTACK, COMSIG_LIONHUNTER_ON_HIT), nameof(on_mansus_grasp));
        RegisterSignal(user, COMSIG_HERETIC_BLADE_ATTACK, nameof(on_eldritch_blade));
        if (user is mob_living living_user)
            await living_user.apply_status_effect(eldritch_passive);
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:493
    public override DmTask on_lose(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        UnregisterSignal(user, Dm.list(COMSIG_HERETIC_MANSUS_GRASP_ATTACK, COMSIG_HERETIC_BLADE_ATTACK));
        if (user is mob_living living_user)
            living_user.remove_status_effect(eldritch_passive);
        return DmTask.CompletedTask;
    }

    /**
     * Signal proc for [COMSIG_HERETIC_MANSUS_GRASP_ATTACK].
     *
     * Whenever we cast mansus grasp on someone, apply our mark.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:504
    public virtual object on_mansus_grasp(mob_living source = null, mob_living target = null)
    {
        Waiting.NoSleep(create_mark(source, target));
        return null;
    }

    /**
     * Signal proc for [COMSIG_HERETIC_BLADE_ATTACK].
     *
     * Whenever we attack someone with our blade, attempt to trigger any marks on them.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:515
    public virtual void on_eldritch_blade(mob_living source = null, mob_living target = null, obj_item_melee_sickly_blade blade = null)
    {
        if (!isliving(target))
            return;
        Waiting.NoSleep(trigger_mark(source, target));
    }

    /**
     * Creates the mark status effect on our target.
     * This proc handles the instatiate and the application of the station effect,
     * and returns the /datum/status_effect instance that was made.
     *
     * Can be overriden to set or pass in additional vars of the status effect.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:529
    public virtual async DmTask<object> create_mark(mob_living source = null, mob_living target = null)
    {
        if (Dm.eq(target.stat, DEAD))
            return null;
        return await target.apply_status_effect(mark_type);
    }

    /**
     * Handles triggering the mark on the target.
     *
     * If there is no mark, returns FALSE. Returns TRUE if a mark was triggered.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:539
    public virtual async DmTask<object> trigger_mark(mob_living source = null, mob_living target = null)
    {
        if (target.has_status_effect(typeof(datum_status_effect_eldritch)) is not datum_status_effect_eldritch mark)
            return FALSE;

        await mark.on_effect();
        return TRUE;
    }

    // tg kept: void_lore.dm declares this on the base starting knowledge, not on the void's, so every path's starting knowledge
    // names it in the codex and the research window.
    // tg: code/modules/antagonists/heretic/knowledge/void_lore.dm:65
    public override object get_extra_requirements() => I18n.T("a sub-zero environment");
}

/**
 * A knowledge subtype for heretic knowledge that
 * upgrades their sickly blade, either on melee or range.
 *
 * A heretic can only learn one /blade_upgrade type knowledge.
 */
// tg: code/modules/antagonists/heretic/heretic_knowledge.dm:554
public partial class datum_heretic_knowledge_blade_upgrade : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:557
    public override DmTask on_gain(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        RegisterSignal(user, COMSIG_HERETIC_BLADE_ATTACK, nameof(on_eldritch_blade));
        RegisterSignal(user, COMSIG_HERETIC_RANGED_BLADE_ATTACK, nameof(on_ranged_eldritch_blade));
        return DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:561
    public override DmTask on_lose(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        UnregisterSignal(user, Dm.list(COMSIG_HERETIC_BLADE_ATTACK, COMSIG_HERETIC_RANGED_BLADE_ATTACK));
        return DmTask.CompletedTask;
    }

    /**
     * Signal proc for [COMSIG_HERETIC_BLADE_ATTACK].
     *
     * Apply any melee effects from hitting someone with our blade.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:570
    public virtual void on_eldritch_blade(mob_living source = null, mob_living target = null, obj_item_melee_sickly_blade blade = null)
    {
        Waiting.NoSleep(do_melee_effects(source, target, blade));
    }

    /**
     * Signal proc for [COMSIG_HERETIC_RANGED_BLADE_ATTACK].
     *
     * Apply any ranged effects from hitting someone with our blade.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:580
    public virtual object on_ranged_eldritch_blade(mob_living source = null, mob_living target = null, obj_item_melee_sickly_blade blade = null)
    {
        Waiting.NoSleep(do_ranged_effects(source, target, blade));
        return null;
    }

    /**
     * Overridable proc that invokes special effects
     * whenever the heretic attacks someone in melee with their heretic blade.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:589
    public virtual DmTask do_melee_effects(mob_living source = null, mob_living target = null, obj_item_melee_sickly_blade blade = null) => DmTask.CompletedTask;

    /**
     * Overridable proc that invokes special effects
     * whenever the heretic clicks on someone at range with their heretic blade.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:596
    public virtual DmTask do_ranged_effects(mob_living source = null, atom target = null, obj_item_melee_sickly_blade blade = null) => DmTask.CompletedTask;
}

/**
 * A knowledge subtype lets the heretic summon a monster with the ritual.
 */
// tg: code/modules/antagonists/heretic/heretic_knowledge.dm:603
public partial class datum_heretic_knowledge_summon : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:607
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
        => await summon_ritual_mob(user, loc, mob_to_summon);
}

/**
 * A subtype of knowledge that generates random ritual components.
 */
// tg: code/modules/antagonists/heretic/heretic_knowledge.dm:668
public partial class datum_heretic_knowledge_knowledge_ritual : datum_heretic_knowledge
{
    /// The amount of knowledge points the knowledge ritual gives on success.
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:665  #define KNOWLEDGE_RITUAL_POINTS 4
    private const float KNOWLEDGE_RITUAL_POINTS = 4;

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:680  var/static/list/potential_organs
    private static DmList potential_organs => TgState.Current.datum_heretic_knowledge_knowledge_ritual__potential_organs ??= Dm.list(
        typeof(obj_item_organ_appendix),
        typeof(obj_item_organ_tail),
        typeof(obj_item_organ_eyes),
        typeof(obj_item_organ_tongue),
        typeof(obj_item_organ_ears),
        typeof(obj_item_organ_heart),
        typeof(obj_item_organ_liver),
        typeof(obj_item_organ_stomach),
        typeof(obj_item_organ_lungs));

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:692  var/static/list/potential_easy_items
    private static DmList potential_easy_items => TgState.Current.datum_heretic_knowledge_knowledge_ritual__potential_easy_items ??= Dm.list(
        typeof(obj_item_shard),
        typeof(obj_item_flashlight_flare_candle),
        typeof(obj_item_book),
        typeof(obj_item_pen),
        typeof(obj_item_paper),
        typeof(obj_item_toy_crayon),
        typeof(obj_item_flashlight),
        typeof(obj_item_clipboard));

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:703  var/static/list/potential_uncommoner_items
    private static DmList potential_uncommoner_items => TgState.Current.datum_heretic_knowledge_knowledge_ritual__potential_uncommoner_items ??= Dm.list(
        typeof(obj_item_restraints_handcuffs_cable_zipties),
        typeof(obj_item_melee_baton),
        typeof(obj_item_circular_saw),
        typeof(obj_item_scalpel),
        typeof(obj_item_clothing_gloves_color_yellow),
        typeof(obj_item_clothing_glasses_sunglasses));

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:680
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        required_atoms = Dm.list();
        // 1 Organ, 1 Easy, 1 Hard
        Dm.append_at(required_atoms, pick(potential_organs), 1);
        Dm.append_at(required_atoms, pick(potential_easy_items), 1);
        Dm.append_at(required_atoms, pick(potential_uncommoner_items), 1);
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:720
    public override async DmTask on_research(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_research(user, our_heretic);

        DmList requirements_string = Dm.list();

        to_chat(user, span_mansus(I18n.T("The [] requires the following:", name)));
        foreach (Type path in Dm.each<Type>(required_atoms))
        {
            float amount_needed = Dm.num(required_atoms[path]);
            object path_name = Dm.initial(path, (atom p) => p.name);
            to_chat(user, span_hypnophrase(Dm.text("[] []\\s...", amount_needed, path_name)));
            Dm.append(requirements_string, Dm.text("[][]\\s", amount_needed == 1 ? "" : Dm.text("[] ", amount_needed), path_name));
        }

        to_chat(user, span_mansus(I18n.T("Completing it will reward you [] knowledge points. You can check the knowledge in your Researched Knowledge to be reminded.", KNOWLEDGE_RITUAL_POINTS)));

        transmute_text = I18n.T("Transmute [].", english_list(requirements_string));
        desc = I18n.T("Rewards you with [] bonus knowledge points.", KNOWLEDGE_RITUAL_POINTS);
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:736
    public override object can_be_invoked(datum_antagonist_heretic invoker = null) => !Dm.truthy(was_completed) ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:739
    public override DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
        => DmTask<object>.FromResult(!Dm.truthy(was_completed) ? TRUE : FALSE);

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:742
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        var our_heretic = GET_HERETIC(user);
        await our_heretic.adjust_knowledge_points(KNOWLEDGE_RITUAL_POINTS);
        was_completed = TRUE;

        to_chat(user, span_boldnotice(I18n.T("[] completed!", name)));
        to_chat(user, span_hypnophrase(span_big(Dm.text("[]", pick_list(HERETIC_INFLUENCE_FILE, "drain_message")))));
        desc += I18n.T(" (Completed!)");
        log_heretic_knowledge(Dm.text("[] completed a [] at [].", key_name(user), name, round_timestamp()));
        user.add_mob_memory(typeof(datum_memory_heretic_knowledge_ritual));
        our_heretic.SEND_SIGNAL(COMSIG_HERETIC_PASSIVE_UPGRADE_FINAL, Dm.list(our_heretic));
        return TRUE;
    }
}

/**
 * The special final tier of knowledges that unlocks ASCENSION.
 */
// tg: code/modules/antagonists/heretic/heretic_knowledge.dm:761
public partial class datum_heretic_knowledge_ultimate : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:774
    public override async DmTask on_research(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_research(user, our_heretic);
        float total_points = 0;
        foreach (object knowledge in Dm.each<object>(our_heretic.researched_knowledge))
            total_points += Dm.num((our_heretic.researched_knowledge[knowledge] as DmList)[HKT_COST]);

        log_heretic_knowledge(Dm.text("[] gained knowledge of their final ritual at []. They have [] knowledge nodes researched, totalling [] points and have sacrificed [] people ([] of which were high value)",
            key_name(user), round_timestamp(), our_heretic.researched_knowledge.len, total_points, our_heretic.total_sacrifices, our_heretic.high_value_sacrifices));
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:785
    public override object can_be_invoked(datum_antagonist_heretic invoker = null)
    {
        if (Dm.truthy(invoker.ascended))
            return FALSE;

        if (!Dm.eq(invoker.can_ascend(), HERETIC_CAN_ASCEND))
            return FALSE;

        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:794
    public override DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        var heretic_datum = GET_HERETIC(user);
        if (!Dm.truthy(can_be_invoked(heretic_datum)))
            return DmTask<object>.FromResult(FALSE);

        // Remove all non-dead humans from the atoms list.
        // (We only want to sacrifice dead folk.)
        foreach (mob_living_carbon_human sacrifice in Dm.each<mob_living_carbon_human>(atoms))
        {
            if (!Dm.truthy(is_valid_sacrifice(sacrifice)))
                Dm.remove(atoms, sacrifice);
        }

        // All the non-dead humans are removed in this proc.
        // We handle checking if we have enough humans in the ritual itself.
        return DmTask<object>.FromResult(TRUE);
    }

    /**
     * Checks if the passed human is a valid sacrifice for our ritual.
     */
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:812
    public virtual object is_valid_sacrifice(mob_living_carbon_human sacrifice = null)
        => Dm.eq(sacrifice.stat, DEAD) && !HAS_TRAIT(sacrifice, TRAIT_LESSER_HUMANOID) ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:815
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        var heretic_datum = GET_HERETIC(user);
        heretic_datum.ascended = TRUE;
        // In case we skipped ritual of knowledge
        heretic_datum.SEND_SIGNAL(COMSIG_HERETIC_PASSIVE_UPGRADE_FINAL, Dm.list(heretic_datum));

        // Show the cool red gradiant in our UI
        await heretic_datum.update_static_data(user);

        MODIFY_PHYSIOLOGY(user, BRUTE, 0.5f);
        MODIFY_PHYSIOLOGY(user, BURN, 0.5f);

        SSblackbox.record_feedback("tally", "heretic_ascended", 1, heretic_datum.heretic_path.route);
        log_heretic_knowledge(Dm.text("[] completed their final ritual at [].", key_name(user), round_timestamp()));
        notify_ghosts(
            I18n.T("[] has completed an ascension ritual!", user.real_name),
            source: user,
            header: I18n.T("A Heretic is Ascending!"));
        priority_announce(
            text: replacetext(replacetext(announcement_text, "%NAME%", user.real_name), "%SPOOKY%", "/proc/" + nameof(GlobalProcs.generate_heretic_text)),
            title: generate_heretic_text(),
            sound: announcement_sound,
            color_override: "pink");

        if (datum_controller_subsystem_shuttle.EMERGENCY_IDLE_OR_RECALLED())
            SSshuttle.call_evac_shuttle("Critical reality rupture detected on supranatural casuality long-range scanners. Mass crew casualty and possible station destruction determined to be beyond acceptable probability. Priority evacuation shuttle dispatched.");
        SSshuttle.emergency_no_recall = TRUE;

        if (ascension_achievement != null)
            user.client?.give_award(ascension_achievement, user);
        heretic_datum.rust_strength = RUST_RESISTANCE_ORGANIC; // Ascended heretics can rust whatever they want (below RUST_RESISTANCE_ABSOLUTE)
        await user.apply_status_effect(typeof(datum_status_effect_desensitized), type, DESENSITIZED_THRESHOLD * 0.4f);
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:852
    public override async DmTask cleanup_atoms(DmList selected_atoms = null)
    {
        foreach (mob_living_carbon_human sacrifice in Dm.each<mob_living_carbon_human>(selected_atoms))
        {
            Dm.remove(selected_atoms, sacrifice);
            await sacrifice.gib(DROP_ALL_REMAINS);
        }

        await base.cleanup_atoms(selected_atoms);
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/heretic/heretic_knowledge.dm:680-710  the knowledge ritual's var/static lists
    internal DmList datum_heretic_knowledge_knowledge_ritual__potential_organs;
    internal DmList datum_heretic_knowledge_knowledge_ritual__potential_easy_items;
    internal DmList datum_heretic_knowledge_knowledge_ritual__potential_uncommoner_items;
}
