// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/transmutation_rune.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// The heretic's rune, which they use to complete transmutation rituals.
// tg: code/modules/antagonists/heretic/transmutation_rune.dm:2
public partial class obj_effect_heretic_rune : obj_effect
{
    // tg: code/modules/antagonists/heretic/transmutation_rune.dm:15
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object result = base.Initialize(mapload, __extra);
        image silicon_image = image(icon: Dm.resource("icons/effects/eldritch.dmi"), icon_state: null, loc: this);
        silicon_image.@override = TRUE;
        add_alt_appearance(typeof(datum_atom_hud_alternate_appearance_basic_silicons), "heretic_rune", silicon_image);
        ADD_TRAIT(this, TRAIT_MOPABLE, INNATE_TRAIT);
        return result;
    }

    // tg: code/modules/antagonists/heretic/transmutation_rune.dm:22
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        var result = await base.examine(user, __extra) as DmList;
        if (!IS_HERETIC(user))
            return result;

        Dm.append(result, span_notice(I18n.T("Allows you to transmute objects by invoking the rune after collecting the prerequisites overhead.")));
        Dm.append(result, span_notice(I18n.T("You can use your <i>Mansus Grasp</i> on the rune to remove it.")));
        return result;
    }

    // tg: code/modules/antagonists/heretic/transmutation_rune.dm:30
    public override async DmTask<object> attack_paw(mob user = null, DmList modifiers = null)
        => await attack_hand(user, modifiers);

    // tg: code/modules/antagonists/heretic/transmutation_rune.dm:33
    public override async DmTask<object> can_interact(mob user = null, float? require_adjacent_turf = null)
    {
        object result = await base.can_interact(user, require_adjacent_turf);
        if (!Dm.truthy(result))
            return result;
        if (!IS_HERETIC(user))
            return FALSE;
        if (Dm.truthy(is_in_use))
            return FALSE;
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/transmutation_rune.dm:43
    public override async DmTask<object> interact(mob user = null, params object[] __extra)
    {
        await base.interact(user);
        Waiting.Detach(try_rituals(user as mob_living));
        return TRUE;
    }

    /**
     * Attempt to begin a ritual, giving them an input list to chose from.
     * Also ensures is_in_use is enabled and disabled before and after.
     */
    // tg: code/modules/antagonists/heretic/transmutation_rune.dm:52
    public virtual async DmTask try_rituals(mob_living user = null)
    {
        is_in_use = TRUE;

        var heretic_datum = GET_HERETIC(user);
        var rituals = heretic_datum.get_rituals() as DmList;
        if (Dm.length(rituals) == 0)
        {
            loc.balloon_alert(user, I18n.T("no rituals available!"));
            is_in_use = FALSE;
            return;
        }

        DmList ritual_radial = Dm.list();
        DmList ritual_to_name = Dm.list();
        foreach (datum_heretic_knowledge ritual in Dm.each<datum_heretic_knowledge>(rituals))
        {
            string ritual_info = "";
            DmList ritual_requirements = Dm.list();
            foreach (object req_type in Dm.each<object>(ritual.required_atoms))
            {
                object req_amount = ritual.required_atoms[req_type];
                if (req_type is DmList req_type_list)
                {
                    DmList req_text_list = Dm.list();
                    foreach (object possible_type in Dm.each<object>(req_type_list))
                        Dm.append(req_text_list, ritual.parse_required_item(possible_type, req_amount));
                    Dm.append(ritual_requirements, english_list(req_text_list, and_text: " or "));
                }
                else
                    Dm.append(ritual_requirements, ritual.parse_required_item(req_type, req_amount));
            }

            // a list or a single line of text (DM's length() counts both)
            object extra_requirements = ritual.get_extra_requirements();
            if (Dm.length(extra_requirements) > 0)
                Dm.append(ritual_requirements, extra_requirements);

            if (Dm.length(ritual_requirements) > 0)
                ritual_info = Dm.text("Requires: []", english_list(ritual_requirements));

            var ritual_icon_info = heretic_datum.get_icon_of_knowledge(ritual.type) as DmList;
            icon ritual_icon = Dm.icon(ritual_icon_info["icon"], ritual_icon_info["state"], ritual_icon_info["dir"], ritual_icon_info["frame"]);
            image ritual_background = image(icon: Dm.resource("icons/ui_icons/antags/heretic/knowledge.dmi"), icon_state: (heretic_datum.researched_knowledge[ritual.type] as DmList)[HKT_UI_BGR]);

            image ritual_image = image(ritual_icon);
            Dm.append(ritual_image.underlays, ritual_background);

            var choice = Dm.@new<datum_radial_menu_choice>();
            choice.name = ritual.name;
            choice.info = ritual_info;
            choice.image = ritual_image;
            ritual_radial[ritual.name] = choice;
            ritual_to_name[ritual.name] = ritual;
        }

        object chosen = await show_radial_menu(user, loc, ritual_radial, radius: 48, require_near: TRUE);
        if (!Dm.truthy(chosen) || ritual_to_name[chosen] is not datum_heretic_knowledge chosen_ritual || QDELETED(this) || QDELETED(user) || QDELETED(heretic_datum))
        {
            is_in_use = FALSE;
            return;
        }

        await do_ritual(user, chosen_ritual);
        is_in_use = FALSE;
    }

    /**
     * Attempt to invoke a ritual from the past list of knowledges.
     *
     * Arguments
     * * user - the heretic / the person who invoked the rune
     * * knowledge_list - a non-assoc list of heretic_knowledge datums.
     *
     * returns TRUE if any rituals passed succeeded, FALSE if they all failed.
     */
    // tg: code/modules/antagonists/heretic/transmutation_rune.dm:122
    public virtual async DmTask<object> do_ritual(mob_living user = null, datum_heretic_knowledge ritual = null)
    {
        // Collect all nearby valid atoms over the rune for processing in rituals.
        DmList atoms_in_range = Dm.list();
        foreach (atom close_atom in Dm.each<atom>(range(1, this)))
        {
            if (!ismovable(close_atom))
                continue;
            if (close_atom is obj_item close_item && Dm.truthy(Dm.bitand(close_item.item_flags, ABSTRACT))) //woops sacrificed your own head
                continue;
            if (Dm.truthy(close_atom.invisibility))
                continue;
            if (close_atom == user)
                continue;

            Dm.append(atoms_in_range, close_atom);
        }

        // A copy of our requirements list.
        // We decrement the values of to determine if enough of each key is present.
        DmList requirements_list = ritual.required_atoms.Copy();
        DmList banned_atom_types = ritual.banned_atom_types.Copy();
        // A list of all atoms we've selected to use in this recipe.
        DmList selected_atoms = Dm.list();

        // Do the snowflake check to see if we can continue or not.
        // selected_atoms is passed and can be modified by this proc.
        if (!Dm.truthy(await ritual.recipe_snowflake_check(user, atoms_in_range, selected_atoms, loc as turf)))
            return FALSE;

        DmList stack_reqs = Dm.list();

        // Now go through all our nearby atoms and see which are good for our ritual.
        foreach (atom nearby_atom in Dm.each<atom>(atoms_in_range))
        {
            // Go through all of our required atoms
            foreach (object req_type in Dm.each<object>(requirements_list))
            {
                // We already have enough of this type, skip
                if (Dm.num(requirements_list[req_type]) <= 0)
                    continue;
                // If req_type is a list of types, check all of them for one match.
                if (req_type is DmList)
                {
                    if (!Dm.truthy(is_type_in_list(nearby_atom, (DmList)req_type)))
                        continue;
                }
                else if (!Dm.istype(nearby_atom, req_type as Type))
                    continue;
                // if list has items, check if the strict type is banned.
                if (Dm.length(banned_atom_types) > 0 && Dm.@in(nearby_atom.type, banned_atom_types))
                    continue;
                // If it's a stack, we gotta see if it has more than one inside,
                // as our requirements may want more than one item of a stack
                // It's also important that we split the required amount from the stack and add that
                // to the selected_atoms AFTERWARD so we don't change anything if the reqs aren't met.
                if (nearby_atom is obj_item_stack picked_stack)
                {
                    if (!Dm.truthy(stack_reqs[req_type]))
                        stack_reqs[req_type] = requirements_list[req_type];
                    requirements_list[req_type] = Dm.num(requirements_list[req_type]) - Dm.num(min(picked_stack.amount, Dm.num(requirements_list[req_type])));
                }
                // Otherwise, just add the mark down the item as fulfilled x1
                else
                {
                    requirements_list[req_type] = Dm.num(requirements_list[req_type]) - 1;
                    // This item is a valid type. Add it to our selected atoms list.
                    Dm.combine(selected_atoms, nearby_atom);
                }
            }
        }

        // All of the atoms have been checked, let's see if the ritual was successful
        DmList what_are_we_missing = Dm.list();
        foreach (object req_type in Dm.each<object>(requirements_list))
        {
            object fulfilled_amount = requirements_list[req_type];
            // <= 0 means it's fulfilled, skip
            if (Dm.num(fulfilled_amount) <= 0)
                continue;

            // > 0 means it's unfilfilled - the ritual has failed, we should tell them why
            // Lets format the thing they're missing and put it into our list
            if (req_type is DmList req_type_list)
            {
                DmList req_text_list = Dm.list();
                foreach (object possible_type in Dm.each<object>(req_type_list))
                    Dm.append(req_text_list, ritual.parse_required_item(possible_type, fulfilled_amount));
                Dm.append(what_are_we_missing, english_list(req_text_list, and_text: " or "));
            }
            else
                Dm.append(what_are_we_missing, ritual.parse_required_item(req_type, fulfilled_amount));
        }

        if (Dm.length(what_are_we_missing) > 0)
        {
            // Let them know it screwed up
            loc.balloon_alert(user, I18n.T("ritual failed, missing components!"));
            // Then let them know what they're missing
            to_chat(user, span_mansus(I18n.T("You are missing [] in order to complete the ritual \"[]\".", english_list(what_are_we_missing), ritual.name)));
            return FALSE;
        }

        //Everything's good, proceed and collect from the available stacks what's needed if needed.
        if (Dm.length(stack_reqs) > 0)
        {
            foreach (obj_item_stack nearby_stack in Dm.each<obj_item_stack>(atoms_in_range))
            {
                foreach (object stack_path in Dm.each<object>(stack_reqs))
                {
                    if (!Dm.istype(nearby_stack, stack_path as Type) && (stack_path is not DmList || !Dm.truthy(is_type_in_list(nearby_stack, (DmList)stack_path))))
                        continue;
                    float amount_to_give = Dm.num(min(nearby_stack.amount, Dm.num(stack_reqs[stack_path])));
                    var our_stack = Dm.locate_type(nearby_stack.merge_type, selected_atoms) as obj_item_stack;
                    if (our_stack == null)
                    {
                        our_stack = await nearby_stack.split_stack(amount: amount_to_give) as obj_item_stack;
                        Dm.combine(selected_atoms, our_stack);
                    }
                    else
                        await nearby_stack.merge(our_stack, limit: our_stack.amount + amount_to_give);
                }
            }
        }

        // If we made it here, the ritual had all necessary components, and we can try to cast it.
        // This doesn't necessarily mean the ritual will succeed, but it's valid!
        // Do the animations and associated feedback.
        ritual_animation();

        // - We temporarily make all of our chosen atoms invisible, as some rituals may sleep,
        // and we don't want people to be able to run off with ritual items.
        // - We make a duplicate list here to ensure that all atoms are correctly un-invisibled by the end.
        // Some rituals may remove atoms from the selected_atoms list, and not consume them.
        DmList initial_selected_atoms = selected_atoms.Copy();
        foreach (atom to_disappear in Dm.each<atom>(selected_atoms))
            to_disappear.SetInvisibility(INVISIBILITY_ABSTRACT, id: type);

        // All the components have been invisibled, time to actually do the ritual. Call on_finished_recipe
        // (Note: on_finished_recipe may sleep in the case of some rituals like summons, which expect ghost candidates.)
        // - If the ritual was success (Returned TRUE), proceede to clean up the atoms involved in the ritual. The result has already been spawned by this point.
        // - If the ritual failed for some reason (Returned FALSE), likely due to no ghosts taking a role or an error, we shouldn't clean up anything, and reset.
        object ritual_result = await ritual.on_finished_recipe(user, selected_atoms, loc as turf);

        if (Dm.truthy(ritual_result))
        {
            await ritual.cleanup_atoms(selected_atoms);
            SSblackbox.record_feedback("tally", "heretic_ritual_completed", 1, ritual.type);
        }

        // Clean up done, re-appear anything that hasn't been deleted.
        foreach (atom to_appear in Dm.each<atom>(initial_selected_atoms))
        {
            if (QDELETED(to_appear))
                continue;
            to_appear.RemoveInvisibility(type);
            // Stacks are split off into nullspace and need to be brought back
            if (to_appear is obj_item_stack as_stack && as_stack.loc == null)
                await as_stack.forceMove(loc);
        }

        // And finally, give some user feedback
        // No feedback is given on failure here -
        // the ritual itself should handle it (providing specifics as to why it failed)
        if (Dm.truthy(ritual_result))
            loc.balloon_alert(user, I18n.T("ritual complete"));

        return ritual_result;
    }

    // tg: code/modules/antagonists/heretic/transmutation_rune.dm:257
    public virtual void ritual_animation()
    {
        flick(Dm.text("[]_active", icon_state), this);
        playsound(this, Dm.resource("sound/effects/magic/castsummon.ogg"), 50, TRUE, extrarange: SILENCED_SOUND_EXTRARANGE, falloff_exponent: 10, ignore_walls: FALSE);
    }
}

/// A 3x3 heretic rune. The kind heretics actually draw in game.
// tg: code/modules/antagonists/heretic/transmutation_rune.dm:262
public partial class obj_effect_heretic_rune_big : obj_effect_heretic_rune
{
    // tg: code/modules/antagonists/heretic/transmutation_rune.dm:271
    [DmParams("mapload", "path_colour")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object result = base.Initialize(mapload, __extra);
        object path_colour = Dm.arg(__extra, 0);
        if (Dm.truthy(path_colour))
            Waiting.NoSleep(set_greyscale(colors: Dm.list(path_colour)));
        return result;
    }
}

// tg: code/modules/antagonists/heretic/transmutation_rune.dm:276
public partial class obj_effect_temp_visual_drawing_heretic_rune : obj_effect_temp_visual
{
    // tg: code/modules/antagonists/heretic/transmutation_rune.dm:290
    [DmParams("mapload", "path_colour")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object result = base.Initialize(mapload, __extra);
        object path_colour = Dm.arg(__extra, 0) ?? COLOR_WHITE;
        Waiting.NoSleep(set_greyscale(colors: Dm.list(path_colour)));
        icon_state = animation_state;
        image silicon_image = image(icon: Dm.resource("icons/effects/eldritch.dmi"), icon_state: null, loc: this);
        silicon_image.@override = TRUE;
        add_alt_appearance(typeof(datum_atom_hud_alternate_appearance_basic_silicons), "heretic_rune", silicon_image);
        return result;
    }
}
