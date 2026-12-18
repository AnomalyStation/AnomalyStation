// Translated from tgstation (snapshot 1d99bd7f): code/__HELPERS/paths/sssp.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Single source shortest path: a path map is a flow map from every turf reachable from a start turf to the turf one step closer to it,
// built breadth first by SSpathfinder. The swarmed pathfind and the admin's Pathmap Test read it.
// DEVIATION(DV1390): compare_against_args compares the map's own pass info against the argument (tg compares the argument with itself, so any pass info matched).

/// Datum that describes the shortest path between a source turf and any turfs within a distance
// tg: code/__HELPERS/paths/sssp.dm:3
public partial class datum_path_map : datum
{
    // tg: code/__HELPERS/paths/sssp.dm:1
    private const float FLOW_PATH_END = 1;

    /// Our starting turf, the location this map feeds into
    // tg: code/__HELPERS/paths/sssp.dm:10
    public turf start;

    /// Gets a list of turfs reachable by this path_map from the distance first to the distance second, both inclusive
    /// first > second or first < second are both respected, and the return order will reflect the arg order
    /// We return a list of turf -> distance, or null if we error
    // tg: code/__HELPERS/paths/sssp.dm:29
    // DEVIATION(DV1391): the bounds are compared with the distances, as the comment says (tg compares them with the list index)
    public virtual DmList turfs_in_range(float first = 0, float second = 0)
    {
        DmList hand_back = Dm.list();
        DmList distances = this.distances;
        float smaller = min(first, second);
        float larger = max(first, second);
        float largest_dist = Dm.num(distances[length(distances)]);
        if (smaller < 0 || larger < 0 || largest_dist < larger || largest_dist < smaller)
            return null;
        if (first == smaller)
        {
            for (float i = 1, i__end = length(distances); i <= i__end; i++)
            {
                if (Dm.num(distances[i]) > larger)
                    break;
                if (Dm.num(distances[i]) >= smaller)
                    hand_back[next_closest[i]] = distances[i];
            }
        }
        else
        {
            for (float i = length(distances); i >= 1; i--)
            {
                if (Dm.num(distances[i]) < smaller)
                    break;
                if (Dm.num(distances[i]) <= larger)
                    hand_back[next_closest[i]] = distances[i];
            }
        }
        return hand_back;
    }

    /**
     * Takes a turf to path to, returns the shortest path to it at the time of this datum's creation
     *
     * skip_first - If we should drop the first step in the path. Used to avoid stepping where we already are
     * min_target_dist - How many, if any, turfs off the end of the path should we drop?
     */
    // tg: code/__HELPERS/paths/sssp.dm:54
    public virtual DmList get_path_to(turf path_to = null, float? skip_first = null, float? min_target_dist = null)
    {
        return generate_path(path_to, skip_first, min_target_dist);
    }

    /**
     * Takes a turf to start from, returns a path to the source turf of this datum
     *
     * skip_first - If we should drop the first step in the path. Used to avoid stepping where we already are
     * min_target_dist - How many, if any, turfs off the end of the path should we drop?
     */
    // tg: code/__HELPERS/paths/sssp.dm:63
    public virtual DmList get_path_from(turf path_from = null, float? skip_first = null, float? min_target_dist = null)
    {
        return generate_path(path_from, skip_first, min_target_dist, TRUE);
    }

    /**
     * Takes a turf to use as the other end, returns the path between the source node and it
     *
     * skip_first - If we should drop the first step in the path. Used to avoid stepping where we already are
     * min_target_dist - How many, if any, turfs off the end of the path should we drop?
     * reverse - If true, "reverses" the path generated. You'd want to use this for generating a path to the source node itself
     */
    // tg: code/__HELPERS/paths/sssp.dm:73
    public virtual DmList generate_path(turf other_end = null, float? skip_first = null, float? min_target_dist = null, float? reverse = null)
    {
        skip_first ??= FALSE;
        min_target_dist ??= 0;
        reverse ??= FALSE;
        DmList path = Dm.list();
        object next_turf = other_end;
        // Cache for sonic speed
        DmList next_closest = this.next_closest;
        while (next_turf != null && !Dm.eq(next_turf, FLOW_PATH_END))
        {
            Dm.append(ref path, next_turf);
            next_turf = next_closest[next_turf]; // We take the first entry cause that's the turf
        }

        // This makes sense from a consumer level, I hate double negatives too I promise
        if (!Dm.truthy(reverse))
            path = reverseList(path) as DmList;
        if (Dm.truthy(skip_first) && length(path) > 0)
            path.Cut(1, 2);
        if (Dm.truthy(min_target_dist))
            path.Cut(length(path) + 1 - min_target_dist.Value, length(path) + 1);
        return path;
    }

    /// Shows the distances as text on the turfs and tints them for a moment
    // tg: code/__HELPERS/paths/sssp.dm:98
    public virtual void display(float? delay = null)
    {
        delay ??= 10 * SECONDS;
        for (float index = 1, index__end = length(distances); index <= index__end; index++)
        {
            turf next_turf = next_closest[index] as turf;
            next_turf.maptext = Dm.text("[]", distances[index]);
            next_turf.color = COLOR_NAVY;
            animate(next_turf, Dm.named("color", null), Dm.named("time", delay));
            animate(Dm.named("maptext", ""), Dm.named("time", world.tick_lag));
        }
    }

    /// Copies the passed in path_map into this datum
    /// Saves some headache with updating refs if we want to modify a path_map
    // tg: code/__HELPERS/paths/sssp.dm:108
    public virtual void copy_from(datum_path_map read_from = null)
    {
        // Copy all the relevant vars over. NOT any of the timer stuff, we want them to still count
        next_closest = read_from.next_closest;
        distances = read_from.distances;
        start = read_from.start;
        pass_info = read_from.pass_info;
        pass_space = read_from.pass_space;
        avoid = read_from.avoid;
    }

    /// Returns true if the passed in pass_map's pass logic matches ours
    /// False otherwise
    // tg: code/__HELPERS/paths/sssp.dm:121
    public virtual object compare_against(datum_path_map map = null)
    {
        return compare_against_args(map.pass_info, map.start, map.pass_space, map.avoid);
    }

    /// Returns true if the passed in pass_info and start/pass_space/avoid match ours
    /// False otherwise
    // tg: code/__HELPERS/paths/sssp.dm:126
    public virtual object compare_against_args(datum_can_pass_info pass_info = null, turf start = null, object pass_space = null, turf avoid = null)
    {
        if (this.start != start)
            return FALSE;
        if (!Dm.eq(this.pass_space, pass_space))
            return FALSE;
        if (this.avoid != avoid)
            return FALSE;

        return this.pass_info.compare_against(pass_info);
    }

    /// Returns a new /datum/pathfind/sssp based off our settings
    /// Will have an invalid source mob, no max distance, and no ending callback
    // tg: code/__HELPERS/paths/sssp.dm:140
    public virtual datum_pathfind_sssp settings_to_path()
    {
        datum_pathfind_sssp based_on_what = Dm.@new<datum_pathfind_sssp>();
        based_on_what.setup_from_canpass(pass_info, start, INFINITY, pass_space, avoid, null);
        return based_on_what;
    }

    /// Expands this pathmap to cover a new range, assuming the arg is greater then the current range
    /// Returns true if this succeeded or was not required, false otherwise
    // tg: code/__HELPERS/paths/sssp.dm:150
    public virtual async DmTask<object> expand(float new_range = 0)
    {
        DmList working_distances = distances;
        float working_index = length(working_distances);
        float max_dist = Dm.num(working_distances[length(working_distances)]);
        if (new_range <= max_dist)
            return TRUE;

        while (!Dm.eq(expanding, FALSE))
            await stoplag();
        // In case max_dist has changed ya feel
        if (new_range <= max_dist)
            return TRUE;

        // Walk the start point backwards until we're at the first turf at the max distance
        while (Dm.eq(working_distances[working_index], max_dist))
            working_index -= 1;

        DmList hand_around = Dm.list();
        // We're guaranteed that hand_around will be the first list in pathfinding_finished's argset because of how callback handles the arguments list
        datum_callback await_ = Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(pathfinding_finished), hand_around);

        // We're gonna build a pathfind datum from our settings and set it running
        datum_pathfind_sssp based_off_us = Dm.@new<datum_pathfind_sssp>();

        based_off_us.setup_from_canpass(pass_info, start, new_range, pass_space, avoid, Dm.list(await_));
        based_off_us.working_queue = next_closest.Copy();
        based_off_us.working_distances = working_distances.Copy();
        based_off_us.working_index = working_index;
        if (!Dm.truthy(SSpathfinder.run_pathfind(based_off_us)))
            return FALSE;

        expanding = TRUE;
        while (!Dm.truthy(length(hand_around)))
            await stoplag();
        datum_path_map return_val = hand_around[1] as datum_path_map;
        if (return_val == null) // It's trash, we've failed and need to clear away
        {
            expanding = FALSE; // DEVIATION(DV1393): tg leaves expanding set, so the next expand waited forever
            return FALSE;
        }
        copy_from(return_val);
        expanding = FALSE;
        return TRUE;
    }

    /// Checks that every turf's path back to the start is as long as its distance says
    // tg: code/__HELPERS/paths/sssp.dm:195
    public virtual void sanity_check()
    {
        for (float index = 1, index__end = length(distances); index <= index__end; index++)
        {
            turf next_turf = next_closest[index] as turf;
            DmList path = get_path_from(next_turf);
            if (length(path) != Dm.num(distances[index]) + 1)
                stack_trace(Dm.text("[] had a distance of [] instead of the expected []", next_turf, length(path), distances[index]), "code/__HELPERS/paths/sssp.dm", 199);
            if (path.Find(next_turf) != 1)
                stack_trace(Dm.text("Starting turf [] was not the first entry in its list (instead it's at [])", next_turf, path.Find(next_turf)), "code/__HELPERS/paths/sssp.dm", 201);
            path = get_path_to(next_turf);
            if (length(path) != Dm.num(distances[index]) + 1)
                stack_trace(Dm.text("[] had a distance of [] instead of the expected []", next_turf, length(path), distances[index]), "code/__HELPERS/paths/sssp.dm", 204);
            if (path.Find(next_turf) != length(path))
                stack_trace(Dm.text("Starting turf [] was not the last entry in its list (instead it's at [])", next_turf, path.Find(next_turf)), "code/__HELPERS/paths/sssp.dm", 206);
        }
    }
}

/// Single source shortest path
/// Generates a flow map of a reachable turf -> the turf next closest to the map's center
// tg: code/__HELPERS/paths/sssp.dm:195
public partial class datum_pathfind_sssp : datum_pathfind
{
    // tg: code/__HELPERS/paths/sssp.dm:1
    private const float FLOW_PATH_END = 1;

    /// Our current position in the working queue
    // tg: code/__HELPERS/paths/sssp.dm:202
    public float working_index;

    // tg: code/__HELPERS/paths/sssp.dm:204
    public virtual void setup(atom_movable requester = null, DmList access = null, turf center = null, object max_distance = null, object simulated_only = null, turf avoid = null, DmList on_finish = null)
    {
        pass_info = Dm.@new<datum_can_pass_info>(requester, access);
        start = center;
        this.max_distance = Dm.num(max_distance);
        this.simulated_only = simulated_only;
        this.avoid = avoid;
        this.on_finish = on_finish;
    }

    // tg: code/__HELPERS/paths/sssp.dm:212
    public virtual void setup_from_canpass(datum_can_pass_info info = null, turf center = null, object max_distance = null, object simulated_only = null, turf avoid = null, DmList on_finish = null)
    {
        pass_info = info;
        start = center;
        this.max_distance = Dm.num(max_distance);
        this.simulated_only = simulated_only;
        this.avoid = avoid;
        this.on_finish = on_finish;
    }

    // tg: code/__HELPERS/paths/sssp.dm:220
    public override object start__proc()
    {
        object dot = base.start__proc();
        if (!Dm.truthy(dot))
            return dot;
        working_queue = Dm.list();
        working_distances = Dm.list();
        working_queue[start] = FLOW_PATH_END;
        Dm.append(ref working_distances, 0);
        working_index = 0;
        return TRUE;
    }

    // tg: code/__HELPERS/paths/sssp.dm:231
    public override async DmTask<object> search_step()
    {
        object dot = await base.search_step();
        if (!Dm.truthy(dot))
            return dot;

        datum_can_pass_info pass_info = this.pass_info;
        while (working_index < length(working_queue))
        {
            working_index += 1;

            turf next_turf = working_queue[working_index] as turf;
            float distance = Dm.num(working_distances[working_index]) + 1;
            if (distance > max_distance)
            {
                if (TICK_CHECK())
                    return TRUE;
                continue;
            }
            foreach (turf adjacent in Dm.each_cast<turf>(Dm.sub(CORNER_BLOCK_OFFSET(next_turf, 3, 3, -1, -1), next_turf) as DmList)) // TURF_NEIGHBORS (__DEFINES/turfs.dm:47), inline
            {
                // Already have a path? then we're gooood baby
                if (Dm.truthy(working_queue[adjacent]))
                    continue;

                // If it's blocked, go home
                if (!CAN_STEP(next_turf, adjacent, simulated_only, pass_info, avoid))
                    continue;
                // I want to prevent diagonal moves around corners
                // We do this first because blocked diagonals are more common then non blocked ones.
                if (next_turf.x != adjacent.x && next_turf.y != adjacent.y)
                {
                    float movement_dir = get_dir(next_turf, adjacent);
                    // If either of the move components would bump into something, replace it with an explicit move around
                    turf vertical_move = get_step(next_turf, Dm.bitand(movement_dir, Dm.bitor(NORTH, SOUTH)));
                    turf horizontal_move = get_step(next_turf, Dm.bitand(movement_dir, Dm.bitor(EAST, WEST)));
                    if (!Dm.truthy(working_queue[vertical_move]))
                    {
                        if (CAN_STEP(next_turf, vertical_move, simulated_only, pass_info, avoid))
                        {
                            working_queue[vertical_move] = next_turf;
                            Dm.append(ref working_distances, distance);
                        }
                        else
                        {
                            // Can't do a vertical move? let's do a horizontal move first
                            if (!Dm.truthy(working_queue[horizontal_move]))
                            {
                                working_queue[horizontal_move] = next_turf;
                                Dm.append(ref working_distances, distance);
                            }
                            continue;
                        }
                    }
                    if (!Dm.truthy(working_queue[horizontal_move]))
                    {
                        if (CAN_STEP(next_turf, horizontal_move, simulated_only, pass_info, avoid))
                        {
                            working_queue[horizontal_move] = next_turf;
                            Dm.append(ref working_distances, distance);
                        }
                        else
                        {
                            if (!Dm.truthy(working_queue[vertical_move]))
                            {
                                working_queue[vertical_move] = next_turf;
                                Dm.append(ref working_distances, distance);
                            }
                            continue;
                        }
                    }
                }

                // Otherwise, this new turf's next closest turf is our source, so we'll mark as such and continue
                // This is a breadth first search, we're essentially moving out in layers from the start position
                working_queue[adjacent] = next_turf;
                Dm.append(ref working_distances, distance);
            }

            if (TICK_CHECK())
                return TRUE;
        }
        return TRUE;
    }

    // tg: code/__HELPERS/paths/sssp.dm:288
    public override async DmTask finished()
    {
        datum_path_map flow_map = Dm.@new<datum_path_map>();
        flow_map.start = start;
        flow_map.pass_info = pass_info;
        flow_map.pass_space = Dm.num(simulated_only);
        flow_map.avoid = avoid;
        flow_map.next_closest = working_queue;
        flow_map.distances = working_distances;
        flow_map.creation_time = world.time;
        await hand_back(flow_map);
        await base.finished();
    }
}
