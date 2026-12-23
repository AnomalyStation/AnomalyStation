// Translated from tgstation (snapshot 1d99bd7f): code/datums/mood_events/drink_events.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_mood_events_drink_events;

namespace Anomaly.Core.Tg;

// Gaps MS1 (D333, D339): the whole file. The var blocks are generated (D111).

// tg: code/datums/mood_events/drink_events.dm:1
public partial class datum_mood_event_drunk : datum_mood_event
{
    // tg: code/datums/mood_events/drink_events.dm:7
    [DmParams("drunkness")]
    public override async DmTask add_effects(params object[] __extra)
    {
        object drunkness = Dm.arg(__extra, 0);
        update_change(Dm.num_or_null(drunkness));
        if (!ishuman(owner))
            return;
        mob_living_carbon_human human_owner = owner as mob_living_carbon_human;
        blush_overlay = await human_owner.give_emote_overlay(typeof(datum_bodypart_overlay_simple_emote_blush)) as datum_bodypart_overlay_simple_emote;
    }

    /// Updates the description and value of the moodlet according to the passed drunkness value
    /// (Does not add to or remove from the current level - it will sets it directly to the new value)
    // tg: code/datums/mood_events/drink_events.dm:16
    public virtual void update_change(float? drunkness = null)
    {
        drunkness ??= 0;
        float old_mood = mood_change;
        float sw__1 = Dm.num(drunkness);
        if (sw__1 >= 0 && sw__1 <= 30)
        {
            mood_change = 3;
            description = I18n.T(Tx.everything_just_feels_better_after_a_dri);
        }
        else if (sw__1 >= 30 && sw__1 <= 45)
        {
            mood_change = 4;
            description = I18n.T(Tx.is_it_getting_hotter_or_is_it);
        }
        else if (sw__1 >= 45 && sw__1 <= 60)
        {
            mood_change = 5;
            description = I18n.T(Tx.who_keeps_moving_the_floor_im_going);
        }
        else if (sw__1 >= 60 && sw__1 <= 90)
        {
            mood_change = 6;
            description = I18n.T(Tx.im_noooot_drunk_youre_drunk_in_fact);
        }
        else if (sw__1 >= 90)
        {
            mood_change = 3; // crash out
            description = I18n.T(Tx.youre_my_bessst_frien_you_and_me);
        }
        if (Dm.truthy(LAZYACCESS(owner.personalities, typeof(datum_personality_teetotal)))) // HAS_PERSONALITY (__DEFINES/mood.dm:109)
        {
            mood_change *= -1.5f;
            description = I18n.T(Tx.i_dont_like_drinking_it_makes_me);
        }
        if (Dm.truthy(LAZYACCESS(owner.personalities, typeof(datum_personality_bibulous))))
            mood_change *= 1.5f;
        if (old_mood != mood_change)
            owner.mob_mood.update_mood();
    }

    // tg: code/datums/mood_events/drink_events.dm:42
    public override void remove_effects()
    {
        QDEL_NULL(ref blush_overlay);
    }
}
