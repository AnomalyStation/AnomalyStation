// Translated from tgstation (snapshot 1d99bd7f): code/controllers/subsystem/pathfinder.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The JPS queue (the AI), the path maps (swarmed_pathfind, build_map and their cache; the maps themselves are sssp.cs) and the debug arrows
// (render_path_*: the admin event logger and the path debugger draw them as images).

/// Queues and manages JPS pathfinding steps
// tg: code/controllers/subsystem/pathfinder.dm:2 SUBSYSTEM_DEF(pathfinder)
public partial class datum_controller_subsystem_pathfinder : datum_controller_subsystem
{
    // tg: code/controllers/subsystem/pathfinder.dm:14  var/static space_type_cache (rules 10.6: a TgState field)
    public static ref DmList space_type_cache => ref TgState.Current.datum_controller_subsystem_pathfinder__space_type_cache;

    // The New() that SUBSYSTEM_DEF(pathfinder) defines (__DEFINES/MC.dm:93-96), with NEW_SS_GLOBAL (__DEFINES/MC.dm:29) expanded inline (it reads src).
    // tg: code/controllers/subsystem/pathfinder.dm:2
    public override async DmTask New(params object[] __extra)
    {
        if (SSpathfinder != this)
        {
            if (SSpathfinder is datum_controller_subsystem_pathfinder)
            {
                Recover();
                qdel(SSpathfinder);
            }
            SSpathfinder = this;
        }
        PreInit();
    }

    // tg: code/controllers/subsystem/pathfinder.dm:16
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        space_type_cache = typecacheof(typeof(turf_open_space)) as DmList;
        return SS_INIT_SUCCESS;
    }

    /// Builds a single directional arrow image for a path step visualization
    // tg: code/controllers/subsystem/pathfinder.dm:186
    public virtual image render_path_arrow(turf draw = null, object direction = null)
    {
        image arrow = Dm.image(Dm.resource("icons/turf/debug.dmi"), draw, "arrow", PATH_ARROW_DEBUG_LAYER, direction);
        SET_PLANE_EXPLICIT(arrow, BALLOON_CHAT_PLANE, draw);
        return arrow;
    }

    ///Renders a full path of arrows, showing the direction taken from each tile.
    // tg: code/controllers/subsystem/pathfinder.dm:192
    public virtual DmList render_path_images(DmList draw_list = null)
    {
        DmList turf_images = Dm.list();
        if (!Dm.truthy(length(draw_list)))
            return turf_images;
        for (float i = 1; i <= length(draw_list) - 1; i++)
        {
            var T = draw_list[i] as turf;
            var next = draw_list[i + 1] as turf;
            Dm.append(ref turf_images, render_path_arrow(T, get_dir(T, next)));
        }
        return turf_images;
    }

    /// Renders a full path visualisation: start marker, directional arrows along the path, end marker.
    // tg: code/controllers/subsystem/pathfinder.dm:203
    public virtual DmList render_path_images_full(DmList draw_list = null)
    {
        DmList turf_images = Dm.list();
        if (!Dm.truthy(length(draw_list)))
            return turf_images;
        var first = draw_list[1] as turf;
        image start = Dm.image(Dm.resource("icons/turf/debug.dmi"), first, "start", PATH_DEBUG_LAYER);
        SET_PLANE_EXPLICIT(start, BALLOON_CHAT_PLANE, first);
        Dm.append(ref turf_images, start);
        Dm.append(ref turf_images, render_path_images(draw_list));
        var last = draw_list[length(draw_list)] as turf;
        image end = Dm.image(Dm.resource("icons/turf/debug.dmi"), last, "end", PATH_DEBUG_LAYER);
        SET_PLANE_EXPLICIT(end, BALLOON_CHAT_PLANE, last);
        Dm.append(ref turf_images, end);
        return turf_images;
    }

    // tg: code/controllers/subsystem/pathfinder.dm:20
    public override object stat_entry(object msg = null)
    {
        msg = Dm.text("P:[]", length(active_pathing));
        return base.stat_entry(msg);
    }

    // This is another one of those subsystems (hey lighting) in which one "Run" means fully processing a queue
    // We'll use a copy for this just to be nice to people reading the mc panel
    // tg: code/controllers/subsystem/pathfinder.dm:26
    public override async DmTask fire(float? resumed = null, params object[] __extra)
    {
        resumed ??= FALSE;
        if (!Dm.truthy(resumed))
        {
            this.currentrun = active_pathing.Copy();
            this.currentmaps = deep_copy_list(source_to_maps) as DmList;
        }

        // Dies of sonic speed from caching datum var reads
        DmList currentrun = this.currentrun;
        while (Dm.truthy(length(currentrun)))
        {
            datum_pathfind path = currentrun[length(currentrun)] as datum_pathfind;
            if (!Dm.truthy(await path.search_step())) // Something's wrong
            {
                await path.early_exit();
                continue;
            }
            if (Dm.truthy((world.tick_usage > datum_controller_master.current_ticklimit || !Dm.eq(this.state, SS_RUNNING)) ? pause() : 0)) // MC_TICK_CHECK (__DEFINES/MC.dm:6), inline (rules 11.3)
                return;
            await path.finished();
        }

        // Go over our existing pathmaps, clear out the ones we aren't using
        DmList currentmaps = this.currentmaps;
        float oldest_time = world.time - MAP_REUSE_SLOWEST;
        while (Dm.truthy(length(currentmaps)))
        {
            turf source = currentmaps[length(currentmaps)] as turf;
            DmList owned_maps = currentmaps[source] as DmList;
            foreach (datum_path_map map in Dm.each_cast<datum_path_map>(owned_maps))
            {
                if (Dm.num(map.creation_time) < oldest_time && !Dm.truthy(map.building))
                    Dm.remove_at(source_to_maps, source, map);
                owned_maps.len--;
                if (Dm.truthy((world.tick_usage > datum_controller_master.current_ticklimit || !Dm.eq(this.state, SS_RUNNING)) ? pause() : 0)) // MC_TICK_CHECK (__DEFINES/MC.dm:6), inline (rules 11.3)
                    return;
            }
            if (!Dm.truthy(length(source_to_maps[source])))
                Dm.remove(ref source_to_maps, source);

            currentmaps.len--;
        }
    }

    /// Initiates a pathfind. Returns true if we're good, FALSE if something's failed
    // tg: code/controllers/subsystem/pathfinder.dm:60
    public virtual object pathfind(atom_movable requester = null, atom end = null, float? max_distance = null, object mintargetdist = null, object access = null, float? simulated_only = null, turf exclude = null, float? skip_first = null, float? diagonal_handling = null, DmList on_finish = null)
    {
        max_distance ??= 30;
        access ??= Dm.list();
        simulated_only ??= TRUE;
        skip_first ??= TRUE;
        diagonal_handling ??= DIAGONAL_REMOVE_CLUNKY;
        datum_pathfind_jps path = Dm.@new<datum_pathfind_jps>();
        path.setup(requester, access as DmList, max_distance, simulated_only, exclude, on_finish, end, mintargetdist, skip_first, diagonal_handling);
        if (Dm.truthy(path.start__proc()))
        {
            Dm.append(ref active_pathing, path);
            return TRUE;
        }
        return FALSE;
    }

    /// Initiates a swarmed pathfind. Returns TRUE if we're good, FALSE if something's failed
    /// If a valid pathmap exists for the TARGET turf we'll use that, otherwise we have to build a new one
    // tg: code/controllers/subsystem/pathfinder.dm:70
    public virtual async DmTask<object> swarmed_pathfind(atom_movable requester = null, atom end = null, float? max_distance = null, float? mintargetdist = null, float? age = null, object access = null, float? simulated_only = null, turf exclude = null, float? skip_first = null, DmList on_finish = null)
    {
        max_distance ??= 30;
        mintargetdist ??= 0;
        age ??= MAP_REUSE_INSTANT;
        access ??= Dm.list();
        simulated_only ??= TRUE;
        skip_first ??= TRUE;
        turf target = get_turf(end);
        datum_can_pass_info pass_info = Dm.@new<datum_can_pass_info>(requester, access);
        // If there's a map we can use already, use it
        datum_path_map valid_map = await get_valid_map(pass_info, target, simulated_only, exclude, age, include_building: TRUE) as datum_path_map;
        if (valid_map != null && Dm.truthy(await valid_map.expand(max_distance.Value)))
        {
            await path_map_passalong(on_finish, get_turf(requester), mintargetdist, skip_first, valid_map);
            return TRUE;
        }

        // Otherwise we're gonna make a new one, and turn it into a path for the callbacks passed into us
        DmList pass_in = Dm.list();
        Dm.append(ref pass_in, Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(path_map_passalong), on_finish, get_turf(requester), mintargetdist, skip_first));
        // And to allow subsequent calls to reuse the same map, we'll put a placeholder in the cache, and fill it up when the pathing finishes
        datum_path_map empty = Dm.@new<datum_path_map>();
        empty.pass_info = Dm.@new<datum_can_pass_info>(requester, access);
        empty.start = target;
        empty.pass_space = simulated_only.Value;
        empty.avoid = exclude;
        empty.building = TRUE;
        path_map_cache(target, empty);
        Dm.append(ref pass_in, Dm.@new<datum_callback>(this, nameof(path_map_fill), target, empty));
        if (!Dm.truthy(SSpathfinder.can_pass_build_map(pass_info, target, max_distance, simulated_only, exclude, pass_in)))
            return FALSE;
        return TRUE;
    }

    /// Caches the passed in path_map, allowing for reuse in future
    // tg: code/controllers/subsystem/pathfinder.dm:104
    public virtual void path_map_cache(turf target = null, datum_path_map hand_back = null)
    {
        // Cache our path_map
        if (target == null || hand_back == null)
            return;
        Dm.append_at(source_to_maps, target, Dm.list(hand_back));
    }

    // tg: code/controllers/subsystem/pathfinder.dm:110
    public virtual void path_map_fill(turf target = null, datum_path_map fill_into = null, datum_path_map hand_back = null)
    {
        fill_into.building = FALSE;
        if (hand_back == null || !Dm.truthy(fill_into.compare_against(hand_back))) // a failed build hands back null: nothing to fill
        {
            Dm.remove_at(source_to_maps, target, fill_into);
            return;
        }
        fill_into.copy_from(hand_back);
        fill_into.creation_time = hand_back.creation_time;
        // If we aren't in the source list anymore don't go trying to clear it out yeah?
        if (!Dm.truthy(source_to_maps[target]) || !Dm.truthy(Dm.@in(fill_into, source_to_maps[target])))
            return;
        // Let's remove anything we're better than
        foreach (datum_path_map same_target in Dm.each_cast<datum_path_map>(source_to_maps[target] as DmList))
        {
            if (fill_into == same_target || !Dm.truthy(same_target.compare_against(hand_back)))
                continue;
            // If it's still being made it'll be fresher then us
            if (Dm.truthy(same_target.building))
                continue;
            // We assume that we are fresher, and that's all we care about
            // If it's being expanded it'll get updated when that finishes, then clear when all the refs drop
            Dm.remove_at(source_to_maps, target, same_target);
        }
    }

    /// Initiates a SSSP run. Returns true if we're good, FALSE if something's failed
    // tg: code/controllers/subsystem/pathfinder.dm:132
    public virtual object build_map(atom_movable requester = null, turf source = null, float? max_distance = null, object access = null, float? simulated_only = null, turf exclude = null, DmList on_finish = null)
    {
        max_distance ??= 30;
        access ??= Dm.list();
        simulated_only ??= TRUE;
        datum_pathfind_sssp path = Dm.@new<datum_pathfind_sssp>();
        path.setup(requester, access as DmList, source, max_distance, simulated_only, exclude, on_finish);
        if (Dm.truthy(path.start__proc()))
        {
            Dm.append(ref active_pathing, path);
            return TRUE;
        }
        return FALSE;
    }

    /// Initiates a SSSP run from a pass_info datum. Returns true if we're good, FALSE if something's failed
    // tg: code/controllers/subsystem/pathfinder.dm:141
    public virtual object can_pass_build_map(datum_can_pass_info pass_info = null, turf source = null, float? max_distance = null, float? simulated_only = null, turf exclude = null, DmList on_finish = null)
    {
        max_distance ??= 30;
        simulated_only ??= TRUE;
        datum_pathfind_sssp path = Dm.@new<datum_pathfind_sssp>();
        path.setup_from_canpass(pass_info, source, max_distance, simulated_only, exclude, on_finish);
        if (Dm.truthy(path.start__proc()))
        {
            Dm.append(ref active_pathing, path);
            return TRUE;
        }
        return FALSE;
    }

    /// Takes a set of pathfind info, returns the first valid pathmap that would work if one exists
    /// Optionally takes a max age to accept (defaults to 0 seconds) and a minimum acceptable range
    /// If include_building is true and we can only find a building path, we'll use that instead. tho we will wait for it to finish first
    // tg: code/controllers/subsystem/pathfinder.dm:158
    public virtual async DmTask<object> get_valid_map(datum_can_pass_info pass_info = null, turf target = null, float? simulated_only = null, turf exclude = null, float? age = null, float? min_range = null, float? include_building = null)
    {
        simulated_only ??= TRUE;
        age ??= MAP_REUSE_INSTANT;
        min_range ??= -INFINITY;
        include_building ??= FALSE;
        // Walk all the maps that match our requester's turf OR our target's
        // Then hold onto em. If their cache time is short we can reuse/expand them, if not we'll have to make a new one
        float oldest_time = world.time - age.Value;
        /// Backup return value used if no finished pathmaps are found
        datum_path_map constructing = null;
        foreach (datum_path_map shared_source in Dm.each_cast<datum_path_map>(source_to_maps[target] as DmList))
        {
            if (!Dm.truthy(shared_source.compare_against_args(pass_info, target, simulated_only, exclude)))
                continue;
            float max_dist = 0;
            if (length(shared_source.distances) > 0)
                max_dist = Dm.num(shared_source.distances[length(shared_source.distances)]);
            if (max_dist < min_range)
                continue;
            if (oldest_time > Dm.num(shared_source.creation_time) && !Dm.truthy(shared_source.building))
                continue;
            if (Dm.truthy(shared_source.building))
            {
                if (Dm.truthy(include_building))
                    constructing ??= shared_source;
                continue;
            }

            return shared_source;
        }
        if (constructing != null)
        {
            while (!Dm.eq(constructing.building, FALSE))
                await stoplag();
            return constructing;
        }
        return null;
    }

    /// Takes a set of pathfind info, returns all valid pathmaps that would work
    /// Takes an optional minimum range arg
    // tg: code/controllers/subsystem/pathfinder.dm:220
    public virtual object get_valid_maps(datum_can_pass_info pass_info = null, turf target = null, float? simulated_only = null, turf exclude = null, float? age = null, float? min_range = null, float? include_building = null)
    {
        simulated_only ??= TRUE;
        age ??= MAP_REUSE_INSTANT;
        min_range ??= -INFINITY;
        include_building ??= FALSE;
        // Walk all the maps that match our requester's turf OR our target's
        // Then hold onto em. If their cache time is short we can reuse/expand them, if not we'll have to make a new one
        DmList valid_maps = Dm.list();
        float oldest_time = world.time - age.Value;
        foreach (datum_path_map shared_source in Dm.each_cast<datum_path_map>(source_to_maps[target] as DmList))
        {
            if (!Dm.truthy(shared_source.compare_against_args(pass_info, target, simulated_only, exclude))) // DEVIATION(DV1391): tg skips the maps that DO match
                continue;
            float max_dist = Dm.num(shared_source.distances[length(shared_source.distances)]);
            if (max_dist < min_range)
                continue;
            if (oldest_time > Dm.num(shared_source.creation_time))
                continue;
            if (!Dm.truthy(include_building) && Dm.truthy(shared_source.building))
                continue;
            Dm.append(ref valid_maps, shared_source);
        }
        return valid_maps;
    }

    /// Begins to handle a pathfinding run based off the input /datum/pathfind datum
    /// You should not use this, it exists to allow for shenanigans. You do not know how to do shenanigans
    // tg: code/controllers/subsystem/pathfinder.dm:151
    public virtual object run_pathfind(datum_pathfind run = null)
    {
        Dm.append(ref active_pathing, run);
        return TRUE;
    }
}

public sealed partial class TgState
{
    // tg: code/controllers/subsystem/pathfinder.dm:2  SUBSYSTEM_DEF(pathfinder): GLOBAL_REAL(SSpathfinder, /datum/controller/subsystem/pathfinder)
    internal datum_controller_subsystem_pathfinder SSpathfinder;
    // tg: code/controllers/subsystem/pathfinder.dm:14
    internal DmList datum_controller_subsystem_pathfinder__space_type_cache;
}

public static partial class GlobalProcs
{
    public static ref datum_controller_subsystem_pathfinder SSpathfinder => ref TgState.Current.SSpathfinder;

    /// We generate a path for the passed in callbacks, and then pipe it over
    // tg: code/controllers/subsystem/pathfinder.dm:96
    public static async DmTask path_map_passalong(DmList return_callbacks = null, turf target = null, float? mintargetdist = null, float? skip_first = null, datum_path_map hand_back = null)
    {
        mintargetdist ??= 0;
        skip_first ??= TRUE;
        DmList requested_path = null;
        if (hand_back != null)
            requested_path = hand_back.get_path_from(target, skip_first, mintargetdist);
        foreach (datum_callback return_callback in Dm.each_cast<datum_callback>(return_callbacks))
            await return_callback.Invoke(requested_path);
    }
}
