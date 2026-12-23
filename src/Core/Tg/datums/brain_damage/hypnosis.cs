// Translated from tgstation (snapshot 1d99bd7f): code/datums/brain_damage/hypnosis.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_brain_damage_hypnosis;

namespace Anomaly.Core.Tg;

// The syndicate campaign G2 (D316): the hypnosis a trance leaves (the hypnotic flash and grenade): the phrase, its alert, its
// echoes and its highlight in what the victim hears; gaps B1 (D327): the hypnotized antagonist datum with its fixation objective
// (modules/antagonists/hypnotized/hypnotized.cs).

// tg: code/datums/brain_damage/hypnosis.dm:1
public partial class datum_brain_trauma_hypnosis : datum_brain_trauma
{
    // tg: code/datums/brain_damage/hypnosis.dm:15
    public override async DmTask New(params object[] __extra)
    {
        object phrase = Dm.arg(__extra, 0);
        if (!Dm.truthy(phrase))
        {
            qdel(this);
            return;
        }
        hypnotic_phrase = Dm.text("[]", phrase);
        try
        {
            target_phrase = Dm.@new<regex>(Dm.text("(\\b[]\\b)", REGEX_QUOTE(hypnotic_phrase)), "ig");
        }
        catch (System.Exception ex)
        {
            exception e = Dm.exception(ex);
            stack_trace(Dm.text("[] on []:[]", e, e.file, e.line), "code/datums/brain_damage/hypnosis.dm", 24);
            qdel(this);
        }
        await base.New(__extra);
    }

    // tg: code/datums/brain_damage/hypnosis.dm:27
    public override async DmTask<object> on_gain()
    {
        message_admins(Dm.text("[] was hypnotized with the phrase '[]'.", ADMIN_LOOKUPFLW(owner), hypnotic_phrase));
        owner.log_message(Dm.text("was hypnotized with the phrase '[]'.", hypnotic_phrase), LOG_GAME);
        to_chat(owner, span_reallybig(span_hypnophrase(Dm.text("[]", hypnotic_phrase))));
        to_chat(owner, span_notice(Dm.text("[]", pick(Dm.list(
            I18n.T(Tx.something_about_this_sounds_right_for_so),
            I18n.T(Tx.these_words_keep_echoing_in_your_mind),
            I18n.T(Tx.you_feel_a_part_of_your_mind),
            I18n.T(Tx.you_feel_your_thoughts_focusing_on_this),
            I18n.T(Tx.your_head_hurts_but_this_is_all))))));
        to_chat(owner, span_boldwarning(I18n.T(Tx.youve_been_hypnotized_by_this_sentence_y)));
        atom_movable_screen_alert_hypnosis hypno_alert = owner.throw_alert(ALERT_HYPNOSIS, typeof(atom_movable_screen_alert_hypnosis)) as atom_movable_screen_alert_hypnosis;
        await owner.mind.add_antag_datum(typeof(datum_antagonist_hypnotized));
        antagonist = owner.mind.has_antag_datum(typeof(datum_antagonist_hypnotized)) as datum_antagonist_hypnotized;
        antagonist.trauma = this;

        // Add the phrase to objectives
        datum_objective fixation = Dm.@new<datum_objective>();
        fixation.explanation_text = hypnotic_phrase;
        fixation.completed = TRUE;
        antagonist.objectives = Dm.list(fixation);

        if (hypno_alert != null) // throw_alert gives null for a mob that refuses the alert (tg would runtime here)
            hypno_alert.desc = I18n.Kept(Tx.your_mind_seems_to_be_fixated_on, hypnotic_phrase);
        return await base.on_gain();
    }

    // tg: code/datums/brain_damage/hypnosis.dm:54
    public override async DmTask on_lose(object silent = null)
    {
        message_admins(Dm.text("[] is no longer hypnotized with the phrase '[]'.", ADMIN_LOOKUPFLW(owner), hypnotic_phrase));
        owner.log_message(Dm.text("is no longer hypnotized with the phrase '[]'.", hypnotic_phrase), LOG_GAME);
        to_chat(owner, span_userdanger(I18n.T(Tx.you_suddenly_snap_out_of_your_hypnosis, hypnotic_phrase)));
        owner.clear_alert(ALERT_HYPNOSIS);
        await base.on_lose(silent);
        if (antagonist != null)
            antagonist.trauma = null;
        await owner.mind.remove_antag_datum(typeof(datum_antagonist_hypnotized));
        antagonist = null;
    }

    // tg: code/datums/brain_damage/hypnosis.dm:65
    public override async DmTask on_life(object seconds_per_tick = null)
    {
        await base.on_life(seconds_per_tick);
        if (SPT_PROB(1, seconds_per_tick))
        {
            if (prob(50))
            {
                to_chat(owner, span_hypnophrase(Dm.text("<i>...[]...</i>", LOWER_TEXT(hypnotic_phrase))));
            }
            else
            {
                await owner.cause_hallucination(
                    typeof(datum_hallucination_chat),
                    "hypnosis",
                    Dm.named("force_radio", TRUE),
                    Dm.named("specific_message", span_hypnophrase(Dm.text("[]", hypnotic_phrase))));
            }
        }
    }

    // tg: code/datums/brain_damage/hypnosis.dm:78
    public override void handle_hearing(datum source = null, DmList hearing_args = null)
    {
        if (HAS_TRAIT(owner, TRAIT_DEAF) || owner == hearing_args[HEARING_SPEAKER])
            return;
        hearing_args[HEARING_RAW_MESSAGE] = target_phrase.Replace(hearing_args[HEARING_RAW_MESSAGE], span_hypnophrase("$1"));
    }
}
