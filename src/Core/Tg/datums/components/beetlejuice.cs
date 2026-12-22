// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/beetlejuice.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Say its name three times and it comes to you. Nothing in tg adds it (an admin's variable editor does).
// tg: code/datums/components/beetlejuice.dm:2
public partial class datum_component_beetlejuice : datum_component
{
    // tg: code/datums/components/beetlejuice.dm:12
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        await DmTask.CompletedTask;
        if (parent is not atom_movable movable)
            return COMPONENT_INCOMPATIBLE;

        first_heard = Dm.list();
        count = Dm.list();

        keyword = movable.name;
        if (movable is mob M)
            keyword = M.real_name;
        update_regex();

        RegisterSignal(SSdcs, COMSIG_GLOB_LIVING_SAY_SPECIAL, nameof(say_react));
        return null;
    }

    // tg: code/datums/components/beetlejuice.dm:28
    public virtual void update_regex()
    {
        R = Dm.regex(REGEX_QUOTE(keyword), Dm.truthy(case_sensitive) ? "g" : "gi");
    }

    // tg: code/datums/components/beetlejuice.dm:31
    public override async DmTask<object> vv_edit_var(object var_name = null, object var_value = null)
    {
        object dot = await base.vv_edit_var(var_name, var_value);
        if (Dm.eq(var_name, nameof(keyword)) || Dm.eq(var_name, nameof(case_sensitive)))
            update_regex();
        return dot;
    }

    // tg: code/datums/components/beetlejuice.dm:36
    [SignalHandler]
    public virtual void say_react(datum source = null, mob speaker = null, string message = null)
    {
        if (speaker == null || speaker == parent || !Dm.truthy(message) || !Dm.truthy(active))
            return;
        if (!Dm.truthy(R.Find(message)))
            return;

        int occurences = 1;
        while (Dm.truthy(R.Find(message)))
            occurences++;
        R.next = 1;

        if (!Dm.truthy(first_heard[speaker]) || (Dm.num(first_heard[speaker]) + max_delay < world.time))
        {
            first_heard[speaker] = world.time;
            count[speaker] = 0;
        }
        count[speaker] = Dm.num(count[speaker]) + occurences;
        if (Dm.num(count[speaker]) >= min_count)
        {
            first_heard.Remove(speaker);
            count.Remove(speaker);
            apport(speaker);
        }
    }

    // tg: code/datums/components/beetlejuice.dm:58
    public virtual void apport(atom target = null)
    {
        Waiting.Detach(do_teleport((atom_movable)parent, get_turf(target)));
        active = FALSE;
        _addtimer(Dm.@new<datum_callback>(this, nameof(reactivate)), cooldown, file: "code/datums/components/beetlejuice.dm", line: 62);
    }

    // VARSET_CALLBACK(src, active, TRUE)
    public virtual void reactivate() => active = TRUE;
}
