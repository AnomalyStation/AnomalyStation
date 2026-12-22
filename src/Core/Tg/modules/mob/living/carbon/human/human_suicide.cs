// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/carbon/human/human_suicide.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// Suicide with bare hands, a bit more involved for humans than for other mobs.
// tg: code/modules/mob/living/carbon/human/human_suicide.dm:8
public partial class mob_living_carbon_human : mob_living_carbon
{
    // tg: code/modules/mob/living/carbon/human/human_suicide.dm:3-5  the messages we can dispatch
    private const string HUMAN_BRAIN_DAMAGE_SUICIDE_MESSAGE = "brain damaged message";
    private const string HUMAN_COMBAT_MODE_SUICIDE_MESSAGE = "combat mode message";
    private const string HUMAN_DEFAULT_MODE_SUICIDE_MESSAGE = "default mode message";

    // tg: code/modules/mob/living/carbon/human/human_suicide.dm:8
    public override async DmTask perform_basic_suicide()
    {
        // if no specific item or damage type we want to deal, default to doing the deed with our own bare hands.
        if (Dm.truthy(combat_mode))
            send_applicable_messages(HUMAN_COMBAT_MODE_SUICIDE_MESSAGE);
        else if ((get_organ_by_type(typeof(obj_item_organ_brain)) as obj_item_organ_brain)?.damage >= 75)
            send_applicable_messages(HUMAN_BRAIN_DAMAGE_SUICIDE_MESSAGE);
        else
            send_applicable_messages(HUMAN_DEFAULT_MODE_SUICIDE_MESSAGE);

        await final_checkout();
    }

    /// Any "special" suicide messages are handled by the related item that the mob uses to kill itself. This is just messages for when it's done with the bare hands.
    // tg: code/modules/mob/living/carbon/human/human_suicide.dm:22
    public override void send_applicable_messages(object message_type = null)
    {
        object their = p_their(), them = p_them(), theyre = p_theyre();
        object suicide_message = "";
        switch (message_type)
        {
            case HUMAN_BRAIN_DAMAGE_SUICIDE_MESSAGE: // god damn this message is fucking stupid
                suicide_message = I18n.T("[] pulls both arms outwards in front of [] chest and pumps them behind [] back, repeats this motion in a smaller range of motion down to [] hips two times once more all while sliding [] legs in a faux walking motion, claps [] hands together in front of [] while both [] knees knock together, pumps [] arms downward, pronating [] wrists and abducting [] fingers outward while crossing [] legs back and forth, repeats this motion again two times while keeping [] shoulders low and hunching over, does finger guns with right hand and left hand bent on [] hip while looking directly forward and putting [] left leg forward then crossing [] arms and leaning back a little while bending [] knees at an angle! It looks like [] trying to commit suicide.",
                    this, their, their, their, their, their, them, their, their, their, their, their, their, their, their, their, their, theyre);
                break;
            case HUMAN_COMBAT_MODE_SUICIDE_MESSAGE:
                suicide_message = pick(
                    I18n.T("[] is attempting to bite [] tongue off! It looks like [] trying to commit suicide.", this, their, theyre),
                    I18n.T("[] is holding [] breath! It looks like [] trying to commit suicide.", this, their, theyre),
                    I18n.T("[] is jamming [] thumbs into [] eye sockets! It looks like [] trying to commit suicide.", this, their, their, theyre),
                    I18n.T("[] is twisting [] own neck! It looks like [] trying to commit suicide.", this, their, theyre));
                break;
            case HUMAN_DEFAULT_MODE_SUICIDE_MESSAGE:
                suicide_message = pick(
                    I18n.T("[] is getting too high on life! It looks like [] trying to commit suicide.", this, theyre),
                    I18n.T("[] is high-fiving []self to death! It looks like [] trying to commit suicide.", this, them, theyre),
                    I18n.T("[] is hugging []self to death! It looks like [] trying to commit suicide.", this, them, theyre));
                break;
        }

        visible_message(span_danger(Dm.str(suicide_message)), span_userdanger(Dm.str(suicide_message)), span_hear(Dm.str(get_blind_suicide_message())));
    }

    // tg: code/modules/mob/living/carbon/human/human_suicide.dm:56
    public override void suicide_log(obj_item suicide_tool = null)
    {
        Type suicide_tool_type = suicide_tool?.type;
        DmList suicide_data = null; // log_message() is nullsafe for the data field
        if (suicide_tool != null)
        {
            suicide_data = Dm.list(Dm.kv("suicide tool", suicide_tool_type));
            SSblackbox.record_feedback("tally", "suicide_item", 1, suicide_tool_type);
        }

        investigate_log(Dm.text("has died from committing suicide[].", suicide_tool != null ? Dm.text(" with [] ([])", suicide_tool, suicide_tool_type) : ""), INVESTIGATE_DEATHS);
        log_message(Dm.text("(job: []) committed suicide", Dm.truthy(job) ? job : "None"), LOG_ATTACK, data: suicide_data);
    }
}
