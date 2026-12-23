// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/lunatic_track.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_lunatic_track;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/lunatic_track.dm:1
public partial class datum_action_cooldown_lunatic_track : datum_action_cooldown
{
    // tg: code/modules/antagonists/heretic/magic/lunatic_track.dm:11
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        if (!IS_LUNATIC(grant_to))
            return null;
        return await base.Grant(grant_to, __extra);
    }

    // tg: code/modules/antagonists/heretic/magic/lunatic_track.dm:16
    public override async DmTask<object> Activate(atom target = null)
    {
        var lunatic_datum = (owner as mob)?.mind?.has_antag_datum(typeof(datum_antagonist_lunatic)) as datum_antagonist_lunatic;
        var ascended_heretic = lunatic_datum?.ascended_body;
        if (ascended_heretic == null)
        {
            owner.balloon_alert(owner, I18n.T(Tx.what_cruel_fate_your_master_is_gone));
            StartCooldown(1 * SECONDS);
            return FALSE;
        }
        playsound(owner, Dm.resource("sound/effects/singlebeat.ogg"), 50, TRUE, SILENCED_SOUND_EXTRARANGE);
        owner.balloon_alert(owner, get_balloon_message(ascended_heretic));

        if (Dm.eq(ascended_heretic.stat, DEAD))
            to_chat(owner, span_mansus(I18n.T(Tx.is_dead_weep_for_the_lie_has, ascended_heretic)));

        StartCooldown();
        await DmTask.CompletedTask;
        return TRUE;
    }

    /// Gets the balloon message for the heretic we are tracking.
    // tg: code/modules/antagonists/heretic/magic/lunatic_track.dm:33
    public virtual string get_balloon_message(mob_living_carbon_human tracked_mob = null)
    {
        string balloon_message = generate_balloon_message(tracked_mob);
        if (Dm.eq(tracked_mob.stat, DEAD))
            balloon_message = I18n.T(Tx.theyre_dead) + balloon_message;

        return balloon_message;
    }

    /// Create the text for the balloon message
    // tg: code/modules/antagonists/heretic/magic/lunatic_track.dm:41
    public virtual string generate_balloon_message(mob_living_carbon_human tracked_mob = null)
    {
        string balloon_message;
        turf their_turf = get_turf(tracked_mob);
        turf our_turf = get_turf(owner);
        float their_z = their_turf?.z ?? 0;
        float our_z = our_turf?.z ?? 0;

        float dist = get_dist(our_turf, their_turf);
        object dir = get_dir(our_turf, their_turf);

        if (dist <= 15)
            balloon_message = I18n.T(Tx.very_near, dir2text(dir));
        else if (dist <= 31)
            balloon_message = I18n.T(Tx.near, dir2text(dir));
        else if (dist <= 127)
            balloon_message = I18n.T(Tx.far, dir2text(dir));
        else
            balloon_message = I18n.T(Tx.very_far);

        // Early returns here if we don't need to tell them the z-levels
        if (our_z == their_z)
            return balloon_message;

        if (Dm.truthy(is_mining_level(their_z)))
            return I18n.T(Tx.on_lavaland);

        if (Dm.truthy(is_away_level(their_z)) || Dm.truthy(is_secret_level(their_z)))
            return I18n.T(Tx.beyond_the_gateway);

        // We already checked if they are on lavaland or gateway, so if they arent there or on the station we can early return
        if (!Dm.truthy(is_station_level(their_z)))
            return I18n.T(Tx.on_another_plane);

        // They must be on station because we have checked every other z-level, and since we arent on station we should go there
        if (!Dm.truthy(is_station_level(our_z)))
            return I18n.T(Tx.on_station);

        if (our_z > their_z)
            return I18n.T(Tx.below_you);

        if (our_z < their_z)
            return I18n.T(Tx.above_you);

        return balloon_message;
    }
}
