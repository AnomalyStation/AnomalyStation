// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/machinery/experiment.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The experimentation machine: an abducted human put in the tube is probed through the "ProbingConsole" window, and each
// gland found in them earns the team a data point and a credit for the console.

// tg: code/modules/antagonists/abductor/machinery/experiment.dm:1
public partial class obj_machinery_abductor_experiment : obj_machinery_abductor
{
    // tg: code/modules/antagonists/abductor/machinery/experiment.dm:20
    public override object Destroy(float? force = null)
    {
        if (console != null)
        {
            console.experiment = null;
            console = null;
        }
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/abductor/machinery/experiment.dm:26
    public override async DmTask<object> mouse_drop_receive(atom dropped = null, mob user = null, object @params = null)
    {
        if (!ishuman(dropped) || HAS_MIND_TRAIT(dropped, TRAIT_ABDUCTOR_KNOWLEDGE))
            return null;
        await close_machine(dropped as atom_movable);
        return null;
    }

    // tg: code/modules/antagonists/abductor/machinery/experiment.dm:31
    public override async DmTask<object> open_machine(float? drop = null, float? density_to_set = null)
    {
        drop ??= TRUE;
        density_to_set ??= FALSE;
        if (!Dm.truthy(state_open) && !Dm.truthy(panel_open))
            return await base.open_machine(drop, density_to_set);
        return null;
    }

    // tg: code/modules/antagonists/abductor/machinery/experiment.dm:35
    public override async DmTask<object> close_machine(atom_movable target = null, float? density_to_set = null)
    {
        density_to_set ??= TRUE;
        foreach (mob_living mob in Dm.each<mob_living>(loc.contents))
        {
            if (mob.loc == loc && HAS_MIND_TRAIT(mob, TRAIT_ABDUCTOR_KNOWLEDGE))
                return null;
        }
        if (Dm.truthy(state_open) && !Dm.truthy(panel_open))
            return await base.close_machine(target, density_to_set);
        return null;
    }

    // tg: code/modules/antagonists/abductor/machinery/experiment.dm:42
    public override async DmTask<object> relaymove(mob_living user = null, object direction = null)
    {
        if (IS_UNCONSCIOUS_OR_CRIT(user))
            return null;
        if (Dm.num(message_cooldown) <= world.time)
        {
            message_cooldown = world.time + 50;
            to_chat(user, span_warning(I18n.T("[]'s door won't budge!", this)));
        }
        return null;
    }

    // tg: code/modules/antagonists/abductor/machinery/experiment.dm:49
    public override async DmTask<object> container_resist_act(mob_living user = null, params object[] __extra)
    {
        user.change_next_special_move(CLICK_CD_BREAKOUT);
        user.visible_message(span_notice(I18n.T("You see [] kicking against the door of []!", user, this)),
            span_notice(I18n.T("You lean on the back of [] and start pushing the door open... (this will take about [].)", this, DisplayTimeText(breakout_time))),
            span_hear(I18n.T("You hear a metallic creaking from [].", this)));
        if (Dm.truthy(await do_after(user, breakout_time, target: this)))
        {
            if (user == null || IS_UNCONSCIOUS_OR_CRIT(user) || user.loc != this || Dm.truthy(state_open))
                return null;
            user.visible_message(span_warning(I18n.T("[] successfully broke out of []!", user, this)),
                span_notice(I18n.T("You successfully break out of []!", this)));
            await open_machine();
        }
        return null;
    }

    // tg: code/modules/antagonists/abductor/machinery/experiment.dm:60
    public override async DmTask<object> ui_status(mob user = null, datum_ui_state state = null)
    {
        if (user == occupant)
            return UI_CLOSE;
        return await base.ui_status(user, state);
    }

    // tg: code/modules/antagonists/abductor/machinery/experiment.dm:65
    public override object ui_state(mob user = null)
    {
        return GLOB.physical_state;
    }

    // tg: code/modules/antagonists/abductor/machinery/experiment.dm:68
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        ui = await SStgui.try_update_ui(user, this, ui) as datum_tgui;
        if (ui == null)
        {
            ui = Dm.@new<datum_tgui>(user, this, "ProbingConsole", name);
            await ui.open();
        }
        return null;
    }

    // tg: code/modules/antagonists/abductor/machinery/experiment.dm:74
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = Dm.list();
        data["open"] = state_open;
        data["feedback"] = flash;
        data["occupant"] = occupant != null ? TRUE : FALSE;
        data["occupant_name"] = null;
        data["occupant_status"] = null;
        if (occupant != null)
        {
            var mob_occupant = occupant as mob_living;
            data["occupant_name"] = mob_occupant.name;
            data["occupant_status"] = mob_occupant.stat;
        }
        return data;
    }

    // tg: code/modules/antagonists/abductor/machinery/experiment.dm:87
    public override async DmTask<object> ui_act(object action = null, DmList @params = null, datum_tgui ui = null, datum_ui_state state = null)
    {
        object dot = await base.ui_act(action, @params, ui, state);
        if (Dm.truthy(dot))
            return dot;

        switch (action as string)
        {
            case "door":
                if (Dm.truthy(state_open))
                {
                    await close_machine();
                    return TRUE;
                }
                else
                {
                    await open_machine();
                    return TRUE;
                }
            case "experiment":
                if (occupant == null)
                    return null;
                var mob_occupant = occupant as mob_living;
                if (Dm.num(mob_occupant.stat) == DEAD)
                    return null;
                flash = await experiment(mob_occupant as mob_living_carbon_human, @params["experiment_type"], usr as mob) as string;
                return TRUE;
        }
        return null;
    }

    /**
     * experiment: Performs selected experiment on occupant mob, resulting in a point reward on success
     *
     * Arguments:
     * * occupant The mob inside the machine
     * * type The type of experiment to be performed
     * * user The mob starting the experiment
     */
    // tg: code/modules/antagonists/abductor/machinery/experiment.dm:119
    public virtual async DmTask<object> experiment(mob_living_carbon_human occupant = null, object type_ = null, mob user = null)
    {
        history ??= Dm.list();

        if (occupant == null)
            _stack_trace(Dm.text("Abductor '[]' called /proc/experiment with unexpected occupant ([])", name, occupant), "code/modules/antagonists/abductor/machinery/experiment.dm", 122);

        if (!ishuman(occupant)) //We shouldn't be processing anything other than humans
            return "Not a humanoid!";

        var user_abductor = user.mind.has_antag_datum(typeof(datum_antagonist_abductor)) as datum_antagonist_abductor;
        if (user_abductor == null)
            return "Authorization failure. Contact mothership immediately.";

        float point_reward = 0;
        if (occupant == null)
            return "Invalid or missing specimen.";
        if (Dm.@in(occupant, history))
            return "Specimen already in database.";
        if (Dm.num(occupant.stat) == DEAD)
        {
            await say(I18n.T("Specimen deceased - please provide fresh sample."));
            return "Specimen deceased.";
        }
        obj_item_organ_heart_gland GlandTest = null;
        foreach (obj_item_organ_heart_gland gland in Dm.each<obj_item_organ_heart_gland>(occupant.organs))
        {
            GlandTest = gland;
            break;
        }
        if (GlandTest == null)
        {
            await say(I18n.T("Experimental dissection not detected!"));
            return "No glands detected!";
        }
        if (occupant.mind != null && occupant.ckey != null)
        {
            abductee_minds ??= Dm.list();
            Dm.append(ref history, occupant);
            Dm.append(ref abductee_minds, occupant.mind);
            await say(I18n.T("Processing specimen..."));
            await Dm.sleep(5);
            switch ((int)Dm.num(text2num(type_)))
            {
                case 1:
                    to_chat(occupant, span_warning(I18n.T("You feel violated.")));
                    break;
                case 2:
                    to_chat(occupant, span_warning(I18n.T("You feel yourself being sliced apart and put back together.")));
                    break;
                case 3:
                    to_chat(occupant, span_warning(I18n.T("You feel intensely watched.")));
                    break;
            }
            await Dm.sleep(5);
            DmList abductees = user_abductor.team.abductees;
            Dm.append(ref abductees, occupant.mind);
            user_abductor.team.abductees = abductees;
            await occupant.mind.add_antag_datum(typeof(datum_antagonist_abductee));

            foreach (obj_item_organ_heart_gland G in Dm.each<obj_item_organ_heart_gland>(occupant.organs))
            {
                G.Start();
                point_reward++;
            }
            if (point_reward > 0)
            {
                await open_machine();
                await send_back(occupant);
                playsound(loc, Dm.resource("sound/machines/ding.ogg"), 50, TRUE);
                points += point_reward;
                credits += point_reward;
                return Dm.text("Experiment successful! [] new data-points collected.", point_reward);
            }
            else
            {
                playsound(loc, Dm.resource("sound/machines/buzz/buzz-sigh.ogg"), 50, TRUE);
                return "Experiment failed! No replacement organ detected.";
            }
        }
        else
        {
            await say(I18n.T("Brain activity nonexistent - disposing sample..."));
            await open_machine();
            await send_back(occupant);
            return "Specimen braindead - disposed.";
        }
    }

    /**
     * send_back: Sends a mob back to a selected teleport location if safe
     *
     * Arguments:
     * * H The human mob to be sent back
     */
    // tg: code/modules/antagonists/abductor/machinery/experiment.dm:182
    public virtual async DmTask send_back(mob_living_carbon_human H = null)
    {
        await H.Sleeping(160);
        await H.uncuff();
        if (console != null && console.pad != null && console.pad.teleport_target != null)
        {
            await H.forceMove(console.pad.teleport_target);
            return;
        }
        //Area not chosen / It's not safe area - teleport to arrivals
        SSjob.send_to_late_join(H, FALSE);
    }

    // tg: code/modules/antagonists/abductor/machinery/experiment.dm:192
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        icon_state = Dm.text("experiment[]", Dm.truthy(state_open) ? "-open" : null);
        return await base.update_icon_state(__extra);
    }
}
