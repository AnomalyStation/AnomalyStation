// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/blood_worm_blood_consumption.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blood_worm_blood_worm_blood_consumption;

namespace Anomaly.Core.Tg;

// The whole file: how a worm counts the blood it drinks (normal and synthetic) toward its growth.

// tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:2
public partial class mob_living_basic_blood_worm : mob_living_basic
{
    // tg: code/modules/antagonists/blood_worm/blood_worm_blood_consumption.dm:4
    public virtual void consume_blood(float blood_amount, float synth_content = 0, bool should_heal = true)
    {
        if (blood_amount <= 0)
            return;
        synth_content = Math.Clamp(synth_content, 0, 1);
        bool was_synth_capped = consumed_synth_blood >= maximum_synth_blood;
        bool was_ready_to_mature = get_consumed_blood() >= Dm.num(cocoon_act?.total_blood_required);
        float added_normal_blood = blood_amount * (1 - synth_content);
        float added_synth_blood = blood_amount * synth_content * synth_blood_efficiency;
        float added_total_blood = added_normal_blood + added_synth_blood;
        consumed_synth_blood = Math.Min(consumed_synth_blood + added_synth_blood, maximum_synth_blood);
        consumed_normal_blood += added_normal_blood;
        if (!was_synth_capped && consumed_synth_blood >= maximum_synth_blood)
            balloon_alert_self(I18n.T(Tx.synthetic_cap_reached));
        if (!was_ready_to_mature && get_consumed_blood() >= Dm.num(cocoon_act?.total_blood_required))
            balloon_alert_self(I18n.T(Tx.ready_to_mature));
        if (should_heal)
            adjust_worm_health(blood_amount * BLOOD_WORM_BLOOD_TO_HEALTH);
        this.SEND_SIGNAL(COMSIG_BLOOD_WORM_CONSUMED_BLOOD, Dm.list(this, added_normal_blood, added_synth_blood, added_total_blood));
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_blood_consumption.dm:32
    public virtual void reset_consumed_blood()
    {
        consumed_normal_blood = 0;
        consumed_synth_blood = 0;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_blood_consumption.dm:36
    public virtual float get_consumed_blood() => consumed_normal_blood + consumed_synth_blood;
}
