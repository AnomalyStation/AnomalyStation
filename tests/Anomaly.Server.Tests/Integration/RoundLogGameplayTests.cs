using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// tg's round logs through the real server: with a logs folder, a player's speech and OOC go into the round's game log on disk
/// (tg's data/logs/DATE/round-N/game.log, log_holder with tg's LOG_SAY and LOG_OOC); without one tg's logging flags stay off.
/// </summary>
public sealed class RoundLogGameplayTests : IDisposable
{
    private const int Second = 20;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "anomaly-logs-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        try { File.Delete(_folder); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private static ServerConfig Config(string logs, bool devCommands = false, string configFile = ServerConfig.DefaultConfigFile) => new()
    {
        Seed = 9, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
        DevCommands = devCommands, LogsFolder = logs, ConfigFile = configFile,
    };

    private static int Warnings(RealHeadlessWorld w) => w.Out.ToString().Split('\n').Count(l => l.TrimEnd('\r') == ServerHost.NoLogsWarning);

    private static void Talk(RealHeadlessWorld w, RealHeadlessWorld.Player p)
    {
        w.Run(Second);
        p.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Say, "The engine is on fire", false));
        p.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Ooc, "brb"));
        w.Run(2 * Second);
    }

    [Fact]
    public void A_players_speech_and_ooc_are_written_to_the_rounds_game_log_on_disk()
    {
        using (var w = new RealHeadlessWorld(config: Config(_folder)))
        {
            Talk(w, w.Join("Alice"));
            Assert.Equal(0, w.World.RuntimeErrorCount);
            Assert.DoesNotContain(ServerHost.NoLogsWarning, w.Out.ToString(), StringComparison.Ordinal);
        }
        string game = Assert.Single(Directory.GetFiles(_folder, "game.log", SearchOption.AllDirectories));
        Assert.Matches(@"[\\/]round-[^\\/]+[\\/]game\.log$", game);
        string[] lines = File.ReadAllLines(game);
        Assert.Contains(lines, l => l.Contains("SAY: ", StringComparison.Ordinal) && l.Contains("Alice", StringComparison.Ordinal)
            && l.Contains("\"The engine is on fire\"", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.Contains("OOC: ", StringComparison.Ordinal) && l.Contains("Alice", StringComparison.Ordinal)
            && l.Contains("\"brb\"", StringComparison.Ordinal));
    }

    [Fact]
    public void A_round_with_logs_writes_tgs_attack_and_admin_logs_and_the_round_end_data_in_tgs_layout()
    {
        using (var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 21120, TimeoutSteps = 6000 }, Config(_folder), strict: false))
        {
            RealHeadlessWorld.Player alice = w.Join("Alice"), bob = w.Join("Bob");
            w.Run(Second);
            var a = (mob_living_carbon_human)w.MobOf(alice);
            var b = (mob_living_carbon_human)w.MobOf(bob);
            using (w.World.Enter())
            {
                GlobalProcs.log_combat(a, b, "punched"); // logging.txt's LOG_ATTACK
                GlobalProcs.log_admin("Alice toggled the station's lights"); // LOG_ADMIN
                Waiting.Detach(GlobalProcs.SSticker.declare_completion());
                GlobalProcs.SSticker.gather_newscaster(); // the ticker's Shutdown at the world's reboot (ticker.dm:850)
            }
            w.Run(Second);
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
        string round = Path.GetDirectoryName(Assert.Single(Directory.GetFiles(_folder, "attack.log", SearchOption.AllDirectories)));
        Assert.Matches(@"[\\/]\d{4}[\\/]\d{2}[\\/]\d{2}[\\/]round-[^\\/]+$", round); // world.dm:227 SetupLogs: data/logs/YYYY/MM/DD/round-N
        string attack = File.ReadAllText(Path.Combine(round, "attack.log"));
        Assert.Contains("punched", attack, StringComparison.Ordinal);
        Assert.Contains("Alice", attack, StringComparison.Ordinal);
        Assert.Contains("Bob", attack, StringComparison.Ordinal);
        string admin = File.ReadAllText(Path.Combine(round, "admin.log"));
        Assert.Contains("Alice toggled the station's lights", admin, StringComparison.Ordinal);
        // client_procs.dm:315-366: the two loopback players share an address, which tg's multikey check notes in the private admin log
        string notice = File.ReadAllLines(Path.Combine(round, "game.log")).FirstOrDefault(l => l.Contains("ADMINPRIVATE: Notice: Connecting player", StringComparison.Ordinal)) ?? "";
        Assert.True(notice.Contains("Notice: Connecting player Bob has the same IP 127.0.0.1 as Alice", StringComparison.Ordinal) && notice.EndsWith("in the current round ", StringComparison.Ordinal), notice);
        Assert.Contains("Running Anomaly Station revision: ", File.ReadAllText(Path.Combine(round, "runtime.log")), StringComparison.Ordinal);
        // log_manifest's data: the mind and the body serialized (mind.dm:127, mob.dm:123) into the JSON twin
        string manifest = File.ReadAllText(Path.Combine(round, "manifest.log.json"));
        Assert.Contains("\"assigned_role\"", manifest, StringComparison.Ordinal);
        Assert.Contains("\"ckey\":\"alice\"", manifest, StringComparison.Ordinal);
        // roundend.dm:9-95: every mob with a mind under abandoned or escapees by category, the station's integrity in additional data
        var data = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(round, "round_end_data.json")))!;
        var humans = data["abandoned"]!["humans"]!.AsObject();
        Assert.Equal(new[] { "Alice", "Bob" }, humans.Select(h => (string)h.Value!["ckey"]!).Order());
        Assert.All(humans, h => Assert.Equal("Human", (string)h.Value!["species"]!));
        Assert.NotNull(data["additional data"]!["station integrity"]);
        Assert.NotNull(data["escapees"]!["npcs"]);
        // roundend.dm:157 gather_newscaster: the station's channels, in tg's json
        Assert.Contains("\"channel name\"", File.ReadAllText(Path.Combine(round, "newscaster.json")), StringComparison.Ordinal);
    }

    private static UiWindowState Window(RealHeadlessWorld.Player p, string @interface)
        => p.Session.Replica.UiWindows.Values.LastOrDefault(v => v.Interface == @interface);

    private static List<string> ListItems(RealHeadlessWorld.Player p) => Window(p, "ListInputWindow").StaticData.Get("items").Items.Select(v => v.Text).ToList();

    private static void Act(RealHeadlessWorld.Player p, string @interface, string action, params (string Key, UiValue Value)[] parameters)
        => Assert.True(p.Session.UiAct(Window(p, @interface).Window, action,
            parameters.Length == 0 ? null : UiValue.ObjectOf(parameters.Select(x => new KeyValuePair<string, UiValue>(x.Key, x.Value)).ToArray())));

    private static string Page(UiWindowState window) => string.Concat(window.Merged.Get("html").Items.Select(i => i.Text));

    [Fact]
    public void An_admin_lists_the_rounds_log_files_and_views_one_read_only_with_only_its_end_when_it_is_large()
    {
        string config = _folder + "-config";
        Directory.CreateDirectory(config);
        try
        {
            File.WriteAllText(Path.Combine(config, "admin_ranks.txt"), "Name = Host\nInclude = EVERYTHING\nExclude =\nEdit = EVERYTHING\n");
            File.WriteAllText(Path.Combine(config, "admins.txt"), "Boss = Host\n");
            ServerConfig cfg = Config(_folder, configFile: Path.Combine(config, "server.txt"));
            using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 21121, TimeoutSteps = 6000 }, cfg, strict: false);
            RealHeadlessWorld.Player boss = w.Join("Boss");
            w.Run(Second);
            int runtimes = w.World.RuntimeErrorCount;
            using (w.World.Enter())
                GlobalProcs.log_admin("Boss <b>marked</b> the admin log");
            string round = Path.GetDirectoryName(Assert.Single(Directory.GetFiles(_folder, "admin.log", SearchOption.AllDirectories)));
            File.WriteAllText(Path.Combine(round, "big.log"), new string('x', client.MaxViewedLogChars + 1000) + "THE END");

            // getlogs.dm:4 Get Current Logs: browse_files lists the round's folder, the file picked is shown html-encoded in a pre
            boss.Session.DevCommand("admin-verb get_current_logs");
            w.Run(Second);
            List<string> files = ListItems(boss);
            Assert.Contains("admin.log", files);
            Assert.Contains("big.log", files);
            Assert.Equal(files.Order(StringComparer.Ordinal), files); // sort_list
            Act(boss, "ListInputWindow", "submit", ("entry", UiValue.Of("admin.log")));
            w.Run(Second);
            string page = Page(Assert.Single(boss.Session.Replica.UiWindows.Values, v => v.Interface == Limits.BrowseUiInterface));
            Assert.Contains("<pre", page, StringComparison.Ordinal);
            Assert.Contains("Boss &lt;b&gt;marked&lt;/b&gt; the admin log", page, StringComparison.Ordinal);

            // file_spam_check: a second file within FTPDELAY * 0.5 (10 s for an admin) is refused
            boss.Session.DevCommand("admin-verb get_current_logs");
            w.Run(Second);
            Act(boss, "ListInputWindow", "submit", ("entry", UiValue.Of("big.log")));
            w.Run(Second);
            Assert.DoesNotContain(boss.Session.Replica.UiWindows.Values, v => v.Interface == Limits.BrowseUiInterface && Page(v).Contains("THE END", StringComparison.Ordinal));

            w.Run(10 * Second);
            boss.Session.DevCommand("admin-verb get_current_logs");
            w.Run(Second);
            Act(boss, "ListInputWindow", "submit", ("entry", UiValue.Of("big.log")));
            w.Run(Second);
            string big = Page(Assert.Single(boss.Session.Replica.UiWindows.Values, v => v.Interface == Limits.BrowseUiInterface && Page(v).Contains("THE END", StringComparison.Ordinal)));
            Assert.Contains($"(the last {client.MaxViewedLogChars} of {client.MaxViewedLogChars + 1007} characters)", big, StringComparison.Ordinal);
            Assert.True(big.Length < client.MaxViewedLogChars + 1000, "only the file's end is sent");

            // getlogs.dm:1 Get Server Logs: every round's folder, from data/logs/ (the year first)
            boss.Session.DevCommand("admin-verb get_server_logs");
            w.Run(Second);
            Assert.Contains(ListItems(boss), f => System.Text.RegularExpressions.Regex.IsMatch(f, @"^\d{4}/$"));
            Act(boss, "ListInputWindow", "cancel");
            w.Run(Second);
            Assert.Equal(runtimes, w.World.RuntimeErrorCount);
        }
        finally
        {
            try { Directory.Delete(config, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    [Fact]
    public void Restarting_a_host_with_an_in_memory_database_keeps_both_rounds_logs()
    {
        foreach (string message in new[] { "First shift", "Second shift" })
        {
            using var w = new RealHeadlessWorld(config: Config(_folder));
            var player = w.Join("Alice");
            w.Run(Second);
            player.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Say, message, false));
            w.Run(Second);
        }
        string[] logs = Directory.GetFiles(_folder, "game.log", SearchOption.AllDirectories).Select(File.ReadAllText).ToArray();
        Assert.Equal(2, logs.Length);
        Assert.Single(logs, log => log.Contains("First shift") && !log.Contains("Second shift"));
        Assert.Single(logs, log => log.Contains("Second shift") && !log.Contains("First shift"));
    }

    [Fact]
    public void A_line_break_in_speech_cannot_forge_a_second_entry()
    {
        const string fake = "[2026-01-01 00:00:00.000] OOC: Admin/(Admin): \"forged\"";
        using (var w = new RealHeadlessWorld(config: Config(_folder)))
        {
            RealHeadlessWorld.Player alice = w.Join("Alice");
            w.Run(Second);
            alice.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Say, "hello\n" + fake, false));
            w.Run(2 * Second);
        }
        string[] lines = File.ReadAllText(Assert.Single(Directory.GetFiles(_folder, "game.log", SearchOption.AllDirectories))).Split('\n');
        Assert.Single(lines, l => l.Contains("SAY: ", StringComparison.Ordinal) && l.Contains("hello#[2026-01-01", StringComparison.Ordinal)); // tg's sanitize: \n is #
        Assert.DoesNotContain(lines, l => l.StartsWith("[2026-01-01", StringComparison.Ordinal));
    }

    [Fact]
    public void The_next_round_starts_with_the_warning_again()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 9, TimeoutSteps = 4000 }, Config(null, devCommands: true), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        w.Run(10);
        alice.Session.DevCommand("reboot now");
        for (int i = 0; i < 2000 && !(w.Host.Restarts == 1 && !w.Host.BuildingNextWorld); i++)
            w.Run(1);
        Assert.Equal(1, w.Host.Restarts);
        Assert.Equal(2, Warnings(w));
    }

    [Fact]
    public void A_say_cut_short_by_a_hit_is_in_the_speech_indicator_log()
    {
        using (var w = new RealHeadlessWorld(config: Config(_folder)))
        {
            RealHeadlessWorld.Player alice = w.Join("Alice");
            var me = (mob_living_carbon_human)w.MobOf(alice);
            w.Run(Second);
            alice.Session.Say(new SayOut(SayTypes.Open, SayChannels.Say, null, false));
            w.Run(2);
            using (w.World.Enter())
                me.force_say(); // tg's force_say, as a hit while typing calls it
            w.Run(Second);
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
        string log = File.ReadAllText(Assert.Single(Directory.GetFiles(_folder, "speech-indiciator.log", SearchOption.AllDirectories)));
        Assert.Contains("Alice", log, StringComparison.Ordinal);
        Assert.Contains("FORCED to stop typing, indicators enabled.", log, StringComparison.Ordinal);
    }

    private static int Failures(RealHeadlessWorld w) => w.Out.ToString().Split('\n').Count(l => l.StartsWith(ServerHost.LogsFailedWarning, StringComparison.Ordinal));

    private static bool Heard(List<ServerText> chat, string words) => chat.Any(t => t.Html.Contains(words, StringComparison.Ordinal));

    [Fact]
    public void A_round_whose_logs_folder_cannot_be_made_says_so_once_and_its_players_still_speak()
    {
        File.WriteAllText(_folder, ""); // a file where the folder should be: no directory can be made under it
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 9, TimeoutSteps = 4000 }, Config(_folder, devCommands: true), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var chat = new List<ServerText>();
        alice.Client.ServerTextReceived += chat.Add;
        w.Run(Second);
        Assert.Equal(1, Failures(w)); // the round's start: tg's log files' headers
        alice.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Say, "Can anyone hear me", false));
        w.Run(2 * Second);
        Assert.True(Heard(chat, "Can anyone hear me"), "the line was lost with its log write");
        Assert.Equal(1, Failures(w));
        Assert.Equal(0, w.World.RuntimeErrorCount);

        alice.Session.DevCommand("reboot now");
        for (int i = 0; i < 2000 && !(w.Host.Restarts == 1 && !w.Host.BuildingNextWorld); i++)
            w.Run(1);
        Assert.Equal(1, w.Host.Restarts);
        Assert.Equal(2, Failures(w)); // once more for the next round
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }

    [Fact]
    public void A_log_file_deleted_mid_round_is_rebuilt_by_tgs_recovery_and_the_line_is_logged()
    {
        string game;
        using (var w = new RealHeadlessWorld(config: Config(_folder)))
        {
            RealHeadlessWorld.Player alice = w.Join("Alice");
            var chat = new List<ServerText>();
            alice.Client.ServerTextReceived += chat.Add;
            w.Run(Second);
            game = Assert.Single(Directory.GetFiles(_folder, "game.log", SearchOption.AllDirectories));
            File.Delete(game); // the folder still works: tg's file recovery writes the header again (log_entry.dm:98-111)
            alice.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Say, "After the cleanup", false));
            w.Run(2 * Second);
            Assert.True(Heard(chat, "After the cleanup"), "the line was lost");
            Assert.Equal(0, Failures(w));
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
        string log = File.ReadAllText(game);
        Assert.Contains("Starting up round ID", log, StringComparison.Ordinal);
        Assert.Contains("\"After the cleanup\"", log, StringComparison.Ordinal);
    }

    [Fact]
    public void A_log_write_refused_mid_round_is_dropped_and_the_line_is_still_spoken()
    {
        using var w = new RealHeadlessWorld(config: Config(_folder));
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var chat = new List<ServerText>();
        alice.Client.ServerTextReceived += chat.Add;
        w.Run(Second);
        Assert.Equal(0, Failures(w));
        string round = Path.GetDirectoryName(Assert.Single(Directory.GetFiles(_folder, "game.log", SearchOption.AllDirectories)));
        Directory.Delete(round, recursive: true);
        File.WriteAllText(round, ""); // the round's folder is now a file: every write under it is refused
        alice.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Say, "Still heard", false));
        alice.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Ooc, "and in OOC"));
        w.Run(2 * Second);
        Assert.True(Heard(chat, "Still heard"), "the line was lost with its log write");
        Assert.True(Heard(chat, "and in OOC"), "the OOC line was lost with its log write");
        Assert.Equal(1, Failures(w));
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }

    // The characters the readable log escapes: C0 and C1 controls (tg's sanitize already turns a typed line break and tab into #), the line
    // and paragraph separators, and the bidirectional embeddings, overrides and isolates.
    private static readonly int[] EscapedCodes = { 0x01, 0x0B, 0x0C, 0x0D, 0x1B, 0x7F, 0x85, 0x9B, 0x2028, 0x2029, 0x202A, 0x202E, 0x2066, 0x2069 };

    private static bool RawEscaped(char c) => Array.IndexOf(EscapedCodes, (int)c) >= 0 || c < 0x20 && c != '\n' || c is >= (char)0x7F and <= (char)0x9F;

    private string GameLog() => File.ReadAllText(Assert.Single(Directory.GetFiles(_folder, "game.log", SearchOption.AllDirectories)));

    [Fact]
    public void Control_and_bidirectional_characters_in_speech_announcements_and_names_are_escaped_in_the_readable_log()
    {
        using (var w = new RealHeadlessWorld(config: Config(_folder)))
        {
            RealHeadlessWorld.Player alice = w.Join("Alice");
            var me = (mob_living_carbon_human)w.MobOf(alice);
            w.Run(Second);
            using (w.World.Enter())
            {
                string name = "Kat" + (char)0x202E + "Evil" + (char)0x0D; // a character name with an override and a carriage return
                me.real_name = name;
                me.name = name;
            }
            foreach (int code in EscapedCodes)
            {
                alice.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Say, $"{code:X4}x{(char)code}[2026-01-01 00:00:00.000] OOC: x", false));
                w.Run(Second); // under tg's spam check
            }
            using (w.World.Enter())
                Waiting.Detach(GlobalProcs.GLOB.communications_controller.make_announcement(me, 0f, "notice" + (char)0x1B + "[2J" + (char)0x2028 + "fake"));
            w.Run(Second);
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
        string log = GameLog();
        Assert.DoesNotContain(log, RawEscaped);
        string[] lines = log.Split('\n');
        foreach (int code in EscapedCodes)
            Assert.Single(lines, l => l.Contains("GAME-SAY: ", StringComparison.Ordinal) && l.Contains($"{code:X4}x\\u{code:X4}[2026-01-01", StringComparison.Ordinal));
        Assert.Single(lines, l => l.Contains("priority announcement", StringComparison.Ordinal) && l.Contains("notice\\u001B[2J\\u2028fake", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.Contains("Kat\\u202EEvil\\u000D", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, l => l.StartsWith("[2026-01-01", StringComparison.Ordinal));
        // the JSON twin is left as tg writes it: its encoder escapes them itself
        string json = File.ReadAllText(Assert.Single(Directory.GetFiles(_folder, "game.log.json", SearchOption.AllDirectories)));
        Assert.DoesNotContain(json, c => c is (char)0x0D or (char)0x1B);
    }

    [Fact]
    public void Ordinary_text_emoji_with_joiners_and_right_to_left_scripts_reach_the_readable_log_unchanged()
    {
        string family = char.ConvertFromUtf32(0x1F468) + (char)0x200D + char.ConvertFromUtf32(0x1F469) + (char)0x200D + char.ConvertFromUtf32(0x1F467);
        string flag = char.ConvertFromUtf32(0x1F3F3) + (char)0xFE0F + (char)0x200D + char.ConvertFromUtf32(0x1F308);
        string arabic = string.Concat(new[] { 0x0645, 0x0631, 0x062D, 0x0628, 0x0627 }.Select(c => (char)c));
        string hebrew = string.Concat(new[] { 0x05E9, 0x05DC, 0x05D5, 0x05DD }.Select(c => (char)c));
        string cyrillic = string.Concat(new[] { 0x041F, 0x0440, 0x0438, 0x0432, 0x0435, 0x0442 }.Select(c => (char)c));
        string[] said = { "Plain words, 42 of them!", family + " " + flag, arabic + " " + hebrew, cyrillic + " mixed " + arabic };
        using (var w = new RealHeadlessWorld(config: Config(_folder)))
        {
            RealHeadlessWorld.Player alice = w.Join("Alice");
            w.Run(Second);
            foreach (string text in said)
            {
                alice.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Say, text, false));
                w.Run(Second);
            }
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
        byte[] bytes = File.ReadAllBytes(Assert.Single(Directory.GetFiles(_folder, "game.log", SearchOption.AllDirectories)));
        string log = System.Text.Encoding.UTF8.GetString(bytes);
        foreach (string text in said)
            Assert.Contains("\"" + text + "\"", log, StringComparison.Ordinal);
        Assert.DoesNotContain("\\u", log, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_a_logs_folder_the_round_starts_with_a_warning_and_the_speech_categories_stay_off()
    {
        using var w = new RealHeadlessWorld(config: Config(null));
        Assert.Equal(1, Warnings(w));
        Talk(w, w.Join("Alice"));
        using (w.World.Enter())
        {
            Assert.Null(GlobalProcs.logger.log_categories[LOG_CATEGORY_GAME_SAY]);
            Assert.Null(GlobalProcs.logger.log_categories[LOG_CATEGORY_GAME_OOC]);
        }
        Assert.False(Directory.Exists(_folder));
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }
}
