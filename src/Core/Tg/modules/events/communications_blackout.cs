// Translated from tgstation (snapshot 1d99bd7f): code/modules/events/communications_blackout.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_events_communications_blackout;

namespace Anomaly.Core.Tg;

// Gaps E1b (D327): the whole file, the communications blackout (every telecomms machine and the trams' telecomms controllers take a
// heavy EMP; the AIs always hear of it, the crew a third of the time). The var blocks are generated (D111).

// tg: code/modules/events/communications_blackout.dm:10
public partial class datum_round_event_communications_blackout : datum_round_event
{
    // tg: code/modules/events/communications_blackout.dm:13
    public override async DmTask announce__proc(object fake = null)
    {
        object alert = pick(I18n.T(Tx.ionospheric_anomalies_detected_temporary),
            I18n.T(Tx.ionospheric_anomalies_detected_temporary_2),
            I18n.T(Tx.ionospheric_anomalies_detected_temporary_3),
            I18n.T(Tx.ionospheric_anomalies_detefz_5_0_bzzzzzt),
            I18n.T(Tx.ionospheri_mcayj_j_3_bzzzzzzt),
            I18n.T(Tx.n4nd_f4y6_bzzzzzzzt));

        foreach (mob_living_silicon_ai A in Dm.each<mob_living_silicon_ai>(GLOB.ai_list)) //AIs are always aware of communication blackouts.
        {
            to_chat(A, Dm.text("<br>[]<br>", span_warning(Dm.text("<b>[]</b>", alert))));
            to_chat(A, span_notice(I18n.T(Tx.remember_you_can_transmit_over_holopads, Dm.initial(typeof(datum_saymode_holopad), (datum_saymode p) => p.key))));
        }

        if (prob(30) || Dm.truthy(fake)) //most of the time, we don't want an announcement, so as to allow AIs to fake blackouts.
            priority_announce(alert, I18n.T(Tx.anomaly_alert));
    }

    // tg: code/modules/events/communications_blackout.dm:30
    public override async DmTask<object> start()
    {
        foreach (obj_machinery_telecomms shhh in Dm.each_cast<obj_machinery_telecomms>(GLOB.telecomm_machines))
            await shhh.emp_act(EMP_HEAVY);
        foreach (datum_transport_controller_linear_tram transport in Dm.each_cast<datum_transport_controller_linear_tram>(SStransport?.transports_by_type?[TRANSPORT_TYPE_TRAM]))
        {
            if (transport.home_controller != null)
            {
                obj_machinery_transport_tram_controller_tcomms controller = transport.home_controller;
                await controller.emp_act(EMP_HEAVY);
            }
        }
        return null;
    }
}
