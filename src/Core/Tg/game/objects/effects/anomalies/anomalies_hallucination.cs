// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/effects/anomalies/anomalies_hallucination.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_objects_effects_anomalies_anomalies_hallucination;

namespace Anomaly.Core.Tg;

// The M7 supermatter slice, part 2 (D167): the whole file, the hallucination anomaly, its decoys and the supermatter's (no
// decoys). Its pulses are the hallucination system's (M8 slice G).
// The var blocks are generated (D111).

// tg: code/game/objects/effects/anomalies/anomalies_hallucination.dm:2
public partial class obj_effect_anomaly_hallucination : obj_effect_anomaly
{
    /// Messages sent to people feeling the pulses
    // tg: code/game/objects/effects/anomalies/anomalies_hallucination.dm:11  var/static/list/messages (a type-level static, rules 10.6)
    public static ref DmList messages => ref TgState.Current.obj_effect_anomaly_hallucination__messages;

    // tg: code/game/objects/effects/anomalies/anomalies_hallucination.dm:20
    [DmParams("mapload", "new_lifespan")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = null;
        dot = base.Initialize(mapload, __extra);
        apply_wibbly_filters(this);
        generate_decoys();
        return dot;
    }

    // tg: code/game/objects/effects/anomalies/anomalies_hallucination.dm:25
    public override async DmTask<object> anomalyEffect(object seconds_per_tick = null)
    {
        object dot = null;
        dot = await base.anomalyEffect(seconds_per_tick);
        ticks += Dm.num(seconds_per_tick);
        if (ticks < release_delay)
            return dot;
        ticks -= release_delay;
        if (!isturf(loc))
            return dot;

        await visible_hallucination_pulse(
            center: get_turf(this),
            radius: 5,
            hallucination_duration: 50 * SECONDS,
            hallucination_max_duration: 300 * SECONDS,
            optional_messages: messages);
        return dot;
    }

    // tg: code/game/objects/effects/anomalies/anomalies_hallucination.dm:42
    public override async DmTask detonate()
    {
        if (!isturf(loc))
            return;

        await hallucination_pulse(
            center: get_turf(this),
            radius: 15,
            hallucination_duration: 50 * SECONDS,
            hallucination_max_duration: 300 * SECONDS,
            optional_messages: messages);
    }

    // tg: code/game/objects/effects/anomalies/anomalies_hallucination.dm:54
    public virtual void generate_decoys()
    {
        if (!Dm.truthy(spawn_decoys))
            return;

        foreach (turf floor in Dm.each<turf>(orange(1, this)))
        {
            if (prob(35))
                Dm.@new<obj_effect_anomaly_hallucination_decoy>(floor);
        }
    }
}

// tg: code/game/objects/effects/anomalies/anomalies_hallucination.dm:62
public partial class obj_effect_anomaly_hallucination_decoy : obj_effect_anomaly_hallucination
{
    // tg: code/game/objects/effects/anomalies/anomalies_hallucination.dm:67
    [DmParams("mapload", "new_lifespan")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = null;
        dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_ILLUSORY_EFFECT, INNATE_TRAIT);
        report_text = pick(
            I18n.T(Tx.s_unstable_field_is_fluctuating_along_fr, this),
            I18n.T(Tx.it_doesnt_detect_anything_it_awaits_an),
            I18n.T(Tx.the_interface_displays_what_the_hell, pick(I18n.T(Tx.a_bad_memory_from_your_past), I18n.T(Tx.the_frequency_numbers_in_a_language_you), I18n.T(Tx.the_first_15_digits_of_pi), I18n.T(Tx.yourself_from_behind_angled_at_a_3))),
            I18n.T(Tx.nothing_happens),
            I18n.T(Tx.it_reports_that_you_are_a_huh, pick("moron", "idiot", "cretin", "lowlife", "worthless denthead", "gump")),
            I18n.T(Tx.it_tells_you_to_try_again_because),
            I18n.T(Tx.it_occurs_to_you_that_the_anomaly),
            I18n.T(Tx.its_not_working_you_activate_tool_again),
            I18n.T(Tx.something_happens_you_cant_tell_what_the),
            I18n.T(Tx.what_are_you_even_trying_to_accomplish),
            I18n.T(Tx.someone_behind_you_whispers_the_frequenc),
            I18n.T(Tx.for_a_brief_moment_you_see_yourself),
            I18n.T(Tx.nothing_interesting_happens_are_you_sure),
            I18n.T(Tx.for_a_moment_you_can_feel_your),
            I18n.T(Tx.the_interface_reports_that_you_are_a),
            I18n.T(Tx.you_realize_that_the_formatting_of_this),
            I18n.T(Tx.tool_stares_back_at_you_it_looks),
            I18n.T(Tx.nothing_weird_maybe_tool_must_be_broken),
            I18n.T(Tx.you_activate_tool_you_activate_tool_you)
        );
        return dot;
    }

    // tg: code/game/objects/effects/anomalies/anomalies_hallucination.dm:92
    public override async DmTask<object> anomalyEffect(object seconds_per_tick = null)
    {
        // tg: #ifndef UNIT_TESTS: the production branch (rules 1.7)
        if (SPT_PROB(move_chance, seconds_per_tick))
            await move_anomaly();
        return null;
    }

    // tg: code/game/objects/effects/anomalies/anomalies_hallucination.dm:98
    public override object analyzer_act(mob_living user = null, obj_item tool = null)
    {
        to_chat(user, span_notice(I18n.T(Tx.you_activate, tool, replacetext(report_text, "%TOOL%", Dm.text("[]", tool)))));
        return ITEM_INTERACT_BLOCKING;
    }

    // tg: code/game/objects/effects/anomalies/anomalies_hallucination.dm:102
    public override async DmTask detonate()
    {
        do_sparks(3, source: this);
        return;
    }

    // tg: code/game/objects/effects/anomalies/anomalies_hallucination.dm:106
    public override void generate_decoys()
    {
        return;
    }
}

public sealed partial class TgState
{
    // tg: code/game/objects/effects/anomalies/anomalies_hallucination.dm:11  var/static/list/messages = list(span_warning(...), ...)
    internal DmList obj_effect_anomaly_hallucination__messages = Dm.list(
        span_warning("You feel your conscious mind fall apart!"),
        span_warning("Reality warps around you!"),
        span_warning("Something's whispering around you!"),
        span_warning("You are going insane!"));
}
