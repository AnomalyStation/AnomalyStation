// Translated from tgstation (snapshot 1d99bd7f): code/modules/shuttle/mobile_port/variants/battlecruiser_starfury.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using Tx = Anomaly.Core.Tg.Texts.modules_shuttle_mobile_port_variants_battlecruiser_starfury;

namespace Anomaly.Core.Tg;

// The whole file but the docking ports, shuttle consoles and the map template, which are generated types with no hand code: the
// summoning proc the battlecruiser coordinates card calls.

public static partial class GlobalProcs
{
    /*
     * Summons the SBC Starfury, a large syndicate battlecruiser, in Deep Space.
     * It can be piloted into the station's area.
     */
    // tg: code/modules/shuttle/mobile_port/variants/battlecruiser_starfury.dm:136
    public static async DmTask summon_battlecruiser(datum_team_battlecruiser team = null)
    {
        DmList candidates = await SSpolling.poll_ghost_candidates(I18n.T(Tx.do_you_wish_to_be_considered_for, span_notice(I18n.T(Tx.battlecruiser_crew))), check_jobban: ROLE_TRAITOR, alert_pic: typeof(obj_machinery_sleeper_syndie), role_name_text: I18n.T(Tx.battlecruiser_crew)) as DmList ?? Dm.list();
        shuffle_inplace(candidates);

        var ship = SSmapping.map_templates["battlecruiser_starfury.dmm"] as datum_map_template;
        float x = rand(TRANSITIONEDGE, world.maxx - TRANSITIONEDGE - ship.width);
        float y = rand(TRANSITIONEDGE, world.maxy - TRANSITIONEDGE - ship.height);
        float? z = OpenSpace.EmptyLevel() ?? SSmapping.empty_space?.z_value; // DEVIATION(DV2058): with open space round the station, a level far over or under it
        if (z == null)
            throw Dm.CRASH("Battlecruiser found no empty space level to load in!", "code/modules/shuttle/mobile_port/variants/battlecruiser_starfury.dm", 144);

        var battlecruiser_loading_turf = locate(x, y, z.Value) as turf;
        if (battlecruiser_loading_turf == null)
            throw Dm.CRASH("Battlecruiser found no turf to load in!", "code/modules/shuttle/mobile_port/variants/battlecruiser_starfury.dm", 148);

        if (!Dm.truthy(await ship.load(battlecruiser_loading_turf)))
            throw Dm.CRASH("Loading battlecruiser ship failed!", "code/modules/shuttle/mobile_port/variants/battlecruiser_starfury.dm", 151);

        if (team == null)
        {
            team = await Dm.new_async<datum_team_battlecruiser>();
            var nuke = Dm.locate<obj_machinery_nuclearbomb_selfdestruct>(SSmachines.get_machines_by_type(typeof(obj_machinery_nuclearbomb_selfdestruct)));
            if (Dm.eq(nuke.r_code, NUKE_CODE_UNSET))
                nuke.r_code = random_nukecode();
            team.nuke = nuke;
            team.update_objectives();
        }

        foreach (turf spawned_turf in Dm.each<turf>(ship.get_affected_turfs(battlecruiser_loading_turf) as DmList))
        {
            foreach (obj_effect_mob_spawn_ghost_role_human_syndicate_battlecruiser spawner in Dm.each<obj_effect_mob_spawn_ghost_role_human_syndicate_battlecruiser>(spawned_turf.contents))
            {
                spawner.antag_team = team;
                if (Dm.length(candidates) > 0)
                {
                    var our_candidate = candidates[1] as mob;
                    spawner.create_from_ghost(our_candidate as mob_dead_observer);
                    Dm.append(ref spawner.antag_team.players_spawned, our_candidate.ckey);
                    candidates.Remove(our_candidate);
                    notify_ghosts(
                        I18n.T(Tx.the_battlecruiser_has_an_object_of_inter, our_candidate),
                        source: our_candidate);
                }
                else
                {
                    notify_ghosts(
                        I18n.T(Tx.the_battlecruiser_has_an_object_of_inter, spawner),
                        source: spawner);
                }
            }
        }

        priority_announce(I18n.T(Tx.unidentified_armed_ship_detected_near_th));
    }
}
