// Translated from tgstation (snapshot 1d99bd7f): code/modules/events/wizard/departmentrevolt.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/events/wizard/departmentrevolt.dm:25
public partial class datum_round_event_wizard_deprevolt : datum_round_event_wizard
{
    /// The department's typepath (tg's var is typed as a datum but holds a path, as the admin's pick and nation_creation.cs take it).
    public object picked_department;

    // tg: code/modules/events/wizard/departmentrevolt.dm:25
    public override async DmTask<object> start()
    {
        await create_separatist_nation(picked_department, announce ?? FALSE, dangerous_nation);
        return null;
    }
}

///which department is revolting?
// tg: code/modules/events/wizard/departmentrevolt.dm:30
public partial class datum_event_admin_setup_listed_options_departmental_revolt : datum_event_admin_setup_listed_options
{
    // tg: code/modules/events/wizard/departmentrevolt.dm:34
    public override object get_list()
    {
        return subtypesof(typeof(datum_job_department));
    }

    // tg: code/modules/events/wizard/departmentrevolt.dm:37
    public override object apply_to_event(datum_round_event @event = null)
    {
        ((datum_round_event_wizard_deprevolt)@event).picked_department = chosen;
        return null;
    }
}

/// Announce the separatist nation to the round?
// tg: code/modules/events/wizard/departmentrevolt.dm:41
public partial class datum_event_admin_setup_question_departmental_revolt_annouce : datum_event_admin_setup_question
{
    // tg: code/modules/events/wizard/departmentrevolt.dm:44
    public override object apply_to_event(datum_round_event @event = null)
    {
        ((datum_round_event_wizard_deprevolt)@event).announce = Dm.num(chosen);
        return null;
    }
}

/// Is it going to try fighting other nations?
// tg: code/modules/events/wizard/departmentrevolt.dm:48
public partial class datum_event_admin_setup_question_departmental_revolt_dangerous : datum_event_admin_setup_question
{
    // tg: code/modules/events/wizard/departmentrevolt.dm:51
    public override object apply_to_event(datum_round_event @event = null)
    {
        ((datum_round_event_wizard_deprevolt)@event).dangerous_nation = Dm.num(chosen);
        return null;
    }
}
