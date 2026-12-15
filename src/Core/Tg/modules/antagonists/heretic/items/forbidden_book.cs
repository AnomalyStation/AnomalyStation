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
