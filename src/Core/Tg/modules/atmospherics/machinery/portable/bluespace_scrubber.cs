// Translated from tgstation (snapshot 1d99bd7f): code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_atmospherics_machinery_portable_bluespace_scrubber;

namespace Anomaly.Core.Tg;

// The whole file: the portable bluespace scrubber and the bluespace gas receiver. A multitool saves a receiver to its buffer and
// links a scrubber to it; a receiver switched on (alt-click) pulls the scrubbed gases out of every linked scrubber each machine
// tick, until its own pressure passes the scrubber's limit. Wirecutters drop all its links. The var blocks are generated (D111).

// tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:2
public partial class obj_machinery_portable_atmospherics_scrubber_bluespace : obj_machinery_portable_atmospherics_scrubber
{
    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:9
    public override object Destroy(float? force = null)
    {
        set_teleport_target(null);
        return base.Destroy(force);
    }

    //Links scrubber with a bluespace gas receiver with multitool
    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:14
    public override async DmTask<object> multitool_act(mob_living user = null, obj_item tool = null)
    {
        await DmTask.CompletedTask;
        obj_item_multitool M = (obj_item_multitool)tool;
        if (!(M.buffer is obj_machinery_portable_atmospherics_gas_receiver receiver))
        {
            to_chat(user, span_warning(I18n.T(Tx.invalid_buffer)));
            return ITEM_INTERACT_BLOCKING;
        }

        set_teleport_target(receiver);

        to_chat(user, span_green(I18n.T(Tx.you_successfully_link_to_the, this, M.buffer)));
        return ITEM_INTERACT_SUCCESS;
    }

    //Set a receiving gas object, cleaning up any previous link first.
    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:25
    public virtual void set_teleport_target(obj_machinery_portable_atmospherics_gas_receiver new_target = null)
    {
        if (target != null)
        {
            //Clear the old link before link new
            UnregisterSignal(target, COMSIG_QDELETING);
            target.unregister_sender(this);
        }
        target = new_target;
        if (target != null)
        {
            //If our target is ever deleted, drop our reference to it
            RegisterSignal(target, COMSIG_QDELETING, nameof(clear_teleport_target));
            target.register_sender(this);
        }
    }

    //Signal handler for our target being deleted, clears our reference to it.
    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:37
    [SignalHandler]
    public virtual void clear_teleport_target(datum source = null)
    {
        set_teleport_target(null);
    }

    //Transfer our scrubbed gas into the linked gas receiver's air
    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:42
    public virtual object transfer_gas(datum_gas_mixture receiver_air = null)
    {
        if (Dm.num(receiver_air.return_pressure()) >= overpressure_m * ONE_ATMOSPHERE)
            return null;

        DmList cached_moles = air_contents.moles;

        //contains all of the gas we're pulling out of our air_contents, gets merged into the receiver
        datum_gas_mixture filtered_out = Dm.@new<datum_gas_mixture>();

        filtered_out.temperature = air_contents.temperature;

        //maximum percentage of our stored gas we can transfer
        float removal_ratio = 1;

        float total_moles_to_remove = 0;
        foreach (object gas_id in Dm.each(Dm.bitand(cached_moles, scrubbing)))
            total_moles_to_remove += Dm.num(cached_moles[gas_id]);

        if (!Dm.truthy(total_moles_to_remove))
            return FALSE;

        foreach (object gas_id in Dm.each(Dm.bitand(cached_moles, scrubbing)))
        {
            float moles = Dm.num(cached_moles[gas_id]);
            float transferred_moles = max(QUANTIZE(moles * removal_ratio * (moles / total_moles_to_remove)), min(MOLAR_ACCURACY * 1000, moles));

            filtered_out.adjust_gas(gas_id, transferred_moles);
            air_contents.adjust_gas(gas_id, -transferred_moles);
        }

        //Hand the filtered gases over to the receiver
        receiver_air.merge(filtered_out);
        return null;
    }
}

// tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:73
public partial class obj_machinery_portable_atmospherics_gas_receiver : obj_machinery_portable_atmospherics
{
    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:88
    public override object Destroy(float? force = null)
    {
        lose_senders();
        return base.Destroy(force);
    }

    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:92
    public override async DmTask<object> on_deconstruction(object disassembled = null)
    {
        turf local_turf = get_turf(this);
        await local_turf.assume_air(air_contents);
        return await base.on_deconstruction(disassembled);
    }

    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:97
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        icon_state = Dm.text("[]_[]", Dm.initial(this, (atom p) => p.icon_state), on);
        return await base.update_icon_state(__extra);
    }

    //overlays for gas receiver
    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:102
    public override async DmTask<object> update_overlays(params object[] __extra)
    {
        object dot = await base.update_overlays(__extra);
        if (holding != null)
            Dm.append(ref dot, "siphon-open");
        if (connected_port != null)
            Dm.append(ref dot, "siphon-connector");
        return dot;
    }

    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:109
    public override async DmTask<object> multitool_act(mob_living user = null, obj_item tool = null)
    {
        await DmTask.CompletedTask;
        ((obj_item_multitool)tool).set_buffer(this);
        balloon_alert(user, I18n.T(Tx.saved_to_multitool_buffer));
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:114
    public override async DmTask<object> click_alt(mob user = null, params object[] __extra)
    {
        if (!Dm.truthy(is_operational))
        {
            await update_icon_state();
            return on;
        }

        on = Dm.truthy(on) ? FALSE : TRUE;
        await update_icon_state();

        balloon_alert(user, I18n.T(Tx.turned, Dm.truthy(on) ? I18n.T(Tx.on) : I18n.T(Tx.off)));
        investigate_log(Dm.text("was turned [] by []", Dm.truthy(on) ? "on" : "off", key_name(user)), INVESTIGATE_ATMOS);
        return CLICK_ACTION_SUCCESS;
    }

    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:126
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (!Dm.truthy(is_operational))
            return null;

        if (!Dm.truthy(on))
            return null;

        foreach (obj_machinery_portable_atmospherics_scrubber_bluespace scrubber in Dm.each_cast<obj_machinery_portable_atmospherics_scrubber_bluespace>(senders))
        {
            scrubber.transfer_gas(air_contents);
            Waiting.NoSleep(use_energy(active_power_usage * Dm.num(seconds_per_tick)));
        }
        return null;
    }

    //Track a scrubber that has linked to us, listening for its deletion so we can drop it.
    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:138
    public virtual void register_sender(obj_machinery_portable_atmospherics_scrubber_bluespace sender = null)
    {
        if (Dm.@in(sender, senders))
            return;
        Dm.append(ref senders, sender);
        RegisterSignal(sender, COMSIG_QDELETING, nameof(unregister_sender));
    }

    //Stop tracking a scrubber, also fired as a signal handler when a sender is deleted.
    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:145
    [SignalHandler]
    public virtual void unregister_sender(datum source = null)
    {
        Dm.remove(ref senders, source);
        UnregisterSignal(source, COMSIG_QDELETING);
    }

    //Notify all scrubbers to forget us
    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:151
    public virtual void lose_senders()
    {
        // For loops in this format copy implicitly, so this is fine even though scrubbers remove themselves as we iterate
        foreach (obj_machinery_portable_atmospherics_scrubber_bluespace scrubber in Dm.each_cast<obj_machinery_portable_atmospherics_scrubber_bluespace>(senders))
            scrubber.set_teleport_target(null);
    }

    // wirecutter makes it lose all its senders
    // tg: code/modules/atmospherics/machinery/portable/bluespace_scrubber.dm:157
    public override async DmTask<object> wirecutter_act(mob_living user = null, obj_item tool = null)
    {
        await DmTask.CompletedTask;
        lose_senders();
        to_chat(user, span_warning(I18n.T(Tx.all_scrubbers_has_been_disconnected_from)));
        return ITEM_INTERACT_SUCCESS;
    }
}
