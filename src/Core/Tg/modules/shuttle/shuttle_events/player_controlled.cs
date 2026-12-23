// Translated from tgstation (snapshot 1d99bd7f): code/modules/shuttle/shuttle_events/player_controlled.dm, humans.dm, projectile.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_shuttle_shuttle_events_player_controlled;

namespace Anomaly.Core.Tg;

///Mobs spawned with this one are automatically player controlled, if possible
// tg: code/modules/shuttle/shuttle_events/player_controlled.dm:2
public partial class datum_shuttle_event_simple_spawner_player_controlled
{
    // tg: code/modules/shuttle/shuttle_events/player_controlled.dm:12
    public override void spawn_movable(object spawn_type = null)
    {
        if (ispath(spawn_type, typeof(mob_living)))
            Waiting.Detach(try_grant_ghost_control(spawn_type));
        else
            base.spawn_movable(spawn_type);
    }

    /// Attempt to grant control of a mob to ghosts before spawning it in. if spawn_anyway_if_no_player = TRUE, we spawn the mob even if there's no ghosts
    // tg: code/modules/shuttle/shuttle_events/player_controlled.dm:19
    public virtual async DmTask try_grant_ghost_control(object spawn_type = null)
    {
        var new_mob = (mob_living)Dm.@new((Type)spawn_type, null);
        ADD_TRAIT(new_mob, TRAIT_STASIS, GetType());
        post_spawn(new_mob);
        var chosen_one = await SSpolling.poll_ghost_candidates(
            I18n.T(Tx.warning_you_will_not_be_able_to, ghost_alert_string),
            check_jobban: role_type,
            poll_time: 10 * SECONDS,
            alert_pic: new_mob,
            role_name_text: I18n.T(Tx.shot_at_shuttle),
            amount_to_pick: 1) as mob;
        // tg's precedence reads (no one && !anyway) || !isdead(chosen): with no ghost the mob is always deleted, even with
        // spawn_anyway_if_no_player; kept as tg runs it
        if (chosen_one == null && !Dm.truthy(spawn_anyway_if_no_player) || !isdead(chosen_one)) //we can get sniped if there's multiple spawns, so check if dead
        {
            qdel(new_mob);
            return;
        }
        await new_mob.forceMove(get_turf(get_spawn_turf()));
        REMOVE_TRAIT(new_mob, TRAIT_STASIS, GetType());
        new_mob.ckey = chosen_one?.ckey;
    }
}

// tg: code/modules/shuttle/shuttle_events/player_controlled.dm:50
public partial class datum_shuttle_event_simple_spawner_player_controlled_carp
{
    // tg: code/modules/shuttle/shuttle_events/player_controlled.dm:68
    [DmParams("port")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);

        DmList spawning_list_copy = spawning_list.Copy();
        spawning_list.Cut();
        for (float i = 1; i <= max_carp_spawns; i++)
        {
            object picked = pick_weight(spawning_list_copy);
            spawning_list[picked] = Dm.num(spawning_list[picked]) + 1;
        }
    }
}

/// Human spawning events, with the ability to give them outfits!
// tg: code/modules/shuttle/shuttle_events/humans.dm:2
public partial class datum_shuttle_event_simple_spawner_player_controlled_human
{
    // tg: code/modules/shuttle/shuttle_events/humans.dm:6
    public override void post_spawn(atom_movable spawnee = null)
    {
        base.post_spawn(spawnee);

        if (ishuman(spawnee))
            prepare_human((mob_living_carbon_human)spawnee);
    }

    // tg: code/modules/shuttle/shuttle_events/humans.dm:12
    public virtual void prepare_human(mob_living_carbon_human human)
    {
        Waiting.NoSleep(human.equipOutfit(Dm.@new(outfit)));
    }
}

// tg: code/modules/shuttle/shuttle_events/humans.dm:40
public partial class datum_shuttle_event_simple_spawner_player_controlled_human_greytide_interns
{
    // tg: code/modules/shuttle/shuttle_events/humans.dm:48
    public override object activate()
    {
        object dot = base.activate();

        minor_announce(I18n.T(Tx.were_sending_you_our_bravest_interns_ple),
            title: I18n.T(Tx.emergency_shuttle), alert: TRUE);
        return dot;
    }
}

/// Spawn projectiles towards the shuttle
// tg: code/modules/shuttle/shuttle_events/projectile.dm:2
public partial class datum_shuttle_event_simple_spawner_projectile
{
    // tg: code/modules/shuttle/shuttle_events/projectile.dm:6
    public override void post_spawn(atom_movable spawnee = null)
    {
        base.post_spawn(spawnee);

        if (isprojectile(spawnee))
        {
            var pew = (obj_projectile)spawnee;
            float angle = Dm.num(dir2angle(REVERSE_DIR(port.preferred_direction))) + rand(-angle_spread, angle_spread);
            Waiting.NoSleep(pew.fire(angle));
        }
    }
}
