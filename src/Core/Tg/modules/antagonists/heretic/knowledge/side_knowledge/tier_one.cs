// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// Tier 1 knowledge: stealth and general utility. The knowledges with no procs (the void cloak, Ashen Eyes, the Priest's
// Ritual, the phylactery, the crucible, the eldritch coin, the amber focus and the blessed poppy) are data only and live
// from the generated block; this file holds the ones with procs.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * This allows heretics to choose if they want to rush all the influences and take them stealthily, or
 * Construct a codex and take what's left with more points.
 */
// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm:105
public partial class datum_heretic_knowledge_codex_cicatrix : datum_heretic_knowledge
{
    // tg keeps this typecache in a static; it is three types, so it is built per check here.
    private static DmList non_mob_bindings() => typecacheof(Dm.list(
        typeof(obj_item_stack_sheet_leather),
        typeof(obj_item_stack_sheet_animalhide),
        typeof(obj_item_food_deadmouse))) as DmList;

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm:131
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.recipe_snowflake_check(user, atoms, selected_atoms, loc);
        if (!Dm.truthy(dot))
            return FALSE;

        DmList bindings = non_mob_bindings();
        foreach (object thingy in Dm.each<object>(atoms))
        {
            if (Dm.truthy(is_type_in_typecache(thingy, bindings)))
            {
                // DEVIATION(DV1458): a leather or hide stack is not added here. The rune splits the binding it needs off
                // the stack it matched and then merges into the stack it finds among the selected atoms, which tg's line
                // makes the same stack, so the ritual crashed ("Stack attempted to merge into itself"). The dead mouse,
                // not a stack, is added as tg does.
                if (thingy is not obj_item_stack)
                    Dm.append(selected_atoms, thingy);
                return TRUE;
            }
            else if (thingy is mob_living body)
            {
                if (body.stat != DEAD)
                    continue;
                Dm.append(selected_atoms, body);
                return TRUE;
            }
        }
        return FALSE;
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm:148
    public override async DmTask cleanup_atoms(DmList selected_atoms = null)
    {
        var body = Dm.locate<mob_living>(selected_atoms);
        if (body == null)
        {
            await base.cleanup_atoms(selected_atoms);
            return;
        }
        // A golem or an android doesn't have skin!
        string exterior_text = "skin";
        // If carbon, it's the limb. If not, it's the body.
        atom_movable ripped_thing = body;

        // We will check if it's a carbon's body.
        // If it is, we will damage a random bodypart, and check that bodypart for its body type, to select between 'skin' or 'exterior'.
        if (body is mob_living_carbon carbody)
        {
            var bodypart = pick(carbody.get_bodyparts() as DmList) as obj_item_bodypart;
            ripped_thing = bodypart;

            await carbody.apply_damage(25, BRUTE, bodypart, sharpness: SHARP_EDGED);
            if (!Dm.truthy(Dm.bitand(bodypart.bodytype, BODYTYPE_ORGANIC)))
                exterior_text = "exterior";
        }
        else
        {
            await body.apply_damage(25, BRUTE, sharpness: SHARP_EDGED);
            // If it is not a carbon mob, we will just check biotypes and damage it directly.
            if (Dm.truthy(Dm.bitand(body.mob_biotypes, Dm.bitor(MOB_MINERAL, MOB_ROBOTIC))))
                exterior_text = "exterior";
        }

        // Procure book for flavor text. This is why we call parent at the end.
        var le_book = Dm.locate<obj_item_book>(selected_atoms);
        if (le_book == null)
            stack_trace(Dm.text("Somehow, no book in codex cicatrix selected atoms! []", english_list(selected_atoms)), "code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm", 171);
        playsound(body, Dm.resource("sound/items/poster/poster_ripped.ogg"), 100, TRUE);
        body.do_jitter_animation();
        body.visible_message(span_danger(I18n.T("An awful ripping sound is heard as []'s [] is ripped straight out, wrapping around [], turning into an eldritch shade of blue!",
            ripped_thing, exterior_text == "skin" ? I18n.T("skin") : I18n.T("exterior"), (object)le_book ?? I18n.T("the book"))));
        await base.cleanup_atoms(selected_atoms);
    }
}

/**
 * Warren King's Welcome
 * Offers an alternative way besides stealing an ID or visiting the HoP to gain access to maintenance
 * Additionally changes all nearby airlock's access's to ACCESS_HERETIC
 */
// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm:184
public partial class datum_heretic_knowledge_bookworm : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm:204
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.recipe_snowflake_check(user, atoms, selected_atoms, loc);
        foreach (obj_item_card_id used_id in Dm.each<obj_item_card_id>(atoms))
            Dm.append(selected_atoms, used_id);
        if (user.get_idcard(hand_first: TRUE) is obj_item_card user_card)
            Dm.append(selected_atoms, user_card);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm:212
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        await base.on_finished_recipe(user, selected_atoms, loc);
        foreach (obj_item_card_id improved_id in Dm.each<obj_item_card_id>(selected_atoms))
        {
            improved_id.add_access(Dm.list(ACCESS_MAINT_TUNNELS, ACCESS_EXTERNAL_AIRLOCKS, ACCESS_HERETIC), mode: FORCE_ADD_ALL);
            Dm.remove(selected_atoms, improved_id);
        }
        foreach (obj_machinery_door_airlock door in Dm.each<obj_machinery_door_airlock>(view(7, loc)))
        {
            door.req_one_access = null;
            door.req_access = Dm.list(ACCESS_HERETIC);
            if (door.wires != null)
                Waiting.NoSleep(door.wires.cut(WIRE_AI));
            Dm.@new<obj_effect_temp_visual_eldritch_sparks>(door.loc);
            var light = Dm.@new<obj_effect_light_emitter>(door.loc);
            await light.set_light(1.75f, 1.5f, COLOR_PUCE);
            _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), light), 1 * SECONDS,
                file: "code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm", line: 224); // QDEL_IN
            playsound(door, Dm.resource("sound/effects/magic.ogg"), 20, vary: TRUE, extrarange: SILENCED_SOUND_EXTRARANGE, ignore_walls: FALSE);
            playsound(door, SFX_SPARKS, 33, vary: TRUE, extrarange: SILENCED_SOUND_EXTRARANGE, ignore_walls: FALSE);
        }

        return TRUE;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm:250
public partial class datum_heretic_knowledge_miraculous_mirror : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm:267
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.recipe_snowflake_check(user, atoms, selected_atoms, loc);
        foreach (obj_item_organ_eyes eye in Dm.each<obj_item_organ_eyes>(atoms))
        {
            if (!Dm.truthy(IS_ORGANIC_ORGAN(eye)))
                Dm.remove(atoms, eye);
        }
        return dot;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm:273
public partial class datum_heretic_knowledge_spell_cloak_of_shadows : datum_heretic_knowledge_spell
{
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm:284
    public override object spell_check(datum_action the_spell = null, object feedback = null)
    {
        datum_antagonist_heretic heretic_datum = GET_HERETIC(the_spell.owner);
        if (Dm.truthy(heretic_datum?.has_living_heart()))
            return base.spell_check(the_spell, feedback);

        if (Dm.truthy(feedback))
            to_chat(the_spell.owner, span_mansus(I18n.T("You need a Living Heart to cast []!", the_spell)));
        return SPELL_CANCEL_CAST;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm:293
public partial class datum_heretic_knowledge_lodestone : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm:310
    public override DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        foreach (obj whatever in Dm.each<obj>(atoms))
        {
            if (whatever is obj_item_gps || Dm.truthy(whatever.anchored))
                continue;
            Dm.append(selected_atoms, whatever);
        }

        if (Dm.length(selected_atoms) == 0)
        {
            loc.balloon_alert(user, I18n.T("no items to imbue!"));
            return DmTask<object>.FromResult(FALSE);
        }
        return DmTask<object>.FromResult(TRUE);
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm:322
    public override DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        int lodestones_created = 0;

        DmList valuable_pool = Dm.list();
        DmList equipment_pool = Dm.list();
        DmList weapon_pool = Dm.list();
        DmList item_pool = Dm.list();
        DmList leftover_pool = Dm.list();
        foreach (obj new_trackable in Dm.each<obj>(selected_atoms))
        {
            if (new_trackable is obj_item_gps)
                continue;

            if (Dm.truthy(Dm.bitand(new_trackable.resistance_flags, INDESTRUCTIBLE)))
                Dm.append(valuable_pool, new_trackable);
            if (isclothing(new_trackable) || Dm.truthy((new_trackable as obj_item)?.slot_flags))
                Dm.append(equipment_pool, new_trackable);
            if (new_trackable.force >= 15 || isgun(new_trackable))
                Dm.append(weapon_pool, new_trackable);
            if (isitem(new_trackable))
                Dm.append(item_pool, new_trackable);
            Dm.append(leftover_pool, new_trackable);
        }

        // Valuable items first, then clothing items (so you can track people wearing them), then weapons (stuff you probably want), then random items
        object ordered = Dm.bitor(Dm.bitor(Dm.bitor(Dm.bitor(valuable_pool, equipment_pool), weapon_pool), item_pool), leftover_pool);
        foreach (obj new_trackable in Dm.each<obj>(ordered))
        {
            datum_antagonist_heretic heretic_datum = GET_HERETIC(user);
            // DEVIATION(DV1457): tg adds the object itself, but the living heart reads this list as weakrefs and could
            // not resolve it, so the lodestone never showed; the weakref is what the heart's tracking reads.
            heretic_datum.tracked_items ??= Dm.list();
            Dm.append(heretic_datum.tracked_items, WEAKREF(new_trackable));
            to_chat(user, span_mansus(I18n.T("You feel the new lodestone in [] start to beat in rhythm with your heart.", new_trackable)));
            lodestones_created += 1;
            if (lodestones_created >= 3)
                break;
        }

        return DmTask<object>.FromResult(lodestones_created >= 1 ? TRUE : FALSE);
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_one.dm:358
    public override async DmTask cleanup_atoms(DmList selected_atoms = null)
    {
        qdel(Dm.locate<obj_item_gps>(selected_atoms));
        selected_atoms.Cut(); // ASSUMING DIRECT CONTROL
        await base.cleanup_atoms(selected_atoms);
    }
}
