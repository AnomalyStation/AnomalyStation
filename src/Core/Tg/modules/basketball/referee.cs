// Translated from tgstation (snapshot 1d99bd7f): code/modules/basketball/referee.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_basketball_referee;

namespace Anomaly.Core.Tg;

// The referee's "Call foul" whistle action: a click-targeted action that puts a human within seven tiles into a five second timestop.
// The whistle mask itself is var-only (its action list and slots are generated).

// should be /datum/action/item_action but it doesn't support InterceptClickOn()
// tg: code/modules/basketball/referee.dm:9
public partial class datum_action_innate_timeout : datum_action_innate
{
    // tg: code/modules/basketball/referee.dm:18
    public override async DmTask<object> InterceptClickOn(mob_living clicker = null, object @params = null, atom clicked_on = null)
    {
        turf clicker_turf = get_turf(clicker) as turf;
        if (clicker_turf == null)
            return FALSE;

        if (clicked_on is not mob_living_carbon_human || Dm.num(get_dist(clicker, clicked_on)) > 7)
            return FALSE;

        if (clicked_on == clicker) // can't call a foul on yourself
            return FALSE;

        if (world.time < whistle_cooldown_minigame) // COOLDOWN_FINISHED (__DEFINES/cooldowns.dm), inline (rules 11.1 (a))
        {
            clicker.balloon_alert(clicker, I18n.T(Tx.cant_cast_for_seconds, (whistle_cooldown_minigame - world.time) * 0.1f));
            unset_ranged_ability(clicker);
            return FALSE;
        }

        return await base.InterceptClickOn(clicker, @params, clicked_on);
    }

    // tg: code/modules/basketball/referee.dm:35
    public override async DmTask<object> do_ability(mob_living clicker = null, atom clicked_on = null)
    {
        mob_living_carbon_human target = clicked_on as mob_living_carbon_human;
        await clicker.say(I18n.T(Tx.foul_by, target), forced: "whistle");
        playsound(clicker, Dm.resource("sound/items/whistle/whistle.ogg"), 30, FALSE, 4);

        Dm.@new<obj_effect_timestop>(get_turf(target), 0, 5 * SECONDS, Dm.list(clicker), TRUE, TRUE);

        whistle_cooldown_minigame = world.time + 1 * MINUTES; // COOLDOWN_START
        unset_ranged_ability(clicker);

        to_chat(target, span_bold(I18n.T(Tx.has_given_you_a_timeout_for_a, clicker)));
        to_chat(clicker, span_bold(I18n.T(Tx.you_put_in_a_timeout, target)));
        return TRUE;
    }
}
