using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// A host's own config/jobconfig.toml (tg's job configuration) replaces the lobby's generated jobs.txt: the host closes the medical
/// doctor, so after the round start Bob's late join menu shows the doctor filled to capacity while the cook keeps tg's slots, and
/// picking the doctor anyway leaves Bob in the lobby.
/// </summary>
public sealed class JobConfigGameplayTests(ITestOutputHelper output) : IDisposable
{
    private const int Second = 20;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "anomaly-jobconfig-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static TguiWindow Window(TguiWindows windows, ReplicaWorld replica, string @interface)
    {
        windows.Sync(replica.UiWindows, 1280, 720, 1);
        return windows.Open.FirstOrDefault(x => x.Interface == @interface);
    }

    [Fact]
    public void A_hosts_job_config_closes_the_doctor_in_the_late_join_menu()
    {
        const ulong seed = 19344;
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "jobconfig.toml"), "[MEDICAL_DOCTOR]\n\"Total Positions\" = 0\n\"Spawn Positions\" = 0\n");
        var config = new ServerConfig
        {
            Seed = seed, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f, Lobby = true, OpenJobs = true,
            ConfigFile = Path.Combine(_folder, "server.txt"),
        };
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = seed, TimeoutSteps = 8000 }, config, strict: false);
        for (int i = 0; i < 10 * Second && In(w, () => GlobalProcs.SSticker.current_state) < GAME_STATE_PREGAME; i++)
            w.Run(1);
        int bootRuntimes = w.World.RuntimeErrorCount;
        Assert.Equal(0f, In(w, () => GlobalProcs.SSjob.legacy_mode)); // the host's TOML is read, not jobs.txt
        RealHeadlessWorld.Player alice = w.Join("Alice");
        alice.Session.DevCommand("startnow");
        for (int i = 0; i < 20 * Second && In(w, () => GlobalProcs.SSticker.current_state) != GAME_STATE_PLAYING; i++)
            w.Run(1);
        Assert.Equal(GAME_STATE_PLAYING, In(w, () => GlobalProcs.SSticker.current_state));

        RealHeadlessWorld.Player bob = w.Join("Bob");
        var windows = new TguiWindows
        {
            SendAct = (window, action, parameters) => bob.Session.UiAct(window, action, parameters),
            SendClose = window => bob.Session.UiClose(window),
        };
        w.Run(Second / 2);
        Window(windows, bob.Session.Replica, Limits.LobbyUiInterface).Context.Act("join", ("ctrlClick", false));
        w.Run(Second / 2);
        TguiWindow menu = Window(windows, bob.Session.Replica, "JobSelection");
        Assert.NotNull(menu);
        UiValue Job(string department, string title) => menu.Context.Data.Get("departments")?.Get(department)?.Get("jobs")?.Get(title);
        Assert.Equal("Medical Doctor is already filled to capacity.", Job("Medical", "Medical Doctor")?.Get("unavailable_reason")?.Text);
        Assert.NotNull(Job("Service", "Cook"));
        Assert.Null(Job("Service", "Cook").Get("unavailable_reason"));

        // picking the closed doctor anyway is refused (AttemptLateSpawn's IsJobUnavailable): Bob stays in the lobby
        menu.Context.Act("select_job", ("job", "Medical Doctor"));
        w.Run(2 * Second);
        Assert.Null(w.MobOf(bob));
        Assert.Equal(0f, In(w, () => ((datum_job)GlobalProcs.SSjob.get_job_type(typeof(datum_job_doctor))).current_positions));
        output.WriteLine(w.Err.ToString());
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }
}
