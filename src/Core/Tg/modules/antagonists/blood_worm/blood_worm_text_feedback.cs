// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/blood_worm_text_feedback.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blood_worm_blood_worm_text_feedback;

namespace Anomaly.Core.Tg;

// The whole file: what a worm reads when it examines something (how much a victim's blood would grow it), the info alert's text,
// and the chat and balloon messages sent to the worm or to the host it drives.

// tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:2
public partial class mob_living_basic_blood_worm : mob_living_basic
{
    // tg: code/modules/antagonists/blood_worm/blood_worm_text_feedback.dm:4
    public override void examining(atom target = null, DmList result = null)
    {
        add_special_examining_messages(target, result);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_text_feedback.dm:7
    [SignalHandler]
    public virtual void on_host_examining(datum source = null, atom target = null, DmList examine_strings = null, DmList examine_overrides = null)
    {
        add_special_examining_messages(target, examine_strings);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_text_feedback.dm:11
    public virtual void add_special_examining_messages(atom target = null, DmList result = null)
    {
        if (!isliving(target) || target == host)
            return;
        mob_living bloodbag = (mob_living)target;
        float cached_blood_volume = Dm.num(bloodbag.get_blood_volume());
        if (cached_blood_volume <= 0)
            return;
        DmList blood_data = Waiting.NoSleep(bloodbag.get_blood_data()) as DmList;
        object synth_content_raw = blood_data?[BLOOD_DATA_SYNTH_CONTENT];
        float synth_content = isnum(synth_content_raw) ? Dm.num(synth_content_raw) : 0; // Otherwise the switch below breaks.
        float normal_content = 1 - synth_content;
        float normal_blood_after = consumed_normal_blood + cached_blood_volume * normal_content;
        float synth_blood_after = Math.Min(consumed_synth_blood + cached_blood_volume * synth_content * synth_blood_efficiency, maximum_synth_blood);
        float total_blood_now = get_consumed_blood();
        float total_blood_after = normal_blood_after + synth_blood_after;
        float potential_gain = total_blood_after - total_blood_now;
        float rounded_volume = Dm.ceil(cached_blood_volume);
        string growth_string = "";
        if (HAS_TRAIT(bloodbag, TRAIT_BLOOD_WORM_HOST))
            growth_string = I18n.T(Tx.but_consuming_it_is_impossible_as_they);
        else if (total_blood_now < Dm.num(cocoon_act?.total_blood_required))
        {
            float rounded_growth = CEILING(potential_gain / Dm.num(cocoon_act.total_blood_required) * 100, 1);
            if (rounded_growth > 0)
                growth_string = I18n.T(Tx.consuming_it_would_contribute_to_your_gr, rounded_growth);
            else
                growth_string = I18n.T(Tx.but_consuming_it_wouldnt_contribute_to_y);
        }
        else if (!(this is mob_living_basic_blood_worm_adult))
            growth_string = I18n.T(Tx.you_are_already_ready_to_mature);
        else
            growth_string = I18n.T(Tx.you_are_already_fully_grown);
        string synth_string = Dm.text("[]%", Dm.ceil(synth_content * 100));
        if (synth_content <= 0)
            synth_string = I18n.T(Tx.not);
        else if (synth_content >= 1)
            synth_string = I18n.T(Tx.fully);
        Dm.append(result, span_notice(I18n.T(Tx.unit_of_blood_blood_is_synthetic, target.p_They(), target.p_have(), rounded_volume, rounded_volume == 1 ? "" : "s", growth_string, target.p_Their(), synth_string)));
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_text_feedback.dm:63
    public virtual string get_info_title() => Dm.text("Worm Health: []%", Dm.round((health / maxHealth) * 100));

    // tg: code/modules/antagonists/blood_worm/blood_worm_text_feedback.dm:66
    public virtual string get_info_desc()
    {
        string dot = "Blood Consumed<br/>";
        dot += Dm.text("- Normal: []u<br/>", Dm.ceil(consumed_normal_blood));
        dot += Dm.text("- Synthetic: []u (MAX: []u)<br/>", Dm.ceil(consumed_synth_blood), maximum_synth_blood);
        dot += Dm.text("- Total: []u<br/>", Dm.ceil(consumed_normal_blood + consumed_synth_blood));
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_text_feedback.dm:73
    public virtual void to_chat_self(object text = null)
    {
        to_chat(Dm.truthy(is_possessing_host) ? host : this, text);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_text_feedback.dm:77
    public virtual void balloon_alert_self(object text = null)
    {
        mob_living self = Dm.truthy(is_possessing_host) ? host : this;
        self.balloon_alert(self, text);
    }
}
