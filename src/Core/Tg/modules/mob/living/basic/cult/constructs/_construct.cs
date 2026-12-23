// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/cult/constructs/_construct.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_cult_constructs__construct;

namespace Anomaly.Core.Tg;

// SKELETON: holds the [DmPath] of a type that a translated GLOB list names (rules 2.3: the earliest .dme file that declares it), written by the W4.0 contracts; the file is translated with its module. X3: get_examine_name and examine.

public sealed partial class TgState
{
    // tg: code/modules/mob/living/basic/cult/constructs/_construct.dm:68  the structures an artificer repairs
    internal DmList construct_structure_types;
}

// tg: code/modules/mob/living/basic/cult/constructs/_construct.dm:1
[DmPath("/mob/living/basic/construct")]
public partial class mob_living_basic_construct : mob_living_basic
{
    // tg: code/modules/mob/living/basic/cult/constructs/_construct.dm:56
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        throw_alert("bloodsense", typeof(atom_movable_screen_alert_bloodsense));
        Waiting.NoSleep(AddElement(typeof(datum_element_simple_flying)));
        object remains = ((DmList)Dm.list(Dm.kv(THEME_CULT, typeof(obj_item_ectoplasm_construct)), Dm.kv(THEME_HOLY, typeof(obj_item_ectoplasm_angelic)), Dm.kv(THEME_WIZARD, typeof(obj_item_ectoplasm_mystic)), Dm.kv(THEME_HERETIC, typeof(obj_item_ectoplasm_construct))))[theme];
        if (Dm.truthy(remains))
            Waiting.NoSleep(AddElement(typeof(datum_element_death_drops), remains));
        if (Dm.truthy(smashes_walls))
            Waiting.NoSleep(AddElement(typeof(datum_element_wall_tearer), FALSE));
        if (Dm.truthy(can_repair))
        {
            Waiting.NoSleep(AddComponent(typeof(datum_component_healing_touch),
                5f, 0f, null, null, null, 0f,
                null, null, typecacheof(Dm.list(typeof(mob_living_basic_construct), typeof(mob_living_basic_shade))),
                Dm.bitor(MOB_MINERAL, MOB_SPIRIT), null,
                Dm.truthy(can_repair_self) ? HEALING_TOUCH_ANYONE : HEALING_TOUCH_NOT_SELF,
                "%SOURCE% begins repairing %TARGET%'s dents.", "%TARGET%'s dents are repaired.",
                TRUE, COLOR_CULT_RED));
            TgState.Current.construct_structure_types ??= (DmList)typecacheof(Dm.list(typeof(obj_structure_destructible_cult)));
            Waiting.NoSleep(AddElement(typeof(datum_element_structure_repair), null, TgState.Current.construct_structure_types));
        }
        add_traits(Dm.list(TRAIT_HEALS_FROM_CULT_PYLONS, TRAIT_SPACEWALK), INNATE_TRAIT);
        grant_actions_by_list(construct_spells);
        int spell_count = 1;
        foreach (var spell in Dm.each<datum_action>(actions))
        {
            if (!Dm.truthy(construct_spells.Find(spell.type)))
                continue;
            float pos = 2 + spell_count * 31;
            if (construct_spells.len >= 4)
                pos -= 31 * (construct_spells.len - 4);
            spell.default_button_position = Dm.text("6:[],4:-2", pos);
            spell_count++;
            Waiting.NoSleep(update_action_buttons());
        }

        if (Dm.truthy(icon_state))
            add_overlay(Dm.text("glow_[]_[]", icon_state, theme));
        return dot;
    }

    // tg: code/modules/mob/living/basic/cult/constructs/_construct.dm:104
    public override async DmTask<object> Login()
    {
        object dot = await base.Login();
        if (!Dm.truthy(dot) || client == null)
            return FALSE;
        to_chat(this, span_bold(playstyle_string));
        return dot;
    }

    // tg: code/modules/mob/living/basic/cult/constructs/_construct.dm:110
    public override object get_examine_name(mob user = null)
    {
        string text_span = null;
        if (Dm.eq(theme, THEME_CULT))
            text_span = "cult";
        else if (Dm.eq(theme, THEME_WIZARD))
            text_span = "purple";
        else if (Dm.eq(theme, THEME_HOLY))
            text_span = "blue";

        if (text_span == null)
            return base.get_examine_name(user);

        return Dm.text("<span class='[]'>[]</span>", text_span, base.get_examine_name(user));
    }

    // tg: code/modules/mob/living/basic/cult/constructs/_construct.dm:125
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        await DmTask.CompletedTask;
        object dot = Dm.list();
        if (health < maxHealth)
        {
            if (health >= maxHealth / 2)
                Dm.append(ref dot, span_warning(I18n.T(Tx.look_slightly_dented, p_They(), p_s())));
            else
                Dm.append(ref dot, span_warning(span_bold(I18n.T(Tx.look_severely_dented, p_They(), p_s()))));
        }

        return dot;
    }

    // tg: code/modules/mob/living/basic/cult/constructs/_construct.dm:138
    public override DmTask<object> electrocute_act(object shock_damage = null, object source = null, float? siemens_coeff = null, float? flags = null, params object[] __extra)
        => DmTask<object>.FromResult(FALSE);

    // tg: code/modules/mob/living/basic/cult/constructs/_construct.dm:134
    public override async DmTask<object> narsie_act(params object[] __extra)
    {
        await DmTask.CompletedTask;
        return null;
    }
}
