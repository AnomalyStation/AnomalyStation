using System.IO;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Microsoft.Data.Sqlite;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The blackbox on a real server with its SQLite file: a player's death writes tg's death row and becomes the round's first death, and
/// the round's end (the ticker's force end, the report, the reboot) seals the blackbox and writes the round's feedback rows with tg's JSON.
/// </summary>
public sealed class BlackboxGameplayTests : IDisposable
{
    private const int Second = 20;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "anomaly-blackbox-" + Guid.NewGuid().ToString("N"));

    public BlackboxGameplayTests() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_folder, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private string DatabasePath => Path.Combine(_folder, "data", "anomaly.sqlite");

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void RunUntil(RealHeadlessWorld w, Func<bool> until, int maxTicks, string what)
    {
        for (int i = 0; i < maxTicks && !until(); i++)
            w.Run(1);
        Assert.True(until(), what + "\n" + w.Err);
    }

    private List<object[]> Rows(string sql)
    {
        using var c = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = DatabasePath, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        c.Open();
        using SqliteCommand q = c.CreateCommand();
        q.CommandText = sql;
        using SqliteDataReader r = q.ExecuteReader();
        var rows = new List<object[]>();
        while (r.Read())
        {
            var row = new object[r.FieldCount];
            r.GetValues(row);
            rows.Add(row);
        }
        return rows;
    }

    [Fact]
    public void A_death_writes_its_row_and_the_rounds_end_writes_the_feedback()
    {
        var config = new ServerConfig
        {
            Seed = 21150, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f, DevCommands = true,
            ConfigFile = Path.Combine(_folder, "server.txt"), DatabasePath = DatabasePath,
        };
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 21150, TimeoutSteps = 4000 }, config, strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        w.Run(2 * Second);
        string roundId = In(w, () => Dm.str(GLOB.round_id));
        Assert.False(string.IsNullOrEmpty(roundId));

        // Alice dies: tg's death row, and the round's first death for the report
        mob_living body = w.MobOf(alice);
        string name = In(w, () => Dm.str(body.real_name));
        In(w, () => { Waiting.Detach(body.adjust_brute_loss(250)); Waiting.Detach(body.death()); return 0; });
        w.Run(Second);
        object[] death = Assert.Single(Rows("SELECT byondkey, name, round_id, bruteloss, suicide, mapname, job FROM death"));
        Assert.Equal("alice", death[0]);
        Assert.Equal(name, death[1]);
        Assert.Equal(long.Parse(roundId), death[2]);
        Assert.True((long)death[3] >= 200, "the brute loss is written");
        Assert.Equal(0L, death[4]);
        Assert.Equal(name, In(w, () => SSblackbox.first_death["name"]));

        // the round ends: the report names the first death, the blackbox is sealed, the reboot writes the feedback
        alice.Session.DevCommand("endround");
        RunUntil(w, () => w.Host.Restarts == 1, 120 * Second, "the round ends and the host restarts");
        var feedback = Rows($"SELECT key_name, key_type, version, json FROM feedback WHERE round_id = {roundId}")
            .ToDictionary(r => (string)r[0], r => (Type: (string)r[1], Version: (long)r[2], Json: (string)r[3]));
        Assert.Equal("nested tally", feedback["round_end_stats"].Type);
        Assert.Equal(2L, feedback["round_end_stats"].Version); // tg's versions list
        Assert.Contains("\"players\":{\"total\":1,\"dead\":1}", feedback["round_end_stats"].Json, StringComparison.Ordinal);
        Assert.Equal("tally", feedback["subsystem_initialize"].Type);
        Assert.Equal("{\"data\":516}", feedback["dm_version"].Json);
        Assert.Contains("\"unresolved\":0", feedback["ahelp_stats"].Json, StringComparison.Ordinal);
    }
}
