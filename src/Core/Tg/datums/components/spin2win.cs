// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/spin2win.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Makes an item's attack_self start a spin that attacks everyone near. Nothing in tg adds it (an admin's variable editor does).
// tg: code/datums/components/spin2win.dm:8
public partial class datum_component_spin2win : datum_component
{
    // tg: code/datums/components/spin2win.dm:24
    [DmParams("spin_cooldown_time", "on_spin_callback", "on_unspin_callback", "start_spin_message", "end_spin_message")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        await DmTask.CompletedTask;
        if (!isitem(parent))
            return COMPONENT_INCOMPATIBLE;

        spin_cooldown_time = Dm.arg<float?>(__extra, 0) ?? 10 * SECONDS;
        on_spin_callback = Dm.arg<datum_callback>(__extra, 1);
        on_unspin_callback = Dm.arg<datum_callback>(__extra, 2);
        start_spin_message = Dm.arg<string>(__extra, 3) ?? "";
        end_spin_message = Dm.arg<string>(__extra, 4) ?? "";
        return null;
    }

    // tg: code/datums/components/spin2win.dm:41
    public override object Destroy(float? force = null)
    {
        on_spin_callback = null;
        on_unspin_callback = null;
        return base.Destroy(force);
    }

    // tg: code/datums/components/spin2win.dm:46
    public override async DmTask RegisterWithParent()
    {
        await DmTask.CompletedTask;
        RegisterSignal(parent, COMSIG_ATOM_EXAMINE, nameof(on_examine));
        RegisterSignal(parent, COMSIG_ITEM_ATTACK_SELF, nameof(on_attack_self));
    }

    // tg: code/datums/components/spin2win.dm:50
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        await DmTask.CompletedTask;
        UnregisterSignal(parent, Dm.list(COMSIG_ATOM_EXAMINE, COMSIG_ITEM_ATTACK_SECONDARY));
    }

    /// signal called on parent being examined
    // tg: code/datums/components/spin2win.dm:54
    [SignalHandler]
    public virtual void on_examine(datum source = null, mob user = null, DmList examine_list = null)
    {
        Dm.append(ref examine_list, span_notice(I18n.T("Using [] in your hands will make you spin your weapon around for a few moments, attacking everyone near you repeatedly!", parent)));
        if (Dm.truthy(spinning))
        {
            Dm.append(ref examine_list, span_warning(I18n.T("...Of which you are currently doing right now!")));
            return;
        }
        if (spin_cooldown <= world.time) // COOLDOWN_FINISHED
            Dm.append(ref examine_list, span_notice(I18n.T("It has a cooldown of [].", DisplayTimeText(Dm.num(spin_cooldown_time)))));
        else
            Dm.append(ref examine_list, span_notice(I18n.T("It will be ready to spin again in [].", DisplayTimeText(spin_cooldown - world.time))));
    }

    // tg: code/datums/components/spin2win.dm:66
    [SignalHandler]
    public virtual void on_attack_self(datum source = null, mob user = null)
    {
        if (Dm.truthy(spinning))
        {
            user.balloon_alert(user, I18n.T("already active!"));
            return;
        }
        if (!(spin_cooldown <= world.time))
        {
            user.balloon_alert(user, I18n.T("on cooldown!"));
            return;
        }

        start_spinning((mob_living)user);
    }

    // tg: code/datums/components/spin2win.dm:78
    public virtual void start_spinning(mob_living spinning_user = null)
    {
        // the user always exists for the start
        spinning = TRUE;
        spinning_user.changeNext_move(Dm.num(spin_duration));
        if (on_spin_callback != null)
            Waiting.Detach(on_spin_callback.Invoke(spinning_user, spin_duration));
        if (Dm.truthy(start_spin_message))
            spinning_user.visible_message(replacetext(start_spin_message, "%USER", Dm.text("[]", spinning_user)));
        playsound(spinning_user, Dm.resource("sound/items/weapons/fwoosh.ogg"), 75, FALSE);
        stop_spinning_timer_id = _addtimer(Dm.@new<datum_callback>(this, nameof(stop_spinning), spinning_user), spin_duration, TIMER_STOPPABLE | TIMER_DELETE_ME, file: "code/datums/components/spin2win.dm", line: 87);
        RegisterSignal(parent, COMSIG_ITEM_EQUIPPED, nameof(on_spin_equipped));
        RegisterSignal(parent, COMSIG_ITEM_DROPPED, nameof(on_spin_dropped));
        START_PROCESSING(SSprocessing, this);
    }

    // tg: code/datums/components/spin2win.dm:93
    public virtual void stop_spinning(mob_living user = null)
    {
        // the user might not exist for the end
        STOP_PROCESSING(SSprocessing, this);
        UnregisterSignal(parent, Dm.list(COMSIG_ITEM_EQUIPPED, COMSIG_ITEM_DROPPED));
        deltimer(stop_spinning_timer_id);
        playsound(user, Dm.resource("sound/items/weapons/fwoosh.ogg"), 75, FALSE);
        if (user != null && Dm.truthy(end_spin_message))
            user.visible_message(replacetext(end_spin_message, "%USER", Dm.text("[]", user)));
        if (on_unspin_callback != null)
            Waiting.Detach(on_unspin_callback.Invoke(user, spin_duration));
        spin_cooldown = world.time + Dm.num(spin_cooldown_time); // COOLDOWN_START
        spinning = FALSE;
    }

    // tg: code/datums/components/spin2win.dm:107
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        var spinning_item = (obj_item)parent;
        if (spinning_item.loc is not mob_living item_owner)
        {
            stop_spinning();
            return PROCESS_KILL;
        }
        Waiting.Detach(item_owner.emote("spin"));
        playsound(item_owner, Dm.resource("sound/items/weapons/fwoosh.ogg"), 75, FALSE);
        foreach (mob_living victim in Dm.each<mob_living>(orange(1, item_owner)))
            Waiting.Detach(spinning_item.attack__proc(victim, item_owner));
        return null;
    }

    // tg: code/datums/components/spin2win.dm:118
    [SignalHandler]
    public virtual void on_spin_dropped(datum source = null, mob user = null)
    {
        stop_spinning(user as mob_living);
    }

    // tg: code/datums/components/spin2win.dm:123
    [SignalHandler]
    public virtual void on_spin_equipped(datum source = null, mob equipper = null, object slot = null)
    {
        if ((int)Dm.num(slot) != ITEM_SLOT_HANDS)
            stop_spinning(equipper as mob_living);
    }
}
