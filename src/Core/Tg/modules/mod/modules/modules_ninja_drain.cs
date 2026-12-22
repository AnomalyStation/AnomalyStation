// Translated from tgstation (snapshot 1d99bd7f): code/modules/mod/modules/modules_ninja.dm (the gloves' drain procs, lines 193-678)
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// What the space ninja's hacker gloves do to each machine and mob they touch (right click with an empty hand): power drains into the
// suit's cell, doors forced, records scrambled, servers wiped, cyborgs hijacked. Each override answers the hacker module's `hack`
// (modules_ninja.cs); a result of COMPONENT_CANCEL_ATTACK_CHAIN stops the click's normal attack. The classes are partial: their var
// blocks are generated.

/// The shared bits of the drains: the energy range of one drain step and the ninja's objectives.
public static class NinjaDrain
{
    // tg: code/modules/mod/modules/modules_ninja.dm:195
    public const float NINJA_MIN_DRAIN = 0.2f * STANDARD_CELL_CHARGE;
    // tg: code/modules/mod/modules/modules_ninja.dm:197
    public const float NINJA_MAX_DRAIN = 0.4f * STANDARD_CELL_CHARGE;

    /// `locate(/datum/objective/X) in ninja_antag.objectives` of the ninja's own antagonist datum (null when it has none).
    public static T objective<T>(mob_living_carbon_human ninja) where T : class
    {
        var ninja_antag = ninja.mind?.has_antag_datum(typeof(datum_antagonist_ninja)) as datum_antagonist_ninja;
        if (ninja_antag == null)
            return null;
        foreach (T found in Dm.each<T>(ninja_antag.objectives))
            return found;
        return null;
    }
}

//Security Records, Ninja objective This notifies the AI and sets everyone on arrest.
// tg: code/modules/mod/modules/modules_ninja.dm:222
public partial class obj_machinery_computer_records_security
{
    // tg: code/modules/mod/modules/modules_ninja.dm:222
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (ninja == null || hacking_module == null)
            return NONE;
        if (!Dm.truthy(can_hack(ninja, TRUE)))
            return NONE;

        AI_notify_hack();
        Waiting.Detach(ninjadrain_charge(ninja, hacking_module)); // INVOKE_ASYNC
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:232
    public virtual async DmTask ninjadrain_charge(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (!Dm.truthy(await do_after(ninja, 20 * SECONDS, this, extra_checks: Dm.@new<datum_callback>(this, nameof(can_hack), ninja), cog_icon: null)))
            return;
        foreach (datum_record_crew target in Dm.each<datum_record_crew>(GLOB.manifest.general))
            target.wanted_status = WANTED_ARREST;
        update_all_security_huds();

        var objective = NinjaDrain.objective<datum_objective_security_scramble>(ninja);
        if (objective != null)
            objective.completed = TRUE;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:246
    public virtual object can_hack(mob_living hacker = null, float? feedback = null)
    {
        feedback ??= FALSE;
        if (Dm.truthy(Dm.bitand(machine_stat, Dm.bitor(NOPOWER, BROKEN))))
        {
            if (Dm.truthy(feedback) && hacker != null)
                balloon_alert(hacker, I18n.T("can't hack!"));
            return FALSE;
        }
        var console_area = get_area(this) as area;
        if (console_area == null || !Dm.truthy(Dm.bitand(console_area.area_flags, VALID_TERRITORY)))
        {
            if (Dm.truthy(feedback) && hacker != null)
                balloon_alert(hacker, I18n.T("signal too weak!"));
            return FALSE;
        }
        return TRUE;
    }
}

//APC, this drains emaggs the apc and drains power to supply your modsuit
// tg: code/modules/mod/modules/modules_ninja.dm:259
public partial class obj_machinery_power_apc
{
    // tg: code/modules/mod/modules/modules_ninja.dm:259
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (ninja == null || hacking_module == null)
            return NONE;
        Waiting.Detach(ninjadrain_charge(ninja, hacking_module)); // INVOKE_ASYNC
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:265
    public virtual async DmTask ninjadrain_charge(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        bool maxcapacity = false; //Safety check for batteries
        float drain = 0; //Drain amount from batteries
        float drain_total = 0;
        if (cell == null || !Dm.truthy(cell.charge))
        {
            hacking_module.charge_message(this, drain_total);
            return;
        }
        var spark_system = Dm.@new<datum_effect_system_basic_spark_spread>(loc, 5, FALSE);
        while (cell.charge > 0 && !maxcapacity)
        {
            drain = rand(NinjaDrain.NINJA_MIN_DRAIN, NinjaDrain.NINJA_MAX_DRAIN);
            if (cell.charge < drain)
                drain = cell.charge;
            if (Dm.num(hacking_module.mod.get_charge()) + drain > Dm.num(hacking_module.mod.get_max_charge()))
            {
                drain = Dm.num(hacking_module.mod.get_max_charge()) - Dm.num(hacking_module.mod.get_charge());
                maxcapacity = true; //Reached maximum battery capacity.
            }
            if (Dm.truthy(await do_after(ninja, 1 * SECONDS, target: this, cog_icon: null)))
            {
                await spark_system.start();
                playsound(loc as atom, SFX_SPARKS, 50, TRUE, SHORT_RANGE_SOUND_EXTRARANGE);
                await cell.use(drain);
                await hacking_module.mod.add_charge(drain);
                drain_total += drain;
            }
            else
                break;
        }
        if (!Dm.truthy(Dm.bitand(obj_flags, EMAGGED)))
        {
            flick("apc-spark", hacking_module);
            playsound(loc as atom, SFX_SPARKS, 50, TRUE, SHORT_RANGE_SOUND_EXTRARANGE);
            obj_flags = Dm.num(Dm.bitor(obj_flags, EMAGGED));
            locked = FALSE;
            update_appearance();
        }
        hacking_module.charge_message(this, drain_total);
    }
}

//SMES, Drains power to supply your modsuit
// tg: code/modules/mod/modules/modules_ninja.dm:297
public partial class obj_machinery_power_smes
{
    // tg: code/modules/mod/modules/modules_ninja.dm:297
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (ninja == null || hacking_module == null)
            return NONE;
        Waiting.Detach(ninjadrain_charge(ninja, hacking_module)); // INVOKE_ASYNC
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:303
    public virtual async DmTask ninjadrain_charge(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        bool maxcapacity = false; //Safety check for batteries
        float drain = 0; //Drain amount from batteries
        float drain_total = 0;
        var spark_system = Dm.@new<datum_effect_system_basic_spark_spread>(loc, 5, FALSE);
        while (charge > 0 && !maxcapacity)
        {
            drain = rand(NinjaDrain.NINJA_MIN_DRAIN, NinjaDrain.NINJA_MAX_DRAIN);
            if (charge < drain)
                drain = charge;
            if (Dm.num(hacking_module.mod.get_charge()) + drain > Dm.num(hacking_module.mod.get_max_charge()))
            {
                drain = Dm.num(hacking_module.mod.get_max_charge()) - Dm.num(hacking_module.mod.get_charge());
                maxcapacity = true;
            }
            if (Dm.truthy(await do_after(ninja, 1 * SECONDS, target: this, cog_icon: null)))
            {
                await spark_system.start();
                playsound(loc as atom, SFX_SPARKS, 50, TRUE, SHORT_RANGE_SOUND_EXTRARANGE);
                charge -= drain;
                await hacking_module.mod.add_charge(drain);
                drain_total += drain;
                maxcapacity = true; //Reached maximum battery capacity.
            }
            else
                break;
        }
        hacking_module.charge_message(this, drain_total);
    }
}

//CELL, Drains power, to supply your modsuit
// tg: code/modules/mod/modules/modules_ninja.dm:327
public partial class obj_item_stock_parts_power_store_cell
{
    // tg: code/modules/mod/modules/modules_ninja.dm:327
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (ninja == null || hacking_module == null)
            return NONE;
        Waiting.Detach(ninjadrain_charge(ninja, hacking_module)); // INVOKE_ASYNC
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:333
    public virtual async DmTask ninjadrain_charge(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        float drain_total = 0;
        // tg's condition reads `charge && !do_after(...)`: the drain happens when the ninja's channel is interrupted (kept as tg has it).
        if (Dm.truthy(charge) && !Dm.truthy(await do_after(ninja, 3 * SECONDS, target: this, cog_icon: null)))
        {
            drain_total = charge;
            if (Dm.num(hacking_module.mod.get_charge()) + charge > Dm.num(hacking_module.mod.get_max_charge()))
                drain_total = Dm.num(hacking_module.mod.get_max_charge()) - Dm.num(hacking_module.mod.get_charge());
            await hacking_module.mod.add_charge(drain_total);
            await use(drain_total);
            corrupt();
            update_appearance();
        }
        hacking_module.charge_message(this, drain_total);
    }
}

//RD SERVER, Ninja objective will download the RnD files and destroy source code hard drive.
// tg: code/modules/mod/modules/modules_ninja.dm:346
public partial class obj_machinery_rnd_server_master
{
    // tg: code/modules/mod/modules/modules_ninja.dm:346
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (ninja == null || hacking_module == null)
            return NONE;
        // If the traitor theft objective is still present, this will destroy it...
        if (source_code_hdd == null)
            return await base.ninjadrain_act(ninja, hacking_module);
        to_chat(ninja, span_notice(I18n.T("Hacking [src]...", this)));
        AI_notify_hack();
        to_chat(ninja, span_notice(I18n.T("Encrypted source code detected. Overloading storage device...")));
        Waiting.Detach(ninjadrain_charge(ninja, hacking_module)); // INVOKE_ASYNC
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:358
    public override async DmTask ninjadrain_charge(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (!Dm.truthy(await do_after(ninja, 30 * SECONDS, target: this, cog_icon: null)))
            return;
        overload_source_code_hdd();
        to_chat(ninja, span_notice(I18n.T("Sabotage complete. Storage device overloaded.")));
        var objective = NinjaDrain.objective<datum_objective_research_secrets>(ninja);
        if (objective != null)
            objective.completed = TRUE;
    }
}

// tg: code/modules/mod/modules/modules_ninja.dm:370
public partial class obj_machinery_rnd_server
{
    // tg: code/modules/mod/modules/modules_ninja.dm:370
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (ninja == null || hacking_module == null)
            return NONE;
        to_chat(ninja, span_notice(I18n.T("Research notes detected. Corrupting data...")));
        Waiting.Detach(ninjadrain_charge(ninja, hacking_module)); // INVOKE_ASYNC
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:377
    public virtual async DmTask ninjadrain_charge(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (!Dm.truthy(await do_after(ninja, 30 * SECONDS, target: this, cog_icon: null)))
            return;
        stored_research.adjust_all_points(float.NegativeInfinity);
        to_chat(ninja, span_notice(I18n.T("Sabotage complete. Research notes corrupted.")));
        var objective = NinjaDrain.objective<datum_objective_research_secrets>(ninja);
        if (objective != null)
            objective.completed = TRUE;
    }
}

//COMMUNICATIONS CONSOLE, Ninja objective hacking it summons random threat.
// tg: code/modules/mod/modules/modules_ninja.dm:391
public partial class obj_machinery_computer_communications
{
    // tg: code/modules/mod/modules/modules_ninja.dm:391
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (ninja == null || hacking_module == null)
            return NONE;
        if (Dm.truthy(hacking_module.communication_console_hack_success))
            return NONE;
        Waiting.Detach(ninjadrain_charge(ninja, hacking_module)); // INVOKE_ASYNC
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:399
    public virtual async DmTask ninjadrain_charge(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (!Dm.truthy(await try_hack_console(ninja)))
            return;

        hacking_module.communication_console_hack_success = TRUE;
        var objective = NinjaDrain.objective<datum_objective_terror_message>(ninja);
        if (objective != null)
            objective.completed = TRUE;
    }
}

//AIRLOCK, Ninja objective. Hacking it forces the airlock open and emaggs it
// tg: code/modules/mod/modules/modules_ninja.dm:412
public partial class obj_machinery_door_airlock
{
    // tg: code/modules/mod/modules/modules_ninja.dm:412
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (ninja == null || hacking_module == null)
            return NONE;
        if (!Dm.truthy(operating) && Dm.truthy(density) && Dm.truthy(hasPower()) && !Dm.truthy(Dm.bitand(obj_flags, EMAGGED)) && Dm.truthy(await hacking_module.mod.subtract_charge(DEFAULT_CHARGE_DRAIN * 5)))
        {
            Waiting.Detach(emag_act()); // INVOKE_ASYNC
            hacking_module.door_hack_counter++;
            var objective = NinjaDrain.objective<datum_objective_door_jack>(ninja);
            if (objective == null)
                return NONE;
            if (objective.doors_required == hacking_module.door_hack_counter)
                ninja.balloon_alert(ninja, I18n.T("all doors hacked"));
            if (objective.doors_required <= hacking_module.door_hack_counter)
                objective.completed = TRUE;
        }
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }
}

//WIRE, Drains power from powernet and supplies your modsuit
// tg: code/modules/mod/modules/modules_ninja.dm:429
public partial class obj_structure_cable
{
    // tg: code/modules/mod/modules/modules_ninja.dm:429
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (ninja == null || hacking_module == null)
            return NONE;
        Waiting.Detach(ninjadrain_charge(ninja, hacking_module)); // INVOKE_ASYNC
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:435
    public virtual async DmTask ninjadrain_charge(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        bool maxcapacity = false; //Safety check
        float drain = 0; //Drain amount
        float drain_total = 0;
        var wire_powernet = powernet;
        while (!maxcapacity && !QDELETED(this))
        {
            drain = round(rand(NinjaDrain.NINJA_MIN_DRAIN, NinjaDrain.NINJA_MAX_DRAIN) / 2);
            float drained = 0;
            if (wire_powernet != null && Dm.truthy(await do_after(ninja, 1 * SECONDS, target: this, cog_icon: null)))
            {
                drained = min(drain, Dm.num(delayed_surplus()));
                add_delayedload(drained);
                if (drained < drain) //if no power on net, drain apcs
                {
                    foreach (obj_machinery_power_terminal affected_terminal in Dm.each<obj_machinery_power_terminal>(wire_powernet.nodes))
                    {
                        if (affected_terminal.master is obj_machinery_power_apc AP)
                        {
                            if (Dm.truthy(AP.operating) && AP.cell != null && AP.cell.charge > 0)
                            {
                                AP.cell.charge = max(0, AP.cell.charge - 5);
                                drained += 5;
                            }
                        }
                    }
                }
            }
            else
                break;
            if (Dm.num(hacking_module.mod.get_charge()) + drain > Dm.num(hacking_module.mod.get_max_charge()))
            {
                drain = Dm.num(hacking_module.mod.get_max_charge()) - Dm.num(hacking_module.mod.get_charge());
                maxcapacity = true;
            }
            drain_total += drain;
            await hacking_module.mod.add_charge(drain);
            do_sparks(5, cardinal_only: FALSE, source: hacking_module.mod);
        }
        hacking_module.charge_message(this, drain_total);
    }
}

//MECH, Drains power from the mech to supply your modsuit.
// tg: code/modules/mod/modules/modules_ninja.dm:464
public partial class obj_vehicle_sealed_mecha
{
    // tg: code/modules/mod/modules/modules_ninja.dm:464
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (ninja == null || hacking_module == null)
            return NONE;
        to_chat(occupants, Dm.text("[][]", icon2html(this, occupants), span_danger(I18n.T("Warning: Unauthorized access through sub-route 4, block H, detected."))));
        Waiting.Detach(ninjadrain_charge(ninja, hacking_module)); // INVOKE_ASYNC
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:471
    public virtual async DmTask ninjadrain_charge(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        bool maxcapacity = false; //Safety check
        float drain = 0; //Drain amount
        float drain_total = 0;
        if (Dm.truthy(get_charge()))
        {
            while (cell.charge > 0 && !maxcapacity)
            {
                drain = rand(NinjaDrain.NINJA_MIN_DRAIN, NinjaDrain.NINJA_MAX_DRAIN);
                if (cell.charge < drain)
                    drain = cell.charge;
                if (Dm.num(hacking_module.mod.get_charge()) + drain > Dm.num(hacking_module.mod.get_max_charge()))
                {
                    drain = Dm.num(hacking_module.mod.get_max_charge()) - Dm.num(hacking_module.mod.get_charge());
                    maxcapacity = true;
                }
                if (Dm.truthy(await do_after(ninja, 1 * SECONDS, target: this, cog_icon: null)))
                {
                    await spark_system.start();
                    playsound(loc as atom, SFX_SPARKS, 50, TRUE, SHORT_RANGE_SOUND_EXTRARANGE);
                    await cell.use(drain);
                    await hacking_module.mod.add_charge(drain);
                    drain_total += drain;
                }
                else
                    break;
            }
        }
        hacking_module.charge_message(this, drain_total);
    }
}

//BORG, Ninja objective converts a borg to a syndicate version
// tg: code/modules/mod/modules/modules_ninja.dm:494
public partial class mob_living_silicon_robot
{
    // tg: code/modules/mod/modules/modules_ninja.dm:494
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (ninja == null || hacking_module == null || Dm.truthy(has_faction(ROLE_NINJA)))
            return NONE;

        to_chat(this, span_danger(I18n.T("Warni-***BZZZZZZZZZRT*** UPLOADING SPYDERPATCHER VERSION 9.5.2...")));
        Waiting.Detach(ninjadrain_charge(ninja, hacking_module)); // INVOKE_ASYNC
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:502
    public virtual async DmTask ninjadrain_charge(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (!Dm.truthy(await do_after(ninja, 6 * SECONDS, target: this, cog_icon: null)))
            return;
        await spark_system.start();
        playsound(loc as atom, SFX_SPARKS, 50, TRUE, SHORT_RANGE_SOUND_EXTRARANGE);
        to_chat(this, span_danger(I18n.T("UPLOAD COMPLETE. NEW CYBORG MODEL DETECTED.  INSTALLING...")));
        faction = Dm.list(ROLE_NINJA);
        bubble_icon = "syndibot";
        await UnlinkSelf();
        ionpulse = TRUE;
        await replace_law_set(typeof(datum_ai_laws_ninja_override));
        await model.transform_to(pick(typeof(obj_item_robot_model_syndicate), typeof(obj_item_robot_model_syndicate_medical), typeof(obj_item_robot_model_saboteur)));

        var objective = NinjaDrain.objective<datum_objective_cyborg_hijack>(ninja);
        if (objective != null)
            objective.completed = TRUE;
    }
}

//CARBON MOBS, shoving causes 3 second knockdown
// tg: code/modules/mod/modules/modules_ninja.dm:523
public partial class mob_living_carbon
{
    // tg: code/modules/mod/modules/modules_ninja.dm:523
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (ninja == null || hacking_module == null)
            return NONE;
        //20 uses for a standard cell. 200 for high capacity cells.
        if (Dm.truthy(await hacking_module.mod.subtract_charge(DEFAULT_CHARGE_DRAIN * 10)))
        {
            //Got that electric touch
            do_sparks(5, FALSE, loc as atom);
            visible_message(span_danger(I18n.T("[] electrocutes [] with [] touch!", ninja, this, ninja.p_their())), span_userdanger(I18n.T("[] electrocutes you with [] touch!", ninja, ninja.p_their())));
            _addtimer(Dm.@new<datum_callback>(this, nameof(ninja_knockdown)), 0.3f * SECONDS, file: "code/modules/mod/modules/modules_ninja.dm", line: 531);
        }
        return NONE;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:535
    public virtual async DmTask ninja_knockdown()
    {
        await Knockdown(3 * SECONDS);
        await set_jitter_if_lower(3 * SECONDS);
    }
}

//CAMERAS, emps cameras disabling AI vision
// tg: code/modules/mod/modules/modules_ninja.dm:539
public partial class obj_machinery_camera
{
    // tg: code/modules/mod/modules/modules_ninja.dm:539
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (Dm.truthy(isEmpProof(TRUE)))
        {
            balloon_alert(ninja, I18n.T("camera is shielded!"));
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }

        if (!Dm.truthy(await hacking_module.mod.subtract_charge(DEFAULT_CHARGE_DRAIN * 5)))
            return NONE;

        await emp_act(EMP_HEAVY);
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }
}

//BOTS, overloads them and causes a explosion
// tg: code/modules/mod/modules/modules_ninja.dm:551
public partial class mob_living_basic_bot
{
    // tg: code/modules/mod/modules/modules_ninja.dm:551
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        to_chat(this, span_boldwarning(I18n.T("Your circutry suddenly begins heating up!")));
        if (!Dm.truthy(await do_after(ninja, 1.5f * SECONDS, target: this, cog_icon: null)))
            return COMPONENT_CANCEL_ATTACK_CHAIN;

        if (!Dm.truthy(await hacking_module.mod.subtract_charge(DEFAULT_CHARGE_DRAIN * 7)))
            return COMPONENT_CANCEL_ATTACK_CHAIN;

        do_sparks(number: 3, cardinal_only: FALSE, source: this);
        playsound(get_turf(this), Dm.resource("sound/machines/warning-buzzer.ogg"), 35, TRUE);
        balloon_alert(ninja, I18n.T("stand back!"));
        _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.explosion), this, 0, 1, 2, 3), 2.5f * SECONDS, file: "code/modules/mod/modules/modules_ninja.dm", line: 562);
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }
}

// tg: code/modules/mod/modules/modules_ninja.dm:565
public partial class mob_living_basic_bot_medbot
{
    // tg: code/modules/mod/modules/modules_ninja.dm:565
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        speak(pick(MEDIBOT_VOICED_NO_SAD, MEDIBOT_VOICED_OH_FUCK));
        return await base.ninjadrain_act(ninja, hacking_module);
    }
}

//ENERGY WEAPONS, drains power from the weapon to supply your modsuit
// tg: code/modules/mod/modules/modules_ninja.dm:574
public partial class obj_item_gun_energy
{
    // tg: code/modules/mod/modules/modules_ninja.dm:574
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (cell.charge == 0)
        {
            balloon_alert(ninja, I18n.T("no energy!"));
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }

        if (!Dm.truthy(await do_after(ninja, 1.5f * SECONDS, target: this, cog_icon: null)))
            return COMPONENT_CANCEL_ATTACK_CHAIN;

        await hacking_module.mod.add_charge(cell.charge);
        hacking_module.charge_message(this, cell.charge);
        cell.charge = 0;
        update_appearance();
        visible_message(span_warning(I18n.T("[] drains the energy from the []!", ninja, this)));
        do_sparks(number: 3, cardinal_only: FALSE, source: this);
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }
}

//VENDING MACHINES, overload vending machines to throw its suppy at people
// tg: code/modules/mod/modules/modules_ninja.dm:591
public partial class obj_machinery_vending
{
    // tg: code/modules/mod/modules/modules_ninja.dm:591
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (Dm.truthy(shoot_inventory))
        {
            balloon_alert(ninja, I18n.T("already hacked!"));
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }

        if (!Dm.truthy(await do_after(ninja, 2 * SECONDS, target: this, cog_icon: null)))
            return COMPONENT_CANCEL_ATTACK_CHAIN;

        if (!Dm.truthy(await hacking_module.mod.subtract_charge(DEFAULT_CHARGE_DRAIN * 5)))
            return COMPONENT_CANCEL_ATTACK_CHAIN;

        do_sparks(number: 3, cardinal_only: FALSE, source: this);
        balloon_alert(ninja, I18n.T("system overloaded!"));
        await wires.on_pulse(WIRE_THROW);
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }
}

//RECYCLER, emaggs the recycler disabling its safety
// tg: code/modules/mod/modules/modules_ninja.dm:608
public partial class obj_machinery_recycler
{
    // tg: code/modules/mod/modules/modules_ninja.dm:608
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (Dm.truthy(Dm.bitand(obj_flags, EMAGGED)))
        {
            balloon_alert(ninja, I18n.T("already hacked!"));
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }

        AI_notify_hack();
        if (!Dm.truthy(await do_after(ninja, 30 * SECONDS, target: this, cog_icon: null)))
            return COMPONENT_CANCEL_ATTACK_CHAIN;

        do_sparks(3, cardinal_only: FALSE, source: this);
        await emag_act(ninja);

        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }
}

//ELEVATOR CONTROLS//
// tg: code/modules/mod/modules/modules_ninja.dm:623
public partial class obj_machinery_elevator_control_panel
{
    // tg: code/modules/mod/modules/modules_ninja.dm:623
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (Dm.truthy(Dm.bitand(obj_flags, EMAGGED)))
        {
            balloon_alert(ninja, I18n.T("already hacked!"));
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }

        if (!Dm.truthy(await do_after(ninja, 2 * SECONDS, target: this, cog_icon: null)))
            return COMPONENT_CANCEL_ATTACK_CHAIN;

        do_sparks(3, cardinal_only: FALSE, source: this);
        await emag_act(ninja);

        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }
}

//TRAM CONTROLS, overloads the tram causing tram malfunction event only once per round
// tg: code/modules/mod/modules/modules_ninja.dm:637
public partial class obj_machinery_computer_tram_controls
{
    // tg: code/modules/mod/modules/modules_ninja.dm:637
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        datum_round_event_tram_malfunction malfunction_event = null;
        foreach (datum_round_event_tram_malfunction running_event in Dm.each<datum_round_event_tram_malfunction>(SSevents.running))
        {
            malfunction_event = running_event;
            break;
        }
        if (malfunction_event != null)
        {
            balloon_alert(ninja, I18n.T("tram is already malfunctioning!"));
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }

        if (!Dm.eq(specific_transport_id, TRAMSTATION_LINE_1))
        {
            balloon_alert(ninja, I18n.T("cannot hack this tram!"));
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }

        AI_notify_hack();

        if (!Dm.truthy(await do_after(ninja, 20 * SECONDS, target: this, cog_icon: null))) //Shorter due to how incredibly easy it is for someone to (even accidentally) interrupt.
            return COMPONENT_CANCEL_ATTACK_CHAIN;

        await force_event(typeof(datum_round_event_control_tram_malfunction), "ninja interference");
        foreach (datum_round_event_tram_malfunction running_event in Dm.each<datum_round_event_tram_malfunction>(SSevents.running))
        {
            malfunction_event = running_event;
            break;
        }
        malfunction_event.end_when *= 2;
        foreach (obj_machinery_transport_guideway_sensor sensor in Dm.each<obj_machinery_transport_guideway_sensor>(SStransport.sensors))
        {
            // Since faults are now used instead of straight event end_when var, we make a few of them malfunction
            if (prob(rand(15, 30)))
                await sensor.local_fault();
        }

        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }
}

//WINDOOR, emaggs the door open
// tg: code/modules/mod/modules/modules_ninja.dm:663
public partial class obj_machinery_door_window
{
    // tg: code/modules/mod/modules/modules_ninja.dm:663
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (!Dm.truthy(operating) && Dm.truthy(density) && Dm.truthy(hasPower()) && !Dm.truthy(Dm.bitand(obj_flags, EMAGGED)) && Dm.truthy(await hacking_module.mod.subtract_charge(DEFAULT_CHARGE_DRAIN * 5)))
            Waiting.Detach(emag_act()); // INVOKE_ASYNC
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }
}

//BUTTONS, emaggs the button removing access requirements
// tg: code/modules/mod/modules/modules_ninja.dm:669
public partial class obj_machinery_button
{
    // tg: code/modules/mod/modules/modules_ninja.dm:669
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        if (Dm.truthy(is_operational) && !Dm.truthy(Dm.bitand(obj_flags, EMAGGED)))
            await emag_act(ninja);
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }
}

//FIRELOCKS, forces the firelock open.
// tg: code/modules/mod/modules/modules_ninja.dm:675
public partial class obj_machinery_door_firedoor
{
    // tg: code/modules/mod/modules/modules_ninja.dm:675
    public override async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        crack_open();
        return NONE; // tg's proc has no return: the click goes on
    }
}
