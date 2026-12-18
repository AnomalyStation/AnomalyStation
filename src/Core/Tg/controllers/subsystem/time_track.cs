// Translated from tgstation (snapshot 1d99bd7f): code/controllers/subsystem/time_track.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the time dilation the status tab and the escape menu show, and the round's perf-N-map.csv in its log folder.
// DEVIATION(DV1630): the port's REALTIMEOFDAY follows world.time (DV3), so the real time comes from the host's clock
// (World.Profiler's RealTime; without one the dilation reads 0), the maptick column is the host's replication and sending
// (World.Profiler's MapCpu) and the sendmaps columns its SendMaps piece alone. The dilation never enters the state hash (its
// vars are [NotHashed]) and does not set GLOB.glide_size_multiplier, which the world reads: a replay of the round runs on
// another clock. The var block but the dilation vars is generated.

// tg: code/controllers/subsystem/time_track.dm:1  SUBSYSTEM_DEF(time_track)
public partial class datum_controller_subsystem_time_track : datum_controller_subsystem
{
    [NotHashed] public float time_dilation_current = 0; // tg: code/controllers/subsystem/time_track.dm:6
    [NotHashed] public float time_dilation_avg_fast = 0; // tg: code/controllers/subsystem/time_track.dm:8
    [NotHashed] public float time_dilation_avg = 0; // tg: code/controllers/subsystem/time_track.dm:9
    [NotHashed] public float time_dilation_avg_slow = 0; // tg: code/controllers/subsystem/time_track.dm:10
    [NotHashed] public float last_tick_realtime = 0; // tg: code/controllers/subsystem/time_track.dm:14

    // tg: code/controllers/subsystem/time_track.dm:1
    public datum_controller_subsystem_time_track()
    {
        name = "Time Tracking";
        wait = 100;
        runlevels = 15;
    }

    // The New() that SUBSYSTEM_DEF(time_track) defines (__DEFINES/MC.dm), with NEW_SS_GLOBAL(SStime_track) (__DEFINES/MC.dm:29)
    // expanded inline.
    // tg: code/controllers/subsystem/time_track.dm:1
    public override async DmTask New(params object[] __extra)
    {
        if (SStime_track != this)
        {
            if (SStime_track is datum_controller_subsystem_time_track)
            {
                Recover();
                qdel(SStime_track);
            }
            SStime_track = this;
        }
        PreInit();
    }

    // tg: code/controllers/subsystem/time_track.dm:43
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        GLOB.perf_log = Dm.text("[]/perf-[]-[].csv", GLOB.log_directory, Dm.truthy(GLOB.round_id) ? GLOB.round_id : "NULL", SSmapping?.current_map?.map_name); // a world without a map config names none
        world.Profile(PROFILE_RESTART, type: "sendmaps");
        //Need to do the sendmaps stuff in its own file, since it works different then everything else
        DmList sendmaps_headers = Dm.list();
        foreach (object proper_name in Dm.each(sendmaps_names_map))
        {
            sendmaps_headers.Add(sendmaps_names_map[proper_name]);
            sendmaps_headers.Add(Dm.text("[]_count", sendmaps_names_map[proper_name]));
        }
        log_perf(Dm.add(Dm.list(
            "time",
            "players",
            "tidi",
            "tidi_fastavg",
            "tidi_avg",
            "tidi_slowavg",
            "maptick",
            "num_timers",
            "air_turf_cost",
            "air_eg_cost",
            "air_highpressure_cost",
            "air_hotspots_cost",
            "air_superconductivity_cost",
            "air_pipenets_cost",
            "air_rebuilds_cost",
            "air_turf_count",
            "air_eg_count",
            "air_hotspot_count",
            "air_network_count",
            "air_delta_count",
            "air_superconductive_count",
            "all_queries",
            "queries_active",
            "queries_standby"), sendmaps_headers) as DmList);
        return SS_INIT_SUCCESS;
    }

    // tg: code/controllers/subsystem/time_track.dm:81
    public override async DmTask fire(float? resumed = null, params object[] __extra)
    {
        // REALTIMEOFDAY from the host's clock (DV1630)
        float current_realtime = World.Current.Profiler?.RealTime is double real ? (float)real : REALTIMEOFDAY();
        float current_byondtime = world.time;
        float current_tickcount = world.time / world.tick_lag;

        if (!Dm.truthy(first_run))
        {
            float tick_drift = Math.Max(0, (((current_realtime - last_tick_realtime) - (current_byondtime - last_tick_byond_time)) / world.tick_lag));

            time_dilation_current = tick_drift / (current_tickcount - last_tick_tickcount) * 100;

            time_dilation_avg_fast = MC_AVERAGE_FAST(time_dilation_avg_fast, time_dilation_current);
            time_dilation_avg = MC_AVERAGE(time_dilation_avg, time_dilation_avg_fast);
            time_dilation_avg_slow = MC_AVERAGE_SLOW(time_dilation_avg_slow, time_dilation_avg);
            // GLOB.glide_size_multiplier = ...: not set (DV1630)
        }
        else
            first_run = FALSE;
        last_tick_realtime = current_realtime;
        last_tick_byond_time = current_byondtime;
        last_tick_tickcount = current_tickcount;

        object sendmaps_json = world.Profile(PROFILE_REFRESH, type: "sendmaps", format: "json");
        DmList send_maps_data = null;
        try
        {
            // no host profiler: no sendmaps data, so every sendmaps column is 0
            send_maps_data = sendmaps_json == null ? Dm.list() : json_decode(sendmaps_json) as DmList;
        }
        catch (Exception)
        {
            text2file(sendmaps_json, "bad_sendmaps.json");
            can_fire = FALSE;
            return;
        }
        DmList send_maps_sort = send_maps_data.Copy(); //Doing it like this guarantees us a properly sorted list

        foreach (DmList packet in Dm.each<DmList>(send_maps_data))
            send_maps_sort[packet["name"]] = packet;

        DmList send_maps_values = Dm.list();
        foreach (object entry_name in Dm.each(sendmaps_names_map))
        {
            DmList packet = send_maps_sort[entry_name] as DmList;
            if (packet == null) //If the entry does not have a value for us, just put in 0 for both
            {
                send_maps_values.Add(0);
                send_maps_values.Add(0);
                continue;
            }
            send_maps_values.Add(packet["value"]);
            send_maps_values.Add(packet["calls"]);
        }

        SSblackbox.record_feedback("associative", "time_dilation_current", 1, Dm.list(Dm.kv(Dm.text("[]", ISOtime()), Dm.list(Dm.kv("current", Dm.text("[]", time_dilation_current)), Dm.kv("avg_fast", Dm.text("[]", time_dilation_avg_fast)), Dm.kv("avg", Dm.text("[]", time_dilation_avg)), Dm.kv("avg_slow", Dm.text("[]", time_dilation_avg_slow))))));
        log_perf(Dm.add(Dm.list(
            world.time,
            length(GLOB.clients),
            time_dilation_current,
            time_dilation_avg_fast,
            time_dilation_avg,
            time_dilation_avg_slow,
            World.Current.Profiler?.MapCpu ?? MAPTICK_LAST_INTERNAL_TICK_USAGE(), // the host's replication and sending (DV1630)
            length(SStimer.timer_id_dict),
            SSair.cost_turfs,
            SSair.cost_groups,
            SSair.cost_highpressure,
            SSair.cost_hotspots,
            SSair.cost_superconductivity,
            SSair.cost_pipenets,
            SSair.cost_rebuilds,
            length(SSair.active_turfs),
            length(SSair.excited_groups),
            length(SSair.hotspots),
            length(SSair.networks),
            length(SSair.high_pressure_delta),
            length(SSair.active_super_conductivity),
            SSdbcore.all_queries_num,
            SSdbcore.queries_active_num,
            SSdbcore.queries_standby_num), send_maps_values) as DmList);

        SSdbcore.reset_tracking();
    }
}

public sealed partial class TgState
{
    // tg: code/controllers/subsystem/time_track.dm:1  SUBSYSTEM_DEF(time_track): GLOBAL_REAL(SStime_track, /datum/controller/subsystem/time_track)
    internal datum_controller_subsystem_time_track SStime_track;
}

public static partial class GlobalProcs
{
    public static ref datum_controller_subsystem_time_track SStime_track => ref TgState.Current.SStime_track;
}
