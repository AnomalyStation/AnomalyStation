// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/starting_lore.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Heretic starting knowledge.

public partial class datum_controller_global_vars
{
    /// Global list of all heretic knowledge that have is_starting_knowledge = TRUE. List of PATHS.
    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:4  GLOBAL_LIST_INIT(heretic_start_knowledge, initialize_starting_knowledge())
    public DmList heretic_start_knowledge;

    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:4
    public virtual void InitGlobalheretic_start_knowledge()
    {
        heretic_start_knowledge = initialize_starting_knowledge() as DmList;
        Dm.append(ref gvars_datum_init_order, "heretic_start_knowledge");
    }
}

public static partial class GlobalProcs
{
    /**
     * Returns a list of all heretic knowledge TYPEPATHS
     * that have route set to PATH_START.
     */
    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:10
    public static object initialize_starting_knowledge()
    {
        DmList result = Dm.list();
        foreach (Type knowledge in Dm.each<Type>(subtypesof(typeof(datum_heretic_knowledge))))
        {
            if (Dm.initial(knowledge, (datum_heretic_knowledge p) => p.is_starting_knowledge) != TRUE)
                continue;
            // DEVIATION(DV1455): a starting knowledge whose own procs are not ported yet (the sacrifice's) waits for its part
            if (knowledge.IsDefined(typeof(DmInertAttribute), inherit: false))
                continue;
            Dm.append(result, knowledge);
        }
        return result;
    }
}

/*
 * The base heretic knowledge. Grants the Mansus Grasp spell.
 */
// tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:19
public partial class datum_heretic_knowledge_spell_basic : datum_heretic_knowledge_spell
{
    // Heretics can enhance their fishing rods to fish better - fishing content.
    // Lasts until successfully fishing something up.
    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:33
    public override async DmTask on_gain(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_gain(user, our_heretic);
        RegisterSignal(user, COMSIG_TOUCH_HANDLESS_CAST, nameof(on_grasp_cast));
        RegisterSignal(our_heretic, COMSIG_HERETIC_INFLUENCE_DRAINED, nameof(on_influence_tap));
        RegisterSignal(our_heretic, COMSIG_HERETIC_SACRIFICE, nameof(on_sacrifice));
    }

    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:39
    public override async DmTask on_lose(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_lose(user, our_heretic);
        UnregisterSignal(user, COMSIG_TOUCH_HANDLESS_CAST);
        UnregisterSignal(our_heretic, COMSIG_HERETIC_INFLUENCE_DRAINED);
        UnregisterSignal(our_heretic, COMSIG_HERETIC_SACRIFICE);
    }

    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:45
    public virtual object on_grasp_cast(mob_living_carbon cast_on = null, datum_action_cooldown_spell_touch touch_spell = null)
    {
        // Not a grasp, we dont want this to activate with say star or mending touch.
        if (!Dm.istype(touch_spell, action_to_add))
            return NONE;

        if (cast_on.get_active_held_item() is not obj_item_fishing_rod held_rod || HAS_TRAIT(held_rod, TRAIT_ROD_MANSUS_INFUSED))
            return NONE;

        Waiting.Detach(cast_on.say(message: "R'CH T'H F'SH!", forced: "fishing rod infusion invocation"));
        playsound(cast_on, Dm.initial(typeof(datum_action_cooldown_spell_touch_mansus_grasp), (datum_action_cooldown_spell p) => p.sound), 15);
        cast_on.visible_message(span_notice(I18n.T("[] snaps [] fingers next to [], covering it in a burst of purple flames!", cast_on, cast_on.p_their(), held_rod)));

        ADD_TRAIT(held_rod, TRAIT_ROD_MANSUS_INFUSED, REF(held_rod));
        held_rod.difficulty_modifier -= 20;
        RegisterSignal(held_rod, COMSIG_FISHING_ROD_CAUGHT_FISH, nameof(unfuse));
        held_rod.add_filter("mansus_infusion", 2, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", COLOR_VOID_PURPLE), Dm.kv("size", 1)));
        return COMPONENT_CAST_HANDLESS;
    }

    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:66
    public virtual void unfuse(obj_item_fishing_rod item = null, object reward = null, mob user = null)
    {
        if (Dm.eq(reward, FISHING_INFLUENCE) || prob(35))
        {
            item.remove_filter("mansus_infusion");
            REMOVE_TRAIT(item, TRAIT_ROD_MANSUS_INFUSED, REF(item));
            item.difficulty_modifier += 20;
        }
    }

    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:72
    public virtual void on_influence_tap(params object[] __extra)
    {
        Waiting.NoSleep(add_charges(max_charges));
    }

    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:76
    public virtual void on_sacrifice(params object[] __extra)
    {
        Waiting.NoSleep(add_charges(max_charges));
    }
}

/**
 * The Living Heart heretic knowledge.
 *
 * Gives the heretic a living heart.
 * Also includes a ritual to turn their heart into a living heart.
 */
// tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:86
public partial class datum_heretic_knowledge_living_heart : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:109  var/static/list/backup_organs
    private static DmList backup_organs => TgState.Current.datum_heretic_knowledge_living_heart__backup_organs ??= Dm.list(
        Dm.kv(ORGAN_SLOT_LUNGS, typeof(obj_item_organ_lungs)),
        Dm.kv(ORGAN_SLOT_LIVER, typeof(obj_item_organ_liver)),
        Dm.kv(ORGAN_SLOT_STOMACH, typeof(obj_item_organ_stomach)));

    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:102
    public override async DmTask on_research(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_research(user, our_heretic);

        var where_to_put_our_heart = user.get_organ_slot(our_heretic.living_heart_organ_slot) as obj_item_organ;
        // Our heart slot is not valid to put a heart
        if (!Dm.truthy(is_valid_heart(where_to_put_our_heart)))
            where_to_put_our_heart = null;

        // If a heretic is made from a species without a heart, we need to find a backup.
        if (where_to_put_our_heart == null)
        {
            foreach (string backup_slot in Dm.each<string>(backup_organs))
            {
                var look_for_backup = user.get_organ_slot(backup_slot) as obj_item_organ;
                // This backup slot is not a valid slot to put a heart
                if (!Dm.truthy(is_valid_heart(look_for_backup)))
                    continue;

                // We found a replacement place to put our heart
                where_to_put_our_heart = look_for_backup;
                our_heretic.living_heart_organ_slot = backup_slot;
                to_chat(user, span_boldnotice(I18n.T("As your species does not have a heart, your Living Heart is located in your [].", look_for_backup.name)));
                break;
            }
        }

        if (where_to_put_our_heart != null)
        {
            await where_to_put_our_heart.AddComponent(typeof(datum_component_living_heart));
            desc = I18n.T("Grants you a Living Heart, tied to your [], allowing you to track sacrifice targets.", where_to_put_our_heart.name);
            transmute_text = I18n.T("Should you lose your [], you can transmute a poppy and a pool of blood to awaken your [] into a Living Heart. Cybernetic []\\s will block the ritual!",
                where_to_put_our_heart.name, where_to_put_our_heart.name, where_to_put_our_heart.name);
        }
        else
        {
            to_chat(user, span_boldnotice(I18n.T("You don't have a heart, or any chest organs for that matter. You didn't get a Living Heart because of it.")));
        }
    }

    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:135
    public override DmTask on_lose(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        if (user.get_organ_slot(our_heretic.living_heart_organ_slot) is obj_item_organ our_living_heart)
            qdel(our_living_heart.GetComponent(typeof(datum_component_living_heart)));
        return DmTask.CompletedTask;
    }

    // Don't bother letting them invoke this ritual if they have a Living Heart already in their chest
    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:141
    public override object can_be_invoked(datum_antagonist_heretic invoker = null)
    {
        if (Dm.eq(invoker.has_living_heart(), HERETIC_HAS_LIVING_HEART))
            return FALSE;
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:146
    public override DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        var our_heretic = GET_HERETIC(user);
        var our_living_heart = user.get_organ_slot(our_heretic.living_heart_organ_slot) as obj_item_organ;
        // No heart, nothing to give living heart to
        if (QDELETED(our_living_heart))
        {
            loc.balloon_alert(user, I18n.T("ritual failed, no []!", our_heretic.living_heart_organ_slot));
            return DmTask<object>.FromResult(FALSE);
        }

        // For sanity's sake, check if they've got a living heart -
        // even though it's not invokable if you already have one,
        // they may have gained one unexpectantly in between now and then
        if (HAS_TRAIT(our_living_heart, TRAIT_LIVING_HEART))
        {
            loc.balloon_alert(user, I18n.T("ritual failed, already have a living heart!"));
            return DmTask<object>.FromResult(FALSE);
        }

        // By this point they are making a new heart
        // If their current heart is organic / not synthetic, we can continue the ritual as normal
        if (Dm.truthy(is_valid_heart(our_living_heart)))
            return DmTask<object>.FromResult(TRUE);

        loc.balloon_alert(user, I18n.T("ritual failed, [] can't be awakened!", our_heretic.living_heart_organ_slot)); // "heart can't be awakened!"
        return DmTask<object>.FromResult(FALSE);
    }

    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:169
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        var our_heretic = GET_HERETIC(user);
        var our_new_heart = user.get_organ_slot(our_heretic.living_heart_organ_slot) as obj_item_organ;
        // Don't delete our shiny new heart
        Dm.remove(selected_atoms, our_new_heart);
        // Make it the living heart
        await our_new_heart.AddComponent(typeof(datum_component_living_heart));
        to_chat(user, span_warning(I18n.T("You feel your [] begin pulse faster and faster as it awakens!", our_new_heart.name)));
        playsound(user, Dm.resource("sound/effects/magic/demon_consume.ogg"), 50, TRUE);
        return TRUE;
    }

    /// Checks if the passed heart is a valid heart to become a living heart
    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:182
    public virtual object is_valid_heart(obj_item_organ new_heart = null)
    {
        if (QDELETED(new_heart))
            return FALSE;
        if (Dm.truthy(Dm.bitand(new_heart.organ_flags, Dm.bitor(ORGAN_UNUSABLE, Dm.bitor(ORGAN_ROBOTIC, ORGAN_FAILING)))))
            return FALSE;

        return TRUE;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:190
public partial class datum_heretic_knowledge_feast_of_owls : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:203
    public override object can_be_invoked(datum_antagonist_heretic invoker = null) => !Dm.truthy(invoker.feast_of_owls) ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:206
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        object alert = await tgui_alert(user, I18n.T("Do you really want to forsake your ascension? This action cannot be reverted."), I18n.T("Feast of Owls"), Dm.list(I18n.T("Yes I'm sure"), I18n.T("No")), 30 * SECONDS);
        if (!Dm.eq(alert, I18n.T("Yes I'm sure")) || QDELETED(user) || QDELETED(this) || get_dist(user, loc) > 2)
            return FALSE;
        var heretic_datum = GET_HERETIC(user);
        if (QDELETED(heretic_datum) || Dm.truthy(heretic_datum.feast_of_owls))
            return FALSE;

        heretic_datum.feast_of_owls = TRUE;
        heretic_datum.update_heretic_aura();
        await user.set_temp_blindness(reward * 1 * SECONDS);
        await user.AdjustParalyzed(reward * 1 * SECONDS);
        user.playsound_local(get_turf(user), Dm.resource("sound/music/antag/heretic/heretic_gain_intense.ogg"), 100, FALSE, pressure_affected: FALSE, use_reverb: FALSE);
        for (int i = 1; i <= reward; i++)
        {
            await user.emote("scream");
            playsound(loc, Dm.resource("sound/items/eatfood.ogg"), 100, TRUE);
            await heretic_datum.adjust_knowledge_points(1);

            to_chat(user, span_danger(I18n.T("You feel something invisible tearing away at your very essence!")));
            user.do_jitter_animation();
            await sleep(1 * SECONDS);
            if (QDELETED(user) || QDELETED(heretic_datum))
                return FALSE;
        }

        to_chat(user, span_danger(span_big(I18n.T("Your ambition is ravaged, but something powerful remains in its wake..."))));
        object drain_message = pick_list(HERETIC_INFLUENCE_FILE, "drain_message");
        to_chat(user, span_hypnophrase(span_big(Dm.text("[]", drain_message))));
        return TRUE;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/heretic/knowledge/starting_lore.dm:109  var/static/list/backup_organs
    internal DmList datum_heretic_knowledge_living_heart__backup_organs;
}
