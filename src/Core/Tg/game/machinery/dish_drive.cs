// Translated from tgstation (snapshot 1d99bd7f): code/game/machinery/dish_drive.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_machinery_dish_drive;

namespace Anomaly.Core.Tg;

// The whole file: the kitchen's dish drive. It stores dishes and shards put in by hand, sucks in empty ones lying in view
// (pulling the far ones a step closer each tick), hands back the last one stored, and beams its trash into a disposal bin in
// view once a minute or on an alt-click. Its board's switches (suction, auto-transmit) are in machine_circuitboards.cs. The var
// block is generated (D111).

// tg: code/game/machinery/dish_drive.dm:1
public partial class obj_machinery_dish_drive : obj_machinery
{
    // tg: code/game/machinery/dish_drive.dm:15  var/static/list/collectable_items (per world, rules 10.6)
    public static DmList collectable_items => TgState.Current.obj_machinery_dish_drive__collectable_items ??= Dm.list(
        typeof(obj_item_broken_bottle),
        typeof(obj_item_kitchen_fork),
        typeof(obj_item_plate),
        typeof(obj_item_plate_shard),
        typeof(obj_item_reagent_containers_cup_bowl),
        typeof(obj_item_reagent_containers_cup_glass_drinkingglass),
        typeof(obj_item_shard),
        typeof(obj_item_trash_tray));

    // tg: code/game/machinery/dish_drive.dm:26  var/static/list/disposable_items
    public static DmList disposable_items => TgState.Current.obj_machinery_dish_drive__disposable_items ??= Dm.list(
        typeof(obj_item_broken_bottle),
        typeof(obj_item_plate_shard),
        typeof(obj_item_shard),
        typeof(obj_item_trash_tray));

    // tg: code/game/machinery/dish_drive.dm:43
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        if (Dm.truthy(await user.Adjacent(this)))
            Dm.append(ref dot, span_notice(I18n.T(Tx.alt_click_it_to_beam_its_contents)));
        if (!Dm.truthy(LAZYLEN(dish_drive_contents)))
        {
            Dm.append(ref dot, I18n.T(Tx.is_empty, this));
            return dot;
        }
        // Makes a list of all dishes in the drive, as well as what dish will be taken out next.
        DmList dish_list = Dm.list();
        // All the types in our list
        DmList dish_types = Dm.list();
        foreach (obj dish in Dm.each<obj>(dish_drive_contents))
            Dm.append_at(dish_types, dish.type, 1);
        foreach (object dish_path in Dm.each(unique_list(dish_types)))
        {
            // Counts our dish
            object dish_amount = dish_types[dish_path];
            // Handles plurals
            object initial_name = Dm.initial(dish_path, "name");
            object dish_name = Dm.eq(dish_amount, 1) ? initial_name : Dm.text("[][]", initial_name, plural_s(initial_name));
            Dm.append(ref dish_list, Dm.list(I18n.T(Tx.text, dish_amount, dish_name)));
        }

        Dm.append(ref dot, span_info(I18n.T(Tx.it_contains_is_at_the_top_of, english_list(dish_list), peek(dish_drive_contents))));
        return dot;
    }

    // tg: code/game/machinery/dish_drive.dm:66
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_hand(user, modifiers, __extra);
        if (!Dm.truthy(LAZYLEN(dish_drive_contents)))
        {
            balloon_alert(user, I18n.T(Tx.drive_empty));
            return dot;
        }
        obj_item dish = LAZYACCESS(dish_drive_contents, LAZYLEN(dish_drive_contents)) as obj_item; //the most recently-added item
        LAZYREMOVE(ref dish_drive_contents, dish);
        await user.put_in_hands(dish);
        balloon_alert(user, I18n.T(Tx.taken, dish));
        playsound(this, Dm.resource("sound/items/pshoom/pshoom.ogg"), 50, TRUE);
        flick("synthesizer_beam", this);
        return dot;
    }

    // tg: code/game/machinery/dish_drive.dm:78
    public override async DmTask<object> wrench_act(mob_living user = null, obj_item tool = null)
    {
        await base.wrench_act(user, tool);
        await default_unfasten_wrench(user, tool);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/game/machinery/dish_drive.dm:83
    public override async DmTask<object> screwdriver_act(mob_living user = null, obj_item tool = null)
    {
        await DmTask.CompletedTask;
        return default_deconstruction_screwdriver(user, tool);
    }

    // tg: code/game/machinery/dish_drive.dm:86
    public override async DmTask<object> crowbar_act(mob_living user = null, obj_item tool = null)
    {
        return await default_deconstruction_crowbar(user, tool);
    }

    // tg: code/game/machinery/dish_drive.dm:89
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (Dm.truthy(is_type_in_list(tool, collectable_items)) && !Dm.truthy(user.combat_mode))
        {
            if (!Dm.truthy(await user.transferItemToLoc(tool, this)))
                return ITEM_INTERACT_BLOCKING;
            LAZYADD(ref dish_drive_contents, tool);
            balloon_alert(user, I18n.T(Tx.placed_in_drive, tool));
            playsound(this, Dm.resource("sound/items/pshoom/pshoom.ogg"), 50, TRUE);
            flick("synthesizer_beam", this);
            return ITEM_INTERACT_SUCCESS;
        }

        return NONE;
    }

    // tg: code/game/machinery/dish_drive.dm:101
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        object dot = await base.update_icon_state(__extra);
        icon_state = Dm.truthy(panel_open) ? Dm.text("[]-o", base_icon_state) : (string)base_icon_state;
        return dot;
    }

    // tg: code/game/machinery/dish_drive.dm:105
    public override async DmTask<object> RefreshParts()
    {
        object dot = await base.RefreshParts();
        suck_distance = 0;
        foreach (datum_stock_part_servo servo in Dm.each<datum_stock_part_servo>(component_parts))
            suck_distance = Dm.num(servo.tier);
        // Lowers power use for total tier
        float total_rating = 0;
        foreach (datum_stock_part stock_part in Dm.each<datum_stock_part>(component_parts))
            total_rating += Dm.num(stock_part.tier);
        if (total_rating >= 9)
            update_mode_power_usage(ACTIVE_POWER_USE, 0);
        else
        {
            update_mode_power_usage(IDLE_POWER_USE, max(0, Dm.num(Dm.initial(this, (obj_machinery p) => p.idle_power_usage)) - total_rating));
            update_mode_power_usage(ACTIVE_POWER_USE, max(0, Dm.num(Dm.initial(this, (obj_machinery p) => p.active_power_usage)) - total_rating));
        }
        // Board options
        if (Dm.locate<obj_item_circuitboard_machine_dish_drive>(component_parts) is obj_item_circuitboard_machine_dish_drive board)
        {
            suction_enabled = board.suction;
            transmit_enabled = board.transmit;
        }
        return dot;
    }

    // tg: code/game/machinery/dish_drive.dm:125
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (time_since_dishes <= world.time && Dm.truthy(transmit_enabled)) // COOLDOWN_FINISHED(src, time_since_dishes)
            Waiting.NoSleep(do_the_dishes());
        if (!Dm.truthy(suction_enabled))
            return null;
        foreach (obj_item dish in Dm.each<obj_item>(view(2 + suck_distance, this)))
        {
            if (Dm.truthy(is_type_in_list(dish, collectable_items)) && dish.loc != this && (dish.reagents == null || !Dm.truthy(((datum_reagents)dish.reagents).total_volume)) && (dish.contents.len < 1))
            {
                if (Dm.truthy(Waiting.NoSleep(dish.Adjacent(this))))
                {
                    LAZYADD(ref dish_drive_contents, dish);
                    visible_message(span_notice(I18n.T(Tx.beams_up, this, dish)));
                    Waiting.NoSleep(dish.forceMove(this));
                    playsound(this, Dm.resource("sound/items/pshoom/pshoom.ogg"), 50, TRUE);
                    flick("synthesizer_beam", this);
                }
                else
                    Waiting.NoSleep(LocomotionSeam.PullOrStep(dish, this)); // DEVIATION(DV416)
            }
        }
        return null;
    }

    // tg: code/game/machinery/dish_drive.dm:141
    public override async DmTask<object> attack_ai(mob user = null)
    {
        if (Dm.truthy(machine_stat))
            return null;
        balloon_alert(user, I18n.T(Tx.disposal_signal_sent));
        await do_the_dishes(TRUE);
        return null;
    }

    // tg: code/game/machinery/dish_drive.dm:147
    public override async DmTask<object> click_alt(mob user = null, params object[] __extra)
    {
        await do_the_dishes(TRUE);
        return CLICK_ACTION_SUCCESS;
    }

    // tg: code/game/machinery/dish_drive.dm:151
    public virtual async DmTask do_the_dishes(object manual = null)
    {
        if (!Dm.truthy(LAZYLEN(dish_drive_contents)))
        {
            if (Dm.truthy(manual))
                visible_message(span_notice(I18n.T(Tx.is_empty, this)));
            return;
        }
        obj_machinery_disposal_bin bin = Dm.locate<obj_machinery_disposal_bin>(view(7, this));
        if (bin == null)
        {
            if (Dm.truthy(manual))
            {
                visible_message(span_warning(I18n.T(Tx.buzzes_there_are_no_disposal_bins_in, this)));
                playsound(this, Dm.resource("sound/machines/buzz/buzz-sigh.ogg"), 50, TRUE);
            }
            return;
        }
        float disposed = 0;
        foreach (obj_item dish in Dm.each<obj_item>(dish_drive_contents))
        {
            if (Dm.truthy(is_type_in_list(dish, disposable_items)))
            {
                if (!Dm.truthy(await use_energy(active_power_usage, force: FALSE)))
                {
                    await say(I18n.T(Tx.not_enough_energy_to_continue));
                    break;
                }
                LAZYREMOVE(ref dish_drive_contents, dish);
                await dish.forceMove(bin);
                disposed++;
            }
        }
        if (Dm.truthy(disposed))
        {
            visible_message(span_notice(I18n.T(Tx.and_beams_stored_item_into_the_nearby, this, Dm.pick(I18n.T(Tx.whooshes), I18n.T(Tx.bwooms), I18n.T(Tx.fwooms), I18n.T(Tx.pshooms)), disposed, bin.name)));
            playsound(this, Dm.resource("sound/items/pshoom/pshoom.ogg"), 50, TRUE);
            playsound(bin, Dm.resource("sound/items/pshoom/pshoom.ogg"), 50, TRUE);
            Beam(bin, icon_state: "rped_upgrade", time: 5);
            bin.update_appearance();
            flick("synthesizer_beam", this);
        }
        else
        {
            if (Dm.truthy(manual))
                visible_message(span_notice(I18n.T(Tx.there_are_no_disposable_items_in, this)));
            return;
        }
        time_since_dishes = world.time + 1 * MINUTES; // COOLDOWN_START(src, time_since_dishes, 1 MINUTES)
    }
}

public sealed partial class TgState
{
    // tg: code/game/machinery/dish_drive.dm:15, :26  the dish drive's static item lists
    internal DmList obj_machinery_dish_drive__collectable_items;
    internal DmList obj_machinery_dish_drive__disposable_items;
}
