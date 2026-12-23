// Translated from tgstation (snapshot 1d99bd7f): code/game/machinery/wishgranter.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_machinery_wishgranter;

namespace Anomaly.Core.Tg;

// The wish granter of the cube ruin: the first touch makes it stir, the second speaks the wish, and its one charge turns a
// crewman who is not yet an antagonist into its avatar.

// tg: code/game/machinery/wishgranter.dm:1
public partial class obj_machinery_wish_granter : obj_machinery
{
    // tg: code/game/machinery/wishgranter.dm:13
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_hand(user, modifiers, __extra);
        if (Dm.truthy(dot))
            return dot;
        if (charges <= 0)
        {
            to_chat(user, span_boldnotice(I18n.T(Tx.the_wish_granter_lies_silent)));
            return dot;
        }

        else if (!ishuman(user))
        {
            to_chat(user, span_boldnotice(I18n.T(Tx.you_feel_a_dark_stirring_inside_of)));
            return dot;
        }

        else if (Dm.truthy(user.is_antag()))
        {
            to_chat(user, span_boldnotice(I18n.T(Tx.even_to_a_heart_as_dark_as)));
        }

        else if (!Dm.truthy(insisting))
        {
            to_chat(user, span_boldnotice(I18n.T(Tx.your_first_touch_makes_the_wish_granter)));
            insisting++;
        }

        else
        {
            to_chat(user, span_boldnotice(I18n.T(Tx.you_speak_the_wish_granter_answers, pick(
                I18n.T(Tx.i_want_the_station_to_disappear),
                I18n.T(Tx.humanity_is_corrupt_mankind_must_be_dest),
                I18n.T(Tx.i_want_to_be_rich),
                I18n.T(Tx.i_want_to_rule_the_world),
                I18n.T(Tx.i_want_immortality)))));
            to_chat(user, span_boldnotice(I18n.T(Tx.your_head_pounds_for_a_moment_before)));

            charges--;
            insisting = 0;

            await user.mind.add_antag_datum(typeof(datum_antagonist_wishgranter));

            to_chat(user, span_warning(I18n.T(Tx.you_have_a_very_bad_feeling_about)));
        }

        return dot;
    }
}
