// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/flesh_lore.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The Path of Flesh: the starting knowledge whose grasp turns dead humanoids into ghouls, the Imperfect Ritual's voiceless dead, the
// blade upgrade that opens wounds and the ascension that sheds the human form. The column, Knitting of Flesh, the armour and the
// summoning rituals are data only and live from the generated block (the spell and the summons are in their own files).
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_knowledge_flesh_lore;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:53
public partial class datum_heretic_knowledge_limited_amount_starting_base_flesh : datum_heretic_knowledge_limited_amount_starting
{
    /// The max amount of health a ghoul has.
    // tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:107  #define GHOUL_MAX_HEALTH 25
    public const int GHOUL_MAX_HEALTH = 25;

    // tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:70
    public override async DmTask on_research(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_research(user, our_heretic);
        var summon_objective = Dm.@new<datum_objective_heretic_summon>();
        summon_objective.owner = our_heretic.owner;
        Dm.append(our_heretic.objectives, summon_objective);

        to_chat(user, span_mansus(I18n.T(Tx.undertaking_the_path_of_flesh_you_are)));
        await our_heretic.owner.announce_objectives();
    }

    // tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:78
    public override object on_mansus_grasp(mob_living source = null, mob_living target = null)
    {
        object dot = base.on_mansus_grasp(source, target);

        if (target.stat != DEAD)
            return dot;

        if (created_items != null && created_items.Count >= Dm.num(limit))
        {
            target.balloon_alert(source, I18n.T(Tx.at_ghoul_limit));
            return COMPONENT_BLOCK_HAND_USE;
        }

        if (HAS_TRAIT(target, TRAIT_HUSK))
        {
            target.balloon_alert(source, I18n.T(Tx.husked));
            return COMPONENT_BLOCK_HAND_USE;
        }

        if (!IS_VALID_GHOUL_MOB(target))
        {
            target.balloon_alert(source, I18n.T(Tx.invalid_body));
            return COMPONENT_BLOCK_HAND_USE;
        }

        target.grab_ghost();

        // The grab failed, so they're mindless or playerless. We can't continue
        if (target.mind == null || target.client == null)
        {
            target.balloon_alert(source, I18n.T(Tx.no_soul));
            return COMPONENT_BLOCK_HAND_USE;
        }

        Waiting.NoSleep(make_ghoul(source, target as mob_living_carbon_human));
        return dot;
    }

    /// Makes [victim] into a ghoul.
    // tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:110
    public virtual async DmTask make_ghoul(mob_living user = null, mob_living_carbon_human victim = null)
    {
        user.log_message(Dm.text("created a ghoul, controlled by [].", key_name(victim)), LOG_GAME);
        message_admins(Dm.text("[] created a ghoul, [].", ADMIN_LOOKUPFLW(user), ADMIN_LOOKUPFLW(victim)));

        await victim.apply_status_effect(
            typeof(datum_status_effect_ghoul),
            GHOUL_MAX_HEALTH,
            user.mind,
            Dm.@new<datum_callback>(this, nameof(apply_to_ghoul)),
            Dm.@new<datum_callback>(this, nameof(remove_from_ghoul)));
    }

    /// Callback for the ghoul status effect - Tracking all of our ghouls
    // tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:122
    public virtual void apply_to_ghoul(mob_living ghoul = null)
    {
        created_items ??= Dm.list();
        Dm.append(created_items, WEAKREF(ghoul)); // LAZYADD
    }

    /// Callback for the ghoul status effect - Tracking all of our ghouls
    // tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:127
    public virtual void remove_from_ghoul(mob_living ghoul = null)
    {
        LAZYREMOVE(ref created_items, WEAKREF(ghoul));
    }
}

// tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:131
public partial class datum_heretic_knowledge_limited_amount_flesh_ghoul : datum_heretic_knowledge_limited_amount
{
    /// The max amount of health a voiceless dead has.
    // tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:197  #define MUTE_MAX_HEALTH 50
    public const int MUTE_MAX_HEALTH = 50;

    // tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:143
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.recipe_snowflake_check(user, atoms, selected_atoms, loc);
        if (!Dm.truthy(dot))
            return FALSE;

        foreach (mob_living_carbon_human body in Dm.each<mob_living_carbon_human>(atoms))
        {
            if (body.stat != DEAD)
                continue;
            if (!IS_VALID_GHOUL_MOB(body) || HAS_TRAIT(body, TRAIT_HUSK))
            {
                to_chat(user, span_hierophant_warning(I18n.T(Tx.is_not_in_a_valid_state_to, body)));
                continue;
            }

            // We'll select any valid bodies here. If they're clientless, we'll give them a new one.
            Dm.append(selected_atoms, body);
            return TRUE;
        }

        loc.balloon_alert(user, I18n.T(Tx.ritual_failed_no_valid_body));
        return FALSE;
    }

    // tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:162
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        var soon_to_be_ghoul = Dm.locate_type(typeof(mob_living_carbon_human), selected_atoms) as mob_living_carbon_human;
        if (QDELETED(soon_to_be_ghoul)) // No body? No ritual
        {
            stack_trace(Dm.text("[] reached on_finished_recipe without a human in selected_atoms to make a ghoul out of.", type), "code/modules/antagonists/heretic/knowledge/flesh_lore.dm", 165);
            loc.balloon_alert(user, I18n.T(Tx.ritual_failed_no_valid_body));
            return FALSE;
        }

        soon_to_be_ghoul.grab_ghost();

        if (soon_to_be_ghoul.mind == null || soon_to_be_ghoul.client == null)
        {
            message_admins(Dm.text("[] is creating a voiceless dead of a body with no player.", ADMIN_LOOKUPFLW(user)));
            var chosen_one = await SSpolling.poll_ghosts_for_target(
                question: I18n.T(Tx.do_you_want_to_play_as_a, span_danger(Dm.text("[]", soon_to_be_ghoul.real_name)), span_notice(I18n.T(Tx.voiceless_dead))),
                check_jobban: ROLE_HERETIC,
                role: ROLE_HERETIC,
                poll_time: 5 * SECONDS,
                checked_target: soon_to_be_ghoul,
                alert_pic: mutable_appearance(Dm.resource("icons/mob/human/human.dmi"), "husk"),
                jump_target: soon_to_be_ghoul,
                role_name_text: I18n.T(Tx.voiceless_dead)) as mob;
            if (chosen_one == null)
            {
                loc.balloon_alert(user, I18n.T(Tx.ritual_failed_no_ghosts));
                return FALSE;
            }
            message_admins(Dm.text("[] has taken control of ([]) to replace an AFK player.", key_name_admin(chosen_one), key_name_admin(soon_to_be_ghoul)));
            soon_to_be_ghoul.ghostize(FALSE);
            soon_to_be_ghoul.PossessByPlayer(chosen_one.key);
        }

        Dm.remove(selected_atoms, soon_to_be_ghoul);
        await make_ghoul(user, soon_to_be_ghoul);
        return TRUE;
    }

    /// Makes [victim] into a ghoul.
    // tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:199
    public virtual async DmTask make_ghoul(mob_living user = null, mob_living_carbon_human victim = null)
    {
        user.log_message(Dm.text("created a voiceless dead, controlled by [].", key_name(victim)), LOG_GAME);
        message_admins(Dm.text("[] created a voiceless dead, [].", ADMIN_LOOKUPFLW(user), ADMIN_LOOKUPFLW(victim)));

        await victim.apply_status_effect(
            typeof(datum_status_effect_ghoul),
            MUTE_MAX_HEALTH,
            user.mind,
            Dm.@new<datum_callback>(this, nameof(apply_to_ghoul)),
            Dm.@new<datum_callback>(this, nameof(remove_from_ghoul)));
    }

    /// Callback for the ghoul status effect - Tracks all of our ghouls and applies effects
    // tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:210
    public virtual void apply_to_ghoul(mob_living ghoul = null)
    {
        created_items ??= Dm.list();
        Dm.append(created_items, WEAKREF(ghoul)); // LAZYADD
        ADD_TRAIT(ghoul, TRAIT_MUTE, MAGIC_TRAIT);
    }

    /// Callback for the ghoul status effect - Tracks all of our ghouls and applies effects
    // tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:216
    public virtual void remove_from_ghoul(mob_living ghoul = null)
    {
        LAZYREMOVE(ref created_items, WEAKREF(ghoul));
        REMOVE_TRAIT(ghoul, TRAIT_MUTE, MAGIC_TRAIT);
    }
}

// tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:261
public partial class datum_heretic_knowledge_blade_upgrade_flesh : datum_heretic_knowledge_blade_upgrade
{
    // tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:271
    public override async DmTask do_melee_effects(mob_living source = null, mob_living target = null, obj_item_melee_sickly_blade blade = null)
    {
        if (target is not mob_living_carbon carbon_target || source == target)
            return;

        var bodypart = pick(carbon_target.get_bodyparts()) as obj_item_bodypart;
        var crit_wound = Dm.@new(wound_type) as datum_wound;
        await crit_wound.apply_wound(bodypart, attack_direction: get_dir(source, target));
    }
}

// tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:315
public partial class datum_heretic_knowledge_ultimate_flesh_final : datum_heretic_knowledge_ultimate
{
    // tg: code/modules/antagonists/heretic/knowledge/flesh_lore.dm:315
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.on_finished_recipe(user, selected_atoms, loc);
        var worm_spell = Dm.@new<datum_action_cooldown_spell_shapeshift_shed_human_form>(user.mind);
        await worm_spell.Grant(user);

        var heretic_datum = GET_HERETIC(user) as datum_antagonist_heretic;
        var grasp_ghoul = heretic_datum.get_knowledge(typeof(datum_heretic_knowledge_limited_amount_starting_base_flesh)) as datum_heretic_knowledge_limited_amount_starting_base_flesh;
        grasp_ghoul.limit = Dm.num(grasp_ghoul.limit) * 3;
        var ritual_ghoul = heretic_datum.get_knowledge(typeof(datum_heretic_knowledge_limited_amount_flesh_ghoul)) as datum_heretic_knowledge_limited_amount_flesh_ghoul;
        ritual_ghoul.limit = Dm.num(ritual_ghoul.limit) * 3;
        var blade_ritual = heretic_datum.get_knowledge(typeof(datum_heretic_knowledge_limited_amount_starting_base_flesh)) as datum_heretic_knowledge_limited_amount_starting_base_flesh;
        blade_ritual.limit = 999;
        return dot;
    }
}
