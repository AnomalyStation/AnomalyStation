// Translated from tgstation (snapshot 1d99bd7f): code/datums/actions/mobs/open_mob_commands.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/datums/actions/mobs/open_mob_commands.dm:2
public partial class datum_action_cooldown_open_mob_commands : datum_action_cooldown
{
    // tg: code/datums/actions/mobs/open_mob_commands.dm:12
    [DmParams("granted_to", "our_mob_input")]
    public override async DmTask<object> Grant(mob granted_to = null, params object[] __extra)
    {
        var our_mob_input = Dm.arg<mob_living_basic_heretic_summon_star_gazer>(__extra, 0);
        object dot = await base.Grant(granted_to, __extra);
        our_mob = WEAKREF(our_mob_input) as datum_weakref;
        return dot;
    }

    // tg: code/datums/actions/mobs/open_mob_commands.dm:16
    public override async DmTask<object> Activate(atom target = null)
    {
        open_menu();
        return TRUE;
    }

    /// Opens the pet command options menu for a mob.
    // tg: code/datums/actions/mobs/open_mob_commands.dm:20
    public virtual void open_menu()
    {
        var our_mob_resolved = our_mob?.resolve() as mob_living_basic_heretic_summon_star_gazer;
        if (our_mob_resolved != null)
        {
            var command_component = our_mob_resolved.GetComponent(typeof(datum_component_obeys_commands)) as datum_component_obeys_commands;
            if (command_component != null)
                command_component.display_menu(owner as mob_living);
        }
    }
}
