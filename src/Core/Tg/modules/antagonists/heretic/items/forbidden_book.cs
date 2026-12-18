// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/forbidden_book.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Ye old forbidden book, the Codex Cicatrix.
// tg: code/modules/antagonists/heretic/items/forbidden_book.dm:2
public partial class obj_item_codex_cicatrix : obj_item
{
    // tg: code/modules/antagonists/heretic/items/forbidden_book.dm:19
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object result = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_effect_remover),
            Dm.named("success_feedback", "You remove %THEEFFECT."),
            Dm.named("tip_text", "Clear rune"),
            Dm.named("on_clear_callback", Dm.@new<datum_callback>(this, nameof(after_clear_rune))),
            Dm.named("effects_we_clear", Dm.list(typeof(obj_effect_heretic_rune)))));
        return result;
    }

    /// Callback for effect_remover component after a rune is deleted
    // tg: code/modules/antagonists/heretic/items/forbidden_book.dm:28
    public virtual void after_clear_rune(obj_effect target = null, mob_living user = null)
    {
        Dm.@new<obj_effect_temp_visual_drawing_heretic_rune_fail>(target.loc, target.greyscale_colors);
    }

    // tg: code/modules/antagonists/heretic/items/forbidden_book.dm:31
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        var result = await base.examine(user, __extra) as DmList;
        if (!IS_HERETIC(user))
            return result;

        Dm.append(result, span_notice(I18n.T("Can be used to tap influences for additional knowledge points.")));
        Dm.append(result, span_notice(I18n.T("Can also be used to draw or remove transmutation runes with ease.")));
        return result;
    }

    // tg: code/modules/antagonists/heretic/items/forbidden_book.dm:39
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        object result = await base.attack_self(user, modifiers, __extra);
        if (Dm.truthy(result))
            return result;

        if (Dm.truthy(book_open))
            return result;

        open_animation();
        update_weight_class(WEIGHT_CLASS_NORMAL);
        _addtimer(Dm.@new<datum_callback>(this, nameof(close_book)), 30 * SECONDS, file: "code/modules/antagonists/heretic/items/forbidden_book.dm", line: 49);

        var heretic_datum = GET_HERETIC(user);
        var grasp_knowledge = heretic_datum?.get_knowledge(typeof(datum_heretic_knowledge_spell_basic)) as datum_heretic_knowledge_spell_basic;
        if (grasp_knowledge != null)
            await grasp_knowledge.add_charges(ceil(grasp_knowledge.max_charges * 0.5f));
        return result;
    }

    // tg: code/modules/antagonists/heretic/items/forbidden_book.dm:55
    public virtual void close_book()
    {
        close_animation();
        update_weight_class(WEIGHT_CLASS_SMALL);
    }

    // tg: code/modules/antagonists/heretic/items/forbidden_book.dm:59
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        var heretic_datum = GET_HERETIC(user);
        if (heretic_datum == null)
            return NONE;
        if (isopenturf(interacting_with))
        {
            var influence = Dm.locate_type(typeof(obj_effect_heretic_influence), interacting_with) as obj_effect_heretic_influence;
            if (influence == null || !Dm.truthy(await influence.drain_influence_with_codex(user, this)))
                heretic_datum.try_draw_rune(user, interacting_with as turf, drawing_time: draw_speed);
            return ITEM_INTERACT_BLOCKING;
        }
        return NONE;
    }

    /// Plays a little animation that shows the book opening and closing.
    // tg: code/modules/antagonists/heretic/items/forbidden_book.dm:71
    public virtual void open_animation()
    {
        icon_state = Dm.text("[]_open", base_icon_state);
        flick(Dm.text("[]_opening", base_icon_state), this);
        book_open = TRUE;
    }

    /// Plays a closing animation and resets the icon state.
    // tg: code/modules/antagonists/heretic/items/forbidden_book.dm:77
    public virtual void close_animation()
    {
        icon_state = (string)base_icon_state;
        flick(Dm.text("[]_closing", base_icon_state), this);
        book_open = FALSE;
    }
}

// Upgraded version of the codex cicatrix that allows us to cast curses
// tg: code/modules/antagonists/heretic/items/forbidden_book.dm:83
public partial class obj_item_codex_cicatrix_morbus : obj_item_codex_cicatrix
{
    // tg: code/modules/antagonists/heretic/items/forbidden_book.dm:93
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        var result = await base.examine(user, __extra) as DmList;
        if (IS_HERETIC(user))
        {
            Dm.append(result, span_info(I18n.T("Can be used to cast a curse with blood in your offhand by right clicking a rune.")));
            return result;
        }
        Dm.append(result, span_danger(I18n.T("The eyes stop blinking. They stare at you. Their gaze burns...")));
        if (user is not mob_living_carbon_human human_user)
            return result;
        to_chat(human_user, span_userdanger(I18n.T("Your mind burns as you stare at the pages!")));
        await human_user.adjust_organ_loss(ORGAN_SLOT_BRAIN, 10, 190);
        await human_user.add_mood_event("gates_of_mansus", typeof(datum_mood_event_gates_of_mansus));
        return result;
    }

    // tg: code/modules/antagonists/heretic/items/forbidden_book.dm:106
    public override async DmTask<object> examine_more(mob user = null)
        => await base.examine_more(user);

    // tg: code/modules/antagonists/heretic/items/forbidden_book.dm:109
    public override async DmTask<object> interact_with_atom_secondary(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (interacting_with is not obj_effect_heretic_rune_big)
            return NONE;

        DmList curse_list = Dm.list();
        foreach (System.Type curses in Dm.each<System.Type>(subtypesof(typeof(datum_heretic_knowledge_curse))))
            curse_list[Dm.initial(curses, (datum_heretic_knowledge_curse k) => k.name)] = curses;
        object selected_curse = await tgui_input_list(user, I18n.T("Cast any curse"), I18n.T("Select a curse!"), curse_list, timeout: 0);
        if (!Dm.truthy(selected_curse))
            return NONE;

        if (!Dm.truthy(await user.Adjacent(interacting_with)))
            return NONE;

        var held_offhand = user.get_inactive_held_item() as atom;
        if (held_offhand == null)
        {
            user.balloon_alert(user, I18n.T("no catalyst!"));
            return NONE;
        }
        // tg gathers the offhand's blood into a list here that nothing reads, and its "no blood!" check (a null test of
        // that list) never fails: the curse's own check below collects the prints and the blood it matches.

        var curse_type = curse_list[selected_curse] as System.Type;
        var to_cast = Dm.@new(curse_type) as datum_heretic_knowledge_curse;
        await to_cast.recipe_snowflake_check(user, Dm.list(held_offhand), loc: get_turf(user) as turf);
        await to_cast.on_finished_recipe(user, Dm.list(this, held_offhand), loc: get_turf(user) as turf);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/antagonists/heretic/items/forbidden_book.dm:144
    public override async DmTask atom_destruction(object damage_flag = null)
    {
        foreach (datum_weakref to_uncurse_ref in Dm.each<datum_weakref>(transmuted_victims))
        {
            var to_uncurse = to_uncurse_ref.resolve() as mob;
            if (to_uncurse == null)
                continue;
            var to_undo = Dm.@new<datum_heretic_knowledge_curse_transmutation>();
            await to_undo.uncurse(to_uncurse as mob_living_carbon_human);
            Dm.remove(transmuted_victims, to_uncurse_ref);
        }
        await base.atom_destruction(damage_flag);
    }
}
