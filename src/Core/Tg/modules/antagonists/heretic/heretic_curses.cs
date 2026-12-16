// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/heretic_curses.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// All the curses a heretic can cast using their upgraded codex. Every curse is an abstract type in the knowledge tree:
// they are cast only through the Codex Morbus's right click on a big rune (forbidden_book.dm:109).
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/heretic_curses.dm:5
public partial class datum_heretic_knowledge_curse : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/heretic_curses.dm:18
    public override DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        fingerprints = Dm.list();
        blood_samples = Dm.list();
        foreach (atom requirement in Dm.each<atom>(atoms))
        {
            foreach (object print in Dm.each<object>(GET_ATOM_FINGERPRINTS(requirement)))
                fingerprints[print] = TRUE;

            foreach (object blood in Dm.each<object>(GET_ATOM_BLOOD_DNA(requirement)))
                blood_samples[blood] = TRUE;

            foreach (datum_reagent_blood usable_reagent in Dm.each<datum_reagent_blood>((requirement.reagents as datum_reagents)?.reagent_list))
                blood_samples[(usable_reagent.data as DmList)?[BLOOD_DATA_DNA]] = TRUE;
        }

        return DmTask<object>.FromResult(TRUE);
    }

    // tg: code/modules/antagonists/heretic/heretic_curses.dm:35
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        // Potential targets is an assoc list of [names] to [human mob ref].
        DmList potential_targets = Dm.list();

        foreach (datum_mind crewmember in Dm.each<datum_mind>(get_crewmember_minds()))
        {
            if (crewmember.current is not mob_living_carbon_human human_to_check || human_to_check.stat == DEAD || human_to_check.dna == null)
                continue;
            object their_prints = md5(human_to_check.dna.unique_identity);
            object their_blood = human_to_check.dna.unique_enzymes;
            if (!Dm.truthy(fingerprints[their_prints]) && !Dm.truthy(blood_samples[their_blood]))
                continue;
            potential_targets[Dm.text("[]", human_to_check.real_name)] = human_to_check;
        }

        object chosen_mob = await tgui_input_list(user, I18n.T("Select the victim you wish to curse."), name, sort_list(potential_targets, "/proc/" + nameof(GlobalProcs.cmp_text_asc)) as DmList);
        if (chosen_mob == null)
            return FALSE;

        var to_curse = potential_targets[chosen_mob] as mob_living_carbon_human;
        if (QDELETED(to_curse))
        {
            loc.balloon_alert(user, I18n.T("ritual failed, invalid choice!"));
            return FALSE;
        }

        // Yes, you COULD curse yourself, not sure why but you could
        if (to_curse == user)
        {
            object are_you_sure = await tgui_alert(user, I18n.T("Are you sure you want to curse yourself?"), name, Dm.list("Yes", "No"));
            if (!Equals(are_you_sure, "Yes"))
                return FALSE;
        }

        if (!Dm.truthy(await ask_for_input(user)))
            return FALSE;

        var curse_turf = get_turf(to_curse) as turf;
        if (!Dm.truthy(is_valid_z_level(curse_turf, loc)) || get_dist(curse_turf, loc) > max_range * 1.5f) // Give a bit of leeway on max range for people moving around
        {
            loc.balloon_alert(user, I18n.T("ritual failed, too far!"));
            return FALSE;
        }

        if (IS_HERETIC(to_curse) && to_curse != user)
        {
            to_chat(user, span_warning(I18n.T("[] ties to the Mansus are too strong. You are unable to curse [].", to_curse.p_their(), to_curse)));
            return TRUE;
        }

        if (Dm.truthy(to_curse.can_block_magic(Dm.bitor(MAGIC_RESISTANCE, MAGIC_RESISTANCE_HOLY), charge_cost: 0)))
        {
            to_chat(to_curse, span_warning(I18n.T("A ghastly chill envelops you for a moment, but then it passes.")));
            return TRUE;
        }

        log_combat(user, to_curse, "cursed via heretic ritual", addition: Dm.text("([])", name));
        var cursed_book = Dm.locate<obj_item_codex_cicatrix_morbus>(selected_atoms);
        await curse(to_curse, cursed_book);
        to_chat(user, span_mansus(I18n.T("You cast a [] upon [].", name, to_curse.real_name)));

        fingerprints = null;
        blood_samples = null;
        foreach (atom to_wash in Dm.each<atom>(selected_atoms))
            await to_wash.wash(CLEAN_SCRUB);
        foreach (atom to_drain in Dm.each<atom>(selected_atoms))
        {
            if ((to_drain.reagents as datum_reagents)?.reagent_list == null)
                continue;
            foreach (datum_reagent to_match in Dm.each<datum_reagent>(((datum_reagents)to_drain.reagents).reagent_list))
            {
                if (!Equals((to_match.data as DmList)?[BLOOD_DATA_DNA], to_curse.dna.unique_enzymes))
                    continue;
                await ((datum_reagents)to_drain.reagents).remove_reagent(to_match.type, 5);
            }
        }
        return TRUE;
    }

    /**
     * Calls a curse onto [chosen_mob].
     */
    // tg: code/modules/antagonists/heretic/heretic_curses.dm:101
    public virtual async DmTask curse(mob_living_carbon_human chosen_mob = null, obj_item_codex_cicatrix_morbus cursing_book = null)
    {
        if (duration > 0)
            _addtimer(Dm.@new<datum_callback>(this, nameof(uncurse), chosen_mob), duration, file: "code/modules/antagonists/heretic/heretic_curses.dm", line: 108);

        if (!Dm.truthy(curse_color))
            return;

        chosen_mob.add_filter(name, 2, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", curse_color), Dm.kv("size", 1)));
        await DmTask.CompletedTask;
    }

    /**
     * Removes a curse from [chosen_mob]. Used in timers / callbacks.
     */
    // tg: code/modules/antagonists/heretic/heretic_curses.dm:115
    public virtual async DmTask uncurse(mob_living_carbon_human chosen_mob = null)
    {
        if (QDELETED(chosen_mob))
            return;

        if (!Dm.truthy(curse_color))
            return;

        chosen_mob.remove_filter(name);
        await DmTask.CompletedTask;
    }

    /**
     * Asks the user for input (Optional)
     * Return TRUE to finish the curse
     * Return FALSE to cancel the curse
     */
    // tg: code/modules/antagonists/heretic/heretic_curses.dm:131
    public virtual DmTask<object> ask_for_input(mob_living user = null) => DmTask<object>.FromResult(TRUE);
}

//---- Curse of Paralysis

// tg: code/modules/antagonists/heretic/heretic_curses.dm:136
public partial class datum_heretic_knowledge_curse_paralysis : datum_heretic_knowledge_curse
{
    // tg: code/modules/antagonists/heretic/heretic_curses.dm:152
    public override async DmTask curse(mob_living_carbon_human chosen_mob = null, obj_item_codex_cicatrix_morbus cursing_book = null)
    {
        if (chosen_mob.usable_legs <= 0) // What're you gonna do, curse someone who already can't walk?
        {
            to_chat(chosen_mob, span_notice(I18n.T("You feel a slight pain for a moment, but it passes shortly. Odd.")));
            return;
        }

        to_chat(chosen_mob, span_danger(chosen_mob.usable_legs == 1
            ? I18n.T("You suddenly lose feeling in your leg!")
            : I18n.T("You suddenly lose feeling in your legs!")));
        chosen_mob.add_traits(Dm.list(TRAIT_PARALYSIS_L_LEG, TRAIT_PARALYSIS_R_LEG), type);
        await base.curse(chosen_mob, cursing_book);
    }

    // tg: code/modules/antagonists/heretic/heretic_curses.dm:161
    public override async DmTask uncurse(mob_living_carbon_human chosen_mob = null)
    {
        if (QDELETED(chosen_mob))
            return;

        chosen_mob.remove_traits(Dm.list(TRAIT_PARALYSIS_L_LEG, TRAIT_PARALYSIS_R_LEG), type);
        if (chosen_mob.usable_legs > 1)
            to_chat(chosen_mob, span_green(I18n.T("You regain feeling in your legs!")));
        await base.uncurse(chosen_mob);
    }
}

//---- Curse of Corrosion

// tg: code/modules/antagonists/heretic/heretic_curses.dm:172
public partial class datum_heretic_knowledge_curse_corrosion : datum_heretic_knowledge_curse
{
    // tg: code/modules/antagonists/heretic/heretic_curses.dm:187
    public override async DmTask curse(mob_living_carbon_human chosen_mob = null, obj_item_codex_cicatrix_morbus cursing_book = null)
    {
        to_chat(chosen_mob, span_danger(I18n.T("You feel very ill...")));
        await chosen_mob.apply_status_effect(typeof(datum_status_effect_corrosion_curse));
        await base.curse(chosen_mob, cursing_book);
    }

    // tg: code/modules/antagonists/heretic/heretic_curses.dm:192
    public override async DmTask uncurse(mob_living_carbon_human chosen_mob = null)
    {
        if (QDELETED(chosen_mob))
            return;

        chosen_mob.remove_status_effect(typeof(datum_status_effect_corrosion_curse));
        to_chat(chosen_mob, span_green(I18n.T("You start to feel better.")));
        await base.uncurse(chosen_mob);
    }
}

//---- Curse of Transmutation

// tg: code/modules/antagonists/heretic/heretic_curses.dm:202
public partial class datum_heretic_knowledge_curse_transmutation : datum_heretic_knowledge_curse
{
    // tg: code/modules/antagonists/heretic/heretic_curses.dm:210
    public override async DmTask<object> ask_for_input(mob_living user = null)
    {
        DmList chooseable_races = Dm.list();
        foreach (System.Type species_type in Dm.each<System.Type>(subtypesof(typeof(datum_species))))
        {
            if (Dm.truthy(Dm.bitand(Dm.initial(species_type, (datum_species s) => s.changesource_flags), RACE_SWAP)))
                chooseable_races[Dm.initial(species_type, (datum_species s) => s.name)] = species_type;
        }

        object species_name = await tgui_input_list(user, I18n.T("Choose a race"), I18n.T("Choose a race to turn your victim into"), chooseable_races);
        if (!Dm.truthy(species_name))
            return FALSE;
        chosen_species = chooseable_races[species_name];
        return await base.ask_for_input(user);
    }

    // tg: code/modules/antagonists/heretic/heretic_curses.dm:222
    public override async DmTask curse(mob_living_carbon_human chosen_mob = null, obj_item_codex_cicatrix_morbus cursing_book = null)
    {
        // tg compares the species datum with the chosen species type, which never matches, so a victim of the chosen species
        // is swapped to a fresh copy of it; kept as tg has it.
        if (Equals(chosen_mob.dna.species, chosen_species))
        {
            to_chat(chosen_mob, span_warning(I18n.T("You feel your body morph into... itself?")));
            return;
        }
        await chosen_mob.apply_status_effect(typeof(datum_status_effect_race_swap), chosen_species);
        Dm.append(cursing_book.transmuted_victims, WEAKREF(chosen_mob));
        to_chat(chosen_mob, span_danger(I18n.T("You feel your body morph into a new shape")));
        await base.curse(chosen_mob, cursing_book);
    }

    // tg: code/modules/antagonists/heretic/heretic_curses.dm:231
    public override async DmTask uncurse(mob_living_carbon_human chosen_mob = null)
    {
        if (QDELETED(chosen_mob))
            return;

        chosen_mob.remove_status_effect(typeof(datum_status_effect_race_swap));

        await base.uncurse(chosen_mob);
    }
}

// tg: code/modules/antagonists/heretic/heretic_curses.dm:239
public partial class datum_status_effect_race_swap : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/heretic_curses.dm:248
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        object dot = await base.on_creation(new_owner, __extra);
        // on_apply refused a mob that is no carbon (tg calls set_species on it anyway, which only carbons have)
        if (Dm.truthy(dot))
            owner.set_species(Dm.arg<object>(__extra, 0));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/heretic_curses.dm:252
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        if (owner is not mob_living_carbon carbon_owner)
            return FALSE;
        old_species ??= carbon_owner.dna.species;
        return await base.on_apply(__extra);
    }

    // tg: code/modules/antagonists/heretic/heretic_curses.dm:260
    public override async DmTask be_replaced()
    {
        owner.set_species(old_species);
        await base.be_replaced();
    }

    // tg: code/modules/antagonists/heretic/heretic_curses.dm:264
    public override async DmTask<object> on_remove()
    {
        object dot = await base.on_remove();
        owner.set_species(old_species);
        return dot;
    }
}

//---- Curse of Indulgence

// tg: code/modules/antagonists/heretic/heretic_curses.dm:270
public partial class datum_heretic_knowledge_curse_indulgence : datum_heretic_knowledge_curse
{
    // tg: code/modules/antagonists/heretic/heretic_curses.dm:276
    public override async DmTask curse(mob_living_carbon_human chosen_mob = null, obj_item_codex_cicatrix_morbus cursing_book = null)
    {
        await chosen_mob.apply_status_effect(typeof(datum_status_effect_eldritch_painting_desire_permanent));
        chosen_mob.nutrition = NUTRITION_LEVEL_STARVING;
        await base.curse(chosen_mob, cursing_book);
    }

    // tg: code/modules/antagonists/heretic/heretic_curses.dm:281
    public override async DmTask uncurse(mob_living_carbon_human chosen_mob = null)
    {
        if (QDELETED(chosen_mob))
            return;
        chosen_mob.remove_status_effect(typeof(datum_status_effect_eldritch_painting_desire_permanent));
        await base.uncurse(chosen_mob);
    }
}
