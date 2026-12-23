// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/abductor_structures.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_abductor_abductor_structures;

namespace Anomaly.Core.Tg;

// The alien table frame, and the alien operating table that pricks whoever lies on it with a sedative. The other structures
// (the bed, the table, the locker) are plain generated var blocks; the alien airlock assembly waits for the abductor doors.

public sealed partial class TgState
{
    // tg: code/modules/antagonists/abductor/abductor_structures.dm:66  var/static/list/loc_connections (a proc-level static, rules 10.6)
    internal DmList obj_structure_table_optable_abductor__Initialize__loc_connections = Dm.list(
        Dm.kv(COMSIG_ATOM_ENTERED, nameof(obj_structure_table_optable_abductor.on_entered)));

    // tg: code/modules/antagonists/abductor/abductor_structures.dm:59
    internal DmList obj_structure_table_optable_abductor__injected_reagents = Dm.list(typeof(datum_reagent_medicine_cordiolis_hepatico));
}

// tg: code/modules/antagonists/abductor/abductor_structures.dm:12
public partial class obj_structure_table_frame_abductor : obj_structure_table_frame
{
    // tg: code/modules/antagonists/abductor/abductor_structures.dm:20
    public override object get_table_type(obj_item_stack our_stack = null)
    {
        if (our_stack is obj_item_stack_sheet_mineral_abductor)
            return typeof(obj_structure_table_abductor);
        if (our_stack is obj_item_stack_sheet_mineral_silver)
            return typeof(obj_structure_table_optable_abductor);
        return null;
    }
}

// tg: code/modules/antagonists/abductor/abductor_structures.dm:44
public partial class obj_structure_table_optable_abductor : obj_structure_table_optable
{
    // tg: code/modules/antagonists/abductor/abductor_structures.dm:62
    [DmParams("mapload", "frame_used", "stack_used")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_connect_loc), TgState.Current.obj_structure_table_optable_abductor__Initialize__loc_connections));
        return dot;
    }

    // tg: code/modules/antagonists/abductor/abductor_structures.dm:69
    [SignalHandler]
    public virtual void on_entered(datum source = null, atom_movable AM = null)
    {
        if (iscarbon(AM))
        {
            START_PROCESSING(SSobj, this);
            to_chat(AM, span_danger(I18n.T(Tx.you_feel_a_series_of_tiny_pricks)));
        }
    }

    // tg: code/modules/antagonists/abductor/abductor_structures.dm:75
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        object dot = PROCESS_KILL;
        foreach (mob_living_carbon victim in Dm.each<mob_living_carbon>(get_turf(this).contents))
        {
            if (victim.loc != get_turf(this))
                continue;
            dot = TRUE;
            foreach (object chemical in Dm.each(TgState.Current.obj_structure_table_optable_abductor__injected_reagents))
            {
                var victim_reagents = victim.reagents as datum_reagents;
                if (Dm.num(victim_reagents.get_reagent_amount(chemical)) < inject_amount * Dm.num(seconds_per_tick))
                    Waiting.Detach(victim_reagents.add_reagent(chemical, inject_amount * Dm.num(seconds_per_tick)));
            }
        }
        return dot;
    }

    // tg: code/modules/antagonists/abductor/abductor_structures.dm:84
    public override object Destroy(float? force = null)
    {
        STOP_PROCESSING(SSobj, this);
        return base.Destroy(force);
    }
}
