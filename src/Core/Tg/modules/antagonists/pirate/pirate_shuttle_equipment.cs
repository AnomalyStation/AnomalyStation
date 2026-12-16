// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/pirate/pirate_shuttle_equipment.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the shuttle scrambler, the loot locator, the cargo hold pad and its terminal (also the civilian bounty pad's base)
// and the pirates' exports. The var blocks are generated (D111).

//Shuttle equipment

// tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:3
public partial class obj_machinery_shuttle_scrambler : obj_machinery
{
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:16
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        update_appearance();
        return dot;
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:20
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (!Dm.truthy(active))
            return PROCESS_KILL;

        if (!Dm.truthy(is_station_level(z)))
            return null;

        datum_bank_account account = SSeconomy.get_dep_account(ACCOUNT_CAR);
        float siphoned = Dm.min(Dm.num(account.account_balance), siphon_per_tick);
        account.adjust_money(-siphoned);
        credits_stored += siphoned;
        interrupt_research();
        return null;
    }

    ///Turns on the siphoning, and its various side effects
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:34
    public virtual async DmTask toggle_on(mob user = null)
    {
        SSshuttle.registerTradeBlockade(this);
        await AddComponent(typeof(datum_component_gps), "Nautical Signal");
        active = TRUE;
        to_chat(user, span_notice(I18n.T("You toggle [] [].", this, Dm.truthy(active) ? I18n.T("on") : I18n.T("off"))));
        to_chat(user, span_warning(I18n.T("The scrambling signal can now be tracked by GPS.")));
        START_PROCESSING(SSobj, this);
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:42
    public override async DmTask<object> interact(mob user = null, params object[] __extra)
    {
        if (Dm.truthy(active))
        {
            dump_loot(user);
            return null;
        }
        object scramble_response = await tgui_alert(user, I18n.T("Turning the scrambler on will make the shuttle trackable by GPS. Are you sure you want to do it?"), I18n.T("Scrambler"), Dm.list(I18n.T("Yes"), I18n.T("Cancel")));
        if (!Dm.eq(scramble_response, I18n.T("Yes")))
            return null;
        if (Dm.truthy(active) || !Dm.truthy(await user.can_perform_action(this)))
            return null;
        await toggle_on(user);
        update_appearance();
        send_notification();
        return null;
    }

    /// Handles interrupting research
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:56
    public virtual void interrupt_research()
    {
        datum_techweb science_web = Dm.locate<datum_techweb_science>(SSresearch.techwebs);
        if (science_web == null)
            return;
        foreach (obj_machinery_rnd_server research_server in Dm.each_cast<obj_machinery_rnd_server>(science_web.techweb_servers))
        {
            if (Dm.truthy(Dm.bitand(research_server.machine_stat, Dm.bitor(Dm.bitor(NOPOWER, BROKEN), EMPED))))
                continue;
            Waiting.NoSleep(research_server.emp_act(EMP_LIGHT));
            Dm.@new<obj_effect_temp_visual_emp>(get_turf(research_server));
        }
    }

    /// Handles expelling all the siphoned credits as holochips
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:65
    public virtual void dump_loot(mob user = null)
    {
        if (Dm.truthy(credits_stored)) // Prevents spamming empty holochips
        {
            Dm.@new<obj_item_holochip>(drop_location(), credits_stored);
            to_chat(user, span_notice(I18n.T("You retrieve the siphoned []!", MONEY_NAME)));
            credits_stored = 0;
        }
        else
            to_chat(user, span_notice(I18n.T("There's nothing to withdraw.")));
    }

    /// Alerts the crew about the siphon
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:75
    public virtual void send_notification()
    {
        priority_announce(I18n.T("Data theft signal detected; source registered on local GPS units."));
    }

    /// Switches off the siphon
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:79
    public virtual void toggle_off(mob user = null)
    {
        SSshuttle?.clearTradeBlockade(this);
        active = FALSE;
        STOP_PROCESSING(SSobj, this);
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:84
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        icon_state = Dm.truthy(active) ? "dominator-Blue" : "dominator";
        return await base.update_icon_state(__extra);
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:88
    public override object Destroy(float? force = null)
    {
        toggle_off();
        return base.Destroy(force);
    }
}

// tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:124
public partial class obj_machinery_loot_locator : obj_machinery
{
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:133
    public override async DmTask<object> interact(mob user = null, params object[] __extra)
    {
        // COOLDOWN_FINISHED(src, locate_cooldown), inline (rules 11.1 (a))
        if (locate_cooldown > world.time)
        {
            balloon_alert_to_viewers(I18n.T("locator recharging!"), vision_distance: 3);
            return null;
        }
        atom_movable found_loot = find_random_loot();
        if (found_loot == null)
            await say(I18n.T("No valuables located. Try again later."));
        else
            await say(I18n.T("Located: [] at []", found_loot.name, get_area_name(found_loot)));

        // COOLDOWN_START(src, locate_cooldown, 10 SECONDS)
        locate_cooldown = world.time + 10 * SECONDS;
        return null;
    }

    /// Looks across the station for items that are pirate specific exports
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:146
    public virtual atom_movable find_random_loot()
    {
        DmList possible_loot = Dm.list();
        foreach (datum_export_pirate possible_export in Dm.each<datum_export_pirate>(GLOB.exports_list))
            Dm.append(ref possible_loot, possible_export);
        datum_export_pirate selected_export;
        atom_movable found_loot = null;
        while (found_loot == null && possible_loot.len > 0)
        {
            selected_export = pick_n_take(possible_loot) as datum_export_pirate;
            found_loot = selected_export.find_loot();
        }
        return found_loot;
    }
}

//Pad & Pad Terminal
// tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:173
public partial class obj_machinery_piratepad : obj_machinery
{
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:184
    public override async DmTask<object> multitool_act(mob_living user = null, obj_item tool = null)
    {
        object dot = await base.multitool_act(user, tool);
        if (tool is obj_item_multitool I)
        {
            I.set_buffer(this);
            balloon_alert(user, I18n.T("saved to multitool buffer"));
            return TRUE;
        }
        return dot;
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:191
    public override async DmTask<object> screwdriver_act(mob_living user = null, obj_item tool = null) => default_deconstruction_screwdriver(user, tool);

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:194
    public override async DmTask<object> screwdriver_act_secondary(mob_living user = null, obj_item tool = null) => await screwdriver_act(user, tool);

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:197
    public override async DmTask<object> crowbar_act(mob_living user = null, obj_item tool = null) => await default_deconstruction_crowbar(user, tool);

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:200
    public override async DmTask<object> crowbar_act_secondary(mob_living user = null, obj_item tool = null) => await crowbar_act(user, tool);

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:203
    public virtual void set_is_sending(object value = null)
    {
        if (Dm.eq(is_sending, value))
            return;
        is_sending = Dm.num(value);
        update_appearance();
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:209
    public virtual void finish_sending()
    {
        set_is_sending(FALSE);
        Dm.flick(Dm.text("[]-beam", base_icon_state), this);
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:213
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        object dot = await base.update_icon_state(__extra);
        if (Dm.truthy(panel_open))
            icon_state = Dm.text("[]-open", base_icon_state);
        else if (Dm.truthy(is_sending))
            icon_state = Dm.text("[]", base_icon_state);
        else
            icon_state = Dm.text("[]-off", base_icon_state);
        return dot;
    }
}

// tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:222
public partial class obj_machinery_computer_piratepad_control : obj_machinery_computer
{
    ///Typecache of things that shouldn't be sold and shouldn't have their contents sold.
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:244  var/static/list/nosell_typecache (a type static, rules 10.6)
    protected static DmList nosell_typecache
    {
        get => TgState.Current.obj_machinery_computer_piratepad_control__nosell_typecache;
        set => TgState.Current.obj_machinery_computer_piratepad_control__nosell_typecache = value;
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:248
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        base.Initialize(mapload, __extra);
        if (nosell_typecache == null)
            nosell_typecache = typecacheof(typeof(mob_living_silicon_robot)) as DmList;
        return INITIALIZE_HINT_LATELOAD;
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:254  (defined twice: its ..() is the civilian bounty file's, multitool_act__d0)
    public override async DmTask<object> multitool_act(mob_living user = null, obj_item tool = null)
    {
        object dot = await multitool_act__d0(user, tool);
        if (tool is obj_item_multitool I && I.buffer is obj_machinery_piratepad)
        {
            to_chat(user, span_notice(I18n.T("You link [] with [] in [] buffer.", this, I.buffer, I)));
            pad_ref = WEAKREF(I.buffer) as datum_weakref;
            return TRUE;
        }
        return dot;
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:261
    public override async DmTask post_machine_initialize()
    {
        await base.post_machine_initialize();
        if (Dm.truthy(cargo_hold_id))
        {
            foreach (obj_machinery_piratepad P in Dm.each_cast<obj_machinery_piratepad>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_piratepad))))
            {
                if (Dm.eq(P.cargo_hold_id, cargo_hold_id))
                {
                    pad_ref = WEAKREF(P) as datum_weakref;
                    return;
                }
            }
        }
        else
        {
            obj_machinery_piratepad pad = Dm.locate<obj_machinery_piratepad>(range(4, this));
            pad_ref = WEAKREF(pad) as datum_weakref;
        }
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:272
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        object dot = await base.ui_interact(user, ui);
        ui = await SStgui.try_update_ui(user, this, ui) as datum_tgui;
        if (!Dm.truthy(ui))
        {
            ui = Dm.@new<datum_tgui>(user, this, interface_type, name);
            await ui.open();
        }
        return dot;
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:279
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = Dm.list();
        data["points"] = points;
        data["pad"] = pad_ref?.resolve() != null ? TRUE : FALSE;
        data["sending"] = sending;
        data["status_report"] = status_report;
        return data;
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:287
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        if (Dm.truthy(dot))
            return dot;
        if (pad_ref?.resolve() == null)
            return dot;

        switch (Dm.str(action))
        {
            case "recalc":
                await recalc();
                dot = TRUE;
                break;
            case "send":
                await start_sending(@params["global"], usr);
                dot = TRUE;
                break;
            case "stop":
                stop_sending();
                dot = TRUE;
                break;
        }
        return dot;
    }

    /// Calculates the predicted value of the items on the pirate pad
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:306
    public virtual async DmTask<object> recalc()
    {
        if (Dm.truthy(sending))
            return null;

        status_report = I18n.T("Predicted value: ");
        float value = 0;

        var pad = pad_ref?.resolve() as obj_machinery_piratepad;
        datum_export_report report = await pirate_export_loop(pad);

        foreach (datum_export exported_datum in Dm.each<datum_export>(report.total_amount))
        {
            status_report += Dm.text("[]", exported_datum.total_printout(report, notes: FALSE));
            status_report += " ";
            value += Dm.num(report.total_value[exported_datum]);
        }

        if (value == 0)
            status_report += "0";
        return null;
    }

    /**
     * Sorts through all items on the control pad via pirate_export_loop, then generates a printout to view in the TGUI.
     */
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:327
    public virtual async DmTask<object> send(object check_global = null, mob user = null)
    {
        if (!Dm.truthy(sending))
            return null;

        var pad = pad_ref?.resolve() as obj_machinery_piratepad;
        datum_export_report report = await pirate_export_loop(pad, dry_run: FALSE);

        status_report = I18n.T("Sold: ");
        float value = 0;
        foreach (datum_export exported_datum in Dm.each<datum_export>(report.total_amount))
        {
            object export_text = exported_datum.total_printout(report, notes: FALSE); //Don't want nanotrasen messages, makes no sense here.
            if (!Dm.truthy(export_text))
                continue;

            status_report += Dm.text("[]", export_text);
            status_report += " ";
            value += Dm.num(report.total_value[exported_datum]);
        }

        if (total_report == null)
            total_report = report;
        else
        {
            Dm.append(ref total_report.exported_atoms, report.exported_atoms);
            foreach (datum_export exported_datum in Dm.each<datum_export>(report.total_amount))
            {
                total_report.total_amount[exported_datum] = Dm.add(total_report.total_amount[exported_datum], report.total_amount[exported_datum]);
                total_report.total_value[exported_datum] = Dm.add(total_report.total_value[exported_datum], report.total_value[exported_datum]);
            }
            playsound(loc, Dm.resource("sound/machines/wewewew.ogg"), 70, TRUE);
        }

        points += value;

        if (value == 0)
            status_report += I18n.T("Nothing");

        pad.visible_message(span_notice(I18n.T("[] activates!", pad)));
        pad.finish_sending();
        sending = FALSE;
        return null;
    }

    ///The loop that calculates the value of stuff on a pirate pad, or plain sell them if dry_run is FALSE.
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:364
    public virtual async DmTask<datum_export_report> pirate_export_loop(obj_machinery_piratepad pad = null, object dry_run = null)
    {
        dry_run ??= TRUE;
        var report = Dm.@new<datum_export_report>();
        foreach (atom_movable item_on_pad in Dm.each_cast<atom_movable>(get_turf(pad).contents.Copy()))
        {
            if (item_on_pad == pad)
                continue;
            DmList hidden_mobs = Dm.list();
            bool skip_movable = false;
            DmList item_contents = item_on_pad.get_all_contents() as DmList;
            foreach (atom_movable thing in Dm.each_cast<atom_movable>(reverse_range(item_contents)))
            {
                ///Don't destroy/sell stuff like the captain's laser gun, or borgs.
                if (Dm.truthy(Dm.bitand(thing.resistance_flags, INDESTRUCTIBLE)) || Dm.truthy(is_type_in_typecache(thing, nosell_typecache)))
                {
                    skip_movable = true;
                    break;
                }
                if (isliving(thing))
                    Dm.append(ref hidden_mobs, thing);
            }
            if (skip_movable)
                continue;
            foreach (mob_living hidden in Dm.each_cast<mob_living>(hidden_mobs))
            {
                ///Sell mobs, but leave their contents intact.
                await export_single_item(hidden, apply_elastic: FALSE, dry_run: dry_run, external_report: report, export_markets: Dm.list(EXPORT_MARKET_STATION, EXPORT_MARKET_PIRACY));
            }
            ///there are still licing mobs inside that item. Stop, don't sell it ffs.
            if (Dm.locate<mob_living>(item_on_pad.get_all_contents()) != null)
                continue;
            await export_item_and_contents(item_on_pad, apply_elastic: FALSE, dry_run: dry_run, delete_unsold: FALSE, external_report: report, ignore_typecache: nosell_typecache, export_markets: Dm.list(EXPORT_MARKET_STATION, EXPORT_MARKET_PIRACY));
        }
        return report;
    }

    /// Prepares to sell the items on the pad
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:391
    public virtual async DmTask start_sending(object check_global = null, mob user = null)
    {
        var pad = pad_ref?.resolve() as obj_machinery_piratepad;
        if (pad == null)
        {
            status_report = I18n.T("No pad detected. Build or link a pad.");
            pad.audible_message(span_notice(I18n.T("[] beeps.", pad)));
            return;
        }
        if (Dm.truthy(pad?.panel_open))
        {
            status_report = I18n.T("Please screwdrive pad closed to send. ");
            pad.audible_message(span_notice(I18n.T("[] beeps.", pad)));
            return;
        }
        if (Dm.truthy(sending))
            return;
        sending = TRUE;
        status_report = I18n.T("Sending... ");
        pad.visible_message(span_notice(I18n.T("[] starts charging up.", pad)));
        pad.set_is_sending(TRUE);
        sending_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(send), check_global, user), warmup_time, TIMER_STOPPABLE, file: "code/modules/antagonists/pirate/pirate_shuttle_equipment.dm", line: 410);
        if (Dm.truthy(load_holding_facility))
        {
            //We ensure that the holding facility is loaded in time in case we're selling mobs.
            await SSmapping.lazy_load_template(LAZY_TEMPLATE_KEY_NINJA_HOLDING_FACILITY);
        }
    }

    /// Finishes the sending state of the pad
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:413
    public virtual void stop_sending(object custom_report = null)
    {
        if (!Dm.truthy(sending))
            return;
        sending = FALSE;
        status_report = I18n.T("Ready for delivery.");
        if (Dm.truthy(custom_report))
            status_report = Dm.str(custom_report);
        var pad = pad_ref?.resolve() as obj_machinery_piratepad;
        pad.set_is_sending(FALSE);
        deltimer(sending_timer);
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:244  var/static/list/nosell_typecache
    internal DmList obj_machinery_computer_piratepad_control__nosell_typecache;
}

// tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:423
public partial class datum_export_pirate : datum_export
{
    /// Attempts to find the thing on station
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:429
    public virtual atom_movable find_loot()
    {
        return null;
    }
}

// tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:433
public partial class datum_export_pirate_ransom : datum_export_pirate
{
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:437
    public override atom_movable find_loot()
    {
        DmList head_minds = SSjob.get_living_heads() as DmList;
        DmList head_mobs = Dm.list();
        foreach (datum_mind M in Dm.each_cast<datum_mind>(head_minds))
            Dm.append(ref head_mobs, M.current);
        if (head_mobs.len > 0)
            return Dm.pick(head_mobs) as atom_movable;
        return null;
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:445
    public override object get_base_cost(atom_movable exported_item = null)
    {
        var ransomee = exported_item as mob_living_carbon_human;
        if (IS_UNCONSCIOUS_OR_CRIT(ransomee) || ransomee.mind == null || HAS_TRAIT(ransomee.mind, TRAIT_HAS_BEEN_KIDNAPPED)) //mint condition only
            return 0;
        else if (Dm.truthy(ransomee.has_faction(FACTION_PIRATE))) //can't ransom your fellow pirates to CentCom!
            return 0;
        else if (HAS_TRAIT(ransomee, TRAIT_HIGH_VALUE_RANSOM))
            return 3000;
        else
            return 1000;
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:455
    public override async DmTask<object> sell_object(atom_movable sold_item = null, datum_export_report report = null, object dry_run = null, object apply_elastic = null)
    {
        dry_run ??= TRUE;
        apply_elastic ??= TRUE;
        object dot = await base.sell_object(sold_item, report, dry_run, apply_elastic);
        if (Dm.eq(dot, EXPORT_NOT_SOLD) || Dm.truthy(dry_run))
            return dot;
        var prisoner = (mob_living_carbon_human)sold_item;
        var picked_turf = Dm.pick(GLOB.holdingfacility) as turf;
        await prisoner.forceMove(picked_turf);
        float mob_cost = get_cost(prisoner);
        await prisoner.process_capture(mob_cost, mob_cost * 1.2f);
        do_sparks(8, FALSE, prisoner);
        playsound(picked_turf, Dm.resource("sound/items/weapons/emitter2.ogg"), 25, TRUE);
        await prisoner.flash_act();
        await prisoner.adjust_confusion(10 * SECONDS);
        await prisoner.adjust_dizzy(10 * SECONDS);
        _addtimer(Dm.@new<datum_callback>(this, nameof(send_back_to_station), prisoner), COME_BACK_FROM_CAPTURE_TIME, file: "code/modules/antagonists/pirate/pirate_shuttle_equipment.dm", line: 469);
        to_chat(prisoner, span_hypnophrase(I18n.T("A million voices echo in your head... <i>\"Yaarrr, thanks for the booty, landlubber. You will be ransomed back to your station, so it's only a matter of time before we ship you back...</i>")));

        return EXPORT_SOLD_DONT_DELETE;
    }

    ///Send them back to the station after a while.
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:475
    public virtual async DmTask send_back_to_station(mob_living prisoner = null)
    {
        ///Deleted or already bailed out of the place.
        if (QDELETED(prisoner) || get_area(prisoner) is not area_centcom_central_command_areas_holding)
            return;
        var return_pod = Dm.@new<obj_structure_closet_supplypod_back_to_station>();
        await return_pod.return_from_capture(prisoner);
    }
}

// tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:483
public partial class datum_export_pirate_parrot : datum_export_pirate
{
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:487
    public override atom_movable find_loot()
    {
        foreach (mob_living_basic_parrot current_parrot in Dm.each<mob_living_basic_parrot>(GLOB.alive_mob_list))
        {
            turf parrot_turf = get_turf(current_parrot);
            if (parrot_turf != null && Dm.truthy(is_station_level(parrot_turf.z)))
                return current_parrot;
        }
        return null;
    }
}

// tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:494
public partial class datum_export_pirate_cash : datum_export_pirate
{
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:499
    public override object get_amount(atom_movable exported_item = null)
    {
        return ((obj_item_stack_spacecash)exported_item).amount;
    }

    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:502
    public override object get_base_cost(atom_movable exported_item = null)
    {
        return ((obj_item_stack_spacecash)exported_item).value;
    }
}

// tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:506
public partial class datum_export_pirate_holochip : datum_export_pirate
{
    // tg: code/modules/antagonists/pirate/pirate_shuttle_equipment.dm:510
    public override object get_base_cost(atom_movable exported_item = null)
    {
        return ((obj_item_holochip)exported_item).credits;
    }
}
