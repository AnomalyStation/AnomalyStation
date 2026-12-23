// Translated from tgstation (snapshot 1d99bd7f): code/modules/events/wisdomcow.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_events_wisdomcow;

namespace Anomaly.Core.Tg;

// Gaps E4 (D327): the whole file but the admins' setups (/datum/event_admin_setup, as the other events'): a wise cow appears in a puff of
// smoke somewhere safe on the station (the cow itself since gaps C4). The var blocks are generated (D111).

// tg: code/modules/events/wisdomcow.dm:15
public partial class datum_round_event_wisdomcow : datum_round_event
{
    /// The milk's reagent typepath (tg types the var as a reagent but holds a path, as the cow takes it).
    public Type forced_reagent_type;

    // tg: code/modules/events/wisdomcow.dm:25
    public override async DmTask announce__proc(object fake = null)
    {
        priority_announce(I18n.T(Tx.a_wise_cow_has_been_spotted_in), I18n.T(Tx.nanotrasen_cow_ranching_agency));
    }

    // tg: code/modules/events/wisdomcow.dm:28
    public override async DmTask<object> start()
    {
        turf targetloc;
        if (spawn_location != null)
            targetloc = spawn_location;
        else
            targetloc = get_safe_random_station_turf();
        var wise = Dm.@new<mob_living_basic_cow_wisdom>(targetloc, selected_wisdom, selected_experience, forced_reagent_type);
        await do_smoke(1, wise, targetloc);
        announce_to_ghosts(wise);
        return null;
    }
}

// tg: code/modules/events/wisdomcow.dm:38
public partial class datum_event_admin_setup_set_location_wisdom_cow : datum_event_admin_setup_set_location
{
    // tg: code/modules/events/wisdomcow.dm:41
    public override object apply_to_event(datum_round_event @event = null)
    {
        ((datum_round_event_wisdomcow)@event).spawn_location = chosen_turf as turf;
        return null;
    }
}

// tg: code/modules/events/wisdomcow.dm:44
public partial class datum_event_admin_setup_listed_options_wisdom_cow_wisdom : datum_event_admin_setup_listed_options
{
    // tg: code/modules/events/wisdomcow.dm:48
    public override object get_list()
    {
        return subtypesof(typeof(datum_skill));
    }

    // tg: code/modules/events/wisdomcow.dm:51
    public override object apply_to_event(datum_round_event @event = null)
    {
        ((datum_round_event_wisdomcow)@event).selected_wisdom = chosen;
        return null;
    }
}

// tg: code/modules/events/wisdomcow.dm:54
public partial class datum_event_admin_setup_input_number_wisdom_cow : datum_event_admin_setup_input_number
{
    // tg: code/modules/events/wisdomcow.dm:60
    public override object apply_to_event(datum_round_event @event = null)
    {
        ((datum_round_event_wisdomcow)@event).selected_experience = chosen_value;
        return null;
    }
}

// tg: code/modules/events/wisdomcow.dm:63
public partial class datum_event_admin_setup_listed_options_wisdom_cow_milk : datum_event_admin_setup_listed_options
{
    // tg: code/modules/events/wisdomcow.dm:67
    public override object get_list()
    {
        return sort_list(subtypesof(typeof(datum_reagent)), "/proc/" + nameof(cmp_typepaths_asc));
    }

    // tg: code/modules/events/wisdomcow.dm:70  (tg types the event as the scrubber overflow's; the var is the wisdom cow's)
    public override object apply_to_event(datum_round_event @event = null)
    {
        ((datum_round_event_wisdomcow)@event).forced_reagent_type = chosen as Type;
        return null;
    }
}
