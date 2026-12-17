// Translated from tgstation (snapshot 1d99bd7f): code/modules/admin/verbs/highlander_datum.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/admin/verbs/highlander_datum.dm:1  GLOBAL_DATUM(highlander_controller, /datum/highlander_controller)
public partial class datum_controller_global_vars : datum_controller
{
    // tg: code/modules/admin/verbs/highlander_datum.dm:1
    public datum_highlander_controller highlander_controller;

    // tg: code/modules/admin/verbs/highlander_datum.dm:1  (GLOBAL_MANAGED(highlander_controller, null), __DEFINES/__globals.dm:5)
    public virtual void InitGlobalhighlander_controller()
    {
        highlander_controller = null;
        Dm.append(ref gvars_datum_init_order, "highlander_controller");
    }
}

/**
 * The highlander controller handles the admin highlander mode, if enabled.
 * It is first created when "there can only be one" triggers it, and it can be referenced from GLOB.highlander_controller
 */
// tg: code/modules/admin/verbs/highlander_datum.dm:7
public partial class datum_highlander_controller : datum
{
    // tg: code/modules/admin/verbs/highlander_datum.dm:9
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        RegisterSignal(SSdcs, COMSIG_GLOB_CREWMEMBER_JOINED, nameof(new_highlander));
        sound_to_playing_players(Dm.resource("sound/misc/highlander.ogg"));
        send_to_playing_players(span_bolddanger(I18n.T("<font size=6>THERE CAN BE ONLY ONE</font>")));
        foreach (obj_item_disk_nuclear nuke_disk in Dm.each<obj_item_disk_nuclear>(SSpoints_of_interest.real_nuclear_disks))
        {
            var component = nuke_disk.GetComponent(typeof(datum_component_stationloving)) as datum_component_stationloving;
            if (component != null)
                await component.relocate(); //Gets it out of bags and such
        }

        foreach (mob_living_carbon_human human in Dm.each<mob_living_carbon_human>(GLOB.player_list))
        {
            if (human.stat == DEAD)
                continue;
            await human.make_scottish();
        }

        foreach (mob_living_silicon_ai AI in Dm.each<mob_living_silicon_ai>(GLOB.player_list))
        {
            if (AI.stat == DEAD)
                continue;
            if (AI.deployed_shell != null)
                await AI.deployed_shell.undeploy();
            await AI.change_mob_type_unchecked(typeof(mob_living_silicon_robot));
            await AI.gib();
        }

        foreach (mob_living_silicon_robot robot in Dm.each<mob_living_silicon_robot>(GLOB.player_list))
        {
            if (robot.stat == DEAD)
                continue;
            if (robot.shell != null)
            {
                await robot.gib();
                continue;
            }
            await robot.make_scottish();
        }
        if (SSshuttle?.emergency != null)
            _addtimer(Dm.@new<datum_callback>(SSshuttle.emergency, nameof(obj_docking_port_mobile_emergency.request)), 5 * SECONDS, file: "code/modules/admin/verbs/highlander_datum.dm", line: 41);
    }

    // tg: code/modules/admin/verbs/highlander_datum.dm:43
    public override object Destroy(float? force = null)
    {
        object dot = base.Destroy(force);
        UnregisterSignal(SSdcs, COMSIG_GLOB_CREWMEMBER_JOINED);
        return dot;
    }

    // tg: code/modules/admin/verbs/highlander_datum.dm:60  SIGNAL_HANDLER
    [SignalHandler]
    public void new_highlander(datum source = null, mob_living new_crewmember = null, object rank = null)
    {
        to_chat(new_crewmember, span_userdanger(I18n.T("<i>THERE CAN BE ONLY ONE!!!</i>")));
        Waiting.NoSleep(new_crewmember.make_scottish());
    }
}

public partial class client
{
    /**
     * Gives everyone kilts, berets, claymores, and pinpointers, with the objective to hijack the emergency shuttle.
     * Uses highlander controller to do so!
     */
    // tg: code/modules/admin/verbs/highlander_datum.dm:73
    public virtual async DmTask<object> only_one(object was_delayed = null)
    {
        was_delayed ??= FALSE;
        if (!Dm.truthy(SSticker.HasRoundStarted()))
        {
            await tgui_alert(usr, I18n.T("The game hasn't started yet!"));
            return null;
        }

        if (Dm.truthy(was_delayed)) //sends more accurate logs
        {
            message_admins(span_adminnotice(I18n.T("[]'s delayed THERE CAN ONLY BE ONE started!", key_name_admin(usr))));
            log_admin(I18n.T("[] delayed THERE CAN ONLY BE ONE started.", key_name(usr)));
        }
        else
        {
            message_admins(span_adminnotice(I18n.T("[] used THERE CAN BE ONLY ONE!", key_name_admin(usr))));
            log_admin(I18n.T("[] used THERE CAN BE ONLY ONE.", key_name(usr)));
        }

        GLOB.highlander_controller = Dm.@new<datum_highlander_controller>();
        return null;
    }

    // tg: code/modules/admin/verbs/highlander_datum.dm:88
    public virtual object only_one_delayed()
    {
        send_to_playing_players(span_userdanger(I18n.T("Bagpipes begin to blare. You feel Scottish pride coming over you.")));
        message_admins(span_adminnotice(I18n.T("[] used (delayed) THERE CAN BE ONLY ONE!", key_name_admin(usr))));
        log_admin(I18n.T("[] used delayed THERE CAN BE ONLY ONE.", key_name(usr)));
        _addtimer(Dm.@new<datum_callback>(this, nameof(only_one), TRUE), 42 * SECONDS, file: "code/modules/admin/verbs/highlander_datum.dm", line: 92);
        return null;
    }
}

public partial class mob_living
{
    // tg: code/modules/admin/verbs/highlander_datum.dm:96
    public virtual async DmTask make_scottish()
    {
        await DmTask.CompletedTask;
    }
}

public partial class mob_living_carbon_human
{
    // tg: code/modules/admin/verbs/highlander_datum.dm:99
    public override async DmTask make_scottish()
    {
        await mind.add_antag_datum(typeof(datum_antagonist_highlander));
    }
}

public partial class mob_living_silicon_robot
{
    // tg: code/modules/admin/verbs/highlander_datum.dm:102
    public override async DmTask make_scottish()
    {
        await mind.add_antag_datum(typeof(datum_antagonist_highlander_robot));
    }
}
