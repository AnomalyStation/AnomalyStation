// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/admin_verbs.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// PARTIAL: add_admin_verbs, AGhost, Toggle Admin AI Interact, remove_admin_verbs, Atmos Control Panel, View Behavior Tree, OSay, the bomb verbs, Create Mob Worm and the Give and Remove verbs (mob action, spell, disease, AI controller), Stealth Mode, Invisimin, Library Management. The file's other ADMIN_VERBs come in the campaign's
// slices (docs/ai/specs/admin.md). control_freak is BYOND's skin and macro lock (rules 13).

public partial class client
{
    // tg: code/modules/admin/admin_verbs.dm:4
    public virtual void add_admin_verbs()
    {
        // control_freak = CONTROL_FREAK_SKIN | CONTROL_FREAK_MACROS: BYOND's skin (rules 13)
        SSadmin_verbs?.assosciate_admin(this);
    }

    // tg: code/modules/admin/admin_verbs.dm:8
    public virtual void remove_admin_verbs()
    {
        // control_freak = initial(control_freak): BYOND's skin (rules 13)
        SSadmin_verbs?.deassosciate_admin(this);
    }
}

// tg: code/modules/admin/admin_verbs.dm:540  ADMIN_VERB(deadmin, R_NONE, "DeAdmin", "Shed your admin powers.", ADMIN_CATEGORY_MAIN)
public partial class datum_admin_verb_deadmin : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        user.holder.deactivate();
        to_chat(user, span_interface("You are now a normal player."));
        log_admin(Dm.text("[] deadminned themselves.", key_name(user)));
        message_admins(Dm.text("[] deadminned themselves.", key_name_admin(user)));
        BLACKBOX_LOG_ADMIN_VERB("Deadmin");
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/admin/admin_verbs.dm:19  ADMIN_VERB(admin_ghost, R_ADMIN, "AGhost", "Become a ghost without DNR.", ADMIN_CATEGORY_GAME)
public partial class datum_admin_verb_admin_ghost : datum_admin_verb
{
    // tg: code/modules/admin/admin_verbs.dm:2  #define STEALTH_MODE_TRAIT "stealth_mode"
    private const string STEALTH_MODE_TRAIT = "stealth_mode";

    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        if (isobserver(user.mob))
        {
            //re-enter
            var ghost = (mob_dead_observer)user.mob;
            if (!Dm.truthy(ghost.mind) || ghost.mind.current == null) //won't do anything if there is no body
                return;
            if (!Dm.truthy(ghost.can_reenter_corpse))
            {
                log_admin(Dm.text("[] re-entered corpse", key_name(user)));
                message_admins(Dm.text("[] re-entered corpse", key_name_admin(user)));
            }
            ghost.can_reenter_corpse = 1; //force re-entering even when otherwise not possible
            ghost.reenter_corpse();
            BLACKBOX_LOG_ADMIN_VERB("Admin Reenter");
        }
        else if (isnewplayer(user.mob))
        {
            to_chat(user, span_warning("Error: Aghost: Can't admin-ghost whilst in the lobby. Join or Observe first."), confidential: TRUE);
            return;
        }
        else
        {
            //ghostize
            log_admin(Dm.text("[] admin ghosted.", key_name(user)));
            message_admins(Dm.text("[] admin ghosted.", key_name_admin(user)));
            mob body = user.mob;
            var ghost = body.ghostize(TRUE, TRUE) as mob_dead_observer;
            user.init_verbs();
            if (body != null && !Dm.truthy(body.key))
                body.key = "@" + user.key; //Haaaaaaaack. But the people have spoken. If it breaks; blame adminbus
            // Carry over invisimin to their aghost
            bool is_stealth_mode = Dm.truthy(user.holder.fakekey);
            bool is_invisimin = HAS_TRAIT_FROM(body, TRAIT_INVISIMIN, ADMIN_TRAIT);
            if (ghost != null && (is_stealth_mode || is_invisimin))
            {
                if (is_invisimin)
                {
                    ADD_TRAIT(ghost, TRAIT_INVISIMIN, ADMIN_TRAIT);
                    ghost.SetInvisibility(INVISIBILITY_ADMIN, INVISIBILITY_SOURCE_INVISIMIN, INVISIBILITY_PRIORITY_ADMIN);
                }
                else
                {
                    ghost.SetInvisibility(INVISIBILITY_ABSTRACT, INVISIBILITY_SOURCE_STEALTHMODE, INVISIBILITY_PRIORITY_ADMIN);
                    ghost.name = " ";
                    ghost.mouse_opacity = MOUSE_OPACITY_TRANSPARENT;
                }
                ghost.alpha = 0;
                ghost.remove_from_all_data_huds();
                ADD_TRAIT(ghost, TRAIT_ORBITING_FORBIDDEN, is_invisimin ? ADMIN_TRAIT : STEALTH_MODE_TRAIT);
                qdel(ghost.orbiters); // QDEL_NULL(ghost.orbiters)
                ghost.orbiters = null;
            }
            BLACKBOX_LOG_ADMIN_VERB("Admin Ghost");
        }
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/admin/admin_verbs.dm:121  ADMIN_VERB(check_antagonists, R_ADMIN, "Check Antagonists", ...)
public partial class datum_admin_verb_check_antagonists : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        await user.holder.check_antagonists();
        log_admin(Dm.text("[] checked antagonists.", key_name(user)));
        if (!isobserver(user.mob) && Dm.truthy(SSticker.HasRoundStarted()))
            message_admins(Dm.text("[] checked antagonists.", key_name_admin(user)));
        BLACKBOX_LOG_ADMIN_VERB("Check Antagonists");
    }
}

// tg: code/modules/admin/admin_verbs.dm:499  ADMIN_VERB_AND_CONTEXT_MENU(object_say, R_FUN, "OSay", ..., /obj)
public partial class datum_admin_verb_object_say : datum_admin_verb
{
    public override void __avd_register_args()
    {
        ____register_verb_arg(typeof(datum_admin_verb_object_say), "/datum/admin_verb/object_say/proc/__avd_do_verb", "speaker", VERB_ARG_TYPE_OBJ, typeof(obj), VERB_ARG_SOURCE_WORLD);
    }

    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        var speaker = structured_args["speaker"] as obj;
        object message = await tgui_input_text(user, "What do you want the message to be?", "Make Sound", encode: FALSE);
        if (!Dm.truthy(message))
            return;
        await speaker.say(message, sanitize: FALSE);
        log_admin(Dm.text("[] made [] at [] say \"[]\"", key_name(user), speaker, AREACOORD(speaker), message));
        message_admins(span_adminnotice(Dm.text("[] made [] at []. say \"[]\"", key_name_admin(user), speaker, AREACOORD(speaker), message)));
        BLACKBOX_LOG_ADMIN_VERB("Object Say");
    }
}

// tg: code/modules/admin/admin_verbs.dm:247  ADMIN_VERB(drop_bomb, R_FUN, "Drop Bomb", ...)
// DEVIATION(DV217): the custom bomb's BYOND input() prompts are tgui's number prompt.
public partial class datum_admin_verb_drop_bomb : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        DmList choices = Dm.list("Small Bomb (1, 2, 3, 3)", "Medium Bomb (2, 3, 4, 4)", "Big Bomb (3, 5, 7, 5)", "Maxcap", "Custom Bomb");
        object choice = await tgui_input_list(user, "What size explosion would you like to produce? NOTE: You can do all this rapidly and in an IC manner (using cruise missiles!) with the Config/Launch Supplypod verb. WARNING: These ignore the maxcap", "Drop Bomb", choices);
        if (choice == null)
            return;
        atom epicenter = user.mob.loc as atom;

        switch (choice as string)
        {
            case "Small Bomb (1, 2, 3, 3)":
                await explosion(epicenter, devastation_range: 1, heavy_impact_range: 2, light_impact_range: 3, flash_range: 3, adminlog: TRUE, ignorecap: TRUE, explosion_cause: user.mob);
                break;
            case "Medium Bomb (2, 3, 4, 4)":
                await explosion(epicenter, devastation_range: 2, heavy_impact_range: 3, light_impact_range: 4, flash_range: 4, adminlog: TRUE, ignorecap: TRUE, explosion_cause: user.mob);
                break;
            case "Big Bomb (3, 5, 7, 5)":
                await explosion(epicenter, devastation_range: 3, heavy_impact_range: 5, light_impact_range: 7, flash_range: 5, adminlog: TRUE, ignorecap: TRUE, explosion_cause: user.mob);
                break;
            case "Maxcap":
                await explosion(epicenter, devastation_range: GLOB.MAX_EX_DEVESTATION_RANGE, heavy_impact_range: GLOB.MAX_EX_HEAVY_RANGE, light_impact_range: GLOB.MAX_EX_LIGHT_RANGE, flash_range: GLOB.MAX_EX_FLASH_RANGE, adminlog: TRUE, ignorecap: TRUE, explosion_cause: user.mob);
                break;
            case "Custom Bomb":
                object range_devastation = await admin_input_number(user, "Devastation range (in tiles):", "Input");
                if (range_devastation == null)
                    return;
                object range_heavy = await admin_input_number(user, "Heavy impact range (in tiles):", "Input");
                if (range_heavy == null)
                    return;
                object range_light = await admin_input_number(user, "Light impact range (in tiles):", "Input");
                if (range_light == null)
                    return;
                object range_flash = await admin_input_number(user, "Flash range (in tiles):", "Input");
                if (range_flash == null)
                    return;
                if (Dm.num(range_devastation) > GLOB.MAX_EX_DEVESTATION_RANGE || Dm.num(range_heavy) > GLOB.MAX_EX_HEAVY_RANGE || Dm.num(range_light) > GLOB.MAX_EX_LIGHT_RANGE || Dm.num(range_flash) > GLOB.MAX_EX_FLASH_RANGE)
                {
                    if (!Dm.eq(await tgui_alert(user, "Bomb is bigger than the maxcap. Continue?", null, Dm.list("Yes", "No")), "Yes"))
                        return;
                }
                epicenter = get_turf(user.mob); //We need to reupdate as they may have moved again
                await explosion(epicenter, devastation_range: Dm.num(range_devastation), heavy_impact_range: Dm.num(range_heavy), light_impact_range: Dm.num(range_light), flash_range: Dm.num(range_flash), adminlog: TRUE, ignorecap: TRUE, explosion_cause: user.mob);
                break;
        }
        message_admins(Dm.text("[] creating an admin explosion at [].", ADMIN_LOOKUPFLW(user.mob), epicenter.loc));
        log_admin(Dm.text("[] created an admin explosion at [].", key_name(user), epicenter.loc));
        BLACKBOX_LOG_ADMIN_VERB("Drop Bomb");
    }
}

// tg: code/modules/admin/admin_verbs.dm:285  ADMIN_VERB(drop_bomb_dynex, R_FUN, "Drop DynEx Bomb", ...)
public partial class datum_admin_verb_drop_bomb_dynex : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        object ex_power = await admin_input_number(user, "Explosive Power:");
        atom epicenter = get_turf(user.mob);
        if (!Dm.truthy(ex_power) || epicenter == null)
            return;
        await dyn_explosion(epicenter, ex_power);
        message_admins(Dm.text("[] creating an admin explosion at [].", ADMIN_LOOKUPFLW(user.mob), epicenter.loc));
        log_admin(Dm.text("[] created an admin explosion at [].", key_name(user), epicenter.loc));
        BLACKBOX_LOG_ADMIN_VERB("Drop Dynamic Bomb");
    }
}

// tg: code/modules/admin/admin_verbs.dm:295  ADMIN_VERB(get_dynex_range, R_FUN, "Get DynEx Range", ...)
public partial class datum_admin_verb_get_dynex_range : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        object ex_power = await admin_input_number(user, "Explosive Power:");
        if (ex_power == null)
            return;
        float range = round(Dm.pow(2 * Dm.num(ex_power), GLOB.DYN_EX_SCALE));
        to_chat(user, Dm.text("Estimated Explosive Range: (Devastation: [], Heavy: [], Light: [])", round(range * 0.25f), round(range * 0.5f), round(range)), confidential: TRUE);
    }
}

// tg: code/modules/admin/admin_verbs.dm:302  ADMIN_VERB(get_dynex_power, R_FUN, "Get DynEx Power", ...)
public partial class datum_admin_verb_get_dynex_power : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        object ex_range = await admin_input_number(user, "Light Explosion Range:");
        if (ex_range == null)
            return;
        float power = Dm.pow(0.5f * Dm.num(ex_range), 1 / GLOB.DYN_EX_SCALE);
        to_chat(user, Dm.text("Estimated Explosive Power: []", power), confidential: TRUE);
    }
}

// tg: code/modules/admin/admin_verbs.dm:309  ADMIN_VERB(set_dynex_scale, R_FUN, "Set DynEx Scale", ...)
public partial class datum_admin_verb_set_dynex_scale : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        object ex_scale = await admin_input_number(user, "New DynEx Scale:");
        if (!Dm.truthy(ex_scale))
            return;
        GLOB.DYN_EX_SCALE = Dm.num(ex_scale);
        log_admin(Dm.text("[] has modified Dynamic Explosion Scale: []", key_name(user), ex_scale));
        message_admins(Dm.text("[] has  modified Dynamic Explosion Scale: []", key_name_admin(user), ex_scale));
    }
}

// tg: code/modules/admin/admin_verbs.dm:700  ADMIN_VERB(create_mob_worm, R_FUN, "Create Mob Worm", ...)
public partial class datum_admin_verb_create_mob_worm : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        if (!isliving(user.holder.marked_datum))
        {
            to_chat(user, span_warning("Error: Please mark a mob to attach mobs to."));
            return;
        }
        mob_living head = user.holder.marked_datum as mob_living;

        object attempted_target_path = await tgui_input_text(
            user,
            "Enter typepath of a mob you'd like to make your chain from.",
            "Typepath",
            Dm.text("[]", typeof(mob_living_basic_pet_dog_corgi_ian)));

        if (attempted_target_path == null)
            return; //The user pressed "Cancel"

        object desired_mob = text2path(attempted_target_path as string);
        if (!ispath(desired_mob))
            desired_mob = await pick_closest_path(attempted_target_path, make_types_fancy(subtypesof(typeof(mob_living))) as DmList);
        if (desired_mob == null || !ispath(desired_mob) || QDELETED(head))
            return; //The user pressed "Cancel"

        object amount = await tgui_input_number(user, "How long should our tail be?", "Worm Configurator", @default: 3, min_value: 1);
        if (amount == null || Dm.num(amount) < 1 || QDELETED(head))
            return;
        await head.AddComponent(typeof(datum_component_mob_chain));
        mob_living previous = head;
        for (float i = 1; i <= Dm.num(amount); i++)
        {
            mob_living segment = await Dm.new_async((Type)desired_mob, head.drop_location()) as mob_living;
            if (QDELETED(segment)) // ffs mobs which replace themselves with other mobs
            {
                i--;
                continue;
            }
            ADD_TRAIT(segment, TRAIT_PERMANENTLY_MORTAL, INNATE_TRAIT);
            QDEL_NULL(ref segment.dm_atom_cold.ai_controller);
            await segment.AddComponent(typeof(datum_component_mob_chain), Dm.named("front", previous));
            previous = segment;
        }
    }
}

// tg: code/modules/admin/admin_verbs.dm:352  ADMIN_VERB(give_mob_action, R_FUN, "Give Mob Action", ...)
public partial class datum_admin_verb_give_mob_action : datum_admin_verb
{
    public override void __avd_register_args()
    {
        ____register_verb_arg(typeof(datum_admin_verb_give_mob_action), "/datum/admin_verb/give_mob_action/proc/__avd_do_verb", "ability_recipient", VERB_ARG_TYPE_MOB, typeof(mob), VERB_ARG_SOURCE_WORLD);
    }

    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        var ability_recipient = structured_args["ability_recipient"] as mob;
        DmList actions_by_name = admin_mob_actions_by_name();

        object ability = await tgui_input_list(user, "Choose an ability", "Ability", actions_by_name);
        if (ability == null)
            return;

        object ability_type = actions_by_name[ability];
        datum_action_cooldown_mob_cooldown add_ability;

        object make_sequence = await tgui_alert(user, "Would you like this action to be a sequence of multiple abilities?", "Sequence Ability", Dm.list("Yes", "No"));
        if (Dm.eq(make_sequence, "Yes"))
        {
            add_ability = await Dm.new_async<datum_action_cooldown_mob_cooldown>(ability_recipient);
            add_ability.sequence_actions = Dm.list();
            while (ability_type != null)
            {
                object ability_delay = await tgui_input_number(user, "Enter the delay in seconds before the next ability in the sequence is used", "Ability Delay", 2);
                if (ability_delay == null || Dm.num(ability_delay) < 0)
                    ability_delay = 0;
                add_ability.sequence_actions[ability_type] = Dm.num(ability_delay) * 1 * SECONDS;
                ability = await tgui_input_list(user, "Choose a new sequence ability", "Sequence Ability", actions_by_name);
                ability_type = ability == null ? null : actions_by_name[ability];
            }
            object ability_cooldown = await tgui_input_number(user, "Enter the sequence abilities cooldown in seconds", "Ability Cooldown", 2);
            if (ability_cooldown == null || Dm.num(ability_cooldown) < 0)
                ability_cooldown = 2;
            add_ability.cooldown_time = Dm.num(ability_cooldown) * 1 * SECONDS;
            object ability_melee_cooldown = await tgui_input_number(user, "Enter the abilities melee cooldown in seconds", "Melee Cooldown", 2);
            if (ability_melee_cooldown == null || Dm.num(ability_melee_cooldown) < 0)
                ability_melee_cooldown = 2;
            add_ability.melee_cooldown_time = Dm.num(ability_melee_cooldown) * 1 * SECONDS;
            add_ability.name = Dm.str(await tgui_input_text(user, "Choose ability name", "Ability name", "Generic Ability", max_length: MAX_NAME_LEN));
            add_ability.create_sequence_actions();
        }
        else
            add_ability = await Dm.new_async((Type)ability_type, ability_recipient) as datum_action_cooldown_mob_cooldown;

        if (ability_recipient == null)
            return;
        await add_ability.Grant(ability_recipient);

        message_admins(Dm.text("[] added mob ability [] to mob [].", key_name_admin(user), ability_type, ability_recipient));
        log_admin(Dm.text("[] added mob ability [] to mob [].", key_name(user), ability_type, ability_recipient));
    }
}

// tg: code/modules/admin/admin_verbs.dm:393  ADMIN_VERB(remove_mob_action, R_FUN, "Remove Mob Action", ...)
public partial class datum_admin_verb_remove_mob_action : datum_admin_verb
{
    public override void __avd_register_args()
    {
        ____register_verb_arg(typeof(datum_admin_verb_remove_mob_action), "/datum/admin_verb/remove_mob_action/proc/__avd_do_verb", "removal_target", VERB_ARG_TYPE_MOB, typeof(mob), VERB_ARG_SOURCE_WORLD);
    }

    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        var removal_target = structured_args["removal_target"] as mob;
        DmList target_abilities = Dm.list();
        foreach (datum_action_cooldown_mob_cooldown ability in Dm.each<datum_action_cooldown_mob_cooldown>(removal_target.actions))
            target_abilities[ability.name] = ability;

        if (length(target_abilities) == 0)
            return;

        object chosen_ability = await tgui_input_list(user, Dm.text("Choose the spell to remove from []", removal_target), "Depower", sort_list(target_abilities) as DmList);
        if (chosen_ability == null)
            return;
        var to_remove = target_abilities[chosen_ability] as datum_action_cooldown_mob_cooldown;
        if (to_remove == null)
            return;

        qdel(to_remove);
        log_admin(Dm.text("[] removed the ability [] from [].", key_name(user), chosen_ability, key_name(removal_target)));
        message_admins(Dm.text("[] removed the ability [] from [].", key_name_admin(user), chosen_ability, key_name_admin(removal_target)));
    }
}

// tg: code/modules/admin/admin_verbs.dm:420  ADMIN_VERB(give_spell, R_FUN, "Give Spell", ...)
public partial class datum_admin_verb_give_spell : datum_admin_verb
{
    public override void __avd_register_args()
    {
        ____register_verb_arg(typeof(datum_admin_verb_give_spell), "/datum/admin_verb/give_spell/proc/__avd_do_verb", "spell_recipient", VERB_ARG_TYPE_MOB, typeof(mob), VERB_ARG_SOURCE_WORLD);
    }

    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        var spell_recipient = structured_args["spell_recipient"] as mob;
        object which = await tgui_alert(user, "Chose by name or by type path?", "Chose option", Dm.list("Name", "Typepath"));
        if (!Dm.truthy(which))
            return;
        if (QDELETED(spell_recipient))
        {
            to_chat(user, span_warning("The intended spell recipient no longer exists."));
            return;
        }

        DmList spell_list = Dm.list();
        foreach (Type to_add in Dm.each<Type>(subtypesof(typeof(datum_action_cooldown_spell))))
        {
            // DEVIATION(DV1075): the types whose system is not translated (inert types) are left out
            if (InertSeam.IsInertType(to_add))
                continue;
            string spell_name = Dm.str(Dm.initial(to_add, nameof(datum_action.name)));
            if (spell_name == "Spell") // abstract or un-named spells should be skipped.
                continue;

            if (Dm.eq(which, "Name"))
                spell_list[spell_name] = to_add;
            else
                spell_list.Add(to_add);
        }

        object chosen_spell = await tgui_input_list(user, Dm.text("Choose the spell to give to []", spell_recipient), "ABRAKADABRA", sort_list(spell_list) as DmList);
        if (chosen_spell == null)
            return;
        object spell_path = Dm.eq(which, "Typepath") ? chosen_spell : spell_list[chosen_spell];
        if (!ispath(spell_path))
            return;

        bool robeless = Dm.eq(await tgui_alert(user, "Would you like to force this spell to be robeless?", "Robeless Casting?", Dm.list("Force Robeless", "Use Spell Setting")), "Force Robeless");

        if (QDELETED(spell_recipient))
        {
            to_chat(user, span_warning("The intended spell recipient no longer exists."));
            return;
        }

        log_admin(Dm.text("[] gave [] the spell [][].", key_name(user), key_name(spell_recipient), chosen_spell, robeless ? " (Forced robeless)" : ""));
        message_admins(Dm.text("[] gave [] the spell [][].", key_name_admin(user), key_name_admin(spell_recipient), chosen_spell, robeless ? " (Forced robeless)" : ""));

        var new_spell = await Dm.new_async((Type)spell_path, spell_recipient.mind ?? (object)spell_recipient) as datum_action_cooldown_spell;

        if (robeless)
            new_spell.spell_requirements = Dm.num(Dm.bitand(new_spell.spell_requirements, ~SPELL_REQUIRES_WIZARD_GARB));

        await new_spell.Grant(spell_recipient);

        if (spell_recipient.mind == null)
            to_chat(user, span_userdanger("Spells given to mindless mobs will belong to the mob and not their mind, and as such will not be transferred if their mind changes body (Such as from Mindswap)."));
    }
}

// tg: code/modules/admin/admin_verbs.dm:467  ADMIN_VERB(remove_spell, R_FUN, "Remove Spell", ...)
public partial class datum_admin_verb_remove_spell : datum_admin_verb
{
    public override void __avd_register_args()
    {
        ____register_verb_arg(typeof(datum_admin_verb_remove_spell), "/datum/admin_verb/remove_spell/proc/__avd_do_verb", "removal_target", VERB_ARG_TYPE_MOB, typeof(mob), VERB_ARG_SOURCE_WORLD);
    }

    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        var removal_target = structured_args["removal_target"] as mob;
        DmList target_spell_list = Dm.list();
        foreach (datum_action_cooldown_spell spell in Dm.each<datum_action_cooldown_spell>(removal_target.actions))
            target_spell_list[spell.name] = spell;

        if (length(target_spell_list) == 0)
            return;

        object chosen_spell = await tgui_input_list(user, Dm.text("Choose the spell to remove from []", removal_target), "ABRAKADABRA", sort_list(target_spell_list) as DmList);
        if (chosen_spell == null)
            return;
        var to_remove = target_spell_list[chosen_spell] as datum_action_cooldown_spell;
        if (to_remove == null)
            return;

        qdel(to_remove);
        log_admin(Dm.text("[] removed the spell [] from [].", key_name(user), chosen_spell, key_name(removal_target)));
        message_admins(Dm.text("[] removed the spell [] from [].", key_name_admin(user), chosen_spell, key_name_admin(removal_target)));
    }
}

// tg: code/modules/admin/admin_verbs.dm:489  ADMIN_VERB(give_disease, R_FUN, "Give Disease", ...)
public partial class datum_admin_verb_give_disease : datum_admin_verb
{
    public override void __avd_register_args()
    {
        ____register_verb_arg(typeof(datum_admin_verb_give_disease), "/datum/admin_verb/give_disease/proc/__avd_do_verb", "victim", VERB_ARG_TYPE_MOB, typeof(mob_living), VERB_ARG_SOURCE_WORLD);
    }

    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        var victim = structured_args["victim"] as mob_living;
        // DEVIATION(DV1075): the types whose system is not translated (inert types) are left out
        DmList diseases = Dm.list();
        foreach (Type disease_type in Dm.each<Type>(SSdisease.diseases))
        {
            if (!InertSeam.IsInertType(disease_type))
                diseases.Add(disease_type);
        }
        object disease = await tgui_input_list(user, "Choose the disease to give to that guy", "ACHOO", sort_list(diseases, "/proc/" + nameof(cmp_typepaths_asc)) as DmList);
        if (!Dm.truthy(disease))
            return;
        await victim.ForceContractDisease(Dm.@new((Type)disease) as datum_disease, FALSE, TRUE);
        log_admin(Dm.text("[] gave [] the disease [].", key_name(user), key_name(victim), disease));
        message_admins(span_adminnotice(Dm.text("[] gave [] the disease [].", key_name_admin(user), key_name_admin(victim), disease)));
    }
}

// tg: code/modules/admin/admin_verbs.dm:737  ADMIN_VERB(give_ai_controller, R_FUN, "Give AI Controller", ...)
public partial class datum_admin_verb_give_ai_controller : datum_admin_verb
{
    public override void __avd_register_args()
    {
        ____register_verb_arg(typeof(datum_admin_verb_give_ai_controller), "/datum/admin_verb/give_ai_controller/proc/__avd_do_verb", "my_guy", VERB_ARG_TYPE_MOB, typeof(mob_living), VERB_ARG_SOURCE_WORLD);
    }

    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        var my_guy = structured_args["my_guy"] as mob_living;
        DmList controllers_by_name = Dm.list();
        foreach (Type template in Dm.each<Type>(subtypesof(typeof(datum_admin_ai_template))))
            controllers_by_name[Dm.text("[]", Dm.initial(template, nameof(datum_admin_ai_template.name)))] = template;

        object chosen = await tgui_input_list(user, "Which template should we apply?", "Select Template", controllers_by_name);
        if (chosen == null)
            return;

        object chosen_type = controllers_by_name[chosen];
        var using_template = Dm.@new((Type)chosen_type) as datum_admin_ai_template;
        await using_template.apply(my_guy, user);
    }
}

// tg: code/modules/admin/admin_verbs.dm:317  ADMIN_VERB(atmos_control, R_DEBUG|R_SERVER, "Atmos Control Panel", "Open the atmospherics control panel.", ADMIN_CATEGORY_DEBUG)
public partial class datum_admin_verb_atmos_control : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        await SSair.ui_interact(user.mob);
    }
}

// tg: code/modules/admin/admin_verbs.dm:555  ADMIN_VERB(toggle_ai_interact, R_ADMIN, "Toggle Admin AI Interact", "Allows you to interact with most machines as an AI would as a ghost.", ADMIN_CATEGORY_GAME)
public partial class datum_admin_verb_toggle_ai_interact : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        bool doesnt_have_silicon_access = !HAS_TRAIT_FROM(user, TRAIT_AI_ACCESS, ADMIN_TRAIT);
        if (doesnt_have_silicon_access)
            ADD_TRAIT(user, TRAIT_AI_ACCESS, ADMIN_TRAIT);
        else
            REMOVE_TRAIT(user, TRAIT_AI_ACCESS, ADMIN_TRAIT);

        log_admin(Dm.text("[] has [] Admin AI Interact", key_name(user), doesnt_have_silicon_access ? "activated" : "deactivated"));
        message_admins(Dm.text("[] has [] their AI interaction", key_name_admin(user), doesnt_have_silicon_access ? "activated" : "deactivated"));
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/admin/admin_verbs.dm:565  ADMIN_VERB(debug_statpanel, R_DEBUG, "Debug Stat Panel", "Toggles local debug of the stat panel", ADMIN_CATEGORY_DEBUG)
public partial class datum_admin_verb_debug_statpanel : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        user.stat_panel.send_message("create_debug");
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/admin/admin_verbs.dm:664  ADMIN_VERB(load_lazy_template, R_ADMIN, "Load/Jump Lazy Template", ...)
public partial class datum_admin_verb_load_lazy_template : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        // LAZY_TEMPLATE_KEY_LIST_ALL() (__DEFINES/lazy_templates.dm:9), expanded inline
        DmList choices = Dm.list(
            Dm.kv("Nukie Elevator", LAZY_TEMPLATE_KEY_NUKIEELEVATOR),
            Dm.kv("Nukie Base", LAZY_TEMPLATE_KEY_NUKIEBASE),
            Dm.kv("Wizard Den", LAZY_TEMPLATE_KEY_WIZARDDEN),
            Dm.kv("Ninja Holding", LAZY_TEMPLATE_KEY_NINJA_HOLDING_FACILITY),
            Dm.kv("Abductor Ships", LAZY_TEMPLATE_KEY_ABDUCTOR_SHIPS),
            Dm.kv("Heretic Sacrifice Level", LAZY_TEMPLATE_KEY_HERETIC_SACRIFICE),
            Dm.kv("Voidwalker Void", LAZY_TEMPLATE_KEY_VOIDWALKER_VOID));
        object choice = await tgui_input_list(user, "Key?", "Lazy Loader", choices);
        object teleport_to_template = await tgui_input_list(user, "Jump to template after loading?", "Where to?", Dm.list("Yes", "No"));
        if (!Dm.truthy(choice) || !AdminVerbGuard.still_allowed(user, R_ADMIN))
            return;

        choice = choices[choice];
        if (!Dm.truthy(choice) || GLOB.lazy_templates[choice] is not datum_lazy_template)
        {
            to_chat(user, span_warning("No template with that key found, report this!"));
            return;
        }

        object already_loaded = LAZYACCESS(SSmapping.loaded_lazy_templates, choice);
        float force_load = FALSE;
        if (Dm.truthy(already_loaded))
        {
            object again = await tgui_alert(user, "Template already loaded.", "", Dm.list("Jump", "Load Again"));
            if (!AdminVerbGuard.still_allowed(user, R_ADMIN))
                return;
            if (Dm.eq(again, "Load Again"))
                force_load = TRUE;
        }

        var reservation = await SSmapping.lazy_load_template(choice, force: force_load) as datum_turf_reservation;
        if (reservation == null)
        {
            to_chat(user, span_boldwarning("Failed to load template!"));
            return;
        }

        if (Dm.eq(teleport_to_template, "Yes") && AdminVerbGuard.still_allowed(user, R_ADMIN))
        {
            if (user.mob is not mob_dead_observer)
            {
                await SSadmin_verbs.dynamic_invoke_verb(user, typeof(datum_admin_verb_admin_ghost));
            }
            await user.mob.forceMove(reservation.bottom_left_turfs[1] as atom);
            to_chat(user, span_boldnicegreen("Template loaded, you have been moved to the bottom left of the reservation."));
        }

        message_admins(Dm.text("[] has loaded lazy template '[]'", key_name_admin(user), choice));
    }
}

// tg: code/modules/admin/admin_verbs.dm:782  ADMIN_VERB(new_blackmarket_item, R_BUILD, "Create Black Market Item", ...)
public partial class datum_admin_verb_new_blackmarket_item : datum_admin_verb
{
    public override void __avd_register_args()
    {
        ____register_verb_arg(typeof(datum_admin_verb_new_blackmarket_item), "/datum/admin_verb/new_blackmarket_item/proc/__avd_do_verb", "object", VERB_ARG_TYPE_TYPEPATH, null, VERB_ARG_SOURCE_INPUT);
    }

    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        object @object = structured_args["object"];
        if (!Dm.truthy(@object))
        {
            to_chat(user, span_boldwarning("Failed! Provide a full or partial typepath!"));
            return;
        }
        // first: have admins select a typepath for the item they want to offer.
        Type chosen = await pick_closest_path(@object, make_types_fancy(subtypesof(typeof(obj))) as DmList) as Type;
        // second: poll admins for the name, description, price, and quantity.
        if (chosen == null)
            return;
        object name = await tgui_input_text(user, "Name of the item to sell?", "Item listing name", "Arcane Object", max_length: MAX_NAME_LEN);
        if (name == null)
            return;
        object description = await tgui_input_text(user, "Custom description of the item to sell?", "Item listing description", Dm.text("[]", Dm.initial(chosen, (atom a) => a.desc)), max_length: 200);
        if (description == null)
            return;
        object price = await tgui_input_number(user, "Price for the item listing?", "Item listing price", max_value: float.PositiveInfinity, min_value: 1, round_value: TRUE);
        if (price == null)
            return;
        object quantity = await tgui_input_number(user, "Quantity of the item to sell?", "Item listing quantity", @default: 1, max_value: 100, min_value: 1, round_value: TRUE);
        if (quantity == null)
            return;
        // lastly: pick a category for the item to go under
        object category = await tgui_input_list(user, "Category to list the item under?", "Item listing category", Dm.list(BLACKMARKET_CATEGORY_CLOTHING, BLACKMARKET_CATEGORY_CONSUMABLES, BLACKMARKET_CATEGORY_HOSTAGES, BLACKMARKET_CATEGORY_LOCAL_GOODS, BLACKMARKET_CATEGORY_MISC, BLACKMARKET_CATEGORY_FENCED_GOODS, BLACKMARKET_CATEGORY_TOOLS, BLACKMARKET_CATEGORY_WEAPONS));
        if (category == null)
            return;

        var admin_item = Dm.@new<datum_market_item>();
        // tg notes that the market type needs no pick while there is only one market.
        admin_item.item = chosen;
        SSblackbox.record_feedback("tally", "admin blackmarket items", 1, chosen);

        admin_item.name = name;
        admin_item.desc = description;
        admin_item.price = price;
        admin_item.stock = quantity;
        admin_item.category = category;
        admin_item.restockable = FALSE;

        SSmarket.admin_items_spawned++;
        admin_item.identifier = Dm.text("admin_[]", SSmarket.admin_items_spawned);

        SSmarket.initialize_admin_item(admin_item);
        log_admin(Dm.text("[] created a new black market item: [] ([]) for [] credits, of quantity [].", key_name(user), name, chosen, price, quantity));
        message_admins(Dm.text("[] created a new black market item: [] ([]) for [] credits, of quantity [].", key_name(user), name, chosen, price, quantity));

        BLACKBOX_LOG_ADMIN_VERB("Create Black Market Item");
    }
}

// tg: code/modules/admin/admin_verbs.dm:94  ADMIN_VERB(toggle_admin_esp, R_ADMIN, "Toggle Admin ESP", "Toggle to be able to see ghosts and invisimins.", ADMIN_CATEGORY_GAME)
public partial class datum_admin_verb_toggle_admin_esp : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        // Toggle OFF
        if (HAS_TRAIT(user.mob, TRAIT_ADMIN_ESP))
        {
            if (user.mob is mob_living living_user)
                living_user.remove_status_effect(typeof(datum_status_effect_admin_esp));
            else if (Dm.truthy(isobserver(user.mob)))
                user.mob.set_invis_see(SEE_INVISIBLE_OBSERVER);
            else
                user.mob.set_invis_see(SEE_INVISIBLE_LIVING);
            REMOVE_TRAIT(user.mob, TRAIT_ADMIN_ESP, ADMIN_TRAIT);
            to_chat(user.mob, span_adminnotice(Dm.text("Admin ESP off. You will no longer see []invisimins.", user.mob is mob_living ? "ghosts or " : "")), confidential: TRUE);
            return;
        }

        // Toggle ON
        if (user.mob is mob_living living_user_on)
            await living_user_on.apply_status_effect(typeof(datum_status_effect_admin_esp));
        else if (user.mob != null)
            user.mob.set_invis_see(SEE_INVISIBLE_ADMIN);
        else
        {
            to_chat(user.mob, span_warning("Admin ESP only works if you are in a mob!"), confidential: TRUE);
            return;
        }

        ADD_TRAIT(user.mob, TRAIT_ADMIN_ESP, ADMIN_TRAIT);
        to_chat(user.mob, span_adminnotice(Dm.text("Admin ESP on. You will now be able to see []invisimins.", user.mob is mob_living ? "ghosts and " : "")), confidential: TRUE);
    }
}

// tg: code/modules/admin/admin_verbs.dm:516  ADMIN_VERB(manage_sect, R_ADMIN, "Manage Religious Sect", "Manages the chaplain's religion.", ADMIN_CATEGORY_GAME)
public partial class datum_admin_verb_manage_sect : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        if (GLOB.religious_sect != null)
        {
            object you_sure = await tgui_alert(user, Dm.text("The Chaplain has already chosen [], override their selection?", GLOB.religious_sect.name), "Replace God?", Dm.list("Yes", "Cancel"));
            if (!Dm.eq(you_sure, "Yes"))
                return;
        }

        DmList choices = Dm.list();
        choices["nothing"] = null;
        foreach (Type sect in Dm.each_cast<Type>(subtypesof(typeof(datum_religion_sect))))
            choices[Dm.initial(sect, (datum_religion_sect p) => p.name)] = sect;
        object choice = await tgui_input_list(user, "Set new Chaplain sect", "God Picker", choices);
        if (choice == null)
            return;
        if (Dm.eq(choice, "nothing"))
        {
            reset_religious_sect();
            return;
        }
        await set_new_religious_sect(choices[choice], reset_existing: TRUE);
    }
}

// tg: code/modules/admin/admin_verbs.dm:547  ADMIN_VERB(populate_world, R_DEBUG, "Populate World", "Populate the world with test mobs.", ADMIN_CATEGORY_DEBUG)
public partial class datum_admin_verb_populate_world : datum_admin_verb
{
    public override void __avd_register_args()
    {
        ____register_verb_arg(typeof(datum_admin_verb_populate_world), "/datum/admin_verb/populate_world/proc/__avd_do_verb", "amount", VERB_ARG_TYPE_NUM, null, VERB_ARG_SOURCE_INPUT);
    }

    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        float amount = Dm.num(structured_args["amount"]);
        DmList outfits = subtypesof(typeof(datum_outfit));
        for (float i = 1; i <= amount; i++)
        {
            turf tile = get_safe_random_station_turf_equal_weight();
            var hooman = Dm.@new<mob_living_carbon_human>(tile);
            await hooman.equipOutfit(pick(outfits));
            // testing(...): tg's debug-build log line
        }
    }
}

// tg: code/modules/admin/admin_verbs.dm:632  ADMIN_VERB(debug_spell_requirements, R_DEBUG, "Debug Spell Requirements", "View all spells and their requirements.", ADMIN_CATEGORY_DEBUG)
public partial class datum_admin_verb_debug_spell_requirements : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        string header = "<tr><th>Name</th> <th>Requirements</th>";
        DmList all_requirements = Dm.list();
        DmList spells = subtypesof(typeof(datum_action_cooldown_spell));
        spells.Insert(1, typeof(datum_action_cooldown_spell));
        foreach (Type spell in Dm.each_cast<Type>(spells))
        {
            string spell_name = Dm.initial(spell, (datum_action_cooldown_spell p) => p.name) as string;
            if (spell_name == "Spell")
                continue;

            DmList real_reqs = Dm.list();
            object reqs = Dm.initial(spell, (datum_action_cooldown_spell p) => p.spell_requirements);
            if (Dm.truthy(Dm.bitand(reqs, SPELL_CASTABLE_AS_BRAIN)))
                real_reqs.Add("Castable as brain");
            if (Dm.truthy(Dm.bitand(reqs, SPELL_REQUIRES_HUMAN)))
                real_reqs.Add("Must be human");
            if (Dm.truthy(Dm.bitand(reqs, SPELL_REQUIRES_MIME_VOW)))
                real_reqs.Add("Must be miming");
            if (Dm.truthy(Dm.bitand(reqs, SPELL_REQUIRES_MIND)))
                real_reqs.Add("Must have a mind");
            if (Dm.truthy(Dm.bitand(reqs, SPELL_REQUIRES_NO_ANTIMAGIC)))
                real_reqs.Add("Must have no antimagic");
            if (Dm.truthy(Dm.bitand(reqs, SPELL_REQUIRES_STATION)))
                real_reqs.Add("Must be on the station z-level");
            if (Dm.truthy(Dm.bitand(reqs, SPELL_REQUIRES_WIZARD_GARB)))
                real_reqs.Add("Must have wizard clothes");

            all_requirements.Add(Dm.text("<tr><td>[]</td> <td>[]</td></tr>", spell_name, english_list(real_reqs, "No requirements")));
        }

        string page_style = "<style>table, th, td {border: 1px solid black;border-collapse: collapse;}</style>";
        string page_contents = Dm.text("[]<table style=\"width:100%\">[][]</table>", page_style, header, jointext(all_requirements, ""));
        var popup = Dm.@new<datum_browser>(user.mob, "spellreqs", "Spell Requirements", 600, 400);
        popup.set_content(page_contents);
        popup.open();
    }
}

// tg: code/modules/admin/admin_verbs.dm:320  ADMIN_VERB(reload_cards, R_DEBUG, "Reload Cards", "Reload all TCG cards.", ADMIN_CATEGORY_DEBUG)
public partial class datum_admin_verb_reload_cards : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        if (!Dm.truthy(SStrading_card_game.loaded))
        {
            message_admins("The card subsystem is not currently loaded");
            return;
        }
        SStrading_card_game.reloadAllCardFiles();
    }
}

// tg: code/modules/admin/admin_verbs.dm:326  ADMIN_VERB(validate_cards, R_DEBUG, "Validate Cards", "Validate the card settings.", ADMIN_CATEGORY_DEBUG)
public partial class datum_admin_verb_validate_cards : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        if (!Dm.truthy(SStrading_card_game.loaded))
        {
            message_admins("The card subsystem is not currently loaded");
            return;
        }
        object message = SStrading_card_game.check_cardpacks(SStrading_card_game.card_packs);
        message = Dm.add(message, SStrading_card_game.check_card_datums());
        if (Dm.truthy(message))
            message_admins(message);
        else
            message_admins("No errors found in card rarities or overrides.");
    }
}

// tg: code/modules/admin/admin_verbs.dm:337  ADMIN_VERB(test_cardpack_distribution, R_DEBUG, "Test Cardpack Distribution", "Test the distribution of a card pack.", ADMIN_CATEGORY_DEBUG)
public partial class datum_admin_verb_test_cardpack_distribution : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        if (!Dm.truthy(SStrading_card_game.loaded))
        {
            message_admins("The card subsystem is not currently loaded");
            return;
        }
        object pack = await tgui_input_list(user, "Which pack should we test?", "You fucked it didn't you", sort_list(SStrading_card_game.card_packs as DmList) as DmList);
        if (!Dm.truthy(pack))
            return;
        object batch_count = await tgui_input_number(user, "How many times should we open it?", "Don't worry, I understand");
        object batch_size = await tgui_input_number(user, "How many cards per batch?", "I hope you remember to check the validation");
        object guar = await tgui_input_number(user, "Should we use the pack's guaranteed rarity? If so, how many?", "We've all been there. Man you should have seen the old system");
        SStrading_card_game.check_card_distribution(pack, batch_size, batch_count, guar);
    }
}

// tg: code/modules/admin/admin_verbs.dm:349  ADMIN_VERB(print_cards, R_DEBUG, "Print Cards", "Print all cards to chat.", ADMIN_CATEGORY_DEBUG)
public partial class datum_admin_verb_print_cards : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        SStrading_card_game.printAllCards();
    }
}

// tg: code/modules/admin/admin_verbs.dm:571  ADMIN_VERB(spawn_debug_full_crew, R_DEBUG, "Spawn Debug Full Crew", "Creates a full crew for the station, flling datacore and assigning minds and jobs.", ADMIN_CATEGORY_DEBUG)
public partial class datum_admin_verb_spawn_debug_full_crew : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        if (!Dm.eq(SSticker.current_state, GAME_STATE_PLAYING))
        {
            to_chat(user, "You should only be using this after a round has setup and started.");
            return;
        }

        // Two input checks here to make sure people are certain when they're using this.
        if (!Dm.eq(await tgui_alert(user, "This command will create a bunch of dummy crewmembers with minds, job, and datacore entries, which will take a while and fill the manifest.", "Spawn Crew", Dm.list("Yes", "Cancel")), "Yes"))
            return;

        if (!Dm.truthy(user.is_localhost()) && !Dm.eq(await tgui_alert(user, "You are not on localhost! Are you sure?", "Spawn Crew (Be certain)", Dm.list("Yes", "Cancel")), "Yes"))
            return;

        // Find the observer spawn, so we have a place to dump the dummies.
        var observer_point = Dm.locate<obj_effect_landmark_observer_start>(GLOB.landmarks_list);
        turf destination = get_turf(observer_point);
        if (destination == null)
        {
            to_chat(user, "Failed to find the observer spawn to send the dummies.");
            return;
        }

        // Every crew job gets a dummy human with a mind, the job's gear and a manifest entry.
        float number_made = 0;
        foreach (object rank in Dm.each(SSjob.name_occupations))
        {
            datum_job job = SSjob.get_job(rank) as datum_job;
            if (!Dm.truthy(Dm.bitand(job.job_flags, JOB_CREW_MEMBER)))
                continue;

            var new_guy = Dm.@new<mob_dead_new_player>();
            await new_guy.mind_initialize();
            new_guy.mind.name = Dm.text("[] Dummy", rank);

            if (!Dm.truthy(SSjob.assign_role(new_guy, job, do_eligibility_checks: FALSE)))
            {
                qdel(new_guy);
                to_chat(user, Dm.text("[] wasn't able to be spawned.", rank));
                continue;
            }

            var character = Dm.@new<mob_living_carbon_human>(destination);
            character.name = Dm.str(new_guy.mind.name);
            await new_guy.mind.transfer_to(character);
            qdel(new_guy);

            await SSjob.equip_rank(character, job);
            await job.after_latejoin_spawn(character);

            Dm.append(ref SSticker.minds, character.mind);
            GLOB.manifest.inject(character);

            number_made++;
            CHECK_TICK();
        }

        to_chat(user, Dm.text("[] crewmembers have been created.", number_made));
    }
}

// tg: code/modules/admin/verbs/admin.dm:30  ADMIN_VERB(unprison, R_ADMIN, "UnPrison", ADMIN_VERB_NO_DESCRIPTION, ADMIN_CATEGORY_HIDDEN)
public partial class datum_admin_verb_unprison : datum_admin_verb
{
    public override void __avd_register_args()
    {
        ____register_verb_arg(typeof(datum_admin_verb_unprison), "/datum/admin_verb/unprison/proc/__avd_do_verb", "prisoner", VERB_ARG_TYPE_MOB, typeof(mob), VERB_ARG_SOURCE_WORLD);
    }

    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        var prisoner = structured_args["prisoner"] as mob;
        if (!Dm.truthy(is_centcom_level(prisoner.z)))
        {
            await tgui_alert(user, Dm.text("[] is not prisoned.", prisoner.name));
            return;
        }

        SSjob.send_to_late_join(prisoner);
        message_admins(Dm.text("[] has unprisoned []", key_name_admin(user), key_name_admin(prisoner)));
        log_admin(Dm.text("[] has unprisoned []", key_name(user), key_name(prisoner)));
        BLACKBOX_LOG_ADMIN_VERB("Unprison");
    }
}

public static partial class GlobalProcs
{
    /// Takes a stealthed ckey as input, returns the true key it represents
    // tg: code/modules/admin/admin_verbs.dm:173
    public static object findTrueKey(object stealth_key = null)
    {
        if (!Dm.truthy(stealth_key))
            return null;
        foreach (object potentialKey in Dm.each(GLOB.stealthminID))
            if (Dm.eq(GLOB.stealthminID[potentialKey], stealth_key))
                return potentialKey;
        return null;
    }

    /// Hands back a stealth ckey to use, guarenteed to be unique
    // tg: code/modules/admin/admin_verbs.dm:182
    public static string generateStealthCkey()
    {
        float guess = rand(0, 1000);
        while (findTrueKey("@" + num2text(guess)) != null) // the number is taken: the next one
            guess += 1;
        return "@" + num2text(guess);
    }
}

// Stealth Mode: the admin plays under a made-up key, and as a ghost is unseen even by other ghosts.
public partial class client
{
    // tg: code/modules/admin/admin_verbs.dm:2  #define STEALTH_MODE_TRAIT "stealth_mode" (the file's own)
    private const string STEALTH_MODE_TRAIT = "stealth_mode";

    /// Returns this client's stealthed ckey
    // tg: code/modules/admin/admin_verbs.dm:169
    public virtual object getStealthKey() => GLOB.stealthminID[ckey];

    // tg: code/modules/admin/admin_verbs.dm:198
    public virtual void createStealthKey()
    {
        GLOB.stealthminID[Dm.str(ckey)] = generateStealthCkey();
    }

    // tg: code/modules/admin/admin_verbs.dm:209
    public virtual async DmTask enable_stealth_mode()
    {
        string new_key = ckeyEx(await stripped_input(mob, "Enter your desired display name.", "Fake Key", Dm.str(key), 26));
        if (!Dm.truthy(new_key))
            return;
        holder.fakekey = new_key;
        createStealthKey();
        if (isobserver(mob))
        {
            mob.SetInvisibility(INVISIBILITY_ABSTRACT, INVISIBILITY_SOURCE_STEALTHMODE, INVISIBILITY_PRIORITY_ADMIN);
            mob.alpha = 0; //JUUUUST IN CASE
            mob.name = " ";
            mob.mouse_opacity = MOUSE_OPACITY_TRANSPARENT;
        }

        ADD_TRAIT(mob, TRAIT_ORBITING_FORBIDDEN, STEALTH_MODE_TRAIT);
        QDEL_NULL(ref mob.dm_atom_cold.orbiters);

        log_admin(Dm.text("[] has turned stealth mode ON", key_name(this)));
        message_admins(Dm.text("[] has turned stealth mode ON", key_name_admin(this)));
    }

    // tg: code/modules/admin/admin_verbs.dm:227
    public virtual void disable_stealth_mode()
    {
        holder.fakekey = null;
        if (isobserver(mob))
        {
            mob.RemoveInvisibility(INVISIBILITY_SOURCE_STEALTHMODE);
            if (!HAS_TRAIT_FROM(mob, TRAIT_INVISIMIN, ADMIN_TRAIT)) // Don't reset our alpha if we're also invisimin'd
                mob.alpha = Dm.num(Dm.initial(mob, (atom p) => p.alpha));
            if (mob.mind != null)
                mob.name = Dm.str(Dm.truthy(mob.mind.ghostname) ? mob.mind.ghostname : mob.mind.name);
            else
                mob.name = Dm.str(mob.real_name);
            mob.mouse_opacity = Dm.num(Dm.initial(mob, (atom p) => p.mouse_opacity));
        }

        REMOVE_TRAIT(mob, TRAIT_ORBITING_FORBIDDEN, STEALTH_MODE_TRAIT);

        log_admin(Dm.text("[] has turned stealth mode OFF", key_name(this)));
        message_admins(Dm.text("[] has turned stealth mode OFF", key_name_admin(this)));
    }
}

// tg: code/modules/admin/admin_verbs.dm:201  ADMIN_VERB(stealth, R_STEALTH, "Stealth Mode", "Toggle stealth.", ADMIN_CATEGORY_MAIN)
public partial class datum_admin_verb_stealth : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        if (Dm.truthy(user.holder.fakekey))
            user.disable_stealth_mode();
        else
            await user.enable_stealth_mode();

        BLACKBOX_LOG_ADMIN_VERB("Stealth Mode");
    }
}

// tg: code/modules/admin/admin_verbs.dm:62  ADMIN_VERB(invisimin, R_ADMIN, "Invisimin", "Toggles ghost-like invisibility.", ADMIN_CATEGORY_GAME)
public partial class datum_admin_verb_invisimin : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        bool off = HAS_TRAIT(user.mob, TRAIT_INVISIMIN);
        if (user.mob is mob_living living)
            DevCommands.Invisimin(living); // DEVIATION(DV576): a living admin is see-through and visible to ghosts
        else
        {
            DmList traits = Dm.list(TRAIT_INVISIMIN, TRAIT_ORBITING_FORBIDDEN, TRAIT_MOVE_PHASING, TRAIT_PIERCEIMMUNE, TRAIT_INVISIBLE_TO_CAMERA);
            if (off)
            {
                user.mob.remove_traits(traits, ADMIN_TRAIT);
                user.mob.add_to_all_human_data_huds();
                user.mob.RemoveInvisibility(INVISIBILITY_SOURCE_INVISIMIN);
                if (isobserver(user.mob) && !Dm.truthy(user.holder.fakekey)) // Set the alpha back if we're not still stealth mode
                    user.mob.alpha = Dm.num(Dm.initial(user.mob, (atom p) => p.alpha));
            }
            else
            {
                user.mob.add_traits(traits, ADMIN_TRAIT);
                user.mob.remove_from_all_data_huds();
                user.mob.SetInvisibility(INVISIBILITY_ADMIN, INVISIBILITY_SOURCE_INVISIMIN, INVISIBILITY_PRIORITY_ADMIN);
                if (isobserver(user.mob))
                    user.mob.alpha = 0;
                QDEL_NULL(ref user.mob.dm_atom_cold.orbiters);
            }
        }
        to_chat(user, span_adminnotice(span_bold(off ? "Invisimin off. Invisibility reset." : "Invisimin on. You are now invisible to players and ghosts.")));
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/admin/admin_verbs.dm:694  ADMIN_VERB(library_control, R_BAN, "Library Management", "List and manage the Library.", ADMIN_CATEGORY_MAIN)
public partial class datum_admin_verb_library_control : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        user.holder.library_manager ??= await Dm.new_async<obj_machinery_computer_libraryconsole_admin_only_do_not_map_in_you_fucker>(null);
        await user.holder.library_manager.ui_interact(user.mob);
        BLACKBOX_LOG_ADMIN_VERB("Library Management");
    }
}
