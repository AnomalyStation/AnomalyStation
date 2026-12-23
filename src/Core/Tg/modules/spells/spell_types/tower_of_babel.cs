// Translated from tgstation (snapshot 1d99bd7f): code/modules/spells/spell_types/tower_of_babel.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_spells_spell_types_tower_of_babel;

namespace Anomaly.Core.Tg;

// tg: code/modules/spells/spell_types/tower_of_babel.dm:1
public partial class datum_controller_global_vars
{
    public datum_tower_of_babel tower_of_babel;
}

// tg: code/modules/spells/spell_types/tower_of_babel.dm:5
public partial class datum_tower_of_babel : datum
{
    // tg: code/modules/spells/spell_types/tower_of_babel.dm:5
    [DmParams("badmin")]
    public override async DmTask New(params object[] __extra)
    {
        var badmin = Dm.arg(__extra, 0) as mob;
        if (badmin != null)
        {
            message_admins(Dm.text("[] has stricken the station with the Tower of Babel!", ADMIN_LOOKUPFLW(badmin)));
            log_admin(Dm.text("[] used the Tower of Babel.", key_name(badmin)));
            badmin.log_message("has stricken the station with the Tower of Babel!", LOG_GAME);
        }
        RegisterSignal(SSdcs, COMSIG_GLOB_CREWMEMBER_JOINED, nameof(handle_new_player));
        deadchat_broadcast(Dm.text("The [] has stricken the station, people will struggle to communicate.", span_name("Tower of Babel")), message_type: DEADCHAT_ANNOUNCEMENT);
        foreach (var target in Dm.each<mob_living_carbon>(GLOB.player_list))
        {
            if (target.mind == null)
                continue;
            if (Dm.truthy(target.mind.has_antag_datum(typeof(datum_antagonist_wizard))) && badmin == null)
            {
                target.grant_all_languages(source: LANGUAGE_BABEL);
                ADD_TRAIT(target.mind, TRAIT_TOWER_OF_BABEL, MAGIC_TRAIT);
                to_chat(target, span_reallybig(span_hypnophrase(I18n.T(Tx.you_feel_a_magical_force_improving_your))));
                continue;
            }
            if (target.stat == DEAD)
                continue;
            var curse_turf = get_turf(target) as turf;
            if (curse_turf != null && !Dm.truthy(is_station_level(curse_turf.z)) && badmin == null)
                continue;
            await curse_of_babel(target);
        }
    }

    // tg: code/modules/spells/spell_types/tower_of_babel.dm:32
    public override object Destroy(float? force = null)
    {
        object dot = base.Destroy(force);
        UnregisterSignal(SSdcs, COMSIG_GLOB_CREWMEMBER_JOINED);
        foreach (var target in Dm.each<mob_living_carbon>(GLOB.player_list))
            cure_curse_of_babel(target);
        return dot;
    }

    // tg: code/modules/spells/spell_types/tower_of_babel.dm:40
    [SignalHandler]
    public void handle_new_player(datum source, mob_living new_crewmember, object rank)
    {
        Waiting.Detach(curse_of_babel(new_crewmember as mob_living_carbon));
    }
}

public static partial class GlobalProcs
{
    // tg: code/modules/spells/spell_types/tower_of_babel.dm:60
    public static void cure_curse_of_babel(mob_living_carbon to_cure = null)
    {
        if (to_cure?.mind != null && HAS_TRAIT_FROM(to_cure.mind, TRAIT_TOWER_OF_BABEL, TRAUMA_TRAIT))
            to_cure.remove_status_effect(typeof(datum_status_effect_tower_of_babel_magical));
    }
}

public partial class client
{
    // tg: code/modules/spells/spell_types/tower_of_babel.dm:72
    public virtual async DmTask tower_of_babel()
    {
        if (!Dm.truthy(SSticker.HasRoundStarted()))
        {
            await tgui_alert(usr, "The game hasn't started yet!");
            return;
        }
        GLOB.tower_of_babel = (datum_tower_of_babel)await Dm.new_async(typeof(datum_tower_of_babel), usr);
    }

    // tg: code/modules/spells/spell_types/tower_of_babel.dm:79
    public virtual void tower_of_babel_undo()
    {
        if (GLOB.tower_of_babel == null)
            return;
        message_admins(Dm.text("[] has cured the station from the effects of Tower of Babel!", ADMIN_LOOKUPFLW(usr)));
        log_admin(Dm.text("[] has cured the station from the effects of Tower of Babel.", key_name(usr)));
        usr.log_message("has cured the station from the effects of Tower of Babel!", LOG_GAME);
        deadchat_broadcast(Dm.text("The [] has been cured, people will now communicate normally.", span_name("Tower of Babel")), message_type: DEADCHAT_ANNOUNCEMENT);
        qdel(GLOB.tower_of_babel);
        GLOB.tower_of_babel = null;
    }
}
