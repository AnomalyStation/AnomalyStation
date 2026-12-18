using System.IO;
using System.Text.Json;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// tg's profiling files through the real server: with a logs folder the time track writes the round's perf-N-map.csv (a header and a
/// row every 10 seconds), and with AUTO_PROFILE the init profiler writes init_profiler.json, the host's init time of each subsystem.
/// </summary>
public sealed class ProfilingLogGameplayTests : IDisposable
{
    private const int Second = 20;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "anomaly-perf-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    [Fact]
    public void A_round_with_logs_writes_the_perf_csv_and_with_auto_profile_the_init_profile()
    {
        var config = new ServerConfig
        {
            Seed = 21160, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
            LogsFolder = _folder, TgConfig = ["AUTO_PROFILE"],
        };
        using (var w = new RealHeadlessWorld(config: config))
        {
            w.Join("Alice");
            w.Run(25 * Second);
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }

        string perf = Assert.Single(Directory.GetFiles(_folder, "perf-*.csv", SearchOption.AllDirectories));
        Assert.StartsWith("round-", Path.GetFileName(Path.GetDirectoryName(perf)), StringComparison.Ordinal); // tg's perf-ROUND-MAP.csv in the round's folder
        string[] rows = File.ReadAllLines(perf);
        Assert.StartsWith("time,players,tidi,tidi_fastavg,tidi_avg,tidi_slowavg,maptick,num_timers,air_turf_cost,", rows[0]);
        Assert.EndsWith(",movables_examined,movables_examined_count", rows[0]);
        int columns = rows[0].Split(',').Length;
        Assert.True(rows.Length >= 3, $"{rows.Length - 1} rows in 25 seconds"); // the time track fires every 10 seconds
        Assert.All(rows.Skip(1), row => Assert.Equal(columns, row.Split(',').Length));
        Assert.Equal("1", rows[^1].Split(',')[1]); // one player

        string init = Assert.Single(Directory.GetFiles(_folder, "init_profiler.json", SearchOption.AllDirectories));
        Assert.Equal(Path.GetDirectoryName(perf), Path.GetDirectoryName(init));
        using JsonDocument profile = JsonDocument.Parse(File.ReadAllText(init));
        string[] names = profile.RootElement.EnumerateArray().Select(e => e.GetProperty("name").GetString()).ToArray();
        Assert.Contains("init Atoms", names);
        Assert.All(profile.RootElement.EnumerateArray(), e => Assert.True(e.GetProperty("calls").GetInt64() >= 1));
    }
}
