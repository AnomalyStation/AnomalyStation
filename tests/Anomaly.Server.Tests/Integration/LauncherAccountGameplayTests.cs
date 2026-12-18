using System.Buffers.Text;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Admin;
using Microsoft.Data.Sqlite;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The launcher account as the player's identity on a real server with its SQLite file: with the hub's key a name belongs to the account
/// that first joined with it, across restarts, and a ban of that name holds for the account; tg's set_client_age_from_db gives a new
/// player the age 0, tells the admins, relates the keys of one address and logs each connection; the account's age is the hub token's,
/// or the first seen here while the hub does not send it; the stored addresses are forgotten after the days the host keeps them.
/// </summary>
public sealed class LauncherAccountGameplayTests : IDisposable
{
    private const string Address = "play.example.org:7777";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "anomaly-account-" + Guid.NewGuid().ToString("N"));
    private readonly ECDsa _hub = ECDsa.Create(ECCurve.NamedCurves.nistP256);

    public LauncherAccountGameplayTests()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(HubKeyFile, _hub.ExportSubjectPublicKeyInfoPem());
        File.WriteAllText(Path.Combine(_folder, "admin_ranks.txt"), "Name = Host\nInclude = EVERYTHING\nExclude =\nEdit = EVERYTHING\n");
        File.WriteAllText(Path.Combine(_folder, "admins.txt"), "Boss = Host\n");
    }

    public void Dispose()
    {
        _hub.Dispose();
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_folder, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private string HubKeyFile => Path.Combine(_folder, "hub-key.pem");

    private string DatabasePath => Path.Combine(_folder, "data", "anomaly.sqlite");

    private ServerConfig Config(bool hub, ulong seed, IReadOnlyList<string> tgConfig = null) => new()
    {
        TgConfig = tgConfig ?? [],
        Seed = seed, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
        ConfigFile = Path.Combine(_folder, "server.txt"), DatabasePath = DatabasePath,
        HubKeyFile = hub ? HubKeyFile : null, PublicAddresses = hub ? new[] { Address } : Array.Empty<string>(),
    };

    // A game token as the hub signs it (the launcher's repository, GameToken.Create), with the account's creation time when given
    private string Login(string account, string name, long? created = null)
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var claims = new Dictionary<string, object> { ["sub"] = account, ["name"] = name, ["aud"] = Address, ["iat"] = now, ["exp"] = now + 120 };
        if (created is long made)
            claims["created"] = made;
        string signed = Base64Url.EncodeToString("{\"alg\":\"ES256\",\"typ\":\"JWT\"}"u8) + "." + Base64Url.EncodeToString(JsonSerializer.SerializeToUtf8Bytes(claims));
        return signed + "." + Base64Url.EncodeToString(_hub.SignData(Encoding.ASCII.GetBytes(signed), HashAlgorithmName.SHA256));
    }

    private static GameClient Client(RealHeadlessWorld w, string name, string login = null, string address = null, SessionToken token = default)
    {
        LoopbackClientTransport transport = w.Network.CreateClient();
        transport.Address = address;
        return new GameClient(transport, "127.0.0.1", w.Server.Port, name, token, login);
    }

    private static (RealHeadlessWorld.Player Player, List<string> Texts) Join(RealHeadlessWorld w, string name, string login = null, string address = null,
        SessionToken token = default)
    {
        GameClient client = Client(w, name, login, address, token);
        var texts = new List<string>();
        client.ServerTextReceived += t => texts.Add(t.Html);
        Assert.Equal(FeedPhase.Playing, w.Connect(client));
        return (w.Adopt(name, client), texts);
    }

    private static DisconnectReason? Refusal(RealHeadlessWorld w, string name, string login)
    {
        GameClient client = Client(w, name, login);
        return w.Connect(client) == FeedPhase.Closed ? client.CloseCode : null;
    }

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static client TgClient(RealHeadlessWorld w, string ckey) => In(w, () => (client)GLOB.directory[ckey]);

    private long Count(string sql)
    {
        using var c = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = DatabasePath, Pooling = false }.ToString());
        c.Open();
        using SqliteCommand q = c.CreateCommand();
        q.CommandText = sql;
        return (long)q.ExecuteScalar();
    }

    [Fact]
    public void A_hub_login_claims_a_key_for_its_account_and_another_account_of_that_name_is_refused_across_a_restart()
    {
        string joined = DateTime.UtcNow.AddDays(-3).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        long created = DateTimeOffset.UtcNow.AddDays(-3).ToUnixTimeSeconds();
        using (var first = new RealHeadlessWorld(config: Config(hub: true, seed: 21170)))
        {
            Join(first, "Alice", Login("account-1", "Alice", created));
            Assert.Equal("account-1", first.Host.Database.FindPlayer("alice").AccountId);
            // tg: a new player's account age stays -1 on the first connection, its join date is stored for the next
            client alice = TgClient(first, "alice");
            Assert.Equal(-1f, alice.account_age);
            Assert.Equal(joined, alice.account_join_date);

            Assert.Equal(DisconnectReason.NameInUse, Refusal(first, "alice", Login("account-2", "alice")));
            Assert.Equal(DisconnectReason.NameInUse, Refusal(first, "Bob", Login("account-1", "Bob"))); // an account holds one name
        }
        using var second = new RealHeadlessWorld(config: Config(hub: true, seed: 21171));
        Assert.Equal(DisconnectReason.NameInUse, Refusal(second, "ALICE", Login("account-2", "ALICE")));
        Join(second, "Alice", Login("account-1", "Alice")); // the account's later login: no creation date in this token
        client back = TgClient(second, "alice");
        Assert.Equal((DateTime.Now.Date - DateTime.ParseExact(joined, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)).Days, back.account_age);
        Assert.Equal(joined, back.account_join_date);
        Assert.Equal(0, second.World.RuntimeErrorCount);
    }

    [Fact]
    public void A_ban_of_an_accounts_name_holds_across_a_restart()
    {
        using (var first = new RealHeadlessWorld(config: Config(hub: true, seed: 21172), strict: false))
        {
            (RealHeadlessWorld.Player alice, _) = Join(first, "Alice", Login("account-1", "Alice"));
            first.Host.EnqueueConsoleLine("ban Alice perm griefing the bar");
            first.Run(3);
            Assert.Equal(DisconnectReason.Banned, alice.Client.CloseCode);
            alice.Gone = true;
        }
        using var second = new RealHeadlessWorld(config: Config(hub: true, seed: 21173), strict: false);
        Assert.Equal(DisconnectReason.Banned, Refusal(second, "Alice", Login("account-1", "Alice")));
    }

    [Fact]
    public void A_new_players_age_is_0_the_admins_hear_of_it_and_the_keys_of_one_address_are_related()
    {
        using var w = new RealHeadlessWorld(config: Config(hub: false, seed: 21174), strict: false);
        (RealHeadlessWorld.Player _, List<string> boss) = Join(w, "Boss");
        (RealHeadlessWorld.Player newbie, _) = Join(w, "Newbie", address: "10.0.0.9");
        w.Run(3);
        Assert.Contains(boss, t => t != null && t.Contains("New user: ", StringComparison.Ordinal) && t.Contains("Newbie", StringComparison.Ordinal)
            && t.Contains("is connecting here for the first time.", StringComparison.Ordinal));
        client c = TgClient(w, "newbie");
        Assert.Equal(0f, c.player_age);
        Assert.Equal(-1f, c.account_age);
        Assert.Equal("Error", c.account_join_date);
        Assert.Equal("", c.related_accounts_ip);

        Join(w, "Alt", address: "10.0.0.9");
        Assert.Equal("newbie, ", TgClient(w, "alt").related_accounts_ip);

        // The next connection is not new: without the hub's date the first seen stands in for the account's
        SessionToken token = newbie.Client.Token;
        w.Leave(newbie);
        w.Run(3);
        Join(w, "Newbie", address: "10.0.0.9", token: token);
        c = TgClient(w, "newbie");
        Assert.Equal(0f, c.player_age);
        Assert.Equal(0f, c.account_age);
        Assert.Equal(w.Host.Database.FindPlayer("newbie").LastSeen[..10], c.account_join_date);
        Assert.Equal(4, Count("SELECT COUNT(*) FROM connection_log"));
        Assert.Equal(2, Count("SELECT COUNT(*) FROM connection_log WHERE ip = '10.0.0.9' AND ckey = 'newbie'"));
        Assert.Equal(1, Count("SELECT COUNT(*) FROM player WHERE ckey = 'boss' AND lastadminrank = 'Host'"));
    }

    [Fact]
    public void The_panic_bunker_without_interviews_refuses_a_new_key_and_tells_the_admins()
    {
        using var w = new RealHeadlessWorld(config: Config(hub: false, seed: 21175, tgConfig: ["PANIC_BUNKER"]), strict: false);
        (RealHeadlessWorld.Player _, List<string> boss) = Join(w, "Boss"); // an admin passes
        GameClient newbie = Client(w, "Newbie");
        w.Connect(newbie);
        w.Run(5);
        Assert.Equal(FeedPhase.Closed, newbie.Phase);
        Assert.Contains(boss, t => t != null && t.Contains("Failed Login: Newbie - New Account attempting to connect during panic bunker, but was rejected due to no prior connections to game servers (no database entry).", StringComparison.Ordinal));
    }

    [Fact]
    public void The_stored_addresses_are_forgotten_after_the_days_kept_but_an_active_bans_address_is_not()
    {
        DateTime now = new(2026, 1, 1, 12, 0, 0);
        using var db = new ServerDatabase(DatabasePath, 7000, () => now);
        db.AddPlayer("old", "Old", new SessionToken(1, 2), "10.0.0.1", null);
        db.AddPlayer("banned", "Banned", new SessionToken(3, 4), "10.0.0.2", null);
        db.LogConnection("old", "10.0.0.1", null);
        long active = db.CreateBan("Server", "banned", "10.0.0.2", null, false, "griefing", "admin", "10.0.0.3", "", "", null);
        long ended = db.CreateBan("Server", "old", "10.0.0.1", 60, false, "griefing", "admin", "10.0.0.3", "", "", null);

        now = now.AddDays(91);
        db.AddPlayer("recent", "Recent", new SessionToken(5, 6), "10.0.0.4", null);
        db.ForgetOldAddresses(90);
        Assert.Null(db.FindPlayer("old").Ip);
        Assert.Null(db.FindPlayer("banned").Ip);
        Assert.Equal("10.0.0.4", db.FindPlayer("recent").Ip);
        Assert.Equal("10.0.0.2", db.FindBan(active).Ip);
        Assert.Null(db.FindBan(ended).Ip);
        Assert.Equal(0, Count("SELECT COUNT(*) FROM connection_log"));
    }
}
