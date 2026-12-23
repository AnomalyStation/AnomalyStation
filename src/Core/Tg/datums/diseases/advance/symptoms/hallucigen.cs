// Translated from tgstation (snapshot 1d99bd7f): code/datums/diseases/advance/symptoms/hallucigen.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_diseases_advance_symptoms_hallucigen;

namespace Anomaly.Core.Tg;

// The whole file (gaps VI1, D341). The var block is generated (D111).

// tg: code/datums/diseases/advance/symptoms/hallucigen.dm:10
public partial class datum_symptom_hallucigen : datum_symptom
{
    // tg: code/datums/diseases/advance/symptoms/hallucigen.dm:30
    [DmParams("A")]
    public override object Start(datum_disease_advance A = null)
    {
        object dot = null;
        dot = base.Start(A);
        if (!Dm.truthy(dot))
            return dot;
        if (Dm.num(A.totalStealth()) >= 4) //fake good symptom messages
        {
            fake_healthy = TRUE;
            base_message_chance = 50;
        }
        if (Dm.num(A.totalStageSpeed()) >= 7) //stronger hallucinations
            power = 2;
        return dot;
    }

    // tg: code/datums/diseases/advance/symptoms/hallucigen.dm:40
    [DmParams("A")]
    public override async DmTask<object> Activate(datum_disease_advance A = null)
    {
        object dot = null;
        dot = await base.Activate(A);
        if (!Dm.truthy(dot))
            return dot;
        mob_living_carbon M = A.affected_mob;
        DmList healthy_messages = Dm.list("Your lungs feel great.", "You realize you haven't been breathing.", "You don't feel the need to breathe.",
                        "Your eyes feel great.", "Your ears feel great.", "You don't feel the need to blink.");
        if (A.stage == 1 || A.stage == 2)
        {
            if (prob(base_message_chance))
            {
                if (!Dm.truthy(fake_healthy))
                    to_chat(M, span_notice(Dm.str(pick(Dm.list(I18n.T(Tx.something_appears_in_your_peripheral_vis), I18n.T(Tx.you_hear_a_faint_whisper_with_no), I18n.T(Tx.your_head_aches))))));
                else
                    to_chat(M, span_notice(I18n.T(Dm.str(pick(healthy_messages)))));
            }
        }
        else if (A.stage == 3 || A.stage == 4)
        {
            if (prob(base_message_chance))
            {
                if (!Dm.truthy(fake_healthy))
                    to_chat(M, span_danger(Dm.str(pick(Dm.list(I18n.T(Tx.something_is_following_you), I18n.T(Tx.you_are_being_watched), I18n.T(Tx.you_hear_a_whisper_in_your_ear), I18n.T(Tx.thumping_footsteps_slam_toward_you_from))))));
                else
                    to_chat(M, span_notice(I18n.T(Dm.str(pick(healthy_messages)))));
            }
        }
        else
        {
            if (prob(base_message_chance))
            {
                if (!Dm.truthy(fake_healthy))
                    to_chat(M, span_userdanger(Dm.str(pick(Dm.list(I18n.T(Tx.oh_your_head), I18n.T(Tx.your_head_pounds), I18n.T(Tx.theyre_everywhere_run), I18n.T(Tx.something_in_the_shadows))))));
                else
                    to_chat(M, span_notice(I18n.T(Dm.str(pick(healthy_messages)))));
            }
            await M.adjust_hallucinations(90 * SECONDS * Dm.num(power));
        }
        return dot;
    }
}
