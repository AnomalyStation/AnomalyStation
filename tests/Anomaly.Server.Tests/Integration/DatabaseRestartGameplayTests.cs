using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Microsoft.Data.Sqlite;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// What a server keeps survives its restart: a server stopped and started again on the same SQLite file, persistence folder and log
/// folder finds the ban, the playtime, the note, the poll, the round counter and the painting where the first one left them; and the
/// round row is filled as tg fills it (the commit, the escape shuttle, the end state at SSdbcore's Shutdown).
/// </summary>
public sealed class DatabaseRestartGameplayTests : IDisposable
{
    private const int Second = 20;
    private const string PaintingMd5 = "0123456789abcdef0123456789abcdef";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "anomaly-restart-" + Guid.NewGuid().ToString("N"));

    public DatabaseRestartGameplayTests()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "admin_ranks.txt"), "Name = Host\nInclude = EVERYTHING\nExclude =\nEdit = EVERYTHING\n");
        File.WriteAllText(Path.Combine(_folder, "admins.txt"), "Boss = Host\n");
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_folder, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private string DatabasePath => Path.Combine(_folder, "data", "anomaly.sqlite");

    private ServerConfig Config(ulong seed) => new()
    {
        TgConfig = ["USE_EXP_TRACKING"],
        Seed = seed, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
        ConfigFile = Path.Combine(_folder, "server.txt"), DatabasePath = DatabasePath,
        PersistenceSavesFolder = Path.Combine(_folder, "persistence"), LogsFolder = Path.Combine(_folder, "logs"),
    };

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void In(RealHeadlessWorld w, Action f)
    {
        using (w.World.Enter())
            f();
    }

    private object RoundColumn(long id, string column)
    {
        using var c = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = DatabasePath, Pooling = false }.ToString());
        c.Open();
        using SqliteCommand q = c.CreateCommand();
        q.CommandText = "SELECT " + column + " FROM round WHERE id = " + id;
        object value = q.ExecuteScalar();
        return value is DBNull ? null : value;
    }

    private static GameClient Rejoin(RealHeadlessWorld w, string name, SessionToken token)
        => new(w.Network.CreateClient(), "127.0.0.1", w.Server.Port, name, token);

    [Fact]
    public void A_restarted_server_finds_the_ban_the_playtime_the_note_the_poll_the_round_counter_and_the_painting()
    {
        SessionToken aliceToken;
        string firstRound;
        using (var first = new RealHeadlessWorld(config: Config(seed: 21190), strict: false))
        {
            firstRound = In(first, () => Dm.str(GLOB.round_id));
            RealHeadlessWorld.Player alice = first.Join("Alice");
            RealHeadlessWorld.Player mallory = first.Join("Mallory");
            aliceToken = alice.Client.Token;

            // playtime: tg's ten minutes of SSblackbox's update_exp, written to role_time by the timer after it
            In(first, () => Assert.Null(((client)GLOB.directory["alice"]).update_exp_list(10)));
            first.Run(2 * Second);

            first.Host.EnqueueConsoleLine("ban Mallory perm griefing the bar");
            first.Run(3);
            Assert.Equal(DisconnectReason.Banned, mallory.Client.CloseCode);
            mallory.Gone = true;

            Assert.NotNull(first.Host.Database.CreateMessage(new AdminMessageNew("note", "alice", "boss", "kept across a restart", null, "Anomaly", firstRound,
                false, null, "none")));
            Assert.NotNull(first.Host.Database.SavePoll(new PollSave(null, "TEXT", null, "1", "DAY", "Survive a restart?", null, false, null, "boss",
                "10.0.0.1", false, false)));

            // the painting's catalogue and picture in the persistence folder (tg's paintings.json)
            In(first, () =>
            {
                var painting = Dm.@new<datum_painting>();
                painting.md5 = PaintingMd5;
                painting.title = "Shift Change";
                painting.tags = Dm.list("library");
                painting.width = 11f;
                painting.height = 11f;
                SSpersistent_paintings.paintings.Add(painting);
                DmWorldState.Current.Files.WriteBytes(Dm.text("data/paintings/images/[].png", PaintingMd5), DmPng.Encode(11, 11, new uint[11 * 11]));
                SSpersistent_paintings.save_to_file();
            });

            // the round row: the escape shuttle's name (emergency.dm:136) and, at SSdbcore's Shutdown, the ticker's end state
            In(first, () =>
            {
                var shuttle = Dm.@new<obj_docking_port_mobile_emergency>(locate(2, 2, 1));
                shuttle.name = "Emergency Shuttle Kilo";
                shuttle.ShuttleDBStuff();
                Assert.True(Dm.truthy(SSdbcore.IsConnected()), "the host's database is SSdbcore's connection");
                Assert.False(Dm.truthy(SSdbcore.Connect()), "no rust-g pool: tg's raw queries stay on their no-database paths");
                Assert.Contains("Connected", Dm.str(SSdbcore.stat_entry()));
                SSticker.end_state = "proper completion";
                Assert.True(SSdbcore.Shutdown().IsCompleted);
            });
        }

        long firstId = long.Parse(firstRound, System.Globalization.CultureInfo.InvariantCulture);
        // map_name stays empty here: a test room is built by the host, not loaded by SSmapping's loadWorld (mapping.dm:476)
        Assert.Equal(GlobalProcs.BuildCommitSha(), RoundColumn(firstId, "commit_hash"));
        Assert.Equal("Emergency Shuttle Kilo", RoundColumn(firstId, "shuttle_name"));
        Assert.Equal("proper completion", RoundColumn(firstId, "end_state"));
        Assert.NotNull(RoundColumn(firstId, "shutdown_datetime"));

        using var second = new RealHeadlessWorld(config: Config(seed: 21191), strict: false);
        // the round counter goes on from the file's
        Assert.Equal(firstId + 1, long.Parse(In(second, () => Dm.str(GLOB.round_id)), System.Globalization.CultureInfo.InvariantCulture));

        GameClient banned = Rejoin(second, "Mallory", default);
        Assert.Equal(FeedPhase.Closed, second.Connect(banned));
        Assert.Equal(DisconnectReason.Banned, banned.CloseCode);

        GameClient back = Rejoin(second, "Alice", aliceToken);
        Assert.Equal(FeedPhase.Playing, second.Connect(back));
        second.Adopt("Alice", back);
        In(second, () =>
        {
            var alice = (client)GLOB.directory["alice"];
            Assert.Null(alice.set_exp_from_db());
            Assert.Equal(10f, Dm.num(alice.get_exp_living(1)));
            Assert.Contains(Dm.each_cast<datum_poll_question>(GLOB.polls), p => Dm.str(p.question) == "Survive a restart?");
            var painting = Dm.each<datum_painting>(SSpersistent_paintings.paintings).Single(p => Dm.eq(p.md5, PaintingMd5));
            Assert.Equal("Shift Change", Dm.str(painting.title));
        });
        Assert.Contains(second.Host.Database.MessagesOfKey("alice"), m => m.Text == "kept across a restart");
        // both rounds wrote their logs into the same folder
        Assert.Contains(Directory.GetDirectories(Path.Combine(_folder, "logs"), "round-" + firstRound, SearchOption.AllDirectories), _ => true);
        Assert.Contains(Directory.GetDirectories(Path.Combine(_folder, "logs"), "round-" + (firstId + 1), SearchOption.AllDirectories), _ => true);
    }
}
