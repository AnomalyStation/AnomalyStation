// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/technointrovert.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// You can't use machines unless they are in a whitelist. Nothing in tg adds it (an admin's variable editor does).
// tg: code/datums/components/technointrovert.dm:3
public partial class datum_component_technointrovert : datum_component
{
    // tg: code/datums/components/technointrovert.dm:9
    [DmParams("whitelist", "message")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        await DmTask.CompletedTask;
        if (parent is not mob)
            return COMPONENT_INCOMPATIBLE;
        whitelist = Dm.arg<DmList>(__extra, 0);
        string new_message = Dm.arg<string>(__extra, 1);
        if (Dm.truthy(new_message))
            message = new_message;
        return null;
    }

    // tg: code/datums/components/technointrovert.dm:16
    public override async DmTask RegisterWithParent()
    {
        await DmTask.CompletedTask;
        RegisterSignal(parent, COMSIG_TRY_USE_MACHINE, nameof(on_try_use_machine));
        RegisterSignal(parent, COMSIG_TRY_WIRES_INTERACT, nameof(on_try_wires_interact));
    }

    // tg: code/datums/components/technointrovert.dm:20
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        await DmTask.CompletedTask;
        UnregisterSignal(parent, Dm.list(COMSIG_TRY_USE_MACHINE, COMSIG_TRY_WIRES_INTERACT));
    }

    // tg: code/datums/components/technointrovert.dm:23
    public override async DmTask<object> PostTransfer(datum new_parent = null)
    {
        await DmTask.CompletedTask;
        if (parent is not mob)
            return COMPONENT_INCOMPATIBLE;
        return null;
    }

    // tg: code/datums/components/technointrovert.dm:27
    public override async DmTask InheritComponent(datum_component C = null, object i_am_original = null, params object[] __extra)
    {
        await DmTask.CompletedTask;
        if (Dm.truthy(i_am_original) && C is datum_component_technointrovert friend)
        {
            whitelist = friend.whitelist;
            message = friend.message;
        }
    }

    // tg: code/datums/components/technointrovert.dm:32
    public virtual bool is_in_whitelist(datum source, obj_machinery machine)
    {
        if (!Dm.truthy(is_type_in_typecache(machine, whitelist)))
        {
            to_chat(source, span_warning(replacetext(message, "%TARGET", Dm.text("[]", machine))));
            return false;
        }
        return true;
    }

    // tg: code/datums/components/technointrovert.dm:38
    [SignalHandler]
    public virtual object on_try_use_machine(datum source = null, obj_machinery machine = null)
        => is_in_whitelist(source, machine) ? null : COMPONENT_CANT_USE_MACHINE_INTERACT | COMPONENT_CANT_USE_MACHINE_TOOLS;

    // tg: code/datums/components/technointrovert.dm:43
    [SignalHandler]
    public virtual object on_try_wires_interact(datum source = null, atom machine = null)
        => machine is obj_machinery machinery && !is_in_whitelist(source, machinery) ? COMPONENT_CANT_INTERACT_WIRES : null;
}
