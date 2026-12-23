// Translated from tgstation (snapshot 1d99bd7f): code/game/machinery/fat_sucker.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_machinery_fat_sucker;

namespace Anomaly.Core.Tg;

// The whole file: the lipid extractor. A carbon shut inside it that is well fed loses nutrition every second into the machine's
// store while the microwave loop hums, the machine reads out fat facts now and then, and when it opens (or the subject reaches the
// stop threshold) the store comes out as slabs of the subject's meat and raw cutlets, with a cookie for a big haul. Alt-click
// locks the hatch for those with kitchen access; the emag drops the access check and lowers both thresholds. Its door, smoke,
// stack and lamp overlays and its red light show its state. The var block is generated (D111).

// tg: code/game/machinery/fat_sucker.dm:1
public partial class obj_machinery_fat_sucker : obj_machinery
{
    // tg: code/game/machinery/fat_sucker.dm:20  var/static/list/fat_facts (per world, rules 10.6)
    public static DmList fat_facts => TgState.Current.obj_machinery_fat_sucker__fat_facts ??= Dm.list(
        I18n.T(Tx.fats_are_triglycerides_made_up_of_a),
        I18n.T(Tx.adults_should_get_a_recommended_20_35),
        I18n.T(Tx.being_overweight_or_obese_puts_you_at),
        I18n.T(Tx.not_all_fats_are_bad_a_certain),
        I18n.T(Tx.saturated_fat_should_form_no_more_than),
        I18n.T(Tx.unsaturated_fat_that_is_monounsaturated));

    // tg: code/game/machinery/fat_sucker.dm:29
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        soundloop = Dm.@new<datum_looping_sound_microwave>(this, FALSE);
        update_appearance();
        return dot;
    }

    // tg: code/game/machinery/fat_sucker.dm:34
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref soundloop);
        return base.Destroy(force);
    }

    // tg: code/game/machinery/fat_sucker.dm:38
    public override async DmTask<object> RefreshParts()
    {
        object dot = await base.RefreshParts();
        float rating = 0;
        foreach (datum_stock_part_micro_laser micro_laser in Dm.each<datum_stock_part_micro_laser>(component_parts))
            rating += Dm.num(micro_laser.tier);
        bite_size = Dm.initial(this, (obj_machinery_fat_sucker s) => s.bite_size) + rating * 2.5f;
        nutrient_to_meat = Dm.initial(this, (obj_machinery_fat_sucker s) => s.nutrient_to_meat) - rating * 5;
        return dot;
    }

    // tg: code/game/machinery/fat_sucker.dm:46
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        DmList dot = await base.examine(user, __extra) as DmList;
        Dm.append(ref dot, Dm.text("[]\n[]\n[]",
            span_notice(I18n.T(Tx.alt_click_to_toggle_the_safety_hatch)),
            span_notice(I18n.T(Tx.removing_nutritional_units_per_operation, bite_size)),
            span_notice(I18n.T(Tx.requires_nutritional_units_per_meat_slab, nutrient_to_meat))));
        return dot;
    }

    // tg: code/game/machinery/fat_sucker.dm:52  close_machine(mob/user, density_to_set): tg names the target `user` and
    // passes it on to the parent as the target
    public override async DmTask<object> close_machine(atom_movable target = null, float? density_to_set = null)
    {
        density_to_set ??= TRUE;
        if (Dm.truthy(panel_open))
        {
            to_chat(target, span_warning(I18n.T(Tx.you_need_to_close_the_maintenance_hatch)));
            return null;
        }
        await base.close_machine(target, density_to_set);
        playsound(this, Dm.resource("sound/machines/click.ogg"), 50);
        if (occupant != null)
        {
            if (!iscarbon(occupant))
            {
                await occupant.forceMove(drop_location() as atom);
                set_occupant(null);
                return null;
            }
            to_chat(occupant, span_notice(I18n.T(Tx.you_enter, this)));
            _addtimer(Dm.@new<datum_callback>(this, nameof(start_extracting)), 20, TIMER_OVERRIDE | TIMER_UNIQUE, file: "code/game/machinery/fat_sucker.dm", line: 64);
            update_appearance();
        }
        return null;
    }

    // tg: code/game/machinery/fat_sucker.dm:67
    public override async DmTask<object> open_machine(float? drop = null, float? density_to_set = null)
    {
        density_to_set ??= FALSE;
        await make_meat();
        playsound(this, Dm.resource("sound/machines/click.ogg"), 50);
        if (Dm.truthy(processing))
            await stop();
        return await base.open_machine(drop, density_to_set);
    }

    // tg: code/game/machinery/fat_sucker.dm:74
    public override async DmTask<object> container_resist_act(mob_living user = null, params object[] __extra)
    {
        if (!Dm.truthy(free_exit) || Dm.truthy(state_open))
        {
            to_chat(user, span_notice(I18n.T(Tx.the_emergency_release_is_not_responding)));
            user.change_next_special_move(CLICK_CD_BREAKOUT);
            user.visible_message(span_notice(I18n.T(Tx.you_see_kicking_against_the_door_of, user, this)),
                span_notice(I18n.T(Tx.you_lean_on_the_back_of_and, this, DisplayTimeText(breakout_time))),
                span_hear(I18n.T(Tx.you_hear_a_metallic_creaking_from, this)));
            if (Dm.truthy(await do_after(user, breakout_time, target: this, cog_icon: null)))
            {
                if (user == null || IS_UNCONSCIOUS_OR_CRIT(user) || user.loc != this || Dm.truthy(state_open))
                    return null;
                free_exit = TRUE;
                user.visible_message(span_warning(I18n.T(Tx.successfully_broke_out_of, user, this)),
                    span_notice(I18n.T(Tx.you_successfully_break_out_of, this)));
                await open_machine();
            }
            return null;
        }
        await open_machine();
        return null;
    }

    // tg: code/game/machinery/fat_sucker.dm:92
    public override async DmTask<object> interact(mob user = null, params object[] __extra)
    {
        if (Dm.truthy(state_open))
            await close_machine();
        else if (!Dm.truthy(processing) || Dm.truthy(free_exit))
            await open_machine();
        else
            to_chat(user, span_warning(I18n.T(Tx.the_safety_hatch_has_been_disabled)));
        return null;
    }

    // tg: code/game/machinery/fat_sucker.dm:100
    public override async DmTask<object> click_alt(mob user = null, params object[] __extra)
    {
        if (ReferenceEquals(user, occupant))
        {
            to_chat(user, span_warning(I18n.T(Tx.you_cant_reach_the_controls_from_inside)));
            return CLICK_ACTION_BLOCKING;
        }
        if (!Dm.truthy(Dm.bitand(obj_flags, EMAGGED)) && !Dm.truthy(await allowed__proc(user)))
        {
            to_chat(user, span_warning(I18n.T(Tx.you_lack_the_required_access)));
            return CLICK_ACTION_BLOCKING;
        }
        free_exit = Dm.truthy(free_exit) ? FALSE : TRUE;
        to_chat(user, span_notice(I18n.T(Tx.safety_hatch, Dm.truthy(free_exit) ? I18n.T(Tx.unlocked) : I18n.T(Tx.locked))));
        return CLICK_ACTION_SUCCESS;
    }

    // tg: code/game/machinery/fat_sucker.dm:111
    public override async DmTask<object> update_overlays(params object[] __extra)
    {
        object dot = await base.update_overlays(__extra);

        if (!Dm.truthy(state_open))
        {
            if (Dm.truthy(processing))
            {
                Dm.append(ref dot, Dm.text("[]_door_on", icon_state));
                Dm.append(ref dot, Dm.text("[]_stack", icon_state));
                Dm.append(ref dot, Dm.text("[]_smoke", icon_state));
                Dm.append(ref dot, Dm.text("[]_green", icon_state));
            }
            else
            {
                Dm.append(ref dot, Dm.text("[]_door_off", icon_state));
                if (occupant != null)
                {
                    if (Dm.truthy(powered__proc()))
                    {
                        Dm.append(ref dot, Dm.text("[]_stack", icon_state));
                        Dm.append(ref dot, Dm.text("[]_yellow", icon_state));
                    }
                }
                else
                    Dm.append(ref dot, Dm.text("[]_red", icon_state));
            }
        }
        else if (Dm.truthy(powered__proc()))
            Dm.append(ref dot, Dm.text("[]_red", icon_state));
        if (Dm.truthy(panel_open))
            Dm.append(ref dot, Dm.text("[]_panel", icon_state));
        return dot;
    }

    // tg: code/game/machinery/fat_sucker.dm:133
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (!Dm.truthy(processing))
            return null;
        if (!Dm.truthy(powered__proc()) || occupant == null || !iscarbon(occupant))
        {
            Waiting.NoSleep(open_machine());
            return null;
        }

        var C = (mob_living_carbon)occupant;
        if (C.nutrition <= stop_at)
        {
            Waiting.NoSleep(open_machine());
            playsound(this, Dm.resource("sound/machines/microwave/microwave-end.ogg"), 100, FALSE);
            return null;
        }
        Waiting.NoSleep(C.adjust_nutrition(-bite_size * Dm.num(seconds_per_tick)));
        nutrients = Dm.num(nutrients) + bite_size * Dm.num(seconds_per_tick);

        if (next_fact <= 0)
        {
            next_fact = Dm.initial(this, (obj_machinery_fat_sucker s) => s.next_fact);
            Waiting.NoSleep(say(pick(fat_facts)));
            playsound(loc, Dm.resource("sound/machines/chime.ogg"), 30, FALSE);
        }
        else
            next_fact--;
        Waiting.NoSleep(use_energy(active_power_usage * Dm.num(seconds_per_tick)));
        return null;
    }

    // tg: code/game/machinery/fat_sucker.dm:155
    public virtual async DmTask start_extracting()
    {
        if (Dm.truthy(state_open) || occupant == null || Dm.truthy(processing) || !Dm.truthy(powered__proc()))
            return;
        if (iscarbon(occupant))
        {
            var C = (mob_living_carbon)occupant;
            if (C.nutrition > start_at)
            {
                processing = TRUE;
                soundloop.start();
                update_appearance();
                await set_light(2, 1, "#ff0000");
            }
            else
            {
                await say(I18n.T(Tx.subject_not_fat_enough));
                playsound(this, Dm.resource("sound/machines/buzz/buzz-sigh.ogg"), 40, FALSE);
                Dm.append(overlays, Dm.text("[]_red", icon_state)); //throw a red light icon over it, to show that it won't work
            }
        }
    }

    // tg: code/game/machinery/fat_sucker.dm:171
    public virtual async DmTask stop()
    {
        processing = FALSE;
        soundloop.stop();
        await set_light(0, 0);
    }

    // tg: code/game/machinery/fat_sucker.dm:176
    public virtual async DmTask make_meat()
    {
        if (occupant == null || !iscarbon(occupant))
            return;
        var C = (mob_living_carbon)occupant;
        if (C.type_of_meat == null)
            return;
        if (Dm.num(nutrients) >= nutrient_to_meat * 2)
            await C.put_in_hands(Dm.@new<obj_item_food_cookie>(), del_on_fail: TRUE);
        while (Dm.num(nutrients) >= nutrient_to_meat)
        {
            nutrients = Dm.num(nutrients) - nutrient_to_meat;
            atom meat = Dm.@new(C.type_of_meat, drop_location()) as atom;
            await meat.set_custom_materials(Dm.list(Dm.kv(await SSmaterials.get_material(typeof(datum_material_meat_mob_meat), C), SHEET_MATERIAL_AMOUNT * 4)));
        }
        while (Dm.num(nutrients) >= nutrient_to_meat / 3)
        {
            nutrients = Dm.num(nutrients) - nutrient_to_meat / 3;
            atom meat = Dm.@new<obj_item_food_meat_rawcutlet_plain>(drop_location());
            await meat.set_custom_materials(Dm.list(Dm.kv(await SSmaterials.get_material(typeof(datum_material_meat_mob_meat), C), round(SHEET_MATERIAL_AMOUNT * (4f / 3)))));
        }
        nutrients = 0;
    }

    // tg: code/game/machinery/fat_sucker.dm:192
    public override async DmTask<object> screwdriver_act(mob_living user = null, obj_item tool = null)
    {
        await DmTask.CompletedTask;
        if (occupant != null)
        {
            to_chat(user, span_warning(I18n.T(Tx.is_currently_occupied, this)));
            return ITEM_INTERACT_BLOCKING;
        }
        if (Dm.truthy(state_open))
        {
            to_chat(user, span_warning(I18n.T(Tx.must_be_closed_to_its_maintenance_hatch, this, Dm.truthy(panel_open) ? I18n.T(Tx.close) : I18n.T(Tx.open))));
            return ITEM_INTERACT_BLOCKING;
        }
        return default_deconstruction_screwdriver(user, tool);
    }

    // tg: code/game/machinery/fat_sucker.dm:201
    public override async DmTask<object> crowbar_act(mob_living user = null, obj_item tool = null)
        => await default_deconstruction_crowbar(user, tool);

    // tg: code/game/machinery/fat_sucker.dm:204
    public override async DmTask<object> emag_act(mob user = null, obj_item_card_emag emag_card = null, params object[] __extra)
    {
        await DmTask.CompletedTask;
        if (Dm.truthy(Dm.bitand(obj_flags, EMAGGED)))
            return FALSE;
        start_at = 100;
        stop_at = 0;
        to_chat(user, span_notice(I18n.T(Tx.you_remove_the_access_restrictions_and_l)));
        obj_flags = Dm.bitor(obj_flags, EMAGGED);
        return TRUE;
    }
}

public sealed partial class TgState
{
    // tg: code/game/machinery/fat_sucker.dm:20  the static list of the fat facts the machine reads out
    internal DmList obj_machinery_fat_sucker__fat_facts;
}
