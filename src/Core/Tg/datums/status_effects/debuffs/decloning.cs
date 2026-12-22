// Translated from tgstation (snapshot 1d99bd7f): code/datums/status_effects/debuffs/decloning.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/datums/status_effects/debuffs/decloning.dm:4
public partial class datum_status_effect_decloning : datum_status_effect
{
    // tg: code/datums/status_effects/debuffs/decloning.dm:2  #define MUTADONE_HEAL 1
    /// The amount of mutadone we can process for strike recovery at once.
    private const int MUTADONE_HEAL = 1;

    // tg: code/datums/status_effects/debuffs/decloning.dm:13
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        if (Dm.truthy(owner.has_reagent(typeof(datum_reagent_medicine_mutadone))))
            return FALSE;
        to_chat(owner, span_userdanger(I18n.T("You've noticed your body has begun deforming. This can't be good.")));
        return TRUE;
    }

    // tg: code/datums/status_effects/debuffs/decloning.dm:19
    public override async DmTask<object> on_remove()
    {
        if (!QDELETED(owner)) // bigger problems to worry about
            owner.remove_movespeed_modifier(typeof(datum_movespeed_modifier_decloning));
        return null;
    }

    // tg: code/datums/status_effects/debuffs/decloning.dm:23
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        float spt = Dm.num(seconds_between_ticks);
        if (Dm.truthy(owner.has_reagent(typeof(datum_reagent_medicine_mutadone), MUTADONE_HEAL * spt)))
        {
            float strike_restore = MUTADONE_HEAL * spt;

            if (strikes_left <= 50 && strikes_left + strike_restore > 50)
            {
                to_chat(owner, span_notice(I18n.T("Controlling your muscles feels easier now.")));
                owner.remove_movespeed_modifier(typeof(datum_movespeed_modifier_decloning));
            }
            else if (SPT_PROB(5, spt))
                to_chat(owner, span_warning(I18n.T("Your body is growing and shifting back into place.")));

            strikes_left = min(strikes_left + strike_restore, 100);

            await ((datum_reagents)owner.reagents).remove_reagent(typeof(datum_reagent_medicine_mutadone), MUTADONE_HEAL * spt);

            if (strikes_left == 100)
                qdel(this);

            return null;
        }

        if (!SPT_PROB(5, spt))
            return null;

        float strike_reduce = 3;
        if (strikes_left > 50 && strikes_left - strike_reduce <= 50)
        {
            to_chat(owner, span_danger(I18n.T("You're having a hard time controlling your muscles.")));
            await owner.add_movespeed_modifier(typeof(datum_movespeed_modifier_decloning));
        }

        strikes_left = max(strikes_left - strike_reduce, 0);

        if (prob(50))
            to_chat(owner, span_danger((string)pick(
                I18n.T("Your body is giving in."),
                I18n.T("You feel some muscles twitching."),
                I18n.T("Your skin feels sandy."),
                I18n.T("You feel your limbs shifting around."))));
        else if (prob(33))
        {
            to_chat(owner, span_danger(I18n.T("You are twitching uncontrollably.")));
            await owner.set_jitter_if_lower(30 * SECONDS);
        }

        if (strikes_left == 0)
        {
            owner.visible_message(span_danger(I18n.T("[]'s skin turns to dust!", owner)), span_boldwarning(I18n.T("Your skin turns to dust!")));
            await owner.dust();
        }
        return null;
    }

    // tg: code/datums/status_effects/debuffs/decloning.dm:66
    public override object get_examine_text(mob examiner = null)
    {
        // DM's `switch` ranges leave the gaps between whole numbers unmatched, where tg shows nothing for that moment
        if (strikes_left >= 68 && strikes_left <= 100)
            return span_warning(I18n.T("[] body looks a bit deformed.", owner.p_Their()));
        if (strikes_left >= 34 && strikes_left <= 67)
            return span_warning(I18n.T("[] body looks <b>very</b> deformed.", owner.p_Their()));
        if (strikes_left <= 33)
            return span_boldwarning(I18n.T("[] body looks severely deformed!", owner.p_Their()));
        return null;
    }
}
